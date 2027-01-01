using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Host;

namespace Salon.Engine.Tests;

/// <summary>What a landing shows of the work behind it: which tasks are its, and the diff it brings.</summary>
public sealed class LandingShowsTests
{
    private const string Branch = "tst/pl-1";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private static readonly Address One = new("TST", "PL", 1);

    private const string Plan =
        "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} First.\n- [ ] [[c]] {after b} Two.\n- [ ] [[d]] {after c} Three.\n"
        + "- [ ] [[e]] {after d; gate} Second.\n- [ ] [[f]] {after e} Four.\n- [ ] [[g]] {after f; gate} Last.\n";

    [Fact]
    public void A_landing_shows_the_tasks_behind_its_gate_and_none_that_an_earlier_gate_landed()
    {
        using var repo = Approved();
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var from = repo.Head();
        Save(repo, "early-tick", "TST-TK-1");
        Save(repo, "late-tick", "TST-TK-2");

        // Gate b lands a: one task of the plan's log, and one that only the tick names.
        Ran(repo, "early", "TST-TK-3", "a");
        var landed = Ticked(repo, repo.Show(Branch, Document), "a", "TST-TK-1");
        Record(repo, new LandingMerged { Gate = "b", Commit = landed, From = from });

        Ran(repo, "two", "TST-TK-4", "c");
        Ran(repo, "three", "TST-TK-5", "d");
        Ran(repo, "mend", "TST-TK-6");
        var tip = Ticked(repo, repo.Show(Branch, Document), "c", "TST-TK-2");

        // Gate e is written after d alone, and the work of c lands with it.
        Assert.Equal(["TST-PL-1c TST-TK-4", "TST-PL-1c TST-TK-2", "TST-PL-1d TST-TK-5"], Shown(repository, repo, "e", tip));

        // The last gate waits on every step, a among them, which has landed.
        Assert.Equal(["TST-PL-1c TST-TK-4", "TST-PL-1c TST-TK-2", "TST-PL-1d TST-TK-5"], Shown(repository, repo, "g", tip));
    }

    [Fact]
    public void A_merged_step_the_gate_does_not_wait_on_is_shown_there_and_not_again_at_the_next_gate()
    {
        using var repo = Approved();
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var from = repo.Head();
        Save(repo, "hand", "TST-TK-3");

        // Gate b waits on a alone. c is merged on the plan's branch too, and d is ticked by a task of no plan.
        Ran(repo, "one", "TST-TK-1", "a");
        Ran(repo, "two", "TST-TK-2", "c");
        var landed = Ticked(repo, repo.Show(Branch, Document), "d", "TST-TK-3");

        Assert.Equal(["TST-PL-1a TST-TK-1", "TST-PL-1c TST-TK-2", "TST-PL-1d TST-TK-3"], Shown(repository, repo, "b", landed));

        Record(repo, new LandingMerged { Gate = "b", Commit = landed, From = from });
        Ran(repo, "three", "TST-TK-4", "d");

        Assert.Equal(["TST-PL-1d TST-TK-4"], Shown(repository, repo, "e", landed));
    }

    [Fact]
    public void A_step_merged_after_the_landings_commit_is_not_shown_at_that_landing()
    {
        using var repo = Approved();
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        Ran(repo, "one", "TST-TK-1", "a");
        var shown = Ticked(repo, repo.Show(Branch, Document), "a", "TST-TK-1");
        var later = repo.MakeCommit(Branch, new Dictionary<string, string?> { ["src/later.txt"] = "later\n" }, "Later");
        repo.MoveBranch(Branch, later);
        Record(repo, new TaskDispatched { TaskId = "late", Address = "TST-TK-2", Steps = ["c"] });
        Record(repo, new TaskMerged { TaskId = "late", Commit = later });

        // The checks that began before the merge end after it.
        Assert.Equal(["TST-PL-1a TST-TK-1"], Shown(repository, repo, "b", shown));
    }

    [Fact]
    public void A_diff_that_cannot_be_read_gives_none_and_a_long_one_is_counted_whole_and_cut()
    {
        using var repo = Approved();
        var repository = new TaskArchiveTests.GitShaped(repo.Source).Open(repo.Root, new("test", "test@localhost"));
        var log = new PlanLog(repo.Root, One);
        const int Lines = 60_000;
        var landing = Waits(repo, string.Concat(Enumerable.Repeat("line\n", Lines)));

        var diff = PlanLandings.ReadDiff(repository, log, landing)!;

        Assert.Equal(new ChangeSize(1, Lines, 0), diff.Size);
        var whole = repository.ReadDiff(repo.Head(), landing.Commit)!;
        Assert.EndsWith($"\n[{whole.Length - TaskArchive.ChangeLimit} more characters removed]\n", diff.Text);
        Assert.True(diff.Text.Length < TaskArchive.ChangeLimit + 100);

        // The repository has no such commit to take the difference of.
        var unknown = new PlanLanding("b", new string('0', 40));
        Record(repo, new LandingChecked { Gate = unknown.Gate, Commit = unknown.Commit });

        Assert.Null(PlanLandings.ReadDiff(repository, log, unknown));
    }

    [Fact]
    public void The_size_is_read_for_an_approved_landing_after_a_taking_in()
    {
        using var repo = Approved();
        var repository = new TaskArchiveTests.GitShaped(repo.Source).Open(repo.Root, new("test", "test@localhost"));
        var landing = Waits(repo, "one\n");
        Record(repo, new LandingApproved { Gate = landing.Gate, Commit = landing.Commit, By = "test" });
        repo.Write("src/other.txt", "other\n");
        repo.CommitPath("src/other.txt", "Other work");
        var taken = repo.MakeMerge(Branch, repo.Head(), new Dictionary<string, string?>(), "Take in");
        repo.MoveBranch(Branch, taken);
        Record(repo, new BranchTookIn { From = repo.Head(), Commit = taken });

        var diff = PlanLandings.ReadDiff(repository, new PlanLog(repo.Root, One), landing with { Commit = taken })!;

        // What was taken in is not part of what the landing brings.
        Assert.Equal(new ChangeSize(1, 1, 0), diff.Size);
    }

    /// <summary>
    /// The feed's reads are quiet where they fail, and the page's other tests answer for them, so only asking this one
    /// shows that it finds the repository, the plan's log and its source control.
    /// </summary>
    [Fact]
    public async Task The_pages_feed_reads_the_tasks_and_the_diff_of_a_shown_landing()
    {
        using var repo = Approved();
        using var data = new TempFolder();
        Ran(repo, "two", "TST-TK-4", "a");
        var landing = Waits(repo, "one\ntwo\n");
        var feed = new FolderTaskFeed(
            new FixedRepositories(new ListedRepository("sim", repo.Root)), NullLogger<FolderTaskFeed>.Instance, new TaskArchiveTests.GitShaped(repo.Source),
            TestEngine.Of<OutsideMet>(repo.Source), TestEngine.Of<PlanActivityReading>(repo.Source), TimeProvider.System, data.Path,
            TestEngine.Of<SpendingLimitFactory>(repo.Source), folder => new PauseFile(folder), folder => new MergeQueueFile(folder), TestEngine.Of<ReadingRepositoryFactory>(repo.Source), TestEngine.Of<TaskRecordsFactory>(repo.Source), isRepository: Directory.Exists);
        Assert.True(SpinWait.SpinUntil(() => { feed.Refresh(); return feed.Repositories.Count > 0; }, TimeSpan.FromSeconds(30)));

        var tasks = await feed.LandingTasksAsync("sim", One, landing);
        var diff = await feed.LandingDiffAsync("sim", One, landing);

        Assert.Equal(new LandingTask("TST-PL-1a", "TST-TK-4", "two"), Assert.Single(tasks!));
        Assert.Equal(new ChangeSize(1, 2, 0), diff!.Size);
        Assert.Contains("+two", diff.Text);
        Assert.Null(await feed.LandingDiffAsync("sim", One, landing with { Commit = repo.Head() }));
    }

    /// <summary>A landing at gate b of the plan's branch with one more file committed to it.</summary>
    private static PlanLanding Waits(SimulatedTestRepo repo, string content)
    {
        var commit = repo.MakeCommit(Branch, new Dictionary<string, string?> { ["src/work.txt"] = content }, "Work");
        repo.MoveBranch(Branch, commit);
        Record(repo, new LandingChecked { Gate = "b", Commit = commit });
        return new PlanLanding("b", commit);
    }

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        return repo;
    }

    private static void Record(SimulatedTestRepo repo, PlanEvent happened) =>
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => happened);

    /// <summary>A task as its folder keeps it, which is how a tick's address is followed to it.</summary>
    private static void Save(SimulatedTestRepo repo, string taskId, string address)
    {
        var folder = Path.Combine(Driver.TasksDirectory(repo.Root), taskId);
        Directory.CreateDirectory(folder);
        // A folder is listed as a task once it has its workflow and its log.
        File.WriteAllText(Path.Combine(folder, "workflow.json"), "{}");
        File.WriteAllText(Path.Combine(folder, "events.jsonl"), "");
        File.WriteAllText(Path.Combine(folder, "task.json"), TaskInfoJson.Write(new TaskInfo { TaskId = taskId, WorkflowId = "reviewed", TaskBranch = $"salon/{taskId}", Address = address }));
    }

    private static void Ran(SimulatedTestRepo repo, string taskId, string address, params string[] steps)
    {
        Record(repo, new TaskDispatched { TaskId = taskId, Address = address, Steps = steps });
        Record(repo, new TaskMerged { TaskId = taskId, Commit = repo.Head() });
    }

    /// <summary>The plan's branch with the step ticked by the task; its commit.</summary>
    private static string Ticked(SimulatedTestRepo repo, string document, string step, string by)
    {
        var text = Plans.TickBy(One, document, [step], Addresses.Parse(by)!.Value);
        var commit = repo.MakeCommit(Branch, new Dictionary<string, string?> { [Document] = text }, "Tick");
        repo.MoveBranch(Branch, commit);
        return commit;
    }

    private static IEnumerable<string> Shown(SourceControl.IRepository repository, SimulatedTestRepo repo, string gate, string commit)
    {
        Record(repo, new LandingChecked { Gate = gate, Commit = commit });
        var tasks = GateQuoting.LandingTasks(repository, new PlanLog(repo.Root, One), new PlanLanding(gate, commit));
        return tasks!.Select(task => $"{task.Step} {task.Task}");
    }
}
