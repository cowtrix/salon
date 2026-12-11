using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>An approved task's branch is merged into the branch the repository is on, or held with a reason and nothing changed.</summary>
public class MergeBackTests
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

    private static void CommitFile(SimulatedTestRepo repo, string path, string content, string message)
    {
        repo.Write(path, content);
        repo.CommitPath(path, message);
    }

    private static string Head(SimulatedTestRepo repo) => repo.Head();

    /// <summary>The tracked files changed in the main checkout, as git's diff lists them.</summary>
    private static string[] Modified(SimulatedTestRepo repo) =>
        [.. repo.Status().Where(l => l.StartsWith(" M ", StringComparison.Ordinal)).Select(l => l[3..])];

    [Fact]
    public async Task Uncommitted_changes_to_a_file_the_task_changed_hold_the_merge_and_are_kept()
    {
        using var repo = RepoWithIgnoreRules();
        CommitFile(repo, "src/ok.txt", "old\n", "add ok.txt");
        var (driver, task) = await AtGate(repo);
        repo.Write("src/ok.txt", "my work in progress\n");
        var head = Head(repo);

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        var held = Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Equal("main", held.Into);
        Assert.NotEmpty(held.Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));
        Assert.Equal("my work in progress", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")).Trim());
        Assert.Equal(["src/ok.txt"], Modified(repo));
        Assert.Null(repo.UnderWay());
        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.False(result.Merge!.Done);
    }

    [Fact]
    public async Task Uncommitted_changes_to_an_unrelated_file_do_not_stop_the_merge_and_are_kept()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        repo.Write("README.md", "my notes\n");

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.True(result.Merge!.Done);
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Equal(repo.Rev(task.TaskBranch), Head(repo));
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
        Assert.Equal("my notes", File.ReadAllText(Path.Combine(repo.Root, "README.md")).Trim());
        Assert.Equal(["README.md"], Modified(repo));
    }

    [Fact]
    public async Task A_repository_on_no_branch_holds_the_merge()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        repo.DetachHead();
        var head = Head(repo);

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        var held = Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Null(held.Into);
        Assert.Contains("on no branch", held.Reason);
        Assert.Equal(head, Head(repo));
        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.False(result.Merge!.Done);
    }

    [Fact]
    public async Task A_rejected_task_is_not_merged_and_records_no_merge()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var head = Head(repo);

        var result = await driver.DecideAsync(task.TaskId, approve: false);

        Assert.Equal(TaskOutcome.Rejected, result.Outcome);
        Assert.Null(result.Merge);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Equal(head, repo.Rev("main"));
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
    }

    [Fact]
    public async Task A_branch_the_person_merged_by_hand_is_recorded_as_merged_without_a_commit()
    {
        using var repo = RepoWithIgnoreRules();
        CommitFile(repo, "src/ok.txt", "old\n", "add ok.txt");
        var (driver, task) = await AtGate(repo);
        repo.Write("src/ok.txt", "my work in progress\n");
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.RestoreFromHead("src/ok.txt");
        repo.MergeByHand(task.TaskBranch);
        var head = Head(repo);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal(head, Head(repo));
        var merged = repo.Events(task.TaskId).OfType<Merged>().Single();
        Assert.Equal("main", merged.Into);
        Assert.Equal(head, merged.Commit);
    }

    [Fact]
    public async Task A_task_that_is_not_approved_cannot_be_merged()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);

        var atGate = await Assert.ThrowsAsync<SalonSetupException>(() => driver.MergeAsync(task.TaskId));
        await driver.DecideAsync(task.TaskId, approve: false);
        var rejected = await Assert.ThrowsAsync<SalonSetupException>(() => driver.MergeAsync(task.TaskId));

        Assert.Equal(SetupError.NothingToActOn, atGate.Error);
        Assert.Equal(SetupError.NothingToActOn, rejected.Error);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());
    }

    [Fact]
    public async Task Merging_a_merged_task_again_changes_nothing_and_reports_it_merged()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var head = Head(repo);
        var events = repo.Events(task.TaskId).Count;

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal(head, Head(repo));
        Assert.Equal(events, repo.Events(task.TaskId).Count);
    }

    [Fact]
    public async Task Resuming_an_approved_task_neither_merges_nor_records_again()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var head = Head(repo);
        var events = repo.Events(task.TaskId).Count;

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.Equal(head, Head(repo));
        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Single(repo.Events(task.TaskId).OfType<Merged>());
    }

    [Fact]
    public async Task Resuming_an_approved_task_whose_merge_was_held_does_not_try_again()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.CheckOutBranch("main");
        var events = repo.Events(task.TaskId).Count;

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
    }
}
