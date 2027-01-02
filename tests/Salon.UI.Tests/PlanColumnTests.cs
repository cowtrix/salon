using System.Text.RegularExpressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Plane;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class PlanColumnTests : PlaneContext
{
    private static readonly Address First = new("TST", "PL", 1);
    private static readonly Address Second = new("TST", "PL", 2);

    private static readonly PlanLandingView Waiting = new("d", "The moves land.", "abc123", Waits: true, Approved: false);
    private static readonly PlanChangeView Change = new(3, "One step more is needed.", ["Step e is added: e text.", "Budget: 500 tokens more, 1500 in all."]);

    private sealed class Moves : IPlanMoves
    {
        public List<string> Asked { get; } = [];

        public Task<CommandOutcome> FailStepAsync(string repository, Address plan, string letter, string note) => Take($"fail {plan}{letter} '{note}'");
        public Task<CommandOutcome> DropStepAsync(string repository, Address plan, string letter, string note) => Take($"drop {plan}{letter} '{note}'");

        /// <summary>What the next move answers; where null, done with the move's name.</summary>
        public TaskCompletionSource<CommandOutcome>? Held { get; set; }

        public bool Refuses { get; set; }

        private Task<CommandOutcome> Take(string asked)
        {
            Asked.Add(asked);
            return Held?.Task ?? Task.FromResult(new CommandOutcome(!Refuses, $"Answered: {asked}"));
        }

        public Task<CommandOutcome> ApprovePlanAsync(string repository, Address plan, long? budget) => Take($"approve plan {plan} {budget?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "as written"}");
        /// <summary>The landing each decision of one named, in the order they were asked.</summary>
        public List<string?> Named { get; } = [];

        private Task<CommandOutcome> Take(string asked, string? shown)
        {
            Named.Add(shown);
            return Take(asked);
        }

        public Task<CommandOutcome> ApproveLandingAsync(string repository, Address plan, string? shown = null) => Take($"approve {repository} {plan}", shown);
        public Task<CommandOutcome> SendBackLandingAsync(string repository, Address plan, string note, string? shown = null) => Take($"send back {plan} '{note}'", shown);
        public Task<CommandOutcome> RejectLandingAsync(string repository, Address plan, string reason, string? shown = null) => Take($"reject {plan} '{reason}'", shown);
        public Task<CommandOutcome> ApproveChangeAsync(string repository, Address plan, int number) => Take($"approve change {plan} {number}");
        public Task<CommandOutcome> RejectChangeAsync(string repository, Address plan, int number, string reason) => Take($"reject change {plan} {number} '{reason}'");
        public Task<CommandOutcome> RecheckAsync(string repository, Address plan) => Take($"recheck {plan}");
        public Task<CommandOutcome> RecheckAllAsync(string repository, Address plan) => Take($"recheck all {plan}");
        public Task<CommandOutcome> AddPlanBudgetAsync(string repository, Address plan, long tokens) => Take($"budget {plan} {tokens}");
        public Task<CommandOutcome> DeclineAsync(string repository, Address plan, string reason) => Take($"decline {plan} '{reason}'");
        public Task<CommandOutcome> MarkStepDoneAsync(string repository, Address plan, string letter, string note) => Take($"done {plan}{letter} '{note}'");
        public Task<CommandOutcome> AnswerChoiceAsync(string repository, Address plan, string choice, string? option, string? words) => Take($"answer {plan}{choice} {option} '{words}'");
    }

    private static PlanChoiceView Choice(string letter, string? taken = null, bool mayAnswer = true, params string[] holds)
    {
        var asked = new GateChoice(letter, "Which colour?", [new("a", true, "Red", "warm", "low"), new("b", false, "Blue", "cool", "low")]) { Text = "Which colour?" };
        var answer = taken is null ? null : new ChoiceAnswered { Choice = asked, Option = taken, By = "you" };
        return new PlanChoiceView(asked, answer, mayAnswer) { Holds = holds };
    }

    [Fact]
    public void A_choice_asked_away_from_a_gate_is_not_drawn_in_the_column_and_its_plan_waits_on_the_person()
    {
        var cut = Column(true, Gated(null) with { Choices = [Choice("e", holds: "d")] });

        Assert.Empty(cut.FindAll(".widget.choose"));
        Assert.True(Session.World.Find(WorldView.PlanNodeId(FakeFeed.Demo, First))!.WaitsOnHuman);
    }

    [Fact]
    public async Task A_human_step_whose_turn_has_come_waits_on_the_person_and_has_a_button_that_marks_it_done()
    {
        var cut = Column(true, new PlanView
        {
            Address = First,
            Title = "T",
            Landed = true,
            LeftToYou = ["b"],
            Steps = [new PlanStepView { Letter = "b", Text = "Look.", Human = true, YourTurn = true, MayMark = true, State = PlanStepState.Waiting }],
        });
        var step = WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b");

        Assert.Single(cut.FindAll(".plan-left"));
        // The plan has landed, so what waits is the follow-up and not the step.
        Assert.True(Session.World.Find(WorldView.FollowUpNodeId(FakeFeed.Demo, $"{First}b"))!.WaitsOnHuman);
        Assert.False(Session.World.Find(step)!.WaitsOnHuman);
        Assert.False(Session.World.Find(WorldView.PlanNodeId(FakeFeed.Demo, First))!.WaitsOnHuman);

        await cut.InvokeAsync(() => Session.Select(step));
        cut.Render();
        Complete(cut, ".column");

        Answers(cut, $"Answered: done {First}b ''");
    }

    [Fact]
    public async Task Above_a_steps_only_task_the_step_is_completed_and_once_it_has_a_second_task_nothing_of_the_step_stands_there()
    {
        var cut = Column(true, new PlanView
        {
            Address = First,
            Title = "T",
            Runs = true,
            Steps = [new PlanStepView { Letter = "b", Text = "Look.", Human = true, YourTurn = true, MayMark = true, State = PlanStepState.Waiting }],
        });
        var step = WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b");
        var task = new WorldNode { Id = "demo/only", Kind = NodeKind.Task, Label = "only", Parent = step, Repository = FakeFeed.Demo };
        var world = Session.World;
        await cut.InvokeAsync(() =>
        {
            Session.Show(new WorldView([.. world.Nodes, task], world.Links));
            Session.Select(step);
        });
        cut.Render();

        Assert.Equal(task.Id, Session.Selected);
        Complete(cut, ".step-of");
        Answers(cut, $"Answered: done {First}b ''");

        await cut.InvokeAsync(() => Session.Show(new WorldView([.. world.Nodes, task, task with { Id = "demo/second" }], world.Links)));
        cut.Render();

        Assert.Equal(task.Id, Session.Selected);
        Assert.Empty(cut.FindAll(".step-of"));
    }

    private static readonly StepFailure Earlier = new("b", "It did not open.", "Alex", "page", 1, default);
    private static readonly StepFailure Latest = Earlier with { Note = "It opens blank.", Seq = 2 };

    /// <summary>A landed plan with a step left to the person and step b, which failed where <paramref name="standing"/> is given.</summary>
    private static PlanView Tried(StepFailure? standing, StepMended? mend = null) => new()
    {
        Address = First,
        Title = "T",
        Landed = true,
        LeftToYou = ["a", "b"],
        Steps =
        [
            new PlanStepView { Letter = "a", Text = "Read.", Human = true, YourTurn = true, MayMark = true },
            new PlanStepView
            {
                Letter = "b", Text = "Look.", Human = true, YourTurn = standing is null || mend is not null, MayMark = true, Standing = standing, Mend = mend, Failures = [Earlier, Latest],
                State = standing is null || mend is not null ? PlanStepState.Waiting : PlanStepState.Failed,
            },
        ],
        Escalations = standing is null || mend is not null ? [] : [new PlanEscalationView("failed:b:2", "failed-b", "It failed.", Escalations.User) { Step = "b", Open = true }],
    };

    [Fact]
    public async Task A_failed_step_reads_failed_is_listed_apart_and_shows_its_standing_note_over_the_folded_earlier_one()
    {
        var cut = Column(true, Tried(Latest));

        Assert.Equal(2, cut.FindAll(".plan-left li").Count);
        Assert.Equal("Failed", cut.Find(".plan-failed h3").TextContent);
        Assert.StartsWith("b", cut.Find(".plan-failed li").TextContent);

        await SelectStep(cut, "b");

        Assert.Equal("failed", WorldSession.StateName(Session.World.Find(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b"))!));
        Assert.Equal("It opens blank.", cut.Find(".step-failures > .failure-note").TextContent);
        Assert.False(cut.Find(".step-failures details").HasAttribute("open"));
        Assert.Contains("It did not open.", cut.Find(".step-failures details").TextContent);
        Assert.Equal(["Complete step", "Fail step", "Drop step"], Buttons(cut).Where(label => label != "Message"));
    }

    /// <summary>A landed plan with a follow-up of each state: a ready, b failed, and c, which comes after a.</summary>
    private static PlanView LeftOver() => Tried(Latest) with
    {
        LeftToYou = ["a", "b", "c"],
        Steps =
        [
            .. Tried(Latest).Steps,
            new PlanStepView { Letter = "c", Text = "Print.", Human = true, After = ["a"], State = PlanStepState.Waiting },
        ],
    };

    [Fact]
    public void A_landed_plans_follow_up_not_yet_due_is_listed_apart_from_those_that_wait_on_you()
    {
        var cut = Column(true, LeftOver());

        string[] Listed(string section) => [.. cut.FindAll($"section[aria-label='{section}'] li").Select(li => li.TextContent.Trim())];

        Assert.Equal(["a"], Listed("Waiting on you"));
        Assert.Equal(["c"], Listed("Not yet due"));
        Assert.Equal(["b"], Listed("Failed"));
    }

    [Fact]
    public async Task A_follow_up_that_is_a_part_offers_only_that_parts_moves_and_each_names_its_plan_and_part()
    {
        static PlanStepView Part(string letter) => Persons(letter, "Look.") with
        {
            // A part that has been mended may be completed, failed again or dropped.
            Standing = Latest, Mend = new StepMended { Step = letter, Failure = Latest.Seq, Task = "20310304-0506-reviewed", Commit = "3b9c41d0e7a2" }, Failures = [Latest],
        };
        var cut = Column(true, new PlanView
        {
            Address = First,
            Title = "T",
            Landed = true,
            LeftToYou = ["c.1", "c.2"],
            Steps = [new PlanStepView { Letter = "c", Text = "Check.", State = PlanStepState.Waiting, Parts = [Part("c.1"), Part("c.2")] }],
        });

        await cut.InvokeAsync(() => Session.Select(WorldView.FollowUpNodeId(FakeFeed.Demo, $"{First}c.2")));
        cut.Render();

        Assert.Equal(["Complete step", "Fail step", "Drop step"], Buttons(cut).Where(label => label.EndsWith(" step", StringComparison.Ordinal)));
        Complete(cut, "div");
        Answers(cut, $"Answered: done {First}c.2 ''");
    }

    [Fact]
    public void A_Desks_offer_to_complete_a_landed_plans_step_completes_it_and_adds_nothing_to_what_waits()
    {
        Column(true, new PlanView
        {
            Address = First,
            Title = "T",
            Landed = true,
            LeftToYou = ["a"],
            Steps = [Persons("a", "Look.")],
        });
        var counted = Session.World.Nodes.Count(WaitRule.Counted);
        var cut = Draw(Offer(new PassedOffer(First, "a", null)));

        Assert.Equal(["Complete step"], Offered(cut));
        cut.Find(".toolbar button").Click();
        cut.Find(".toolbar button.primary").Click();

        cut.WaitForAssertion(() => Assert.Equal([$"done {First}a ''"], _moves.Asked));
        Assert.Equal(1, counted);
        Assert.Equal(counted, Session.World.Nodes.Count(WaitRule.Counted));
    }

    [Fact]
    public async Task Dropping_a_failed_step_asks_again_needs_a_note_keeps_it_where_refused_and_closes_once_dropped()
    {
        var cut = Column(true, Tried(Latest));
        await SelectStep(cut, "b");

        Press(cut, Bar, "Drop step");
        Assert.Single(cut.FindAll(".plan-moves [role=alertdialog]"));
        Press(cut, Bar, "Drop step");

        Assert.Empty(_moves.Asked);
        Assert.Contains("Give a note first.", Assert.Single(cut.FindAll(".plan-moves [role=alert]")).TextContent);

        _moves.Refuses = true;
        cut.Find($"{Bar} input").Change("Not needed now.");
        Press(cut, Bar, "Drop step");

        Answers(cut, "Answered: drop TST-PL-1b 'Not needed now.'");
        Assert.Equal("Not needed now.", cut.Find($"{Bar} input").GetAttribute("value"));

        _moves.Refuses = false;
        Press(cut, Bar, "Drop step");

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll($"{Bar} input")));
        Assert.Equal(2, _moves.Asked.Count);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_mended_step_waits_on_you_and_shows_what_mended_it_with_its_standing_note_unfolded(bool moving)
    {
        var cut = Column(moving, Tried(Latest, new StepMended { Step = "b", Failure = Latest.Seq, Task = "20261227-0900-reviewed", Commit = "3b9c41d0e7a2f5b8c6d1" }));

        await SelectStep(cut, "b");

        Assert.True(Session.World.Find(WorldView.FollowUpNodeId(FakeFeed.Demo, $"{First}b"))!.WaitsOnHuman);
        var mend = cut.Find(".step-failures > .step-mend").TextContent;
        Assert.Contains("20261227-0900-reviewed", mend);
        Assert.Contains("3b9c41d0e7a2", mend);
        Assert.Equal("It opens blank.", cut.Find(".step-failures > .failure-note").TextContent);
        Assert.Contains("It did not open.", cut.Find(".step-failures details").TextContent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_steps_failures_are_read_without_moves_and_once_none_stands_all_are_folded(bool stands)
    {
        var cut = Column(false, Tried(stands ? Latest : null));
        await SelectStep(cut, "b");

        Assert.Equal(stands ? 1 : 0, cut.FindAll(".step-failures > .failure-note").Count);
        Assert.Equal(stands ? 1 : 2, cut.FindAll(".step-failures details li").Count);
    }

    [Fact]
    public async Task Failing_a_step_needs_a_note_of_its_own_keeps_it_where_refused_and_closes_once_recorded()
    {
        var cut = Column(true, Tried(null));
        await SelectStep(cut, "b");

        Press(cut, Bar, "Complete step");
        cut.Find($"{Bar} input").Change("Looks fine.");
        Press(cut, Bar, "Cancel");
        Press(cut, Bar, "Fail step");
        Press(cut, Bar, "Fail step");

        Assert.Empty(_moves.Asked);
        Assert.Contains("Give a note first.", Assert.Single(cut.FindAll(".plan-moves [role=alert]")).TextContent);

        _moves.Refuses = true;
        cut.Find($"{Bar} input").Change("The field is hidden.");
        Press(cut, Bar, "Fail step");

        Answers(cut, "Answered: fail TST-PL-1b 'The field is hidden.'");
        Assert.Equal("The field is hidden.", cut.Find($"{Bar} input").GetAttribute("value"));

        _moves.Refuses = false;
        Press(cut, Bar, "Fail step");

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll($"{Bar} input")));
        Assert.Equal(2, _moves.Asked.Count);
    }

    private sealed class Feed : ITaskFeed
    {
        private readonly FakeFeed _tasks = new();

        public event Action? Changed { add { } remove { } }

        public IReadOnlyList<RepositoryPlan> Plans { get; set; } = [];
        public IReadOnlyList<RepositoryView> Repositories => _tasks.Repositories;
        public IReadOnlyList<TaskView> Tasks => [];
        public string? Problem => null;
        public TaskView? Find(string repository, string taskId) => null;
        public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);
        public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);
    }

    private readonly Moves _moves = new();
    private readonly Feed _feed = new();

    private static PlanView Running(Address? address = null) => new() { Address = address ?? First, Title = "T", Runs = true };

    private IRenderedComponent<WorldColumn> Column(bool moves, params PlanView[] plans)
    {
        Open("quiet-task", show: false);

        // Registered after the made-up world's, so it is the one the column is given.
        Services.AddSingleton<ITaskFeed>(_feed);
        if (moves)
        {
            Services.AddSingleton<IPlanMoves>(_moves);
        }

        _feed.Plans = [.. plans.Select(p => new RepositoryPlan(FakeFeed.Demo, p))];
        Session.Show(WorldView.Of([new(FakeFeed.Demo)], [], _feed.Plans));
        Session.Select(WorldView.PlanNodeId(FakeFeed.Demo, plans[0].Address));
        return Render<WorldColumn>(p => p.Add(x => x.Session, Session));
    }

    private async Task Select(IRenderedComponent<WorldColumn> cut, Address plan)
    {
        await cut.InvokeAsync(() => Session.Select(WorldView.PlanNodeId(FakeFeed.Demo, plan)));
        cut.Render();
    }

    private const string Bar = ".plan-moves .toolbar";

    private static List<string> Buttons(IRenderedComponent<WorldColumn> cut) => [.. cut.FindAll($"{Bar} button").Select(b => b.TextContent)];

    private static void Press(IRenderedComponent<WorldColumn> cut, string within, string label) =>
        cut.FindAll($"{within} button").Single(b => b.TextContent == label).Click();

    /// <summary>Opens the note's field of a step that is the person's, and completes it.</summary>
    private static void Complete(IRenderedComponent<WorldColumn> cut, string within)
    {
        Press(cut, within, "Complete step");
        Press(cut, $"{within} [role=group][aria-label='Complete step']", "Complete step");
    }

    private static void Answers(IRenderedComponent<WorldColumn> cut, string expected) =>
        cut.WaitForAssertion(() => Assert.Equal(expected, cut.Find(".plan-answer").TextContent));

    [Fact]
    public async Task A_plan_move_stays_sent_through_selecting_another_plan_and_marks_no_other()
    {
        var failed = new PlanFailedCheckView(BranchFailure.ForLanding, "process", "0123456789abcdef");
        var cut = Column(true, Running() with { FailedChecks = [failed] }, Running(Second) with { FailedChecks = [failed] });
        _moves.Held = new TaskCompletionSource<CommandOutcome>();

        Press(cut, Bar, "Rerun failed checks");
        Assert.Equal("Sent", cut.Find($"{Bar} .sent").TextContent);

        await Select(cut, Second);
        Assert.Empty(cut.FindAll(".sent"));
        Assert.False(cut.FindAll($"{Bar} button").Single(b => b.TextContent == "Rerun failed checks").HasAttribute("disabled"));

        await Select(cut, First);
        Assert.Equal("Sent", cut.Find($"{Bar} .sent").TextContent);
        Assert.True(cut.FindAll($"{Bar} button").Single(b => b.TextContent == "Rerun failed checks").HasAttribute("disabled"));
        Assert.Single(_moves.Asked);

        _moves.Held.SetResult(new CommandOutcome(false, "No checks run now."));
        Answers(cut, "No checks run now.");
        Assert.Empty(cut.FindAll(".sent"));
    }

    [Fact]
    public void A_failed_check_is_named_and_the_plans_checks_are_asked_for_again()
    {
        var cut = Column(true, Running() with { FailedChecks = [new PlanFailedCheckView(BranchFailure.ForLanding, "process", "0123456789abcdef")] });

        Assert.Equal("process failed for the landing, at 0123456789ab", cut.Find(".plan-checks li").TextContent.Trim());
        Press(cut, Bar, "Rerun failed checks");

        Answers(cut, $"Answered: recheck {First}");
    }

    [Fact]
    public void Every_check_is_asked_for_again_on_an_approved_plan_where_none_failed()
    {
        var cut = Column(true, Running());

        Assert.DoesNotContain(cut.FindAll($"{Bar} button"), b => b.TextContent == "Rerun failed checks");
        Press(cut, Bar, "Rerun all checks");

        Answers(cut, $"Answered: recheck all {First}");
    }

    [Fact]
    public void Every_check_is_not_asked_for_again_while_checks_run()
    {
        var under = new ChecksBegun { Commit = "867d7771a2b3", Checks = ["build"], Why = BranchFailure.AfterTask, At = DateTimeOffset.UnixEpoch };
        var cut = Column(true, Running() with { Checks = new PlanChecksView(null, under, null, null) });

        Assert.DoesNotContain(cut.FindAll($"{Bar} button"), b => b.TextContent == "Rerun all checks");
    }

    [Fact]
    public void Every_check_is_not_asked_for_again_of_a_declined_plan()
    {
        var cut = Column(true, new PlanView { Address = First, Title = "T", Declined = true, TasksUnderWay = 1 });

        Assert.DoesNotContain(cut.FindAll($"{Bar} button"), b => b.TextContent == "Rerun all checks");
    }

    private static PlanView Unapproved(long? budget, params string[] refusals) =>
        new() { Address = First, Title = "T", Unapproved = true, Budget = budget, Territory = ["src/**"], Refusals = refusals };

    /// <summary>A budget of a plan of one unmarked step, worked out over one past task or none.</summary>
    private static PlanBudget WorkedOut(params long[] past)
    {
        var plan = Plans.Read(First, "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        return PlanBudget.Of(plan, [plan], [.. past.Select(tokens => new PastTask("reviewed", tokens, default, []))]);
    }

    [Fact]
    public void A_plan_not_approved_shows_the_worked_out_budget_and_its_account_and_is_approved_on_it()
    {
        var cut = Column(true, Unapproved(null) with { WorkedOut = WorkedOut(6_000) });

        Assert.Contains("7,000", cut.Find(".plan-budget p").TextContent);
        Assert.Contains("owner's share", cut.Find(".plan-account").TextContent);
        Assert.DoesNotContain("7,000", cut.Find(".plan-account").TextContent);
        Assert.False(cut.Find(".plan-account").HasAttribute("open"));

        Press(cut, Bar, "Approve");
        Answers(cut, "Answered: approve plan TST-PL-1 as written");
    }

    [Fact]
    public void A_documents_budget_is_the_one_shown_with_the_working_of_the_steps_and_a_number_may_be_given_in_its_place()
    {
        var cut = Column(true, Unapproved(5_000) with { WorkedOut = WorkedOut(6_000) });

        Assert.Contains("5,000", cut.Find(".plan-budget p").TextContent);
        Assert.Equal("What its steps come to: 7,000 tokens", cut.Find(".plan-account summary").TextContent);
        Assert.Contains("owner's share", cut.Find(".plan-account").TextContent);
        Press(cut, Bar, "Other budget");
        cut.Find($"{Bar} input").Input("0");
        Assert.True(cut.FindAll($"{Bar} button").Single(b => b.TextContent == "Approve").HasAttribute("disabled"));
        cut.Find($"{Bar} input").Input("20000");

        Press(cut, Bar, "Approve");
        Answers(cut, "Answered: approve plan TST-PL-1 20000");
    }

    [Fact]
    public void A_shortened_total_of_the_steps_has_its_exact_figure_on_the_summary_and_makes_no_second_stop()
    {
        var cut = Column(true, Unapproved(20_000_000) with { WorkedOut = WorkedOut(6_000_000) });

        var summary = cut.Find(".plan-account summary");
        Assert.Equal("What its steps come to: 7.0M tokens", summary.TextContent);
        Assert.Contains("7,000,000", summary.GetAttribute("data-tip"));
        Assert.Empty(summary.QuerySelectorAll("[tabindex]"));
    }

    [Fact]
    public void Where_no_budget_is_named_or_worked_out_why_is_shown_and_one_must_be_given()
    {
        var cut = Column(true, Unapproved(null) with { WorkedOut = WorkedOut() });

        Assert.Contains("None", cut.Find(".plan-budget p").TextContent);
        Assert.Contains("No budget is worked out.", cut.Find(".plan-account").TextContent);
        Assert.True(cut.Find(".plan-account").HasAttribute("open"));
        Assert.True(cut.FindAll($"{Bar} button").Single(b => b.TextContent == "Approve").HasAttribute("disabled"));

        Press(cut, Bar, "Other budget");
        cut.Find($"{Bar} input").Input("20000");
        Press(cut, Bar, "Approve");
        Answers(cut, "Answered: approve plan TST-PL-1 20000");
    }

    [Fact]
    public void A_plan_not_approved_is_approved_with_its_documents_budget_or_another()
    {
        var cut = Column(true, Unapproved(5_000));

        Assert.Equal(["Approve", "Other budget", "Decline"], Buttons(cut));
        Assert.Contains("src/**", cut.Find(".plan-territory[open]").TextContent);
        Assert.Contains("5,000", cut.Find(".plan-budget p").TextContent);
        Assert.Empty(cut.FindAll(".plan-refusals"));
        Assert.Equal("not approved", WorldSession.StateName(Session.World.Find(WorldView.PlanNodeId(FakeFeed.Demo, First))!));

        Press(cut, Bar, "Approve");
        Answers(cut, "Answered: approve plan TST-PL-1 as written");
    }

    [Fact]
    public void A_plan_the_check_refuses_says_why_and_cannot_be_approved()
    {
        var cut = Column(true, Unapproved(5_000, "The last step of the plan that is not the person's must be a gate, so that everything in it lands."));

        Assert.Contains("must be a gate", cut.Find(".plan-refusals").TextContent);
        Assert.True(cut.FindAll($"{Bar} button").Single(b => b.TextContent == "Approve").HasAttribute("disabled"));
        Assert.Empty(_moves.Asked);
    }

    [Fact]
    public void A_waiting_landing_is_approved_sent_back_or_reverted_with_the_note_given()
    {
        var cut = Column(true, Running() with { Landing = Waiting });

        Assert.Contains("The moves land.", cut.Find(".plan-landing").TextContent);
        Assert.Equal(["Approve", "Send back", "Add budget", "Rerun all checks", "Revert…", "Decline"], Buttons(cut).Where(label => label != "Message"));
        Assert.Empty(cut.FindAll(".plan-carried"));
        Decides(cut);
    }

    [Fact]
    public async Task The_step_a_landing_waits_at_decides_it_as_the_plans_node_does()
    {
        var cut = Column(true, Gated(Waiting) with { Spent = new PlanSpent(100, 0, 5_000) });
        await SelectStep(cut, "d");

        Assert.Equal(["Approve", "Send back", "Revert…"], Buttons(cut).Where(label => label != "Message"));
        Assert.Empty(cut.FindAll(".meter"));
        Assert.Equal("Landing", cut.Find(".plan-landing h3").TextContent);
        // This feed reads neither the landing's tasks nor its diff.
        Assert.Equal(["The tasks cannot be read", "Size cannot be read"], cut.FindAll(".plan-landing p").Select(p => p.TextContent.Trim()));
        Assert.Single(cut.FindAll(".step-text"));
        Assert.Empty(cut.FindAll(".plan-budget"));
        Decides(cut);
    }

    [Theory]
    [InlineData(false, 11, "Revert 11 steps?")]
    [InlineData(true, 1, "Revert 1 step?")]
    [InlineData(false, 0, "Revert?")]
    public async Task Reverting_asks_first_with_the_steps_that_lose_their_ticks_and_cancelling_sends_nothing(bool atStep, int unticks, string question)
    {
        var cut = Column(true, Gated(Waiting with { Unticks = unticks }));
        if (atStep)
        {
            await SelectStep(cut, "d");
        }

        Press(cut, Bar, "Revert…");
        Assert.Equal(question, cut.Find("[role=alertdialog] span").TextContent.Trim());
        Assert.Equal(["Revert", "Cancel"], Buttons(cut));
        Assert.Empty(_moves.Asked);
        Press(cut, Bar, "Cancel");

        Assert.Empty(cut.FindAll("[role=alertdialog]"));
        Assert.Empty(_moves.Asked);
    }

    [Fact]
    public async Task Only_the_step_the_landing_waits_at_shows_its_moves()
    {
        var cut = Column(true, Gated(Waiting));

        await SelectStep(cut, "c");

        Assert.All(Buttons(cut), label => Assert.Equal("Message", label));
    }

    [Fact]
    public async Task A_gate_with_no_landing_shows_no_moves()
    {
        var cut = Column(true, Gated(null));

        await SelectStep(cut, "d");

        Assert.All(Buttons(cut), label => Assert.Equal("Message", label));
    }

    [Fact]
    public async Task An_approved_landing_is_approved_again_from_its_step()
    {
        var cut = Column(true, Gated(Waiting with { Approved = true }));
        await SelectStep(cut, "d");

        Assert.Contains("Approved, not yet merged.", cut.Find(".plan-landing").TextContent);
        Press(cut, Bar, "Approve again");
        Answers(cut, "Answered: approve demo TST-PL-1");
    }

    [Fact]
    public async Task A_move_made_at_the_gate_is_busy_and_answered_on_the_plans_node_too_and_outlasts_the_landing()
    {
        _moves.Held = new TaskCompletionSource<CommandOutcome>();
        var cut = Column(true, Gated(Waiting));
        await SelectStep(cut, "d");

        SendBack(cut, "Mend it.");
        await Select(cut, First);
        AllHeld(cut);

        await SelectStep(cut, "d");
        AllHeld(cut);
        await Show(cut, Gated(null));
        await cut.InvokeAsync(() => _moves.Held.SetResult(new CommandOutcome(true, "Sent back.")));

        Answers(cut, "Sent back.");
        Assert.Empty(cut.FindAll(".plan-landing"));
        await SelectStep(cut, "c");
        Assert.Empty(cut.FindAll(".plan-answer"));
        await Select(cut, First);
        Answers(cut, "Sent back.");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_note_and_a_question_do_not_pass_to_the_landing_that_takes_the_place_of_theirs(bool atStep)
    {
        var cut = Column(true, Gated(Waiting));
        if (atStep)
        {
            await SelectStep(cut, "d");
        }

        Press(cut, Bar, "Send back");
        cut.Find($"{Bar} input").Change("For the first.");
        await Show(cut, Gated(Waiting with { Commit = "def456" }));

        Assert.Empty(cut.FindAll($"{Bar} input"));
        SendBack(cut, null);
        Assert.Equal("Give a note first.", cut.Find(".plan-moves .banner.failed").TextContent);
        Assert.Empty(_moves.Asked);
    }

    private static void SendBack(IRenderedComponent<WorldColumn> cut, string? note)
    {
        Press(cut, Bar, "Send back");
        if (note is not null)
        {
            cut.Find($"{Bar} input").Change(note);
        }

        Press(cut, Bar, "Send back");
    }

    /// <summary>Every move is off while one is under way; Cancel and Message are not moves.</summary>
    private static void AllHeld(IRenderedComponent<WorldColumn> cut) =>
        Assert.All(
            cut.FindAll($"{Bar} button").Where(b => b.TextContent is not ("Cancel" or "Message")),
            b => Assert.True(b.HasAttribute("disabled")));

    [Theory]
    // With the gate shown and on the way back to it, and where the page can act and where it cannot.
    [InlineData(true, true)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public async Task Why_a_gate_asks_again_stands_in_the_plans_column_and_that_gates_alone(bool shown, bool moves)
    {
        var asks = new WithdrawnApproval("d", new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero), AsksAgainWhy.LandingFailed);
        var cut = Column(moves, Gated(shown ? Waiting : null) with { AsksAgain = asks });
        void Said()
        {
            var note = cut.Find(".plan-asks-again").TextContent;
            Assert.StartsWith("Gate d was approved 2026-", note);
            Assert.EndsWith(", and that approval was withdrawn. The landing's checks failed.", note);
            Assert.Empty(cut.FindAll("details .plan-asks-again"));
        }

        Said();
        await SelectStep(cut, "d");
        Said();
        await SelectStep(cut, "c");
        Assert.Empty(cut.FindAll(".plan-asks-again"));
    }

    private static PlanView Gated(PlanLandingView? landing) => Running() with
    {
        Steps =
        [
            new PlanStepView { Letter = "c", Text = "Three." },
            new PlanStepView { Letter = "d", Text = "**The moves.** The moves land.", State = landing is null ? PlanStepState.Ready : PlanStepState.AtGate },
        ],
        Landing = landing,
    };

    private async Task SelectStep(IRenderedComponent<WorldColumn> cut, string letter)
    {
        await cut.InvokeAsync(() => Session.Select(WorldView.PlanStepNodeId(FakeFeed.Demo, First, letter)));
        cut.Render();
    }

    private async Task Show(IRenderedComponent<WorldColumn> cut, PlanView plan)
    {
        _feed.Plans = [new RepositoryPlan(FakeFeed.Demo, plan)];
        await cut.InvokeAsync(() => Session.Show(WorldView.Of([new(FakeFeed.Demo)], [], _feed.Plans)));
        cut.Render();
    }

    /// <summary>Presses each of a waiting landing's moves and holds each to the command it asks for.</summary>
    private void Decides(IRenderedComponent<WorldColumn> cut)
    {
        Press(cut, Bar, "Approve");
        Answers(cut, "Answered: approve demo TST-PL-1");
        SendBack(cut, "Mend it.");
        Answers(cut, "Answered: send back TST-PL-1 'Mend it.'");
        Press(cut, Bar, "Cancel");
        Press(cut, Bar, "Revert…");
        Assert.Equal(2, _moves.Asked.Count);
        cut.Find($"{Bar} input").Change("Wrong way.");
        Press(cut, Bar, "Revert");
        Answers(cut, "Answered: reject TST-PL-1 'Wrong way.'");
        Assert.Equal(3, _moves.Asked.Count);
        // Each names the landing that was drawn.
        Assert.Equal(["abc123", "abc123", "abc123"], _moves.Named);
    }

    [Theory]
    [InlineData(false, "Carried checks:")]
    [InlineData(true, "No check run. All carried:")]
    public void A_landing_names_each_carried_check_with_the_commit_it_passed_at(bool noneRan, string said)
    {
        var carried = new CarriedRun("abc123", [new("build", "0123456789abcdef", 1), new("process", "fedcba9876543210", 2)], noneRan);
        var cut = Column(true, Running() with { Landing = Waiting with { Carried = carried } });

        Assert.Contains(said, cut.Find(".plan-landing").TextContent);
        Assert.Equal(["build passed at 0123456789ab", "process passed at fedcba987654"], cut.FindAll(".plan-carried li").Select(li => li.TextContent.Trim()));
    }

    [Theory]
    [InlineData(false, false, "Skipped checks:")]
    [InlineData(true, false, "No check run. All skipped:")]
    [InlineData(true, true, "No check run. Carried:")]
    public void A_landing_names_each_skipped_check_apart_from_the_carried_ones(bool noneRan, bool carried, string said)
    {
        var notRun = new CarriedRun("abc123", carried ? [new("build", "0123456789abcdef", 1)] : [], noneRan) { Skipped = ["test"] };
        var cut = Column(true, Running() with { Landing = Waiting with { Carried = notRun } });

        Assert.Contains(said, cut.Find(".plan-landing").TextContent);
        Assert.Equal(["test nothing it reads changed"], cut.FindAll(".plan-skipped li").Select(li => li.TextContent.Trim()));
        Assert.Equal(carried ? 1 : 0, cut.FindAll(".plan-carried li").Count);
    }

    [Theory]
    [InlineData(true, false, "No check run. Carried:")]
    [InlineData(false, true, "No check run. Skipped:")]
    public void A_landing_that_left_an_advisory_check_out_and_ran_none_names_it_apart_and_does_not_say_all(bool carried, bool skipped, string said)
    {
        var notRun = new CarriedRun("abc123", carried ? [new("build", "0123456789abcdef", 1)] : [], true) { Skipped = skipped ? ["test"] : [] };
        var cut = Column(true, Running() with { Landing = Waiting with { Carried = notRun, LeftOut = ["lint"] } });

        var landing = cut.Find(".plan-landing").TextContent;
        Assert.Contains(said, landing);
        Assert.DoesNotContain("All ", landing);
        Assert.Contains("Advisory, not run on this commit: lint", landing);
        Assert.Equal(carried ? ["build passed at 0123456789ab"] : [], cut.FindAll(".plan-carried li").Select(li => li.TextContent.Trim()));
        Assert.Equal(skipped ? ["test nothing it reads changed"] : [], cut.FindAll(".plan-skipped li").Select(li => li.TextContent.Trim()));
    }

    [Fact]
    public void A_landing_under_check_says_what_runs_before_there_is_a_landing()
    {
        var under = new ChecksBegun { Commit = "867d7771a2b3", Checks = ["build", "process"], Passed = ["build"], Why = BranchFailure.ForLanding, Gate = "d", At = DateTimeOffset.UnixEpoch };
        var doing = new PlanDoing(PlanDoingKind.Checking, "Checking the landing at d") { State = "Checking", Check = "process", Gate = "d" };
        var cut = Column(true, Gated(null) with { Checks = new PlanChecksView("d", under, "Started again: main moved (fa03c14).", null), Doing = doing });

        var said = cut.Find(".plan-doing").TextContent;
        Assert.Contains("process", said);
        Assert.DoesNotContain("moved", said);
        var why = cut.Find(".plan-doing button[aria-label=Why]").GetAttribute("data-tip");
        Assert.Contains("Checking the landing at d", why);
        Assert.Contains("Started again: main moved (fa03c14).", why);
        Assert.Empty(cut.FindAll(".plan-landing"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void Each_step_that_is_next_is_listed_with_its_letter_apart_from_its_title(int many)
    {
        PlanNextStep[] steps = [new("b", "Second"), new("c", "Third")];
        var cut = Column(true, Running() with { Doing = new PlanDoing(PlanDoingKind.Waiting, "Waiting for a free place") { Next = steps[..many] } });

        Assert.Equal(steps[..many].Select(step => step.Letter), cut.FindAll(".plan-next .step-letter").Select(letter => letter.TextContent));
        Assert.Equal(many, cut.FindAll(".plan-next dd").Count);
    }

    [Theory]
    [InlineData("No free place", null)]
    [InlineData("test failed. The owner waits for the usage limit", "test failed")]
    public async Task In_its_owners_turn_a_plans_line_drops_the_wait_and_keeps_what_it_stopped_on_and_what_is_next(string wait, string? stoppedOn)
    {
        var doing = new PlanDoing(PlanDoingKind.Waiting, wait) { StoppedOn = stoppedOn, Cause = WaitCause.FreePlace, Next = [new("b", "A totals row")] };
        var plan = Running() with { Doing = doing };
        var cut = Column(true, plan);
        var turning = new HashSet<string>([WorldView.PlanNodeId(FakeFeed.Demo, plan.Address)]);

        await cut.InvokeAsync(() => Session.Show(new WorldView(WorldView.PausingOverTurns(Session.World.Nodes, turning), Session.World.Links)));
        cut.Render();

        var said = cut.Find(".plan-doing").TextContent;
        Assert.DoesNotContain(wait, said);
        Assert.Contains("A totals row", said);
        Assert.Equal(stoppedOn is null ? [] : [stoppedOn], cut.FindAll(".plan-doing-state").Select(s => s.TextContent));
    }

    [Theory]
    [InlineData("Started again: main moved (fa03c14).", null, "Checks restarted")]
    [InlineData(null, "Result on fa03c14 dropped: the branch moved (867d777).", "Result dropped")]
    [InlineData("Started again: main moved (fa03c14).", "Result on fa03c14 dropped: the branch moved (867d777).", "Checks restarted")]
    [InlineData(null, null, null)]
    public async Task In_its_owners_turn_the_why_button_never_stands_without_words(string? restarted, string? dropped, string? words)
    {
        var doing = new PlanDoing(PlanDoingKind.Waiting, "a free place") { Cause = WaitCause.FreePlace, Next = [new("b", "A totals row")] };
        var plan = Running() with { Doing = doing, Checks = new PlanChecksView(null, null, restarted, dropped) };
        var cut = Column(true, plan);
        var turning = new HashSet<string>([WorldView.PlanNodeId(FakeFeed.Demo, plan.Address)]);

        await cut.InvokeAsync(() => Session.Show(new WorldView(WorldView.PausingOverTurns(Session.World.Nodes, turning), Session.World.Links)));
        cut.Render();

        Assert.Contains("A totals row", cut.Find(".plan-doing").TextContent);
        Assert.Equal(words is null ? [] : [words], cut.FindAll(".plan-doing-state").Select(s => s.TextContent));
        Assert.Equal(words is null ? 0 : 1, cut.FindAll(".plan-doing button[aria-label=Why]").Count);
        // The sign is of a wait or a stop, and this says neither.
        Assert.Empty(cut.FindAll(".plan-doing path.sign-shape"));
    }

    [Fact]
    public void A_failed_check_and_a_waiting_decision_are_shown_without_asking()
    {
        var failed = new PlanFailedCheckView(BranchFailure.AfterTask, "test", "0123456789abcdef");
        var cut = Column(true, Gated(Waiting) with { Doing = new PlanDoing(PlanDoingKind.Stopped, "Gate d waits on you"), FailedChecks = [failed] });

        Assert.Contains("Gate d waits on you", cut.Find(".plan-doing").TextContent);
        Assert.NotEmpty(cut.FindAll(".plan-landing"));
        Assert.Contains("test failed", cut.Find(".plan-checks").TextContent);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_stopped_plan_shows_the_waiting_on_you_sign_unless_its_owner_mends_the_stop(bool ownerMends)
    {
        var cut = Column(true, Gated(Waiting) with { Doing = new PlanDoing(PlanDoingKind.Stopped, "Gate d waits on you") { OwnerMends = ownerMends } });

        Assert.Equal(ownerMends ? PlaneIcons.Stalled : PlaneIcons.Sign(NodeState.AwaitingHuman).Path, cut.Find(".plan-doing path.sign-shape").GetAttribute("d"));
    }

    [Fact]
    public async Task A_plan_header_and_a_step_header_say_the_address_once()
    {
        var cut = Column(true, Gated(null));

        Assert.Equal("T", cut.Find(".column-head h2").TextContent.Trim());
        Assert.Equal("TST-PL-1", cut.Find(".column-head code.address").TextContent);

        await SelectStep(cut, "d");

        Assert.Equal("d", cut.Find(".column-head h2 .step-letter").TextContent);
        Assert.Equal("d The moves", cut.Find(".column-head h2").TextContent.Trim());
        Assert.Equal("TST-PL-1d", cut.Find(".column-head code.address").TextContent);
    }

    [Theory]
    [InlineData("Started again: main moved (fa03c14).", null, "Checks restarted")]
    [InlineData(null, "Result on fa03c14 dropped: the branch moved (867d777).", "Result dropped")]
    public void With_nothing_under_way_a_restart_and_a_dropped_result_are_told_apart(string? restarted, string? dropped, string heading)
    {
        var cut = Column(true, Running() with { Checks = new PlanChecksView(null, null, restarted, dropped) });

        Assert.Equal(heading, cut.Find(".plan-doing-state").TextContent);
        Assert.Contains(restarted ?? dropped!, cut.Find(".plan-doing button[aria-label=Why]").GetAttribute("data-tip"));
    }

    [Fact]
    public void An_approved_landing_is_not_decided_anew()
    {
        var cut = Column(true, Running() with { Landing = Waiting with { Approved = true } });

        Assert.Contains("Approved, not yet merged.", cut.Find(".plan-landing").TextContent);
        Assert.Equal(["Approve again", "Add budget", "Rerun all checks", "Decline"], Buttons(cut).Where(label => label != "Message"));
        Press(cut, Bar, "Approve again");
        Answers(cut, "Answered: approve demo TST-PL-1");
    }

    [Fact]
    public void An_approved_landing_the_branch_has_moved_from_is_not_approved_again()
    {
        var cut = Column(true, Running() with { Landing = Waiting with { Waits = false, Approved = true } });

        Assert.Contains("Approved, not yet merged.", cut.Find(".plan-landing").TextContent);
        Assert.Equal(["Add budget", "Rerun all checks", "Decline"], Buttons(cut).Where(label => label != "Message"));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task A_gate_shows_each_quotation_under_what_it_is_quoted_from(bool atStep, bool approved)
    {
        var cut = Column(true, Gated(Waiting with
        {
            Approved = approved,
            Quotes =
            [
                new("`docs/a.md`, \"Why\"", $"Read **this** first.\n\n{Samples.Markup}", true),
                new("account of TST-PL-1z", "", false),
            ],
        }));
        if (atStep)
        {
            await SelectStep(cut, "d");
        }

        var quotes = cut.FindAll(".plan-landing .gate-quote");
        Assert.Equal(["docs/a.md, \"Why\"", "TST-PL-1z"], quotes.Select(q => q.QuerySelector(".quote-source")!.TextContent.Trim()));
        Assert.Contains("Not found", quotes[1].TextContent);
        Assert.Empty(quotes[1].QuerySelectorAll("button"));

        quotes[0].QuerySelector("button")!.Click();
        var dialog = cut.Find("[role=dialog]");
        Assert.Equal("this", dialog.QuerySelector("strong")!.TextContent);
        Assert.Contains(Samples.Markup, dialog.TextContent);
        Assert.Empty(dialog.QuerySelectorAll("script, b"));
    }

    private const string Opening = "Shared opening of the account.";

    private static readonly string FirstAccount = $"{Opening}\n\n# First heading\n\nOnly the first says this.";

    private static readonly string SecondAccount =
        $"{Opening}\n\n## Second heading\n\nA word of *emphasis* here.\n\n- one\n- two\n\n```\nvar code = 1;\n```\n\n| A | B |\n|---|---|\n| wide cell | another wide cell |\n\nSee [the docs](https://example.com/docs).\n\nFinal paragraph.";

    private static PlanView Accounted(params GateQuote[] quotes) => Running() with
    {
        Steps =
        [
            new PlanStepView { Letter = "f", Text = "**Task facts beside the toolbar.** Body.", State = PlanStepState.Done },
            new PlanStepView { Letter = "g", Text = "**Plan results below the toolbar.** Body.", State = PlanStepState.Done },
        ],
        Landing = Waiting with { Quotes = quotes },
    };

    [Fact]
    public void A_list_of_accounts_is_headed_once_and_each_row_leads_with_its_step_and_has_its_address_for_a_tip()
    {
        var cut = Column(true, Accounted(new("account of TST-PL-1f", FirstAccount, true), new("account of TST-PL-1g", SecondAccount, true)));

        Assert.Equal(["Accounts"], cut.FindAll(".quote-group").Select(h => h.TextContent));
        var rows = cut.FindAll(".gate-quote .quote-source");
        Assert.Equal(["f · Task facts beside the toolbar", "g · Plan results below the toolbar"], rows.Select(r => r.TextContent.Trim()));
        Assert.Equal(["TST-PL-1f", "TST-PL-1g"], rows.Select(r => r.GetAttribute("data-tip")));
        Assert.All(rows, row => Assert.Equal("0", row.GetAttribute("tabindex")));
    }

    [Fact]
    public void Two_accounts_with_one_opening_each_open_their_own_whole_text_once()
    {
        var cut = Column(true, Accounted(new("account of TST-PL-1f", FirstAccount, true, 7), new("account of TST-PL-1g", SecondAccount, true)));

        Assert.Equal([Opening, Opening], cut.FindAll(".first-line").Select(l => l.TextContent));
        Assert.Contains("Cut: 7 more characters", cut.Find(".plan-landing").TextContent);

        cut.FindAll(".long-preview")[1].Click();

        var dialog = cut.Find("[role=dialog]");
        Assert.Equal("TST-PL-1g Plan results below the toolbar", dialog.GetAttribute("aria-label"));
        Assert.Equal("TST-PL-1g Plan results below the toolbar", dialog.QuerySelector("h2")!.TextContent);
        var body = dialog.QuerySelector(".text-modal-body")!;
        Assert.Equal("Second heading", body.QuerySelector("h4")!.TextContent);
        Assert.Equal("emphasis", body.QuerySelector("em")!.TextContent);
        Assert.Equal(["one", "two"], body.QuerySelectorAll("li").Select(li => li.TextContent));
        Assert.Contains("var code = 1;", body.QuerySelector("pre code")!.TextContent);
        Assert.Equal("Final paragraph.", body.QuerySelectorAll("p").Last().TextContent);
        Assert.Single(body.QuerySelectorAll("p"), p => p.TextContent == Opening);
        Assert.NotNull(body.QuerySelector("table"));
        Assert.Equal("https://example.com/docs", body.QuerySelector("a")!.GetAttribute("href"));
        Assert.DoesNotContain("Only the first", dialog.TextContent);

        dialog.QuerySelector(".long-close")!.Click();
        Assert.Empty(cut.FindAll("[role=dialog]"));

        cut.FindAll(".long-preview")[0].Click();

        dialog = cut.Find("[role=dialog]");
        Assert.Equal("TST-PL-1f Task facts beside the toolbar", dialog.GetAttribute("aria-label"));
        Assert.Equal("First heading", dialog.QuerySelector("h4")!.TextContent);
        Assert.Contains("Only the first says this.", dialog.TextContent);
        Assert.DoesNotContain("Final paragraph.", dialog.TextContent);
    }

    [Fact]
    public void A_mixed_list_keeps_its_order_has_no_group_heading_and_names_an_unresolved_step_by_its_address()
    {
        var cut = Column(true, Accounted(
            new("account of TST-PL-1g", "One.\n\nTwo.", true),
            new("`docs/a.md`, \"Why\"", "Words.\n\nMore.", true),
            new("account of TST-PL-1z", "Lost.\n\nStep.", true),
            new("account of TST-PL-2f", "Other.\n\nPlan.", true),
            new("added lines holding `words`", "`a.cs`:\n\n```\nwords\n```", true)));

        Assert.Empty(cut.FindAll(".quote-group"));
        Assert.Equal(["g · Plan results below the toolbar", "docs/a.md, \"Why\"", "TST-PL-1z", "TST-PL-2f", "added lines holding words"],
            cut.FindAll(".gate-quote .quote-source").Select(r => r.TextContent.Trim()));

        cut.FindAll(".long-preview")[2].Click();

        Assert.Equal("TST-PL-1z", cut.Find("[role=dialog]").GetAttribute("aria-label"));
        cut.Find("[role=dialog]").QuerySelector(".long-close")!.Click();
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    private static PlanView Counted(long used, long budget) => Running() with { Spent = new PlanSpent(used, 0, budget) };

    /// <summary>Opens the number box, where it is not open, and adds what is typed in it; with nothing typed, nought.</summary>
    private static void AddOther(IRenderedComponent<WorldColumn> cut, string? typed = null)
    {
        if (cut.FindAll($"{Bar} input[type=number]").Count == 0)
        {
            Press(cut, Bar, "Add budget");
        }

        if (typed is not null)
        {
            cut.Find($"{Bar} input").Change(typed);
        }

        Press(cut, Bar, "Add");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_plans_budget_has_a_tip_that_the_keyboard_can_reach(bool unapproved)
    {
        var cut = Column(true, unapproved ? Unapproved(5_000) : Counted(100, 5_000));

        var shown = cut.Find(".plan-budget b");
        Assert.True(shown.HasAttribute("data-tip"));
        Assert.Equal("0", shown.GetAttribute("tabindex"));
    }

    private static IEnumerable<string> Listed(IRenderedComponent<WorldColumn> cut) => cut.FindAll(".plan-steps .step-letter").Select(s => s.TextContent);

    [Fact]
    public void A_dropped_step_reads_dropped_in_the_list_and_not_as_not_started()
    {
        var plan = Running() with
        {
            Steps = [new PlanStepView { Letter = "c", Text = "Three.", State = PlanStepState.Dropped, Dropped = true }, new PlanStepView { Letter = "d", Text = "Four.", State = PlanStepState.Waiting }],
        };
        var cut = Column(true, plan);

        var rows = cut.FindAll(".plan-steps .step-row");
        Assert.Contains("dropped", rows[0].TextContent);
        Assert.DoesNotContain("not started", rows[0].TextContent);
        Assert.Contains("not started", rows[1].TextContent);
    }

    [Fact]
    public void A_plans_steps_are_each_listed_with_title_state_and_waits_as_text_and_a_choice_is_not_one_of_them()
    {
        var plan = Running() with
        {
            Steps =
            [
                new PlanStepView { Letter = "c", Text = "**The record.** It is kept.", State = PlanStepState.Done },
                new PlanStepView
                {
                    Letter = "d", Text = "**The resuming.** It is taken up.", State = PlanStepState.Waiting, After = ["c", "e"], AfterChoices = ["e"],
                    AfterElsewhere = [new(new("TST", "PL", 2), "a")], AfterWhole = [new("TST", "TK", 7)],
                },
                new PlanStepView { Letter = "f", Text = "**The trial.** It is tried.", State = PlanStepState.Ready, Human = true, Spends = true },
            ],
            Choices = [Choice("e", holds: "d")],
        };
        var cut = Column(true, plan);

        Assert.Equal(["c", "d", "f"], Listed(cut));
        var rows = cut.FindAll(".plan-steps .step-row").Select(r => r.TextContent).ToList();
        Assert.Contains("The record", rows[0]);
        Assert.Contains("done", rows[0]);
        Assert.Contains("The resuming", rows[1]);
        Assert.Contains("not started", rows[1]);
        Assert.Contains("after c, choice e, TST-PL-2a, TST-TK-7", rows[1]);
        Assert.Contains("yours", rows[2]);
        Assert.Contains("spends", rows[2]);

        ColumnOrder.Holds(cut);
    }

    [Fact]
    public async Task A_row_of_the_list_selects_its_step()
    {
        var cut = Column(true, Running() with { Steps = [new PlanStepView { Letter = "c", Text = "Three." }, new PlanStepView { Letter = "d", Text = "Four." }] });

        await cut.InvokeAsync(() => cut.FindAll(".plan-steps .step-row")[1].Click());

        Assert.Equal(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "d"), Session.Selected);
    }

    [Fact]
    public void A_step_the_shown_world_does_not_hold_yet_is_left_out_of_the_list()
    {
        var plan = Running() with { Steps = [new PlanStepView { Letter = "a", Text = "One." }] };
        var cut = Column(true, plan);

        // The feed tells of a step added before the page has shown a world that holds it.
        _feed.Plans = [new RepositoryPlan(FakeFeed.Demo, plan with { Steps = [.. plan.Steps, new PlanStepView { Letter = "b", Text = "Two." }] })];
        cut.Render();

        Assert.Equal(["a"], cut.FindAll(".plan-steps .step-letter").Select(s => s.TextContent));
    }

    [Fact]
    public void A_draft_that_gives_a_letter_twice_still_has_its_list()
    {
        var cut = Column(true, new PlanView { Address = First, Unapproved = true, Steps = [new PlanStepView { Letter = "a", Text = "One." }, new PlanStepView { Letter = "a", Text = "Two." }] });

        Assert.Equal(["a"], cut.FindAll(".plan-steps .step-letter").Select(s => s.TextContent));
    }

    [Fact]
    public async Task An_overrun_is_a_letter_that_selects_its_step_and_an_amount_without_the_title()
    {
        var over = new PlanStepView { Letter = "b", Text = "Two.", OverEstimate = 16_400 };
        var cut = Column(true, Running() with { Steps = [new PlanStepView { Letter = "a", Text = "One." }, over] });
        var plan = WorldView.PlanNodeId(FakeFeed.Demo, First);
        var world = Session.World;
        await cut.InvokeAsync(() => Session.Show(new WorldView(world.Nodes.Select(n => n.Id == plan ? n with { StepsOver = [over] } : n), world.Links)));
        cut.Render();

        var line = cut.Find(".plan-over li");
        Assert.Contains("tokens", line.TextContent);
        Assert.DoesNotContain("Two", line.TextContent);

        await cut.InvokeAsync(() => cut.Find(".plan-over button").Click());

        Assert.Equal(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b"), Session.Selected);
    }

    [Fact]
    public void A_plans_steps_are_headed_by_the_gate_that_lands_them()
    {
        var plan = Running() with
        {
            Steps =
            [
                new PlanStepView { Letter = "a", Text = "One.", LandsAt = "b" },
                new PlanStepView { Letter = "b", Text = "Land.", Gate = true, LandsAt = "b" },
                new PlanStepView { Letter = "c", Text = "Two.", LandsAt = "d" },
                new PlanStepView { Letter = "d", Text = "Land again.", Gate = true, LandsAt = "d" },
                new PlanStepView { Letter = "e", Text = "Look.", Human = true, Follows = "b" },
                new PlanStepView { Letter = "f", Text = "Think.", Human = true },
            ],
        };
        var cut = Column(true, plan);

        Assert.Equal(
            ["Lands at gate b: a b", "After gate b: e", "Lands at gate d: c d", "No gate: f"],
            cut.FindAll(".plan-steps .step-group").Select(g => $"{g.QuerySelector("h3")!.TextContent}: {string.Join(' ', g.QuerySelectorAll(".step-letter").Select(s => s.TextContent))}"));
    }

    [Theory]
    [InlineData(false, false, false)]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    public void A_landed_group_is_a_fold_that_is_open_where_a_row_of_it_waits_on_you_or_has_failed(bool yours, bool failed, bool open)
    {
        var plan = Running() with
        {
            LandedGates = ["b"],
            Steps =
            [
                new PlanStepView
                {
                    Letter = "a", Text = "One.", State = PlanStepState.Done, LandsAt = "b",
                    Parts = [new PlanStepView { Letter = "a.1", Text = "Half.", Human = yours, YourTurn = yours, Standing = failed ? Latest : null }],
                },
                new PlanStepView { Letter = "b", Text = "Land.", Gate = true, State = PlanStepState.Done, LandsAt = "b" },
                new PlanStepView { Letter = "c", Text = "Two.", LandsAt = "d" },
                new PlanStepView { Letter = "d", Text = "Land again.", Gate = true, LandsAt = "d" },
            ],
        };
        var cut = Column(true, plan);

        var fold = cut.Find(".plan-steps details");
        Assert.Equal(["a", "b"], fold.QuerySelectorAll(".step-letter").Select(s => s.TextContent));
        Assert.Equal(open, fold.HasAttribute("open"));
        ColumnOrder.Holds(cut);
    }

    [Theory]
    [InlineData(false, "b")]
    [InlineData(false, "b.2")]
    [InlineData(true, "b")]
    [InlineData(true, "b.2")]
    public async Task The_letter_of_a_step_that_waits_on_you_selects_its_step(bool landed, string letter)
    {
        var yours = Persons(letter, "Look.");
        var plan = Running() with
        {
            Runs = !landed,
            Landed = landed,
            LeftToYou = landed ? [letter] : [],
            Steps = [letter == "b" ? yours : new PlanStepView { Letter = "b", Text = "Two.", Parts = [yours] }],
        };
        var cut = Column(true, plan);

        await cut.InvokeAsync(() => cut.Find(".plan-left button").Click());

        Assert.Equal(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b"), Session.Selected);
    }

    [Fact]
    public void A_plans_column_draws_a_gates_quotes_open_and_above_the_figures_and_no_choice()
    {
        var landing = Waiting with
        {
            Quotes = [new GateQuote("The plan", "Quoted words.", true)],
            Choices = [Choice("c")],
        };
        var plan = Gated(landing) with
        {
            Choices = [Choice("e", holds: "d")],
            Spent = new PlanSpent(100, 0, 5_000),
        };
        var cut = Column(true, plan);

        Assert.Single(cut.FindAll(".plan-landing .gate-quote"));
        Assert.Empty(cut.FindAll(".widget.choose"));
        Assert.Empty(cut.FindAll("details .plan-landing"));
        Assert.NotEmpty(cut.FindAll(".plan-budget"));
        Assert.NotEmpty(cut.FindAll(".plan-steps"));
        ColumnOrder.Holds(cut);
    }

    [Fact]
    public void A_plan_out_of_budget_shows_its_meter_and_counts_what_is_left_and_kept()
    {
        var plan = Running() with
        {
            Steps = [new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Done }, new PlanStepView { Letter = "b", Text = "Two.", State = PlanStepState.Waiting }, new PlanStepView { Letter = "c", Text = "Three.", State = PlanStepState.Ready }],
            Spent = new PlanSpent(5_000, 500, 5_000),
        };
        var cut = Column(true, plan);

        Assert.Single(cut.FindAll(".plan-budget .meter.over"));
        Assert.Equal(["Left to do2", "Kept1"], cut.FindAll(".plan-out > div").Select(d => d.TextContent));
    }

    [Fact]
    public void What_a_running_plan_has_used_is_shown_as_a_bar_with_its_figures_as_a_tip()
    {
        var cut = Column(true, Running() with { Spent = new PlanSpent(1_000, 200, 5_000) });

        var bar = cut.Find(".plan-budget .meter");
        Assert.Equal("1,200 of 5,000 tokens used", bar.GetAttribute("aria-label"));
        Assert.Equal("""[["Used","1,200"],["Limit","5,000"],["Left","3,800"]]""", bar.GetAttribute("data-tip-rows"));
        Assert.Equal("img", bar.GetAttribute("role"));
        Assert.Equal("0", bar.GetAttribute("tabindex"));
        Assert.Equal("width: 24%", bar.QuerySelector("span")!.GetAttribute("style"));
    }

    [Theory]
    [InlineData(749, "meter", "74.9%")]
    [InlineData(750, "meter near", "75%")]
    [InlineData(999, "meter near", "99.9%")]
    [InlineData(1_000, "meter over", "100%")]
    [InlineData(1_500, "meter over", "100%")]
    public void The_bar_is_amber_from_three_quarters_red_when_used_up_and_never_past_full(long used, string classes, string width)
    {
        var cut = Column(true, Counted(used, 1_000));

        var bar = cut.Find(".plan-budget .meter");
        Assert.Equal(classes, bar.GetAttribute("class")!.Trim());
        Assert.Equal($"width: {width}", bar.QuerySelector("span")!.GetAttribute("style"));
    }

    [Theory]
    [InlineData("+10%", 5_000, "500", 500)]
    [InlineData("+25%", 5_000, "1,250", 1_250)]
    [InlineData("+50%", 5_000, "2,500", 2_500)]
    [InlineData("+10%", 1_005, "101", 101)]
    [InlineData("+10%", 3, "1", 1)]
    public void Each_share_of_the_budget_says_what_it_adds_and_adds_it(string label, long budget, string added, long tokens)
    {
        var cut = Column(true, Counted(1, budget));
        Press(cut, Bar, "Add budget");

        var button = cut.FindAll($"{Bar} button").Single(b => b.TextContent == label);
        Assert.Contains($" {added} ", button.GetAttribute("data-tip"));
        button.Click();

        Answers(cut, $"Answered: budget TST-PL-1 {tokens}");
    }

    [Fact]
    public void Adding_budget_gives_shares_of_it_and_a_box_for_a_number()
    {
        var cut = Column(true, Counted(100, 5_000));

        Assert.Equal(["Add budget", "Rerun all checks", "Decline"], Buttons(cut).Where(label => label != "Message"));
        Press(cut, Bar, "Add budget");
        Assert.Equal(["+10%", "+25%", "+50%", "Add", "Cancel"], Buttons(cut));
        AddOther(cut, "1234");

        Answers(cut, "Answered: budget TST-PL-1 1234");
    }

    [Theory]
    [InlineData(5_000, 5_000, "Add 1,250", 1_250)]
    [InlineData(5_001, 5_000, "Add 1,250", 1_250)]
    [InlineData(9_000, 5_000, "Add 4,001", 4_001)]
    public void A_plan_out_of_budget_is_offered_a_quarter_more_or_what_clears_what_it_used(long used, long budget, string label, long tokens)
    {
        var cut = Column(true, Counted(used, budget));

        Assert.Equal([label, "Other amount", "Rerun all checks", "Decline"], Buttons(cut).Where(one => one != "Message"));
        Press(cut, Bar, label);

        Answers(cut, $"Answered: budget TST-PL-1 {tokens}");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void With_no_figures_or_no_budget_no_share_is_offered_and_a_number_may_still_be_added(bool noBudget)
    {
        var cut = Column(true, noBudget ? Counted(0, 0) : Running());

        Assert.Empty(cut.FindAll(".plan-budget .meter"));
        Press(cut, Bar, "Add budget");
        Assert.Equal(["Add", "Cancel"], Buttons(cut));
        AddOther(cut, "5000");

        Answers(cut, "Answered: budget TST-PL-1 5000");
    }

    [Fact]
    public async Task A_number_typed_for_one_plan_is_not_sent_for_another()
    {
        var cut = Column(true, Running(), Running(Second));
        Press(cut, Bar, "Add budget");
        cut.Find($"{Bar} input").Change("5000");

        await Select(cut, Second);

        Assert.Empty(cut.FindAll($"{Bar} input"));
        AddOther(cut);
        Answers(cut, "Answered: budget TST-PL-2 0");
    }

    [Fact]
    public void While_a_move_is_under_way_nothing_may_be_added()
    {
        _moves.Held = new TaskCompletionSource<CommandOutcome>();
        var cut = Column(true, Counted(100, 5_000));
        Press(cut, Bar, "Add budget");

        Press(cut, Bar, "+10%");

        Assert.All(cut.FindAll($"{Bar} button, {Bar} input"), b => Assert.True(b.HasAttribute("disabled")));
        Assert.Single(_moves.Asked);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_plan_that_does_not_run_shows_nothing_of_a_budget_used(bool unapproved)
    {
        var cut = Column(true, unapproved ? Unapproved(5_000) : new PlanView { Address = First, Finished = true, TasksUnderWay = 1 });

        Assert.Empty(cut.FindAll(".meter"));
        Assert.DoesNotContain("used", string.Concat(cut.FindAll(".plan-budget").Select(block => block.TextContent)));
    }

    [Theory]
    [InlineData(5_000, "1,200 tokens used of 5,000 · 3,800 left")]
    [InlineData(0, "1,200 tokens used")]
    public void A_running_plans_budget_says_in_view_what_is_used_and_what_is_left_of_a_limit(long budget, string said)
    {
        var cut = Column(true, Counted(1_200, budget));

        var line = string.Join(' ', cut.Find(".plan-budget p > span").TextContent.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        Assert.Equal(said, line);
        // With no limit there is nothing to measure against.
        Assert.Equal(budget > 0 ? 1 : 0, cut.FindAll(".plan-budget .meter").Count);
    }

    [Fact]
    public async Task After_an_approval_the_column_gives_the_budget_once_and_counts_no_steps()
    {
        PlanStepView[] steps = [new() { Letter = "a", Text = "One." }, new() { Letter = "b", Text = "Land.", After = ["a"] }];
        var cut = Column(true, Unapproved(7_000) with { Steps = steps });
        _moves.Held = new TaskCompletionSource<CommandOutcome>();
        Press(cut, Bar, "Approve");

        // What a real approval leaves: a plan that runs, and an answer with a verdict and no parts.
        _feed.Plans = [new RepositoryPlan(FakeFeed.Demo, Running() with { Steps = steps, Territory = ["src/**"], Spent = new PlanSpent(0, 1_000, 7_000) })];
        await cut.InvokeAsync(() => Session.Show(WorldView.Of([new(FakeFeed.Demo)], [], _feed.Plans)));
        _moves.Held.SetResult(new CommandOutcome(true, "TST-PL-1 approved: 2 steps, 7,000 weighted tokens.") { Plan = new PlanResult("Approved", PlanStanding.Done) });
        cut.Render();

        cut.WaitForAssertion(() => Assert.Equal("Approved", cut.Find(".plan-answer").TextContent.Trim()));
        var column = string.Concat(cut.Nodes.Select(node => node.TextContent));
        Assert.Single(Regex.Matches(column, "7,000"));
        Assert.DoesNotContain("2 steps", column);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_approved_plan_gives_its_territory_folded_and_its_branch_with_or_without_a_budget(bool landed)
    {
        var plan = landed
            ? new PlanView { Address = First, Title = "T", Finished = true, Landed = true }
            : Running();
        var cut = Column(true, plan with { Territory = ["src/**"] });

        Assert.Contains("src/**", cut.Find(".plan-territory:not([open])").TextContent);
        Assert.Contains("tst/pl-1", cut.Find(".plan-branch").TextContent);
        Assert.Empty(cut.FindAll(".plan-budget"));
    }

    [Fact]
    public void Declining_the_plan_asks_first_with_the_tasks_that_end_and_cancelling_sends_nothing()
    {
        var cut = Column(true, Running() with { TasksUnderWay = 2 });
        Press(cut, Bar, "Decline");
        Assert.Equal("Decline? 2 tasks end", cut.Find("[role=alertdialog] span").TextContent.Trim());
        Press(cut, Bar, "Cancel");
        Assert.Empty(_moves.Asked);

        Press(cut, Bar, "Decline");
        cut.Find($"{Bar} input").Change("Not wanted.");
        Press(cut, Bar, "Decline");
        Answers(cut, "Answered: decline TST-PL-1 'Not wanted.'");
        Assert.Single(_moves.Asked);
    }

    [Fact]
    public void A_refusal_is_shown_as_one()
    {
        _moves.Refuses = true;
        var cut = Column(true, Running());

        AddOther(cut);
        Answers(cut, "Answered: budget TST-PL-1 0");
        Assert.Equal("alert", cut.Find(".plan-answer").GetAttribute("role"));
        Assert.Contains("failed", cut.Find(".plan-answer").ClassList);
    }

    private static CommandOutcome Resulting(PlanResult result, bool done = true) => new(done, "The whole message.") { Plan = result };

    private IRenderedComponent<WorldColumn> Answered(CommandOutcome outcome)
    {
        _moves.Held = new TaskCompletionSource<CommandOutcome>();
        var cut = Column(true, Running(), Running(Second));
        AddOther(cut);
        _moves.Held.SetResult(outcome);
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll(".plan-answer")));
        return cut;
    }

    [Fact]
    public async Task A_landings_answer_is_fields_below_the_toolbar_and_is_there_on_coming_back()
    {
        var cut = Answered(Resulting(new PlanResult("Landed", PlanStanding.Done)
        {
            Facts = [new("Gate", "d"), new("Branch", "main"), new("Commit", "4f2a9c1d7e3b")],
        }));

        var moves = cut.Find(".plan-moves").Children.ToList();
        Assert.True(moves.FindIndex(e => e.ClassList.Contains("plan-answer")) > moves.FindIndex(e => e.ClassList.Contains("toolbar")));
        Assert.Equal(["Gate", "Branch", "Commit"], cut.FindAll(".plan-answer dt").Select(t => t.TextContent));
        Assert.Equal(["d", "main", "4f2a9c1d7e3b"], cut.FindAll(".plan-answer dd").Select(d => d.TextContent));
        Assert.DoesNotContain("The whole message.", cut.Find(".plan-answer").TextContent);

        await Select(cut, Second);
        Assert.Empty(cut.FindAll(".plan-answer"));
        await Select(cut, First);
        Assert.Equal("Landed", cut.Find(".plan-verdict").TextContent);
    }

    [Theory]
    [InlineData(PlanStanding.Done, true, "passed", "status")]
    [InlineData(PlanStanding.Pending, true, "awaiting", "status")]
    [InlineData(PlanStanding.Failed, false, "failed", "alert")]
    public void Landed_merge_pending_and_refused_are_told_apart_and_their_warnings_are_never_folded(PlanStanding standing, bool done, string tone, string role)
    {
        var cut = Answered(Resulting(new PlanResult("Verdict", standing) { Warnings = ["Decline again to end it."] }, done));

        var answer = cut.Find(".plan-answer");
        Assert.Contains(tone, answer.ClassList);
        Assert.Equal(role, answer.GetAttribute("role"));
        Assert.Equal("Decline again to end it.", answer.QuerySelector("li")!.TextContent);
        Assert.Empty(answer.QuerySelectorAll("details"));
    }

    [Fact]
    public void An_answer_with_no_parts_shows_its_whole_message_with_its_lines()
    {
        var cut = Answered(new CommandOutcome(true, "First line.\nSecond line."));

        Assert.Equal("First line.\nSecond line.", cut.Find(".plan-answer.plain").TextContent.Trim());
    }

    [Fact]
    public async Task A_move_under_way_is_not_sent_twice_and_its_answer_stays_with_its_plan()
    {
        _moves.Held = new TaskCompletionSource<CommandOutcome>();
        var cut = Column(true, Running(), Running(Second));

        AddOther(cut);
        AllHeld(cut);

        await Select(cut, Second);
        Assert.All(cut.FindAll($"{Bar} button"), b => Assert.False(b.HasAttribute("disabled")));
        Assert.Empty(cut.FindAll(".plan-answer"));

        await Select(cut, First);
        AllHeld(cut);

        await Select(cut, Second);
        await cut.InvokeAsync(() => _moves.Held.SetResult(new CommandOutcome(true, "Added.")));
        Assert.Empty(cut.FindAll(".plan-answer"));

        await Select(cut, First);
        Answers(cut, "Added.");
        Assert.Equal("status", cut.Find(".plan-answer").GetAttribute("role"));
        Assert.Single(_moves.Asked);

        await Select(cut, Second);
        Assert.Empty(cut.FindAll(".plan-answer"));
    }

    [Fact]
    public async Task An_answer_that_comes_after_coming_back_is_drawn()
    {
        _moves.Held = new TaskCompletionSource<CommandOutcome>();
        var cut = Column(true, Running(), Running(Second));

        AddOther(cut);
        await Select(cut, Second);
        await Select(cut, First);
        await cut.InvokeAsync(() => _moves.Held.SetResult(new CommandOutcome(true, "Added.")));

        Answers(cut, "Added.");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_ended_plan_with_nothing_under_way_offers_no_move(bool declined)
    {
        var cut = Column(true, new PlanView { Address = First, Declined = declined, Finished = !declined });

        Assert.Empty(cut.FindAll(".plan-moves button, .plan-moves input"));
    }

    [Fact]
    public void A_declined_plan_with_a_task_not_ended_may_be_declined_again_and_nothing_else()
    {
        var cut = Column(true, new PlanView { Address = First, Declined = true, TasksUnderWay = 1 });

        Assert.Equal(["Decline"], Buttons(cut).Where(label => label != "Message"));
        Press(cut, Bar, "Decline");
        Assert.Equal("Decline? 1 task ends", cut.Find("[role=alertdialog] span").TextContent.Trim());
        Press(cut, Bar, "Decline");
        Answers(cut, "Answered: decline TST-PL-1 ''");
    }

    [Theory]
    [InlineData(false, "Approve|Other budget|Decline")]
    [InlineData(true, "Approve|Other budget|Decline")]
    public void A_plan_not_approved_is_offered_decline_last_whether_or_not_approval_is_refused(bool refused, string expected)
    {
        var cut = Column(true, refused ? Unapproved(5_000, "Its document has changes that are not committed.") : Unapproved(5_000));

        Assert.Equal(expected, string.Join("|", Buttons(cut).Where(label => label != "Message")));
    }

    [Fact]
    public void Declining_a_plan_not_approved_asks_where_its_document_goes_and_what_ends_and_then_declines_it()
    {
        var cut = Column(true, Unapproved(5_000) with { TasksUnderWay = 2 });

        Press(cut, Bar, "Decline");
        Assert.Equal("Decline? Its document moves to plans/declined. 2 tasks end", cut.Find("[role=alertdialog] span").TextContent.Trim());
        Assert.NotNull(cut.Find($"{Bar} input[aria-label=Reason]"));
        Assert.Empty(_moves.Asked);

        cut.Find($"{Bar} input").Change("Not wanted.");
        Press(cut, Bar, "Decline");
        Answers(cut, "Answered: decline TST-PL-1 'Not wanted.'");
    }

    [Fact]
    public async Task The_selected_node_shows_its_escalations_who_has_each_and_each_passing()
    {
        var plan = Running() with
        {
            Steps = [new PlanStepView { Letter = "b", Text = "Two." }],
            Escalations =
            [
                new("budget:1000", "budget", "The budget is used up.", Escalations.User) { Passes = ["The owner said so.", "The Desk said so."], Open = true },
                new("branch:task:abc", "branch", "A check failed.", Escalations.Desk) { Passes = ["The owner passed it."], Open = true },
                new("conflict:abc", "conflict", "It conflicts.", Escalations.Owner) { Open = true },
                new("stranded:b:x", "TST-PL-1b", "Step b cannot be met.", Escalations.Owner) { Step = "b", Open = true },
            ],
        };
        var cut = Column(false, plan);

        var shown = cut.FindAll(".escalations li");
        Assert.Equal(["Budget used up", "Branch", "Conflict"], shown.Select(li => li.QuerySelector("b")!.TextContent));
        Assert.Contains("Waits on you", shown[0].TextContent);
        Assert.Contains("With the Desk", shown[1].TextContent);
        Assert.Contains("With the owner", shown[2].TextContent);
        Assert.Equal(["The owner said so.", "The Desk said so."], shown[0].QuerySelectorAll(".passing").Select(p => p.TextContent));
        Assert.Empty(shown[2].QuerySelectorAll(".passing"));
        Assert.Equal("The budget is used up.", shown[0].QuerySelector(".about-escalation")!.TextContent.Trim());

        await cut.InvokeAsync(() => Session.Select(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b")));
        cut.Render();

        Assert.Equal("Step TST-PL-1b", cut.Find(".escalations li b").TextContent);
    }

    [Fact]
    public void An_escalation_with_a_title_and_a_suggested_amount_is_drawn_in_the_column_without_a_button_for_the_act()
    {
        var plan = Counted(60_000, 60_000) with
        {
            Escalations =
            [
                new("budget:1", "budget", "The budget is used up.", Escalations.User) { Open = true },
                new("budget:2", "budget", "Used up again, with a gap found.", Escalations.User) { Open = true, Title = "More is needed", Suggestion = new SuggestedAct("add budget", 25_000, "Two gaps were found.") },
            ],
        };
        var cut = Column(true, plan);

        var shown = cut.FindAll(".escalations li");
        Assert.Equal(["Budget used up", "More is needed"], shown.Select(li => li.QuerySelector("b")!.TextContent));
        Assert.Empty(cut.FindAll(".escalations .suggested"));
    }

    /// <summary>The item of the Desk's offer, built as the feed builds it: from what its conversation recorded and the plans listed now.</summary>
    private ConversationItem Offer(PassedOffer offer) => Assert.Single(OfferWidgets.Items(FakeFeed.Demo, _feed.Plans, ConversationState.Fold(
    [
        new TurnStarted { Turn = 1, SessionId = "s", Seq = 1, At = DateTimeOffset.UnixEpoch },
        new Said { From = ConversationState.Agent, Text = "Ready.", Seq = 2, At = DateTimeOffset.UnixEpoch },
        new PassedUp { Key = offer.Key, Line = "Ready.", Suggestion = new SuggestedAct(offer.Commit is null ? "complete step" : "approve", null, ""), Seq = 3, At = DateTimeOffset.UnixEpoch },
    ])));

    private IRenderedComponent<Salon.UI.World.Widgets.EscalationView> Draw(ConversationItem item) =>
        Render<Salon.UI.World.Widgets.EscalationView>(p => p.Add(x => x.Item, item));

    private static List<string> Offered(IRenderedComponent<Salon.UI.World.Widgets.EscalationView> item) => [.. item.FindAll(".toolbar button").Select(b => b.TextContent)];

    private static PlanStepView Persons(string letter, string text) =>
        new() { Letter = letter, Text = text, Human = true, YourTurn = true, MayMark = true, State = PlanStepState.Waiting };

    private static readonly PassedOffer Landing = new(First, "d", "abc123");

    [Fact]
    public void An_offered_landing_sends_the_commit_it_showed_and_has_no_Approve_once_another_landing_waits()
    {
        var plan = Running() with { Landing = Waiting };
        Column(true, plan);
        var shown = Offer(Landing);
        var cut = Draw(shown);
        Assert.Equal("Approve the landing at TST-PL-1d", shown.Widget!.Summary);
        Assert.Equal(["Approve"], Offered(cut));
        var approve = cut.Find(".toolbar button");

        _feed.Plans = [new RepositoryPlan(FakeFeed.Demo, plan with { Landing = Waiting with { Commit = "def456" } })];
        approve.Click();

        cut.WaitForAssertion(() => Assert.Equal(["abc123"], _moves.Named));
        cut.Render();
        Assert.Empty(Offered(cut));

        var later = Offer(Landing);
        Assert.False(later.Widget!.Open);
        var ended = Draw(later);
        Assert.Contains("Another landing waits", ended.Markup);
        Assert.Empty(Offered(ended));
    }

    [Fact]
    public void A_press_on_an_offer_that_is_refused_says_what_it_answered_in_the_item()
    {
        Column(true, Running() with { Landing = Waiting });
        _moves.Refuses = true;
        var cut = Draw(Offer(Landing));

        cut.Find(".toolbar button").Click();

        cut.WaitForAssertion(() => Assert.Contains("Answered: approve demo TST-PL-1", cut.Find(".plan-answer").TextContent));
    }

    /// <summary>A Desk's conversation that holds the offer of a landing or of a person's step, and where asked another open card beneath it.</summary>
    private IRenderedComponent<Salon.UI.World.ConversationView> Conversed(bool landing, bool another)
    {
        _feed.Plans = [new RepositoryPlan(FakeFeed.Demo, Running() with { Landing = landing ? Waiting : null, Steps = [Persons("b", "Look.")] })];
        var offer = Offer(landing ? Landing : new PassedOffer(First, "b", null));
        // The newest is drawn first.
        var question = new ConversationItem("q1", Widget: new AskWidget("Desk", DateTimeOffset.UnixEpoch, "Which colour?", "", "", AskState.Open, []));
        Open("quiet-task", _ => new OneConversationFeed(new Conversation(another ? [question, offer] : [offer])), show: false);
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<IPlanMoves>(_moves);
        var desk = new WorldNode { Id = "demo/n", Kind = NodeKind.Desk, Label = "Desk", Repository = FakeFeed.Demo, MayBeTalkedTo = true };
        return Render<Salon.UI.World.ConversationView>(p => p
            .Add(x => x.Id, desk.Id)
            .Add(x => x.Node, desk)
            .Add(x => x.Commands, new FakeCommands())
            .Add(x => x.Docked, true)
            .Add(x => x.Writes, true));
    }

    private static void PressOffer(IRenderedComponent<Salon.UI.World.ConversationView> cut, bool landing)
    {
        cut.Find(".offer .toolbar button").Click();
        if (!landing)
        {
            cut.Find(".offer .toolbar button.primary").Click();
        }
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public void After_a_done_press_on_an_offer_focus_goes_to_the_next_open_card_and_with_none_to_the_box(bool landing, bool another)
    {
        var cut = Conversed(landing, another);

        PressOffer(cut, landing);

        cut.WaitForAssertion(() => Assert.Equal(another ? "q1" : null, Assert.Single(Script.Of("focusAction"))[1]));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_refused_press_on_an_offer_leaves_the_focus_on_its_button(bool landing)
    {
        var cut = Conversed(landing, another: true);
        _moves.Held = new TaskCompletionSource<CommandOutcome>();

        PressOffer(cut, landing);

        // A browser drops the focus from a disabled button, which this renderer does not show.
        var pressed = cut.Find(landing ? ".offer .toolbar button" : ".offer .toolbar button.primary");
        Assert.Equal((false, "true"), (pressed.HasAttribute("disabled"), pressed.GetAttribute("aria-disabled")));
        _moves.Held.SetResult(new CommandOutcome(false, "Not now."));
        cut.WaitForAssertion(() => Assert.Equal("Not now.", cut.Find(".offer .plan-answer").TextContent));
        Assert.Empty(Script.Of("focusAction"));
    }

    [Fact]
    public void Opening_the_note_field_of_an_offered_step_does_not_move_the_focus_on()
    {
        var cut = Conversed(landing: false, another: true);

        cut.Find(".offer .toolbar button").Click();

        Assert.NotNull(cut.Find(".offer .toolbar input"));
        Assert.Empty(Script.Of("focusAction"));
    }

    [Theory]
    [InlineData(false, "1 choice to answer")]
    [InlineData(true, "A fork holds this landing")]
    public void An_offered_Approve_that_is_held_off_leaves_the_item_open_and_says_why_in_the_buttons_place(bool fork, string why)
    {
        Column(true, Running() with { Landing = fork ? Waiting with { Forks = [new ForkWait("TST-FK-1", "demo/@desk", "")] } : Waiting with { Choices = [Choice("d")] } });
        var item = Offer(Landing);

        var cut = Draw(item);

        Assert.True(item.Widget!.Open);
        Assert.Empty(Offered(cut));
        Assert.Equal(why, cut.Find(".held-still").TextContent);
    }

    [Fact]
    public void Of_a_step_with_two_parts_to_complete_only_the_offered_one_has_its_button_and_it_completes_that_part()
    {
        Column(true, new PlanView
        {
            Address = First,
            Title = "T",
            Landed = true,
            Steps = [new PlanStepView { Letter = "b", Text = "Look.", Human = true, Parts = [Persons("b.1", "One."), Persons("b.2", "Two.")] }],
        });
        var cut = Draw(Offer(new PassedOffer(First, "b.2", null)));

        Assert.Equal(["Complete b.2"], Offered(cut));
        cut.Find(".toolbar button").Click();
        cut.Find(".toolbar button.primary").Click();

        cut.WaitForAssertion(() => Assert.Equal(["done TST-PL-1b.2 ''"], _moves.Asked));
    }

    [Fact]
    public async Task An_offered_step_of_the_persons_shows_its_text_failure_and_build_says_to_try_it_first_and_leads_to_the_step()
    {
        var failure = new StepFailure("b", "The list is empty.", "Robin", "page", 4, DateTimeOffset.UnixEpoch);
        Column(true, new PlanView
        {
            Address = First,
            Title = "T",
            Landed = true,
            Steps = [Persons("b", "Open the list.") with { Standing = failure, Failures = [failure], Build = new BuildHolding("0a1b2c3", false) }],
        });
        var cut = Draw(Offer(new PassedOffer(First, "b", null, 4)));

        var text = cut.Find(".widget").TextContent;
        Assert.All(["Open the list.", "The list is empty.", "Build 0a1b2c3 lacks this work", "Press only once you have tried the step."], said => Assert.Contains(said, text));
        Assert.Equal(["Complete step"], Offered(cut));

        await cut.InvokeAsync(() => cut.FindAll("button").Single(b => b.TextContent == "Details").Click());
        Assert.Equal(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b"), Session.Selected);
    }

    [Fact]
    public void An_open_offer_is_drawn_open_and_is_not_among_what_is_counted_as_waiting()
    {
        Column(true, Running() with { Landing = Waiting });

        var item = Offer(Landing);

        Assert.True(item.Widget!.Open);
        Assert.Empty(new Conversation([item]).OpenWidgets);
    }

    [Fact]
    public void An_offer_whose_plan_is_not_listed_is_ended_and_has_no_button()
    {
        Column(true, Running(Second));

        var item = Offer(Landing);
        var cut = Draw(item);

        Assert.False(item.Widget!.Open);
        Assert.Contains("Plan not listed", cut.Markup);
        Assert.Empty(Offered(cut));
    }

    private IRenderedComponent<Salon.UI.World.Widgets.EscalationView> Widget(IRenderedComponent<WorldColumn> column, PlanEscalationView escalation, EscalationState state = EscalationState.Open) =>
        Render<Salon.UI.World.Widgets.EscalationView>(p => p.Add(x => x.Item, new ConversationItem(
            EscalationWidgets.ItemId(First, escalation.Key),
            Widget: EscalationWidgets.Of(FakeFeed.Demo, First, escalation, DateTimeOffset.UnixEpoch, state))));

    [Fact]
    public void An_escalation_in_the_chat_has_the_suggested_act_as_a_button_that_does_the_toolbars_move_once()
    {
        var escalation = new PlanEscalationView("budget:1", "budget", "Used up.", Escalations.User) { Open = true, Title = "More", Suggestion = new SuggestedAct("add budget", 25_000, "Two gaps.") };
        var cut = Widget(Column(true, Counted(60_000, 60_000) with { Escalations = [escalation] }), escalation);

        Assert.Contains("Two gaps.", cut.Find(".suggested").TextContent);
        cut.FindAll(".suggested button").First(b => b.TextContent.Trim() == "Add 25,000").Click();

        cut.WaitForAssertion(() => Assert.Equal(["budget TST-PL-1 25000"], _moves.Asked));
    }

    [Fact]
    public void An_escalation_in_the_chat_with_no_suggestion_or_one_the_toolbar_does_not_offer_has_no_button_for_an_act_and_one_that_ended_has_none_either()
    {
        var none = new PlanEscalationView("budget:1", "budget", "Used up.", Escalations.User) { Open = true };
        var merge = none with { Suggestion = new SuggestedAct("merge", null, "It is done.") };
        var gone = none with { Suggestion = new SuggestedAct("add budget", 25_000, "Two gaps.") };
        var column = Column(true, Counted(60_000, 60_000) with { Escalations = [none] });

        Assert.Empty(Widget(column, none).FindAll(".suggested"));
        Assert.Empty(Widget(column, merge).FindAll(".suggested"));
        Assert.Empty(Widget(column, gone, EscalationState.Ended).FindAll(".suggested"));
    }

    [Fact]
    public void A_plan_out_of_budget_offers_the_amount_suggested()
    {
        var cut = Column(true, Counted(60_000, 60_000) with
        {
            Escalations = [new("budget:1", "budget", "Used up.", Escalations.User) { Open = true, Title = "More", Suggestion = new SuggestedAct("add budget", 25_000, "Two gaps.") }],
        });

        Assert.Contains("Add 25,000", Buttons(cut));
    }

    [Fact]
    public void A_plan_out_of_budget_with_no_amount_suggested_offers_its_own()
    {
        var cut = Column(true, Counted(60_000, 60_000) with
        {
            Escalations = [new("budget:1", "budget", "Used up.", Escalations.User) { Open = true }],
        });

        Assert.Contains("Add 15,000", Buttons(cut));
    }

    [Fact]
    public async Task A_selected_step_lists_its_parts_each_in_its_state_and_one_with_none_lists_none()
    {
        var plan = Running() with
        {
            Steps =
            [
                new PlanStepView
                {
                    Letter = "b",
                    Text = "Two.",
                    State = PlanStepState.Running,
                    Parts =
                    [
                        new() { Letter = "b.1", Text = "Half.", State = PlanStepState.Done, By = new("TST", "TK", 7) },
                        new() { Letter = "b.2", Text = "The rest.", State = PlanStepState.Ready },
                    ],
                },
                new PlanStepView { Letter = "c", Text = "Three." },
            ],
        };
        var cut = Column(false, plan);

        Assert.Equal(["b", "c"], Listed(cut));

        await cut.InvokeAsync(() => Session.Select(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b")));
        cut.Render();

        var parts = cut.FindAll(".step-parts li");
        Assert.Equal(["b.1 Half.", "b.2 The rest."], parts.Select(li => li.QuerySelector("span")!.TextContent));
        Assert.Equal(["Done", "Ready"], parts.Select(li => li.QuerySelector(".badge")!.TextContent.Trim()));
        Assert.Equal("Ticked by TST-TK-7", parts[0].GetAttribute("data-tip"));
        Assert.Null(parts[1].GetAttribute("data-tip"));

        await cut.InvokeAsync(() => Session.Select(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "c")));
        cut.Render();

        Assert.Empty(cut.FindAll(".step-parts"));
    }

    [Fact]
    public async Task A_step_selected_shows_its_title_as_a_heading_with_the_rest_beneath()
    {
        var plan = Running() with
        {
            Steps =
            [
                new PlanStepView
                {
                    Letter = "b",
                    Text = "**Retry after a merge.** The task runs again.",
                    Parts = [new() { Letter = "b.1", Text = "**Find the break.** Half." }],
                },
                new PlanStepView { Letter = "c", Text = "The check runs over every plan there is, and refuses what it must." },
            ],
        };
        var cut = Column(false, plan);

        await cut.InvokeAsync(() => Session.Select(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "b")));
        cut.Render();

        Assert.Contains("b Retry after a merge", cut.Find("h2").TextContent);
        Assert.Equal("The task runs again.", cut.Find(".step-text").TextContent);
        Assert.Equal("b.1 Find the break Half.", cut.Find(".step-parts li span").TextContent);
        Assert.DoesNotContain("**", cut.Markup);

        await cut.InvokeAsync(() => Session.Select(WorldView.PlanStepNodeId(FakeFeed.Demo, First, "c")));
        cut.Render();

        Assert.Contains("c The check runs over every plan there…", cut.Find("h2").TextContent);
        Assert.Equal("The check runs over every plan there is, and refuses what it must.", cut.Find(".step-text").TextContent);
    }

    [Fact]
    public void A_landing_names_its_gate_by_letter_alone_since_the_list_holds_its_title()
    {
        var cut = Column(true, Running() with { Landing = Waiting with { Text = "**The moves.** The moves land." } });

        Assert.Equal("Landing at gate d", cut.Find(".plan-landing h3").TextContent);
        Assert.Equal("The moves land.", cut.Find(".plan-landing p").TextContent);
    }

    [Fact]
    public void Long_texts_of_a_landing_and_an_escalation_open_whole_with_html_as_characters()
    {
        var text = $"The first line.\n\n{Samples.Markup}";

        var landing = Column(true, Running() with
        {
            Landing = Waiting with { Text = $"**Gate.** {text}" },
            Escalations = [new("conflict:abc", "conflict", text, Escalations.Owner) { Open = true }],
        });
        OpensWhole(landing, ".plan-landing");
        OpensWhole(landing, ".about-escalation");
    }

    [Fact]
    public async Task Long_step_text_opens_whole_and_does_not_stay_open_under_another_step()
    {
        var cut = Column(false, Running() with
        {
            Steps =
            [
                new PlanStepView { Letter = "b", Text = $"**Two.** The first line.\n{Samples.Markup}" },
                new PlanStepView { Letter = "c", Text = "**Three.** Another.\nMore." },
            ],
        });
        await SelectStep(cut, "b");
        OpensWhole(cut, ".step-text");
        cut.Find(".step-text .long-open").Click();

        await SelectStep(cut, "c");

        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    private static void OpensWhole(IRenderedComponent<WorldColumn> cut, string place)
    {
        Assert.Equal("The first line.", cut.Find($"{place} .first-line").TextContent);

        cut.Find($"{place} .long-open").Click();

        Assert.Contains(Samples.Markup, cut.Find("[role=dialog]").TextContent);
        Assert.Empty(cut.FindAll("[role=dialog] script, [role=dialog] b"));
        cut.Find(".long-close").Click();
        Assert.Empty(cut.FindAll("[role=dialog]"));
    }

    [Fact]
    public void An_escalation_of_an_ended_plan_says_so()
    {
        var cut = Column(false, new PlanView { Address = First, Declined = true, Escalations = [new("budget:1", "budget", "Used up.", Escalations.User)] });

        Assert.Contains("Plan ended", cut.Find(".escalations li").TextContent);
        Assert.DoesNotContain("Waits on you", cut.Find(".escalations").TextContent);
    }

    [Fact]
    public void A_node_with_no_escalation_shows_no_section_for_them() =>
        Assert.Empty(Column(false, Running()).FindAll(".escalations"));

    [Fact]
    public void With_no_moves_registered_a_plan_offers_none()
    {
        var cut = Column(false, Running() with { Landing = Waiting, Change = Change });

        Assert.Contains("TST-PL-1", cut.Find(".column-head").TextContent);
        Assert.Empty(cut.FindAll(".plan-moves button:not(.long-open)"));
        Assert.Single(cut.FindAll(".plan-landing"));
    }
}
