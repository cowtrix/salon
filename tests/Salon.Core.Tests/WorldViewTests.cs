using Salon.Core;

namespace Salon.Core.Tests;

public partial class WorldViewTests
{
    private static readonly WorldRepository[] Listed = [new("demo"), new("gone", Missing: true)];

    private static TaskView In(string repository, string name, int? drivenBy = null) =>
        TaskViewTests.View(name) with { Repository = repository, DrivenBy = drivenBy };

    private static WorldView World(params TaskView[] tasks) => WorldView.Of(Listed, tasks);

    private static WorldLink Link(WorldView world, LinkKind kind, string from, string to) =>
        Assert.Single(world.Links, l => l.Kind == kind && l.From == $"demo/r/{from}" && l.To == $"demo/r/{to}");

    [Fact]
    public void With_no_tasks_there_is_a_node_for_each_repository_its_desk_and_its_follow_ups_and_nothing_else()
    {
        var world = World();

        Assert.Equal(["demo", "demo/@desk", "demo/@followups", "gone", "gone/@desk", "gone/@followups"], world.Nodes.Select(n => n.Id));
        Assert.Equal([NodeKind.Repository, NodeKind.Repository], world.Children(null).Select(n => n.Kind));
        Assert.Equal([NodeState.Waiting, NodeState.Failed], world.Children(null).Select(n => n.State));
        Assert.Empty(world.Links);
        Assert.Equal(["demo", "gone"], world.Children(null).Select(n => n.Id));
    }

    [Fact]
    public void Every_repository_has_one_desk_beneath_it_that_cannot_be_talked_to()
    {
        var world = World(In("demo", "at the gate"));

        foreach (var key in new[] { "demo", "gone" })
        {
            var desk = Assert.Single(world.Nodes, n => n.Kind == NodeKind.Desk && n.Repository == key);
            Assert.Equal((WorldView.DeskNodeId(key), "Desk", key, false), (desk.Id, desk.Label, desk.Parent, desk.MayBeTalkedTo));
            Assert.Contains(desk, world.Children(key));
        }

        Assert.Equal(world.Nodes.Count, world.Nodes.Select(n => n.Id).Distinct().Count());
    }

    [Fact]
    public void A_desk_is_made_for_a_repository_whose_folder_has_gone_and_none_for_one_not_listed()
    {
        var world = WorldView.Of([new("gone", Missing: true)], [In("elsewhere", "at the gate")]);

        Assert.Equal(["gone", "gone/@desk", "gone/@followups"], world.Nodes.Select(n => n.Id));
        Assert.Equal(NodeKind.Desk, world.Find("gone/@desk")!.Kind);
        Assert.Null(world.Find("elsewhere/@desk"));
    }

    [Fact]
    public void A_task_sits_in_its_repository_with_a_node_for_each_step_by_its_kind()
    {
        var world = World(In("demo", "at the gate"));

        var task = Assert.Single(world.Children("demo"), n => n.Kind == NodeKind.Task);
        Assert.Equal(("demo/r", NodeKind.Task, "r", "do it"), (task.Id, task.Kind, task.Address, task.Label));
        Assert.Equal(("demo", "r", null), (task.Repository, task.TaskId, task.StepId));
        Assert.Equal(
            [("demo/r/implement", NodeKind.Agent), ("demo/r/check", NodeKind.Check), ("demo/r/review", NodeKind.Agent), ("demo/r/approve", NodeKind.Gate), ("demo/r/@merge", NodeKind.Merge)],
            world.Children("demo/r").Select(n => (n.Id, n.Kind)));
        Assert.Equal(["author", "build", "verify", "", ""], world.Children("demo/r").Select(n => n.Role));
        Assert.Equal(["r/implement", "r/check", "r/review", "r/approve", "r/merge"], world.Children("demo/r").Select(n => n.Address));
        Assert.All(world.Children("demo/r").Where(n => n.Kind != NodeKind.Merge), n => Assert.Equal(("demo", "r", n.Label), (n.Repository, n.TaskId, n.StepId)));
        Assert.DoesNotContain(world.Children("gone"), n => n.Kind is not (NodeKind.Desk or NodeKind.FollowUps));
    }

    [Fact]
    public void A_task_of_a_repository_that_is_not_listed_is_left_out()
    {
        var world = World(In("elsewhere", "at the gate"));

        Assert.Equal(6, world.Nodes.Count);
        Assert.DoesNotContain(world.Nodes, n => n.Repository == "elsewhere");
    }

    [Fact]
    public void An_agents_attempts_sit_beneath_it_and_a_check_or_gate_has_none()
    {
        var world = World(In("demo", "at the gate"));

        var attempts = world.Children("demo/r/implement").ToList();
        Assert.Equal(["demo/r/implement/1", "demo/r/implement/2"], attempts.Select(a => a.Id));
        Assert.All(attempts, a => Assert.Equal((NodeKind.Attempt, NodeState.Passed, "model-s"), (a.Kind, a.State, a.Role)));
        Assert.Equal([1, 2], attempts.Select(a => a.Attempt));
        Assert.Equal(["r/implement/1", "r/implement/2"], attempts.Select(a => a.Address));
        Assert.Single(world.Children("demo/r/review"));
        Assert.Empty(world.Children("demo/r/check"));
        Assert.Empty(world.Children("demo/r/approve"));
    }

    [Theory]
    [InlineData("mid-step", NodeState.Running, true, false, 0)]
    [InlineData("at the gate", NodeState.AwaitingHuman, true, true, 3)]
    [InlineData("approved", NodeState.Passed, false, false, 4)]
    [InlineData("rejected", NodeState.Failed, false, false, 3)]
    [InlineData("escalated", NodeState.Escalated, false, false, 1)]
    [InlineData("over budget", NodeState.Escalated, false, false, 0)]
    [InlineData("escalated, waiting", NodeState.Escalated, true, true, 1)]
    [InlineData("over budget, waiting", NodeState.Escalated, true, true, 0)]
    public void A_task_says_its_state_whether_it_is_live_whether_it_waits_on_the_human_and_how_far_it_is(
        string log, NodeState state, bool live, bool waits, int done)
    {
        var task = World(In("demo", log, drivenBy: 7)).Find("demo/r")!;

        Assert.Equal((state, live, waits), (task.State, task.Live, task.WaitsOnHuman));
        Assert.Equal(new Progress(done, 4), task.Progress);
        Assert.False(task.Stalled);
    }

    public static TheoryData<string, bool> EscalatedEnds() => new()
    {
        { "waiting", true },
        { "given up", false },
        { "an old log with no give-up", false },
    };

    [Theory]
    [MemberData(nameof(EscalatedEnds))]
    public void An_escalated_step_and_its_task_wait_on_the_human_only_until_the_task_is_finished(string how, bool waits)
    {
        TaskEvent[] end = how switch
        {
            "waiting" => [],
            "given up" => [new GivenUp { By = "sean" }, new TaskFinished { Outcome = TaskOutcome.Escalated }],
            _ => [new TaskFinished { Outcome = TaskOutcome.Escalated }],
        };
        var view = TaskViewTests.ViewOf([.. TaskViewTests.ToTheGate[..12], new Escalated { StepId = "check", Reason = "limit" }, .. end]) with { Repository = "demo" };
        var world = World(view);

        var check = world.Find("demo/r/check")!;
        var task = world.Find("demo/r")!;
        Assert.Equal(how == "given up" ? NodeState.Failed : NodeState.Escalated, check.State);
        Assert.Equal(how == "given up" ? NodeState.Failed : NodeState.Escalated, task.State);
        Assert.Equal((waits, waits), (check.WaitsOnHuman, task.WaitsOnHuman));
        Assert.Equal(waits, task.Live);
        Assert.DoesNotContain(world.Nodes.Where(n => n.Repository == "demo" && n.TaskId == "r"), n => !waits && n.WaitsOnHuman);
    }

    [Fact]
    public void A_running_task_that_nothing_drives_has_stalled_and_one_at_its_gate_has_not()
    {
        Assert.True(World(In("demo", "mid-step")).Find("demo/r")!.Stalled);
        Assert.False(World(In("demo", "mid-step", drivenBy: 7)).Find("demo/r")!.Stalled);
        Assert.False(World(In("demo", "at the gate")).Find("demo/r")!.Stalled);
        Assert.False(World(In("demo", "approved")).Find("demo/r")!.Stalled);
    }

    [Fact]
    public void Nothing_of_a_stalled_task_is_left_running_and_one_that_died_again_waits_on_the_person()
    {
        var stalled = In("demo", "mid-step");
        var running = World(stalled).Nodes.Where(n => n.TaskId == "r" && n.State == NodeState.Running).ToList();

        Assert.Contains(running, n => n.Kind == NodeKind.Attempt);
        Assert.All(running, n => Assert.True(n.Stalled, n.Id));
        Assert.False(World(stalled).Find("demo/r")!.WaitsOnHuman);
        Assert.True(World(stalled with { DiedSinceStep = true }).Find("demo/r")!.WaitsOnHuman);
    }

    [Fact]
    public void A_step_shows_its_own_state_and_an_open_gate_waits_on_the_human()
    {
        var world = World(In("demo", "at the gate"));

        Assert.Equal(
            [NodeState.Passed, NodeState.Passed, NodeState.Passed, NodeState.AwaitingHuman, NodeState.Waiting],
            world.Children("demo/r").Select(n => n.State));
        Assert.Equal([false, false, false, true, false], world.Children("demo/r").Select(n => n.WaitsOnHuman));
        Assert.All(world.Nodes, n => Assert.False(n.MayBeTalkedTo));
    }

    [Fact]
    public void Each_step_hands_over_to_the_next_and_the_link_says_how_far_the_work_has_come()
    {
        var world = World(In("demo", "mid-step"));

        Assert.Equal(LinkState.Waiting, Link(world, LinkKind.HandsOverTo, "implement", "check").State);
        Assert.Equal(LinkState.Waiting, Link(world, LinkKind.HandsOverTo, "check", "review").State);

        world = World(In("demo", "at the gate"));

        Assert.Equal(LinkState.Done, Link(world, LinkKind.HandsOverTo, "implement", "check").State);
        Assert.Equal(LinkState.Done, Link(world, LinkKind.HandsOverTo, "check", "review").State);
        Assert.Equal(LinkState.AwaitingHuman, Link(world, LinkKind.HandsOverTo, "review", "approve").State);
        Assert.Equal(4, world.Links.Count(l => l.Kind == LinkKind.HandsOverTo));
    }

    private static WorldNode MergeOf(TaskView view) => World(view).Find("demo/r/@merge")!;

    private static WorldLink MergeLink(TaskView view) =>
        Assert.Single(World(view).Links, l => l.Kind == LinkKind.HandsOverTo && l.To == "demo/r/@merge");

    [Fact]
    public void A_running_task_has_a_merge_that_has_not_started_and_the_gate_hands_over_to_it()
    {
        var merge = MergeOf(In("demo", "mid-step", drivenBy: 7));

        Assert.Equal((NodeKind.Merge, "demo/r", "r/merge", "merge", "", NodeState.Waiting, false), (merge.Kind, merge.Parent, merge.Address, merge.Label, merge.Role, merge.State, merge.WaitsOnHuman));
        var link = MergeLink(In("demo", "mid-step", drivenBy: 7));
        Assert.Equal(("demo/r/approve", LinkState.Waiting), (link.From, link.State));
    }

    [Fact]
    public void A_task_at_its_gate_has_a_merge_that_waits_and_the_link_is_still_waiting()
    {
        var view = In("demo", "at the gate");

        Assert.Equal((NodeState.Waiting, false), (MergeOf(view).State, MergeOf(view).WaitsOnHuman));
        Assert.Equal(LinkState.Waiting, MergeLink(view).State);
    }

    [Fact]
    public void An_approved_and_merged_task_has_a_passed_merge_into_its_branch()
    {
        var view = In("demo", "approved") with { Merge = new MergeStanding("main", "abc123", null) };

        var merge = MergeOf(view);
        Assert.Equal((NodeState.Passed, "into main", false, null), (merge.State, merge.Role, merge.WaitsOnHuman, merge.Problem));
        Assert.Equal(LinkState.Done, MergeLink(view).State);
    }

    [Fact]
    public void An_approved_task_whose_merge_is_held_waits_on_the_human_with_the_reason()
    {
        var view = In("demo", "approved") with { Merge = new MergeStanding("main", null, "The checkout moved.") };

        var merge = MergeOf(view);
        Assert.Equal((NodeState.AwaitingHuman, "into main", true, "The checkout moved."), (merge.State, merge.Role, merge.WaitsOnHuman, merge.Problem));
        Assert.Equal(LinkState.AwaitingHuman, MergeLink(view).State);
    }

    [Fact]
    public void A_rejected_task_has_a_merge_that_will_never_happen_and_is_drawn_as_failed()
    {
        var view = In("demo", "rejected");

        Assert.Equal((NodeState.Failed, false), (MergeOf(view).State, MergeOf(view).WaitsOnHuman));
        Assert.Equal(LinkState.Refused, MergeLink(view).State);
    }

    [Fact]
    public void A_task_given_up_after_its_approval_has_a_failed_merge_even_when_it_was_held()
    {
        var view = In("demo", "approved") with { GivenUpBy = "sean", Merge = new MergeStanding("main", null, "The checkout moved.") };

        var merge = MergeOf(view);
        Assert.Equal((NodeState.Failed, false, null), (merge.State, merge.WaitsOnHuman, merge.Problem));
    }

    [Fact]
    public void An_approved_task_whose_branch_is_tagged_not_to_be_merged_has_a_failed_merge()
    {
        var view = In("demo", "approved") with { Tag = "salon/declined/sal/tk-1", Merge = new MergeStanding("main", null, "no") };

        Assert.Equal(NodeState.Failed, MergeOf(view).State);
    }

    [Fact]
    public void A_task_given_up_before_its_approval_has_a_failed_merge_not_a_waiting_one()
    {
        var view = TaskViewTests.ViewOf([.. TaskViewTests.ToTheGate[..12], new Escalated { StepId = "check", Reason = "limit" }, new GivenUp { By = "sean" }, new TaskFinished { Outcome = TaskOutcome.Escalated }]) with { Repository = "demo" };

        Assert.Equal(NodeState.Failed, MergeOf(view).State);
    }

    [Fact]
    public void An_old_task_with_no_merge_recorded_is_drawn_by_its_outcome_and_never_waits_forever()
    {
        var approved = In("demo", "approved");
        Assert.Null(approved.Merge);
        Assert.Equal((NodeState.Passed, "", false), (MergeOf(approved).State, MergeOf(approved).Role, MergeOf(approved).WaitsOnHuman));
        Assert.Equal(NodeState.Failed, MergeOf(In("demo", "escalated")).State);
    }

    [Fact]
    public void A_verifier_reviews_the_steps_it_is_set_to_judge()
    {
        var waiting = Link(World(In("demo", "mid-step")), LinkKind.Reviews, "review", "implement");
        var done = Link(World(In("demo", "at the gate")), LinkKind.Reviews, "review", "implement");

        Assert.Equal(LinkState.Waiting, waiting.State);
        Assert.Equal((LinkState.Done, 1), (done.State, done.Count));
    }

    [Fact]
    public void While_a_step_is_under_way_the_hand_over_to_it_and_its_review_are_live()
    {
        var reviewing = World(TaskViewTests.ViewOf(TaskViewTests.ToTheGate[..20]) with { Repository = "demo", DrivenBy = 1 });

        Assert.Equal(NodeState.Running, reviewing.Find("demo/r/review")!.State);
        Assert.Equal(LinkState.Live, Link(reviewing, LinkKind.HandsOverTo, "check", "review").State);
        Assert.Equal(LinkState.Live, Link(reviewing, LinkKind.Reviews, "review", "implement").State);
        Assert.Equal(LinkState.Waiting, Link(reviewing, LinkKind.HandsOverTo, "review", "approve").State);
    }

    [Fact]
    public void A_review_that_fails_is_refused_and_the_hand_over_to_it_is_done()
    {
        var failed = World(TaskViewTests.ViewOf(
            [.. TaskViewTests.ToTheGate[..20], new StepFinished { StepId = "review", Attempt = 1, Succeeded = false, Result = "no" }]) with { Repository = "demo" });

        Assert.Equal(NodeState.Failed, failed.Find("demo/r/review")!.State);
        Assert.Equal(LinkState.Refused, Link(failed, LinkKind.Reviews, "review", "implement").State);
        Assert.Equal(LinkState.Done, Link(failed, LinkKind.HandsOverTo, "check", "review").State);
    }

    [Fact]
    public void A_task_decided_and_not_yet_finished_is_still_live()
    {
        var decided = World(TaskViewTests.ViewOf(
            [.. TaskViewTests.ToTheGate, new GateDecided { StepId = "approve", Approved = false, By = "sean", Reason = "no" }]) with { Repository = "demo" });

        var task = decided.Find("demo/r")!;
        Assert.Equal((NodeState.Failed, true, false, false), (task.State, task.Live, task.WaitsOnHuman, task.Stalled));
    }

    [Fact]
    public void A_task_whose_log_cannot_be_read_at_all_is_neither_live_nor_stalled_and_says_what_is_wrong()
    {
        var world = World(new TaskView { TaskId = "r", Repository = "demo", Problem = "line 1 cannot be read" });

        var task = world.Find("demo/r")!;
        Assert.Equal((NodeState.Failed, false, false, "line 1 cannot be read"), (task.State, task.Live, task.Stalled, task.Problem));
        Assert.Empty(world.Children("demo/r"));
    }

    [Fact]
    public void A_task_whose_workflow_was_read_and_whose_log_was_not_is_neither_live_nor_stalled()
    {
        var task = World(TaskViewTests.ViewOf() with { Repository = "demo", Problem = "line 1 cannot be read" }).Find("demo/r")!;

        Assert.Equal((NodeState.Failed, false, false), (task.State, task.Live, task.Stalled));
        Assert.NotEmpty(World(TaskViewTests.ViewOf() with { Repository = "demo", Problem = "line 1 cannot be read" }).Children("demo/r"));
    }

    [Fact]
    public void Only_a_task_that_cannot_be_read_at_all_is_marked_unread()
    {
        var world = World(
            new TaskView { TaskId = "unread", Repository = "demo", Problem = "line 1 cannot be read" },
            In("demo", "mid-step") with { TaskId = "given-up", GivenUpBy = "the person", Finished = true },
            In("demo", "mid-step") with { TaskId = "part-read", Problem = "line 9 cannot be read" });

        Assert.Equal(["demo/unread"], world.Nodes.Where(n => n.Unread).Select(n => n.Id));
    }

    [Fact]
    public void A_task_read_only_part_way_keeps_its_state_and_says_what_is_wrong()
    {
        var task = World(In("demo", "mid-step") with { Problem = "line 9 cannot be read" }).Find("demo/r")!;

        Assert.Equal((NodeState.Running, true, true, "line 9 cannot be read"), (task.State, task.Live, task.Stalled, task.Problem));
    }

    [Fact]
    public void A_desk_or_a_board_cannot_share_an_id_with_a_task_and_a_node_given_twice_is_kept_once()
    {
        Assert.Equal("demo/@desk", WorldView.DeskNodeId("demo"));
        Assert.Equal("demo/@board/notes", WorldView.BoardNodeId("demo", "notes"));
        Assert.False(Validator.IsValidTaskId("@desk"));

        var world = World(In("demo", "approved"), In("demo", "mid-step"));

        Assert.Equal(NodeState.Passed, world.Find("demo/r")!.State);
        Assert.Single(world.Nodes, n => n.Id == "demo/r");
        Assert.Equal(world.Nodes.Count, world.Nodes.Select(n => n.Id).Distinct().Count());
        Assert.Equal(NodeState.Passed, Assert.Single(world.Nodes, n => n.Id == "demo/r").State);
    }

    [Fact]
    public void The_start_and_the_end_of_a_task_are_written_under_the_names_a_log_is_read_by()
    {
        var started = SalonJson.SerializeEvent(new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c", TaskBranch = "salon/r", Description = "do it" });
        var finished = SalonJson.SerializeEvent(new TaskFinished { Outcome = TaskOutcome.Approved });

        Assert.Contains("\"type\":\"taskStarted\"", started);
        Assert.Contains("\"taskId\":\"r\"", started);
        Assert.Contains("\"taskBranch\":\"salon/r\"", started);
        Assert.Contains("\"description\":\"do it\"", started);
        Assert.Contains("\"type\":\"taskFinished\"", finished);
    }

    [Fact]
    public void Work_sent_back_is_a_link_with_how_many_times_of_how_many_and_none_before_it_happens()
    {
        Assert.DoesNotContain(World(In("demo", "mid-step")).Links, l => l.Kind == LinkKind.SendsBack);

        var live = Link(World(In("demo", "sent back", drivenBy: 1)), LinkKind.SendsBack, "check", "implement");
        var done = Link(World(In("demo", "at the gate")), LinkKind.SendsBack, "check", "implement");

        Assert.Equal((LinkState.Live, 1, 2), (live.State, live.Count, live.Limit));
        Assert.Equal((LinkState.Done, 1, 2), (done.State, done.Count, done.Limit));
        Assert.Single(World(In("demo", "at the gate")).Links, l => l.Kind == LinkKind.SendsBack);
    }

    [Fact]
    public void A_task_with_no_description_is_labelled_by_its_id_and_a_long_one_by_its_first_line()
    {
        var blank = World(In("demo", "at the gate") with { Description = "  \n " }).Find("demo/r")!;
        var long_ = World(In("demo", "at the gate") with { Description = "\n First line \nSecond" }).Find("demo/r")!;

        Assert.Equal("r", blank.Label);
        Assert.Equal("First line", long_.Label);
    }

    [Fact]
    public void Two_repositories_with_a_task_of_one_id_give_two_nodes()
    {
        var world = WorldView.Of([new("one"), new("two")], [In("one", "approved"), In("two", "mid-step")]);

        Assert.Equal(NodeState.Passed, world.Find("one/r")!.State);
        Assert.Equal(NodeState.Running, world.Find("two/r")!.State);
        Assert.Equal(world.Nodes.Count, world.Nodes.Select(n => n.Id).Distinct().Count());
    }

    [Fact]
    public void Every_link_joins_two_nodes_that_are_there()
    {
        foreach (var name in TaskViewTests.LogNames())
        {
            var world = World(In("demo", name));

            Assert.All(world.Links, l => Assert.True(world.Find(l.From) is not null && world.Find(l.To) is not null));
            Assert.All(world.Nodes.Where(n => n.Parent is not null), n => Assert.NotNull(world.Find(n.Parent!)));
        }
    }

    private static readonly Address PlanAddress = new("TST", "PL", 1);

    private static PlanStepView PStep(string letter, PlanStepState state, params string[] tasks) =>
        new() { Letter = letter, Text = $"Step {letter}.", State = state, TaskIds = tasks };

    private static PlanView APlan(bool runs = true, bool finished = false, bool declined = false, params PlanStepView[] steps) =>
        new() { Address = PlanAddress, Title = "Title", Runs = runs, Finished = finished, Declined = declined, Steps = steps };

    private static WorldView WithPlan(PlanView plan, params TaskView[] tasks) =>
        WorldView.Of(Listed, tasks, [new RepositoryPlan("demo", plan)]);

    private static TaskView Spent(string id, long used, long? expected) =>
        In("demo", "approved") with { TaskId = id, WeightedTokens = used, ExpectedCost = expected };

    [Fact]
    public void A_plan_names_its_steps_over_their_estimate_by_the_most_one_task_is_over_and_no_other_step()
    {
        var world = WithPlan(
            APlan(steps:
            [
                PStep("a", PlanStepState.Running, "small", "large", "within"),
                PStep("b", PlanStepState.Running, "within", "exact", "unpriced"),
                PStep("c", PlanStepState.Waiting),
            ]),
            Spent("small", 130, 100), Spent("large", 180, 100), Spent("within", 90, 100), Spent("exact", 100, 100), Spent("unpriced", 500, null));

        var plan = world.Find(WorldView.PlanNodeId("demo", PlanAddress))!;
        Assert.Equal([("a", 80L)], plan.StepsOver.Select(step => (step.Letter, step.OverEstimate!.Value)));
        Assert.Equal([80L, null, null], new[] { "a", "b", "c" }.Select(letter => world.Find(StepId(letter))!.OverEstimate));
    }

    [Fact]
    public void A_plan_is_a_node_under_the_desk_with_a_node_for_each_step_in_its_state()
    {
        var world = WithPlan(APlan(steps:
        [
            PStep("a", PlanStepState.Done),
            PStep("b", PlanStepState.Running),
            PStep("c", PlanStepState.Ready),
            PStep("d", PlanStepState.Waiting),
            PStep("e", PlanStepState.AtGate) with { Gate = true, Human = true },
            PStep("f", PlanStepState.Dropped) with { Dropped = true, Spends = true, Planning = true },
        ]));

        var plan = Assert.Single(world.Children(WorldView.DeskNodeId("demo")));
        // A step of it is at its gate, so it waits on the person.
        Assert.Equal((NodeKind.Plan, "TST-PL-1", "TST-PL-1 Title", NodeState.AwaitingHuman, true), (plan.Kind, plan.Address, plan.Label, plan.State, plan.Live));
        Assert.Equal("demo", plan.Repository);

        var steps = world.Children(plan.Id).ToList();
        Assert.Equal(["a", "b", "c", "d", "e", "f"], steps.Select(s => s.Letter));
        Assert.All(steps, s => Assert.Equal((NodeKind.PlanStep, "demo"), (s.Kind, s.Repository)));
        Assert.Equal(
            [NodeState.Passed, NodeState.Quiet, NodeState.Waiting, NodeState.Waiting, NodeState.AwaitingHuman, NodeState.Dropped],
            steps.Select(s => s.State));
        Assert.Equal(
            [PlanStepState.Done, PlanStepState.Running, PlanStepState.Ready, PlanStepState.Waiting, PlanStepState.AtGate, PlanStepState.Dropped],
            steps.Select(s => s.PlanStepState!.Value));
        Assert.Equal("Step a.", steps[0].Text);
        Assert.Equal("TST-PL-1a", steps[0].Address);
        Assert.Equal(["gate", "human"], steps[4].Marks.Order());
        Assert.Equal(["dropped", "plan", "spends"], steps[5].Marks.Order());
        Assert.True(steps[4].WaitsOnHuman);
        Assert.Empty(steps[0].Marks);
        Assert.Equal(world.Nodes.Count, world.Nodes.Select(n => n.Id).Distinct().Count());
        Assert.All(world.Nodes.Where(n => n.Parent is not null), n => Assert.NotNull(world.Find(n.Parent!)));
    }

    [Fact]
    public void A_task_of_a_plan_is_beneath_the_first_step_that_covers_it_and_nowhere_else()
    {
        var world = WithPlan(
            APlan(steps: [PStep("a", PlanStepState.Done), PStep("b", PlanStepState.Running, "r", "s"), PStep("c", PlanStepState.Running, "r")]),
            In("demo", "mid-step"),
            In("demo", "mid-step") with { TaskId = "s" },
            In("demo", "mid-step") with { TaskId = "plain" });

        var b = WorldView.PlanStepNodeId("demo", PlanAddress, "b");
        var c = WorldView.PlanStepNodeId("demo", PlanAddress, "c");
        Assert.Equal(["demo/r", "demo/s"], world.Children(b).Where(n => n.Kind == NodeKind.Task).Select(n => n.Id));
        Assert.DoesNotContain(world.Children(c), n => n.Kind == NodeKind.Task);
        Assert.Equal(["demo/plain"], world.Children("demo").Where(n => n.Kind == NodeKind.Task).Select(n => n.Id));
        Assert.Single(world.Nodes, n => n.Id == "demo/r");
        Assert.Single(world.Children("demo/r"), n => n.Kind == NodeKind.Agent && n.Label == "implement");
    }

    [Fact]
    public void A_mend_of_a_plans_branch_is_beneath_the_plan_and_under_none_of_its_steps()
    {
        var mend = StoppedTask(TaskOutcome.Escalated) with { Plan = "TST-PL-1" };

        var world = WithPlan(APlan(steps: [PStep("a", PlanStepState.Done), PStep("b", PlanStepState.Running)]), mend);

        var plan = world.Find(WorldView.PlanNodeId("demo", PlanAddress))!;
        Assert.Equal(plan.Id, world.Find("demo/r")!.Parent);
        Assert.Equal([NodeState.Passed, NodeState.Quiet], world.Children(plan.Id).Where(n => n.Kind == NodeKind.PlanStep).Select(n => n.State));
        Assert.True(plan.WaitsInside);
    }

    private static PlanStepView Left(string letter, bool turn = true) =>
        PStep(letter, PlanStepState.Waiting) with { Human = true, YourTurn = turn, MayMark = turn };

    private static PlanView ALanded(params PlanStepView[] steps) =>
        APlan(runs: false, steps: steps) with
        {
            Landed = true,
            LeftToYou = [.. steps.SelectMany(s => s.Parts.Count > 0 ? s.Parts : [s]).Where(s => s.Human && s.State != PlanStepState.Done).Select(s => s.Letter)],
        };

    [Fact]
    public void A_landed_plan_with_only_steps_left_to_the_person_leaves_and_each_is_a_follow_up()
    {
        var mended = Left("e") with { Failures = [new("e", "It did not open.", "Sam", "page", 1, default)], Mend = new StepMended { Step = "e", Failure = 1, Task = "m", Commit = "3b9c41d0" } };
        var split = PStep("d", PlanStepState.Running) with { Parts = [PStep("d.1", PlanStepState.Done) with { Human = true }, Left("d.2")] };
        var landed = ALanded(Left("b"), Left("c", turn: false) with { After = ["b"] }, split, mended);
        var other = APlan(steps: [PStep("a", PlanStepState.Waiting) with { AfterElsewhere = [new StepAddress(PlanAddress, "b")] }]) with { Address = PlanAddress with { Number = 2 } };

        var world = WorldView.Of(Listed, [], [new RepositoryPlan("demo", landed), new RepositoryPlan("demo", other)]);

        var followUps = world.Children(WorldView.FollowUpsNodeId("demo"));
        Assert.Equal(
            [
                ("TST-PL-1b", FollowUpState.Ready, null, true),
                ("TST-PL-1c", FollowUpState.NotYetDue, null, false),
                ("TST-PL-1d.2", FollowUpState.Ready, null, true),
                ("TST-PL-1e", FollowUpState.Ready, "Mended, try again", true),
            ],
            followUps.Select(n => (n.Address!, n.FollowUp!.State, n.FollowUp.Said, n.WaitsOnHuman)));
        var plan = world.Find(WorldView.PlanNodeId("demo", PlanAddress))!;
        Assert.False(world.Stays(plan));
        Assert.Equal(followUps.Where(n => n.WaitsOnHuman).Select(n => n.Id), Waits(world));
        Assert.DoesNotContain(plan.Id, Inside(world));
        // Another plan's wait for one of those steps stands as it did.
        Assert.Contains((StepId("b"), StepId("a", 2), LinkState.Waiting), Before(world));
    }

    [Theory]
    [InlineData(Escalations.User)]
    [InlineData(Escalations.Desk)]
    public void A_failed_step_of_a_landed_plan_is_counted_once_at_its_follow_up(string with)
    {
        var failed = Up("failed-b", with, step: "b") with { Key = "failed:b:3" };
        var failure = new StepFailure("b", "It did not open.", "Sam", "page", 3, default);
        var step = Left("b") with { State = PlanStepState.Failed, YourTurn = false, Standing = failure, Failures = [failure] };

        var world = WithPlan(ALanded(step) with { Escalations = [failed] });

        var followUp = world.Find(WorldView.FollowUpNodeId("demo", "TST-PL-1b"))!;
        Assert.Equal((FollowUpState.Failed, NodeState.Failed), (followUp.FollowUp!.State, followUp.State));
        Assert.Equal([followUp.Id], Waits(world));
        var plan = world.Find(WorldView.PlanNodeId("demo", PlanAddress))!;
        Assert.False(world.Stays(plan));
        // The escalation is still read on the plan and its step.
        Assert.Equal([failed], plan.Escalations);
        Assert.Equal([failed], world.Find(StepId("b"))!.Escalations);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_landed_plan_stays_while_a_mend_of_it_runs_or_waits(bool waits)
    {
        var mend = waits ? StoppedTask(TaskOutcome.Escalated) with { Plan = PlanAddress.ToString() } : In("demo", "mid-step") with { Plan = PlanAddress.ToString() };

        var world = WithPlan(ALanded(Left("b")), mend);

        Assert.True(world.Stays(world.Find(WorldView.PlanNodeId("demo", PlanAddress))!));
    }

    private static PlanStepView PGate(string letter, PlanStepState state) => PStep(letter, state) with { Gate = true };

    private static List<(string From, string To, LinkState State)> FromMends(WorldView world) =>
        [.. world.Links.Where(l => world.Find(l.From)?.Kind == NodeKind.Task && world.Find(l.To)?.Kind == NodeKind.PlanStep).Select(l => (l.From, l.To, l.State))];

    private static TaskView Mend(string where) => where switch
    {
        "under way" => StoppedTask(TaskOutcome.Running),
        "escalated" => StoppedTask(TaskOutcome.Escalated),
        "paused" => StoppedTask(TaskOutcome.Paused),
        "approved, not yet merged" => StoppedTask(TaskOutcome.Approved),
        "its merge held" => StoppedTask(TaskOutcome.Approved) with { Merge = new MergeStanding("tst/pl-1", null, "It conflicts.") },
        "merged" => StoppedTask(TaskOutcome.Approved) with { Merge = new MergeStanding("tst/pl-1", "abc123", null) },
        "declined" => StoppedTask(TaskOutcome.Rejected),
        "given up" => StoppedTask(TaskOutcome.Escalated) with { GivenUpBy = "the person" },
        _ => throw new ArgumentOutOfRangeException(nameof(where), where, null),
    };

    [Theory]
    [InlineData("under way")]
    [InlineData("escalated")]
    [InlineData("paused")]
    [InlineData("approved, not yet merged")]
    [InlineData("its merge held")]
    public void An_open_mend_comes_before_the_next_gate_which_names_it_as_not_done(string where)
    {
        var world = WithPlan(
            APlan(steps: [PGate("a", PlanStepState.Done), PStep("b", PlanStepState.Running), PGate("c", PlanStepState.Waiting), PGate("d", PlanStepState.Waiting)]),
            Mend(where));

        Assert.Equal([("demo/r", StepId("c"), LinkState.Waiting)], FromMends(world));
        Assert.Equal(["demo/r"], world.NotDoneBefore(StepId("c")).Select(n => n.Id));
    }

    [Theory]
    [InlineData(PlanStepState.AtGate)]
    [InlineData(PlanStepState.Running)]
    public void A_mend_holds_up_the_gate_whose_landing_is_shown_or_under_way_over_an_earlier_one(PlanStepState state)
    {
        var world = WithPlan(APlan(steps: [PGate("a", PlanStepState.Waiting), PGate("b", state)]), Mend("escalated"));

        // The link reads as the gate does: shown to the person, or under way with nothing at work on it.
        Assert.Equal([("demo/r", StepId("b"), state == PlanStepState.AtGate ? LinkState.AwaitingHuman : LinkState.Quiet)], FromMends(world));
    }

    [Theory]
    [InlineData("merged")]
    [InlineData("declined")]
    [InlineData("given up")]
    public void A_mend_that_has_ended_comes_before_no_step(string where)
    {
        var world = WithPlan(APlan(steps: [PStep("a", PlanStepState.Running), PGate("b", PlanStepState.Waiting)]), Mend(where));

        Assert.Empty(FromMends(world));
    }

    [Fact]
    public void A_mend_of_a_plan_with_no_gate_left_comes_before_no_step()
    {
        var world = WithPlan(
            APlan(steps:
            [
                PGate("a", PlanStepState.Done),
                PGate("b", PlanStepState.Dropped) with { Dropped = true },
                PStep("c", PlanStepState.Waiting) with { Human = true },
            ]),
            Mend("escalated"));

        Assert.Empty(FromMends(world));
    }

    [Fact]
    public void A_finished_or_declined_plan_is_shown_ended()
    {
        var finished = WithPlan(APlan(runs: false, finished: true, steps: [PStep("a", PlanStepState.Done)])).Find(WorldView.PlanNodeId("demo", PlanAddress))!;
        var declined = WithPlan(APlan(runs: false, declined: true, steps: [PStep("a", PlanStepState.Waiting)])).Find(WorldView.PlanNodeId("demo", PlanAddress))!;

        Assert.Equal((NodeState.Passed, false), (finished.State, finished.Live));
        Assert.Equal((NodeState.Failed, false), (declined.State, declined.Live));
    }

    private static PlanEscalationView Up(string about, string with = Escalations.User, string? task = null, string? step = null, bool open = true) =>
        new($"{about}:{task}{step}:{with}", about, "Text.", with) { TaskId = task, Step = step, Open = open };

    [Fact]
    public void An_escalation_is_on_the_node_of_what_it_is_about()
    {
        PlanEscalationView[] up =
        [
            Up("budget"),
            Up("branch", Escalations.Desk),
            Up("conflict", Escalations.Owner),
            Up("TST-PL-1-1", task: "r"),
            Up("TST-PL-1b", step: "b"),
        ];
        var world = WithPlan(
            APlan(steps: [PStep("a", PlanStepState.Running, "r"), PStep("b", PlanStepState.Waiting)]) with { Escalations = up },
            In("demo", "mid-step"));

        var plan = world.Find(WorldView.PlanNodeId("demo", PlanAddress))!;
        var b = world.Find(WorldView.PlanStepNodeId("demo", PlanAddress, "b"))!;
        var task = world.Find("demo/r")!;
        Assert.Equal(up[..3], plan.Escalations);
        Assert.Equal([up[3]], task.Escalations);
        Assert.Equal([up[4]], b.Escalations);
        Assert.True(plan.WaitsOnHuman);
        Assert.True(task.WaitsOnHuman);
        Assert.True(b.WaitsOnHuman);
        Assert.All(world.Nodes.Except([plan, task, b]), n => Assert.Empty(n.Escalations));
    }

    [Fact]
    public void A_failed_step_is_shown_on_its_step_and_its_plan_and_marks_only_the_step_as_waiting()
    {
        var failed = Up("failed-b", step: "b") with { Key = "failed:b:3" };
        var world = WithPlan(
            APlan(steps: [PStep("a", PlanStepState.Running, "r"), PStep("b", PlanStepState.Waiting)]) with { Escalations = [failed] },
            In("demo", "mid-step"));

        var plan = world.Find(WorldView.PlanNodeId("demo", PlanAddress))!;
        var b = world.Find(WorldView.PlanStepNodeId("demo", PlanAddress, "b"))!;
        Assert.Equal([failed], plan.Escalations);
        Assert.Equal([failed], b.Escalations);
        Assert.False(plan.WaitsOnHuman);
        Assert.True(b.WaitsOnHuman);
    }

    [Theory]
    [InlineData(Escalations.Owner, true)]
    [InlineData(Escalations.User, false)]
    public void An_escalation_not_with_you_or_of_an_ended_plan_marks_nothing(string with, bool open)
    {
        var steps = new[] { PStep("a", PlanStepState.Running, "r"), PStep("b", PlanStepState.Waiting) };
        PlanEscalationView[] up = [Up("budget", with, open: open), Up("t", with, task: "r", open: open), Up("s", with, step: "b", open: open)];

        var without = WithPlan(APlan(steps: steps), In("demo", "mid-step"));
        var world = WithPlan(APlan(steps: steps) with { Escalations = up }, In("demo", "mid-step"));

        Assert.Equal(without.Nodes.Select(n => (n.Id, n.WaitsOnHuman)), world.Nodes.Select(n => (n.Id, n.WaitsOnHuman)));
        Assert.Equal(3, world.Nodes.Sum(n => n.Escalations.Count));
    }

    [Fact]
    public void A_mark_a_node_has_for_another_reason_stays()
    {
        var steps = new[] { PStep("e", PlanStepState.AtGate) with { Gate = true, Human = true } };

        var world = WithPlan(APlan(steps: steps) with { Escalations = [Up("s", Escalations.Owner, step: "e")] });

        Assert.True(world.Find(WorldView.PlanStepNodeId("demo", PlanAddress, "e"))!.WaitsOnHuman);
    }

    [Fact]
    public void An_escalation_about_a_node_that_is_not_there_is_on_the_plans_node()
    {
        PlanEscalationView[] up = [Up("t", task: "gone", step: null), Up("s", step: "z")];

        var world = WithPlan(APlan(steps: [PStep("a", PlanStepState.Waiting)]) with { Escalations = up });

        var plan = world.Find(WorldView.PlanNodeId("demo", PlanAddress))!;
        Assert.Equal(up, plan.Escalations);
        Assert.True(plan.WaitsOnHuman);
    }

    [Fact]
    public void A_task_you_gave_up_is_not_marked_for_its_escalation()
    {
        var given = TaskViewTests.ViewOf([.. TaskViewTests.ToTheGate[..12], new Escalated { StepId = "check", Reason = "limit" }, new GivenUp { By = "sam" }, new TaskFinished { Outcome = TaskOutcome.Escalated }])
            with { Repository = "demo" };

        var world = WithPlan(APlan(steps: [PStep("a", PlanStepState.Running, given.TaskId)]) with { Escalations = [Up("t", task: given.TaskId)] }, given);

        var task = world.Find($"demo/{given.TaskId}")!;
        Assert.Single(task.Escalations);
        Assert.False(task.WaitsOnHuman);
    }

    [Fact]
    public void A_plan_of_a_repository_not_listed_is_left_out()
    {
        var world = WorldView.Of(Listed, [], [new RepositoryPlan("elsewhere", APlan(steps: [PStep("a", PlanStepState.Ready)]))]);

        Assert.DoesNotContain(world.Nodes, n => n.Kind is NodeKind.Plan or NodeKind.PlanStep);
    }

    private static string StepId(string letter, int plan = 1) => WorldView.PlanStepNodeId("demo", PlanAddress with { Number = plan }, letter);

    private static List<(string From, string To, LinkState State)> Before(WorldView world) =>
        [.. world.Links.Where(l => l.Kind == LinkKind.ComesBefore).Select(l => (l.From, l.To, l.State))];

    [Fact]
    public void A_step_has_a_link_from_each_step_of_its_plan_it_comes_after_in_the_state_of_the_later_step()
    {
        var world = WithPlan(APlan(steps:
        [
            PStep("a", PlanStepState.Done),
            PStep("b", PlanStepState.Done) with { After = ["a"] },
            PStep("c", PlanStepState.Running) with { After = ["a", "b"] },
            PStep("d", PlanStepState.AtGate) with { After = ["c"], Gate = true },
            PStep("e", PlanStepState.Ready) with { After = ["d"] },
            PStep("f", PlanStepState.Waiting) with { After = ["e"] },
            PStep("g", PlanStepState.Dropped) with { After = ["a"], Dropped = true },
        ]));

        Assert.Equal(
            [
                (StepId("a"), StepId("b"), LinkState.Done),
                (StepId("a"), StepId("c"), LinkState.Quiet),
                (StepId("b"), StepId("c"), LinkState.Quiet),
                (StepId("c"), StepId("d"), LinkState.AwaitingHuman),
                (StepId("d"), StepId("e"), LinkState.Waiting),
                (StepId("e"), StepId("f"), LinkState.Waiting),
                (StepId("a"), StepId("g"), LinkState.Dropped),
            ],
            Before(world));
        Assert.Equal(world.Links.Count, world.Links.Select(l => l.Id).Distinct().Count());
        Assert.All(world.Links, link => Assert.Same(link, world.FindLink(link.Id)));
        Assert.All(world.Links, link => Assert.Equal((NodeKind.PlanStep, NodeKind.PlanStep), (world.Find(link.From)!.Kind, world.Find(link.To)!.Kind)));
    }

    [Fact]
    public void A_step_after_a_letter_its_plan_has_not_or_after_itself_has_no_link_for_that_and_a_letter_given_twice_has_one()
    {
        var world = WithPlan(APlan(steps:
        [
            PStep("a", PlanStepState.Done) with { After = ["a"] },
            PStep("b", PlanStepState.Ready) with { After = ["z", "b", "a", "a"] },
            PStep("c", PlanStepState.Waiting) with { After = ["q"] },
        ]));

        Assert.Equal([(StepId("a"), StepId("b"), LinkState.Waiting)], Before(world));
    }

    [Fact]
    public void A_plan_whose_steps_come_after_none_has_no_such_link_and_two_plans_with_the_same_letters_are_linked_each_within_itself()
    {
        Assert.Empty(Before(WithPlan(APlan(steps: [PStep("a", PlanStepState.Done), PStep("b", PlanStepState.Ready)]))));

        var one = APlan(steps: [PStep("a", PlanStepState.Done), PStep("b", PlanStepState.Running) with { After = ["a"] }]);
        var two = one with { Address = PlanAddress with { Number = 2 }, Steps = [PStep("a", PlanStepState.Ready), PStep("b", PlanStepState.Waiting) with { After = ["a"] }] };
        var world = WorldView.Of(Listed, [], [new RepositoryPlan("demo", one), new RepositoryPlan("demo", two)]);

        Assert.Equal(
            [(StepId("a"), StepId("b"), LinkState.Quiet), (StepId("a", 2), StepId("b", 2), LinkState.Waiting)],
            Before(world));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_step_has_a_link_from_a_step_of_another_plan_it_comes_after_whichever_plan_is_listed_first(bool waitingFirst)
    {
        var waited = new RepositoryPlan("demo", APlan(steps: [PStep("a", PlanStepState.Done)]));
        var waiting = new RepositoryPlan("demo", APlan(steps:
        [
            PStep("a", PlanStepState.Running) with { AfterElsewhere = [new StepAddress(PlanAddress, "a")] },
        ]) with
        { Address = PlanAddress with { Number = 2 } });

        var world = WorldView.Of(Listed, [], waitingFirst ? [waiting, waited] : [waited, waiting]);

        Assert.Equal([(StepId("a"), StepId("a", 2), LinkState.Quiet)], Before(world));
    }

    [Fact]
    public void A_wait_on_a_part_of_another_plan_is_a_link_from_its_step_once_and_a_step_with_no_node_gives_none()
    {
        var waited = APlan(steps: [PStep("a", PlanStepState.Done)]);
        var waiting = APlan(steps:
        [
            PStep("a", PlanStepState.Waiting) with
            {
                AfterElsewhere =
                [
                    new StepAddress(PlanAddress, "a.1"),
                    new StepAddress(PlanAddress, "a.2"),
                    new StepAddress(PlanAddress, "z"),
                    new StepAddress(PlanAddress with { Number = 9 }, "a"),
                ],
            },
        ]) with
        { Address = PlanAddress with { Number = 2 } };

        var world = WorldView.Of(Listed, [], [new RepositoryPlan("demo", waited), new RepositoryPlan("demo", waiting)]);

        Assert.Equal([(StepId("a"), StepId("a", 2), LinkState.Waiting)], Before(world));
    }

    private static TaskView StoppedTask(TaskOutcome outcome, string id = "r") =>
        In("demo", "mid-step") with { TaskId = id, Plan = PlanAddress.ToString(), Outcome = outcome };

    private static List<string> Inside(WorldView world) => [.. world.Nodes.Where(n => n.WaitsInside).Select(n => n.Id)];

    [Theory]
    [InlineData(TaskOutcome.Escalated)]
    [InlineData(TaskOutcome.BudgetExceeded)]
    [InlineData(TaskOutcome.ProviderLimit)]
    public void A_stopped_task_marks_its_plan_and_every_step_that_covers_it_which_do_not_wait_on_you_themselves(TaskOutcome outcome)
    {
        var steps = new[] { PStep("a", PlanStepState.Running, "r"), PStep("b", PlanStepState.Running, "r"), PStep("c", PlanStepState.Waiting) };

        var world = WithPlan(APlan(steps: steps), StoppedTask(outcome));

        Assert.Equal([WorldView.PlanNodeId("demo", PlanAddress), StepId("a"), StepId("b")], Inside(world));
        Assert.Equal(["demo/r"], world.Nodes.Where(n => n.WaitsOnHuman && n.Kind is NodeKind.Task or NodeKind.Plan or NodeKind.PlanStep).Select(n => n.Id));
    }

    [Theory]
    [InlineData(TaskOutcome.Escalated)]
    [InlineData(TaskOutcome.BudgetExceeded)]
    [InlineData(TaskOutcome.ProviderLimit)]
    public void A_task_the_person_ended_where_it_stopped_marks_nothing(TaskOutcome outcome)
    {
        var plan = APlan(steps: [PStep("a", PlanStepState.Running, "r")]);

        Assert.Empty(Inside(WithPlan(plan, StoppedTask(outcome) with { GivenUpBy = "sam" })));
        Assert.Empty(Inside(WithPlan(plan, StoppedTask(outcome) with { Finished = true })));
    }

    [Fact]
    public void A_task_that_does_not_wait_marks_nothing()
    {
        var world = WithPlan(APlan(steps: [PStep("a", PlanStepState.Running, "r")]), In("demo", "mid-step") with { Plan = PlanAddress.ToString() });

        Assert.Empty(Inside(world));
    }

    private static List<string> Waits(WorldView world) => [.. world.Nodes.Where(WaitRule.Counted).Select(n => n.Id)];

    [Theory]
    [InlineData("a task at its gate", "demo/r")]
    [InlineData("a task with a question", "demo/r")]
    [InlineData("a task's held merge", "demo/r")]
    [InlineData("a task left stalled", "demo/r")]
    [InlineData("an escalation on a task", "demo/r")]
    [InlineData("a plan's gate", "b")]
    [InlineData("a human step", "b")]
    [InlineData("a refused landing", "b")]
    [InlineData("an escalation on a step", "b")]
    public void What_waits_is_counted_at_itself_and_everything_holding_it_waits_inside(string cause, string at)
    {
        var task = In("demo", cause == "a task at its gate" ? "at the gate" : "mid-step") with { Plan = PlanAddress.ToString() };
        task = cause switch
        {
            "a task with a question" => task with { EndedAsking = true },
            "a task's held merge" => In("demo", "approved") with { Plan = task.Plan, Merge = new MergeStanding("main", null, "It conflicts.") },
            "a task left stalled" => task with { DiedSinceStep = true },
            _ => task,
        };

        var held = at == "b" ? PStep("b", PlanStepState.Waiting) : PStep("b", PlanStepState.Running, "r");
        var plan = APlan(steps: [PStep("a", PlanStepState.Done), held]);
        plan = cause switch
        {
            "a plan's gate" => plan with { Steps = [plan.Steps[0], held with { State = PlanStepState.AtGate }] },
            "a human step" => plan with { Steps = [plan.Steps[0], held with { YourTurn = true }] },
            "a refused landing" => plan with { Landing = new PlanLandingView("b", "Land.", "c", false, true) { Refused = new LandingRefusal("b", "dirty", []) } },
            "an escalation on a task" => plan with { Escalations = [Up("t", task: "r")] },
            "an escalation on a step" => plan with { Escalations = [Up("s", step: "b")] },
            _ => plan,
        };

        var world = at == "b" ? WithPlan(plan) : WithPlan(plan, task);

        var planId = WorldView.PlanNodeId("demo", PlanAddress);
        var waiting = at == "b" ? StepId("b") : at;
        Assert.Equal([waiting], Waits(world));
        Assert.Equal(at == "b" ? [planId] : [planId, StepId("b")], Inside(world));
    }

    [Theory]
    [InlineData("unapproved")]
    [InlineData("a change")]
    [InlineData("a choice")]
    [InlineData("an escalation")]
    public void What_a_plan_itself_asks_marks_its_own_node_and_no_other(string cause)
    {
        var plan = APlan(steps: [PStep("a", PlanStepState.Waiting)]);
        plan = cause switch
        {
            "unapproved" => plan with { Unapproved = true, Runs = false },
            "a change" => plan with { Change = new PlanChangeView(1, "More.", []) },
            "a choice" => plan with { Choices = [new PlanChoiceView(new GateChoice("c", "Which?", []), null, true)] },
            _ => plan with { Escalations = [Up("budget")] },
        };

        var world = WithPlan(plan);

        Assert.Equal([WorldView.PlanNodeId("demo", PlanAddress)], Waits(world));
        Assert.Empty(Inside(world));
    }

    [Fact]
    public void A_split_step_and_the_part_a_stopped_task_covers_are_marked_and_its_other_parts_are_not()
    {
        var parts = new[] { PStep("a.1", PlanStepState.Running, "r"), PStep("a.2", PlanStepState.Running, "s") };

        var world = WithPlan(
            APlan(steps: [PStep("a", PlanStepState.Running, "r", "s") with { Parts = parts }]),
            In("demo", "mid-step") with { Plan = PlanAddress.ToString() },
            StoppedTask(TaskOutcome.Escalated, "s"));

        var a = world.Find(StepId("a"))!;
        Assert.True(a.WaitsInside);
        Assert.Equal([false, true], a.Parts.Select(part => part.WaitsInside));
    }

    [Fact]
    public void A_stopped_task_that_covers_no_step_marks_its_plan_alone()
    {
        var world = WithPlan(APlan(steps: [PStep("a", PlanStepState.Waiting)]), StoppedTask(TaskOutcome.Escalated));

        Assert.Equal([WorldView.PlanNodeId("demo", PlanAddress)], Inside(world));
    }

    [Fact]
    public void A_split_step_carries_its_parts_which_are_no_nodes_and_what_is_of_a_part_is_on_its_step()
    {
        var parts = new[] { PStep("b.1", PlanStepState.Done, "r"), PStep("b.2", PlanStepState.Running, "s") with { After = ["a"] } };
        var world = WithPlan(
            APlan(steps:
            [
                PStep("a", PlanStepState.Done),
                PStep("b", PlanStepState.Running, "r", "s") with { Parts = parts },
                PStep("c", PlanStepState.Waiting) with { After = ["b.2", "b"] },
            ]) with { Escalations = [Up("TST-PL-1b.2", step: "b.2")] },
            In("demo", "mid-step", drivenBy: 1),
            In("demo", "mid-step", drivenBy: 2) with { TaskId = "s" });

        var b = world.Find(StepId("b"))!;
        Assert.Equal(["a", "b", "c"], world.Nodes.Where(n => n.Kind == NodeKind.PlanStep).Select(n => n.Letter));
        Assert.Equal(parts, b.Parts);
        Assert.Equal(["demo/r", "demo/s"], world.Children(b.Id).Where(n => n.Kind == NodeKind.Task).Select(n => n.Id));
        Assert.Equal([(StepId("b"), StepId("c"), LinkState.Waiting)], Before(world));
        Assert.Single(b.Escalations);
        Assert.Empty(world.Find(StepId("a"))!.Parts);
    }
}
