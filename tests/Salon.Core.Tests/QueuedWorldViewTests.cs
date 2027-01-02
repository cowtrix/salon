using Salon.Core;

namespace Salon.Core.Tests;

public class QueuedWorldViewTests
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);
    private static readonly Dictionary<string, int> Claim = new() { ["memoryMb"] = 4096, ["cpus"] = 4 };
    private static readonly Workflow Workflow = Workflows.WithLoops();

    private static TaskEvent At(TaskEvent e, long seq, int seconds) => e with { Seq = seq, At = T0.AddSeconds(seconds) };

    private static TaskEvent[] Head(string step) =>
    [
        At(new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r", Budget = 1000 }, 1, 0),
        At(new StepStarted { StepId = step, Attempt = 1, BaseCommit = "c0" }, 2, 1),
    ];

    private static TaskEvent QueuedCheck() =>
        At(new ResourceQueued { StepId = "check", Attempt = 1, Check = "build", Claim = Claim, Place = 3, Total = 4 }, 3, 2);

    private static TaskEvent GrantedCheck() =>
        At(new ResourceGranted { StepId = "check", Attempt = 1, Check = "build", Claim = Claim, WaitedMs = 5000 }, 4, 7);

    private static TaskEvent[] QueuedCall() =>
    [
        At(new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test" }, 3, 2),
        At(new ResourceQueued { StepId = "implement", Attempt = 1, Call = 3, Claim = Claim, Place = 2, Total = 3 }, 4, 3),
    ];

    private static WorldView World(IEnumerable<TaskEvent> events) =>
        WorldView.Of([new WorldRepository("demo")], [TaskView.Build("r", Workflow, [.. events]) with { Repository = "demo", DrivenBy = 1 }]);

    private static WorldNode Step(WorldView world, string id) => world.Find(WorldView.StepNodeId("demo", "r", id))!;

    [Fact]
    public void A_check_with_a_queued_check_is_waiting_for_resources_and_not_running()
    {
        var world = World([.. Head("check"), QueuedCheck()]);

        var node = Step(world, "check");
        Assert.Equal(WorldNode.WaitingForResources, node.WaitingFor);
        Assert.Equal((NodeState.Quiet, WaitCause.Resources), (node.State, node.Cause));
        Assert.False(node.WaitsOnHuman);
        Assert.False(node.Stalled);
        Assert.Equal(NodeState.Quiet, world.Find(WorldView.TaskNodeId("demo", "r"))!.State);
        Assert.False(world.Find(WorldView.TaskNodeId("demo", "r"))!.WaitsOnHuman);
    }

    [Fact]
    public void An_agent_step_with_a_queued_call_is_waiting_for_resources()
    {
        var node = Step(World([.. Head("implement"), .. QueuedCall()]), "implement");

        Assert.Equal(WorldNode.WaitingForResources, node.WaitingFor);
        Assert.Equal((NodeState.Quiet, WaitCause.Resources), (node.State, node.Cause));
        Assert.False(node.WaitsOnHuman);
    }

    [Fact]
    public void A_grant_ends_the_waiting_and_the_state_is_what_it_was()
    {
        var node = Step(World([.. Head("check"), QueuedCheck(), GrantedCheck()]), "check");

        Assert.Null(node.WaitingFor);
        Assert.Equal(NodeState.Running, node.State);
    }

    [Fact]
    public void A_step_that_ended_while_queued_is_not_waiting()
    {
        var done = At(new StepFinished { StepId = "check", Attempt = 1, Succeeded = false, Result = "stopped" }, 5, 9);

        var node = Step(World([.. Head("check"), QueuedCheck(), done]), "check");

        Assert.Null(node.WaitingFor);
    }

    [Fact]
    public void A_log_with_no_queue_events_has_no_waiting_node()
    {
        var world = World(TaskViewTests.ToTheGate);

        Assert.All(world.Nodes, n => Assert.Null(n.WaitingFor));
    }
}
