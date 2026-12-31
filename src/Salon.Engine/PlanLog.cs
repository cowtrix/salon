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
    public IReadOnlyList<PlanEvent> Read() => ReadIdentified().Events;

    /// <inheritdoc cref="LogIdentity"/>
    public string Identity() => LogIdentity.OfFile(File);

    /// <summary>The events as <see cref="Read"/> gives them, with the identity of the same bytes; empty where there is no log.</summary>
    public (string Identity, IReadOnlyList<PlanEvent> Events) ReadIdentified()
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
            return ("", []);
        }

        return (LogIdentity.Of(bytes), [.. Utf8.GetString(bytes, 0, Array.LastIndexOf(bytes, (byte)'\n') + 1)
            .Split('\n')
            .Where(line => line.Trim().Length > 0)
            .Select(SalonJson.ParsePlanEvent)]);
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
        var held = Hold();
        try
        {
            TaskListing.Drop();
            var state = PlanState.Fold(Read());
            if (decide(state) is not { } decided)
            {
                return null;
            }

            var made = decided with { Seq = state.LastSeq + 1, At = time.GetUtcNow() };
            // Before any byte, as for a task's log. No build writes a plan's record yet.
            System.IO.File.Delete(Path.Combine(Directory, TaskRecords.FileName));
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

    /// <summary>
    /// Does <paramref name="work"/> while no write to the plan is under way or can begin, and appends nothing: for a
    /// plan that has a log. Throws <see cref="IOException"/> when the lock is not had in time.
    /// </summary>
    public T Between<T>(Func<T> work)
    {
        using var held = Hold();
        return work();
    }

    private FileStream Hold()
    {
        var waited = System.Diagnostics.Stopwatch.StartNew();
        while (true)
        {
            try
            {
                System.IO.Directory.CreateDirectory(Directory);
                return new FileStream(Path.Combine(Directory, LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException && waited.Elapsed < LockWait)
            {
                Thread.Sleep(20);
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

/// <summary>Whose figure a plan was approved with.</summary>
public enum BudgetFrom
{
    /// <summary>The one given with the approval.</summary>
    Approval,

    /// <summary>The document's <c>Budget:</c> line.</summary>
    Document,

    /// <summary>The one worked out from the plan's steps.</summary>
    Steps,
}

/// <summary>A plan approved as its document is written.</summary>
/// <param name="Worked">The budget worked out from the plan's steps, whether or not it is the one used.</param>
public sealed record ApprovalAsWritten(PlanApproved Approved, BudgetFrom From, PlanBudget Worked)
{
    /// <summary>Whose budget was used, and how the worked-out one was reached or why there is none, as lines to say to the person.</summary>
    public IReadOnlyList<string> BudgetAccount() =>
    [
        From switch
        {
            BudgetFrom.Approval => "The budget is the one given at the approval. Worked out from the steps:",
            BudgetFrom.Document => "The budget is the one the document's `Budget:` line names. Worked out from the steps:",
            _ => "The budget is the one worked out from the steps:",
        },
        .. Worked.Account().Select(line => $"  {line}"),
    ];
}

/// <summary>Approving a plan: the one way a plan comes to have a branch and a log.</summary>
public sealed class PlanApprovals(ISourceControl sourceControl, TimeProvider time, TaskArchiveFactory archives, BoardPosts posts)
{
    /// <summary>
    /// Records the plan as approved, as its document is committed where the repository stands, and cuts its branch
    /// there. Throws <see cref="SalonSetupException"/>, with nothing changed, when the plan may not be approved.
    /// </summary>
    public PlanApproved Approve(string folder, Address plan, long budget, IReadOnlyList<string> territory) =>
        Approve(SourceRepositories.OpenOrThrow(sourceControl, folder), plan, budget, territory);

    /// <summary>
    /// Approves the plan with the territory its document names, and with the budget given, else the one the
    /// document names, else the one worked out from its steps. Throws where the document names no territory, or
    /// there is none of the three budgets.
    /// </summary>
    public ApprovalAsWritten AsWritten(string folder, Address plan, long? budget)
    {
        var repository = SourceRepositories.OpenOrThrow(sourceControl, folder);
        RefuseFinished(repository.MainRootFolder, plan);
        var document = PlanFiles.PathsOf(repository.MainRootFolder, plan) is [var path] && repository.ReadFileAt(repository.Head(), path) is { } committed
            ? Plans.Read(plan, committed)
            : null;
        if (document is null)
        {
            // There is nothing to work a budget out from, and the approval says why the plan is refused.
            Approve(repository, plan, budget ?? 0, []);
            throw Refused($"Plan {plan} has no committed document.");
        }

        if (document.Territory is null)
        {
            throw Refused($"Plan {plan} names no territory. Write a line in its document for the paths its tasks may write, as `Territory: src/**, tests/**`, commit it, and approve again.");
        }

        var worked = PlanPricing.Read(repository).Of(document);
        if ((budget ?? document.Budget ?? worked.Total) is not { } used)
        {
            throw Refused($"Plan {plan} has no budget: none is given, its document names none, and none is worked out from its steps.\n{string.Join("\n", worked.Account())}\nGive one at the approval (--budget <weighted tokens>, or the page's Budget field), or write a line in its document, as `Budget: 2,000,000`, and commit it.");
        }

        var from = budget is not null ? BudgetFrom.Approval : document.Budget is not null ? BudgetFrom.Document : BudgetFrom.Steps;
        return new(Approve(repository, plan, used, document.Territory), from, worked);
    }

    /// <inheritdoc cref="Approve(string, Address, long, IReadOnlyList{string})"/>
    /// <remarks>The plans it needs are read as <see cref="CurrentPlans"/> reads them.</remarks>
    public PlanApproved Approve(IRepository repository, Address plan, long budget, IReadOnlyList<string> territory)
    {
        var into = repository.CheckedOutBranch() ?? throw Refused("The repository is on no branch, so a plan has nowhere to land.");
        var head = repository.Head();
        var root = repository.MainRootFolder;
        RefuseFinished(root, plan);
        var current = CurrentPlans.Read(root, () => repository);
        var plans = current.Documents;
        // The checkout's copy of a plan read from its branch is not what is judged, committed or not.
        var branches = current.OnBranches.Select(p => p.Document.Address).ToHashSet();
        var needed = PlanRuns.Needed(plan, plans).Where(p => p == plan || !branches.Contains(p));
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
        List<string> refusals =
        [
            .. PlanRuns.Refusals(plan, plans, budget, cleaned, Policy.ProtectedPaths(config), DraftedPlans.Read(repository)),
            .. current.Refusals(plan, plans),
            .. PlanFiles.PathsOf(root, plan).SelectMany(path => AnsweredOpen.Refusals(plan, System.IO.File.ReadAllText(Path.Combine(root, path)), () => archives.For(root))),
        ];
        if (refusals.Count > 0)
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

        posts.Plan(repository, plan, head, "was approved");
        return (PlanApproved)made!;
    }

    private static void RefuseFinished(string root, Address plan)
    {
        if (PlanFiles.PathsOf(root, plan).FirstOrDefault(PlanFiles.IsFinished) is { } finished)
        {
            throw Refused($"Plan {plan} is finished, and a finished plan is not approved. Its document is {finished}.");
        }

        if (PlanFiles.PathsOf(root, plan).FirstOrDefault(PlanFiles.IsDeclined) is { } declined)
        {
            throw Refused($"Plan {plan} was declined, and a declined plan is not approved. Its document is {declined}.");
        }
    }

    private static bool Same(string? committed, string onDisk) =>
        committed is not null && committed.TrimStart('\uFEFF').ReplaceLineEndings("\n") == onDisk.TrimStart('\uFEFF').ReplaceLineEndings("\n");

    private static SalonSetupException Refused(string why) => new(SetupError.NothingToActOn, why);
}
