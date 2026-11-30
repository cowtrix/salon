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
    private const string Plan = "# A plan\n\n- [ ] **a** One.\n- [ ] **b** Two.\n- [ ] **d** Three.\n- [ ] **c** (after a, b, d; gate) Land.\n";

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

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private OwnerNews News(SimulatedTestRepo repo) => new(_data.Path, Key, repo.Root, repo.Source);

    private OwnerRoom Room(SimulatedTestRepo repo) => new(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);

    private FakeProvider Provider(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] });

    private ConversationState Conversation => ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));

    private string[] SaidBySalon => [.. Conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private List<string> Answers => [.. Conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.StartsWith("fake: ", StringComparison.Ordinal)).Select(l => l.Text)];

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => new(repo.Root, repo.Source) { Commands = new SimulatedChecks() };

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, FakeAttempt attempt, Workflow? workflow = null, long? budget = null) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(workflow ?? Direct, new TaskOptions { TaskId = id, Steps = [step], Budget = budget });

    private static PlanSpent Spent(SimulatedTestRepo repo) =>
        new SpendingLimit(repo.Root, sourceControl: repo.Source).Plan(One, new PlanLog(repo.Root, One).State());

    private static string Budget(SimulatedTestRepo repo, string tokens, int exit = Program.Ok)
    {
        var said = new StringWriter();
        Assert.Equal(exit, PlanCheck.Budget(repo.Root, "TST-PL-1", tokens, said, repo.Source));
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
        Assert.Contains("Plan TST-PL-1 has used 1100 tokens of its budget of 1000.", held.Message);
        Assert.Contains("salon plan budget TST-PL-1 <tokens>", held.Message);
        var own = await Assert.ThrowsAsync<SalonSetupException>(() => driver.RaiseBudgetAsync("u", 5000));
        Assert.Contains("not at a budget of its own", own.Message);

        Assert.Equal("TST-PL-1: 50 tokens added. Budget: 1100 of 1050 tokens used.\nThe budget is still used up.\n", Budget(repo, "50"));
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync("u"));

        Assert.Equal("TST-PL-1: 450 tokens added. Budget: 1100 of 1500 tokens used.\n  salon resume u\n", Budget(repo, "450"));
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

        Assert.Equal(550, new SpendingLimit(repo.Root, sourceControl: repo.Source).Plan(One, twice).Tasks);

        var old = Assert.IsType<BudgetExceeded>(SalonJson.ParseEvent("{\"type\":\"budgetExceeded\",\"used\":9,\"budget\":5,\"seq\":2,\"at\":\"2026-11-30T12:00:00+00:00\"}"));
        Assert.Null(old.Plan);
        Assert.False(TaskState.Initial.Apply(old).PlanStop);
        Assert.True(TaskState.Initial.Apply(old with { Plan = "TST-PL-1" }).PlanStop);
        Assert.False(TaskState.Initial.Apply(old with { Plan = "TST-PL-1" }).Apply(new BudgetRaised { Tokens = 0 }).PlanStop);
    }

    [Fact]
    public void A_plans_budget_cannot_be_added_to_past_what_a_number_holds()
    {
        using var repo = Approved();

        var refused = Assert.Throws<SalonSetupException>(() => PlanCheck.Budget(repo.Root, "TST-PL-1", long.MaxValue.ToString(System.Globalization.CultureInfo.InvariantCulture), new StringWriter(), repo.Source));

        Assert.Contains("cannot be added", refused.Message);
        Assert.Equal(1000, new PlanLog(repo.Root, One).State().Budget);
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
        Assert.Equal(1000, new PlanLog(repo.Root, One).State().Budget);

        var none = Assert.Throws<SalonSetupException>(() => PlanCheck.Budget(repo.Root, "TST-PL-2", "5", new StringWriter(), repo.Source));
        Assert.Contains("Plan TST-PL-2 is not approved", none.Message);

        PlanDeclines.Decline(PlanLandings.Open(repo.Root, repo.Source), One, null, TimeProvider.System);
        var declined = Assert.Throws<SalonSetupException>(() => PlanCheck.Budget(repo.Root, "TST-PL-1", "5", new StringWriter(), repo.Source));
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
        Assert.Equal(Program.Ok, PlanCheck.Show(repo.Root, "TST-PL-1", shown, repo.Source));
        Assert.Contains("Budget: 1100 of 1000 tokens used.", shown.ToString());
        Assert.Contains("The budget is used up: no step starts, and each task stops before its next agent step.", shown.ToString());
        Assert.Contains("salon plan budget TST-PL-1 <tokens to add>", shown.ToString());

        Budget(repo, "500");

        Assert.Equal(["TST-PL-1d"], scheduler.Next(Noon).Select(step => step.Step));
        var after = new StringWriter();
        PlanCheck.Show(repo.Root, "TST-PL-1", after, repo.Source);
        Assert.Contains("Budget: 1100 of 1500 tokens used.", after.ToString());
        Assert.DoesNotContain("used up", after.ToString());
    }

    [Fact]
    public async Task The_owners_turns_are_counted_in_its_plans_budget_and_against_the_repositorys_limit()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.All(Scheduler(repo).Next(Noon), step => Assert.True(news.Holds(step)));

        await Room(repo).RunTurnAsync(new ConversationHost(Provider(new FakeReply { When = "is ready", InputTokens = 30, OutputTokens = 12 })));

        var state = new PlanLog(repo.Root, One).State();
        Assert.Equal(new PlanSpent(0, 42, 1000), news.Spending.Plan(One, state));
        Assert.Equal(new PlanSpent(0, 0, 1000), Spent(repo));
        var config = ConfigLoader.Load(repo.Root) with { Limit = new LimitConfig { Tokens = 40 } };
        Assert.Equal(42, news.Spending.Read(config)!.Spent);
        Assert.True(news.Spending.Read(config)!.Reached);
        Assert.Equal(0, new SpendingLimit(repo.Root, sourceControl: repo.Source).Read(config)!.Spent);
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
        Assert.StartsWith("The plan has used 1100 tokens of its budget of 1000: 1100 by its tasks and 0 by your turns.", told);
        Assert.Contains("`salon plan budget`", told);

        Budget(repo, "200");
        news.Due();
        Assert.Single(SaidBySalon, line => line.StartsWith("The plan has used", StringComparison.Ordinal));

        await Start(repo, "w", "TST-PL-1d", Third);
        news.Due();

        Assert.Equal(2, SaidBySalon.Count(line => line.StartsWith("The plan has used", StringComparison.Ordinal)));
        Assert.StartsWith("The plan has used 1650 tokens of its budget of 1200:", SaidBySalon.Last(line => line.StartsWith("The plan has used", StringComparison.Ordinal)));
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
        new(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, sourceControl: repo.Source, owners: _ => News(repo));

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

        await Room(repo).RunTurnAsync(new ConversationHost(Provider(new FakeReply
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
        Assert.Contains("Refused: Task `TST-TK-2` has used 100 tokens of a budget of 50. Give the tokens to add as a whole number, more than 50.", said);
        Assert.Contains("Refused: Plan TST-PL-1 has 850 tokens left of its budget of 1000, and 851 is more than that.", said);
        Assert.Contains("Refused: Task `TST-TK-1` does not wait after stopping at a budget of its own.", said);
        Assert.Contains("Refused: 'zz' is not a task of TST-PL-1.", said);
        Assert.Contains("Refused: That is not how this tool is called.", said);
        Assert.Contains("add_budget said: Recorded. Salon adds 300 tokens to the budget of task `TST-TK-2` and has it go on, and tells you only if it could not.", said);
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
    public async Task An_adding_to_a_tasks_budget_that_cannot_be_made_is_told_to_the_owner()
    {
        var (repo, _) = await OneOverItsOwnBudget();
        using var __ = repo;
        await Room(repo).RunTurnAsync(new ConversationHost(Provider(new FakeReply { When = "TST-TK-2", ToolCalls = [Add("u", "300")] })));
        var commands = new Commands { Added = new CommandOutcome(false, "salon could not be started.") };

        await Runner(repo, commands).RunOnceAsync();

        Assert.Equal(["budget u 300"], commands.Did);
        Assert.Empty(Conversation.Asks);
        Assert.Equal("Task `TST-TK-2` was not given 300 more tokens, as you asked: salon could not be started.", SaidBySalon[^1]);
        Assert.Equal(1, commands.Turns);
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

        await Room(repo).RunTurnAsync(new ConversationHost(Provider(new FakeReply { When = "The plan has used", ToolCalls = [Add("u", "5000")] })));

        Assert.Contains("Refused: Task `TST-TK-2` does not wait after stopping at a budget of its own.", string.Join(" ", Answers));
        Assert.Empty(Conversation.Asks);
    }
}
