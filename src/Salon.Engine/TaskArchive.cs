using System.Collections.Concurrent;
using System.Text;
using Salon.Core;

namespace Salon.Engine;

/// <summary>A task's folder as <see cref="TaskArchive.Files"/> found it.</summary>
/// <param name="Owned">A driver is written down, which may have ended since.</param>
/// <param name="Replies">The length and last write of the kept moves; null where none are kept.</param>
/// <param name="RepliesLinked">The kept moves or raises are a link, so what is said of that file is the link's and not what it holds.</param>
/// <param name="Raises">The same of the kept raises of the budget.</param>
public sealed record TaskFiles(bool Owned, (long Length, DateTime Written)? Replies, bool RepliesLinked, (long Length, DateTime Written)? Raises);

/// <summary>The tasks of a repository, for reading only. Nothing here creates a file, a ref or a worktree.</summary>
public sealed class TaskArchive
{
    public const int ChangeLimit = 200_000;

    private static readonly string[] Records = ["summary.md", "outcome.md"];

    // What each task.json said, for the whole process, while its length and time stand: archives are made anew all over.
    private static readonly ConcurrentDictionary<string, (long Length, DateTime Written, TaskInfo Info)> Infos = new(StringComparer.Ordinal);
    private static readonly ConcurrentDictionary<string, int> InfosRead =
        new(OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal);

    private readonly Salon.SourceControl.IRepository _source;
    private readonly string? _root;

    /// <param name="repositoryPath">A folder in the repository.</param>
    /// <param name="sourceControl">How the repository is reached.</param>
    public TaskArchive(string repositoryPath, Salon.SourceControl.ISourceControl sourceControl)
    {
        _source = SourceRepositories.OpenOrThrow(sourceControl, repositoryPath);
    }

    private TaskArchive(Salon.SourceControl.IRepository source, string root)
    {
        _source = source;
        _root = root;
    }

    /// <summary>The tasks of a repository's main checkout, where its plans' tasks are kept, from the repository already open.</summary>
    internal static TaskArchive OfMain(Salon.SourceControl.IRepository repository) => new(repository, repository.MainRootFolder);

    public string Root => _root ?? _source.RootFolder;

    internal Salon.SourceControl.IRepository Source => _source;

    /// <summary>The folders under the tasks directory that hold a workflow and an event log.</summary>
    public IReadOnlyList<string> TaskIds()
    {
        var tasks = Driver.TasksDirectory(Root);
        return !Directory.Exists(tasks) || TasksAreLinked() ? [] : TaskListing.Of(tasks);
    }

    /// <summary>The id of the task that has an address, however the address's number was written. Null when none has.</summary>
    public string? TaskIdOf(Address address) =>
        TaskIds().FirstOrDefault(id => AddressOf(id) == address);

    /// <summary>
    /// <see cref="TaskIdOf(Address)"/>. <paramref name="unread"/> is set where no task was found and a <c>task.json</c>
    /// could not be opened, as that one may have the address.
    /// </summary>
    internal string? TaskIdOf(Address address, out bool unread)
    {
        unread = false;
        foreach (var id in TaskIds())
        {
            var info = Info(id, out var shut);
            unread |= shut;
            if (info is not null && Addresses.Parse(info.Address) == address)
            {
                unread = false;
                return id;
            }
        }

        return null;
    }

    /// <summary>
    /// The highest number of a prefix and kind among the addresses the repository's tasks were given, their own and
    /// the plans they write; nought when none has one.
    /// </summary>
    public long HighestAddress(string prefix, string kind) =>
        TaskIds().SelectMany(Given).Where(a => a.Prefix == prefix && a.Kind == kind).Select(a => a.Number).DefaultIfEmpty(0).Max();

    /// <summary>A task's address as its own file gives it. Null for a task that has none, or whose file cannot be read.</summary>
    public Address? AddressOf(string taskId) => Info(taskId) is { } info ? Addresses.Parse(info.Address) : null;

    private IEnumerable<Address> Given(string taskId) =>
        Info(taskId) is { } info ? new[] { info.Address, info.WritesPlan }.Select(Addresses.Parse).OfType<Address>() : [];

    private TaskInfo? Info(string taskId) => Info(taskId, out _);

    /// <param name="shut">The file is there and could not be opened.</param>
    private TaskInfo? Info(string taskId, out bool shut)
    {
        shut = false;
        try
        {
            // Read from the root already found: Driver.ReadTaskInfo would ask git for the root again.
            var tasks = Path.GetFullPath(Driver.TasksDirectory(Root));
            var file = new FileInfo(Path.Combine(tasks, taskId, "task.json"));
            // Asked at each use: a link may have taken the file's place since it was read.
            if (!IsPlainFile(file))
            {
                return null;
            }

            // Taken before the read, so that a write made during it is read by the next call.
            var (length, written) = (file.Length, file.LastWriteTimeUtc);
            if (Infos.TryGetValue(file.FullName, out var kept) && kept.Length == length && kept.Written == written)
            {
                return kept.Info;
            }

            var settled = DateTime.UtcNow - written > TaskListing.Settled;
            InfosRead.AddOrUpdate(tasks, 1, (_, count) => count + 1);
            var info = TaskInfoJson.Read(File.ReadAllText(file.FullName));
            if (settled)
            {
                Infos[file.FullName] = (length, written, info);
            }

            return info;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or SalonSetupException)
        {
            // One that opens and says nothing readable stays so, and would hold back every wait that asks for another task.
            shut = e is IOException or UnauthorizedAccessException;
            return null;
        }
    }

    /// <summary>How often a <c>task.json</c> under a tasks folder has been read.</summary>
    internal static int InfoReads(string tasks) => InfosRead.GetValueOrDefault(Path.GetFullPath(tasks));

    /// <summary>
    /// The saved records of a task named by its id or its address, read without writing anything or loading the
    /// repository's configuration. Throws <see cref="SalonSetupException"/> where there is no such task, or where its
    /// workflow or log is missing or a file of it cannot be read.
    /// </summary>
    public SavedTask Saved(string task) => SavedIdentified(task).Task;

    /// <summary><see cref="Saved(string)"/>, with the identity of the log its events came from, both of one read.</summary>
    internal (SavedTask Task, string Log) SavedIdentified(string task)
    {
        var parsed = Addresses.Parse(task);
        // A folder short of a record is still found by its address, so that what it lacks can be said.
        var id = parsed is { } address ? TaskIdOf(address) ?? Incomplete(address) : task;
        if (id is null && parsed is not null)
        {
            throw new SalonSetupException(
                SetupError.TaskNotFound,
                $"Task '{task}' was not found. A task with no task.json is not found by its address: name it by its id.");
        }

        if (id is null || !Validator.IsValidTaskId(id) || !Directory.Exists(Folder(id)))
        {
            throw new SalonSetupException(SetupError.TaskNotFound, $"Task '{task}' was not found.");
        }

        var directory = Folder(id);
        var workflow = Saved(id, "workflow.json", () => TaskReading.Read(directory, id, "workflow.json", SalonJson.ParseWorkflow));
        var info = File.Exists(Path.Combine(directory, "task.json"))
            ? Saved(id, "task.json", () => TaskReading.Read(directory, id, "task.json", TaskInfoJson.Read))
            : null;
        var (identity, log) = Saved(id, "events.jsonl", () => Events(id).ReadIdentified());
        if (log.Problem is { } problem)
        {
            throw TaskReading.Refusal(directory, id, "events.jsonl", problem);
        }

        // A log that is not there reads as an empty one.
        if (!File.Exists(Events(id).Path))
        {
            throw Unreadable(id, "it has no events.jsonl");
        }

        return log.Events.OfType<TaskStarted>().Any()
            ? (new SavedTask(id, workflow, info, log.Events), identity)
            : throw Unreadable(id, "its events.jsonl records no start of the task");
    }

    /// <summary>The id of a folder that <see cref="TaskIds"/> leaves out and whose <c>task.json</c> gives the address.</summary>
    private string? Incomplete(Address address)
    {
        var tasks = Driver.TasksDirectory(Root);
        return !Directory.Exists(tasks) || TasksAreLinked()
            ? null
            : Directory.GetDirectories(tasks)
                .Where(d => !IsLink(d))
                .Select(d => Path.GetFileName(d)!)
                .Where(Validator.IsValidTaskId)
                .Order(StringComparer.Ordinal)
                .FirstOrDefault(id => AddressOf(id) == address);
    }

    private static T Saved<T>(string taskId, string file, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            throw Unreadable(taskId, $"it has no {file}");
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            throw Unreadable(taskId, $"its {file} cannot be read: {e.Message.TrimEnd('.')}");
        }
    }

    private static SalonSetupException Unreadable(string taskId, string why) =>
        new(SetupError.TaskUnreadable, $"Task '{taskId}' cannot be read: {why}.");

    public Workflow Workflow(string taskId) => SalonJson.ParseWorkflow(ReadShared(Path.Combine(Folder(taskId), "workflow.json")));

    public EventStore Events(string taskId) => new(Path.Combine(Folder(taskId), "events.jsonl"));

    /// <summary>The replies and withdrawals kept for a task, recorded in its log or not yet.</summary>
    public IReadOnlyList<QuestionMove> Kept(string taskId) => new KeptReplies(Folder(taskId)).All();

    /// <summary>The raises of its budget kept for a task, recorded in its log or not yet.</summary>
    public IReadOnlyList<BudgetAdded> KeptRaises(string taskId) => new KeptReplies(Folder(taskId)).Raises();

    /// <summary>The id of the process driving the task at this moment, or null when none is.</summary>
    public int? DrivenBy(string taskId) => TaskLock.Driver(Folder(taskId))?.ProcessId;

    /// <summary>
    /// What one listing of a task's folder says of its driver and its kept moves. A listing may give a file that is
    /// held open to be written the length and time it had before, so it tells only of writes that have ended.
    /// </summary>
    public TaskFiles Files(string taskId)
    {
        var owner = false;
        (long Length, DateTime Written)? replies = null;
        (long Length, DateTime Written)? raises = null;
        var linked = false;
        var comparison = OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        foreach (var file in new DirectoryInfo(Folder(taskId)).EnumerateFiles())
        {
            if (file.Name.Equals(TaskLock.OwnerFile, comparison))
            {
                owner = true;
            }
            else if (file.Name.Equals(KeptReplies.File, comparison))
            {
                replies = (file.Length, file.LastWriteTimeUtc);
                linked |= IsLink(file);
            }
            else if (file.Name.Equals(KeptReplies.RaisesFile, comparison))
            {
                raises = (file.Length, file.LastWriteTimeUtc);
                linked |= IsLink(file);
            }
        }

        return new TaskFiles(owner, replies, linked, raises);
    }

    /// <summary>The last line the task's process wrote of its own before it stopped, cut to 300 characters; null when it wrote none.</summary>
    public string? LastWords(string taskId)
    {
        try
        {
            var last = ReadShared(Path.Combine(Folder(taskId), "driver.out"))
                .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .LastOrDefault();
            return last is null || last.StartsWith("--- ", StringComparison.Ordinal) ? null : last.Length <= 300 ? last : last[..300] + "…";
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The folder the task's steps work in while it is driven. Nothing is looked at: it may not be there.</summary>
    public string Worktree(string taskId) => Driver.WorktreeRootOf(Root, taskId);

    /// <inheritdoc cref="LogIdentity"/>
    public string Identity(string taskId) => LogIdentity.OfFile(Events(taskId).Path);

    /// <summary>The task's address, or its id where it has none that can be read.</summary>
    internal string NameOf(string taskId) => AddressOf(taskId)?.ToString() ?? taskId;

    /// <summary>
    /// The text of summary.md or outcome.md: from the task folder when it is there, otherwise as committed at
    /// <paramref name="commit"/>. Null when neither has it.
    /// </summary>
    public string? Record(string taskId, string fileName, string? commit)
    {
        if (!Records.Contains(fileName))
        {
            throw new ArgumentException($"'{fileName}' is not a task record.", nameof(fileName));
        }

        var path = Path.Combine(Folder(taskId), fileName);
        if (File.Exists(path))
        {
            return IsPlainFile(path) ? ReadShared(path) : null;
        }

        return IsCommit(commit) ? _source.ReadFileAt(commit!, Driver.RecordPath(taskId, fileName)) : null;
    }

    /// <summary>The diff between two commits as text, cut to <see cref="ChangeLimit"/> characters. Null when git cannot produce it.</summary>
    public string? Change(string from, string to)
    {
        var text = Diff(from, to);
        if (text is null)
        {
            return null;
        }

        return text.Length <= ChangeLimit ? text : $"{text[..ChangeLimit]}\n[{text.Length - ChangeLimit} more characters removed]\n";
    }

    /// <summary>The size of the whole change between two commits, however long its text. Null when git cannot produce it.</summary>
    public ChangeSize? Size(string from, string to) => Diff(from, to) is { } diff ? ChangeSize.Of(diff) : null;

    private string? Diff(string from, string to) => IsCommit(from) && IsCommit(to) ? _source.ReadDiff(from, to) : null;

    /// <summary>A file as a commit holds it. Null when the commit does not hold it as a plain file.</summary>
    public string? FileAt(string commit, string path) => IsCommit(commit) ? _source.ReadFileAt(commit, path) : null;

    /// <summary>
    /// The document of the plan a task writes, as <paramref name="commit"/> holds it. <paramref name="from"/> is the
    /// task's base commit, and the rest are as its log records them. Null where it cannot be read.
    /// </summary>
    public WrittenPlan? Plan(string? rewritten, string? writesPlan, string from, string commit) =>
        IsCommit(from) && IsCommit(commit)
        && PlanPath(_source, rewritten, writesPlan, from, commit) is { } path
        && _source.ReadFileAt(commit, path) is { } text
            ? new WrittenPlan(path, text, commit)
            : null;

    /// <summary>
    /// The path of the document of the plan a task writes: the one it rewrites, else the file of the plan's address
    /// that it changed and <paramref name="commit"/> holds. Null where there is none yet.
    /// </summary>
    internal static string? PlanPath(Salon.SourceControl.IRepository repository, string? rewritten, string? writesPlan, string from, string commit) =>
        rewritten
        ?? (Addresses.Parse(writesPlan) is { } plan
            ? repository.PathsChanged(from, commit).FirstOrDefault(path =>
                path.StartsWith($"{Plans.Folder}/", StringComparison.Ordinal)
                && Plans.AddressOf(path[(Plans.Folder.Length + 1)..]) == plan
                && repository.FileExistsAt(commit, path))
            : null);

    /// <summary>Only a full or short hash reaches git, so nothing read from a log can be taken as an option.</summary>
    private static bool IsCommit(string? text) => text is { Length: >= 7 and <= 64 } && text.All(char.IsAsciiHexDigit);

    /// <summary>A link could point anywhere on the machine, so nothing is read through one.</summary>
    private static bool IsLink(string path) => IsLink(Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path));

    internal static bool IsLink(FileSystemInfo entry)
    {
        try
        {
            // Every link is a reparse point, and the attributes come with a listing or the ask whether it is there.
            return (entry.Attributes & FileAttributes.ReparsePoint) != 0 && entry.LinkTarget is not null;
        }
        catch (IOException)
        {
            // Gone or unreadable between being listed and being looked at: not something to read through.
            return true;
        }
    }

    private static bool IsPlainFile(string path) => IsPlainFile(new FileInfo(path));

    internal static bool IsPlainFile(FileInfo file) => file.Exists && !IsLink(file);

    /// <summary>True when the tasks folder, or a folder between it and the repository root, is a link.</summary>
    private bool TasksAreLinked() => TaskListing.Linked(Driver.TasksDirectory(Root), () =>
    {
        for (var folder = Driver.TasksDirectory(Root); folder.Length > Root.Length; folder = Path.GetDirectoryName(folder)!)
        {
            var entry = new DirectoryInfo(folder);
            if (entry.Exists && IsLink(entry))
            {
                return true;
            }
        }

        return false;
    });

    /// <summary>The task's folder; null where it, the tasks folder or one between is a link.</summary>
    internal string? PlainFolder(string taskId) =>
        Folder(taskId) is var folder && !TasksAreLinked() && !TaskListing.Linked(folder, () => IsLink(new DirectoryInfo(folder))) ? folder : null;

    private string Folder(string taskId) =>
        Validator.IsValidTaskId(taskId)
            ? Path.Combine(Driver.TasksDirectory(Root), taskId)
            : throw new ArgumentException($"'{taskId}' is not a task id.", nameof(taskId));

    private static string ReadShared(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
