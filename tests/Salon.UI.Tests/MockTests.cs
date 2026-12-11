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
            text.AppendLine($"  {world.Desk(node.Id)} {Said(world.Board(node.Id)?.Messages)} {Items(world.Conversation(node.Id))}");
        }

        foreach (var link in world.World.Links)
        {
            text.AppendLine($"{link} {Items(world.Conversation(link.Id))}");
        }

        foreach (var task in world.Tasks)
        {
            text.AppendLine($"{task.Repository}/{task.TaskId} {task.Outcome} {task.Finished} {task.EventCount} {task.LastEventAt:o} {task.WeightedTokens} {task.DrivenBy}");
            foreach (var attempt in task.Steps.SelectMany(s => s.Attempts))
            {
                text.AppendLine($"  {attempt.Number} {attempt.Succeeded} {attempt.Commit} {attempt.Result} {string.Join('|', attempt.Transcript.Select(t => t.Text))}");
            }
        }

        return text.ToString();

        static string Said(IReadOnlyList<WorldMessage>? messages) => messages is null ? "-" : string.Join('|', messages);

        static string Items(Conversation? conversation) => conversation is null
            ? "-"
            : string.Join('|', conversation.Items.Select(i => $"{i.Id}={(i.Message is { } m ? m.ToString() : Described(i.Widget!))}"));

        static string Described(Widget widget) => widget switch
        {
            AskWidget a => $"{a.Tool}/{a.From}/{a.At:o}/{a.State}/{a.Question}/{a.Background}/{a.Blocks}/[{string.Join('|', a.Replies)}]",
            ChooseWidget c => $"{c.Tool}/{c.From}/{c.At:o}/{c.State}/{c.Fork}/[{string.Join('|', c.Options)}]/{c.Elevated}/{c.Why}/{c.Stake}/{c.ProceedsMeanwhile}/{c.Taken}/{c.TakenBy}",
            OtherWidget o => $"{o.Tool}/{o.From}/{o.At:o}/[{string.Join('|', o.Arguments)}]",
            _ => widget.ToString()!,
        };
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

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Every_task_and_desk_of_the_scenes_making_has_a_shortcode_and_every_part_of_a_task_an_address_beneath_its_tasks(string name)
    {
        var world = Load(name).World;

        Assert.All(world.Nodes.Where(n => n.Kind is NodeKind.Task or NodeKind.Desk && n.Address is not null), node =>
            Assert.Matches("^[A-Z0-9]{3}-(TK|DK)-[1-9][0-9]*$", node.Address));
        Assert.All(world.Nodes.Where(n => n is { Kind: NodeKind.Desk, Address: null }), desk => Assert.False(desk.MayBeTalkedTo));
        Assert.All(world.Nodes.Where(n => n.Kind == NodeKind.Task), task => Assert.NotNull(task.Address));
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
    public void The_plan_tree_scene_holds_a_shared_pair_a_skipped_row_steps_of_one_task_and_of_none_and_a_gate()
    {
        var plan = Load("plan-tree").Plans[0].Plan;
        var steps = plan.Steps.ToDictionary(s => s.Letter);

        // A step's row: one below the lowest of what it comes after.
        int Depth(string letter) => steps[letter].After.Select(before => Depth(before) + 1).DefaultIfEmpty(0).Max();

        Assert.True(plan is { Runs: true, Unapproved: false, Finished: false });
        Assert.Equal(["a", "b"], steps["c"].After);
        Assert.Equal(["a", "b"], steps["d"].After);
        Assert.Contains(plan.Steps, step => step.After.Any(before => Depth(step.Letter) - Depth(before) >= 2));
        Assert.Contains(plan.Steps, step => step.TaskIds.Count == 1);
        Assert.Contains(plan.Steps, step => step.TaskIds.Count == 0);
        Assert.Contains(plan.Steps, step => step.Gate);
    }

    [Fact]
    public void The_long_text_scene_holds_a_long_description_role_result_and_escalation_in_markdown()
    {
        var world = Load("long-text");
        var task = Assert.Single(world.Tasks);
        var implement = task.Steps.Single(s => s.Step.Id == "implement");
        var escalation = Assert.Single(world.World.Nodes.SelectMany(n => n.Escalations));

        Assert.Empty(escalation.Passes);
        string[] texts = [task.Description, implement.Step.Role, Assert.Single(implement.Attempts).Result!, escalation.Text];
        Assert.All(texts, text =>
        {
            Assert.True(text.Split("\n\n").Length >= 5);
            Assert.Matches("(?m)^#{1,3} ", text);
            Assert.Matches(@"(?m)^(-|1\.) ", text);
            Assert.Matches(@"\*[^*\n]+\*", text);
            Assert.Contains('`', text);
            Assert.DoesNotContain('\r', text);
        });
        Assert.Contains(texts, text => text.Contains("<script>"));
    }

    [Fact]
    public void A_scene_that_shows_a_proposal_says_so()
    {
        Assert.All(Scenes.All, scene =>
        {
            var world = Load(scene.Name);
            Assert.Equal(world.World.Nodes.Any(n => n.Kind == NodeKind.Board || n is { Kind: NodeKind.Desk, Address: not null }), scene.Proposal);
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
    public void The_mock_and_test_feeds_give_no_plans()
    {
        Assert.Empty(((ITaskFeed)Load("quiet-task")).Plans);
        Assert.Empty(((ITaskFeed)new FakeFeed()).Plans);
        Assert.Empty(((ITaskFeed)new ArchiveFeed()).Plans);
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
        Assert.Equal("DEM-TK-2", world.World.Find($"demo/{outcome.TaskId}")!.Address);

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

    private static string TalkingAgent(MockWorld world) => world.World.Nodes.Single(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id;

    private static IReadOnlyList<ConversationItem> Items(MockWorld world, string id) => world.Conversation(id)!.Items;

    private static T WidgetOf<T>(MockWorld world, string id, string item) where T : Widget =>
        Assert.IsType<T>(Items(world, id).Single(i => i.Id == item).Widget);

    private static WorldNode Node(MockWorld world, string id) => world.World.Find(id)!;

    [Fact]
    public void The_questions_scene_holds_threads_and_choices_in_the_conversations_of_an_agent_and_the_desk()
    {
        var world = Load("questions");
        var agent = TalkingAgent(world);

        Assert.Equal(["m1", "w2", "w3", "w4"], Items(world, agent).Select(i => i.Id));
        Assert.Equal("implement", Items(world, agent)[0].Message!.From);
        var open = WidgetOf<AskWidget>(world, agent, "w2");
        Assert.Equal((AskState.Open, "implement", "the importer's error path", Widgets.Ask), (open.State, open.From, open.Blocks, open.Tool));
        Assert.Contains("skip it or stop", open.Question);
        Assert.NotEmpty(open.Background);
        Assert.Empty(open.Replies);
        var answered = WidgetOf<AskWidget>(world, agent, "w3");
        Assert.Equal(AskState.Answered, answered.State);
        Assert.Equal([("you", true), ("implement", false)], answered.Replies.Select(r => (r.From, r.Mine)));
        var choices = WidgetOf<ChooseWidget>(world, agent, "w4");
        Assert.Equal((ChooseState.Open, "row-per-try", "", true, null, null), (choices.State, choices.Elevated, choices.Stake, choices.ProceedsMeanwhile, choices.Taken, choices.TakenBy));
        Assert.Equal(["one-row", "row-per-try", "event-log"], choices.Options.Select(o => o.Id));
        Assert.NotEmpty(choices.Why);
        Assert.All(choices.Options, o => Assert.All([o.Label, o.LeadsTo, o.CostToUndo], text => Assert.NotEmpty(text)));

        var desk = "demo/@desk";
        Assert.Equal(["m1", "m2", "w3", "w4", "w5"], Items(world, desk).Select(i => i.Id));
        Assert.Equal([("you", true), ("Desk", false)], Items(world, desk).Take(2).Select(i => (i.Message!.From, i.Message.Mine)));
        Assert.All(["w3", "w4"], id =>
        {
            var made = WidgetOf<ChooseWidget>(world, desk, id);
            Assert.Equal((ChooseState.Chosen, "you", false), (made.State, made.TakenBy, made.Open));
            Assert.Contains(made.Options, o => o.Id == made.Taken);
            Assert.NotEmpty(made.Stake);
        });
        var other = WidgetOf<OtherWidget>(world, desk, "w5");
        Assert.Equal(("estimate", false, 2), (other.Tool, other.Open, other.Arguments.Count));
        Assert.Equal(["w2", "w4"], world.Conversation(agent)!.OpenWidgets.Select(i => i.Id));
        Assert.Empty(world.Conversation(desk)!.OpenWidgets);
    }

    [Fact]
    public void In_the_questions_scene_a_new_thread_arrives_at_four_seconds()
    {
        var world = Load("questions");
        var agent = TalkingAgent(world);
        world.Advance(Clock);
        world.Advance(Clock.AddSeconds(3.9));
        var changes = 0;
        world.Changed += () => changes++;
        Assert.Equal(4, Items(world, agent).Count);

        world.Advance(Clock.AddSeconds(4));

        Assert.True(changes > 0);
        Assert.Equal(5, Items(world, agent).Count);
        var arrived = WidgetOf<AskWidget>(world, agent, "w5");
        Assert.Equal((AskState.Open, "implement", MockWorld.Start.AddSeconds(4)), (arrived.State, arrived.From, arrived.At));
        Assert.Equal(["w2", "w4", "w5"], world.Conversation(agent)!.OpenWidgets.Select(i => i.Id));
    }

    [Fact]
    public async Task Words_in_an_open_thread_are_kept_in_it_and_the_agent_answers_two_seconds_later()
    {
        var world = Load("questions");
        var agent = TalkingAgent(world);
        world.Advance(Clock);
        var changes = 0;
        world.Changed += () => changes++;
        var messages = world.Conversation(agent)!.Messages;

        var outcome = await world.AnswerAsync(agent, "w2", null, "  Skip it and log it  ");

        Assert.True(outcome.Done);
        Assert.Equal(1, changes);
        var thread = WidgetOf<AskWidget>(world, agent, "w2");
        Assert.Equal(AskState.Open, thread.State);
        var mine = Assert.Single(thread.Replies);
        Assert.Equal(("you", "Skip it and log it", true, MockWorld.Start), (mine.From, mine.Text, mine.Mine, mine.At));
        Assert.Equal(messages, world.Conversation(agent)!.Messages);

        world.Advance(Clock.AddSeconds(1.9));
        thread = WidgetOf<AskWidget>(world, agent, "w2");
        Assert.Equal((AskState.Open, 1), (thread.State, thread.Replies.Count));

        world.Advance(Clock.AddSeconds(2));
        thread = WidgetOf<AskWidget>(world, agent, "w2");
        Assert.Equal(AskState.Answered, thread.State);
        Assert.Equal(2, thread.Replies.Count);
        Assert.Equal(("implement", "Thanks, that settles it. This agent is made up.", false, MockWorld.Start.AddSeconds(2)), (thread.Replies[1].From, thread.Replies[1].Text, thread.Replies[1].Mine, thread.Replies[1].At));
        Assert.True(changes > 1);
        Assert.False((await world.AnswerAsync(agent, "w2", null, "More")).Done);
    }

    [Fact]
    public async Task A_thread_replied_to_twice_before_the_agent_answers_gets_one_answer_and_then_refuses_more()
    {
        var world = Load("questions");
        var agent = TalkingAgent(world);
        world.Advance(Clock);
        Assert.True((await world.AnswerAsync(agent, "w2", null, "First")).Done);
        world.Advance(Clock.AddSeconds(1));
        Assert.True((await world.AnswerAsync(agent, "w2", null, "Second")).Done);

        world.Advance(Clock.AddSeconds(3));

        var thread = WidgetOf<AskWidget>(world, agent, "w2");
        Assert.Equal(AskState.Answered, thread.State);
        Assert.Equal(["you", "you", "implement"], thread.Replies.Select(r => r.From));
        Assert.Single(thread.Replies, r => r.From == "implement");
        var before = Picture(world);
        var changes = 0;
        world.Changed += () => changes++;

        var late = await world.AnswerAsync(agent, "w2", null, "Too late");

        Assert.False(late.Done);
        Assert.Equal((before, 0), (Picture(world), changes));
    }

    [Fact]
    public async Task Taking_an_option_marks_the_choices_chosen_by_you_and_nothing_else_changes()
    {
        var world = Load("questions");
        var agent = TalkingAgent(world);
        world.Advance(Clock);
        var changes = 0;
        world.Changed += () => changes++;
        var others = Items(world, agent).Where(i => i.Id != "w4").ToList();

        var outcome = await world.AnswerAsync(agent, "w4", "event-log", null);

        Assert.True(outcome.Done);
        Assert.Equal(1, changes);
        var choices = WidgetOf<ChooseWidget>(world, agent, "w4");
        Assert.Equal((ChooseState.Chosen, "event-log", "you", false), (choices.State, choices.Taken, choices.TakenBy, choices.Open));
        Assert.Equal(others, Items(world, agent).Where(i => i.Id != "w4"));
        Assert.Equal(["w2"], world.Conversation(agent)!.OpenWidgets.Select(i => i.Id));
    }

    [Fact]
    public async Task Words_in_place_of_an_option_answer_the_choices_with_a_reply_in_their_thread()
    {
        var world = Load("questions");
        var agent = TalkingAgent(world);
        world.Advance(Clock);
        world.Ask(agent, "implement", "Something after the choices?", "", "");
        var before = WidgetOf<ChooseWidget>(world, agent, "w4");
        var ids = Items(world, agent).Select(i => i.Id).ToList();
        var changes = 0;
        world.Changed += () => changes++;

        var outcome = await world.AnswerAsync(agent, "w4", null, "None of these: keep both tables.");

        Assert.True(outcome.Done);
        Assert.Equal(1, changes);
        Assert.Equal(ids, Items(world, agent).Select(i => i.Id));
        var choices = WidgetOf<ChooseWidget>(world, agent, "w4");
        Assert.Equal((before.From, before.At, before.Fork, ChooseState.Answered, (string?)null), (choices.From, choices.At, choices.Fork, choices.State, choices.Taken));
        Assert.False(choices.Open);
        var mine = Assert.Single(choices.Replies);
        Assert.Equal(("you", "None of these: keep both tables.", true), (mine.From, mine.Text, mine.Mine));

        world.Advance(Clock.AddSeconds(2));
        Assert.Equal(2, WidgetOf<ChooseWidget>(world, agent, "w4").Replies.Count);
    }

    [Fact]
    public async Task An_answer_that_cannot_be_taken_is_refused_changes_nothing_and_raises_nothing()
    {
        var world = Load("questions");
        var twin = Load("questions");
        var agent = TalkingAgent(world);
        var task = world.World.Nodes.First(n => n.Kind == NodeKind.Task).Id;
        var gate = world.World.Nodes.First(n => n.Kind == NodeKind.Gate).Id;
        world.Advance(Clock);
        twin.Advance(Clock);
        var changes = 0;
        world.Changed += () => changes++;
        (string Node, string Item, string? Option, string? Text)[] refused =
        [
            (task, "w2", null, "Hello"),
            (gate, "w2", null, "Hello"),
            ("demo", "w2", null, "Hello"),
            ("demo/no-such", "w2", null, "Hello"),
            (agent, "w99", null, "Hello"),
            (agent, "m1", null, "Hello"),
            (agent, "w3", null, "Hello"),
            ("demo/@desk", "w3", "docs", null),
            ("demo/@desk", "w5", null, "Hello"),
            (agent, "w2", "one-row", null),
            (agent, "w4", "no-such-option", null),
            (agent, "w4", null, null),
            (agent, "w4", null, "   "),
            (agent, "w2", null, null),
            (agent, "w4", "one-row", "and also words"),
        ];

        foreach (var (node, item, option, text) in refused)
        {
            var outcome = await world.AnswerAsync(node, item, option, text);
            Assert.False(outcome.Done, $"{node} {item} {option} {text}");
            Assert.NotEmpty(outcome.Message);
        }

        Assert.Equal(0, changes);
        Assert.Equal(Picture(twin), Picture(world));
        world.Advance(Clock.AddSeconds(30));
        twin.Advance(Clock.AddSeconds(30));
        Assert.Equal(Picture(twin), Picture(world));
    }

    [Fact]
    public async Task A_widget_held_by_something_that_may_not_be_talked_to_is_not_answered_and_makes_nothing_wait()
    {
        var world = Load("questions");
        var gate = world.World.Nodes.First(n => n.Kind == NodeKind.Gate).Id;
        var item = world.Ask(gate, "someone", "Why?", "", "");
        world.Show();
        var before = Picture(world);
        var changes = 0;
        world.Changed += () => changes++;

        var outcome = await world.AnswerAsync(gate, item, null, "Because.");

        Assert.False(outcome.Done);
        Assert.Equal((0, before), (changes, Picture(world)));
        Assert.False(Node(world, gate).WaitsOnHuman);
    }

    [Fact]
    public async Task A_node_with_an_open_widget_waits_on_you_and_so_does_the_task_of_an_agent()
    {
        var world = Load("questions");
        var agent = TalkingAgent(world);
        var task = Node(world, agent).Parent!;
        var mapped = WorldView.Of(world.Repositories.Select(r => new WorldRepository(r.Key)), world.Tasks);

        Assert.True(Node(world, agent).WaitsOnHuman);
        Assert.True(Node(world, task).WaitsOnHuman);
        Assert.Equal(mapped.Find(agent)!.State, Node(world, agent).State);
        Assert.Equal(mapped.Find(task)!.State, Node(world, task).State);
        Assert.False(Node(world, "demo/@desk").WaitsOnHuman);
        Assert.All(world.World.Nodes.Where(n => n.Id != agent && n.Id != task), n => Assert.Equal(mapped.Find(n.Id)?.WaitsOnHuman ?? false, n.WaitsOnHuman));
        Assert.Equal(1, world.World.Children("demo").Count(n => n.WaitsOnHuman));

        await world.AnswerAsync(agent, "w4", "one-row", null);
        Assert.True(Node(world, agent).WaitsOnHuman);
        await world.AnswerAsync(agent, "w2", null, "Skip it.");
        Assert.True(Node(world, agent).WaitsOnHuman);

        world.Advance(Clock);
        world.Advance(Clock.AddSeconds(2));
        Assert.Empty(world.Conversation(agent)!.OpenWidgets);
        Assert.False(Node(world, agent).WaitsOnHuman);
        Assert.False(Node(world, task).WaitsOnHuman);
        Assert.Equal(0, world.World.Children("demo").Count(n => n.WaitsOnHuman));
    }

    [Fact]
    public async Task The_desk_waits_on_you_while_it_has_an_open_widget_and_stops_when_it_is_answered()
    {
        var world = Load("questions");
        var desk = "demo/@desk";
        var fork = world.Offer(desk, "Desk", "Which?", [new("a", "A", "to a", "free"), new("b", "B", "to b", "free")], null, "", "", proceedsMeanwhile: false);
        world.Show();
        Assert.True(Node(world, desk).WaitsOnHuman);
        Assert.Equal(NodeState.Waiting, Node(world, desk).State);
        Assert.Equal(2, world.World.Children("demo").Count(n => n.WaitsOnHuman));

        Assert.True((await world.AnswerAsync(desk, fork, "b", null)).Done);

        Assert.False(Node(world, desk).WaitsOnHuman);
        Assert.Equal(1, world.World.Children("demo").Count(n => n.WaitsOnHuman));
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
