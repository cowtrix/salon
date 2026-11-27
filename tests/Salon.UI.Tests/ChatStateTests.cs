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
    public void While_answering_the_history_ends_with_the_agent_is_answering_as_a_status()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Answering = true });

        var answering = cut.Find("p.answering[role=status]");
        Assert.StartsWith("Desk is answering", answering.TextContent);
        Assert.Equal("Desk", answering.QuerySelector(".who")!.TextContent);
        Assert.Equal("true", answering.QuerySelector(".dots")!.GetAttribute("aria-hidden"));
        Assert.Empty(cut.FindAll(".turn-failed"));
        Assert.Equal(["OL", "P"], cut.Find("div.said-scroll").Children.Select(c => c.TagName));
        Assert.Equal("answering", cut.Find("div.said-scroll").LastElementChild!.ClassName);
    }

    [Fact]
    public void Answering_with_nothing_said_yet_does_not_say_nothing_has_been_said()
    {
        var cut = View(new Conversation([]) { Answering = true });

        Assert.NotNull(cut.Find("p.answering"));
        Assert.Empty(cut.FindAll("p.none"));
        Assert.DoesNotContain("Nothing has been said yet", cut.Markup);
    }

    [Fact]
    public void Not_answering_with_nothing_said_still_says_so_and_shows_no_status()
    {
        var cut = View(new Conversation([]));

        Assert.Equal("Nothing has been said yet.", cut.Find("p.none").TextContent);
        Assert.Empty(cut.FindAll("p.answering, p.turn-failed"));
    }

    [Fact]
    public void A_problem_with_no_turn_open_says_no_answer_and_why_as_an_alert()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Problem = "the provider fell over" });

        var failed = cut.Find("p.turn-failed[role=alert]");
        Assert.Equal("No answer. the provider fell over", failed.TextContent);
        Assert.Equal("No answer.", failed.QuerySelector("b")!.TextContent);
        Assert.Empty(cut.FindAll("p.answering"));
        Assert.Contains("turn-failed", cut.Find("div.said-scroll").LastElementChild!.ClassName);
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
    public void A_problem_is_text_never_markup()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Problem = Samples.Markup });

        Assert.Equal("No answer. " + Samples.Markup, cut.Find("p.turn-failed").TextContent);
        Assert.Empty(cut.FindAll("script, p.turn-failed b + b"));
        Assert.Single(cut.FindAll("p.turn-failed b"));
    }

    [Fact]
    public void Neither_shows_when_the_turn_went_well()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true), Said("m2", "hi")]));

        Assert.Empty(cut.FindAll("p.answering, p.turn-failed"));
    }

    [Fact]
    public void Something_said_and_not_answered_with_no_turn_open_and_none_failed_says_so_as_a_status()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true)]) { Unanswered = true });

        var line = cut.Find("p.unanswered[role=status]");
        Assert.Equal("Not answered yet. Say something to try again.", line.TextContent);
        Assert.Empty(cut.FindAll(".turn-failed"));
        Assert.DoesNotContain("is answering", cut.Markup, StringComparison.Ordinal);
        Assert.Equal(line.OuterHtml, cut.Find("div.said-scroll").LastElementChild!.OuterHtml);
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
        Assert.DoesNotContain("Not answered yet", cut.Markup);
    }

    [Fact]
    public void The_unanswered_line_is_not_shown_when_nothing_is_pending()
    {
        var cut = View(new Conversation([Said("m1", "hello", mine: true), Said("m2", "hi")]) { Unanswered = false });

        Assert.Empty(cut.FindAll("p.unanswered"));
        Assert.DoesNotContain("Not answered yet", cut.Markup);
    }

    [Fact]
    public void The_conversation_is_not_unanswered_unless_the_feed_says_so()
    {
        Assert.False(new Conversation([]).Unanswered);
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

    private sealed class ChangingConversationFeed(Conversation first) : IWorldFeed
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
    public void A_done_answer_with_no_message_shows_nothing()
    {
        _commands.Reply = new CommandOutcome(true, "", "t");
        var cut = View(Proposal());

        cut.Find("article.proposal form").Submit();

        cut.WaitForAssertion(() => Assert.Single(_commands.Answers));
        Assert.Empty(cut.FindAll("p.banner"));
    }

    [Fact]
    public void A_refused_answer_still_shows_its_message()
    {
        _commands.Reply = new CommandOutcome(false, "No, not that.");
        var cut = View(Proposal());

        cut.Find("article.proposal form").Submit();

        cut.WaitForAssertion(() => Assert.Equal("No, not that.", cut.Find("article.proposal p.banner.failed").TextContent));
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
    public void A_done_send_with_no_message_shows_nothing_and_empties_the_box()
    {
        _commands.Reply = new CommandOutcome(true, "");
        var cut = View(new ConversationItem("m1", new WorldMessage("Desk", "hi", Stamp, false)));

        Send(cut, "hello");

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "hello")], _commands.Sent));
        Assert.Empty(cut.FindAll("p.banner"));
        Assert.Equal("", cut.Find("section.conversation > form.say textarea").GetAttribute("value") ?? "");
    }

    [Fact]
    public void A_refused_send_shows_its_message_and_keeps_the_text()
    {
        _commands.Reply = new CommandOutcome(false, "Not now.");
        var cut = View(new ConversationItem("m1", new WorldMessage("Desk", "hi", Stamp, false)));

        Send(cut, "hello");

        cut.WaitForAssertion(() => Assert.Equal("Not now.", cut.Find("section.conversation > p.banner.failed").TextContent));
        Assert.Equal("hello", cut.Find("section.conversation > form.say textarea").GetAttribute("value"));
    }

    [Fact]
    public void A_later_send_with_no_message_clears_the_earlier_message()
    {
        _commands.Reply = new CommandOutcome(true, "Said. No model.");
        var cut = View(new ConversationItem("m1", new WorldMessage("Desk", "hi", Stamp, false)));
        Send(cut, "one");
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("section.conversation > p.banner.failed")));

        _commands.Reply = new CommandOutcome(true, "");
        Send(cut, "two");

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("section.conversation > p.banner")));
    }

    [Fact]
    public void A_done_message_is_text_never_markup()
    {
        _commands.Reply = new CommandOutcome(true, Samples.Markup);
        var cut = View(new ConversationItem("m1", new WorldMessage("Desk", "hi", Stamp, false)));

        Send(cut, "hello");

        cut.WaitForAssertion(() => Assert.Equal(Samples.Markup, cut.Find("section.conversation > p.banner").TextContent));
        Assert.Empty(cut.FindAll("script"));
    }

    private sealed class RecordingAnswers : ITaskCommands
    {
        public List<(string Node, string Item, string? Option, string? Text)> Answers { get; } = [];

        public List<(string Node, string Text)> Sent { get; } = [];

        public CommandOutcome Reply { get; set; } = new(true, "");

        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Task.FromResult(Reply);

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason) => Task.FromResult(Reply);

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

public class DoneMessageInBarTests : BunitContext
{
    private readonly ArchiveFeed _feed = new();
    private readonly RecordingCommands _commands = new();
    private readonly WorldSession _session = new();

    public DoneMessageInBarTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton(_session);
        Services.AddSingleton<ITaskCommands>(_commands);
        _session.Show(BarWorld.Of());
    }

    private IRenderedComponent<CommandBar> Say(string text)
    {
        var cut = Render<CommandBar>();
        cut.Find("textarea.bar-input").Input(text);
        cut.Find("form.bar").Submit();
        return cut;
    }

    private static string Said(IRenderedComponent<CommandBar> cut) => cut.Find(".bar-said").TextContent.Trim();

    [Fact]
    public void A_done_send_with_its_own_message_shows_that_message_and_not_sent_to()
    {
        _commands.Reply = new CommandOutcome(true, "Said. The Desk has not taken its turn: no model");

        var cut = Say("hello");

        cut.WaitForAssertion(() => Assert.Equal("Said. The Desk has not taken its turn: no model", Said(cut)));
        Assert.DoesNotContain("Sent to", cut.Markup);
        Assert.DoesNotContain("failed", cut.Find(".bar-said").ClassList);
        Assert.Equal("", cut.Find("textarea.bar-input").GetAttribute("value") ?? "");
    }

    [Fact]
    public void A_done_send_with_no_message_says_nothing_and_empties_the_box()
    {
        _commands.Reply = new CommandOutcome(true, "");

        var cut = Say("hello");

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "hello")], _commands.Sent));
        Assert.Empty(cut.FindAll(".bar-said"));
        Assert.DoesNotContain("Sent to", cut.Markup);
        Assert.Equal("", cut.Find("textarea.bar-input").GetAttribute("value") ?? "");
    }

    [Fact]
    public void A_refused_send_shows_the_refusal_as_failed()
    {
        _commands.Reply = new CommandOutcome(false, "Not now.");

        var cut = Say("hello");

        cut.WaitForAssertion(() => Assert.Equal("Not now.", Said(cut)));
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
    }
}

public class DisclosureTests : PlaneContext
{
    private static readonly DateTimeOffset Stamp = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_desk_column_explains_the_desk_in_a_hint_of_one_sentence_and_not_in_a_disclosure()
    {
        Open("three-repositories");
        WithCommands();

        var column = RenderList().Find("aside.column");

        const string tip = "The repository's own agent. Talk to it about the repository; it proposes tasks and starts none without your approval.";
        var about = column.QuerySelector(".column-head button.about")!;
        Assert.Equal("button", about.GetAttribute("type"));
        Assert.Equal(tip, about.GetAttribute("data-tip"));
        Assert.Equal("About the Desk", about.GetAttribute("aria-label"));
        Assert.EndsWith("#info", about.QuerySelector("svg.icon use")!.GetAttribute("href"));
        var described = column.QuerySelectorAll("#" + about.GetAttribute("aria-describedby")).Single();
        Assert.Equal(tip, described.TextContent);
        Assert.True(described.HasAttribute("hidden"));
        Assert.Empty(column.QuerySelectorAll("details.about, p.about, span.about"));
        Assert.DoesNotContain("A Desk is a repository", column.InnerHtml);
        Assert.Null(column.QuerySelector(".column-head .unavailable"));
        Assert.DoesNotContain("Not available yet", column.InnerHtml);
    }

    [Fact]
    public void A_desk_that_cannot_be_talked_to_says_so_beside_the_hint()
    {
        Open("quiet-task");
        WithCommands();

        var head = RenderList().Find("aside.column .column-head");

        Assert.Equal("Not available yet", head.QuerySelector(".unavailable")!.TextContent);
        Assert.StartsWith("The repository's own agent.", head.QuerySelector("button.about")!.GetAttribute("data-tip"));
    }

    private IRenderedComponent<ProposalView> Proposal(ProposalWidget widget) =>
        Render<ProposalView>(p => p
            .Add(x => x.Item, new ConversationItem("P1", Widget: widget))
            .Add(x => x.CanAnswer, true)
            .Add(x => x.Answer, (_, _) => Task.FromResult<string?>(null)));

    private static ProposalWidget Widget(string where = "alongside", string why = "A long and careful reason, naming t-1 and the files it shares.", long budget = 0) =>
        new("Desk", Stamp, "Fix the login", "Do the thing", "direct", budget, where, why, ProposalState.Open, null, "");

    [Fact]
    public void The_location_justification_is_inside_a_closed_details_and_not_in_what_shows()
    {
        var cut = Proposal(Widget());

        var details = cut.Find("details.why");
        Assert.False(details.HasAttribute("open"));
        Assert.Equal("Location justification", details.QuerySelector("summary")!.TextContent);
        Assert.Contains("A long and careful reason", details.TextContent);
        Assert.All(cut.FindAll("*").Where(e => e.ChildNodes.OfType<AngleSharp.Dom.IText>().Any(t => t.Data.Contains("careful reason", StringComparison.Ordinal))), e => Assert.NotNull(e.Closest("details:not([open])")));
    }

    [Fact]
    public void The_facts_are_short_and_the_long_caveat_is_only_a_title()
    {
        var cut = Proposal(Widget(where: "main"));

        var facts = cut.FindAll("dl.facts > div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!);
        Assert.Equal(["Workflow", "Budget", "Run location"], facts.Keys);
        Assert.Equal("Default", facts["Budget"].TextContent);
        Assert.Equal("Main tree", facts["Run location"].FirstChild!.TextContent);
        Assert.Equal("Not available yet: it will run in a worktree of its own.", facts["Run location"].GetAttribute("data-tip"));
        var note = Assert.Single(facts["Run location"].QuerySelectorAll("span.tag.unavailable"));
        Assert.Equal("not available yet: runs now, in its own worktree", note.TextContent);
        Assert.Empty(facts["Budget"].QuerySelectorAll("span.tag.unavailable"));
        Assert.Empty(facts["Workflow"].QuerySelectorAll("span.tag.unavailable"));
    }

    [Fact]
    public void A_budget_is_shown_in_tokens_and_zero_is_default()
    {
        Assert.Equal("Default", Proposal(Widget(budget: 0)).FindAll("dl.facts dd")[1].TextContent);
        Assert.Contains("tokens", Proposal(Widget(budget: 25_000)).FindAll("dl.facts dd")[1].TextContent);
        Assert.DoesNotContain("Default", Proposal(Widget(budget: 25_000)).FindAll("dl.facts dd")[1].TextContent);
    }

    [Fact]
    public void The_description_has_a_short_label_and_the_instruction_is_its_title()
    {
        var cut = Proposal(Widget());

        var label = cut.Find("form.say label");
        Assert.StartsWith("Description", label.TextContent.Trim());
        Assert.DoesNotContain("Change it if it is not right", cut.Markup);
        var box = cut.Find("textarea");
        Assert.Equal("Task description", box.GetAttribute("aria-label"));
        Assert.Equal("What the task's agent will be asked. Editable before you approve.", box.GetAttribute("data-tip"));
        Assert.Equal(["Approve", "Decline"], cut.FindAll("form button").Select(b => b.TextContent));
        Assert.Equal(["Start the task", "Start nothing"], cut.FindAll("form button").Select(b => b.GetAttribute("data-tip")));
    }

    [Fact]
    public void A_proposal_is_approved_or_declined_in_its_badge_and_a_started_task_is_just_task_and_its_id()
    {
        var approved = Proposal(Widget() with { State = ProposalState.Approved, TaskId = "t-9" });
        var declined = Proposal(Widget() with { State = ProposalState.Declined, Note = "later" });

        Assert.Contains("approved", approved.Find("header").TextContent);
        Assert.Contains("declined", declined.Find("header").TextContent);
        Assert.DoesNotContain("turned down", declined.Markup, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("Task t-9", approved.Find("p.muted").TextContent);
        Assert.DoesNotContain("Started as", approved.Markup);
    }

    [Fact]
    public void A_waiting_proposal_says_waiting_on_you()
    {
        Assert.Contains("waiting on you", Proposal(Widget()).Find("header").TextContent);
    }

    [Fact]
    public void After_another_task_names_it_and_a_place_it_does_not_know_is_shown_as_given_with_no_title()
    {
        var after = Proposal(Widget(where: "after:t-7")).FindAll("dl.facts dd")[2];
        var odd = Proposal(Widget(where: "<b>elsewhere</b>")).FindAll("dl.facts dd")[2];

        Assert.Equal("After t-7", after.FirstChild!.TextContent);
        Assert.StartsWith("Not available yet", after.GetAttribute("data-tip"));
        Assert.Equal("<b>elsewhere</b>", odd.FirstChild!.TextContent);
        Assert.Empty(odd.QuerySelectorAll("b"));
        Assert.False(odd.HasAttribute("data-tip"));
    }
}

public class ArchivedBannerWordsTests : BunitContext
{
    private readonly ArchiveFeed _feed = new();
    private readonly RecordingCommands _commands = new();

    public ArchivedBannerWordsTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<ITaskCommands>(_commands);
    }

    [Theory]
    [InlineData(false, "archive-control")]
    [InlineData(true, "banner archived")]
    public void An_archived_task_shows_just_archived_with_the_explanation_as_a_title_and_a_button_to_unarchive(bool banner, string classes)
    {
        var task = new TaskView { TaskId = "done", Repository = "r", Outcome = TaskOutcome.Approved, Finished = true };
        _feed.Archived = [task];

        var cut = Render<ArchiveControl>(p => p.Add(x => x.Task, task).Add(x => x.Banner, banner));

        Assert.Equal(classes, cut.Find("div").ClassName);
        Assert.Equal("Archived", cut.Find("div").QuerySelector("span")!.TextContent);
        Assert.Equal("Left out of every list and view. /find still finds it.", cut.Find("span").GetAttribute("data-tip"));
        Assert.Equal(["Unarchive"], cut.FindAll("button").Select(b => b.TextContent));
        Assert.DoesNotContain("every view", cut.Find("div").TextContent);
        Assert.DoesNotContain("Bring back", cut.Markup);

        cut.Find("button").Click();

        Assert.Equal([("r", "done", false)], _commands.Archives);
    }
}
