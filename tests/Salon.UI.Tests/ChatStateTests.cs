using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.Layout;
using Salon.UI.World;
using Salon.UI.World.Widgets;

namespace Salon.UI.Tests;

public class AnsweringInConversationTests : PlaneContext
{
    private static readonly DateTimeOffset Stamp = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static WorldNode DeskNode => new() { Id = "r/@desk", Kind = NodeKind.Desk, Label = "Desk", Repository = "r", MayBeTalkedTo = true };

    private static ConversationItem Said(string id, string text, bool mine = false) => new(id, new WorldMessage(mine ? "you" : "Desk", text, Stamp, mine));

    private IRenderedComponent<ConversationView> View(Conversation conversation, WorldNode? node = null, ITaskCommands? commands = null)
    {
        Services.AddSingleton<IWorldFeed>(new OneConversationFeed(conversation));
        node ??= DeskNode;
        return Render<ConversationView>(p =>
        {
            p.Add(x => x.Id, node.Id).Add(x => x.Node, node);
            if (commands is not null)
            {
                p.Add(x => x.Commands, commands);
            }
        });
    }

    [Fact]
    public void While_answering_the_history_begins_with_the_agent_is_answering_as_a_status()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Answering = true });

        var answering = cut.Find("p.answering[role=status]");
        Assert.StartsWith("Desk is answering", answering.TextContent);
        Assert.Equal("Desk", answering.QuerySelector(".who")!.TextContent);
        Assert.Equal("true", answering.QuerySelector(".dots")!.GetAttribute("aria-hidden"));
        Assert.Empty(cut.FindAll(".turn-failed"));
        // Newest is at the top, so the answer being written is read before what was said.
        Assert.StartsWith("Desk is answering", cut.Find("div.said-scroll").FirstElementChild!.TextContent);
    }

    [Fact]
    public void Answering_with_nothing_said_yet_does_not_say_nothing_has_been_said()
    {
        var cut = View(new Conversation([]) { Answering = true });

        Assert.NotNull(cut.Find("p.answering"));
        Assert.Empty(cut.FindAll("p.none"));
    }

    [Fact]
    public void Not_answering_with_nothing_said_still_says_so_and_shows_no_status()
    {
        var cut = View(new Conversation([]));

        Assert.Single(cut.FindAll("p.none"));
        Assert.Empty(cut.FindAll("p.answering, p.turn-failed"));
    }

    [Fact]
    public void A_problem_with_no_turn_open_says_no_answer_and_why_as_an_alert()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Problem = Samples.Markup });

        var failed = cut.Find("p.turn-failed[role=alert]");
        Assert.EndsWith(Samples.Markup, failed.TextContent, StringComparison.Ordinal);
        // The problem is text, never markup.
        Assert.Empty(cut.FindAll("script, p.turn-failed b + b"));
        Assert.Single(cut.FindAll("p.turn-failed b"));
        Assert.Empty(cut.FindAll("p.answering"));
        Assert.Equal("alert", cut.Find("div.said-scroll").FirstElementChild!.GetAttribute("role"));
    }

    [Fact]
    public void An_open_turn_hides_the_last_problem()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Answering = true, Problem = "old failure" });

        Assert.NotNull(cut.Find("p.answering"));
        Assert.Empty(cut.FindAll("p.turn-failed"));
        Assert.DoesNotContain("old failure", cut.Markup);
    }

    [Fact]
    public void No_status_alert_or_unanswered_line_shows_when_the_turn_went_well()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true), Said("m2", "hi")]));

        Assert.Empty(cut.FindAll("p.answering, p.turn-failed, p.unanswered"));
    }

    [Fact]
    public void Something_said_and_not_answered_with_no_turn_open_and_none_failed_says_so_as_a_status()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Unanswered = true });

        var line = cut.Find("p.unanswered[role=status]");
        Assert.Empty(cut.FindAll(".turn-failed, p.answering"));
        Assert.Equal(line.OuterHtml, cut.Find("div.said-scroll").FirstElementChild!.OuterHtml);
    }

    [Fact]
    public void The_unanswered_line_is_not_shown_while_answering()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Answering = true, Unanswered = true });

        Assert.Empty(cut.FindAll("p.unanswered"));
        Assert.Contains("is answering", cut.Find("p.answering").TextContent);
    }

    [Fact]
    public void The_unanswered_line_is_not_shown_after_a_failure_which_has_its_own_banner()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Problem = "boom", Unanswered = true });

        Assert.Empty(cut.FindAll("p.unanswered"));
        Assert.Single(cut.FindAll("p.turn-failed"));
    }

    [Fact]
    public void The_status_names_the_node_and_falls_back_to_agent()
    {
        var named = View(new Conversation([Said("m1", "x")]) { Answering = true }, new WorldNode { Id = "r/t/a", Kind = NodeKind.Agent, Label = "implement", Repository = "r", MayBeTalkedTo = true });
        Assert.StartsWith("implement is answering", named.Find("p.answering").TextContent);

        var bare = Render<ConversationView>(p => p.Add(x => x.Id, "r/@desk"));
        Assert.StartsWith("Agent is answering", bare.Find("p.answering").TextContent);
    }

    [Fact]
    public void The_status_and_the_alert_change_when_the_feed_changes()
    {
        var feed = new ChangingConversationFeed(new Conversation([Said("m1", "hello", mine: true)]) { Answering = true });
        Services.AddSingleton<IWorldFeed>(feed);
        var cut = Render<ConversationView>(p => p.Add(x => x.Id, "r/@desk").Add(x => x.Node, DeskNode));
        Assert.NotNull(cut.Find("p.answering"));

        feed.Now = new Conversation([Said("m1", "hello", mine: true)]) { Problem = "boom" };
        cut.Render();

        Assert.Empty(cut.FindAll("p.answering"));
        Assert.Contains("boom", cut.Find("p.turn-failed").TextContent);

        feed.Now = new Conversation([Said("m1", "hello", mine: true), Said("m2", "ok")]);
        cut.Render();

        Assert.Empty(cut.FindAll("p.answering, p.turn-failed"));
    }

    internal sealed class ChangingConversationFeed(Conversation first) : IWorldFeed
    {
        public event Action? Changed;

        public Conversation Now { get; set; } = first;

        public WorldView World { get; } = new([], []);

        public string? Notice => null;

        public DeskDetail? Desk(string nodeId) => null;

        public BoardDetail? Board(string nodeId) => null;

        public Conversation? Conversation(string id) => Now;

        public void Raise() => Changed?.Invoke();
    }
}

public class DoneMessageInConversationTests : PlaneContext
{
    private static readonly DateTimeOffset Stamp = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static WorldNode DeskNode => new() { Id = "r/@desk", Kind = NodeKind.Desk, Label = "Desk", Repository = "r", MayBeTalkedTo = true };

    private readonly RecordingAnswers _commands = new();

    private IRenderedComponent<ConversationView> View(params ConversationItem[] items)
    {
        Services.AddSingleton<IWorldFeed>(new OneConversationFeed(new Conversation(items)));
        return Render<ConversationView>(p => p.Add(x => x.Id, DeskNode.Id).Add(x => x.Node, DeskNode).Add(x => x.Commands, _commands));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_reply_shows_how_its_warning_ended_where_it_was_confirmed_or_unanswered_and_no_tip_otherwise_also_where_the_page_only_reads(bool readOnly)
    {
        ConversationItem Reply(string id, MessageActOutcome? outcome) => new(id, new WorldMessage("Desk", $"Reply {id}", Stamp) { ActOutcome = outcome });
        Services.AddSingleton<IWorldFeed>(new OneConversationFeed(new Conversation(
        [
            Reply("a", new MessageActOutcome(ActOutcomeKind.Confirmed, "Nothing is left to do.")),
            Reply("b", new MessageActOutcome(ActOutcomeKind.Unanswered)),
            Reply("c", new MessageActOutcome(ActOutcomeKind.Offered)),
            Reply("d", null),
        ])));

        var view = Render<ConversationView>(p =>
        {
            p.Add(x => x.Id, DeskNode.Id).Add(x => x.Node, DeskNode);
            if (!readOnly)
            {
                p.Add(x => x.Commands, _commands);
            }
        });

        var tips = view.FindAll("li").ToDictionary(li => li.QuerySelector("p")!.TextContent.Trim(), li => li.QuerySelectorAll(".act-outcome").ToList());
        Assert.Equal(["No action needed"], tips["Reply a"].Select(t => t.TextContent.Trim()));
        Assert.Contains("Nothing is left to do.", tips["Reply a"][0].OuterHtml);
        Assert.Equal(["No action offered"], tips["Reply b"].Select(t => t.TextContent.Trim()));
        Assert.Empty(tips["Reply c"]);
        Assert.Empty(tips["Reply d"]);
    }

    private static ConversationItem Proposal() =>
        new("P1", Widget: new ProposalWidget("Desk", Stamp, "Fix", "d", "direct", 0, "alongside", "", ProposalState.Open, null, ""));

    private static void Send(IRenderedComponent<ConversationView> cut, string text)
    {
        cut.Find("section.conversation > form.say textarea").Input(text);
        cut.Find("section.conversation > form.say").Submit();
    }

    [Fact]
    public void A_done_answer_that_carries_a_message_shows_it_on_the_page()
    {
        const string Message = "Task 20261126-0900-direct was started, but the Desk could not be told. Do not approve it again.";
        _commands.Reply = new CommandOutcome(true, Message, "20261126-0900-direct");
        var cut = View(Proposal());

        cut.Find("article.proposal form").Submit();

        cut.WaitForAssertion(() => Assert.Equal(Message, cut.Find("article.proposal p.banner.failed").TextContent));
        Assert.Contains("Do not approve it again", cut.Markup);
        Assert.Equal([("r/@desk", "P1", "approve", "d")], _commands.Answers);
        Assert.Single(_commands.Answers);
    }

    [Fact]
    public void A_done_answer_that_carries_a_message_still_shows_it_once_the_fork_is_shown_answered()
    {
        const string Message = "Answered. The Desk has not taken its turn: paused";
        _commands.Reply = new CommandOutcome(true, Message);
        var open = new ChooseWidget("Desk", Stamp, "Which way?", [new ChoiceOption("a", "Split it", "Two tasks", "Low")], null, "", "", false, ChooseState.Open, null, null);
        var feed = new AnsweringInConversationTests.ChangingConversationFeed(new Conversation([new ConversationItem("F1", Widget: open)]));
        Services.AddSingleton<IWorldFeed>(feed);
        var cut = Render<ConversationView>(p => p.Add(x => x.Id, DeskNode.Id).Add(x => x.Node, DeskNode).Add(x => x.Commands, _commands));

        cut.Find("article.choose button[aria-label='Take the option Split it']").Click();
        feed.Now = new Conversation([new ConversationItem("F1", Widget: open with { State = ChooseState.Chosen, Taken = "a" })]);
        cut.Render();

        cut.WaitForAssertion(() => Assert.Equal(Message, cut.Find("article.choose > p.banner[role=alert]").TextContent));
        Assert.NotNull(cut.Find("article.choose > details.fold:not([open])"));
    }

    [Fact]
    public void An_answered_choice_shows_its_fork_in_the_closed_fold_without_opening_it()
    {
        var chosen = new ChooseWidget("Desk", Stamp, "Which way?", [new ChoiceOption("a", "Split it", "Two tasks", "Low")], null, "", "", false, ChooseState.Chosen, "a", null);
        Services.AddSingleton<IWorldFeed>(new AnsweringInConversationTests.ChangingConversationFeed(new Conversation([new ConversationItem("F1", Widget: chosen)])));

        var cut = Render<ConversationView>(p => p.Add(x => x.Id, DeskNode.Id).Add(x => x.Node, DeskNode).Add(x => x.Commands, _commands));

        Assert.Equal("Which way?", cut.Find("article.choose > details.fold:not([open]) > summary").TextContent);
    }

    [Fact]
    public void A_done_answer_with_no_message_shows_nothing()
    {
        _commands.Reply = new CommandOutcome(true, "", "t");
        var cut = View(Proposal());

        cut.Find("article.proposal form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_commands.Answers));
        Assert.Empty(cut.FindAll("p.banner"));
    }

    [Fact]
    public void A_done_send_that_carries_a_message_shows_it_in_the_conversation_and_empties_the_box()
    {
        const string Message = "Said. The Desk has not taken its turn: no model";
        _commands.Reply = new CommandOutcome(true, Message);
        var cut = View(new ConversationItem("m1", new WorldMessage("Desk", "hi", Stamp, false)));

        Send(cut, "hello");

        cut.WaitForAssertion(() => Assert.Equal(Message, cut.Find("section.conversation > p.banner.failed[role=alert]").TextContent));
        Assert.Equal([("r/@desk", "hello")], _commands.Sent);
        Assert.Equal("", cut.Find("section.conversation > form.say textarea").GetAttribute("value") ?? "");
    }

    [Fact]
    public void A_later_send_with_no_message_clears_the_earlier_message_which_was_shown_as_text_and_empties_the_box()
    {
        _commands.Reply = new CommandOutcome(true, Samples.Markup);
        var cut = View(new ConversationItem("m1", new WorldMessage("Desk", "hi", Stamp, false)));
        Send(cut, "one");
        cut.WaitForAssertion(() => Assert.Equal(Samples.Markup, cut.Find("section.conversation > p.banner.failed").TextContent));
        Assert.Empty(cut.FindAll("script"));

        _commands.Reply = new CommandOutcome(true, "");
        Send(cut, "two");

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("section.conversation > p.banner")));
        Assert.Equal("", cut.Find("section.conversation > form.say textarea").GetAttribute("value") ?? "");
    }

    private sealed class RecordingAnswers : ITaskCommands
    {
        public List<(string Node, string Item, string? Option, string? Text)> Answers { get; } = [];

        public List<(string Node, string Text)> Sent { get; } = [];

        public CommandOutcome Reply { get; set; } = new(true, "");

        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Task.FromResult(Reply);

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Task.FromResult(Reply);

        public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(Reply);

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(Reply);

        public Task<CommandOutcome> SendAsync(string nodeId, string text)
        {
            Sent.Add((nodeId, text));
            return Task.FromResult(Reply);
        }

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text)
        {
            Answers.Add((nodeId, itemId, option, text));
            return Task.FromResult(Reply);
        }
    }
}

public class DisclosureTests : PlaneContext
{
    private static readonly DateTimeOffset Stamp = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_desks_hint_is_a_named_button_and_a_desk_that_can_be_talked_to_is_not_marked_unavailable()
    {
        Open("three-repositories");
        WithCommands();

        var column = RenderList().Find("aside.column");

        var about = column.QuerySelector(".column-head button.about")!;
        Assert.Equal("button", about.GetAttribute("type"));
        // A screen reader names the button, which is only an icon, from this.
        Assert.Equal("About", about.GetAttribute("aria-label"));
        Assert.Null(column.QuerySelector(".column-head .unavailable"));
    }

    [Fact]
    public void A_desk_that_cannot_be_talked_to_says_so_beside_the_hint()
    {
        Open("quiet-task");
        WithCommands();

        var head = RenderList().Find("aside.column .column-head");

        Assert.NotNull(head.QuerySelector(".unavailable"));
        Assert.NotNull(head.QuerySelector("button.about"));
    }

    private IRenderedComponent<ProposalView> Proposal(ProposalWidget widget) =>
        Render<ProposalView>(p => p
            .Add(x => x.Item, new ConversationItem("P1", Widget: widget))
            .Add(x => x.CanAnswer, true)
            .Add(x => x.Answer, (_, _) => Task.FromResult<string?>(null)));

    private static ProposalWidget Widget(string where = "alongside", string why = "A long and careful reason, naming t-1 and the files it shares.", long budget = 0) =>
        new("Desk", Stamp, "Fix the login", "Do the thing", "direct", budget, where, why, ProposalState.Open, null, "");

    [Fact]
    public void A_long_location_justification_shows_its_first_line_and_the_rest_only_on_request()
    {
        var cut = Proposal(Widget(why: "A long and careful reason,\nnaming the files it shares."));

        Assert.Equal("A long and careful reason,", cut.Find(".why .first-line").TextContent);
        Assert.DoesNotContain("the files it shares", cut.Markup);

        cut.Find(".why .long-open").Click();

        Assert.Contains("the files it shares", cut.Find("[role=dialog]").TextContent);
    }
}
