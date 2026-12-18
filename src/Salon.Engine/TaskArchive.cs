using System.Security.Cryptography;
using System.Text;
using Salon.Core;

namespace Salon.Engine;

/// <summary>The tasks of a repository, for reading only. Nothing here creates a file, a ref or a worktree.</summary>
public sealed class TaskArchive
{
    public const int ChangeLimit = 200_000;

    private static readonly string[] Records = ["summary.md", "outcome.md"];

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

    /// <summary>The folders under the tasks directory that hold a workflow and an event log.</summary>
    public IReadOnlyList<string> TaskIds()
    {
        var tasks = Driver.TasksDirectory(Root);
        if (!Directory.Exists(tasks) || TasksAreLinked())
        {
            return [];
        }

        return Directory.GetDirectories(tasks)
            .Where(d => !IsLink(d) && IsPlainFile(Path.Combine(d, "workflow.json")) && IsPlainFile(Path.Combine(d, "events.jsonl")))
            .Select(d => Path.GetFileName(d)!)
            .Where(Validator.IsValidTaskId)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The id of the task that has an address, however the address's number was written. Null when none has.</summary>
    public string? TaskIdOf(Address address) =>
        TaskIds().FirstOrDefault(id => AddressOf(id) == address);

    /// <summary>
    /// The highest number of a prefix and kind among the addresses the repository's tasks were given, their own and
    /// the plans they write; nought when none has one.
    /// </summary>
    public long HighestAddress(string prefix, string kind) =>
        TaskIds().SelectMany(Given).Where(a => a.Prefix == prefix && a.Kind == kind).Select(a => a.Number).DefaultIfEmpty(0).Max();

    /// <summary>A task's address as its own file gives it. Null for a task that has none, or whose file cannot be read.</summary>
    private Address? AddressOf(string taskId) => Info(taskId) is { } info ? Addresses.Parse(info.Address) : null;

    private IEnumerable<Address> Given(string taskId) =>
        Info(taskId) is { } info ? new[] { info.Address, info.WritesPlan }.Select(Addresses.Parse).OfType<Address>() : [];

    private TaskInfo? Info(string taskId)
    {
        try
        {
            // Read from the root already found: Driver.ReadTaskInfo would ask git for the root again.
            var path = Path.Combine(Driver.TasksDirectory(Root), taskId, "task.json");
            if (!IsPlainFile(path))
            {
                throw new SalonSetupException(SetupError.TaskNotFound, $"Task '{taskId}' was not found.");
            }

            return TaskInfoJson.Read(File.ReadAllText(path));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException or SalonSetupException)
        {
            return null;
        }
    }

    /// <summary>
    /// The saved records of a task named by its id or its address, read without writing anything or loading the
    /// repository's configuration. Throws <see cref="SalonSetupException"/> where there is no such task, or where its
    /// workflow or log is missing or a file of it cannot be read.
    /// </summary>
    public SavedTask Saved(string task)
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
        var log = Saved(id, "events.jsonl", () => Events(id).ReadFrom(0));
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
            ? new SavedTask(id, workflow, info, log.Events)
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

    /// <summary>The id of the process driving the task at this moment, or null when none is.</summary>
    public int? DrivenBy(string taskId) => TaskLock.Driver(Folder(taskId))?.ProcessId;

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

    /// <summary>
    /// A value that stays the same while a task's log only grows and changes when the log is replaced by another:
    /// a hash of its first line. Empty until that line is complete.
    /// </summary>
    public string Identity(string taskId)
    {
        const int Limit = 65_536;
        var buffer = new byte[Limit];
        int length;
        try
        {
            using var stream = new FileStream(Events(taskId).Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            length = stream.ReadAtLeast(buffer, Limit, throwOnEndOfStream: false);
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return "";
        }

        var end = Array.IndexOf(buffer, (byte)'\n', 0, length);
        if (end < 0 && length < Limit)
        {
            return "";
        }

        return Convert.ToHexString(SHA256.HashData(buffer.AsSpan(0, end < 0 ? length : end)));
    }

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
        if (!IsCommit(from) || !IsCommit(to))
        {
            return null;
        }

        var text = _source.ReadDiff(from, to);
        if (text is null)
        {
            return null;
        }

        return text.Length <= ChangeLimit ? text : $"{text[..ChangeLimit]}\n[{text.Length - ChangeLimit} more characters removed]\n";
    }

    /// <summary>A file as a commit holds it. Null when the commit does not hold it as a plain file.</summary>
    public string? FileAt(string commit, string path) => IsCommit(commit) ? _source.ReadFileAt(commit, path) : null;

    /// <summary>Only a full or short hash reaches git, so nothing read from a log can be taken as an option.</summary>
    private static bool IsCommit(string? text) => text is { Length: >= 7 and <= 64 } && text.All(char.IsAsciiHexDigit);

    /// <summary>A link could point anywhere on the machine, so nothing is read through one.</summary>
    private static bool IsLink(string path)
    {
        try
        {
            FileSystemInfo entry = Directory.Exists(path) ? new DirectoryInfo(path) : new FileInfo(path);
            return entry.LinkTarget is not null;
        }
        catch (IOException)
        {
            // Gone or unreadable between being listed and being looked at: not something to read through.
            return true;
        }
    }

    private static bool IsPlainFile(string path) => File.Exists(path) && !IsLink(path);

    /// <summary>True when the tasks folder, or a folder between it and the repository root, is a link.</summary>
    private bool TasksAreLinked()
    {
        for (var folder = Driver.TasksDirectory(Root); folder.Length > Root.Length; folder = Path.GetDirectoryName(folder)!)
        {
            if (Directory.Exists(folder) && IsLink(folder))
            {
                return true;
            }
        }

        return false;
    }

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
