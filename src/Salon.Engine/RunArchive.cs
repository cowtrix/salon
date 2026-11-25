using System.Security.Cryptography;
using System.Text;
using Salon.Core;

namespace Salon.Engine;

/// <summary>The runs of a repository, for reading only. Nothing here creates a file, a ref or a worktree.</summary>
public sealed class RunArchive
{
    public const int ChangeLimit = 200_000;

    private static readonly string[] Records = ["summary.md", "outcome.md"];

    private readonly Git _git;

    public RunArchive(string repositoryPath) => _git = new Git(Git.FindRoot(repositoryPath));

    public string Root => _git.Root;

    /// <summary>The folders under the runs directory that hold a workflow and an event log.</summary>
    public IReadOnlyList<string> RunIds()
    {
        var runs = Driver.RunsDirectory(Root);
        if (!Directory.Exists(runs) || RunsAreLinked())
        {
            return [];
        }

        return Directory.GetDirectories(runs)
            .Where(d => !IsLink(d) && IsPlainFile(Path.Combine(d, "workflow.json")) && IsPlainFile(Path.Combine(d, "events.jsonl")))
            .Select(d => Path.GetFileName(d)!)
            .Where(Validator.IsValidRunId)
            .Order(StringComparer.Ordinal)
            .ToList();
    }

    public Workflow Workflow(string runId) => SalonJson.ParseWorkflow(ReadShared(Path.Combine(Folder(runId), "workflow.json")));

    public EventStore Events(string runId) => new(Path.Combine(Folder(runId), "events.jsonl"));

    /// <summary>The id of the process driving the run at this moment, or null when none is.</summary>
    public int? DrivenBy(string runId) => RunLock.Driver(Folder(runId))?.ProcessId;

    /// <summary>
    /// A value that stays the same while a run's log only grows and changes when the log is replaced by another:
    /// a hash of its first line. Empty until that line is complete.
    /// </summary>
    public string Identity(string runId)
    {
        const int Limit = 65_536;
        var buffer = new byte[Limit];
        int length;
        try
        {
            using var stream = new FileStream(Events(runId).Path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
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
    /// The text of summary.md or outcome.md: from the run folder when it is there, otherwise as committed at
    /// <paramref name="commit"/>. Null when neither has it.
    /// </summary>
    public string? Record(string runId, string fileName, string? commit)
    {
        if (!Records.Contains(fileName))
        {
            throw new ArgumentException($"'{fileName}' is not a run record.", nameof(fileName));
        }

        var path = Path.Combine(Folder(runId), fileName);
        if (File.Exists(path))
        {
            return IsPlainFile(path) ? ReadShared(path) : null;
        }

        return IsCommit(commit) ? _git.ReadFileAt(commit!, Driver.RecordPath(runId, fileName)) : null;
    }

    /// <summary>The diff between two commits as text, cut to <see cref="ChangeLimit"/> characters. Null when git cannot produce it.</summary>
    public string? Change(string from, string to)
    {
        if (!IsCommit(from) || !IsCommit(to))
        {
            return null;
        }

        var result = Processes.Run("git", ["diff", "--no-color", "--no-ext-diff", "--no-textconv", from, to, "--"], Root);
        if (result.ExitCode != 0)
        {
            return null;
        }

        var text = result.Output;
        return text.Length <= ChangeLimit ? text : $"{text[..ChangeLimit]}\n[{text.Length - ChangeLimit} more characters removed]\n";
    }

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

    /// <summary>True when the runs folder, or a folder between it and the repository root, is a link.</summary>
    private bool RunsAreLinked()
    {
        for (var folder = Driver.RunsDirectory(Root); folder.Length > Root.Length; folder = Path.GetDirectoryName(folder)!)
        {
            if (Directory.Exists(folder) && IsLink(folder))
            {
                return true;
            }
        }

        return false;
    }

    private string Folder(string runId) =>
        Validator.IsValidRunId(runId)
            ? Path.Combine(Driver.RunsDirectory(Root), runId)
            : throw new ArgumentException($"'{runId}' is not a run id.", nameof(runId));

    private static string ReadShared(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
