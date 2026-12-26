using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class PlanBudgetTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[d]] Three.\n- [ ] [[c]] {after a, b, d; gate} Land.\n";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    /// <summary>Work that uses 550 tokens in its author's step. The fake's reviewer reports none.</summary>
    private static readonly FakeAttempt Costly = Passing with { InputTokens = 300, OutputTokens = 250 };

    /// <summary>Work that passes and differs from what <see cref="Passing"/> writes, so that a second task of a plan changes something.</summary>
    private static readonly FakeAttempt Other = Passing with { Files = new() { ["src/ok.txt"] = "pass", ["src/other.txt"] = "more" } };

    private static readonly FakeAttempt Different = Passing with { Files = new() { ["src/ok.txt"] = "pass", ["src/third.txt"] = "more" } };

    private static readonly FakeAttempt OtherCostly = Other with { InputTokens = 300, OutputTokens = 250 };

    private static readonly FakeAttempt Third = Passing with { Files = new() { ["src/ok.txt"] = "pass", ["src/third.txt"] = "more" }, InputTokens = 300, OutputTokens = 250 };

    /// <summary>Task t merged for step a at 550 tokens, and task u for step b stopped before its review, the plan at 1,100 of 1,000.</summary>
    private static async Task UsedUp(SimulatedTestRepo repo)
    {
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a", Costly)).Outcome);
        Assert.Equal(TaskOutcome.BudgetExceeded, (await Start(repo, "u", "TST-PL-1b", OtherCostly)).Outcome);
    }


    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    /// <param name="past">
    /// Whether the repository has one past task of 100 tokens, so that a task of the plan is expected to cost 100.
    /// </param>
    private static SimulatedTestRepo Approved(bool past = false)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        if (past)
        {
            const string Past = "docs/salon/tasks/past/summary.md";
            repo.Write(Past, "---\ntask: past\nworkflow: reviewed\nended: 2026-11-01T10:00:00Z\nby-model: model-b=100\n---\n\n# Task past\n");
            repo.CommitPath(Past, "A past task");
        }

        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source);

    private OwnerRoom Room(SimulatedTestRepo repo) => TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);

    private FakeProvider Provider(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] });

    private ConversationState Conversation => ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));

    private string[] SaidBySalon => [.. Conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private List<string> Answers => [.. Conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.StartsWith("fake: ", StringComparison.Ordinal)).Select(l => l.Text)];

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, FakeAttempt attempt, Workflow? workflow = null, long? budget = null) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(workflow ?? Direct, new TaskOptions { TaskId = id, Steps = [step], Budget = budget });

    private static PlanSpent Spent(SimulatedTestRepo repo) =>
        new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, null, null, null).Plan(One, new PlanLog(repo.Root, One).State());

    private static string Budget(SimulatedTestRepo repo, string tokens, int exit = Program.Ok)
    {
        var said = new StringWriter();
        Assert.Equal(exit, TestEngine.PlanCheck(repo.Root, said, repo.Source).Budget("TST-PL-1", tokens, TestEngine.Counting(repo.Root, repo.Source)));
        return said.ToString().ReplaceLineEndings("\n");
    }

    [Fact]
    public async Task A_plans_tasks_draw_on_its_budget_and_one_stops_before_an_agent_step_once_it_is_used_up()
    {
        using var repo = Approved();
        Assert.Equal(new PlanSpent(0, 0, 1000), Spent(repo));

        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a", Costly)).Outcome);

        Assert.Equal(new PlanSpent(550, 0, 1000), Spent(repo));
        Assert.False(Spent(repo).Out);
        var provider = new FakeProvider(Script(OtherCostly));
        var stopped = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1b"] });

        Assert.Equal(TaskOutcome.BudgetExceeded, stopped.Outcome);
        Assert.Equal(["implement"], provider.Requests.Select(r => r.StepId));
        Assert.Equal(new PlanSpent(1100, 0, 1000), Spent(repo));
        Assert.True(Spent(repo).Out);
        var stop = Assert.Single(repo.Events("u").OfType<BudgetExceeded>());
        Assert.Equal((1100, 1000, "TST-PL-1", (DateTimeOffset?)null), (stop.Used, stop.Budget, stop.Plan, stop.Until));
        var state = TaskState.Fold(repo.Events("u"));
        Assert.True(state is { PlanStop: true, Finished: false });

        var none = new FakeProvider(Script(Third));
        var third = await repo.DriverWithChecks(none).StartAsync(Direct, new TaskOptions { TaskId = "w", Steps = ["TST-PL-1d"] });

        Assert.Equal(TaskOutcome.BudgetExceeded, third.Outcome);
        Assert.Empty(none.Requests);
    }

    [Fact]
    public async Task A_task_stopped_at_its_plans_budget_goes_on_only_once_the_plan_has_more()
    {
        using var repo = Approved();
        await UsedUp(repo);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Other)));

        var held = await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync("u"));
        Assert.Equal(SetupError.LimitReached, held.Error);
        Assert.Contains("Plan TST-PL-1 has used 1100 weighted tokens of its budget of 1000.", held.Message);
        Assert.Contains("salon plan budget TST-PL-1 <weighted tokens>", held.Message);
        var own = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("u", 5000));
        Assert.Contains("not at a budget of its own", own.Message);

        Assert.Equal("TST-PL-1: 50 weighted tokens added. Budget: 1100 of 1050 weighted tokens used.\nThe budget is still used up.\n", Budget(repo, "50"));
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync("u"));

        Assert.Equal("TST-PL-1: 450 weighted tokens added. Budget: 1100 of 1500 weighted tokens used.\n  salon resume u\n", Budget(repo, "450"));
        Assert.Equal(1500, new PlanLog(repo.Root, One).State().Budget);

        Assert.Equal(TaskOutcome.Approved, (await driver.ResumeAsync("u")).Outcome);
        Assert.NotNull(new PlanLog(repo.Root, One).State().Tasks.Single(task => task.TaskId == "u").Merged);
        Assert.False(TaskState.Fold(repo.Events("u")).PlanStop);
    }

    [Fact]
    public async Task An_escalated_task_that_is_retried_while_its_plan_is_out_stops_at_the_plans_budget()
    {
        using var repo = Approved();
        var failing = repo.DriverWithChecks(new FakeProvider(Script(Failing, Failing, Failing)));
        Assert.Equal(TaskOutcome.Escalated, (await failing.StartAsync(Reviewed, new TaskOptions { TaskId = "f", Steps = ["TST-PL-1d"] })).Outcome);
        await UsedUp(repo);
        var provider = new FakeProvider(Script(Failing, Failing, Failing, Different));

        var retried = await repo.DriverWithChecks(provider).RetryAsync("f");

        Assert.Equal(TaskOutcome.BudgetExceeded, retried.Outcome);
        Assert.Empty(provider.Requests);
        Assert.Equal("TST-PL-1", repo.Events("f").OfType<BudgetExceeded>().Single().Plan);
        Assert.Equal(["f", "u"], PlanBudgets.Stopped(PlanLandings.Open(repo.Root, repo.Source), new PlanLog(repo.Root, One).State(), repo.Source));
    }

    [Fact]
    public async Task A_task_the_plans_log_has_twice_is_counted_once_and_a_log_from_before_reads_as_a_stop_of_the_tasks_own()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a", Costly);
        var state = new PlanLog(repo.Root, One).State();
        var twice = state with { Tasks = [.. state.Tasks, state.Tasks[0]] };

        Assert.Equal(550, new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, null, null, null).Plan(One, twice).Tasks);

        var old = Assert.IsType<BudgetExceeded>(SalonJson.ParseEvent("{\"type\":\"budgetExceeded\",\"used\":9,\"budget\":5,\"seq\":2,\"at\":\"2026-11-30T12:00:00+00:00\"}"));
        Assert.Null(old.Plan);
        Assert.False(TaskState.Initial.Apply(old).PlanStop);
        Assert.True(TaskState.Initial.Apply(old with { Plan = "TST-PL-1" }).PlanStop);
        Assert.False(TaskState.Initial.Apply(old with { Plan = "TST-PL-1" }).Apply(new BudgetRaised { Tokens = 0 }).PlanStop);
    }

    [Fact]
    public async Task The_repositorys_branch_is_not_taken_in_for_a_plan_that_has_used_its_budget()
    {
        using var repo = Approved();
        await UsedUp(repo);
        repo.Write("README.md", "moved\n");
        repo.CommitPath("README.md", "Moved");
        var scheduler = Scheduler(repo);
        var seq = new PlanLog(repo.Root, One).State().LastSeq;

        Assert.Empty(scheduler.Next(Noon));

        Assert.Equal(seq, new PlanLog(repo.Root, One).State().LastSeq);

        Budget(repo, "500");
        scheduler.Next(Noon);

        Assert.Contains(new PlanLog(repo.Root, One).Read(), e => e is BranchTookIn);
    }

    [Fact]
    public void A_plans_budget_is_added_to_only_by_a_whole_number_of_tokens_and_only_while_the_plan_runs()
    {
        using var repo = Approved();

        Assert.StartsWith("A plan's budget is added to by its address", Budget(repo, "0", Program.Invalid));
        Assert.StartsWith("A plan's budget is added to by its address", Budget(repo, "-5", Program.Invalid));
        Assert.StartsWith("A plan's budget is added to by its address", Budget(repo, "many", Program.Invalid));
        var past = Assert.Throws<SalonSetupException>(() => Budget(repo, long.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture)));
        Assert.Contains("cannot be added", past.Message);
        Assert.Equal(1000, new PlanLog(repo.Root, One).State().Budget);

        var none = Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Budget("TST-PL-2", "5", TestEngine.Counting(repo.Root, repo.Source)));
        Assert.Contains("Plan TST-PL-2 is not approved", none.Message);

        PlanDeclines.Decline(PlanLandings.Open(repo.Root, repo.Source), One, null, TimeProvider.System);
        var declined = Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Budget("TST-PL-1", "5", TestEngine.Counting(repo.Root, repo.Source)));
        Assert.Contains("Plan TST-PL-1 was declined", declined.Message);
    }

    [Fact]
    public async Task No_step_of_a_plan_starts_while_its_budget_is_used_up_and_the_plan_says_so()
    {
        using var repo = Approved();
        await UsedUp(repo);
        var scheduler = Scheduler(repo);

        Assert.Empty(scheduler.Next(Noon));
        var shown = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        Assert.Contains("Budget: 1100 of 1000 weighted tokens used.", shown.ToString());
        Assert.Contains("used up", shown.ToString());
        Assert.Contains("salon plan budget TST-PL-1 <weighted tokens to add>", shown.ToString());

        Budget(repo, "500");

        Assert.Equal(["TST-PL-1d"], scheduler.Next(Noon).Select(step => step.Step));
        var after = new StringWriter();
        TestEngine.PlanCheck(repo.Root, after, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("Budget: 1100 of 1500 weighted tokens used.", after.ToString());
        Assert.DoesNotContain("used up", after.ToString());
    }

    [Fact]
    public async Task The_owners_turns_are_counted_in_its_plans_budget_and_against_the_repositorys_limit()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));

        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = "is ready", InputTokens = 30, OutputTokens = 12 })));

        var state = new PlanLog(repo.Root, One).State();
        Assert.Equal(new PlanSpent(0, 42, 1000), news.Spending.Plan(One, state));
        Assert.Equal(new PlanSpent(0, 0, 1000), Spent(repo));
        var config = ConfigLoader.Load(repo.Root) with { Limit = new LimitConfig { Tokens = 40 } };
        Assert.Equal(42, news.Spending.Read(config)!.Spent);
        Assert.True(news.Spending.Read(config)!.Reached);
        Assert.Equal(0, new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, null, null, null).Read(config)!.Spent);
    }

    [Fact]
    public async Task The_owner_is_told_once_that_its_plans_budget_is_used_up_and_again_when_a_raised_one_is()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        await UsedUp(repo);

        news.Due();
        news.Due();

        var told = Assert.Single(SaidBySalon, line => line.StartsWith("The plan has used", StringComparison.Ordinal));
        Assert.StartsWith("The plan has used 1100 weighted tokens of its budget of 1000: 1100 by its tasks and 0 by your turns.", told);
        Assert.Contains("from the plan's page", told);
        Assert.DoesNotContain("salon plan", told);

        Budget(repo, "200");
        news.Due();
        Assert.Single(SaidBySalon, line => line.StartsWith("The plan has used", StringComparison.Ordinal));

        await Start(repo, "w", "TST-PL-1d", Third);
        news.Due();

        Assert.Equal(2, SaidBySalon.Count(line => line.StartsWith("The plan has used", StringComparison.Ordinal)));
        Assert.StartsWith("The plan has used 1650 weighted tokens of its budget of 1200:", SaidBySalon.Last(line => line.StartsWith("The plan has used", StringComparison.Ordinal)));
    }

    private sealed class Commands : IPlanCommands
    {
        public List<string> Did { get; } = [];

        public int Turns { get; private set; }

        public CommandOutcome Added { get; set; } = new(true, "");

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "not here"));

        public Task<CommandOutcome> AddBudgetAsync(string repository, string taskId, long tokens)
        {
            Did.Add($"budget {taskId} {tokens}");
            return Task.FromResult(Added);
        }

        public Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan)
        {
            Turns++;
            return Task.FromResult(new CommandOutcome(false, "no salon"));
        }
    }

    private PlanRunner Runner(SimulatedTestRepo repo, IPlanCommands commands) =>
        TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => News(repo));

    private static FakeToolCall Add(string task, string tokens) => new() { Tool = Owner.AddBudget, Select = [task, tokens] };

    /// <summary>A plan whose step a is merged by task t, at 100 tokens, and whose step b has task u, stopped at a budget of its own of 50 with 100 used, told to the owner.</summary>
    private async Task<(SimulatedTestRepo Repo, OwnerNews News)> OneOverItsOwnBudget()
    {
        var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        await Start(repo, "t", "TST-PL-1a", Passing with { InputTokens = 30, OutputTokens = 20 });
        var stopped = await Start(repo, "u", "TST-PL-1b", Other with { InputTokens = 60, OutputTokens = 40 }, Reviewed, budget: 50);
        Assert.Equal(TaskOutcome.BudgetExceeded, stopped.Outcome);
        Assert.Null(Assert.Single(repo.Events("u").OfType<BudgetExceeded>()).Plan);
        Assert.Single(news.Due());
        Assert.Contains(SaidBySalon, line => line.Contains("TST-TK-2", StringComparison.Ordinal) && line.Contains("stopped for budget", StringComparison.Ordinal));
        return (repo, news);
    }

    [Fact]
    public async Task The_owner_adds_to_a_tasks_budget_out_of_what_its_plan_has_left_and_the_server_does_it_once()
    {
        var (repo, _) = await OneOverItsOwnBudget();
        using var __ = repo;
        Assert.Equal(new PlanSpent(150, 0, 1000), Spent(repo));

        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply
        {
            When = "TST-TK-2",
            ToolCalls =
            [
                Add("TST-TK-2", "50"),
                Add("u", "some"),
                Add("u", "851"),
                Add("t", "100"),
                Add("zz", "100"),
                new FakeToolCall { Tool = Owner.AddBudget, Select = ["u"] },
                Add("TST-TK-2", "300"),
                Add("u", "400"),
            ],
        })));

        var said = string.Join(" ", Answers);
        // One refusal for each way in. The fragments tell them apart.
        Assert.Contains("more than 50.", said);
        Assert.Contains("850 weighted tokens left", said);
        Assert.Contains("`TST-TK-1` does not wait", said);
        Assert.Contains("'zz' is not a task", said);
        Assert.Contains("how this tool is called", said);
        Assert.Contains("add_budget said: Recorded.", said);
        Assert.Contains("300 weighted tokens to the budget of task `TST-TK-2`", said);
        Assert.Contains("Refused: Salon has still to do what you last asked for task `TST-TK-2`.", said);
        var ask = Assert.Single(Conversation.Asks);
        Assert.Equal((Owner.AddBudget, "u", 300L), (ask.Kind, ask.Task, ask.Tokens));
        var lines = SaidBySalon.Length;
        var commands = new Commands();
        var runner = Runner(repo, commands);

        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        Assert.Equal(["budget u 300"], commands.Did);
        Assert.Empty(Conversation.Asks);
        Assert.Equal(lines, SaidBySalon.Length);
    }

    [Fact]
    public async Task The_owners_addition_must_cover_what_the_task_has_used_when_asked_whatever_the_stop_recorded()
    {
        var (repo, _) = await OneOverItsOwnBudget();
        using var __ = repo;
        Weigh(repo, 3);

        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = "TST-TK-2", ToolCalls = [Add("u", "250"), Add("u", "0"), Add("u", "251")] })));

        var said = string.Join(" ", Answers);
        // 250 is what the task has used above its budget; both short additions are refused with it.
        Assert.Equal(2, said.Split("more than 250.").Length - 1);
        Assert.Equal(251, Assert.Single(Conversation.Asks).Tokens);
    }

    [Fact]
    public async Task An_adding_to_a_tasks_budget_that_cannot_be_made_is_told_to_the_owner()
    {
        var (repo, _) = await OneOverItsOwnBudget();
        using var __ = repo;
        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = "TST-TK-2", ToolCalls = [Add("u", "300")] })));
        var commands = new Commands { Added = new CommandOutcome(false, "salon could not be started.") };

        await Runner(repo, commands).RunOnceAsync();

        Assert.Equal(["budget u 300"], commands.Did);
        Assert.Empty(Conversation.Asks);
        Assert.Contains("`TST-TK-2`", SaidBySalon[^1]);
        Assert.Contains("300", SaidBySalon[^1]);
        Assert.EndsWith(commands.Added.Message, SaidBySalon[^1]);
        Assert.Equal(1, commands.Turns);
    }

    [Fact]
    public async Task The_owner_cannot_extend_a_stop_at_twice_the_steps_estimate_which_is_no_escalation_of_the_plan()
    {
        using var repo = Approved(past: true);
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        Assert.Equal(TaskOutcome.BudgetExceeded, (await Start(repo, "u", "TST-PL-1b", Costly, Reviewed)).Outcome);
        Assert.Single(news.Due());
        var stop = Assert.Single(SaidBySalon, line => line.Contains("stopped at twice its step's estimate", StringComparison.Ordinal));
        Assert.Contains("waits on the user", stop);
        Assert.Contains("no tool to extend it, `add_budget` included", stop);
        var view = TaskView.Build("u", Reviewed, repo.Events("u"));
        Assert.Empty(Owner.Escalations(new PlanLog(repo.Root, One).State(), null, [view]));
        Assert.Null(news.Pass());
        Assert.Empty(Passes(repo));

        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = "twice its step", ToolCalls = [Add("u", "400")] })));

        Assert.Contains("Only the user may add to that", string.Join(" ", Answers));
        Assert.Empty(Conversation.Asks);
    }

    private string[] SaidOfCost => [.. SaidBySalon.Where(line => line.Contains("expected cost", StringComparison.Ordinal))];

    /// <summary>Work of 150 tokens: past an expected cost of 100, and short of twice it.</summary>
    private static readonly FakeAttempt Over = Other with { InputTokens = 90, OutputTokens = 60 };

    [Fact]
    public async Task The_owner_is_told_once_of_a_task_past_its_expected_cost_and_of_none_within_it()
    {
        using var repo = Approved(past: true);
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        await Start(repo, "t", "TST-PL-1a", Passing with { InputTokens = 60, OutputTokens = 40 });
        // Waits at a budget of salon.json's, short of its review.
        await Start(repo, "u", "TST-PL-1b", Over, Reviewed, budget: 120);

        news.Due();
        news.Due();

        var told = Assert.Single(SaidOfCost);
        Assert.Contains("`TST-TK-2`, for step TST-PL-1b, has used 150 weighted tokens, 50 over its expected cost of 100.", told);
        Assert.Contains("asks for nothing", told);
        Assert.Empty(Owner.Escalations(new PlanLog(repo.Root, One).State(), null, []));

        await repo.DriverWithChecks(new FakeProvider(Script(Other))).RaiseBudgetAsync("u", 1000);
        news.Due();

        Assert.Contains(SaidBySalon, line => line.Contains("for step TST-PL-1b, passed its review", StringComparison.Ordinal));
        Assert.Single(SaidOfCost);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_owner_is_told_of_the_cost_of_a_task_that_ended_past_it_between_two_looks(bool merged)
    {
        using var repo = Approved(past: true);
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));

        await Start(repo, "u", "TST-PL-1b", Over, merged ? Direct : Reviewed, budget: merged ? null : 120);
        if (!merged)
        {
            await repo.DriverWithChecks(new FakeProvider(Script(Over))).GiveUpAsync("u");
            Scheduler(repo).Next(Noon);
        }

        news.Due();
        news.Due();

        Assert.Contains("50 over its expected cost of 100", Assert.Single(SaidOfCost));
        Assert.Single(SaidBySalon, line => line.Contains(merged ? "was merged" : "ended and was not merged", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_owner_is_told_nothing_of_the_cost_of_a_task_that_has_no_expected_cost()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        await Start(repo, "u", "TST-PL-1b", Costly);

        news.Due();

        Assert.Empty(SaidOfCost);
    }

    [Fact]
    public async Task An_addition_the_owner_asked_for_is_not_made_to_a_step_bound_the_task_has_reached_since()
    {
        using var repo = Approved(past: true);
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        await Start(repo, "u", "TST-PL-1b", Other with { InputTokens = 60, OutputTokens = 40 }, Reviewed, budget: 50);
        Assert.Single(news.Due());
        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = "stopped for budget", ToolCalls = [Add("u", "300")] })));
        Assert.Single(Conversation.Asks);
        // The user adds first, and under the weights of now the task has then used 300 of the 200 its step allows.
        Weigh(repo, 3);
        await repo.DriverWithChecks(new FakeProvider(Script(Other))).RaiseBudgetAsync("u", 1000);
        Assert.True(TaskState.Fold(repo.Events("u")).StepStop);
        var commands = new Commands();

        await Runner(repo, commands).RunOnceAsync();

        Assert.Empty(commands.Did);
        Assert.Empty(Conversation.Asks);
    }

    [Fact]
    public async Task The_owner_cannot_add_to_the_budget_of_a_task_that_stopped_at_the_plans()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        await UsedUp(repo);
        Assert.Single(news.Due());
        Assert.Contains(SaidBySalon, line => line.Contains("TST-TK-2", StringComparison.Ordinal) && line.Contains("stopped at its plan's budget", StringComparison.Ordinal));

        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = "The plan has used", ToolCalls = [Add("u", "5000")] })));

        Assert.Contains("`TST-TK-2` does not wait", string.Join(" ", Answers));
        Assert.Empty(Conversation.Asks);
    }

    private DeskRoom Desk(SimulatedTestRepo repo, SalonConfig? config = null) => TestEngine.DeskRoom(_data.Path, Key, repo.Root, ["direct", "reviewed"], "model-a", repo.Source, config);

    private ConversationState DeskConversation => ConversationHost.Read(DeskRoom.Folder(_data.Path, Key));

    private string[] SaidToDesk => [.. DeskConversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private string[] DeskAnswers => [.. DeskConversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.Contains("add_plan_budget said", StringComparison.Ordinal)).Select(l => l.Text)];

    private static FakeToolCall AddToPlan(string plan, string tokens) => new() { Tool = Core.Desk.AddPlanBudget, Select = [plan, tokens] };

    private async Task<bool> DeskTurn(SimulatedTestRepo repo, SalonConfig? config, params FakeToolCall[] calls)
    {
        var (room, host) = (Desk(repo, config), TestEngine.Conversations(Provider(new FakeReply { When = "did not settle", ToolCalls = [.. calls] })));
        return await host.RunTurnAsync(room.Settings, room.Tools(host), first: () => room.ReportTasks(host), wakes: room.EscalationDue);
    }

    private static IReadOnlyList<EscalationPass> Passes(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State().Passes;

    /// <summary>A plan at 1,100 of 1,000 tokens, which its owner did not settle and the Desk has been told of.</summary>
    private async Task<(SimulatedTestRepo Repo, OwnerNews News)> OutAndWithTheDesk(Action<SimulatedTestRepo>? meanwhile = null)
    {
        var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        Assert.Null(news.Pass());
        await UsedUp(repo);
        Assert.Single(news.Due());
        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider()));
        meanwhile?.Invoke(repo);
        Assert.NotNull(news.Pass());
        Assert.Equal("budget", Assert.Single(Passes(repo)).About);
        return (repo, news);
    }

    private static void ProposeThree(SimulatedTestRepo repo, string text, string why) =>
        Assert.Empty(PlanChanges.Propose(PlanLandings.Open(repo.Root, repo.Source), One, $"- [ ] [[d]] {text}", null, 500, why, TimeProvider.System).Refusals);

    [Fact]
    public async Task The_desk_is_given_the_change_that_waits_with_an_escalation_and_can_read_the_one_that_replaced_it()
    {
        var (repo, _) = await OutAndWithTheDesk(repo => ProposeThree(repo, "Three, and tell of a damaged record.", "Abort is not safe."));
        using var __ = repo;
        var told = Assert.Single(SaidToDesk);
        Assert.Contains("Change 1 to plan TST-PL-1 waits", told);
        Assert.Contains("Abort is not safe.", told);
        Assert.Contains("Three, and tell of a damaged record.", told);
        Assert.Contains("adds 500 weighted tokens", told);
        Assert.Contains("Approved steps it changes: d.", told);

        ProposeThree(repo, "Three, and tell of a process left running.", "Abort misses more.");
        var read = await ReadChange(repo);

        Assert.Contains("Change 2 to plan TST-PL-1 waits", read);
        Assert.Contains("takes the place of change 1", read);
        Assert.Contains("process left running", read);
        Assert.DoesNotContain("damaged record", read);

        PlanChanges.Reject(PlanLandings.Open(repo.Root, repo.Source), One, 2, null, TimeProvider.System);
        read = await ReadChange(repo);

        Assert.Contains("No change to plan TST-PL-1 waits", read);
        Assert.DoesNotContain("process left running", read);
    }

    private async Task<string> ReadChange(SimulatedTestRepo repo)
    {
        var room = Desk(repo);
        var host = TestEngine.Conversations();
        return (await room.Tools(host).CallAsync(Core.Desk.ReadPlanChanges, ["TST-PL-1"], CancellationToken.None)).Text;
    }

    private sealed class Resuming : IPlanCommands
    {
        public List<string> Resumed { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "not here"));

        public Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId)
        {
            Resumed.Add(taskId);
            return Task.FromResult(new CommandOutcome(true, ""));
        }
    }

    [Fact]
    public async Task The_desk_adds_to_a_plans_budget_once_within_its_part_and_the_server_has_the_stopped_tasks_go_on()
    {
        var (repo, news) = await OutAndWithTheDesk();
        using var _ = repo;
        var told = Assert.Single(SaidToDesk);
        Assert.Contains("The plan has used 1100 weighted tokens of its budget of 1000", told);
        Assert.Contains("at most 250 weighted tokens", told);
        Assert.Contains("`add_plan_budget` with `plan` `TST-PL-1`", told);
        Assert.Contains("`about` `TST-PL-1/budget`", told);

        Assert.True(await DeskTurn(repo, null,
            AddToPlan("TST-PL-1", "251"),
            AddToPlan("TST-PL-1", "100"),
            AddToPlan("TST-PL-1", "many"),
            AddToPlan("TST-PL-2", "200"),
            AddToPlan("TST-TK-1", "200"),
            new FakeToolCall { Tool = Core.Desk.AddPlanBudget, Select = ["TST-PL-1"] },
            AddToPlan("TST-PL-1", "200"),
            AddToPlan("TST-PL-1", "150")));

        var answers = DeskAnswers;
        Assert.Equal(8, answers.Length);
        // One answer for each way in. The fragments and the numbers tell them apart.
        Assert.Contains("at most 250", answers[0]);
        Assert.Contains("more than 100 weighted tokens, at most 250", answers[1]);
        Assert.Contains("whole number, more than 100 and at most 250", answers[2]);
        Assert.Contains("TST-PL-2 used its budget up", answers[3]);
        Assert.Contains("the plan's address", answers[4]);
        Assert.Contains("how this tool is called", answers[5]);
        Assert.Contains("Recorded.", answers[6]);
        Assert.Contains("still to do", answers[7]);
        Assert.Equal(1000, new PlanLog(repo.Root, One).State().Budget);
        Assert.Null(news.Pass());
        Assert.Single(Passes(repo));

        var commands = new Resuming();
        var runner = TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => news);
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        var state = new PlanLog(repo.Root, One).State();
        Assert.Equal((1200, 200), (state.Budget, state.DeskAdded));
        Assert.Equal(["u"], commands.Resumed);
        Assert.Empty(DeskConversation.Asks);
        Assert.Single(SaidToDesk);
        Assert.Single(Passes(repo));
        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("Budget: 1100 of 1200 weighted tokens used. The Desk added 200 weighted tokens of that budget.", shown.ToString());
        Assert.DoesNotContain("Waits on you", shown.ToString());

        await Start(repo, "w", "TST-PL-1d", Third);
        Assert.Single(news.Due());
        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider()));
        Assert.NotNull(news.Pass());

        Assert.Equal(2, SaidToDesk.Length);
        Assert.Contains("of its budget of 1200", SaidToDesk[1]);
        Assert.DoesNotContain("add_plan_budget", SaidToDesk[1]);

        Assert.True(await DeskTurn(repo, null, AddToPlan("TST-PL-1", "500")));
        Assert.Contains("Refused: You have added to the budget of plan TST-PL-1 once, and may not again.", DeskAnswers[^1]);
        Assert.Empty(DeskConversation.Asks);
        Assert.Null(news.Pass());
        Assert.Equal(Escalations.User, Escalations.With(Passes(repo), Passes(repo)[^1].Key));
    }

    [Fact]
    public async Task A_task_held_as_the_desk_adds_to_the_budget_is_resumed_once_nothing_holds_it_by_a_new_server_too()
    {
        var (repo, news) = await OutAndWithTheDesk();
        using var _ = repo;
        Assert.True(await DeskTurn(repo, null, AddToPlan("TST-PL-1", "200")));
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var pauses = new PauseFile(_data.Path);
        pauses.Pause(repository, PauseNode.Task("u"));
        var commands = new Resuming();
        PlanRunner Server() => TestEngine.Runner(
            new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => news, dataFolder: _data.Path);

        await Server().RunOnceAsync();

        Assert.Equal(200, new PlanLog(repo.Root, One).State().DeskAdded);
        Assert.Empty(commands.Resumed);

        pauses.Resume(repository, PauseNode.Task("u"));
        var later = Server();
        await later.RunOnceAsync();
        await later.RunOnceAsync();

        Assert.Equal(["u"], commands.Resumed);
    }

    [Fact]
    public async Task The_desk_adds_nothing_past_the_repositorys_limit_and_the_part_it_may_add_is_the_repositorys()
    {
        var (repo, news) = await OutAndWithTheDesk();
        using var _ = repo;
        var tight = SalonJson.ParseConfig("""{ "limit": { "tokens": 1150, "hours": 24 } }""");
        var half = SalonJson.ParseConfig("""{ "escalation": { "topUp": 0.5 } }""");

        Assert.True(await DeskTurn(repo, tight, AddToPlan("TST-PL-1", "200")));

        Assert.Contains("200 more weighted tokens would take it past that.", Assert.Single(DeskAnswers));
        Assert.Empty(DeskConversation.Asks);

        TestEngine.Conversations().Say(Desk(repo).Settings, ConversationState.Human, "It did not settle; add what you can.");
        Assert.True(await DeskTurn(repo, half, AddToPlan("TST-PL-1", "501"), AddToPlan("TST-PL-1", "400")));

        Assert.Contains("Refused: You may add at most 500 weighted tokens to plan TST-PL-1: 50", DeskAnswers[1]);
        Assert.Contains("Recorded.", DeskAnswers[2]);
        var ask = Assert.Single(news.DeskAsks());

        Assert.Empty(news.DeskRaise(ask));

        Assert.Equal((1000, 0), (new PlanLog(repo.Root, One).State().Budget, new PlanLog(repo.Root, One).State().DeskAdded));
        Assert.Empty(news.DeskAsks());
        Assert.Contains("not given 400", SaidToDesk[^1]);
        Assert.Contains("250 weighted tokens", SaidToDesk[^1]);
        Assert.Null(news.Pass());
        Assert.Equal([Escalations.Owner, Escalations.Desk], Passes(repo).Select(pass => pass.From));
    }

    [Fact]
    public async Task What_the_desk_asked_is_added_once_though_it_is_done_twice_and_not_to_a_plan_that_has_ended()
    {
        var (repo, news) = await OutAndWithTheDesk();
        using var _ = repo;
        Assert.True(await DeskTurn(repo, null, AddToPlan("TST-PL-1", "200")));
        var ask = Assert.Single(news.DeskAsks());

        Assert.Equal(["u"], news.DeskRaise(ask));
        Assert.Empty(news.DeskRaise(ask));

        Assert.Equal(1200, new PlanLog(repo.Root, One).State().Budget);
        Assert.Contains("the Desk has added to this plan's budget once already.", SaidToDesk[^1]);

        var other = Approved();
        using var __ = other;
        var ended = TestEngine.OwnerNews(_data.Path, "other", other.Root, other.Source);
        new PlanLog(other.Root, One).Append(TimeProvider.System, _ => new PlanDeclined { Commit = "1111", Tag = "salon/declined/tst/pl-1" });
        Assert.Empty(ended.DeskRaise(new OwnerAsk(1, Core.Desk.AddPlanBudget, "TST-PL-1", "", "", 200)));
        Assert.Equal(1000, new PlanLog(other.Root, One).State().Budget);
    }

    private const string NotValid = "docs/salon/salon.json is not valid";

    private static void Break(SimulatedTestRepo repo) => repo.Write(SalonConfig.RelativePath, "{ not json");

    private static void Mend(SimulatedTestRepo repo) => repo.WriteConfig(DefaultConfig);

    private static void Weigh(SimulatedTestRepo repo, double weight) =>
        repo.WriteConfig(DefaultConfig with { Weights = DefaultConfig.Models.Keys.ToDictionary(level => level, _ => weight) });

    [Fact]
    public async Task A_plan_stops_at_its_budget_in_weighted_tokens_and_goes_on_where_the_weights_leave_it_under()
    {
        using var repo = Approved();
        Weigh(repo, 2);

        var stopped = await Start(repo, "t", "TST-PL-1a", Costly);

        Assert.Equal(TaskOutcome.BudgetExceeded, stopped.Outcome);
        var stop = Assert.Single(repo.Events("t").OfType<BudgetExceeded>());
        Assert.Equal((1100, 1000, "TST-PL-1"), (stop.Used, stop.Budget, stop.Plan));
        Weigh(repo, 1);
        Assert.Equal(new PlanSpent(550, 0, 1000), Spent(repo));
        Assert.Equal(TaskOutcome.Approved, (await repo.DriverWithChecks(new FakeProvider(Script(Costly))).ResumeAsync("t")).Outcome);
    }

    [Fact]
    public async Task While_the_weights_cannot_be_read_a_task_goes_on_past_its_plans_budget()
    {
        using var repo = Approved();
        await UsedUp(repo);
        using var broken = new TempFolder();
        Directory.CreateDirectory(Path.Combine(broken.Path, "docs", "salon"));
        File.WriteAllText(Path.Combine(broken.Path, SalonConfig.RelativePath), "{ not json");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Other)));
        driver.Limit = new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, null, null, null) { MainRoot = broken.Path };

        Assert.Equal(TaskOutcome.Approved, (await driver.ResumeAsync("u")).Outcome);

        Assert.Single(repo.Events("u").OfType<BudgetExceeded>());
    }

    [Fact]
    public async Task While_the_weights_cannot_be_read_the_scheduler_holds_no_step_back_for_the_budget()
    {
        using var repo = Approved();
        await UsedUp(repo);
        Assert.Empty(Scheduler(repo).Next(Noon));
        using var unconfigured = new TempFolder();
        var scheduler = Scheduler(repo);
        scheduler.Spending = new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, null, null, null) { MainRoot = unconfigured.Path };

        Assert.NotEmpty(scheduler.Next(Noon));
    }

    [Fact]
    public async Task While_salon_json_cannot_be_read_the_owner_is_not_told_of_the_budget_and_show_and_budget_give_the_error()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));
        await UsedUp(repo);
        Break(repo);

        Assert.Empty(Scheduler(repo).Next(Noon));
        news.Due();
        news.Pass();

        Assert.DoesNotContain(SaidBySalon, line => line.StartsWith("The plan has used", StringComparison.Ordinal));
        Assert.Contains(SaidBySalon, line => line.Contains("stopped at its plan's budget", StringComparison.Ordinal));
        var shown = Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        Assert.Contains(NotValid, shown.Message);
        Assert.StartsWith($"TST-PL-1: 50 weighted tokens added. What the plan has used could not be counted: {NotValid}", Budget(repo, "50"));
        Assert.Equal(1050, new PlanLog(repo.Root, One).State().Budget);

        Mend(repo);
        news.Due();
        Assert.Single(SaidBySalon, line => line.StartsWith("The plan has used 1100 weighted tokens of its budget of 1050", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_owner_cannot_add_to_a_tasks_budget_while_salon_json_cannot_be_read()
    {
        var (repo, _) = await OneOverItsOwnBudget();
        using var __ = repo;
        Break(repo);

        await Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(new FakeReply { When = "TST-TK-2", ToolCalls = [Add("u", "300")] })));

        Assert.Contains($"Refused: {NotValid}", string.Join(" ", Answers));
        Assert.Empty(Conversation.Asks);
    }

    [Fact]
    public async Task The_desk_cannot_add_to_a_plans_budget_while_salon_json_cannot_be_read()
    {
        var (repo, _) = await OutAndWithTheDesk();
        using var __ = repo;
        Break(repo);

        Assert.True(await DeskTurn(repo, null, AddToPlan("TST-PL-1", "200")));

        Assert.Contains($"Refused: {NotValid}", Assert.Single(DeskAnswers));
        Assert.Empty(DeskConversation.Asks);
    }

    [Fact]
    public async Task A_plan_declined_while_salon_json_cannot_be_read_has_a_summary_that_says_what_was_used_is_unknown()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a", Costly);
        Break(repo);

        var done = await PlanDeclines.DeclineAndEndAsync(PlanLandings.Open(repo.Root, repo.Source), One, null, (_, _) => Task.FromResult(true), TimeProvider.System, repo.Source);

        Assert.NotNull(done.SummaryCommit);
        var summary = repo.Show("tst/pl-1", PlanSummary.PathOf(One)).ReplaceLineEndings("\n");
        Assert.Contains("\ntokens: \nbudget: 1000\n", summary);
        Assert.Contains("What the plan and each task used is unknown", summary);
        Assert.Contains("(weighted tokens unknown)", summary);
    }

    [Fact]
    public async Task A_plans_summary_gives_each_task_in_weighted_tokens()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a", Costly);
        Weigh(repo, 2);

        await PlanDeclines.DeclineAndEndAsync(PlanLandings.Open(repo.Root, repo.Source), One, null, (_, _) => Task.FromResult(true), TimeProvider.System, repo.Source);

        var summary = repo.Show("tst/pl-1", PlanSummary.PathOf(One)).ReplaceLineEndings("\n");
        Assert.Contains("\ntokens: 1100\n", summary);
        Assert.Contains("(1,100 weighted tokens)", summary);
    }

    [Fact]
    public void The_desk_is_told_in_one_line_when_a_plan_waits_lands_or_is_declined_and_is_given_no_turn_for_it()
    {
        using var repo = Approved();
        var news = News(repo);
        var log = new PlanLog(repo.Root, One);
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "c", Commit = "1111" });

        Assert.Null(news.Pass());
        Assert.Empty(SaidToDesk);

        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "c", Commit = "2222" });
        Assert.Null(news.Pass());
        Assert.Null(news.Pass());
        Assert.Equal(["Plan TST-PL-1 waits at gate c for the user to approve its landing."], SaidToDesk);
        Assert.False(Desk(repo).EscalationDue());

        log.Append(TimeProvider.System, _ => new LandingMerged { Gate = "c", Commit = "3333", From = "2222" });
        log.Append(TimeProvider.System, _ => new PlanDeclined { Commit = "3333", Tag = "salon/declined/tst/pl-1" });
        Assert.Null(news.Pass());
        Assert.Null(news.Pass());

        Assert.Equal(
            ["Plan TST-PL-1 landed at gate c: the user approved it, and it is merged into the repository's branch.", "Plan TST-PL-1 was declined by the user, and has ended."],
            SaidToDesk[1..]);
        Assert.False(Desk(repo).EscalationDue());
        Assert.Equal(3, DeskConversation.Pending.Count());
    }
}
