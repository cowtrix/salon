using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>A merge is held, and the checkout left as it was, when it would trample something of the person's or merge what was not approved.</summary>
[Trait("Tier", "process")]
public class MergeSafetyTests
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
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        return (driver, await driver.StartAsync(Direct, new TaskOptions()));
    }

    private static async Task<(Driver Driver, TaskResult Task)> ApprovedHeld(TestRepo repo)
    {
        var (driver, task) = await AtGate(repo);
        repo.Git("checkout", "--quiet", "--detach");
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.Git("checkout", "--quiet", "main");
        Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        return (driver, task);
    }

    private static void CommitFile(TestRepo repo, string path, string content, string message)
    {
        repo.Write(path, content);
        repo.Git("add", path);
        repo.Git("commit", "--quiet", "--message", message);
    }

    private static string Head(TestRepo repo) => repo.Git("rev-parse", "HEAD");

    private static void DropEvents(TestRepo repo, string taskId, params string[] types)
    {
        var log = Path.Combine(repo.TasksDirectory, taskId, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log).Where(line => !types.Any(t => line.Contains($"\"type\":\"{t}\"", StringComparison.Ordinal))));
    }

    private static string GitFile(TestRepo repo, string name) => Path.GetFullPath(repo.Git("rev-parse", "--git-path", name), repo.Root);

    [Theory]
    [InlineData("merge", "a merge", "MERGE_HEAD")]
    [InlineData("cherry-pick", "a cherry-pick", "CHERRY_PICK_HEAD")]
    public async Task A_merge_or_pick_the_person_has_under_way_holds_the_merge_and_is_left_exactly_as_it_was(string operation, string named, string marker)
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var initial = Head(repo);
        repo.Git("checkout", "--quiet", "-b", "other");
        CommitFile(repo, "README.md", "readme, the other way\n", "other readme");
        repo.Git("checkout", "--quiet", "main");
        CommitFile(repo, "README.md", "readme, on main\n", "main readme");
        Assert.NotEqual(0, repo.TryGit(operation, "other").ExitCode);
        repo.Write("README.md", "resolved half way\n");
        var markerBefore = File.ReadAllBytes(GitFile(repo, marker));
        var unmerged = repo.Git("ls-files", "--unmerged", "--stage");
        var status = repo.Status();
        var readme = File.ReadAllBytes(Path.Combine(repo.Root, "README.md"));
        var head = Head(repo);
        Assert.NotEmpty(unmerged);
        Assert.NotEqual(initial, head);

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        var held = Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Contains(named, held.Reason);
        Assert.Contains("under way", held.Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.False(result.Merge!.Done);
        Assert.Equal(markerBefore, File.ReadAllBytes(GitFile(repo, marker)));
        Assert.Equal(unmerged, repo.Git("ls-files", "--unmerged", "--stage"));
        Assert.Equal(readme, File.ReadAllBytes(Path.Combine(repo.Root, "README.md")));
        Assert.Equal(status, repo.Status());
        Assert.Equal(head, Head(repo));
    }

    [Fact]
    public async Task A_branch_moved_forward_by_hand_after_approval_is_not_merged()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        var tip = repo.Git("rev-parse", task.TaskBranch);
        var moved = repo.Git("commit-tree", $"{tip}^{{tree}}", "-p", tip, "-m", "by hand");
        repo.Git("update-ref", $"refs/heads/{task.TaskBranch}", moved);
        var head = Head(repo);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.False(result.Merge!.Done);
        Assert.Contains("moved", repo.Events(task.TaskId).OfType<MergeHeld>().Last().Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));
        Assert.Equal(moved, repo.Git("rev-parse", task.TaskBranch));
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
    }

    [Fact]
    public async Task A_branch_reset_back_to_the_branch_it_left_after_approval_is_held_and_not_recorded_as_merged()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        var head = Head(repo);
        repo.Git("update-ref", $"refs/heads/{task.TaskBranch}", head);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.False(result.Merge!.Done);
        Assert.Contains("moved", repo.Events(task.TaskId).OfType<MergeHeld>().Last().Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));
    }

    [Fact]
    public async Task With_autostash_configured_a_dirty_file_the_task_did_not_change_is_kept_and_nothing_is_stashed()
    {
        using var repo = RepoWithIgnoreRules();
        repo.Git("config", "merge.autostash", "true");
        var (driver, task) = await AtGate(repo);
        repo.Write("README.md", "my notes\n");

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.True(result.Merge!.Done);
        Assert.Equal(repo.Git("rev-parse", task.TaskBranch), Head(repo));
        Assert.Equal("my notes", File.ReadAllText(Path.Combine(repo.Root, "README.md")).Trim());
        Assert.Equal("README.md", repo.Git("diff", "--name-only"));
        Assert.Empty(repo.Git("stash", "list"));
    }

    [Fact]
    public async Task With_autostash_configured_a_dirty_file_the_task_changed_holds_the_merge_keeps_the_file_and_stashes_nothing()
    {
        using var repo = RepoWithIgnoreRules();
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

    [Fact]
    public async Task An_approved_task_with_no_merge_in_its_log_is_not_merged_by_resuming_it_but_is_by_merge()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        DropEvents(repo, task.TaskId, "mergeHeld");
        var head = Head(repo);
        var events = repo.Events(task.TaskId).Count;
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());

        await repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));

        var merged = await driver.MergeAsync(task.TaskId);

        Assert.True(merged.Merge!.Done);
        Assert.Equal(repo.Git("rev-parse", task.TaskBranch), Head(repo));
        Assert.Single(repo.Events(task.TaskId).OfType<Merged>());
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
        Assert.Equal(repo.Git("rev-parse", task.TaskBranch), Head(repo));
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
