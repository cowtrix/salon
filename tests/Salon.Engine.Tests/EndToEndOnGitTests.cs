using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>The questions the end-to-end tests ask of a repository, answered by git.</summary>
internal static class EndToEndGit
{
    public static string Head(this TestRepo repo) => repo.Rev("HEAD");

    public static string Rev(this TestRepo repo, string branch) => repo.Git("rev-parse", branch);

    public static string[] Parents(this TestRepo repo, string rev) => repo.Git("rev-list", "--parents", "-n", "1", rev).Split(' ')[1..];

    public static string SubjectOf(this TestRepo repo, string rev) => repo.Git("log", "-1", "--format=%s", rev);

    public static string[] SubjectsAhead(this TestRepo repo, string branch, string of) =>
        repo.Git("log", "--format=%s", $"{of}..{branch}").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    public static string[] ChangedIn(this TestRepo repo, string rev) =>
        repo.Git("diff-tree", "--no-commit-id", "--name-only", "-r", rev).Split('\n', StringSplitOptions.RemoveEmptyEntries);

    public static string CheckedOutBranch(this TestRepo repo) => repo.Git("rev-parse", "--abbrev-ref", "HEAD");

    public static string? UnderWay(this TestRepo repo) =>
        repo.TryGit("rev-parse", "--quiet", "--verify", "MERGE_HEAD").ExitCode == 0 ? "merge" : null;

    public static string[] UnmergedPaths(this TestRepo repo) =>
        repo.Git("diff", "--name-only", "--diff-filter=U").Split('\n', StringSplitOptions.RemoveEmptyEntries);

    public static void CommitPath(this TestRepo repo, string path, string message)
    {
        repo.Git("add", "--", path);
        repo.Git("commit", "--quiet", "--message", message);
    }

    public static void RestoreFromHead(this TestRepo repo, string path) => repo.Git("checkout", "--quiet", "HEAD", "--", path);

    /// <summary>The working copies apart from the main checkout.</summary>
    public static int WorkingCopyCount(this TestRepo repo) => repo.WorktreeCount() - 1;
}

/// <summary>
/// The driver tests that run a task end to end on git: to the gate, through a failing check, a merge, a conflict, a
/// rejection and a resume. This is that set. The other driver tests run on the simulation, and these are what shows
/// that a task does the same on git.
/// </summary>
// On git because that is what they show.
[Trait("Tier", "process")]
public class EndToEndOnGitTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static TestRepo RepoWithIgnoreRules()
    {
        var repo = new TestRepo();
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "salon.gitignore"), Path.Combine(repo.Root, "docs", "salon", ".gitignore"));
        repo.Commit("ignore run state");
        return repo;
    }

    private static void LandingByMerge(TestRepo repo)
    {
        repo.WriteConfig(TestRepo.DefaultConfig with { LandAs = SalonConfig.Merge });
        repo.Commit("land by merge");
    }

    private static async Task<(Driver Driver, TaskResult Task)> AtGate(TestRepo repo)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        return (driver, await driver.StartAsync(Direct, new TaskOptions()));
    }

    private static void CommitFile(TestRepo repo, string path, string content, string message)
    {
        repo.Write(path, content);
        repo.CommitPath(path, message);
    }

    [Fact]
    public async Task Direct_task_ends_at_the_gate_with_the_work_on_the_task_branch()
    {
        using var repo = new TestRepo();
        var head = repo.Head();

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
        Assert.NotEqual(head, repo.Rev(result.TaskBranch));
        Assert.Equal([head], repo.Parents(repo.Head()));
        Assert.Equal([Catalogue.RelativePath], repo.ChangedIn(repo.Head()));
        Assert.Equal("main", repo.CheckedOutBranch());
        Assert.All(repo.StatusBesidesCatalogue(), line => Assert.StartsWith("?? docs/salon/tasks/", line));
        Assert.True(File.Exists(Path.Combine(repo.Root, "docs", "salon", "tasks", result.TaskId, "task.json")));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task Checks_run_against_the_task_branch()
    {
        using var repo = new TestRepo();

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        var checks = repo.Events(result.TaskId).OfType<CheckResult>().ToList();
        Assert.Equal(["build", "test"], checks.Select(c => c.Name));
        Assert.All(checks, c => Assert.Equal(0, c.ExitCode));
    }

    [Fact]
    public async Task Check_failures_loop_back_until_the_work_passes()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(Script(Failing, Failing, Passing));

        var result = await repo.Driver(provider).StartAsync(Reviewed, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([1, 2], repo.Events(result.TaskId).OfType<LoopIteration>().Where(l => l.From == "check").Select(l => l.Count));
        Assert.Equal([1, 2, 3], provider.Requests.Where(r => r.StepId == "implement").Select(r => r.Attempt));
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task Check_failures_past_the_loop_limit_escalate()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(Script(Failing));

        var result = await repo.Driver(provider).StartAsync(Reviewed, new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(3, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.DoesNotContain(provider.Requests, r => r.StepId == "review");
        Assert.Single(repo.Events(result.TaskId).OfType<Escalated>());
    }

    [Fact]
    public async Task Approving_the_gate_ends_the_task_and_lands_one_commit_on_the_checked_out_branch()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
        var started = repo.Head();

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal(TaskOutcome.Approved, repo.Events(task.TaskId).OfType<TaskFinished>().Single().Outcome);
        Assert.Equal([started], repo.Parents("main"));
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync(task.TaskId, approve: true));
    }

    [Fact]
    public async Task Rejecting_the_gate_ends_the_task_and_merges_nothing()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());
        var started = repo.Head();

        var result = await driver.DecideAsync(task.TaskId, approve: false);

        Assert.Equal(TaskOutcome.Rejected, result.Outcome);
        Assert.Equal(TaskOutcome.Rejected, repo.Events(task.TaskId).OfType<TaskFinished>().Single().Outcome);
        Assert.Equal(started, repo.Rev("main"));
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync(task.TaskId, approve: false));
    }

    [Fact]
    public async Task With_landAs_merge_approving_fast_forwards_the_checked_out_branch_to_the_task_branch()
    {
        using var repo = RepoWithIgnoreRules();
        LandingByMerge(repo);
        var (driver, task) = await AtGate(repo);

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        var tip = repo.Rev(task.TaskBranch);
        Assert.Equal(tip, repo.Rev("main"));
        var merged = Assert.Single(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal("main", merged.Into);
        Assert.Equal(tip, merged.Commit);
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.True(result.Merge!.Done);
        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
        Assert.Empty(repo.StatusBesidesCatalogue());
    }

    [Fact]
    public async Task With_landAs_merge_a_checked_out_branch_that_moved_on_gets_a_merge_commit_with_both_changes()
    {
        using var repo = RepoWithIgnoreRules();
        LandingByMerge(repo);
        var (driver, task) = await AtGate(repo);
        CommitFile(repo, "README.md", "readme, changed on main\n", "change the readme");
        var before = repo.Head();

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        var head = repo.Head();
        Assert.NotEqual(before, head);
        Assert.Equal("salon: [TST-TK-1 merge] into main", repo.SubjectOf("HEAD"));
        Assert.Equal(2, repo.Parents("HEAD").Length);
        Assert.Equal(head, Assert.Single(repo.Events(task.TaskId).OfType<Merged>()).Commit);
        Assert.True(result.Merge!.Done);
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
        Assert.Equal("readme, changed on main", File.ReadAllText(Path.Combine(repo.Root, "README.md")).Trim());
    }

    [Fact]
    public async Task A_conflicting_commit_on_the_checked_out_branch_escalates_a_task_with_no_loop_and_changes_nothing()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        CommitFile(repo, "src/ok.txt", "something else\n", "write ok.txt on main");
        var head = repo.Head();
        var status = repo.StatusBesidesCatalogue();

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Contains("conflicts with main in src/ok.txt", Assert.Single(repo.Events(task.TaskId).OfType<Escalated>()).Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, repo.Head());
        Assert.Equal(status, repo.StatusBesidesCatalogue());
        Assert.Equal("main", repo.CheckedOutBranch());
        Assert.Null(repo.UnderWay());
        Assert.Empty(repo.UnmergedPaths());
        Assert.Equal("something else", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")).Trim());
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task Merging_again_after_the_cause_is_seen_to_merges_and_records_it()
    {
        using var repo = RepoWithIgnoreRules();
        CommitFile(repo, "src/ok.txt", "old\n", "add ok.txt");
        var (driver, task) = await AtGate(repo);
        repo.Write("src/ok.txt", "my work in progress\n");
        await driver.DecideAsync(task.TaskId, approve: true);
        Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        repo.RestoreFromHead("src/ok.txt");

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal("main", repo.Events(task.TaskId).OfType<Merged>().Single().Into);
        Assert.Equal(repo.Head(), repo.Events(task.TaskId).OfType<Merged>().Single().Commit);
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
        Assert.Equal(TaskOutcome.Approved, result.Outcome);
    }

    [Fact]
    public async Task Resuming_after_the_commit_does_not_commit_twice()
    {
        using var repo = new TestRepo();
        var first = repo.Driver(new FakeProvider(Script(Passing)));
        first.Probe = (p, s, _) => p == DriverPoint.AfterCommit && s == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "task" }));
        var orphan = repo.Rev(repo.Branch("task"));

        await repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync("task");

        Assert.Equal(["salon: [TST-TK-1 summary] task task", "salon: [TST-TK-1 implement·1] task task"], repo.SubjectsAhead(repo.Branch("task"), "main"));
        Assert.NotEqual(repo.Rev("main"), orphan);
    }

    [Fact]
    public async Task Resuming_a_task_at_its_gate_changes_nothing()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Templates.Load("direct"), new TaskOptions());
        var before = repo.Events(task.TaskId).Count;

        var provider = new FakeProvider(Script(Passing));
        var resumed = await repo.Driver(provider).ResumeAsync(task.TaskId);

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Equal(before, repo.Events(task.TaskId).Count);
        Assert.Empty(provider.Requests);
    }
}
