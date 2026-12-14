using Salon.Core;
using Salon.Engine;
using static Salon.Engine.Tests.SimulatedTestRepo;
using static Salon.Engine.Tests.ToolQueueTests;

namespace Salon.Engine.Tests;

// Each needs the real command runner: a started process for the claim to attach to, its guard around telling the
// queue of it, or its timeout.
[Trait("Tier", "process")]
public class ToolQueueShellTests
{
    private static (StepTools Tools, List<TaskEvent> Log) Real(SimulatedTestRepo repo, IResourceQueue queue, TimeSpan? timeout = null)
    {
        var (repository, copy) = repo.AddCopy();
        return ToolQueueTests.Tools(
            repository,
            copy,
            DefaultConfig with { Tools = new ToolsConfig { Test = new ToolCommand { Command = "echo ok", Claims = Small } } },
            queue,
            runner: null,
            timeout);
    }

    [Fact]
    public async Task A_claim_is_taken_for_the_command_attached_and_released_after_a_normal_exit()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue();
        var (tools, log) = Real(repo, queue);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        var request = Assert.Single(queue.Requests);
        Assert.Equal(("task-1", "implement"), (request.Task, request.Step));
        Assert.Equal(Small, request.Claim);
        Assert.Equal("echo ok", request.Command);
        var claim = Assert.Single(queue.Claims);
        Assert.Equal(1, claim.Disposed);
        Assert.NotNull(claim.Attached);
        Assert.Equal([ToolCallFinished.Completed], log.OfType<ToolCallFinished>().Select(f => f.End));
    }

    [Fact]
    public async Task The_claim_is_released_when_telling_the_queue_of_the_command_throws()
    {
        using var repo = new SimulatedTestRepo();
        var queue = new FakeQueue { Throws = true };
        var (tools, _) = Real(repo, queue);

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        Assert.Equal(1, Assert.Single(queue.Claims).Disposed);
    }

    [Fact]
    public async Task The_tool_timeout_does_not_run_while_the_call_waits()
    {
        using var repo = new SimulatedTestRepo();
        // The wait is longer than the timeout, and the timeout leaves a busy machine room to run the command.
        var queue = new FakeQueue { Delay = TimeSpan.FromSeconds(6) };
        var (tools, log) = Real(repo, queue, TimeSpan.FromSeconds(5));

        var result = await tools.CallAsync("test", [], CancellationToken.None);
        await tools.DisposeAsync();

        Assert.Equal(0, result.ExitCode);
        Assert.Equal([ToolCallFinished.Completed], log.OfType<ToolCallFinished>().Select(f => f.End));
    }
}
