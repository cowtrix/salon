using System.Text;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// What happened to one plan: an append-only log in the plan's folder of the repository's main checkout, one JSON
/// event per line. Every write is made under a lock of a file beside it.
/// </summary>
public sealed class PlanLog(string repositoryRoot, Address plan)
{
    public const string LockFile = "plan.lock";

    private static readonly UTF8Encoding Utf8 = new(encoderShouldEmitUTF8Identifier: false);

    /// <summary>How long a write waits for another to finish before it gives up.</summary>
    internal static readonly TimeSpan LockWait = TimeSpan.FromSeconds(30);

    public Address Plan => plan;

    public string Directory { get; } = Path.Combine(repositoryRoot, PlanRuns.FolderOf(plan).Replace('/', Path.DirectorySeparatorChar));

    public string File => Path.Combine(Directory, PlanRuns.Log);

    /// <summary>
    /// The events on the log's complete lines. What follows the last line break was cut short and is left out.
    /// Never refused by a write under way.
    /// </summary>
    public IReadOnlyList<PlanEvent> Read()
    {
        byte[] bytes;
        try
        {
            using var stream = new FileStream(File, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            // To the end as it is found: a write may cut a short tail off while this reads.
            using var read = new MemoryStream();
            stream.CopyTo(read);
            bytes = read.ToArray();
        }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException)
        {
            return [];
        }

        return [.. Utf8.GetString(bytes, 0, Array.LastIndexOf(bytes, (byte)'\n') + 1)
            .Split('\n')
            .Where(line => line.Trim().Length > 0)
            .Select(SalonJson.ParsePlanEvent)];
    }

    public PlanState State() => PlanState.Fold(Read());

    /// <summary>The log's size and last write, or null where there is no log: cheap to compare between looks.</summary>
    public (long Length, DateTime Written)? Stamp()
    {
        var info = new FileInfo(File);
        return info.Exists ? (info.Length, info.LastWriteTimeUtc) : null;
    }

    /// <summary>
    /// Decides on the plan's state as no other write can change it, and appends what was decided, numbered and
    /// timed here. Null from <paramref name="decide"/> appends nothing. Throws <see cref="IOException"/> when the
    /// lock is not had in time.
    /// </summary>
    public PlanEvent? Append(TimeProvider time, Func<PlanState, PlanEvent?> decide)
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            FileStream held;
            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                held = new FileStream(Path.Combine(Directory, LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && waited.Elapsed < LockWait)
            {
                Thread.Sleep(20);
                continue;
            }

            try
            {
                var state = PlanState.Fold(Read());
                if (decide(state) is not { } decided)
                {
                    return null;
                }

                var made = decided with { Seq = state.LastSeq + 1, At = time.GetUtcNow() };
                using var stream = new FileStream(File, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);

                // A line cut short by a crash is cut off, as Read leaves it out. Whole lines are never written again.
                var bytes = new byte[stream.Length];
                stream.ReadExactly(bytes);
                stream.SetLength(Array.LastIndexOf(bytes, (byte)'\n') + 1);
                stream.Seek(0, SeekOrigin.End);
                stream.Write(Utf8.GetBytes(SalonJson.SerializePlanEvent(made) + "\n"));
                stream.Flush(flushToDisk: true);
                return made;
            }
            finally
            {
                held.Dispose();
                if (!System.IO.File.Exists(File))
                {
                    Forget();
                }
            }
        }
    }

    /// <summary>A plan nothing has happened to has no folder: one made only to hold the lock is taken away.</summary>
    private void Forget()
    {
        try
        {
            System.IO.File.Delete(Path.Combine(Directory, LockFile));
            System.IO.Directory.Delete(Directory);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}

/// <summary>Approving a plan: the one way a plan comes to have a branch and a log.</summary>
public static class PlanApprovals
{
    /// <summary>
    /// Records the plan as approved, as its document is committed where the repository stands, and cuts its branch
    /// there. Throws <see cref="SalonSetupException"/>, with nothing changed, when the plan may not be approved.
    /// </summary>
    public static PlanApproved Approve(string folder, ISourceControl? sourceControl, Address plan, long budget, IReadOnlyList<string> territory, TimeProvider time) =>
        Approve(SourceRepositories.OpenOrThrow(sourceControl ?? SourceRepositories.Default(), folder), plan, budget, territory, time);

    /// <summary>
    /// Approves the plan with the territory its document names, and with the budget given or else the one the
    /// document names. Throws where the document names no territory, or no budget is given or named.
    /// </summary>
    public static PlanApproved AsWritten(string folder, ISourceControl? sourceControl, Address plan, long? budget, TimeProvider time)
    {
        var repository = SourceRepositories.OpenOrThrow(sourceControl ?? SourceRepositories.Default(), folder);
        var document = PlanFiles.PathsOf(repository.MainRootFolder, plan) is [var path] && repository.ReadFileAt(repository.Head(), path) is { } committed
            ? Plans.Read(plan, committed)
            : null;
        if (document is { Territory: null })
        {
            throw Refused($"Plan {plan} names no territory. Write a line in its document for the paths its tasks may write, as `Territory: src/**, tests/**`, commit it, and approve again.");
        }

        if (document is not null && (budget ?? document.Budget) is null)
        {
            throw Refused($"Plan {plan} names no budget. Give one with --budget <tokens>, or write a line in its document, as `Budget: 2,000,000`.");
        }

        return Approve(repository, plan, budget ?? document?.Budget ?? 0, document?.Territory ?? [], time);
    }

    /// <inheritdoc cref="Approve(string, ISourceControl?, Address, long, IReadOnlyList{string}, TimeProvider)"/>
    public static PlanApproved Approve(IRepository repository, Address plan, long budget, IReadOnlyList<string> territory, TimeProvider time)
    {
        var into = repository.CheckedOutBranch() ?? throw Refused("The repository is on no branch, so a plan has nowhere to land.");
        var head = repository.Head();
        var root = repository.MainRootFolder;
        var plans = PlanFiles.Read(root);
        var needed = PlanRuns.Needed(plan, plans);
        foreach (var path in needed.SelectMany(p => PlanFiles.PathsOf(root, p)).Append(SalonConfig.RelativePath))
        {
            var file = Path.Combine(root, path);
            if (System.IO.File.Exists(file) && !Same(repository.ReadFileAt(head, path), System.IO.File.ReadAllText(file)))
            {
                throw Refused($"{path} has changes that are not committed. A plan is approved as it is committed, since its branch is cut from that.");
            }
        }

        var config = ConfigLoader.Load(root);
        var cleaned = territory.Select(t => t.Trim()).ToList();
        if (PlanRuns.Refusals(plan, plans, budget, cleaned, Policy.ProtectedPaths(config)) is { Count: > 0 } refusals)
        {
            throw Refused($"Plan {plan} is not approved:\n{string.Join("\n", refusals.Select(r => $"- {r}"))}");
        }

        var document = plans.Single(p => p.Address == plan);
        var written = PlanFiles.PathsOf(root, plan).Single();
        var log = new PlanLog(root, plan);
        var made = log.Append(time, state =>
        {
            if (state.Approved)
            {
                throw Refused(state.Declined is null ? $"Plan {plan} is approved already." : $"Plan {plan} was declined, which ended it.");
            }

            try
            {
                // A branch left at this commit by an approval cut off before it was recorded is taken as its own.
                if (!repository.BranchExists(plan.Branch))
                {
                    repository.CreateBranch(plan.Branch, head);
                }
                else if (repository.ResolveBranch(plan.Branch) != head)
                {
                    throw Refused($"There is a branch '{plan.Branch}' already, and not where the repository stands. Rename or delete it and approve again.");
                }
            }
            catch (SourceControlException e)
            {
                throw Refused($"Branch '{plan.Branch}' could not be made for {plan}: {e.Message}");
            }

            return new PlanApproved
            {
                Plan = plan.ToString(),
                Branch = plan.Branch,
                Document = written,
                Base = head,
                Into = into,
                Steps = [.. document.Steps.Select(ApprovedStep.Of)],
                Budget = budget,
                Territory = cleaned,
                By = repository.UserName(),
            };
        });

        return (PlanApproved)made!;
    }

    private static bool Same(string? committed, string onDisk) =>
        committed is not null && committed.TrimStart('\uFEFF').ReplaceLineEndings("\n") == onDisk.TrimStart('\uFEFF').ReplaceLineEndings("\n");

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
