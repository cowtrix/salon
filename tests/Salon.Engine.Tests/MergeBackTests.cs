using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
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

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task Uncommitted_changes_to_a_file_the_task_changed_hold_the_merge_and_are_kept(string? landAs)
    {
        using var repo = RepoWithIgnoreRules();
        LandingAs(repo, landAs);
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
        Assert.Equal(Head(repo), repo.Events(task.TaskId).OfType<Merged>().Single().Commit);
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
    public async Task A_task_that_is_not_approved_or_is_rejected_is_not_merged_and_cannot_be()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var head = Head(repo);

        var atGate = await Assert.ThrowsAsync<SalonSetupException>(() => driver.MergeAsync(task.TaskId));
        var result = await driver.DecideAsync(task.TaskId, approve: false);
        var rejected = await Assert.ThrowsAsync<SalonSetupException>(() => driver.MergeAsync(task.TaskId));

        Assert.Equal(TaskOutcome.Rejected, result.Outcome);
        Assert.Null(result.Merge);
        Assert.Equal(head, repo.Rev("main"));
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
        Assert.Equal(SetupError.NothingToActOn, atGate.Error);
        Assert.Equal(SetupError.NothingToActOn, rejected.Error);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());
    }

    [Fact]
    public async Task Merging_or_resuming_a_merged_task_again_changes_nothing_and_it_is_reported_merged()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var head = Head(repo);
        var events = repo.Events(task.TaskId).Count;

        var result = await driver.MergeAsync(task.TaskId);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);

        Assert.Equal(head, Head(repo));
        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Single(repo.Events(task.TaskId).OfType<Merged>());
    }

    private static void LandingAs(SimulatedTestRepo repo, string? landAs)
    {
        if (landAs is not null)
        {
            repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { LandAs = landAs });
            repo.Commit($"land by {landAs}");
        }
    }

    private static void Squashing(SimulatedTestRepo repo) => LandingAs(repo, SalonConfig.Squash);

    private static async Task<(Driver Driver, TaskResult Task)> SquashingAtGate(SimulatedTestRepo repo)
    {
        Squashing(repo);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        return (driver, await driver.StartAsync(Direct, new TaskOptions { Description = "Add the ok file" }));
    }

    private static CommitInfo Describe(SimulatedTestRepo repo, string commit) =>
        repo.Source.Open(repo.Root, new Signature("test", "test@localhost")).Describe(commit);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_squashed_task_is_one_commit_on_the_branch_with_the_tasks_title_also_where_the_branch_could_fast_forward(bool branchMovedOn)
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await SquashingAtGate(repo);
        if (branchMovedOn)
        {
            CommitFile(repo, "README.md", "readme, on main\n", "main readme");
        }

        var before = Head(repo);

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.True(result.Merge!.Done);
        var commit = Describe(repo, Head(repo));
        Assert.Equal([before], commit.Parents);
        Assert.EndsWith("] Add the ok file", commit.Subject);
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
        if (branchMovedOn)
        {
            Assert.Equal("readme, on main", repo.Show("main", "README.md"));
        }

        var merged = repo.Events(task.TaskId).OfType<Merged>().Single();
        Assert.True(merged.Squashed);
        Assert.Equal(Head(repo), merged.Commit);
    }

    [Fact]
    public async Task A_conflict_that_no_step_can_resolve_escalates_a_squashed_task_and_leaves_the_branch()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await SquashingAtGate(repo);
        CommitFile(repo, "src/ok.txt", "something else\n", "the other ok.txt");
        var head = Head(repo);

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Contains("Its work conflicts with main in src/ok.txt.", Assert.Single(repo.Events(task.TaskId).OfType<Escalated>()).Reason);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(head, Head(repo));
    }

    [Fact]
    public async Task A_task_squashed_by_hand_is_recorded_as_merged_with_no_commit()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await SquashingAtGate(repo);
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.CheckOutBranch("main");
        var git = repo.Source.Open(repo.Root, new Signature("test", "test@localhost"));
        var byHand = git.CommitAs(repo.Rev(task.TaskBranch), [Head(repo)], new CommitMessage(CommitKind.Change, "Squashed by hand"));
        Assert.Null(git.FastForward(byHand));

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal(byHand, Head(repo));
        Assert.Equal(byHand, repo.Events(task.TaskId).OfType<Merged>().Single().Commit);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_squash_cut_off_before_it_was_recorded_as_merged_is_recorded_at_its_commit_when_merged_again(bool branchMovedOn)
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await SquashingAtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var squash = Head(repo);
        var log = Path.Combine(repo.TasksDirectory, task.TaskId, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log).Where(line => !line.Contains("\"type\":\"merged\"", StringComparison.Ordinal)));
        if (branchMovedOn)
        {
            CommitFile(repo, "src/ok.txt", "changed since\n", "change it since");
        }

        var head = Head(repo);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal(head, Head(repo));
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Equal(squash, repo.Events(task.TaskId).OfType<Merged>().Single().Commit);
    }

    [Fact]
    public async Task A_squash_that_never_reached_the_branch_is_made_anew()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await SquashingAtGate(repo);
        repo.Write("src/ok.txt", "my work in progress\n");
        await driver.DecideAsync(task.TaskId, approve: true);
        Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        File.Delete(Path.Combine(repo.Root, "src", "ok.txt"));
        CommitFile(repo, "README.md", "readme, on main\n", "main readme");
        var head = Head(repo);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal([head], Describe(repo, Head(repo)).Parents);
        Assert.Equal("pass", repo.Show("main", "src/ok.txt"));
    }

    [Fact]
    public async Task With_landAs_merge_a_branch_that_has_not_moved_is_fast_forwarded_to_the_tasks_own_commits()
    {
        using var repo = RepoWithIgnoreRules();
        LandingAs(repo, SalonConfig.Merge);
        var (driver, task) = await AtGate(repo);

        await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Equal(repo.Rev(task.TaskBranch), Head(repo));
        Assert.False(repo.Events(task.TaskId).OfType<Merged>().Single().Squashed);
    }

    [Fact]
    public async Task With_no_landAs_a_task_lands_as_one_commit_also_where_the_branch_could_fast_forward()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var before = Head(repo);

        await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Equal([before], Describe(repo, Head(repo)).Parents);
        Assert.NotEqual(repo.Rev(task.TaskBranch), Head(repo));
        Assert.True(repo.Events(task.TaskId).OfType<Merged>().Single().Squashed);
    }

    private static Workflow Reviewed => Templates.Load("reviewed");

    private static async Task<(Driver Driver, TaskResult Task, FakeProvider Provider)> ReviewedAtGate(SimulatedTestRepo repo, params FakeAttempt[] authors)
    {
        var provider = new FakeProvider(Script(authors));
        var driver = repo.DriverWithChecks(provider);
        return (driver, await driver.StartAsync(Reviewed, new TaskOptions()), provider);
    }

    [Fact]
    public async Task An_approved_task_that_conflicts_with_main_resolves_it_and_is_merged_without_asking_again()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task, provider) = await ReviewedAtGate(repo, Passing, Writes("src/ok.txt", "pass, both ways"));
        CommitFile(repo, "src/ok.txt", "pass, their way\n", "the other ok.txt");

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        Assert.Equal("pass, both ways", repo.Show("main", "src/ok.txt"));
        var events = repo.Events(task.TaskId);
        Assert.Single(events.OfType<GateOpened>());
        var begun = Assert.Single(events.OfType<ConflictBegun>());
        Assert.Equal(("implement", "main"), (begun.StepId, begun.With));
        // The checks and the review run again on what was resolved.
        Assert.Equal(2, events.OfType<StepStarted>().Count(e => e.StepId == "check"));
        Assert.Equal(2, events.OfType<StepStarted>().Count(e => e.StepId == "review"));
        Assert.Contains("## A conflict with `main`", provider.Requests[2].Prompt);
        Assert.DoesNotContain("plan", provider.Requests[2].Prompt.Split("## A conflict with `main`")[1].Split("\n## ")[0]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_merge_already_held_for_a_conflict_is_resolved_when_tried_again(bool byMerge)
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task, _) = await ReviewedAtGate(repo, Passing);
        // Held, as a task is that was approved before salon resolved anything.
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.CheckOutBranch("main");
        CommitFile(repo, "src/ok.txt", "pass, their way\n", "the other ok.txt");
        var later = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, both ways"))));

        var result = byMerge ? await later.MergeAsync(task.TaskId) : await later.ResumeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal("pass, both ways", repo.Show("main", "src/ok.txt"));
        Assert.Single(repo.Events(task.TaskId).OfType<MergeReopened>());
        Assert.Single(repo.Events(task.TaskId).OfType<GateOpened>());
    }

    [Fact]
    public async Task A_conflict_left_unresolved_escalates_naming_the_file_and_the_retried_work_comes_back_to_the_person()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task, _) = await ReviewedAtGate(repo, Passing, Writes("src/other.txt", "other"));
        CommitFile(repo, "src/ok.txt", "pass, their way\n", "the other ok.txt");
        var head = Head(repo);

        var escalated = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Escalated, escalated.Outcome);
        Assert.Contains("src/ok.txt", repo.Events(task.TaskId).OfType<Escalated>().Single().Reason);
        Assert.Equal(head, Head(repo));

        // The retried author leaves the marks again, and the person approves what comes back to them.
        var again = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/other.txt", "another"))));
        Assert.Equal(TaskOutcome.AwaitingGate, (await again.RetryAsync(task.TaskId)).Outcome);
        Assert.Equal(TaskOutcome.Escalated, (await again.DecideAsync(task.TaskId, approve: true)).Outcome);
        var author = new FakeProvider(Script(Writes("src/ok.txt", "pass, both ways")));

        var retried = await repo.DriverWithChecks(author).RetryAsync(task.TaskId);

        Assert.Equal(TaskOutcome.AwaitingGate, retried.Outcome);
        Assert.Single(author.Requests, request => request.StepId == "implement");
        Assert.Equal(head, Head(repo));
    }

    [Fact]
    public async Task A_resolution_that_fails_its_check_until_the_loop_is_used_up_escalates_naming_the_file()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task, _) = await ReviewedAtGate(repo, Passing, Writes("src/ok.txt", "broken, both ways"));
        CommitFile(repo, "src/ok.txt", "pass, their way\n", "the other ok.txt");

        var escalated = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Escalated, escalated.Outcome);
        Assert.Contains("src/ok.txt", repo.Events(task.TaskId).OfType<Escalated>().Single().Reason);
    }

    [Fact]
    public async Task Work_sent_back_after_a_conflict_was_resolved_does_not_escalate_blaming_the_conflict()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task, _) = await ReviewedAtGate(repo, Passing, Writes("src/other.txt", "other"));
        CommitFile(repo, "src/ok.txt", "pass, their way\n", "the other ok.txt");
        await driver.DecideAsync(task.TaskId, approve: true);
        await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, both ways")))).RetryAsync(task.TaskId);

        var sentBack = await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "broken")))).SendBackAsync(task.TaskId, "Something else.");

        Assert.Equal(TaskOutcome.Escalated, sentBack.Outcome);
        Assert.DoesNotContain("src/ok.txt", repo.Events(task.TaskId).OfType<Escalated>().Last().Reason);
    }

    [Fact]
    public async Task Resuming_an_approved_task_whose_merge_was_held_tries_it_again()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.CheckOutBranch("main");

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal(Head(repo), repo.Events(task.TaskId).OfType<Merged>().Single().Commit);
        Assert.Equal("pass", repo.Show("main", "src/ok.txt"));
    }
}
