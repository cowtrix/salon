using System.Globalization;

namespace Salon.Core.Tests;

public class PlanActivityTests
{
    private static readonly Address Plan = new("TST", Addresses.Plan, 1);

    private static readonly PlanDocument Document = Plans.Read(Plan, """
        - [ ] [[a]] The first thing.
        - [ ] [[b]] The second thing.
        - [ ] [[c]] {after a, b} After both.
        - [ ] [[d]] {after c; gate} Land.
        """);

    private static readonly PlanState Approved = PlanState.Fold(
    [
        new PlanApproved
        {
            Seq = 1,
            At = DateTimeOffset.UnixEpoch,
            Plan = Plan.ToString(),
            Branch = Plan.Branch,
            Document = "docs/salon/plans/TST-PL-1.md",
            Base = "c0",
            Into = "main",
            Steps = [.. Document.Steps.Select(ApprovedStep.Of)],
            Budget = 1000,
            Territory = ["src/**"],
        },
    ]);

    /// <summary>Every step before the gate is ticked, so the gate is reached.</summary>
    private static readonly PlanDocument Built = Plans.Read(Plan, """
        - [x] [[a]] The first thing.
        - [x] [[b]] The second thing.
        - [x] [[c]] {after a, b} After both.
        - [ ] [[d]] {after c; gate} Land.
        """);

    private const string Tip = "1111111111111111";

    private static PlanView Told(PlanState state, PlanHeldBy? held = null, PlanDocument? document = null)
    {
        static bool Met(After after) => false;
        document ??= Document;
        return PlanActivity.Told(PlanView.Of(document, state, "", Met, Tip), document, state, Met, held ?? new PlanHeldBy(), Tip);
    }

    private static string[] Marked(PlanView view) => [.. view.Steps.Select(step => step.Next ?? "")];

    private static (PlanDoingKind, string, string) Said(PlanView view) =>
        (view.Doing!.Kind, view.Doing.What, view.Doing.Gate is { } gate ? $"gate {gate}" : string.Join(", ", view.Doing.Next.Select(step => step.Letter)));

    private static BranchTookIn TookInAt(int minute) =>
        new() { Seq = 2, At = DateTimeOffset.UnixEpoch.AddMinutes(minute), From = "m1", Commit = "c1" };

    private static LandingMerged LandedAt(int minute) =>
        new() { Seq = 3, At = DateTimeOffset.UnixEpoch.AddMinutes(minute), Gate = "x", From = "m1", Commit = "c2" };

    [Theory]
    [InlineData("an approval", 0, "00:00")]
    [InlineData("a taking in", 10, "00:10")]
    [InlineData("a landing", 20, "00:20")]
    public void A_step_started_without_taking_main_in_says_since_when_the_branch_was_up_to_date_until_it_is_again(string last, int minute, string time)
    {
        var before = last switch
        {
            "an approval" => Approved,
            "a taking in" => Approved.Apply(TookInAt(minute)),
            _ => Approved.Apply(TookInAt(10)).Apply(LandedAt(minute)),
        };
        var running = before.Apply(new TaskDispatched
        {
            Seq = 4, TaskId = "t", Address = "TST-TK-1", Steps = ["a"],
            HeldSince = DateTimeOffset.UnixEpoch.AddMinutes(minute),
        });

        Assert.Equal($"main not taken in · up to date as of {time}", Told(running).Doing!.Said(_ => "", at => at.ToString("HH:mm", CultureInfo.InvariantCulture)));
        Assert.Null(Told(running.Apply(TookInAt(31))).Doing);
        Assert.Null(Told(running.Apply(LandedAt(31))).Doing);
    }

    [Fact]
    public void A_step_started_on_a_branch_that_lacked_nothing_says_nothing_of_main()
    {
        var running = Approved.Apply(new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["a"] });

        Assert.Null(Told(running).Doing);
    }

    [Fact]
    public void A_plan_checking_after_main_moved_says_so_and_marks_every_step_that_starts_next()
    {
        var checking = new ChecksBegun { Commit = "59e26200aaaa", Checks = ["build", "test"], Passed = ["build"], Why = BranchFailure.AfterTakingIn };

        var view = Told(Approved with { Checking = checking, Owed = checking.Commit });

        Assert.Equal((PlanDoingKind.Checking, "Checking after main moved", "a, b"), Said(view));
        Assert.Equal("test", view.Doing!.Check);
        Assert.Equal(["Next", "Next", "", ""], Marked(view));
    }

    [Fact]
    public void Checks_of_a_landing_and_after_a_merge_say_which_and_whether_they_wait_their_turn()
    {
        var landing = new ChecksBegun { Commit = Tip, Checks = ["process"], Why = BranchFailure.ForLanding, Gate = "d", AwaitsTurn = true };
        var merged = new ChecksBegun { Commit = Tip, Checks = ["build"], Why = BranchFailure.AfterTask, TaskId = "t" };

        var waits = Told(Approved with { Checking = landing }, document: Built);
        var after = Told(Approved with { Checking = merged, Tasks = [new PlanTask("t", "TST-TK-1", ["a"]) { Merged = Tip }] });

        Assert.Equal((PlanDoingKind.Waiting, "Checking the landing at d", "gate d"), Said(waits));
        Assert.Equal(("process", true), (waits.Doing!.Check, waits.Doing.AwaitsTurn));
        Assert.Equal((WaitCause.ChecksTurn, null), (waits.Doing.Cause, after.Doing!.Cause));
        Assert.Equal("Checking the landing at d · process waiting its turn, now · next: gate d", waits.Doing.Said(_ => "now", _ => ""));
        Assert.Equal("Checking after a merged", after.Doing!.What);
    }

    [Fact]
    public void A_ready_step_that_a_fork_holds_is_not_said_to_start_next()
    {
        IReadOnlyList<ForkWait> fork = [new("TST-FK-1", "desk", "")];
        PlanHeldBy Holding(params string[] letters) => new() { Forked = letters.ToDictionary(letter => letter, _ => fork) };

        var one = Told(Approved, Holding("a"));
        var all = Told(Approved, Holding("a", "b"));

        Assert.Equal(["", PlanActivity.Next, "", ""], Marked(one));
        Assert.Equal(["", "", "", ""], Marked(all));
        Assert.Equal("Held by TST-FK-1", all.Doing!.What);
        Assert.Equal(fork, all.Steps[0].Forks);
    }

    [Fact]
    public void A_paused_plan_keeps_its_checks_and_what_it_stopped_on_and_says_no_other_wait()
    {
        var checking = new ChecksBegun { Commit = Tip, Checks = ["build"], Why = BranchFailure.AfterTakingIn, AwaitsTurn = true };
        var conflict = Approved with { Conflict = new BranchConflict(Tip, "c2", ["src/a.cs"]) };

        // Steps a and b are ready while the check runs: the check stays, and neither is said to be next.
        var begun = Told(Approved with { Checking = checking with { AwaitsTurn = false }, Owed = Tip }).Doing!;
        var landing = Told(Approved with { Checking = checking with { Why = BranchFailure.ForLanding, Gate = "d" } }, document: Built).Doing!;
        Assert.Equal(("build", 0), (begun.UnderPause()!.Check, begun.UnderPause()!.Next.Count));
        Assert.Equal("d", landing.UnderPause()!.Gate);
        Assert.Null(Told(Approved, new PlanHeldBy { Full = 4 }).Doing!.UnderPause());
        // The wait for the limit goes; the conflict the owner was to mend stays.
        var kept = Told(conflict, new PlanHeldBy { OwnerLimit = new(null) }).Doing!.UnderPause()!;
        Assert.Equal((PlanDoingKind.Stopped, "main conflicts with the plan's branch", null, true), (kept.Kind, kept.What, kept.Wait, kept.OwnerMends));
    }

    [Fact]
    public void A_stop_is_the_owners_to_mend_only_where_a_failure_is_and_not_where_the_person_is_to_act()
    {
        var shown = new PlanLanding("d", Tip);
        var failed = new BranchEscalation(Tip, "", "test", "no");
        (PlanState State, PlanHeldBy Held, bool OwnerMends)[] rows =
        [
            (Approved with { Landing = shown }, new(), false),
            (Approved with { Landing = shown, Approving = shown }, new() { CheckedOut = true }, false),
            (Approved with { Landing = shown, Approving = shown, Refusal = new LandingRefusal("d", "Not merged.", ["src/a.cs"]) }, new(), false),
            (Approved with { Conflict = new BranchConflict(Tip, "c2", ["src/a.cs"]) }, new(), true),
            (Approved with { LandingEscalation = failed }, new(), true),
            (Approved with { Revising = new LandingRevision("d", Tip, "Again.", "you") }, new(), true),
        ];

        Assert.All(rows, row =>
        {
            var doing = Told(row.State, row.Held, Built).Doing!;
            Assert.Equal(PlanDoingKind.Stopped, doing.Kind);
            Assert.Equal(row.OwnerMends, doing.OwnerMends);
        });
    }

    [Fact]
    public void A_plan_whose_run_of_checks_is_gone_does_not_look_as_if_it_is_checking()
    {
        var view = Told(Approved with { Owed = "59e26200aaaa" });

        Assert.Equal((PlanDoingKind.Waiting, "Checks due after main moved"), (view.Doing!.Kind, view.Doing.What));
    }

    [Fact]
    public void A_ready_step_says_what_holds_it()
    {
        var both = new HashSet<string> { "a", "b" };
        (PlanHeldBy Held, PlanDoingKind Kind, string What, string Label)[] rows =
        [
            (new() { Full = 4 }, PlanDoingKind.Waiting, "Waiting for a free place", "No free place"),
            (new() { Unbriefed = both }, PlanDoingKind.Waiting, "Waiting for the owner's brief", "Owner's brief"),
            (new() { CheckedOut = true }, PlanDoingKind.Stopped, "Plan's branch is checked out, main not taken in", "Branch checked out"),
            (new() { Unshared = "why" }, PlanDoingKind.Stopped, "sharedSubmodules does not resolve, main not taken in", "Shared setting"),
            (new() { SpentOut = true }, PlanDoingKind.Stopped, "Budget used up", "Budget used up"),
        ];

        // Checks that are due hold no step, so what does hold the next ones is said while they are owed too.
        PlanState[] states = [Approved, Approved with { Owed = Tip }];
        Assert.All(rows, row => Assert.All(states, state =>
        {
            var view = Told(state, row.Held);
            Assert.Equal((row.Kind, row.What, "a, b"), Said(view));
            Assert.Equal([row.Label, row.Label, "", ""], Marked(view));
        }));
    }

    [Fact]
    public void A_reached_gate_says_what_its_landing_waits_on_whether_or_not_the_budget_is_used_up()
    {
        var shown = new PlanLanding("d", Tip);
        var failed = new BranchEscalation(Tip, "", "test", "no");
        var spent = new PlanHeldBy { SpentOut = true };
        (PlanState State, PlanHeldBy Held, PlanDoingKind Kind, string What)[] rows =
        [
            (Approved, spent, PlanDoingKind.Waiting, "Checks due for the landing at d"),
            (Approved, new() { CheckedOut = true }, PlanDoingKind.Stopped, "Plan's branch is checked out, main not taken in"),
            (Approved, new() { Unshared = "why" }, PlanDoingKind.Stopped, "sharedSubmodules does not resolve, main not taken in"),
            (Approved with { Landing = shown, Approving = shown }, new() { Unshared = "why" }, PlanDoingKind.Stopped, "sharedSubmodules does not resolve, main not taken in"),
            (Approved with { Landing = shown }, spent, PlanDoingKind.Stopped, "Gate d waits on you"),
            (Approved with { Landing = shown, Approving = shown }, spent, PlanDoingKind.Waiting, "Landing at d approved, not merged"),
            (Approved with { Landing = shown, Approving = shown, Refusal = new LandingRefusal("d", "Not merged.", ["src/a.cs"]) }, spent, PlanDoingKind.Stopped, "Landing at d approved, not merged. Commit, stash or discard src/a.cs in the folder, and salon merges by itself."),
            (Approved with { Landing = shown, Approving = shown }, new() { CheckedOut = true }, PlanDoingKind.Stopped, "Plan's branch is checked out, main not taken in"),
            (Approved with { HeldGate = shown }, spent, PlanDoingKind.Waiting, "Gate d held for the owner"),
            (Approved with { LandingEscalation = failed }, spent, PlanDoingKind.Stopped, "test failed for the landing at d"),
            (Approved with { Revising = new LandingRevision("d", Tip, "Again.", "you") }, spent, PlanDoingKind.Stopped, "Landing at d sent back, no mend yet"),
        ];

        Assert.All(rows, row =>
        {
            var view = Told(row.State, row.Held, Built);
            Assert.Equal((row.Kind, row.What), (view.Doing!.Kind, view.Doing.What));
        });

        // The command line prints the landing's gate once.
        Assert.Equal("Checks due for the landing at d", Told(Approved, spent, Built).Doing!.Said(_ => "now", _ => ""));
    }

    [Fact]
    public void What_holds_the_whole_plan_is_said_and_no_step_is_marked()
    {
        var failed = new BranchEscalation(Tip, "t", "build", "no");
        (PlanState State, string What)[] rows =
        [
            (Approved with { Rejected = new LandingRejection("d", Tip, "tag", "c0", "No.", "you") }, "Landing at d reverted"),
            (Approved with { Conflict = new BranchConflict(Tip, "c2", ["src/a.cs"]) }, "main conflicts with the plan's branch"),
            (Approved with { TaskEscalation = failed }, "build failed on the plan's branch"),
        ];

        Assert.All(rows, row =>
        {
            var view = Told(row.State);
            Assert.Equal((PlanDoingKind.Stopped, row.What), (view.Doing!.Kind, view.Doing.What));
            Assert.Equal(["", "", "", ""], Marked(view));
        });
    }

    [Fact]
    public void A_task_under_way_is_what_the_plan_does_and_only_a_mend_is_said()
    {
        Assert.Null(Told(Approved with { Tasks = [new PlanTask("t", "TST-TK-1", ["a"])] }).Doing);
        Assert.Equal("Mending the branch", Told(Approved with { Tasks = [new PlanTask("t", "TST-TK-1", [])] }).Doing!.What);
    }

    [Fact]
    public void A_plan_in_conflict_says_so_while_its_own_tasks_run_and_its_mend_waits()
    {
        var state = Approved with { Plan = "TST-PL-1", Territory = ["src/**"], Conflict = new BranchConflict(Tip, "c2", ["src/a.cs"]), Tasks = [new PlanTask("t", "TST-TK-1", ["a"])] };

        var doing = Told(state).Doing!;

        Assert.Equal("main conflicts with the plan's branch", doing.What);
        Assert.Equal(doing.What, doing.UnderPause()!.What);
    }

    [Fact]
    public void A_plan_with_nothing_ready_says_what_it_waits_for()
    {
        var yours = Plans.Read(Plan, "- [ ] [[a]] {human} Sign the form.\n- [ ] [[b]] {after a; gate} Land.");
        var other = Plans.Read(Plan, "- [ ] [[a]] {after TST-PL-2a} Build on it.\n- [ ] [[b]] {after a; gate} Land.");
        var state = Approved with { Steps = [.. yours.Steps.Select(ApprovedStep.Of)] };
        var change = new PlanChange(3, "", null, 0, "One more.", ["a", "b"], []);

        Assert.Equal("Your step a is next", Told(state, document: yours).Doing!.What);
        Assert.Equal("Waiting for TST-PL-2a", Told(state, document: other).Doing!.What);
        Assert.Equal("Change 3 waits on you", Told(Approved with { Change = change }).Doing!.What);
    }

    [Fact]
    public void Nothing_is_guessed_where_nothing_known_holds_the_plan() => Assert.Null(Told(Approved).Doing);
}
