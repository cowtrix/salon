using Salon.Core;

namespace Salon.Core.Tests;

public class PauseViewTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly string Plan = One.ToString();

    private static readonly PlanView PlanView = new()
    {
        Address = One,
        Runs = true,
        Steps = [new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Waiting }],
    };

    // Up to the start of a step: under way, with a step still to run.
    private static TaskView Task(bool driven, params TaskEvent[] events) =>
        TaskView.Build("r", Workflows.WithLoops(), events.Length > 0 ? events : TaskViewTests.ToTheGate[..2]) with
        {
            Repository = "demo",
            Plan = Plan,
            DrivenBy = driven ? 1 : null,
        };

    private static WorldView World(TaskView? task, params PauseNode[] paused) => WorldView.Of(
        [new WorldRepository("demo") { Paused = paused }],
        task is null ? [] : [task],
        [new RepositoryPlan("demo", PlanView)]);

    private static WorldNode Only(WorldView world, NodeKind kind) => world.Nodes.Single(n => n.Kind == kind);

    [Fact]
    public void A_paused_repository_shows_it_and_so_does_everything_it_holds()
    {
        var world = World(Task(driven: false), PauseNode.Repository);

        Assert.All(
            [NodeKind.Repository, NodeKind.Desk, NodeKind.Plan, NodeKind.Task],
            kind => Assert.Equal(NodeState.Paused, Only(world, kind).State));
        Assert.NotNull(Only(world, NodeKind.Plan).OwnerPausedBy);
    }

    [Fact]
    public void A_paused_Specialist_shows_it_and_the_Desks_pause_does_not_hold_it()
    {
        var picture = new SpecialistPicture("exports", SpecialistPhase.Active);

        Assert.Equal(NodeState.Paused, WorldView.SpecialistNode("demo", picture, [PauseNode.Repository]).State);
        Assert.Equal(NodeState.Paused, WorldView.SpecialistNode("demo", picture with { Phase = SpecialistPhase.Paused }).State);
        Assert.Null(WorldView.SpecialistNode("demo", picture, [PauseNode.Desk]).PausedBy);
    }

    [Fact]
    public void A_held_task_whose_work_still_runs_is_pausing_and_names_the_parent_that_holds_it()
    {
        var world = World(Task(driven: true), PauseNode.Plan(Plan));

        var task = Only(world, NodeKind.Task);
        Assert.Equal(NodeState.Pausing, task.State);
        Assert.Contains(Plan, task.PausedBy);
        Assert.Equal(NodeState.Pausing, Only(world, NodeKind.Plan).State);
    }

    [Fact]
    public void A_held_task_that_waits_behind_the_head_of_a_merge_queue_runs_nothing_and_is_paused()
    {
        var waiting = Task(driven: true) with { Queued = new MergeWait("main", 2, 2) };

        Assert.Equal(NodeState.Paused, Only(World(waiting, PauseNode.Task("r")), NodeKind.Task).State);
    }

    [Fact]
    public void A_paused_task_is_shown_neither_stalled_nor_waiting()
    {
        var task = Only(World(Task(driven: false), PauseNode.Task("r")), NodeKind.Task);

        Assert.Equal(NodeState.Paused, task.State);
        Assert.False(task.Stalled);
        Assert.False(task.WaitsOnHuman);
        Assert.Null(task.WaitingFor);
    }

    [Fact]
    public void A_task_its_log_says_is_paused_is_not_shown_waiting_to_start_where_no_pause_is_read()
    {
        var paused = Task(driven: false, [.. TaskViewTests.ToTheGate[..2], new TaskPaused { Held = ["its own pause"] }]);

        Assert.Equal(NodeState.Paused, Only(World(paused), NodeKind.Task).State);
    }

    [Fact]
    public void A_paused_task_is_not_shown_out_of_budget()
    {
        var over = Task(driven: false, [.. TaskViewTests.ToTheGate[..2], new BudgetExceeded { Used = 100, Budget = 100 }]);

        var world = World(over, PauseNode.Task("r"));

        Assert.Equal(NodeState.Paused, Only(world, NodeKind.Task).State);
        Assert.False(Only(world, NodeKind.Task).WaitsOnHuman);
        Assert.DoesNotContain(world.Nodes, n => n.TaskId is not null && n.WaitsOnHuman);
    }

    [Fact]
    public void A_split_steps_part_says_nothing_waits_inside_for_a_paused_task_over_budget()
    {
        var over = Task(driven: false, [.. TaskViewTests.ToTheGate[..2], new BudgetExceeded { Used = 100, Budget = 100 }]);
        var part = new PlanStepView { Letter = "a1", Text = "One.", State = PlanStepState.Running, TaskIds = [over.TaskId] };
        var plan = PlanView with { Steps = [new PlanStepView { Letter = "a", Text = "One.", Parts = [part] }] };
        PlanStepView Shown(params PauseNode[] paused) => Only(
            WorldView.Of([new WorldRepository("demo") { Paused = paused }], [over], [new RepositoryPlan("demo", plan)]),
            NodeKind.PlanStep).Parts[0];

        Assert.True(Shown().WaitsInside);
        Assert.False(Shown(PauseNode.Task(over.TaskId)).WaitsInside);
    }

    [Fact]
    public void A_paused_task_at_its_gate_still_shows_what_waits_on_you()
    {
        var task = Only(World(Task(driven: false, TaskViewTests.ToTheGate), PauseNode.Plan(Plan)), NodeKind.Task);

        Assert.Equal(NodeState.AwaitingHuman, task.State);
        Assert.True(task.WaitsOnHuman);
        Assert.NotNull(task.PausedBy);
    }

    [Fact]
    public void A_paused_owner_does_not_show_its_plan_as_paused()
    {
        var plan = Only(World(null, PauseNode.Owner(Plan)), NodeKind.Plan);

        Assert.NotNull(plan.OwnerPausedBy);
        Assert.Null(plan.PausedBy);
        Assert.False(plan.State is NodeState.Paused or NodeState.Pausing);
    }

    [Fact]
    public void A_paused_plan_says_no_other_wait()
    {
        var waiting = PlanView with { Doing = new PlanDoing(PlanDoingKind.Waiting, "Waiting for a free place") { State = "No free place" } };
        WorldNode Shown(params PauseNode[] paused) => Only(
            WorldView.Of([new WorldRepository("demo") { Paused = paused }], [], [new RepositoryPlan("demo", waiting)]),
            NodeKind.Plan);

        Assert.NotNull(Shown().Wait);
        Assert.Null(Shown(PauseNode.Plan(Plan)).Wait);
    }

    [Theory]
    [InlineData(true, NodeState.Pausing)]
    [InlineData(false, NodeState.Paused)]
    public void A_step_and_a_part_of_paused_tasks_are_pausing_while_one_of_them_still_runs(bool driven, NodeState expected)
    {
        var idle = Task(driven: false) with { TaskId = "idle" };
        var other = Task(driven);
        var part = new PlanStepView { Letter = "a1", Text = "One.", State = PlanStepState.Running, TaskIds = [idle.TaskId, other.TaskId], Next = "Next" };
        var plan = PlanView with
        {
            Steps = [new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Running, TaskIds = part.TaskIds, Parts = [part] }],
        };
        WorldNode Shown(params PauseNode[] paused) => Only(
            WorldView.Of([new WorldRepository("demo") { Paused = paused }], [idle, other], [new RepositoryPlan("demo", plan)]),
            NodeKind.PlanStep);

        var step = Shown(PauseNode.Plan(Plan));

        Assert.Equal(expected, step.State);
        Assert.Equal(expected, step.Parts[0].Pause);
        // A step is not a node that can be paused, and a held plan starts nothing.
        Assert.Null(step.PausedBy);
        Assert.Null(step.Parts[0].Next);
        // One of its tasks is not held.
        Assert.Equal(NodeState.Running, Shown(PauseNode.Task("idle")).State);
    }

    private static readonly string Owned = WorldView.PlanNodeId("demo", One);

    private static WorldView Turning(string agent, params PauseNode[] paused)
    {
        var world = World(null, paused);
        var specialist = WorldView.SpecialistNode("demo", new SpecialistPicture("exports", SpecialistPhase.Active), paused);
        return new WorldView(WorldView.PausingOverTurns([.. world.Nodes, specialist], new HashSet<string> { agent }), world.Links);
    }

    [Theory]
    [InlineData("desk")]
    [InlineData("owner")]
    [InlineData("specialist")]
    public void A_paused_repository_is_pausing_while_an_agent_under_it_has_a_turn_open(string who)
    {
        var agent = who switch
        {
            "desk" => WorldView.DeskNodeId("demo"),
            "owner" => Owned,
            _ => WorldView.SpecialistNodeId("demo", "exports"),
        };

        Assert.Equal(NodeState.Pausing, Only(Turning(agent, PauseNode.Repository), NodeKind.Repository).State);
        Assert.Equal(NodeState.Paused, Only(Turning("none", PauseNode.Repository), NodeKind.Repository).State);
    }

    [Fact]
    public void A_paused_plan_is_pausing_while_its_owner_has_a_turn_open()
    {
        Assert.Equal(NodeState.Pausing, Only(Turning(Owned, PauseNode.Plan(Plan)), NodeKind.Plan).State);
        Assert.Equal(NodeState.Paused, Only(Turning("none", PauseNode.Plan(Plan)), NodeKind.Plan).State);
    }

    [Fact]
    public void An_owner_or_a_Desk_paused_on_its_own_marks_neither_its_plan_nor_its_repository()
    {
        foreach (var (agent, pause) in new[] { (Owned, PauseNode.Owner(Plan)), (WorldView.DeskNodeId("demo"), PauseNode.Desk) })
        {
            var world = Turning(agent, pause);

            Assert.All([NodeKind.Plan, NodeKind.Repository], kind => Assert.False(Only(world, kind).State is NodeState.Paused or NodeState.Pausing));
        }
    }

    [Fact]
    public void The_Desk_is_told_that_a_held_task_is_paused()
    {
        var held = Task(driven: false) with { PausedBy = "its plan is paused" };

        Assert.Contains("paused: its plan is paused", Desk.Line(held));
        Assert.Contains("paused: its plan is paused", Desk.Status(held, Workflows.WithLoops()));
    }

    // A step that has put a question that blocks: still running, then ended for the answer.
    private static readonly TaskEvent[] Asking =
    [
        TaskViewTests.ToTheGate[0],
        new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
        new QuestionAsked { StepId = "implement", Attempt = 1, Question = "Who reads it?", Blocks = "Step b" },
        new StepFinished { StepId = "implement", Attempt = 1, Succeeded = false, Asking = true, Commit = "c1", Result = "a draft" },
    ];

    [Theory]
    [InlineData(4, NodeState.Paused)]
    [InlineData(3, NodeState.Pausing)]
    public void A_held_task_with_a_question_is_pausing_only_while_its_step_still_runs(int events, NodeState expected)
    {
        var world = World(Task(driven: true, Asking[..events]), PauseNode.Plan(Plan));

        var task = Only(world, NodeKind.Task);
        Assert.Equal(expected, task.State);
        Assert.True(task.WaitsOnHuman);
        Assert.Equal(expected, Only(world, NodeKind.Plan).State);
    }

    [Fact]
    public void A_paused_Specialist_is_pausing_while_a_step_of_its_task_still_runs()
    {
        PauseNode[] paused = [PauseNode.Specialist("exports")];
        var world = World(Task(driven: true, Asking[..3]) with { Specialist = "exports" }, paused);

        var node = WorldView.SpecialistNode("demo", new SpecialistPicture("exports", SpecialistPhase.Paused), paused, world.PausingSpecialists);

        Assert.Equal(NodeState.Pausing, node.State);
    }

    [Theory]
    [InlineData("escalated")]
    [InlineData("asked")]
    public void The_Desk_is_told_of_the_pause_beside_what_a_held_task_asks(string how)
    {
        TaskEvent[] events = how == "asked" ? Asking : [.. Asking[..2], new Escalated { StepId = "implement", Reason = "No way through." }];
        var held = Task(driven: false, events) with { PausedBy = "its plan is paused" };

        foreach (var told in new[] { Desk.Line(held), Desk.Status(held, Workflows.WithLoops()) })
        {
            Assert.Contains("waiting on the user", told);
            Assert.Contains("paused: its plan is paused", told);
        }
    }

    [Fact]
    public void The_report_of_a_held_task_over_budget_says_that_it_is_paused()
    {
        var held = Task(driven: false, [.. TaskViewTests.ToTheGate[..2], new BudgetExceeded { Used = 100, Budget = 100 }])
            with { PausedBy = "its plan is paused" };

        Assert.Contains("stopped for budget, and paused: its plan is paused", Desk.Report(held));
    }
}
