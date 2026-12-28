using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class InterveningTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static FakeAttempt Tokens(long input) => Passing with { InputTokens = input };

    private static int Count<T>(SimulatedTestRepo repo, string id) where T : TaskEvent => repo.Events(id).OfType<T>().Count();

    private static string Prompt(FakeProvider provider, string step, int attempt) =>
        provider.Requests.Single(r => r.StepId == step && r.Attempt == attempt).Prompt;

    private static void RemoveLastEvents(TaskResult task, int count)
    {
        var log = Path.Combine(task.TaskDirectory, "events.jsonl");
        var lines = File.ReadAllLines(log);
        File.WriteAllLines(log, lines[..^count]);
    }

    private static async Task<(SimulatedTestRepo Repo, Driver Driver, FakeProvider Provider, TaskResult Task)> Escalated(FakeScript? script = null)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var provider = new FakeProvider(script ?? Script(Failing));
        var driver = repo.DriverWithChecks(provider);
        return (repo, driver, provider, await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "r" }));
    }

    [Fact]
    public async Task A_task_whose_loop_is_used_up_escalates_and_waits_with_no_finish_and_no_summary()
    {
        var (repo, driver, provider, task) = await Escalated();
        using var _ = repo;

        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        Assert.Equal(3, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.Single(repo.Events("r").OfType<Escalated>());
        Assert.Empty(repo.Events("r").OfType<TaskFinished>());
        Assert.Empty(repo.Events("r").OfType<SummaryRecorded>());
        Assert.False(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.Null(task.SummaryCommit);
        Assert.Equal(0, repo.WorkingCopyCount());

        var before = repo.Events("r").Count;
        var again = await driver.ResumeAsync("r");

        Assert.Equal(TaskOutcome.Escalated, again.Outcome);
        Assert.Equal(before, repo.Events("r").Count);
        Assert.False(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
    }

    [Fact]
    public async Task A_task_stopped_for_budget_waits_with_no_finish_and_no_summary()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Tokens(100))));

        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 50 });

        Assert.Equal(TaskOutcome.BudgetExceeded, task.Outcome);
        Assert.Empty(repo.Events("r").OfType<TaskFinished>());
        Assert.Empty(repo.Events("r").OfType<SummaryRecorded>());
        Assert.False(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.Equal(TaskOutcome.BudgetExceeded, (await driver.ResumeAsync("r")).Outcome);
        Assert.Single(repo.Events("r").OfType<BudgetExceeded>());
    }

    [Fact]
    public async Task Retry_with_a_note_runs_the_step_the_loop_goes_back_to_with_the_note_and_reaches_the_gate()
    {
        var (repo, driver, provider, _) = await Escalated(Script(Failing, Failing, Failing, Passing));
        using var _ = repo;
        var moved = false;
        driver.Driving = (_, _) => moved = true;

        var result = await driver.RetryAsync("r", "  use the other way  ");

        Assert.True(moved);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var retried = Assert.Single(repo.Events("r").OfType<Retried>());
        Assert.Equal(("implement", "check", "use the other way", "test"), (retried.StepId, retried.From, retried.Note, retried.By));
        var fourth = Prompt(provider, "implement", 4);
        Assert.Contains("use the other way", fourth);
        Assert.Contains("## A note on why this step runs again", fourth);
        Assert.DoesNotContain("A note on why", Prompt(provider, "implement", 3));
        Assert.DoesNotContain("A note on why", provider.Requests.Single(r => r.StepId == "review").Prompt);
        Assert.Equal("pass", repo.Show(repo.Branch("r"), "src/ok.txt"));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task After_a_retry_the_loop_has_its_full_limit_again()
    {
        var (repo, driver, provider, _) = await Escalated();
        using var _ = repo;

        var again = await driver.RetryAsync("r");

        Assert.Equal(TaskOutcome.Escalated, again.Outcome);
        Assert.Equal(6, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.Equal(2, Count<Escalated>(repo, "r"));
        Assert.Equal([1, 2, 1, 2], repo.Events("r").OfType<LoopIteration>().Where(l => l.From == "check").Select(l => l.Count));
        Assert.Empty(repo.Events("r").OfType<TaskFinished>());
        Assert.DoesNotContain("A note on why", provider.Requests.Last(r => r.StepId == "implement").Prompt);
        Assert.Equal(TaskOutcome.Escalated, (await driver.RetryAsync("r", "once more")).Outcome);
        Assert.Equal(9, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.Equal(2, Count<Retried>(repo, "r"));
    }

    [Fact]
    public async Task A_retry_note_reaches_every_later_attempt_and_is_why_only_the_next_one_runs()
    {
        var (repo, driver, provider, _) = await Escalated();
        using var _ = repo;

        await driver.RetryAsync("r", "the note");

        var withNote = provider.Requests.Where(r => r.Prompt.Contains("the note", StringComparison.Ordinal)).ToList();
        Assert.Equal([("implement", 4), ("implement", 5), ("implement", 6)], withNote.Select(r => (r.StepId, r.Attempt)));
        Assert.Equal([4], withNote.Where(r => r.Prompt.Contains("## A note on why this step runs again", StringComparison.Ordinal)).Select(r => r.Attempt));
    }

    [Theory]
    [InlineData("check")]
    [InlineData("review")]
    public async Task Retry_of_a_check_or_review_that_failed_the_work_with_no_loop_runs_the_author_again(string failing)
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var script = Script(failing == "check" ? Failing : Passing, Passing);
        script.Steps["review"] = failing == "review" ? [new FakeAttempt { Succeeded = false, Result = "- not so" }, new FakeAttempt()] : [new FakeAttempt()];
        var driver = repo.DriverWithChecks(new FakeProvider(script));
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        Assert.Equal(TaskOutcome.Escalated, task.Outcome);

        var again = await driver.RetryAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, again.Outcome);
        var retried = Assert.Single(repo.Events("r").OfType<Retried>());
        Assert.Equal(("implement", failing), (retried.StepId, retried.From));
        Assert.Equal(["implement", "check", "review"], repo.Events("r").SkipWhile(e => e is not Retried).OfType<StepStarted>().Select(s => s.StepId));
    }

    [Fact]
    public async Task Retry_of_a_reviewer_that_gave_no_review_with_no_loop_runs_the_reviewer_again()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var script = Script(Passing);
        script.Steps["review"] = [new FakeAttempt { NoAnswer = true }, new FakeAttempt()];
        var provider = new FakeProvider(script);
        var driver = repo.DriverWithChecks(provider);
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        Assert.Equal(TaskOutcome.Escalated, task.Outcome);

        var again = await driver.RetryAsync("r");

        Assert.Equal(TaskOutcome.AwaitingGate, again.Outcome);
        Assert.Equal("review", Assert.Single(repo.Events("r").OfType<Retried>()).StepId);
        Assert.Equal(["implement", "review", "review"], provider.Requests.Select(r => r.StepId));
    }

    [Fact]
    public async Task Retry_of_a_failed_agent_step_with_no_loop_runs_it_again_and_can_reach_the_gate()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing with { Throw = "connection lost" }, Passing));
        var driver = repo.DriverWithChecks(provider);
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        Assert.Equal(TaskOutcome.Escalated, task.Outcome);

        var again = await driver.RetryAsync("r", "go on");

        Assert.Equal(TaskOutcome.AwaitingGate, again.Outcome);
        Assert.Equal([1, 2], provider.Requests.Where(r => r.StepId == "implement").Select(r => r.Attempt));
        Assert.Contains("go on", Prompt(provider, "implement", 2));
        Assert.Equal("implement", Assert.Single(repo.Events("r").OfType<Retried>()).StepId);
    }

    [Fact]
    public async Task Giving_up_finishes_the_task_with_the_outcome_it_waited_with_and_writes_the_summary_then()
    {
        var (repo, driver, _, waiting) = await Escalated();
        using var _ = repo;

        var result = await driver.GiveUpAsync("r", " not worth it ");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        var events = repo.Events("r");
        var givenUp = Assert.Single(events.OfType<GivenUp>());
        Assert.Equal(("not worth it", "test"), (givenUp.Reason, givenUp.By));
        Assert.Equal(TaskOutcome.Escalated, Assert.Single(events.OfType<TaskFinished>()).Outcome);
        Assert.Equal([typeof(GivenUp), typeof(TaskFinished), typeof(SummaryRecorded), typeof(BranchTagged)], events.TakeLast(4).Select(e => e.GetType()));
        Assert.Equal($"salon/declined/{repo.Branch("r")}", Assert.Single(events.OfType<BranchTagged>()).Tag);
        Assert.Contains("stopped: escalated", File.ReadAllText(Path.Combine(waiting.TaskDirectory, "summary.md")));
        Assert.Empty(events.OfType<OutcomeRecorded>());
        Assert.False(repo.BranchHas(repo.Branch("r"), Driver_Record("r")));
    }

    private static string Driver_Record(string id) => Salon.Engine.Driver.RecordPath(id, "summary.md");

    [Fact]
    public async Task Giving_up_a_task_stopped_for_budget_ends_it_as_over_budget()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Tokens(100))));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 50 });

        var result = await driver.GiveUpAsync("r");

        Assert.Equal(TaskOutcome.BudgetExceeded, result.Outcome);
        Assert.Equal(TaskOutcome.BudgetExceeded, Assert.Single(repo.Events("r").OfType<TaskFinished>()).Outcome);
        Assert.Contains("stopped: budget", File.ReadAllText(Path.Combine(result.TaskDirectory, "summary.md")));
    }

    [Fact]
    public async Task A_give_up_cut_off_before_the_task_was_finished_is_finished_by_resuming()
    {
        var (repo, driver, _, waiting) = await Escalated();
        using var _ = repo;
        await driver.GiveUpAsync("r");
        RemoveLastEvents(waiting, 2);
        File.Delete(Path.Combine(waiting.TaskDirectory, "summary.md"));

        var result = await driver.ResumeAsync("r");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(1, Count<TaskFinished>(repo, "r"));
        Assert.Equal(1, Count<SummaryRecorded>(repo, "r"));
        Assert.True(File.Exists(Path.Combine(waiting.TaskDirectory, "summary.md")));
    }

    [Fact]
    public async Task Raising_the_budget_continues_a_task_that_stopped_for_it()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var provider = new FakeProvider(Script(Tokens(100)));
        var driver = repo.DriverWithChecks(provider);
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 50 });

        var result = await driver.RaiseBudgetAsync("r", 51);

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var raised = Assert.Single(repo.Events("r").OfType<BudgetRaised>());
        Assert.Equal((51, "test"), (raised.Tokens, raised.By));
        Assert.Equal(["implement", "review"], provider.Requests.Select(r => r.StepId));
        Assert.Equal(101, TaskState.Fold(repo.Events("r")).Budget);
        Assert.Single(repo.Events("r").OfType<BudgetExceeded>());
        Assert.Single(repo.Events("r").OfType<SummaryRecorded>());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(long.MinValue)]
    [InlineData(49)]
    [InlineData(50)]
    public async Task A_raise_that_is_not_positive_or_leaves_the_budget_at_or_under_what_is_used_is_refused_and_appends_nothing(long tokens)
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Tokens(100))));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 50 });
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("r", tokens));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
        Assert.Equal(TaskOutcome.BudgetExceeded, TaskState.Fold(repo.Events("r")).Outcome);
    }

    [Fact]
    public async Task A_raise_large_enough_to_overflow_the_budget_is_not_taken_as_a_raise_that_clears_it()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Tokens(100))));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 50 });
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("r", long.MaxValue));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
        Assert.Empty(repo.Events("r").OfType<BudgetRaised>());
        Assert.Equal(50, TaskState.Fold(repo.Events("r")).Budget);
        Assert.Equal(TaskOutcome.BudgetExceeded, TaskState.Fold(repo.Events("r")).Outcome);
    }

    [Fact]
    public async Task Send_back_at_a_gate_reruns_the_last_author_with_the_note_and_opens_the_gate_again()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var provider = new FakeProvider(Script(Passing, Writes("src/ok.txt", "pass again")));
        var driver = repo.DriverWithChecks(provider);
        await driver.StartAsync(Late(), new TaskOptions { TaskId = "r" });

        var result = await driver.SendBackAsync("r", " make it shorter ");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var events = repo.Events("r");
        var sent = Assert.Single(events.OfType<GateSentBack>());
        Assert.Equal(("mid", "implement", "make it shorter", "test"), (sent.StepId, sent.BackTo, sent.Note, sent.By));
        Assert.Equal(2, events.OfType<GateOpened>().Count());
        Assert.Equal([1, 2], provider.Requests.Where(r => r.StepId == "implement").Select(r => r.Attempt));
        Assert.Equal("pass again", repo.Show(repo.Branch("r"), "src/ok.txt"));
        Assert.Equal("mid", TaskState.Fold(events).CurrentStep);
        Assert.Empty(events.OfType<SummaryRecorded>());
        var second = Prompt(provider, "implement", 2);
        Assert.Contains("make it shorter", second);
        Assert.Contains("at `mid` sent the work back.", second);
        Assert.Equal([1, 2], provider.Requests.Where(r => r.StepId == "review").Select(r => r.Attempt));
        Assert.Contains("make it shorter", provider.Requests.Last(r => r.StepId == "review").Prompt);
        Assert.DoesNotContain("make it shorter", provider.Requests.First(r => r.StepId == "review").Prompt);
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task A_task_sent_back_twice_and_then_approved_ends_with_its_outcome_and_one_summary_per_gate_opening()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing, Writes("src/ok.txt", "pass again"))));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        var firstSummary = Assert.Single(repo.Events("r").OfType<SummaryRecorded>()).Commit;
        Assert.NotNull(firstSummary);

        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.SendBackAsync("r", "one")).Outcome);

        // The summary is written again when the gate opens again.
        var summaries = repo.Events("r").OfType<SummaryRecorded>().ToList();
        Assert.Equal(2, summaries.Count);
        Assert.NotEqual(firstSummary, summaries[1].Commit);
        Assert.Equal(repo.Rev(repo.Branch("r")), summaries[1].Commit);
        Assert.True(repo.BranchHas(repo.Branch("r"), Driver_Record("r")));
        await driver.SendBackAsync("r", "two");

        var result = await driver.DecideAsync("r", approve: true);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal(2, Count<GateSentBack>(repo, "r"));
        Assert.Equal(3, Count<GateOpened>(repo, "r"));
        Assert.Equal(3, Count<SummaryRecorded>(repo, "r"));
        Assert.Single(repo.Events("r").OfType<OutcomeRecorded>());
        Assert.Equal(TaskOutcome.Approved, Assert.Single(repo.Events("r").OfType<TaskFinished>()).Outcome);
    }

    [Fact]
    public async Task Send_back_to_a_named_earlier_step_reruns_from_there()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing));
        var driver = repo.DriverWithChecks(provider);
        await driver.StartAsync(Late(), new TaskOptions { TaskId = "r" });

        var result = await driver.SendBackAsync("r", "look again", to: "review");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("review", Assert.Single(repo.Events("r").OfType<GateSentBack>()).BackTo);
        Assert.Equal(1, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.Equal([1, 2], provider.Requests.Where(r => r.StepId == "review").Select(r => r.Attempt));
        Assert.Contains("look again", Prompt(provider, "review", 2));
    }

    [Fact]
    public async Task Send_back_by_default_goes_to_the_last_author_before_the_gate_not_the_first()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [Passing], ["polish"] = [Writes("src/polish.txt", "shine")] } });
        var driver = repo.DriverWithChecks(provider);
        var workflow = Late() with
        {
            Steps =
            [
                Direct.Steps[0],
                new Step { Id = "polish", Kind = StepKind.Author, Role = "Polish it.", Model = "strong", WriteScope = ["src/**"] },
                Direct.Steps[1],
                Direct.Steps[2] with { Verifies = ["implement", "polish"] },
                .. Late().Steps.Skip(3),
            ],
        };
        await driver.StartAsync(workflow, new TaskOptions { TaskId = "r" });

        await driver.SendBackAsync("r", "again");

        Assert.Equal("polish", Assert.Single(repo.Events("r").OfType<GateSentBack>()).BackTo);
        Assert.Equal([1], provider.Requests.Where(r => r.StepId == "implement").Select(r => r.Attempt));
        Assert.Equal([1, 2], provider.Requests.Where(r => r.StepId == "polish").Select(r => r.Attempt));
    }

    [Fact]
    public async Task Send_back_to_a_check_step_is_allowed()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Late(), new TaskOptions { TaskId = "r" });

        var result = await driver.SendBackAsync("r", "run the checks again", to: "check");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([1, 2], repo.Events("r").OfType<StepFinished>().Where(f => f.StepId == "check").Select(f => f.Attempt));
    }

    private static Workflow Late() => Direct with
    {
        Steps =
        [
            .. Direct.Steps.Take(3),
            new Step { Id = "mid", Kind = StepKind.HumanGate },
            new Step { Id = "late", Kind = StepKind.Check, Checks = ["build"] },
            Direct.Steps[3],
        ],
    };

    [Theory]
    [InlineData("approve")]
    [InlineData("mid")]
    [InlineData("nowhere")]
    [InlineData("")]
    public async Task Send_back_to_a_gate_the_gate_itself_or_a_step_that_is_not_there_is_refused_and_appends_nothing(string to)
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Late(), new TaskOptions { TaskId = "r" });
        await driver.DecideAsync("r", approve: true);
        Assert.Equal("approve", TaskState.Fold(repo.Events("r")).CurrentStep);
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.SendBackAsync("r", "back", to));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Contains(to.Length == 0 ? "''" : $"'{to}'", refused.Message);
        Assert.Equal(before, repo.Events("r").Count);
        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
    }

    [Fact]
    public async Task Send_back_from_the_second_gate_may_go_to_a_step_before_the_first()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing));
        var driver = repo.DriverWithChecks(provider);
        await driver.StartAsync(Late(), new TaskOptions { TaskId = "r" });
        await driver.DecideAsync("r", approve: true);

        var result = await driver.SendBackAsync("r", "again", to: "implement");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("mid", TaskState.Fold(repo.Events("r")).CurrentStep);
        Assert.Equal([1, 2], provider.Requests.Where(r => r.StepId == "implement").Select(r => r.Attempt));
    }

    [Fact]
    public async Task Send_back_from_a_middle_gate_defaults_to_the_last_author_before_it_and_does_not_write_a_summary()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Late(), new TaskOptions { TaskId = "r" });
        Assert.Equal("mid", TaskState.Fold(repo.Events("r")).CurrentStep);

        var result = await driver.SendBackAsync("r", "not yet");

        Assert.Equal("implement", Assert.Single(repo.Events("r").OfType<GateSentBack>()).BackTo);
        Assert.Equal("mid", TaskState.Fold(repo.Events("r")).CurrentStep);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Empty(repo.Events("r").OfType<SummaryRecorded>());
    }

    [Fact]
    public async Task A_gate_with_no_author_before_it_cannot_send_work_back_by_default()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var gateFirst = Direct with { Steps = [new Step { Id = "ask", Kind = StepKind.HumanGate }, Direct.Steps[3] with { Id = "approve" }] };
        await driver.StartAsync(gateFirst, new TaskOptions { TaskId = "r" });
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.SendBackAsync("r", "back"));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Contains("nowhere to send the work back to", refused.Message);
        Assert.Equal(before, repo.Events("r").Count);
    }

    [Theory]
    [InlineData("   ")]
    public async Task Send_back_needs_a_note_and_appends_nothing_without_one(string note)
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.SendBackAsync("r", note));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
    }

    public static TheoryData<string, string> WrongMoves()
    {
        string[] situations = ["gate", "escalated", "budget", "approved", "given up", "stalled"];
        string[] moves = ["send back", "retry", "raise", "give up"];
        var allowed = new HashSet<(string, string)> { ("gate", "send back"), ("gate", "give up"), ("escalated", "retry"), ("escalated", "give up"), ("budget", "raise"), ("budget", "give up"), ("stalled", "give up") };
        var data = new TheoryData<string, string>();
        foreach (var situation in situations)
        {
            foreach (var move in moves.Where(m => !allowed.Contains((situation, m))))
            {
                data.Add(situation, move);
            }
        }

        return data;
    }

    private static async Task<(SimulatedTestRepo Repo, Driver Driver)> Arrange(string situation)
    {
        var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(situation == "budget" ? Script(Tokens(100)) : situation is "escalated" or "given up" ? Script(Failing) : Script(Passing)));
        var workflow = situation is "escalated" or "given up" ? Reviewed : Direct;
        var task = await driver.StartAsync(workflow, new TaskOptions { TaskId = "r", Budget = situation == "budget" ? 50 : null });
        switch (situation)
        {
            case "approved":
                await driver.DecideAsync("r", approve: true);
                break;
            case "given up":
                await driver.GiveUpAsync("r");
                break;
            case "stalled":
                File.WriteAllLines(Path.Combine(task.TaskDirectory, "events.jsonl"), File.ReadAllLines(Path.Combine(task.TaskDirectory, "events.jsonl"))[..3]);
                break;
        }

        return (repo, driver);
    }

    [Theory]
    [MemberData(nameof(WrongMoves))]
    public async Task A_move_from_a_state_it_does_not_belong_to_throws_and_appends_nothing(string situation, string move)
    {
        var (repo, driver) = await Arrange(situation);
        using var _ = repo;
        var before = File.ReadAllText(Path.Combine(repo.TasksDirectory, "r", "events.jsonl"));

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => move switch
        {
            "send back" => driver.SendBackAsync("r", "a note"),
            "retry" => driver.RetryAsync("r", "a note"),
            "raise" => driver.RaiseBudgetAsync("r", 1_000_000),
            _ => driver.GiveUpAsync("r", "enough"),
        });

        Assert.Contains(refused.Error, new[] { SetupError.NoOpenGate, SetupError.NothingToActOn });
        Assert.Equal(before, File.ReadAllText(Path.Combine(repo.TasksDirectory, "r", "events.jsonl")));
    }

    [Fact]
    public async Task A_move_on_a_task_that_is_not_there_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));

        foreach (var move in new Func<Task>[] { () => driver.SendBackAsync("none", "n"), () => driver.RetryAsync("none"), () => driver.RaiseBudgetAsync("none", 5), () => driver.GiveUpAsync("none") })
        {
            Assert.Equal(SetupError.TaskNotFound, (await Assert.ThrowsAsync<SalonSetupException>(move)).Error);
        }
    }

    [Fact]
    public async Task Send_back_on_a_branch_moved_outside_salon_is_refused_appends_nothing_and_can_be_made_again()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Late(), new TaskOptions { TaskId = "r" });
        var head = repo.Rev(task.TaskBranch);
        var before = repo.Events("r").Count;
        repo.MoveBranch(task.TaskBranch, repo.Rev("main"));

        await Assert.ThrowsAsync<GitException>(() => driver.SendBackAsync("r", "again"));

        Assert.Equal(before, repo.Events("r").Count);
        repo.MoveBranch(task.TaskBranch, head);
        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.SendBackAsync("r", "again")).Outcome);
    }

    [Fact]
    public async Task Send_back_after_a_summary_commit_that_was_cut_off_before_its_event_is_made_like_a_decision_is()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r" });
        RemoveLastEvents(task, 1);

        var result = await driver.SendBackAsync("r", "again");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Theory]
    [InlineData("send back")]
    [InlineData("retry")]
    [InlineData("raise")]
    [InlineData("give up")]
    public async Task A_move_on_a_task_that_is_being_driven_is_refused_as_busy_and_changes_nothing(string move)
    {
        var situation = move switch { "send back" => "gate", "retry" => "escalated", "raise" => "budget", _ => "escalated" };
        var (repo, driver) = await Arrange(situation);
        using var _ = repo;
        var folder = Path.Combine(repo.TasksDirectory, "r");
        var before = File.ReadAllText(Path.Combine(folder, "events.jsonl"));

        using (TaskLock.Take(folder, "r"))
        {
            File.WriteAllText(Path.Combine(folder, "events.jsonl"), "");

            var refused = await Assert.ThrowsAsync<SalonSetupException>(() => move switch
            {
                "send back" => driver.SendBackAsync("r", "n"),
                "retry" => driver.RetryAsync("r"),
                // An owner's raise, which is not kept as the person's is.
                "raise" => driver.RaiseStoppedBudgetAsync("r", 1_000_000),
                _ => driver.GiveUpAsync("r"),
            });

            Assert.Equal(SetupError.TaskBusy, refused.Error);
            Assert.Contains($"process {Environment.ProcessId}", refused.Message);
        }

        File.WriteAllText(Path.Combine(folder, "events.jsonl"), before);
    }

    [Fact]
    public async Task The_lock_is_released_after_a_move_so_that_the_next_one_can_be_made()
    {
        var (repo, driver, _, _) = await Escalated();
        using var _ = repo;

        await driver.RetryAsync("r");
        var given = await driver.GiveUpAsync("r");

        Assert.Equal(TaskOutcome.Escalated, given.Outcome);
        Assert.Null(TaskLock.Driver(Path.Combine(repo.TasksDirectory, "r")));
    }

    [Fact]
    public async Task A_task_that_was_retried_and_then_given_up_has_one_of_each_in_order()
    {
        var (repo, driver, _, _) = await Escalated();
        using var _ = repo;

        await driver.RetryAsync("r", "n");
        await driver.GiveUpAsync("r");

        var kinds = repo.Events("r").Select(e => e.GetType()).Where(t => t == typeof(Retried) || t == typeof(GivenUp) || t == typeof(TaskFinished)).ToList();
        Assert.Equal([typeof(Retried), typeof(GivenUp), typeof(TaskFinished)], kinds);
    }

    [Fact]
    public async Task A_give_up_that_was_cut_off_is_not_undone_by_a_retry_and_resuming_finishes_the_task()
    {
        var (repo, driver, provider, waiting) = await Escalated();
        using var _ = repo;
        await driver.GiveUpAsync("r");
        RemoveLastEvents(waiting, 3);
        var before = repo.Events("r").Count;
        var requests = provider.Requests.Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RetryAsync("r"));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
        Assert.Empty(repo.Events("r").OfType<TaskFinished>());
        Assert.Equal(requests, provider.Requests.Count);

        var resumed = await driver.ResumeAsync("r");

        Assert.Equal(TaskOutcome.Escalated, resumed.Outcome);
        Assert.Equal(1, Count<TaskFinished>(repo, "r"));
        Assert.Empty(repo.Events("r").OfType<Retried>());
    }

    [Fact]
    public async Task A_retried_step_that_has_no_loop_is_shown_its_own_failure_not_an_earlier_loop_back()
    {
        var workflow = Reviewed with
        {
            Steps =
            [
                Reviewed.Steps[0], Reviewed.Steps[1],
                new Step { Id = "docs", Kind = StepKind.Author, Role = "Write the docs.", Model = "strong", WriteScope = ["notes/**"] },
                Reviewed.Steps[1] with { Id = "check-docs" },
                Reviewed.Steps[2] with { Verifies = ["implement", "docs"] }, Reviewed.Steps[3],
            ],
            Loops = [Reviewed.Loops[0]],
        };
        var script = new FakeScript
        {
            Steps =
            {
                ["implement"] = [Failing, Passing],
                ["docs"] = [new FakeAttempt { Succeeded = false, Result = "docs broke because X" }, Writes("notes/a.md", "ok")],
            },
        };
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(script);
        var driver = repo.DriverWithChecks(provider);

        var task = await driver.StartAsync(workflow, new TaskOptions { TaskId = "r" });
        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        Assert.Equal("docs", TaskState.Fold(repo.Events("r")).CurrentStep);
        var checkResult = TaskState.Fold(repo.Events("r")).Results["check"];
        Assert.NotEmpty(checkResult);

        await driver.RetryAsync("r");

        var retried = Assert.Single(repo.Events("r").OfType<Retried>());
        Assert.Equal(("docs", "docs"), (retried.StepId, retried.From));
        var prompt = Prompt(provider, "docs", 2);
        Assert.Contains("Step `docs` did not pass", prompt);
        Assert.Contains("docs broke because X", prompt);
        Assert.DoesNotContain("Step `check` did not pass", prompt);
        Assert.DoesNotContain(checkResult, prompt);
        Assert.DoesNotContain("## Why the last attempt was sent back", Prompt(provider, "docs", 1));
    }

    [Fact]
    public async Task A_budget_raise_is_refused_after_a_give_up_that_was_cut_off()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Tokens(100))));
        var waiting = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 50 });
        await driver.GiveUpAsync("r");
        RemoveLastEvents(waiting, 2);
        var before = repo.Events("r").Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("r", 500));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(before, repo.Events("r").Count);
        Assert.Equal(TaskOutcome.BudgetExceeded, (await driver.ResumeAsync("r")).Outcome);
        Assert.Equal(1, Count<TaskFinished>(repo, "r"));
    }
}
