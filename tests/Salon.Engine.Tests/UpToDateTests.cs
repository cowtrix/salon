using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class UpToDateTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static FakeScript ChangesNothing => Script(new FakeAttempt());

    private static TaskState State(SimulatedTestRepo repo) => TaskState.Fold(repo.Events("r"));

    private static async Task<(SimulatedTestRepo Repo, Driver Driver, TaskResult Task)> Escalated(FakeScript script)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(script));
        var task = await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });
        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        return (repo, driver, task);
    }

    /// <summary>A commit on the branch the repository is on, made after the task started.</summary>
    private static string Since(SimulatedTestRepo repo, string path = "src/since.txt", string content = "since\n")
    {
        repo.Write(path, content);
        repo.Commit("Since the task started");
        return repo.Head();
    }

    [Fact]
    public async Task A_task_that_changed_nothing_takes_the_repositorys_commit_as_base_and_head()
    {
        var (repo, driver, task) = await Escalated(ChangesNothing);
        using var _ = repo;
        var started = State(repo);
        Assert.Equal(started.BaseCommit, started.Head);
        var since = Since(repo);

        var result = await driver.BringUpToDateAsync("r");

        var state = State(repo);
        var brought = Assert.Single(repo.Events("r").OfType<BroughtUpToDate>());
        Assert.Equal((since, since, "test"), (brought.Base, brought.Head, brought.By));
        Assert.Equal(repo.CheckedOutBranch(), brought.With);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal((since, since), (state.BaseCommit, state.Head));
        Assert.Equal(since, repo.Rev(task.TaskBranch));
        Assert.False(state.Finished);
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task The_next_step_works_on_what_it_was_brought_up_to_and_its_change_is_counted_from_there()
    {
        var (repo, _, task) = await Escalated(ChangesNothing);
        using var __ = repo;
        var since = Since(repo);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.BringUpToDateAsync("r");

        var again = await driver.RetryAsync("r");

        var view = TaskView.Build("r", Reviewed, repo.Events("r"), DefaultConfig);
        Assert.Equal(TaskOutcome.AwaitingGate, again.Outcome);
        Assert.Equal("since", repo.Show(task.TaskBranch, "src/since.txt"));
        Assert.Equal(since, view.BaseCommit);
        var changed = repo.Diff(view.BaseCommit!, view.WorkHead!);
        Assert.Contains("src/ok.txt", changed);
        Assert.DoesNotContain("since.txt", changed);
    }

    [Fact]
    public async Task A_step_that_changes_nothing_after_it_was_brought_up_to_date_has_still_changed_nothing()
    {
        var (repo, driver, _) = await Escalated(ChangesNothing);
        using var __ = repo;
        Since(repo);
        await driver.BringUpToDateAsync("r");

        var again = await driver.RetryAsync("r");

        Assert.Equal(TaskOutcome.Escalated, again.Outcome);
        Assert.Contains("changed nothing", repo.Events("r").OfType<StepFinished>().Last(s => s.StepId == "implement").Result);
    }

    [Fact]
    public async Task A_task_with_work_of_its_own_has_the_repositorys_commit_merged_in_and_its_base_is_that_commit()
    {
        var (repo, driver, task) = await Escalated(Script(Failing));
        using var _ = repo;
        var before = State(repo);
        Assert.NotEqual(before.BaseCommit, before.Head);
        var since = Since(repo);

        var result = await driver.BringUpToDateAsync("r");

        var state = State(repo);
        var brought = Assert.Single(repo.Events("r").OfType<BroughtUpToDate>());
        var tip = repo.Rev(task.TaskBranch);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal([before.Head!, since], repo.Parents(tip));
        Assert.Equal((since, tip), (brought.Base, brought.Head));
        Assert.Equal((since, tip), (state.BaseCommit, state.Head));
        Assert.Equal("since", repo.Show(task.TaskBranch, "src/since.txt"));
        var changed = repo.Diff(state.BaseCommit!, state.Head!);
        Assert.Contains("src/ok.txt", changed);
        Assert.DoesNotContain("since.txt", changed);
        Assert.Equal(since, repo.Head());
        Assert.DoesNotContain(repo.Status(), line => line.Contains("src/", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_task_with_work_goes_on_from_the_merge_when_it_is_retried()
    {
        var (repo, _, task) = await Escalated(Script(Failing));
        using var __ = repo;
        Since(repo);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.BringUpToDateAsync("r");
        var merged = repo.Rev(task.TaskBranch);

        var again = await driver.RetryAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, again.Outcome);
        Assert.True(repo.IsAncestor(merged, task.TaskBranch));
        Assert.Equal("since", repo.Show(task.TaskBranch, "src/since.txt"));
    }

    [Fact]
    public async Task A_merge_that_would_conflict_is_not_begun_and_the_task_says_why()
    {
        var (repo, driver, task) = await Escalated(Script(Failing));
        using var _ = repo;
        var before = State(repo);
        Since(repo, "src/ok.txt", "theirs\n");

        var result = await driver.BringUpToDateAsync("r");

        var state = State(repo);
        var held = Assert.Single(repo.Events("r").OfType<UpToDateHeld>());
        Assert.Contains("src/ok.txt", held.Reason);
        Assert.Empty(repo.Events("r").OfType<BroughtUpToDate>());
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal((before.BaseCommit, before.Head), (state.BaseCommit, state.Head));
        Assert.Equal(before.Head, repo.Rev(task.TaskBranch));
        Assert.Equal(held.Reason, state.NotUpToDate);
        var view = TaskView.Build("r", Reviewed, repo.Events("r"), DefaultConfig);
        Assert.Equal(held.Reason, view.NotUpToDate);
        Assert.Contains("Not brought up to date", Desk.Status(view, Reviewed));
    }

    [Fact]
    public async Task What_held_it_is_forgotten_once_it_is_brought_up_to_date_or_run_again()
    {
        var (repo, driver, _) = await Escalated(Script(Failing));
        using var __ = repo;
        Since(repo, "src/ok.txt", "theirs\n");
        await driver.BringUpToDateAsync("r");
        Assert.NotNull(State(repo).NotUpToDate);

        await driver.RetryAsync("r");

        Assert.Null(State(repo).NotUpToDate);
    }

    [Fact]
    public async Task A_task_that_has_everything_already_is_refused_and_nothing_is_recorded()
    {
        var (repo, driver, _) = await Escalated(ChangesNothing);
        using var __ = repo;
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.BringUpToDateAsync("r"));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);

        Since(repo);
        await driver.BringUpToDateAsync("r");
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.BringUpToDateAsync("r"));
        Assert.Single(repo.Events("r").OfType<BroughtUpToDate>());
    }

    [Fact]
    public async Task A_task_with_work_that_holds_the_repositorys_commit_already_is_refused()
    {
        var (repo, driver, _) = await Escalated(Script(Failing));
        using var __ = repo;
        Since(repo);
        await driver.BringUpToDateAsync("r");

        await Assert.ThrowsAsync<SalonSetupException>(() => driver.BringUpToDateAsync("r"));

        Assert.Single(repo.Events("r").OfType<BroughtUpToDate>());
    }

    [Fact]
    public async Task Only_a_task_that_waits_after_escalating_is_brought_up_to_date()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "r" });
        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
        Since(repo);
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.BringUpToDateAsync("r"));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.BringUpToDateAsync("no-such-task"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task One_cut_off_after_the_branch_moved_is_recorded_the_next_time_and_the_branch_is_not_moved_again(bool withWork)
    {
        var (repo, driver, task) = await Escalated(withWork ? Script(Failing) : ChangesNothing);
        using var _ = repo;
        var since = Since(repo);
        await driver.BringUpToDateAsync("r");
        var tip = repo.Rev(task.TaskBranch);
        var log = Path.Combine(task.TaskDirectory, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log)[..^1]);
        Assert.NotEqual(tip, State(repo).Head);

        await driver.BringUpToDateAsync("r");

        var state = State(repo);
        Assert.Single(repo.Events("r").OfType<BroughtUpToDate>());
        Assert.Empty(repo.Events("r").OfType<UpToDateHeld>());
        Assert.Equal((since, tip), (state.BaseCommit, state.Head));
        Assert.Equal(tip, repo.Rev(task.TaskBranch));
    }

    [Fact]
    public async Task One_cut_off_is_recorded_where_the_branch_was_left_though_the_repository_has_moved_since()
    {
        var (repo, driver, task) = await Escalated(ChangesNothing);
        using var _ = repo;
        var since = Since(repo);
        await driver.BringUpToDateAsync("r");
        var log = Path.Combine(task.TaskDirectory, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log)[..^1]);
        var later = Since(repo, "src/later.txt");

        await driver.BringUpToDateAsync("r");

        Assert.Empty(repo.Events("r").OfType<UpToDateHeld>());
        Assert.Equal((since, since), (State(repo).BaseCommit, State(repo).Head));

        await driver.BringUpToDateAsync("r");

        Assert.Equal((later, later), (State(repo).BaseCommit, State(repo).Head));
        Assert.Equal(later, repo.Rev(task.TaskBranch));
    }

    [Fact]
    public async Task A_task_whose_work_is_in_the_repositorys_branch_already_is_refused_and_keeps_its_base()
    {
        var (repo, driver, task) = await Escalated(Script(Failing));
        using var _ = repo;
        var before = State(repo);
        repo.MergeByHand(task.TaskBranch);
        var count = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.BringUpToDateAsync("r"));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(count, repo.Events("r").Count);
        Assert.Equal(before.Head, repo.Rev(task.TaskBranch));
    }

    [Fact]
    public async Task A_repository_on_no_branch_brings_no_task_up_to_date()
    {
        var (repo, driver, task) = await Escalated(ChangesNothing);
        using var _ = repo;
        var before = State(repo);
        Since(repo);
        repo.DetachHead();
        var count = repo.Events("r").Count;

        await Assert.ThrowsAsync<SalonSetupException>(() => driver.BringUpToDateAsync("r"));

        Assert.Equal(count, repo.Events("r").Count);
        Assert.Equal(before.Head, repo.Rev(task.TaskBranch));
    }

    [Fact]
    public async Task A_step_that_changes_nothing_after_work_was_merged_has_not_failed_for_that()
    {
        var (repo, _, _) = await Escalated(Script(Failing));
        using var __ = repo;
        Since(repo);
        var driver = repo.DriverWithChecks(new FakeProvider(ChangesNothing));
        await driver.BringUpToDateAsync("r");

        await driver.RetryAsync("r");

        var again = repo.Events("r").OfType<StepFinished>().Last(s => s.StepId == "implement");
        Assert.True(again.Succeeded);
        Assert.Null(again.Commit);
    }

    [Fact]
    public async Task What_held_it_is_forgotten_when_the_task_is_declined()
    {
        var (repo, driver, _) = await Escalated(Script(Failing));
        using var __ = repo;
        Since(repo, "src/ok.txt", "theirs\n");
        await driver.BringUpToDateAsync("r");

        await driver.GiveUpAsync("r");

        Assert.Null(State(repo).NotUpToDate);
    }

    [Fact]
    public async Task A_branch_moved_by_hand_is_left_alone_and_the_task_says_so()
    {
        var (repo, driver, task) = await Escalated(Script(Failing));
        using var _ = repo;
        var before = State(repo);
        Since(repo);
        var byHand = repo.MakeCommit(before.Head!, new Dictionary<string, string?> { ["src/hand.txt"] = "hand\n" }, "By hand");
        repo.MoveBranch(task.TaskBranch, byHand);

        await driver.BringUpToDateAsync("r");

        var held = Assert.Single(repo.Events("r").OfType<UpToDateHeld>());
        Assert.Contains("moved outside salon", held.Reason);
        Assert.Equal(byHand, repo.Rev(task.TaskBranch));
        Assert.Equal(before.Head, State(repo).Head);
    }

    [Fact]
    public async Task A_merge_by_hand_with_any_message_and_author_is_recorded_though_the_repository_has_moved_since()
    {
        var (repo, driver, task) = await Escalated(Script(Failing));
        using var _ = repo;
        var before = State(repo);
        var since = Since(repo);
        var merge = repo.MakeMerge(before.Head!, since, new Dictionary<string, string?>(), "Merged it myself");
        repo.MoveBranch(task.TaskBranch, merge);
        Since(repo, "src/later.txt");

        await driver.BringUpToDateAsync("r");

        var brought = Assert.Single(repo.Events("r").OfType<BroughtUpToDate>());
        Assert.Equal((since, merge, "test"), (brought.Base, brought.Head, brought.By));
        Assert.Equal((since, merge), (State(repo).BaseCommit, State(repo).Head));
        Assert.Equal(merge, repo.Rev(task.TaskBranch));
        Assert.Empty(repo.Events("r").OfType<UpToDateHeld>());
        Assert.Equal(TaskOutcome.Escalated, State(repo).Outcome);
    }

    [Theory]
    [InlineData("pass, both ways\n")]
    [InlineData(null)]
    public async Task A_conflict_resolved_by_hand_is_recorded_and_a_retry_goes_on_from_it(string? resolved)
    {
        var (repo, _, task) = await Escalated(Script(Failing));
        using var __ = repo;
        var before = State(repo);
        var since = Since(repo, "src/ok.txt", "theirs\n");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var merge = repo.MakeMerge(before.Head!, since, new Dictionary<string, string?> { ["src/ok.txt"] = resolved }, "Resolved");
        repo.MoveBranch(task.TaskBranch, merge);

        await driver.BringUpToDateAsync("r");
        Assert.Equal((since, merge), (State(repo).BaseCommit, State(repo).Head));
        var again = await driver.RetryAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, again.Outcome);
        Assert.True(repo.IsAncestor(merge, task.TaskBranch));
        Assert.Equal(since, TaskView.Build("r", Reviewed, repo.Events("r"), DefaultConfig).BaseCommit);
    }

    [Fact]
    public async Task A_merge_by_hand_with_a_mark_left_is_held_and_names_the_file()
    {
        var (repo, driver, task) = await Escalated(Script(Failing));
        using var _ = repo;
        var before = State(repo);
        var since = Since(repo, "src/ok.txt", "theirs\n");
        var marked = repo.Source.Open(repo.Root, new Signature("A Person", "person@localhost")).MergeMarked(before.Head!, since, TestMessages.Said("Half done"))!;
        repo.MoveBranch(task.TaskBranch, marked);

        await driver.BringUpToDateAsync("r");

        var held = Assert.Single(repo.Events("r").OfType<UpToDateHeld>());
        Assert.Contains("marks of the merge are still in src/ok.txt", held.Reason);
        Assert.Empty(repo.Events("r").OfType<BroughtUpToDate>());
        Assert.Equal((before.BaseCommit, before.Head), (State(repo).BaseCommit, State(repo).Head));
        Assert.Equal(marked, repo.Rev(task.TaskBranch));
    }

    [Theory]
    [InlineData("a plain commit")]
    [InlineData("a commit on top of a merge")]
    [InlineData("a first parent that is not the head")]
    [InlineData("a second parent the repository does not hold")]
    [InlineData("a second parent the task had already")]
    public async Task Anything_but_a_merge_of_the_repositorys_commit_into_the_head_is_held_and_says_the_form(string moved)
    {
        var (repo, driver, task) = await Escalated(Script(Failing));
        using var _ = repo;
        var before = State(repo);
        var head = before.Head!;
        var since = Since(repo);
        var none = new Dictionary<string, string?>();
        var tip = moved switch
        {
            "a plain commit" => repo.MakeCommit(head, new Dictionary<string, string?> { ["src/hand.txt"] = "hand\n" }, "By hand"),
            "a commit on top of a merge" => repo.MakeCommit(repo.MakeMerge(head, since, none, "Merge"), none, "On top"),
            "a first parent that is not the head" => repo.MakeMerge(since, head, none, "Merge"),
            "a second parent the repository does not hold" => repo.MakeMerge(head, repo.MakeCommit(before.BaseCommit!, none, "Aside"), none, "Merge"),
            _ => repo.MakeMerge(head, before.BaseCommit!, none, "Merge"),
        };
        repo.MoveBranch(task.TaskBranch, tip);

        await driver.BringUpToDateAsync("r");

        var held = Assert.Single(repo.Events("r").OfType<UpToDateHeld>());
        Assert.Contains($"Branch {task.TaskBranch} was moved outside salon: it is at {tip[..12]}, and the task expects {head[..12]}.", held.Reason);
        Assert.Contains($"one merge commit whose first parent is {head[..12]} and whose second is a commit that {repo.CheckedOutBranch()} holds and the task did not", held.Reason);
        Assert.Empty(repo.Events("r").OfType<BroughtUpToDate>());
        Assert.Equal((before.BaseCommit, before.Head), (State(repo).BaseCommit, State(repo).Head));
        Assert.Equal(tip, repo.Rev(task.TaskBranch));
    }

    [Fact]
    public async Task The_summary_names_the_base_it_was_brought_up_to()
    {
        var (repo, driver, _) = await Escalated(ChangesNothing);
        using var __ = repo;
        var since = Since(repo);
        await driver.BringUpToDateAsync("r");

        var summary = SummaryWriter.Write(repo.Events("r"), Templates.Load("reviewed"), DefaultConfig, DefaultConfig);

        Assert.Contains($"base: {since}\n", summary);
        Assert.Contains("## Brought up to date", summary);
        Assert.Contains(since[..8], summary[summary.IndexOf("## Brought up to date", StringComparison.Ordinal)..]);
    }
}
