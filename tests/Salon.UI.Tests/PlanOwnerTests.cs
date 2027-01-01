using Bunit;
using Microsoft.AspNetCore.Components;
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

    /// <summary>A plan with two tasks beneath its one step, so that the step is chosen for itself.</summary>
    private static RepositoryPlan Plan => new(FakeFeed.Demo, new PlanView
    {
        Address = One,
        Title = "The title",
        Runs = true,
        Steps = [new PlanStepView { Letter = "a", Text = "One.", State = PlanStepState.Running, TaskIds = [Task.TaskId, $"{Task.TaskId}-again"] }],
    });

    /// <summary>The world of <see cref="Plan"/> and its tasks, in which the nodes named may be talked to.</summary>
    private static WorldView World(params string[] talkable)
    {
        var other = Task with { TaskId = $"{Task.TaskId}-again" };
        var world = WorldView.Of([new(FakeFeed.Demo), new("other")], [Task, other], [Plan]);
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
        Services.AddSingleton<ITaskFeed>(new FakeFeed { Plans = [Plan] });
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

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Pressing_the_owner_or_the_desk_keeps_its_detail_in_the_column_and_points_the_bar_at_it_and_opens_it(bool desk)
    {
        var id = desk ? DeskId : PlanId;
        Serve(World(id));
        var asked = 0;
        _session.TalkAsked += () => asked++;

        _session.SelectToTalk(id);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, _session));
        var bar = Render<CommandBar>();
        Assert.Equal(id, _session.Listener?.Id);
        Assert.Equal(1, asked);
        Assert.Empty(column.FindAll(".conversation textarea"));
        Assert.NotEmpty(column.FindAll(desk ? ".doing" : ".plan-steps"));
        Assert.StartsWith(desk ? "A message to Desk" : "A message to Owner of TST-PL-1", bar.Find(".bar-panel textarea.bar-input").GetAttribute("aria-label"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_agent_that_cannot_be_talked_to_is_only_selected_by_a_press(bool desk)
    {
        Serve(World());
        var asked = 0;
        _session.TalkAsked += () => asked++;
        _session.SelectToTalk(desk ? DeskId : PlanId);

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));

        Assert.Equal(0, asked);
        Assert.Equal(desk ? DeskId : PlanId, _session.Selected);
        // A phone keeps the plane: nothing here waits to be read in the column.
        Assert.False(_session.ColumnOpen);
        Assert.Empty(cut.FindAll("textarea"));
        Assert.NotEmpty(cut.FindAll(desk ? ".doing" : ".plan-steps"));
    }

    private void Phone(params string[] talkable)
    {
        Serve(World(talkable));
        _session.SetNarrow(true);
    }

    [Fact]
    public void On_a_phone_a_press_on_an_agent_points_the_bar_at_it_and_leaves_the_selection_and_the_column()
    {
        Phone(PlanId, DeskId);
        _session.Select(StepId);
        _session.CloseColumn();
        var asked = 0;
        _session.TalkAsked += () => asked++;

        _session.SelectToTalk(DeskId);

        Assert.Equal((StepId, false, DeskId, 1), (_session.Selected, _session.ColumnOpen, _session.Listener?.Id, asked));
    }

    [Fact]
    public async Task The_bar_pointed_on_a_phone_sends_to_the_agent_it_names_and_turns_back_to_the_selections_own()
    {
        Serve(World(PlanId, DeskId));
        _session.Select(StepId);
        var cut = Render<CommandBar>();
        await cut.InvokeAsync(() => cut.Instance.Narrowed(true));

        await cut.InvokeAsync(() => _session.SelectToTalk(DeskId));

        Assert.Contains("To Desk", cut.Find(".bar-to").TextContent);
        cut.Find("textarea.bar-input").Input("How does it stand?");
        cut.Find("form.bar").Submit();
        cut.WaitForAssertion(() => Assert.Equal([(DeskId, "How does it stand?")], _commands.Sent));
        var back = cut.Find(".bar-back");
        Assert.Equal("Back to Owner of TST-PL-1", back.TextContent);
        back.Click();
        Assert.Equal(PlanId, _session.Listener?.Id);
    }

    [Theory]
    [InlineData("selection")]
    [InlineData("hold")]
    [InlineData("talk")]
    [InlineData("repository")]
    public void A_pointing_ends_by_a_change_of_selection_or_repository_by_a_new_hold_and_by_Talk(string how)
    {
        var agent = AgentId;
        Phone(PlanId, DeskId, agent);
        _session.Select(PlanId);
        _session.Point(agent);
        Assert.Equal(agent, _session.Listener?.Id);

        switch (how)
        {
            case "selection":
                _session.Select(StepId);
                break;
            case "hold":
                _session.HoldOnDesk(FakeFeed.Demo);
                break;
            case "repository":
                _session.LookAt("other");
                break;
            default:
                _session.Talk();
                break;
        }

        Assert.Equal(how == "hold" ? DeskId : PlanId, _session.Listener?.Id);
    }

    [Fact]
    public void A_chat_opened_on_a_phone_while_the_bar_is_held_ends_the_hold_and_keeps_its_words()
    {
        Phone(PlanId, DeskId);
        _session.Select(StepId);
        _session.HoldOnDesk(FakeFeed.Demo);
        _session.HeldText = "for the Desk";
        var asked = 0;
        _session.TalkAsked += () => asked++;

        _session.SelectToTalk(PlanId);

        Assert.Equal((PlanId, null, 1), (_session.Listener?.Id, _session.Held?.Id, asked));
        _session.HoldOnDesk(FakeFeed.Demo);
        Assert.Equal("for the Desk", _session.HeldText);
    }

    [Fact]
    public async Task While_the_bar_is_pointed_the_column_offers_the_chat_it_offered_before_and_opens_that_one()
    {
        Phone(PlanId, DeskId);
        _session.Select(StepId);
        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));
        var label = cut.Find("button.message").TextContent;

        await cut.InvokeAsync(() => _session.Point(DeskId));

        Assert.Equal(label, cut.Find("button.message").TextContent);
        cut.Find("button.message").Click();
        Assert.Equal(PlanId, _session.Listener?.Id);
    }

    [Fact]
    public void At_full_width_what_waits_turns_a_pointed_bar_to_the_tasks_agent_that_is_selected_already()
    {
        var agent = AgentId;
        Phone(agent, DeskId);
        _feed.Conversations[agent] = new Conversation(
            [new ConversationItem("w1", Widget: new AskWidget("a", OneChat.At, "Which way?", "", "", AskState.Open, []))]);
        _session.Select(agent);
        _session.Point(DeskId);
        var cut = Render<TaskSubject>(p => p.Add(x => x.Task, Task).Add(x => x.Folder, ""));

        cut.Find("button.waits").Click();

        Assert.Equal(agent, _session.Listener?.Id);
    }

    // The pages with a column keep the screen; the others go to one that has it.
    [Theory]
    [InlineData("list", true)]
    [InlineData("r/demo", true)]
    [InlineData("usage", false)]
    [InlineData("r/demo/tasks/t1", false)]
    public async Task Details_in_a_phones_chat_opens_the_listeners_column(string from, bool stays)
    {
        Serve(World(PlanId));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(from);
        _session.Select(StepId);
        _session.CloseColumn();
        var cut = Render<CommandBar>();
        Assert.Empty(cut.FindAll(".bar-details"));
        await cut.InvokeAsync(() => cut.Instance.Narrowed(true));

        cut.Find(".bar-details").Click();

        if (stays)
        {
            Assert.Equal((PlanId, true), (_session.Selected, _session.ColumnOpen));
            Assert.Equal(navigation.BaseUri + from, navigation.Uri);
        }
        else
        {
            Assert.Equal($"{navigation.BaseUri}plane?at={Uri.EscapeDataString(PlanId)}", navigation.Uri);
        }
    }

    [Theory]
    [InlineData("plane", true)]
    [InlineData("list", true)]
    [InlineData("r/demo", true)]
    [InlineData("usage", false)]
    [InlineData("r/demo/tasks/t1", false)]
    public async Task Details_on_a_phones_closed_bar_opens_the_listeners_column(string from, bool stays)
    {
        Serve(World(PlanId));
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo(from);
        _session.Select(StepId);
        _session.CloseColumn();
        var cut = Render<CommandBar>();
        Assert.Empty(cut.FindAll(".bar-side-details"));
        await cut.InvokeAsync(() => cut.Instance.Narrowed(true));

        cut.Find(".bar-side-details").Click();

        if (stays)
        {
            Assert.Equal((PlanId, true), (_session.Selected, _session.ColumnOpen));
            Assert.Equal(navigation.BaseUri + from, navigation.Uri);
        }
        else
        {
            Assert.Equal($"{navigation.BaseUri}plane?at={Uri.EscapeDataString(PlanId)}", navigation.Uri);
        }
    }

    [Fact]
    public async Task Details_on_a_phones_closed_bar_is_for_the_agent_the_bar_is_pointed_at()
    {
        Serve(World(PlanId, DeskId));
        _session.Select(StepId);
        var cut = Render<CommandBar>();
        await cut.InvokeAsync(() => cut.Instance.Narrowed(true));
        await cut.InvokeAsync(() => _session.SelectToTalk(DeskId));

        var details = cut.Find(".bar-side-details");
        Assert.Equal("Details of Desk", details.GetAttribute("aria-label"));
        details.Click();

        Assert.Equal((DeskId, true), (_session.Selected, _session.ColumnOpen));
    }

    [Theory]
    [InlineData(true, "/find owner")]
    [InlineData(false, "")]
    public async Task A_phones_closed_bar_has_no_Details_while_a_command_is_typed_or_with_no_one_to_talk_to(bool talkable, string typed)
    {
        Serve(World(talkable ? [PlanId] : []));
        _session.Select(StepId);
        var cut = Render<CommandBar>();
        await cut.InvokeAsync(() => cut.Instance.Narrowed(true));

        cut.Find("textarea.bar-input").Input(typed);

        Assert.Empty(cut.FindAll(".bar-side-details"));
    }

    [Fact]
    public void The_plans_node_opens_the_note_left_for_the_owner_as_text()
    {
        Serve(World(PlanId));
        _feed.Note = new OwnerNoteView("Mind the <scheduler>.");
        _session.Select(PlanId);
        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, _session));

        cut.FindAll("button.long-open").Single(b => b.TextContent == "Notes for the owner").Click();

        Assert.Equal("Mind the <scheduler>.", cut.Find("[role=dialog] .markdown").TextContent);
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
