using Salon.Core;

namespace Salon.Core.Tests;

public partial class WorldViewTests
{
    private static string PlanId => WorldView.PlanNodeId("demo", PlanAddress);

    private static (NodeState State, WaitCause? Cause) Read(WorldView world, string id) => world.Find(id) is { } node ? (node.State, node.Cause) : default;

    private static void AssertNoLinkRunsIntoWhatWaits(WorldView world) =>
        Assert.DoesNotContain(
            world.Links,
            l => l.State == LinkState.Live && world.Find(l.Kind == LinkKind.Reviews ? l.From : l.To)?.State is NodeState.Quiet or NodeState.AwaitingHuman);

    private static PlanDoing Doing(WaitCause? cause, PlanDoingKind kind = PlanDoingKind.Waiting) => new(kind, "Said.") { Cause = cause };

    [Fact]
    public void A_plan_at_a_gate_waits_on_the_person_and_the_gate_is_counted_once()
    {
        var world = WithPlan(APlan(steps: [PStep("a", PlanStepState.Done), PGate("b", PlanStepState.AtGate) with { After = ["a"] }])
            with { Doing = Doing(WaitCause.Person) });

        Assert.Equal((NodeState.AwaitingHuman, null), Read(world, PlanId));
        Assert.Equal([StepId("b")], Waits(world));
        AssertNoLinkRunsIntoWhatWaits(world);
    }

    [Fact]
    public void A_plan_waiting_on_another_plan_and_the_link_into_its_step_are_not_running()
    {
        var other = APlan(steps: [PStep("a", PlanStepState.Running)]) with { Address = PlanAddress with { Number = 2 } };
        var waiting = APlan(steps:
        [
            PStep("a", PlanStepState.Done),
            PStep("b", PlanStepState.Running) with { After = ["a"], AfterElsewhere = [new StepAddress(PlanAddress with { Number = 2 }, "a")] },
        ]) with { Doing = Doing(WaitCause.Plan) };

        var world = WorldView.Of(Listed, [], [new RepositoryPlan("demo", other), new RepositoryPlan("demo", waiting)]);

        Assert.Equal((NodeState.Quiet, WaitCause.Plan), Read(world, PlanId));
        Assert.Equal(2, Before(world).Count);
        AssertNoLinkRunsIntoWhatWaits(world);
    }

    [Theory]
    [InlineData("queued to merge", WaitCause.MergeTurn)]
    [InlineData("paused", WaitCause.PausedTask)]
    [InlineData("stalled", WaitCause.StalledTask)]
    [InlineData("held by a fork", WaitCause.Fork)]
    [InlineData("one held by a fork, one paused", WaitCause.PausedTask)]
    public void A_plan_whose_tasks_are_all_stopped_is_not_running_and_says_why(string task, WaitCause cause)
    {
        var forked = StoppedTask(TaskOutcome.Paused) with { PausedForForks = true };
        TaskView[] stopped = task switch
        {
            "queued to merge" => [StoppedTask(TaskOutcome.Approved) with { Queued = new MergeWait("tst/pl-1", 2, 2), DrivenBy = 1 }],
            "paused" => [StoppedTask(TaskOutcome.Paused)],
            "held by a fork" => [forked],
            "one held by a fork, one paused" => [forked, StoppedTask(TaskOutcome.Paused, "w")],
            // No process drives it, and the server takes it up again by itself.
            _ => [StoppedTask(TaskOutcome.Running)],
        };

        var world = WithPlan(APlan(steps: [PStep("a", PlanStepState.Running, [.. stopped.Select(t => t.TaskId)])]), stopped);

        Assert.Equal((NodeState.Quiet, cause), Read(world, PlanId));
        // A stalled step says that it is stalled, as before.
        var step = world.Find(StepId("a"))!;
        Assert.True(step.Stalled || step.State != NodeState.Running);
        AssertNoLinkRunsIntoWhatWaits(world);
    }

    [Theory]
    [InlineData("a task")]
    [InlineData("a check")]
    [InlineData("its owner's turn")]
    public void A_plan_reads_running_while_something_of_it_works_though_it_also_waits(string work)
    {
        var plan = APlan(steps: [PGate("a", PlanStepState.AtGate), PStep("b", PlanStepState.Running, "r")]);
        if (work == "a check")
        {
            plan = plan with { Doing = Doing(null, PlanDoingKind.Checking) };
        }

        var world = work == "a task" ? WithPlan(plan, In("demo", "mid-step", drivenBy: 1) with { Plan = PlanAddress.ToString() }) : WithPlan(plan);
        var nodes = WorldView.PausingOverTurns(world.Nodes, new HashSet<string>(work == "its owner's turn" ? [PlanId] : []));

        Assert.Equal(NodeState.Running, nodes.Single(n => n.Id == PlanId).State);
    }

    [Fact]
    public void A_paused_plan_with_a_change_that_waits_reads_paused()
    {
        var plan = APlan(steps: [PStep("a", PlanStepState.Waiting)]) with { Change = new PlanChangeView(1, "More.", []) };

        var world = WorldView.Of([new("demo") { Paused = [PauseNode.Plan(PlanAddress.ToString())] }], [], [new RepositoryPlan("demo", plan)]);

        Assert.Equal(NodeState.Paused, world.Find(PlanId)!.State);
        Assert.True(world.Find(PlanId)!.WaitsOnHuman);
    }

    [Theory]
    [InlineData("budget", Escalations.Owner, WaitCause.Owner)]
    [InlineData("budget", Escalations.Desk, WaitCause.Desk)]
    [InlineData("an escalated task", Escalations.Owner, WaitCause.Owner)]
    [InlineData("an escalated task", Escalations.Desk, WaitCause.Desk)]
    [InlineData("a landing sent back", Escalations.Desk, WaitCause.Desk)]
    [InlineData("a step that can no longer be met", Escalations.Desk, WaitCause.Desk)]
    public void What_an_agent_holds_is_a_wait_on_that_agent_and_not_on_the_person(string what, string with, WaitCause cause)
    {
        var world = what switch
        {
            "budget" => WithPlan(APlan(steps: [PStep("a", PlanStepState.Ready) with { Next = PlanActivity.BudgetUsedUp }])
                with { Escalations = [Up("budget", with)] }),
            "an escalated task" => WithPlan(
                APlan(steps: [PStep("a", PlanStepState.Running, "r")]) with { Escalations = [Up("t", with, task: "r")] },
                StoppedTask(TaskOutcome.Escalated)),
            "a step that can no longer be met" => WithPlan(APlan(steps: [PStep("a", PlanStepState.Waiting)])
                with { Doing = Doing(WaitCause.Plan), Escalations = [Up("stranded", with)] }),
            _ => WithPlan(APlan(steps: [PGate("a", PlanStepState.Running)])
                with { Doing = Doing(null, PlanDoingKind.Stopped), Escalations = [Up("landing", with)] }),
        };

        Assert.Equal((NodeState.Quiet, cause), Read(world, PlanId));
        Assert.False(world.Find(PlanId)!.WaitsOnHuman);
        AssertNoLinkRunsIntoWhatWaits(world);
    }

    [Theory]
    [InlineData("checks that wait their turn", NodeState.Quiet, WaitCause.ChecksTurn)]
    [InlineData("a refused landing", NodeState.AwaitingHuman, null)]
    public void A_gate_that_nothing_works_on_is_not_running(string at, NodeState state, WaitCause? cause)
    {
        var plan = APlan(steps: [PGate("a", PlanStepState.Running)]);
        plan = at == "a refused landing"
            ? plan with { Landing = new PlanLandingView("a", "Land.", "c", false, true) { Refused = new LandingRefusal("a", "dirty", []) } }
            : plan with { Doing = Doing(WaitCause.ChecksTurn) with { Gate = "a", ChecksLanding = true, AwaitsTurn = true } };

        var world = WithPlan(plan);

        Assert.Equal((state, cause), Read(world, StepId("a")));
        Assert.NotEqual(NodeState.Running, world.Find(PlanId)!.State);
    }

    [Fact]
    public void A_gate_that_its_owner_holds_back_is_not_said_to_be_not_started()
    {
        var world = WithPlan(APlan(steps: [PGate("a", PlanStepState.Ready)]) with { Doing = Doing(WaitCause.Owner) });

        Assert.Equal((NodeState.Quiet, WaitCause.Owner), Read(world, StepId("a")));
    }

    [Fact]
    public void A_part_of_a_step_reads_running_only_where_a_task_of_it_works()
    {
        var plan = APlan(steps:
        [
            PStep("a", PlanStepState.Running) with { Parts = [PStep("a.1", PlanStepState.Running, "r"), PStep("a.2", PlanStepState.Running, "w")] },
        ]) with { Escalations = [Up("t", Escalations.Owner, task: "r")] };

        var world = WithPlan(plan, StoppedTask(TaskOutcome.Escalated), In("demo", "mid-step", drivenBy: 1) with { TaskId = "w", Plan = PlanAddress.ToString() });

        Assert.Equal(
            [(NodeState.Quiet, WaitCause.Owner), (null, null)],
            world.Find(StepId("a"))!.Parts.Select(p => (p.QuietAs, p.Cause)));
    }

    [Theory]
    [InlineData("stalled")]
    [InlineData("paused")]
    public void The_links_of_a_step_that_stopped_part_way_do_not_say_it_has_not_started(string at)
    {
        TaskEvent[] reviewing = TaskViewTests.ToTheGate[..20];
        if (at == "paused")
        {
            reviewing = [.. reviewing, new StepHeld { StepId = "review", Attempt = 1 }, new TaskPaused { Held = [] }];
        }

        var world = World(TaskViewTests.ViewOf(reviewing) with { Repository = "demo" });

        Assert.Equal(LinkState.Quiet, Link(world, LinkKind.HandsOverTo, "check", "review").State);
        Assert.Equal(LinkState.Quiet, Link(world, LinkKind.Reviews, "review", "implement").State);
    }

    [Fact]
    public void The_link_of_a_reviewer_that_waits_is_not_running()
    {
        var events = TaskViewTests.ToTheGate[..20].Concat(
        [
            new ToolCallStarted { StepId = "review", Attempt = 1, Tool = "test", Seq = 21, At = TaskViewTests.ToTheGate[19].At },
            new ResourceQueued { StepId = "review", Attempt = 1, Call = 21, Claim = new Dictionary<string, int> { ["cpus"] = 1 }, Place = 1, Total = 1, Seq = 22, At = TaskViewTests.ToTheGate[19].At },
        ]);

        var world = World(TaskViewTests.ViewOf([.. events]) with { Repository = "demo", DrivenBy = 1 });

        Assert.Equal((NodeState.Quiet, WaitCause.Resources), Read(world, "demo/r/review"));
        Assert.Equal(LinkState.Quiet, Link(world, LinkKind.Reviews, "review", "implement").State);
        AssertNoLinkRunsIntoWhatWaits(world);
    }
}
