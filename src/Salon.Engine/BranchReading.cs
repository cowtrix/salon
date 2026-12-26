using System.Globalization;
using System.Text.Json;
using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// Serves <see cref="BranchTools"/> for one conversation: it reads the branch of a plan or of a task at its tip and
/// writes nothing to the repository. Only a search copies a tip, into a folder of the conversation that the end of
/// the turn removes.
/// </summary>
internal sealed class BranchReading(string conversation, Func<IRepository> repository)
{
    private const int CommitInName = 12;
    private readonly string _folder = Path.Combine(conversation, "branches");

    // The tips copied in this turn, each added only once its copy is whole and read.
    private readonly Dictionary<string, StepFiles> _copies = new(StringComparer.Ordinal);
    private readonly Lock _gate = new();

    /// <summary>What a turn is given to prepare with: it copies nothing, and disposing it removes the turn's copies.</summary>
    public IDisposable Turn() => new Copies(this);

    public ToolCallResult Call(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken)
    {
        if (select.Count != (tool == BranchTools.Files ? 2 : 3))
        {
            return Refused("That is not how this tool is called.");
        }

        try
        {
            var opened = repository();
            var of = select[0];
            var (branch, refusal) = BranchOf(opened, of);
            if (branch is null)
            {
                return Refused(refusal);
            }

            if (!opened.BranchExists(branch))
            {
                return Refused($"The branch {branch} of {of} is gone, so it cannot be read.");
            }

            var commit = opened.ResolveBranch(branch);
            var answer = tool switch
            {
                BranchTools.Files => List(opened, commit, select[1], cancellationToken),
                BranchTools.Read => Read(opened, commit, select[1], select[2]),
                _ => Search(opened, commit, select[1], select[2], cancellationToken),
            };
            return answer with { Text = $"Branch {branch} at commit {commit}.\n{answer.Text}" };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or SourceControlException or GitException or SalonSetupException)
        {
            return Refused($"The branch could not be read: {e.Message}");
        }
    }

    private static ToolCallResult Refused(string why) => new(why, null, Refused: true);

    /// <summary>The branch that the plan's log, or the task's log, names; or why there is none to read.</summary>
    private static (string? Branch, string Refusal) BranchOf(IRepository opened, string of)
    {
        var unknown = $"There is no plan or task '{(of.Length <= 80 ? of : of[..80])}'. Give a plan's address, a task's address or a task id.";
        var address = Addresses.Parse(of);
        if (address is { Kind: Addresses.Plan } plan)
        {
            var state = new PlanLog(opened.MainRootFolder, plan).State();
            return state switch
            {
                { Approved: true, Branch: { } branch } => (branch, ""),
                { Approved: false } when PlanFiles.PathsOf(opened.MainRootFolder, plan).Count > 0 => (null, $"{of} is not approved, so it has no branch yet."),
                _ => (null, unknown),
            };
        }

        var archive = TaskArchive.OfMain(opened);
        var id = address is { Kind: Addresses.Task } task ? archive.TaskIdOf(task) : archive.TaskIds().FirstOrDefault(known => known == of);
        if (id is null)
        {
            return (null, unknown);
        }

        return TaskState.Fold(archive.Events(id).ReadFrom(0).Events).TaskBranch is { } named
            ? (named, "")
            : (null, $"{of} has not started, so it has no branch yet.");
    }

    private static ToolCallResult List(IRepository opened, string commit, string prefix, CancellationToken cancellationToken)
    {
        // Every path with the prefix is under what stands before its last slash, so no more than that is asked for.
        var folder = prefix[..Math.Max(0, prefix.LastIndexOf('/'))];
        var listed = StepFiles.Names(opened.ListFilesUnder(commit, folder), prefix, cancellationToken);
        return listed with
        {
            Text = $"{listed.Text.TrimEnd()}\nNo file was opened: {BranchTools.Read} refuses one that is over 2 MiB or is not UTF-8 text.",
        };
    }

    private static ToolCallResult Read(IRepository opened, string commit, string path, string part)
    {
        if (!int.TryParse(part, NumberStyles.None, CultureInfo.InvariantCulture, out var number))
        {
            return Refused("Give part as a whole number from 1.");
        }

        return StepFiles.Committed(opened, commit, path, number) ?? Refused($"Give a path listed by {BranchTools.Files}.");
    }

    private ToolCallResult Search(IRepository opened, string commit, string query, string prefix, CancellationToken cancellationToken)
    {
        StepFiles? files;
        lock (_gate)
        {
            if (!_copies.TryGetValue(commit, out files))
            {
                // A turn that was cut off may have left its copies, none of which is known to be whole.
                var copy = Path.Combine(_folder, commit.Length > CommitInName ? commit[..CommitInName] : commit);
                var left = _copies.Count == 0 ? _folder : copy;
                if (!Folders.Discard(left))
                {
                    return Refused($"The branch could not be searched: the folder '{left}', left by an earlier call, could not be removed.");
                }

                opened.Export(commit, copy);
                files = StepFiles.Of(copy, cancellationToken);
                _copies.Add(commit, files);
            }
        }

        return files.Read(ToolCommands.SearchFiles, [query, prefix], cancellationToken);
    }

    private void Remove()
    {
        lock (_gate)
        {
            _copies.Clear();

            // One a process still holds a file in is left for the next search to remove.
            Folders.Discard(_folder);
        }
    }

    private sealed class Copies(BranchReading reading) : IDisposable
    {
        public void Dispose() => reading.Remove();
    }
}
