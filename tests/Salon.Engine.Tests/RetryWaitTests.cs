using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class RetryWaitTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    /// <summary>Fails the check without touching the file the awaited task writes.</summary>
    private static readonly FakeAttempt Elsewhere = Writes("src/else.txt", "x");

    private static TaskState State(SimulatedTestRepo repo, string id) => TaskState.Fold(repo.Events(id));

    private static TaskView View(SimulatedTestRepo repo, string id) => TaskView.Build(id, Reviewed, repo.Events(id), DefaultConfig);

    private static Driver DriverOf(SimulatedTestRepo repo, FakeAttempt? attempt = null) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt ?? new FakeAttempt())));

    private static void Commit(SimulatedTestRepo repo, string path, string content)
    {
        repo.Write(path, content);
        repo.Commit($"{path} says {content}");
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Does in this process what the server has a salon command do.</summary>
    private sealed class Following(SimulatedTestRepo repo) : IPlanCommands
    {
        public List<(string TaskId, string After)> Asked { get; } = [];

        public FakeAttempt Attempt { get; init; } = Passing;

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "no"));

        public async Task<CommandOutcome> FollowWaitAsync(string repository, string taskId, string after)
        {
            Asked.Add((taskId, after));
            try
            {
                await DriverOf(repo, Attempt).FollowWaitAsync(taskId, after);
                return new CommandOutcome(true, "");
            }
            catch (SalonSetupException e)
            {
                return new CommandOutcome(false, e.Message);
            }
        }
    }

    private static PlanRunner Server(SimulatedTestRepo repo, IPlanCommands commands, TimeProvider? time = null) =>
        new(new FixedRepositories(new ListedRepository("repo", repo.Root)), commands, sourceControl: repo.Source, time: time);

    /// <summary>"other" (TST-TK-1) waits at its gate; "r" has escalated and waits for it.</summary>
    private static async Task<SimulatedTestRepo> Waiting(FakeAttempt? failed = null, string note = "use what it added")
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        await DriverOf(repo, Passing).StartAsync(Reviewed, new TaskOptions { TaskId = "other" });
        await DriverOf(repo, failed ?? Elsewhere).StartAsync(Reviewed, new TaskOptions { TaskId = "r" });
        Assert.Equal(TaskOutcome.Escalated, State(repo, "r").Outcome);
        await DriverOf(repo).RetryAfterAsync("r", "TST-TK-1", note);
        return repo;
    }

    private static async Task Merge(SimulatedTestRepo repo)
    {
        await DriverOf(repo).DecideAsync("other", approve: true);
        Assert.True(State(repo, "other").IsMerged);
    }

    [Fact]
    public async Task A_waiting_task_is_brought_up_to_date_and_retried_once_with_the_note_when_the_awaited_task_is_merged()
    {
        using var repo = await Waiting();
        var commands = new Following(repo);
        var server = Server(repo, commands);
        await server.RunOnceAsync();
        Assert.Empty(commands.Asked);

        await Merge(repo);
        await server.RunOnceAsync();
        await server.RunOnceAsync();
        await Server(repo, commands).RunOnceAsync();

        Assert.Equal([("r", "TST-TK-1")], commands.Asked);
        var events = repo.Events("r");
        var retried = Assert.Single(events.OfType<Retried>());
        Assert.Equal("use what it added", retried.Note);
        Assert.True(events.ToList().FindIndex(e => e is BroughtUpToDate) < events.ToList().IndexOf(retried));
        Assert.Null(State(repo, "r").WaitsOn);
        Assert.Null(State(repo, "r").WaitEndReason);
    }

    [Fact]
    public async Task A_server_started_after_the_merge_takes_up_the_wait()
    {
        using var repo = await Waiting();
        await Merge(repo);

        await Server(repo, new Following(repo)).RunOnceAsync();

        Assert.Single(repo.Events("r").OfType<Retried>());
    }

    [Fact]
    public async Task An_awaited_task_that_was_archived_is_still_found()
    {
        using var repo = await Waiting();
        await Merge(repo);
        new ArchivedTasks(Path.Combine(repo.Root, ".git", "data")).Set(repo.Root, "other", true);

        await Server(repo, new Following(repo)).RunOnceAsync();

        Assert.Single(repo.Events("r").OfType<Retried>());
    }

    [Fact]
    public async Task A_task_that_has_everything_already_is_still_retried()
    {
        using var repo = await Waiting();
        await Merge(repo);
        await DriverOf(repo).BringUpToDateAsync("r");

        await Server(repo, new Following(repo)).RunOnceAsync();

        Assert.Single(repo.Events("r").OfType<Retried>());
        Assert.Single(repo.Events("r").OfType<BroughtUpToDate>());
    }

    [Fact]
    public async Task A_conflict_retries_nothing_says_why_and_is_not_tried_again()
    {
        using var repo = await Waiting(Failing);
        await Merge(repo);
        var commands = new Following(repo);

        await Server(repo, commands).RunOnceAsync();
        var after = repo.Events("r").Count;
        await Server(repo, commands).RunOnceAsync();

        Assert.Single(commands.Asked);
        Assert.Equal(after, repo.Events("r").Count);
        Assert.Empty(repo.Events("r").OfType<Retried>());
        Assert.Single(repo.Events("r").OfType<UpToDateHeld>());
        var state = State(repo, "r");
        Assert.Equal(TaskOutcome.Escalated, state.Outcome);
        Assert.Null(state.WaitsOn);
        Assert.Contains("TST-TK-1 was merged, but this task could not be brought up to date", state.WaitEndReason);
        Assert.Contains(state.WaitEndReason!, View(repo, "r").WaitEndReason);
        Assert.Contains("It was to be retried after another task, and was not:", Desk.Status(View(repo, "r"), Reviewed));
    }

    [Fact]
    public async Task An_update_held_before_the_wait_was_over_does_not_count_as_the_attempt()
    {
        using var repo = await Waiting();
        Commit(repo, "src/else.txt", "theirs");
        await DriverOf(repo).BringUpToDateAsync("r");
        Assert.NotNull(State(repo, "r").NotUpToDate);
        File.Delete(Path.Combine(repo.Root, "src", "else.txt"));
        repo.Commit("src/else.txt is gone again");
        await Merge(repo);
        var commands = new Following(repo);

        await Server(repo, commands).RunOnceAsync();

        Assert.Single(commands.Asked);
        Assert.Single(repo.Events("r").OfType<Retried>());
        Assert.Null(State(repo, "r").WaitEndReason);
    }

    [Fact]
    public async Task An_approved_task_whose_merge_is_held_is_not_merged_yet()
    {
        using var repo = await Waiting();
        Commit(repo, "src/ok.txt", "in the way");
        await DriverOf(repo).DecideAsync("other", approve: true);
        Assert.False(State(repo, "other").IsMerged);
        var commands = new Following(repo);

        await Server(repo, commands).RunOnceAsync();

        Assert.Empty(commands.Asked);
        Assert.Equal("TST-TK-1", State(repo, "r").WaitsOn);
    }

    [Theory]
    [InlineData("given up")]
    [InlineData("rejected")]
    public async Task A_wait_for_a_task_that_ends_unmerged_is_ended_with_the_reason(string how)
    {
        using var repo = await Waiting();
        if (how == "given up")
        {
            await DriverOf(repo).GiveUpAsync("other");
        }
        else
        {
            await DriverOf(repo).DecideAsync("other", approve: false);
        }

        await Server(repo, new Following(repo)).RunOnceAsync();

        var ended = Assert.Single(repo.Events("r").OfType<WaitEnded>());
        Assert.Equal(("TST-TK-1", "Task TST-TK-1 ended without being merged."), (ended.Address, ended.Reason));
        Assert.Empty(repo.Events("r").OfType<Retried>());
        Assert.Empty(repo.Events("r").OfType<BroughtUpToDate>());
        Assert.Null(State(repo, "r").WaitsOn);
        Assert.Equal(TaskOutcome.Escalated, State(repo, "r").Outcome);
        Assert.Equal(ended.Reason, View(repo, "r").WaitEndReason);
        Assert.Contains(ended.Reason, Desk.Status(View(repo, "r"), Reviewed));
        Assert.Contains(ended.Reason, SummaryWriter.Write(repo.Events("r"), Templates.Load("reviewed"), new SalonConfig()));
    }

    [Fact]
    public void A_task_finished_unapproved_ended_unmerged_and_an_approved_one_with_its_merge_held_did_not()
    {
        var escalated = TaskState.Initial.Apply(new TaskFinished { Outcome = TaskOutcome.Escalated, Seq = 1 });
        var approved = TaskState.Initial.Apply(new TaskFinished { Outcome = TaskOutcome.Approved, Seq = 1 });

        Assert.True(escalated.EndedUnmerged);
        Assert.False(approved.EndedUnmerged);
        Assert.False(approved.IsMerged);
    }

    [Theory]
    [InlineData(typeof(Retried))]
    [InlineData(typeof(WaitSet))]
    [InlineData(typeof(GivenUp))]
    [InlineData(typeof(BudgetRaised))]
    public void The_reason_a_wait_ended_lasts_until_the_task_is_moved_or_waits_again(Type move)
    {
        var ended = TaskState.Initial
            .Apply(new Escalated { StepId = "check", Reason = "limit", Seq = 1 })
            .Apply(new WaitSet { Address = "TST-TK-2", Seq = 2 })
            .Apply(new WaitEnded { Address = "TST-TK-2", Reason = "gone", Seq = 3 });
        Assert.Equal((null, "gone"), (ended.WaitsOn, ended.WaitEndReason));

        TaskEvent made = move.Name switch
        {
            nameof(Retried) => new Retried { StepId = "check", From = "check", Seq = 4 },
            nameof(WaitSet) => new WaitSet { Address = "TST-TK-3", Seq = 4 },
            nameof(GivenUp) => new GivenUp { Seq = 4 },
            _ => new BudgetRaised { Tokens = 10, Seq = 4 },
        };

        Assert.Null(ended.Apply(made).WaitEndReason);
    }

    [Theory]
    [InlineData("retried")]
    [InlineData("declined")]
    [InlineData("waits for another")]
    public async Task A_task_that_changed_since_the_look_is_refused_with_nothing_recorded(string change)
    {
        using var repo = await Waiting();
        await Merge(repo);
        if (change == "retried")
        {
            await DriverOf(repo, Passing).RetryAsync("r");
        }
        else if (change == "declined")
        {
            await DriverOf(repo).GiveUpAsync("r");
        }
        else
        {
            await DriverOf(repo, Elsewhere).StartAsync(Reviewed, new TaskOptions { TaskId = "third" });
            await DriverOf(repo).RetryAfterAsync("r", "TST-TK-3");
        }

        var before = repo.Events("r").Count;

        var outcome = await new Following(repo).FollowWaitAsync("repo", "r", "TST-TK-1");

        Assert.False(outcome.Done);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Fact]
    public async Task A_wait_for_a_task_not_ended_is_refused_by_the_command()
    {
        using var repo = await Waiting();

        var outcome = await new Following(repo).FollowWaitAsync("repo", "r", "TST-TK-1");

        Assert.Equal("Task TST-TK-1 is not merged yet.", outcome.Message);
    }

    [Fact]
    public async Task A_command_that_fails_is_left_for_a_while_before_it_is_run_again()
    {
        using var repo = await Waiting();
        await Merge(repo);
        var clock = new Clock();
        var commands = new Refusing();
        var server = Server(repo, commands, clock);

        await server.RunOnceAsync();
        await server.RunOnceAsync();
        Assert.Equal(1, commands.Asked);

        clock.Now += PlanScheduler.Patience;
        await server.RunOnceAsync();
        Assert.Equal(2, commands.Asked);
    }

    [Fact]
    public async Task One_unreadable_task_or_repository_keeps_no_other_from_being_retried()
    {
        using var repo = await Waiting();
        await Merge(repo);
        await DriverOf(repo, Elsewhere).StartAsync(Reviewed, new TaskOptions { TaskId = "bad" });
        File.WriteAllText(Path.Combine(Driver.TasksDirectory(repo.Root), "bad", "events.jsonl"), "not an event\n");
        var commands = new Following(repo);
        var listed = new FixedRepositories(
            new ListedRepository("gone", Path.Combine(repo.Root, "no-such-folder", Guid.NewGuid().ToString("N"))),
            new ListedRepository("repo", repo.Root));

        await new PlanRunner(listed, commands, sourceControl: repo.Source).RunOnceAsync();

        Assert.Equal([("r", "TST-TK-1")], commands.Asked);
        Assert.Single(repo.Events("r").OfType<Retried>());
    }

    [Fact]
    public async Task A_task_of_a_plan_is_left_to_its_owner()
    {
        using var repo = await Waiting();
        await Merge(repo);
        var log = Path.Combine(Driver.TasksDirectory(repo.Root), "r", "events.jsonl");
        var lines = File.ReadAllLines(log);
        File.WriteAllText(log, "");
        var store = new EventStore(log);
        foreach (var e in lines.Select(SalonJson.ParseEvent))
        {
            store.Append(e is TaskStarted started ? started with { Plan = "TST-PL-1" } : e);
        }

        Assert.NotNull(State(repo, "r").Plan);

        Assert.Empty(new RetryWaits(repo.Root, repo.Source).Due());
    }

    private sealed class Refusing : IPlanCommands
    {
        public int Asked { get; private set; }

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> FollowWaitAsync(string repository, string taskId, string after)
        {
            Asked++;
            return Task.FromResult(new CommandOutcome(false, "no"));
        }
    }
}
