using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A merge is held, and the checkout left as it was, when it would trample something of the person's or merge what was not approved.</summary>
public class MergeSafetyTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static SimulatedTestRepo RepoWithIgnoreRules()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        // The simulation reads only the top .gitignore and has no negation: the run state docs/salon/.gitignore ignores,
        // named file by file, with the summary and the outcome left out as that file leaves them.
        repo.Write(".gitignore", "docs/salon/tasks/*/events.jsonl\ndocs/salon/tasks/*/task.json\ndocs/salon/tasks/*/task.lock\ndocs/salon/tasks/*/replies.lock\ndocs/salon/tasks/*/workflow.json\ndocs/salon/boards/\n");
        repo.Commit("ignore run state");
        return repo;
    }

    private static async Task<(Driver Driver, TaskResult Task)> AtGate(SimulatedTestRepo repo)
    {
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        return (driver, await driver.StartAsync(Direct, new TaskOptions()));
    }

    private static async Task<(Driver Driver, TaskResult Task)> ApprovedHeld(SimulatedTestRepo repo)
    {
        var (driver, task) = await AtGate(repo);
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.CheckOutBranch("main");
        Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        return (driver, task);
    }

    private static void CommitFile(SimulatedTestRepo repo, string path, string content, string message)
    {
        repo.Write(path, content);
        repo.CommitPath(path, message);
    }

    private static string Head(SimulatedTestRepo repo) => repo.Head();

    private static void DropEvents(SimulatedTestRepo repo, string taskId, params string[] types)
    {
        var log = Path.Combine(repo.TasksDirectory, taskId, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log).Where(line => !types.Any(t => line.Contains($"\"type\":\"{t}\"", StringComparison.Ordinal))));
    }

    /// <summary>
    /// A snapshot as text, without the files of the tasks' folders and the task's own branch: a held merge adds its event
    /// to the task's log and its record to the task's branch, which is not what a failed merge-back must leave alone.
    /// Everything else the snapshot holds is compared.
    /// </summary>
    private static string Snapshot(SimulatedTestRepo repo, string taskBranch) =>
        string.Join('\n', repo.TakeSnapshot().Text.Split('\n').Where(line =>
            !line.StartsWith("file docs/salon/tasks/", StringComparison.Ordinal) && !line.StartsWith($"branch-ref {taskBranch} ", StringComparison.Ordinal)));

    [Theory]
    [InlineData("a merge")]
    [InlineData("a cherry-pick")]
    public async Task A_merge_or_pick_the_person_has_under_way_holds_the_merge_and_is_left_exactly_as_it_was(string named)
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var initial = Head(repo);
        var other = repo.MakeCommit(initial, new Dictionary<string, string?> { ["README.md"] = "readme, the other way\n" }, "other readme");
        repo.CreateBranchAt("other", other);
        CommitFile(repo, "README.md", "readme, on main\n", "main readme");
        Assert.Equal(["README.md"], repo.LeaveConflictedMerge("other", named));
        repo.Write("README.md", "resolved half way\n");
        var unmerged = repo.UnmergedPaths();
        var status = repo.Status();
        var readme = File.ReadAllBytes(Path.Combine(repo.Root, "README.md"));
        var head = Head(repo);
        var before = Snapshot(repo, task.TaskBranch);
        Assert.NotEmpty(unmerged);
        Assert.NotEqual(initial, head);
        Assert.Equal(named, repo.UnderWay());

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        var held = Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Contains(named, held.Reason);
        Assert.Contains("under way", held.Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.False(result.Merge!.Done);
        Assert.Equal(named, repo.UnderWay());
        Assert.Equal(unmerged, repo.UnmergedPaths());
        Assert.Equal(readme, File.ReadAllBytes(Path.Combine(repo.Root, "README.md")));
        Assert.Equal(status, repo.Status());
        Assert.Equal(head, Head(repo));
        Assert.Equal(before, Snapshot(repo, task.TaskBranch));
    }

    [Fact]
    public async Task A_branch_moved_forward_by_hand_after_approval_is_not_merged()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        var tip = repo.Rev(task.TaskBranch);
        var moved = repo.MakeCommit(tip, new Dictionary<string, string?>(), "by hand");
        repo.MoveBranch(task.TaskBranch, moved);
        var head = Head(repo);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.False(result.Merge!.Done);
        Assert.Contains("moved", repo.Events(task.TaskId).OfType<MergeHeld>().Last().Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));
        Assert.Equal(moved, repo.Rev(task.TaskBranch));
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
    }

    [Fact]
    public async Task A_branch_reset_back_to_the_branch_it_left_after_approval_is_held_and_not_recorded_as_merged()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        var head = Head(repo);
        repo.MoveBranch(task.TaskBranch, head);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.False(result.Merge!.Done);
        Assert.Contains("moved", repo.Events(task.TaskId).OfType<MergeHeld>().Last().Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));
    }

    [Fact]
    public async Task An_approved_task_with_no_merge_in_its_log_is_not_merged_by_resuming_it_but_is_by_merge()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        DropEvents(repo, task.TaskId, "mergeHeld");
        var head = Head(repo);
        var events = repo.Events(task.TaskId).Count;
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));

        var merged = await driver.MergeAsync(task.TaskId);

        Assert.True(merged.Merge!.Done);
        Assert.Equal(Head(repo), Assert.Single(repo.Events(task.TaskId).OfType<Merged>()).Commit);
        Assert.Equal("pass", repo.Show("main", "src/ok.txt"));
    }

    [Fact]
    public async Task Merging_an_approved_task_whose_outcome_was_never_recorded_settles_it_first_and_main_never_holds_the_branch_without_its_outcome()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        DropEvents(repo, task.TaskId, "outcomeRecorded", "mergeHeld");
        Assert.False(TaskState.Fold(repo.Events(task.TaskId)).OutcomeRecorded);
        var outcome = Salon.Engine.Driver.RecordPath(task.TaskId, "outcome.md");

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.True(TaskState.Fold(repo.Events(task.TaskId)).OutcomeRecorded);
        Assert.Single(repo.Events(task.TaskId).OfType<OutcomeRecorded>());
        Assert.True(repo.BranchHas("main", outcome));
    }

    [Fact]
    public async Task Merging_an_approved_task_declined_after_its_merge_was_held_is_refused_and_merges_nothing()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        await driver.GiveUpAsync(task.TaskId);
        var head = Head(repo);
        var events = repo.Events(task.TaskId).Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.MergeAsync(task.TaskId));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(head, Head(repo));
        Assert.Equal(events, repo.Events(task.TaskId).Count);
    }
}

/// <summary>
/// What stays on real git because it is git's own behaviour: the merge.autostash setting and the stash list. Without
/// the setting the simulation has nothing to stash, so these say nothing there.
/// </summary>
[Trait("Tier", "process")]
public class MergeSafetyGitTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static TestRepo RepoWithIgnoreRules()
    {
        var repo = new TestRepo();
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "salon.gitignore"), Path.Combine(repo.Root, "docs", "salon", ".gitignore"));
        repo.Commit("ignore run state");
        return repo;
    }

    private static async Task<(Driver Driver, TaskResult Task)> AtGate(TestRepo repo)
    {
        var driver = repo.Driver(new FakeProvider(TestRepo.Script(TestRepo.Passing)));
        return (driver, await driver.StartAsync(Direct, new TaskOptions()));
    }

    private static void CommitFile(TestRepo repo, string path, string content, string message)
    {
        repo.Write(path, content);
        repo.Git("add", path);
        repo.Git("commit", "--quiet", "--message", message);
    }

    private static string Head(TestRepo repo) => repo.Git("rev-parse", "HEAD");

    private static void LandingAs(TestRepo repo, string? landAs)
    {
        if (landAs is not null)
        {
            repo.WriteConfig(TestRepo.DefaultConfig with { LandAs = landAs });
            repo.Commit("land by " + landAs);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task With_autostash_configured_a_dirty_file_the_task_did_not_change_is_kept_and_nothing_is_stashed(string? landAs)
    {
        using var repo = RepoWithIgnoreRules();
        LandingAs(repo, landAs);
        repo.Git("config", "merge.autostash", "true");
        var (driver, task) = await AtGate(repo);
        repo.Write("README.md", "my notes\n");

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.True(result.Merge!.Done);
        Assert.True(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
        Assert.Equal("my notes", File.ReadAllText(Path.Combine(repo.Root, "README.md")).Trim());
        Assert.Equal("README.md", repo.Git("diff", "--name-only"));
        Assert.Empty(repo.Git("stash", "list"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task With_autostash_configured_a_dirty_file_the_task_changed_holds_the_merge_keeps_the_file_and_stashes_nothing(string? landAs)
    {
        using var repo = RepoWithIgnoreRules();
        LandingAs(repo, landAs);
        repo.Git("config", "merge.autostash", "true");
        CommitFile(repo, "src/ok.txt", "old\n", "add ok.txt");
        var (driver, task) = await AtGate(repo);
        repo.Write("src/ok.txt", "my work in progress\n");
        var head = Head(repo);

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.False(result.Merge!.Done);
        Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Equal(head, Head(repo));
        Assert.Equal("my work in progress", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")).Trim());
        Assert.Empty(repo.Git("stash", "list"));
        Assert.NotEqual(0, repo.TryGit("rev-parse", "--verify", "--quiet", "MERGE_HEAD").ExitCode);
    }
}
