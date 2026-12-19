namespace Salon.Core.Tests;

public class PlanBudgetTests
{
    private static readonly Address One = new("SAL", "PL", 1);
    private static readonly Address Past = new("SAL", "PL", 2);
    private static readonly Address Unsized = new("SAL", "PL", 3);
    private static readonly DateTimeOffset Start = new(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);

    private const string Each = "- [ ] [[a]] {small} One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {large} Three.\n- [ ] [[d]] {gate} Land.";

    private static readonly PlanDocument History = Plans.Read(Past,
        "- [x] [[a]] {small} One.\n- [x] [[b]] Two.\n- [x] [[c]] {large} Three.\n- [ ] [[e]] {small} Split.\n  - [x] [[e.1]] Part.\n  - [ ] [[e.2]] Part.\n- [ ] [[d]] {gate} Land.");

    private static readonly PlanDocument NoSizes = Plans.Read(Unsized, "- [x] [[a]] One.\n- [ ] [[d]] {gate} Land.");

    private static PastTask Reviewed(long tokens) => new("reviewed", tokens, Start, []);

    private static PastTask Built(string letter, long tokens, int day = 0, Address? plan = null, string workflow = "fix") =>
        new(workflow, tokens, Start.AddDays(day), [new(plan ?? Past, letter)]);

    private static IEnumerable<PastTask> Sized(string letter, int count) => Enumerable.Range(1, count).Select(n => Built(letter, n * 100, n));

    private static readonly PastTask[] Four = [Reviewed(400), Reviewed(100), Reviewed(300), Reviewed(200)];

    private static PlanBudget Budget(string plan, params IEnumerable<PastTask> past)
    {
        var document = Plans.Read(One, plan);
        return PlanBudget.Of(document, [document, History, NoSizes], [.. past]);
    }

    private static long?[] Figures(PlanBudget budget) => [.. budget.Sizes.Select(f => f.Tokens)];

    // Past reviewed tasks give a small step 100, an unmarked one 200 and a large one 300.
    [Theory]
    [InlineData("a", 100L)]
    [InlineData("c.1", 300L)]
    [InlineData("c.1 c.2", 300L)]
    [InlineData("a b c.1 c.2", 600L)]
    [InlineData("", null)]
    public void A_tasks_expected_cost_is_the_figures_of_its_steps_with_a_split_step_counted_once(string steps, long? expected)
    {
        const string text = "- [ ] [[a]] {small} One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {large} Three.\n  - [ ] [[c.1]] Half.\n  - [ ] [[c.2]] Rest.\n- [ ] [[d]] {gate} Land.";

        var cost = Budget(text, Four).ExpectedCost(Plans.Read(One, text), [.. steps.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(l => new StepAddress(One, l))]);

        Assert.Equal(expected, cost);
    }

    [Fact]
    public void A_task_with_a_step_of_a_size_that_has_no_figure_has_no_expected_cost()
    {
        var document = Plans.Read(One, Each);
        var budget = Budget(Each, Sized("a", PlanBudget.SizedTasksWeighed));

        Assert.NotNull(budget.Refusal);
        Assert.NotNull(budget.ExpectedCost(document, [new(One, "a")]));
        Assert.Null(budget.ExpectedCost(document, [new(One, "a"), new(One, "b")]));
    }

    [Fact]
    public void With_no_sized_tasks_the_sizes_are_the_quarter_half_and_three_quarters_of_past_reviewed_tasks()
    {
        var budget = Budget(Each, [.. Four, new PastTask("plan", 9_000, Start, [])]);

        Assert.Equal([100L, 200L, 300L], Figures(budget));
        Assert.All(budget.Sizes, f => Assert.Equal((FigureRule.PastTasks, 4, 1), (f.Rule, f.From, f.Steps)));
        Assert.Equal((600L, 100L, 700L), (budget.Summed, budget.OwnerShare, budget.Total));
        Assert.Null(budget.Refusal);
    }

    [Theory]
    [InlineData(1, 1, 1, 1)]
    [InlineData(5, 2, 3, 4)]
    [InlineData(6, 2, 3, 5)]
    public void A_quarter_half_and_three_quarters_are_by_nearest_rank(int count, long quarter, long half, long threeQuarters) =>
        Assert.Equal([quarter, half, threeQuarters], Figures(Budget(Each, Enumerable.Range(1, count).Select(n => Reviewed(n)))));

    [Fact]
    public void A_size_with_nine_sized_tasks_keeps_the_figure_of_past_reviewed_tasks()
    {
        var small = Budget(Each, [.. Four, .. Sized("a", 9)]).Of(StepSize.Small);

        Assert.Equal((FigureRule.PastTasks, 100L, 4), (small.Rule, small.Tokens, small.From));
    }

    [Fact]
    public void A_size_with_ten_sized_tasks_takes_their_three_quarters_and_a_quarter_more_and_the_others_do_not()
    {
        var budget = Budget(Each, [.. Four, .. Sized("a", 10), .. Sized("c", 9)]);

        var small = budget.Of(StepSize.Small);
        Assert.Equal((FigureRule.SizedTasks, 1_000L, 10), (small.Rule, small.Tokens, small.From));
        Assert.Equal([1_000L, 200L, 300L], Figures(budget));
    }

    [Fact]
    public void Only_the_last_ten_tasks_of_a_size_to_end_are_weighed()
    {
        var older = new[] { Built("b", 50_000, -2), Built("b", 60_000, -1) };

        var between = Budget(Each, [.. Sized("b", 10), .. older, .. Four]).Of(StepSize.Between);

        Assert.Equal((1_000L, 10), (between.Tokens, between.From));
    }

    [Fact]
    public void A_figure_that_does_not_come_out_whole_is_rounded_up()
    {
        var budget = Budget("- [ ] [[a]] {small} One.", Enumerable.Range(1, 10).Select(n => Built("a", 101, n)));

        Assert.Equal((127L, 22L, 149L), (budget.Summed, budget.OwnerShare, budget.Total));
    }

    [Fact]
    public void A_task_of_any_workflow_counts_for_the_size_of_the_one_whole_step_it_built()
    {
        var past = Enumerable.Range(1, 10).Select(n => Built("c", 800, n, workflow: n % 2 == 0 ? "reviewed" : "plan"));

        Assert.Equal(FigureRule.SizedTasks, Budget(Each, past).Of(StepSize.Large).Rule);
    }

    [Fact]
    public void A_task_counts_for_no_size_unless_it_built_one_whole_step_of_a_plan_with_sizes()
    {
        PastTask[] none =
        [
            new("fix", 9_000, Start, [new(Past, "a"), new(Past, "b")]),
            Built("e.1", 9_000),
            Built("e", 9_000),
            Built("a", 9_000, plan: Unsized),
            Built("a", 9_000, plan: new Address("SAL", "PL", 9)),
            Built("z", 9_000),
        ];

        var budget = Budget(Each, [.. Four, .. Enumerable.Repeat(none, 10).SelectMany(t => t)]);

        Assert.All(budget.Sizes, f => Assert.Equal(FigureRule.PastTasks, f.Rule));
    }

    [Fact]
    public void Only_the_steps_a_task_is_still_to_do_are_summed()
    {
        var budget = Budget(
            "- [ ] [[a]] {human} A.\n- [ ] [[b]] {plan} B.\n- [ ] [[c]] {dropped} C.\n- [x] [[d]] {small} D.\n- [ ] [[e]] {spends} E.\n- [ ] [[f]] {gate} Land.",
            Four);

        Assert.Equal([0, 1, 0], budget.Sizes.Select(f => f.Steps));
        Assert.Equal(200L, budget.Summed);
    }

    [Fact]
    public void A_step_split_into_parts_counts_once_by_its_own_size_until_its_parts_are_all_ticked()
    {
        var budget = Budget(
            "- [ ] [[a]] {large} A.\n  - [x] [[a.1]] One.\n  - [ ] [[a.2]] Two.\n  - [ ] [[a.3]] Three.\n- [ ] [[b]] B.\n  - [x] [[b.1]] One.",
            Four);

        Assert.Equal([0, 0, 1], budget.Sizes.Select(f => f.Steps));
        Assert.Equal(300L, budget.Summed);
    }

    [Fact]
    public void No_budget_is_worked_out_where_a_size_summed_has_nothing_to_take_a_figure_from()
    {
        var budget = Budget(Each, [.. Sized("a", 10), .. Sized("b", 9)]);

        Assert.Null(budget.Total);
        Assert.Equal([1_000L, null, null], Figures(budget));
        Assert.StartsWith("There is no figure for unmarked or large steps", budget.Refusal);
        Assert.Equal($"No budget is worked out. {budget.Refusal}", budget.Account()[^1]);
    }

    [Fact]
    public void A_size_no_step_summed_has_needs_no_figure()
    {
        var budget = Budget("- [ ] [[a]] {small} One.", Sized("a", 10));

        Assert.Equal(1_167L, budget.Total);
    }

    [Fact]
    public void A_plan_with_no_step_left_for_a_task_has_no_budget()
    {
        var budget = Budget("- [x] [[a]] One.\n- [ ] [[b]] {gate} Land.", Four);

        Assert.Null(budget.Total);
        Assert.NotNull(budget.Refusal);
    }

    [Fact]
    public void The_account_says_each_figures_rule_and_tasks_the_steps_summed_and_the_owners_share()
    {
        var budget = Budget(Each, [.. Four, .. Sized("c", 10)]);

        Assert.Equal(
            [
                "Small step: 100 weighted tokens, which a quarter of 4 past `reviewed` tasks used or less.",
                "Unmarked step: 200 weighted tokens, which half of 4 past `reviewed` tasks used or less.",
                "Large step: 1,000 weighted tokens, a quarter more than what three quarters of the last 10 tasks of the size used or less.",
                "Steps summed: 1 small, 1 unmarked, 1 large, which is 1,300 weighted tokens.",
                "The owner's share, a sixth of that: 217 weighted tokens.",
                "Budget: 1,517 weighted tokens.",
            ],
            budget.Account());
    }
}
