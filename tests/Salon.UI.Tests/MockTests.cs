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

<<<<<<< 051ad6bbc45edf493c11793fe6ec4ebd9e4d4e09
=======
    [Fact]
    public void The_named_scenes_are_the_ones_the_plan_lists()
    {
        Assert.Equal(
            ["quiet-task", "queue", "half-held", "fully-held", "review-loop", "loops", "swarm", "three-repositories", "concept", "questions", "sixty-finished", "thirty-live", "fifty-live", "failing-checks", "plans", "plan-waits-on-you", "merge-held", "kept-reply", "answer-not-in-plan", "friction", "rights", "provider-limit", "waiting-check", "plan-tree", "long-text", "held-by-gate", "waiting-inside"],
            Scenes.All.Select(s => s.Name));
        Assert.Null(Scenes.Load("no-such-scene"));
    }

    [Fact]
    public void The_workflow_of_the_loops_scene_passes_the_validator_and_every_one_of_its_loops_has_sent_work_back()
    {
        var workflow = MockWorkflows.Loops;
        var world = Load("loops");

        Assert.Empty(Validator.Validate(workflow));
        Assert.Equal(8, workflow.Steps.Count);

        // Each loop as the places of the step it goes back to and the step it starts at.
        int Place(string id) => workflow.Steps.Select(s => s.Id).ToList().IndexOf(id);
        var loops = workflow.Loops.Select(l => (To: Place(l.BackTo), From: Place(l.From))).ToList();
        Assert.Equal(5, loops.Count);
        Assert.Contains(loops, a => loops.Any(b => a.To > b.To && a.From < b.From));
        Assert.Contains(loops, a => loops.Any(b => a.To < b.To && b.To < a.From && a.From < b.From));
        Assert.Equal(StepKind.HumanGate, workflow.Steps[^1].Kind);
        Assert.Contains((0, workflow.Steps.Count - 2), loops);

        var task = world.World.Nodes.Single(n => n.Kind == NodeKind.Task).Id;
        Assert.Equal(
            workflow.Loops.Select(l => ($"{task}/{l.From}", $"{task}/{l.BackTo}")).Order(),
            world.World.Links.Where(l => l.Kind == LinkKind.SendsBack).Select(l => (l.From, l.To)).Order());
        Assert.Equal(4, world.World.Links.Count(l => l.Kind == LinkKind.Reviews));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void No_scene_has_a_padded_address_in_its_text_at_the_start_or_after_it_has_run(string name)
    {
        var world = Load(name);
        var pattern = new System.Text.RegularExpressions.Regex("[A-Z0-9]{3}-[A-Z]{2}-0[0-9]");

        Assert.DoesNotMatch(pattern, Picture(world));
        world.Advance(Clock);
        world.Advance(Clock.AddHours(6));
        Assert.DoesNotMatch(pattern, Picture(world));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_scene_is_the_same_on_every_load(string name)
    {
        var first = Picture(Load(name));

        Assert.NotEmpty(Load(name).World.Nodes);
        Assert.Equal(first, Picture(Load(name)));
    }

>>>>>>> 48f0b3cbe9c6ad4dfd1429ef3eb4ffd7e220bcdc
    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_scenes_tasks_are_folded_from_events_and_mapped_as_real_ones_are(string name)
    {
        var world = Load(name);
        var mapped = WorldView.Of(world.Repositories.Select(r => new WorldRepository(r.Key)), world.Tasks, world.Plans);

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
            Assert.Equal(node with { Address = shown.Address, MayBeTalkedTo = shown.MayBeTalkedTo, WaitsOnHuman = shown.WaitsOnHuman, State = node.Kind == NodeKind.Desk ? shown.State : node.State, Marks = shown.Marks, Escalations = shown.Escalations, Parts = shown.Parts }, shown);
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
