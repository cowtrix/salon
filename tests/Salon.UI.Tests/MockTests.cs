using System.Text;
using Salon.Core;
using Salon.Core.Tests;
using Salon.Mock;

namespace Salon.UI.Tests;

public class MockTests
{
    private static readonly DateTimeOffset Clock = new(2031, 3, 4, 5, 6, 7, TimeSpan.Zero);

    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static MockWorld Load(string name) => Scenes.Load(name) ?? throw new InvalidOperationException(name);

    /// <summary>Everything a page could read of a world, as text, so that two worlds can be held against each other.</summary>
    private static string Picture(MockWorld world)
    {
        var text = new StringBuilder();
        foreach (var repository in world.Repositories)
        {
            text.AppendLine($"{repository}");
        }

        foreach (var node in world.World.Nodes)
        {
            text.AppendLine($"{node}");
            text.AppendLine($"  {world.Desk(node.Id)} {Said(world.Board(node.Id)?.Messages)} {Said(world.Conversation(node.Id)?.Messages)}");
        }

        foreach (var link in world.World.Links)
        {
            text.AppendLine($"{link} {Said(world.Conversation(link.Id)?.Messages)}");
        }

        foreach (var task in world.Tasks)
        {
            text.AppendLine($"{task.Repository}/{task.TaskId} {task.Outcome} {task.Finished} {task.EventCount} {task.LastEventAt:o} {task.TokensUsed} {task.DrivenBy}");
            foreach (var attempt in task.Steps.SelectMany(s => s.Attempts))
            {
                text.AppendLine($"  {attempt.Number} {attempt.Succeeded} {attempt.Commit} {attempt.Result} {string.Join('|', attempt.Transcript.Select(t => t.Text))}");
            }
        }

        return text.ToString();

        static string Said(IReadOnlyList<WorldMessage>? messages) => messages is null ? "-" : string.Join('|', messages);
    }

    [Fact]
    public void The_made_up_world_does_no_io_and_reads_no_clock()
    {
        Assert.Empty(ForbiddenApiScanner.Scan(typeof(MockWorld).Assembly.Location));
    }

    [Fact]
    public void The_named_scenes_are_the_ones_the_plan_lists()
    {
        Assert.Equal(
            ["quiet-task", "review-loop", "swarm", "three-repositories", "concept", "sixty-finished", "thirty-live", "fifty-live"],
            Scenes.All.Select(s => s.Name));
        Assert.Null(Scenes.Load("no-such-scene"));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_scene_is_the_same_on_every_load(string name)
    {
        var first = Picture(Load(name));

        Assert.NotEmpty(Load(name).World.Nodes);
        Assert.Equal(first, Picture(Load(name)));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_scenes_tasks_are_folded_from_events_and_mapped_as_real_ones_are(string name)
    {
        var world = Load(name);
        var mapped = WorldView.Of(world.Repositories.Select(r => new WorldRepository(r.Key)), world.Tasks);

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
            Assert.Equal(node with { Address = shown.Address, MayBeTalkedTo = shown.MayBeTalkedTo }, shown);
        });
        Assert.All(mapped.Links, link => Assert.Contains(link, world.World.Links));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Every_task_and_desk_has_a_shortcode_and_every_part_of_a_task_an_address_beneath_its_tasks(string name)
    {
        var world = Load(name).World;

        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Task or NodeKind.Desk), node =>
            Assert.Matches("^[A-Z0-9]{3}-(TK|DK)-[0-9]{4}$", node.Address));
        Assert.Distinct(world.Nodes.Where(n => n.Address is not null).Select(n => n.Address));
        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Agent or NodeKind.Check or NodeKind.Gate or NodeKind.Attempt), node =>
        {
            var parent = world.Find(node.Parent!)!;
            Assert.StartsWith($"{parent.Address}/", node.Address);
        });
        Assert.All(world.Links, link => Assert.True(world.Find(link.From) is not null && world.Find(link.To) is not null));
        Assert.Distinct(world.Nodes.Select(n => n.Id));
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

    [Fact]
    public void The_scenes_hold_what_their_names_say()
    {
        var three = Load("three-repositories");
        Assert.Equal(3, three.Repositories.Count);
        Assert.Equal(12, three.Tasks.Count);
        Assert.Single(three.World.Nodes, n => n is { Kind: NodeKind.Task, WaitsOnHuman: true });
        Assert.Equal(3, three.World.Nodes.Count(n => n.Kind == NodeKind.Desk));

        var sixty = Load("sixty-finished").World.Nodes.Where(n => n.Kind == NodeKind.Task).ToList();
        Assert.Equal(60, sixty.Count(n => !n.Live));

        var thirty = Load("thirty-live");
        Assert.Single(thirty.Repositories);
        Assert.Equal(30, thirty.World.Nodes.Count(n => n is { Kind: NodeKind.Task, Live: true }));
        Assert.True(thirty.Tasks.Select(t => t.Steps.Count).Distinct().Count() >= 3);

        var fifty = Load("fifty-live").World;
        Assert.Equal(50, fifty.Nodes.Count(n => n is { Kind: NodeKind.Task, Live: true }));
        Assert.Equal(300, fifty.Nodes.Count(n => n.Kind == NodeKind.Agent));

        var swarm = Load("swarm").World;
        Assert.Equal(5, swarm.Links.Count(l => l.Kind == LinkKind.TalksTo));
        Assert.Equal(5, swarm.Nodes.Count(n => n is { Kind: NodeKind.Agent, State: NodeState.Running }));
        Assert.Single(swarm.Nodes, n => n.Kind == NodeKind.Board);

        var loop = Load("review-loop").World;
        Assert.Contains(loop.Links, l => l is { Kind: LinkKind.SendsBack, Count: 1, Limit: 3, State: LinkState.Live });

        var concept = Load("concept");
        var asking = Assert.Single(concept.World.Links, l => l.Kind == LinkKind.TalksTo);
        Assert.Equal(LinkState.Live, asking.State);
        Assert.Single(concept.Conversation(asking.Id)!.Messages);
        var notes = Assert.Single(concept.World.Nodes, n => n.Kind == NodeKind.Board);
        Assert.Equal(("demo/@board/notes", "demo"), (notes.Id, notes.Parent));
        Assert.Equal(notes.Repository, notes.Parent);
        Assert.Single(concept.Board(notes.Id)!.Messages);
        Assert.False(notes.MayBeTalkedTo);
    }

    [Fact]
    public void A_scene_that_shows_a_proposal_says_so()
    {
        Assert.All(Scenes.All, scene =>
        {
            var world = Load(scene.Name);
            Assert.Equal(world.World.Nodes.Any(n => n.Kind is NodeKind.Desk or NodeKind.Board), scene.Proposal);
            Assert.Contains("made-up world", world.Notice);
            Assert.Contains(scene.About, world.Notice);
            Assert.Equal(scene.Proposal, world.Notice.Contains("proposal"));
        });
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_scene_plays_from_the_callers_clock_and_the_same_readings_give_the_same_worlds(string name)
    {
        var one = Load(name);
        var other = Load(name);
        var still = Picture(one);
        var changes = 0;
        one.Changed += () => changes++;

        one.Advance(Clock);
        Assert.Equal(still, Picture(one));
        Assert.Equal(0, changes);

        double[] readings = [0.5, 1.75, 4, 4, 3, 9.25, 30, 61];
        other.Advance(Clock);
        foreach (var seconds in readings)
        {
            one.Advance(Clock.AddSeconds(seconds));
            other.Advance(Clock.AddSeconds(seconds));
            Assert.Equal(Picture(one), Picture(other));
        }

        Assert.NotEqual(still, Picture(one));
        Assert.True(changes > 0);

        var later = Load(name);
        later.Advance(Clock.AddYears(3));
        later.Advance(Clock.AddYears(3).AddSeconds(61));
        Assert.Equal(Picture(one), Picture(later));
    }

    [Fact]
    public void Changes_due_in_one_reading_are_made_in_the_order_of_their_times()
    {
        var world = Load("three-repositories");
        var desk = "demo/@desk";
        world.At(TimeSpan.FromSeconds(3), () => world.Say(desk, "Desk", "third"));
        world.At(TimeSpan.FromSeconds(1), () => world.Say(desk, "Desk", "first"));
        world.At(TimeSpan.FromSeconds(2), () => world.Say(desk, "Desk", "second"));
        world.Advance(Clock);

        world.Advance(Clock.AddSeconds(10));

        Assert.Equal(
            [("first", MockWorld.Start.AddSeconds(1)), ("second", MockWorld.Start.AddSeconds(2)), ("third", MockWorld.Start.AddSeconds(3))],
            world.Conversation(desk)!.Messages.Select(m => (m.Text, m.At)));
    }

    [Fact]
    public void The_scene_of_fifty_does_not_grow_without_end()
    {
        var world = Load("fifty-live");
        world.Advance(Clock);

        world.Advance(Clock.AddHours(2));

        Assert.Equal(50, world.Tasks.Count(t => !t.Finished));
        Assert.InRange(world.Tasks.Count(t => t.Finished), 30, 40);
    }

    [Fact]
    public void Time_that_goes_back_changes_nothing()
    {
        var world = Load("quiet-task");
        world.Advance(Clock);
        world.Advance(Clock.AddSeconds(5));
        var at = Picture(world);

        world.Advance(Clock.AddSeconds(2));
        world.Advance(Clock.AddSeconds(-50));

        Assert.Equal(at, Picture(world));
    }

    [Fact]
    public async Task A_quiet_task_plays_to_its_gate_and_stops_there()
    {
        var world = Load("quiet-task");
        Assert.Equal(TaskOutcome.Running, Assert.Single(world.Tasks).Outcome);

        world.Advance(Clock);
        world.Advance(Clock.AddMinutes(5));
        var task = Assert.Single(world.Tasks);

        Assert.Equal((TaskOutcome.AwaitingGate, false), (task.Outcome, task.Finished));
        Assert.True(task.LastEventAt > MockWorld.Start && task.LastEventAt < MockWorld.Start.AddMinutes(5));
        Assert.NotNull(await world.RecordAsync("demo", task.TaskId, ITaskFeed.Summary));
        Assert.Null(await world.RecordAsync("demo", task.TaskId, ITaskFeed.Outcome));
        Assert.Contains("diff --git", await world.ChangeAsync("demo", task.TaskId));
    }

    [Fact]
    public void In_the_concept_scene_the_desk_answers_and_the_link_is_done()
    {
        var world = Load("concept");
        var link = world.World.Links.Single(l => l.Kind == LinkKind.TalksTo).Id;
        world.Advance(Clock);

        world.Advance(Clock.AddSeconds(5));

        Assert.Equal(LinkState.Done, world.World.FindLink(link)!.State);
        Assert.Equal(2, world.Conversation(link)!.Messages.Count);
        Assert.Equal(NodeState.Waiting, world.World.Find("demo/@desk")!.State);
        Assert.Equal("Idle.", world.Desk("demo/@desk")!.Doing);
    }

    [Fact]
    public void In_the_scene_of_fifty_a_finished_task_is_replaced_so_fifty_stay_live()
    {
        var world = Load("fifty-live");
        world.Advance(Clock);

        world.Advance(Clock.AddMinutes(10));

        Assert.Equal(50, world.World.Nodes.Count(n => n is { Kind: NodeKind.Task, Live: true }));
        Assert.Contains(world.Tasks, t => t.Outcome == TaskOutcome.Approved);
        Assert.Distinct(world.Tasks.Select(t => (t.Repository, t.TaskId)));
    }

    [Fact]
    public async Task Starting_a_task_adds_a_made_up_one_that_plays_to_its_gate()
    {
        var world = Load("quiet-task");
        world.Advance(Clock);
        world.Advance(Clock.AddSeconds(1));
        var changes = 0;
        world.Changed += () => changes++;
        var before = world.Tasks;
        var nodes = world.World.Nodes;
        var links = world.World.Links;

        var outcome = await world.StartAsync("demo", "  Count the widgets\nand say how many  ", "light", 500);

        Assert.True(outcome.Done);
        Assert.Equal(1, changes);
        Assert.Equal(before, world.Tasks.Where(t => t.TaskId != outcome.TaskId));
        Assert.Equal(nodes, world.World.Nodes.Where(n => n.TaskId != outcome.TaskId));
        Assert.Equal(links, world.World.Links.Where(l => !l.From.Contains(outcome.TaskId!)));
        var started = world.Find("demo", outcome.TaskId!)!;
        Assert.Equal(("light", "Count the widgets\nand say how many", 500L, TaskOutcome.Running), (started.WorkflowId, started.Description, started.Budget, started.Outcome));
        Assert.Equal(MockWorld.Start.AddSeconds(1), started.StartedAt);
        Assert.Equal(2, world.Tasks.Count);
        Assert.Equal("DEM-TK-0002", world.World.Find($"demo/{outcome.TaskId}")!.Address);

        world.Advance(Clock.AddMinutes(2));
        Assert.Equal(TaskOutcome.AwaitingGate, world.Find("demo", outcome.TaskId!)!.Outcome);

        var again = await world.StartAsync("demo", "Another", "light", null);
        Assert.NotEqual(outcome.TaskId, again.TaskId);
    }

    [Theory]
    [InlineData("no-such", "Do it", "light", "No repository 'no-such' is listed.")]
    [InlineData("demo", "  ", "light", "Say what the task is.")]
    [InlineData("demo", "Do it", "swarm", "There is no workflow 'swarm'.")]
    public async Task A_start_that_cannot_be_made_is_refused_and_changes_nothing(string repository, string description, string workflow, string message)
    {
        var world = Load("quiet-task");
        var before = Picture(world);
        var changes = 0;
        world.Changed += () => changes++;

        var outcome = await world.StartAsync(repository, description, workflow, null);

        Assert.Equal((false, message), (outcome.Done, outcome.Message));
        Assert.Equal((before, 0), (Picture(world), changes));
    }

    [Fact]
    public void The_workflows_offered_are_the_three_a_task_may_start_with()
    {
        var world = Load("quiet-task");

        Assert.Equal(["direct", "light", "reviewed"], world.Workflows("demo"));
        Assert.Empty(world.Workflows("no-such"));
    }

    [Theory]
    [InlineData(true, TaskOutcome.Approved)]
    [InlineData(false, TaskOutcome.Rejected)]
    public async Task Deciding_a_gate_moves_the_task_on_and_nothing_else(bool approve, TaskOutcome expected)
    {
        var world = Load("three-repositories");
        var waiting = world.Tasks.Single(t => t.Outcome == TaskOutcome.AwaitingGate);
        var others = world.Tasks.Where(t => t != waiting).ToList();

        var outcome = await world.DecideAsync(waiting.Repository, waiting.TaskId, approve, "because");

        Assert.True(outcome.Done);
        var decided = world.Find(waiting.Repository, waiting.TaskId)!;
        Assert.Equal((expected, true), (decided.Outcome, decided.Finished));
        Assert.Equal("because", decided.Steps[^1].Attempts[^1].Decision!.Reason);
        Assert.False(world.World.Find($"{waiting.Repository}/{waiting.TaskId}")!.Live);
        Assert.Equal(others, world.Tasks.Where(t => t.TaskId != waiting.TaskId || t.Repository != waiting.Repository));

        var twice = await world.DecideAsync(waiting.Repository, waiting.TaskId, approve, "");
        Assert.Equal((false, $"Task '{waiting.TaskId}' is not waiting at a gate."), (twice.Done, twice.Message));
        Assert.False((await world.DecideAsync("demo", "no-such-task", true, "")).Done);
    }

    [Fact]
    public async Task A_message_is_kept_in_its_own_conversation_and_gets_a_reply()
    {
        var world = Load("three-repositories");
        world.Advance(Clock);
        var desk = "demo/@desk";
        var agent = world.World.Nodes.First(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id;
        Assert.Empty(world.Conversation(desk)!.Messages);
        var tasks = world.Tasks;

        var outcome = await world.SendAsync(desk, "  What is going on?  ");

        Assert.True(outcome.Done);
        var mine = Assert.Single(world.Conversation(desk)!.Messages);
        Assert.Equal(("you", "What is going on?", true, MockWorld.Start), (mine.From, mine.Text, mine.Mine, mine.At));
        Assert.Empty(world.Conversation(agent)!.Messages);
        Assert.Empty(world.Conversation("atlas/@desk")!.Messages);
        Assert.Equal(tasks, world.Tasks);

        world.Advance(Clock.AddSeconds(2));
        var reply = world.Conversation(desk)!.Messages[1];
        Assert.Equal(("Desk", false, MockWorld.Start.AddSeconds(2)), (reply.From, reply.Mine, reply.At));
        Assert.Equal(2, world.Conversation(desk)!.Messages.Count);

        Assert.True((await world.SendAsync(agent, "And you?")).Done);
        Assert.Single(world.Conversation(agent)!.Messages);
        Assert.Equal(2, world.Conversation(desk)!.Messages.Count);
    }

    [Fact]
    public async Task A_message_to_something_that_may_not_be_talked_to_is_refused()
    {
        var world = Load("three-repositories");
        var before = Picture(world);
        string[] silent =
        [
            world.World.Nodes.First(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: false }).Id,
            world.World.Nodes.First(n => n.Kind == NodeKind.Gate).Id,
            world.World.Nodes.First(n => n.Kind == NodeKind.Task).Id,
            "demo",
            "demo/no-such",
        ];

        foreach (var id in silent)
        {
            var outcome = await world.SendAsync(id, "Hello");
            Assert.Equal((false, "That cannot be talked to."), (outcome.Done, outcome.Message));
            Assert.Null(world.Conversation(id));
        }

        Assert.False((await world.SendAsync("demo/@desk", "   ")).Done);
        Assert.Equal(before, Picture(world));
    }

    [Fact]
    public async Task The_folders_are_made_up_and_a_repository_among_them_can_be_added_and_removed()
    {
        var world = Load("quiet-task");

        var home = await world.ListAsync(null);
        Assert.Equal(("/home/you", "/home", null), (home.Path, home.Parent, home.Problem));
        Assert.Equal(["documents", "projects"], home.Folders.Select(f => f.Name));

        var projects = await world.ListAsync("/home/you/projects/");
        Assert.Equal(
            [("demo", true, true), ("orchard", true, false), ("scratch", false, false)],
            projects.Folders.Select(f => (f.Name, f.Repository, f.Listed)));
        Assert.Null((await world.ListAsync("")).Parent);
        Assert.Equal("There is no folder '/nowhere'.", (await world.ListAsync("/nowhere")).Problem);

        Assert.False((await world.AddRepositoryAsync("/home/you/projects/scratch")).Done);
        Assert.False((await world.AddRepositoryAsync("/home/you/projects/demo/src")).Done);
        Assert.False((await world.AddRepositoryAsync("/home/you/projects/orchard/no-such")).Done);
        Assert.Single(world.Repositories);

        Assert.True((await world.AddRepositoryAsync("/home/you/projects/orchard")).Done);
        Assert.Equal(["demo", "orchard"], world.Repositories.Select(r => r.Key));
        Assert.NotNull(world.World.Find("orchard"));
        Assert.True((await world.ListAsync("/home/you/projects/orchard")).Listed);

        Assert.True((await world.RemoveRepositoryAsync("demo")).Done);
        Assert.False((await world.RemoveRepositoryAsync("demo")).Done);
        Assert.Equal(["orchard"], world.Repositories.Select(r => r.Key));
        Assert.Empty(world.Tasks);
        Assert.Null(world.World.Find("demo"));
    }
}
