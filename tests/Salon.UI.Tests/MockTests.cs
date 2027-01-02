using Salon.Core;
using Salon.Core.Tests;
using Salon.Mock;

namespace Salon.UI.Tests;

public class MockTests
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static MockWorld Load(string name) => Scenes.Load(name) ?? throw new InvalidOperationException(name);

    [Fact]
    public void The_made_up_world_does_no_io_and_reads_no_clock()
    {
        Assert.Empty(ForbiddenApiScanner.Scan(typeof(MockWorld).Assembly.Location));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_scenes_tasks_are_folded_from_events_and_mapped_as_real_ones_are(string name)
    {
        var world = Load(name);
        var mapped = WorldView.Of(world.Repositories.Select(r => r.World), world.Tasks, world.Plans);

        Assert.NotEmpty(world.Tasks);
        Assert.All(world.Tasks, task =>
        {
            Assert.True(task.EventCount > 0);
            Assert.Null(task.Problem);
            Assert.Same(task, world.Find(task.Repository, task.TaskId));
        });
        Assert.All(mapped.Nodes, node =>
        {
            var shown = world.World.Find(node.Id);
            Assert.NotNull(shown);
            Assert.True(shown.WaitsOnHuman || !node.WaitsOnHuman);
            Assert.Equal(node.Marks, shown.Marks);
            Assert.Equal(node.Escalations, shown.Escalations);
            // A step with a marked part has a list of parts of its own at each mapping.
            Assert.Equal(node.Parts, shown.Parts);
            Assert.Equal(node.StepsOver, shown.StepsOver);
            // A Desk, and a quiet plan whose owner has a question, read as waiting on the person.
            var asks = node.Kind == NodeKind.Desk || (node is { Kind: NodeKind.Plan, State: NodeState.Quiet } && shown.WaitsOnHuman);
            Assert.Equal(node with { Address = shown.Address, MayBeTalkedTo = shown.MayBeTalkedTo, WaitsOnHuman = shown.WaitsOnHuman, State = asks ? shown.State : node.State, Marks = shown.Marks, Escalations = shown.Escalations, Parts = shown.Parts, StepsOver = shown.StepsOver }, shown);
        });
        Assert.All(mapped.Links, link => Assert.Contains(link, world.World.Links));
    }

    [Fact]
    public void Every_kind_of_node_and_link_and_every_state_is_in_some_scene()
    {
        var worlds = Scenes.All.Select(s => Load(s.Name).World).ToList();
        var nodes = worlds.SelectMany(w => w.Nodes).ToList();
        var links = worlds.SelectMany(w => w.Links).ToList();

        Assert.Equal(Enum.GetValues<NodeKind>(), nodes.Select(n => n.Kind).Distinct().Order());
        Assert.Equal(Enum.GetValues<NodeState>(), nodes.Select(n => n.State).Distinct().Order());
        Assert.Equal(Enum.GetValues<LinkKind>(), links.Select(l => l.Kind).Distinct().Order());
        Assert.Equal(Enum.GetValues<LinkState>(), links.Select(l => l.State).Distinct().Order());
        Assert.Contains(nodes, n => n.Stalled);
        Assert.Contains(nodes, n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true });
        Assert.Contains(nodes, n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: false });
    }

    // AGENTS.md "Looking at the page" tells an agent to give `look` these views.
    [Theory]
    [InlineData("plans")]
    [InlineData("quiet-task")]
    [InlineData("questions")]
    [InlineData("failing-checks")]
    public void A_scene_the_look_tool_is_told_to_show_exists(string name) => Assert.NotNull(Scenes.Load(name));
}
