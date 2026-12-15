using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Layout;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>Who is talked to from a plan and from what sits beneath it, and what the page shows of its owner.</summary>
public class PlanOwnerTests : BunitContext
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly TaskView Task = Samples.Running() with { Repository = FakeFeed.Demo };
    private static readonly string PlanId = WorldView.PlanNodeId(FakeFeed.Demo, One);
    private static readonly string StepId = $"{PlanId}/a";
    private static readonly string TaskId = WorldView.TaskNodeId(FakeFeed.Demo, Task.TaskId);
    private static readonly string DeskId = WorldView.DeskNodeId(FakeFeed.Demo);

    private sealed class Feed : IWorldFeed
    {
        public event Action? Changed { add { } remove { } }

        public WorldView World { get; set; } = WorldView.Empty;
        public string? Notice => null;
        public Dictionary<string, Conversation> Conversations { get; } = [];
        public OwnerNoteView? Note { get; set; }

        public DeskDetail? Desk(string nodeId) => null;
        public BoardDetail? Board(string nodeId) => null;
        public OwnerNoteView? OwnerNote(string nodeId) => nodeId == PlanId ? Note : null;
        public Conversation? Conversation(string id) => Conversations.GetValueOrDefault(id);
    }

    private readonly Feed _feed = new();
    private readonly FakeCommands _commands = new();
    private readonly WorldSession _session = new();

    /// <summary>
    /// A plan with two tasks beneath its one step, so that the step is chosen for itself, in which the nodes named may
    /// be talked to.
    /// </summary>
    private static WorldView World(params string[] talkable)
    {
        var other = Task with { TaskId = $"{Task.TaskId}-again" };
        var plan = new PlanView
        {
            Address = One,
            Title = "The title",
            Runs = true,
            Steps = [new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Running, TaskIds = [Task.TaskId, other.TaskId] }],
        };
        var world = WorldView.Of([new(FakeFeed.Demo)], [Task, other], [new RepositoryPlan(FakeFeed.Demo, plan)]);
        return new WorldView(world.Nodes.Select(n => n with { MayBeTalkedTo = talkable.Contains(n.Id) }), world.Links);
    }

    private static string AgentId => World().Nodes.First(n => n.Kind == NodeKind.Agent && n.TaskId == Task.TaskId).Id;

    private string? Listens(WorldView world, string selected)
    {
        _session.Show(world);
        _session.Select(selected);
        Assert.Equal(selected, _session.Selected);
        return _session.Listener?.Id;
    }

    [Fact]
    public void A_plan_its_step_and_what_is_beneath_with_no_agent_of_its_own_are_talked_to_through_the_owner()
    {
        var world = World(PlanId, DeskId);

        Assert.All([PlanId, StepId, TaskId, AgentId], selected => Assert.Equal(PlanId, Listens(world, selected)));
    }

    [Fact]
    public void What_is_beneath_with_an_agent_of_its_own_goes_to_that_agent()
    {
        var agent = AgentId;
        var world = World(PlanId, DeskId, agent);

        Assert.Equal(agent, Listens(world, TaskId));
        Assert.Equal(agent, Listens(world, agent));
        Assert.Equal(PlanId, Listens(world, StepId));
        Assert.Equal(PlanId, Listens(world, PlanId));
    }

    [Fact]
    public void Beneath_a_plan_that_has_no_owner_the_desk_is_talked_to()
    {
        var world = World(DeskId);

        Assert.All([PlanId, StepId, TaskId], selected => Assert.Equal(DeskId, Listens(world, selected)));
    }

    private void Serve(WorldView world)
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _feed.World = world;
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        Services.AddSingleton<IWorldFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
        Services.AddSingleton(_session);
        _session.Show(world);
    }

    [Fact]
    public void The_bar_names_the_owner_shows_its_conversation_and_sends_to_the_plans_node()
    {
        Serve(World(PlanId, DeskId));
        _feed.Conversations[PlanId] = new Conversation(
        [
            new ConversationItem("m1", new WorldMessage("salon", "Step a is ready.", OneChat.At)),
        ]) { Unanswered = true };
        _session.Select(StepId);
        var cut = Render<CommandBar>();

        Assert.Contains("To Owner of TST-PL-1", cut.Find(".bar-to").TextContent);
        var panel = cut.Find(".bar-panel").TextContent;
        Assert.Contains("Step a is ready.", panel);
        Assert.Single(cut.FindAll(".bar-panel .unanswered[role=status]"));

        cut.Find("textarea.bar-input").Input("How does it stand?");
        cut.Find("form.bar").Submit();

        cut.WaitForAssertion(() => Assert.Equal([(PlanId, "How does it stand?")], _commands.Sent));
    }

    [Fact]
    public void A_turn_under_way_is_said_to_be_the_owners()
    {
        Serve(World(PlanId));
        _feed.Conversations[PlanId] = new Conversation([]) { Answering = true };
        _session.Select(PlanId);

        var cut = Render<CommandBar>();

        Assert.Contains("Owner of TST-PL-1 is answering", cut.Find(".bar-panel .answering").TextContent);
    }

    [Theory]
    [InlineData(false, "Message")]
    [InlineData(true, "Message Owner of TST-PL-1")]
    public void The_column_offers_to_message_the_owner(bool beneath, string label)
    {
        Serve(World(PlanId));
        _session.Select(beneath ? StepId : PlanId);

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));

        Assert.Equal(label, cut.Find("button.message").TextContent);
    }

    [Fact]
    public void Pressing_the_owner_leaves_the_column_on_its_conversation_with_a_box_to_write_in()
    {
        Serve(World(PlanId));
        _session.Converse(PlanId);

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));

        Assert.Equal("Message to Owner of TST-PL-1", cut.Find(".conversation textarea").GetAttribute("aria-label"));
        Assert.Empty(cut.FindAll(".step-marks"));
        Assert.Equal(PlanId, _session.Listener?.Id);
    }

    [Fact]
    public void Pressing_the_desk_leaves_the_column_on_its_conversation_with_a_box_to_write_in()
    {
        Serve(World(DeskId));
        _session.Converse(DeskId);

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));

        Assert.NotEmpty(cut.FindAll(".conversation textarea"));
        Assert.Empty(cut.FindAll(".desk-facts"));
        Assert.Equal(DeskId, _session.Listener?.Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_agent_that_cannot_be_talked_to_is_selected_with_no_box_to_write_in(bool desk)
    {
        Serve(World());
        _session.Converse(desk ? DeskId : PlanId);

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));

        Assert.False(_session.Conversing);
        Assert.Equal(desk ? DeskId : PlanId, _session.Selected);
        Assert.Empty(cut.FindAll("textarea"));
        Assert.NotEmpty(cut.FindAll(desk ? ".desk-facts" : ".step-marks"));
    }

    [Fact]
    public void Selecting_the_plan_in_any_other_way_leaves_its_detail_in_the_column()
    {
        Serve(World(PlanId));
        _session.Converse(PlanId);
        _session.Select(StepId);
        _session.Select(PlanId);

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));

        Assert.NotEmpty(cut.FindAll(".step-marks"));
        Assert.Empty(cut.FindAll(".conversation textarea"));
    }

    [Fact]
    public void The_plans_node_shows_the_note_left_for_the_owner_as_text()
    {
        Serve(World(PlanId));
        _feed.Note = new OwnerNoteView("Mind the <scheduler>.");
        _session.Select(PlanId);

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));

        Assert.Equal("Mind the <scheduler>.", cut.Find("details.owner-note-fold .owner-note-text").TextContent);
        Assert.Equal("Note for the owner", cut.Find("details.owner-note-fold > summary").TextContent);
        Assert.Empty(cut.FindAll(".owner-note input, .owner-note textarea, .owner-note button"));
        ColumnOrder.Holds(cut);
    }

    [Fact]
    public void A_note_that_cannot_be_read_says_why_and_no_note_shows_nothing()
    {
        Serve(World(PlanId));
        _session.Select(PlanId);
        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));
        Assert.Empty(cut.FindAll(".owner-note"));

        _feed.Note = new OwnerNoteView(null, "The note could not be read.");
        cut.Render();

        Assert.Equal("The note could not be read.", cut.Find(".owner-note [role=alert]").TextContent);
    }
}
