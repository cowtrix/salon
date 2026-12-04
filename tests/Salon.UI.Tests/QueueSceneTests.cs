using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class QueueSceneTests : BunitContext
{
    private static readonly DateTimeOffset Clock = new(2031, 3, 4, 5, 6, 7, TimeSpan.Zero);

    private static MockWorld Load(string name) => Scenes.Load(name) ?? throw new InvalidOperationException(name);

    /// <summary>The scene's own time begins at the first reading; each later one is that many seconds on.</summary>
    private static MockWorld Played(int seconds)
    {
        var world = Load("queue");
        world.Advance(Clock);
        if (seconds > 0)
        {
            world.Advance(Clock.AddSeconds(seconds));
        }

        return world;
    }

    private static AttemptView CheckAttempt(TaskView task) => task.FindStep("check")!.Attempts[^1];

    private static TaskView Waiter(MockWorld world) =>
        world.Tasks.Single(t => CheckAttempt(t).QueuedCheck is not null);

    [Fact]
    public void The_scene_is_named_and_listed_with_the_others_unchanged()
    {
        Assert.Contains(Scenes.All, s => s.Name == "queue");
        foreach (var old in new[] { "quiet-task", "review-loop", "swarm", "three-repositories", "concept", "questions", "sixty-finished", "thirty-live", "fifty-live" })
        {
            Assert.Contains(Scenes.All, s => s.Name == old);
        }
    }

    [Fact]
    public void Three_tasks_of_one_repository_and_the_third_is_queued_at_the_third_place()
    {
        var world = Load("queue");

        Assert.Equal(3, world.Tasks.Count);
        Assert.Single(world.Tasks.Select(t => t.Repository).Distinct());
        var waiter = Waiter(world);
        Assert.Equal(StepStatus.Running, waiter.FindStep("check")!.Status);
        var queued = CheckAttempt(waiter).QueuedCheck!;
        Assert.Equal(("build", 3, 3), (queued.Name, queued.Place, queued.Total));
        Assert.Equal(2, world.Tasks.Count(t => t.FindStep("check")!.Status == StepStatus.Running && CheckAttempt(t).QueuedCheck is null));
    }

    [Fact]
    public void The_waiting_task_reads_as_waiting_for_resources_in_the_world()
    {
        var world = Load("queue");

        var node = Assert.Single(world.World.Nodes, n => n.WaitingFor is not null);
        Assert.Equal(NodeKind.Check, node.Kind);
        Assert.Equal(NodeState.Running, node.State);
        Assert.Equal(Waiter(world).TaskId, node.TaskId);
    }

    [Fact]
    public void The_scene_grants_the_wait_with_a_time_and_the_check_then_finishes()
    {
        var world = Played(15);

        Assert.All(world.Tasks, t => Assert.Null(CheckAttempt(t).QueuedCheck));
        Assert.DoesNotContain(world.World.Nodes, n => n.WaitingFor is not null);

        var done = Played(60);
        Assert.All(done.Tasks, t => Assert.Equal(StepStatus.Passed, t.FindStep("check")!.Status));
    }

    [Fact]
    public void The_machine_reports_two_held_and_one_waiting_with_sizes_and_names()
    {
        var machine = Load("queue").Machine;

        Assert.False(machine.Idle);
        Assert.Equal(2, machine.Claims.Count);
        var waiter = Assert.Single(machine.Waiters);
        Assert.Equal(("Resumable export", 4096, 4), (waiter.Name, waiter.MemoryMb, waiter.Cpus));
        Assert.All(machine.Claims, c => Assert.NotNull(c.Name));
        Assert.Equal((8192, 8, 8192, 8), (machine.MemoryMb, machine.Processors, machine.UsedMemoryMb, machine.UsedProcessors));
        Assert.StartsWith("DEM-TK-", waiter.Reference, StringComparison.Ordinal);
    }

    [Fact]
    public void The_machine_changes_as_the_scene_plays()
    {
        var feed = new MockMachineFeed(Load("queue"));
        var world = Played(13);
        feed = new MockMachineFeed(world);

        // The first holder has finished; the waiter is still in line.
        Assert.Single(feed.Machine.Claims);
        Assert.Single(feed.Machine.Waiters);

        world.Advance(Clock.AddSeconds(15));
        Assert.Equal(2, feed.Machine.Claims.Count);
        Assert.Empty(feed.Machine.Waiters);

        world.Advance(Clock.AddSeconds(60));
        Assert.True(feed.Machine.Idle);
    }

    [Fact]
    public void The_feed_tells_listeners_when_the_world_changes()
    {
        var world = Load("queue");
        var feed = new MockMachineFeed(world);
        var raised = 0;
        feed.Changed += () => raised++;
        world.Advance(Clock);

        world.Advance(Clock.AddSeconds(13));

        Assert.True(raised > 0);
    }

    [Fact]
    public void An_idle_scene_reports_an_idle_machine_with_its_budget_all_free()
    {
        var world = Load("quiet-task");
        Services.AddSingleton<IMachineFeed>(new MockMachineFeed(world));
        JSInterop.Mode = JSRuntimeMode.Loose;

        var block = Render<MachineBlock>();

        Assert.True(world.Machine.Idle);
        Assert.Equal((8192, 8), (world.Machine.MemoryMb, world.Machine.Processors));
        Assert.All(block.FindAll(".meter .salon"), s => Assert.Equal("width: 0%", s.GetAttribute("style")));
    }

    [Theory]
    [InlineData("half-held", "width: 25%", 1)]
    [InlineData("fully-held", "width: 50%", 2)]
    [InlineData("queue", "width: 50%", 2)]
    public void A_scene_shows_salons_share_of_its_machine_and_still_does_after_a_while(string scene, string salon, int held)
    {
        var world = Load(scene);
        world.Advance(Clock);
        world.Advance(Clock.AddSeconds(8));
        Services.AddSingleton<IMachineFeed>(new MockMachineFeed(world));
        JSInterop.Mode = JSRuntimeMode.Loose;

        var block = Render<MachineBlock>();

        Assert.Equal(held, world.Machine.Claims.Count);
        Assert.Equal([salon, salon], block.FindAll(".meter .salon").Select(s => s.GetAttribute("style")));
        Assert.Equal(2, block.FindAll(".meter .other").Count);
    }

    [Fact]
    public void The_queue_scene_shows_the_block_with_the_waiter_in_line()
    {
        Services.AddSingleton<IMachineFeed>(new MockMachineFeed(Load("queue")));
        JSInterop.Mode = JSRuntimeMode.Loose;

        var block = Render<MachineBlock>();
        block.Find(".machine-toggle").Click();

        Assert.Equal(2, block.FindAll(".machine-claims li").Count);
        Assert.Single(block.FindAll(".machine-waiters li"));
        Assert.Contains("4096 MB, 4 processors", block.Find(".machine-waiters li").TextContent);
    }
}
