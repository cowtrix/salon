using System.Text.RegularExpressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.World;
using Salon.UI.World.Widgets;

namespace Salon.UI.Tests;

internal sealed class OneConversationFeed(Conversation conversation) : IWorldFeed
{
    public event Action? Changed;

    public WorldView World { get; } = new([], []);

    public string? Notice => null;

    public DeskDetail? Desk(string nodeId) => null;

    public BoardDetail? Board(string nodeId) => null;

    public Conversation? Conversation(string id) => conversation;

    public void Raise() => Changed?.Invoke();
}

public class ProposalViewTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private static ProposalWidget Open(string where = "alongside", string why = "nothing else is near", long budget = 50_000, string description = "Do the thing\nin full") =>
        new("Desk", At, "Fix the login", description, "direct", budget, where, why, ProposalState.Open, null, "");

    private IRenderedComponent<ProposalView> Render(ProposalWidget widget, bool canAnswer = true, AnswerWidget? answer = null, string id = "P1") =>
        Render<ProposalView>(p => p
            .Add(x => x.Item, new ConversationItem(id, Widget: widget))
            .Add(x => x.CanAnswer, canAnswer)
            .Add(x => x.Answer, answer ?? ((_, _) => Task.FromResult<string?>(null))));

    [Fact]
    public void An_open_proposal_shows_its_name_workflow_budget_and_where_and_why_and_offers_both_answers()
    {
        var cut = Render(Open());

        var article = cut.Find("article.widget.proposal.open");
        Assert.Contains("Fix the login", article.GetAttribute("aria-label"));
        Assert.Equal("Fix the login", cut.Find("p.fork").TextContent);
        var facts = cut.FindAll("dl.facts div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent);
        Assert.Equal("50,000 tokens", facts["Budget"].Replace(" ", ","));
        Assert.Equal("Own worktree", facts["Run location"]);
        Assert.Equal("nothing else is near", cut.Find(".why .markdown").TextContent.Trim());
        Assert.Equal("Do the thing\nin full", cut.Find("textarea").GetAttribute("value"));
        // A screen reader names the box from this.
        Assert.Equal("Task description", cut.Find("textarea").GetAttribute("aria-label"));
        Assert.Equal(["Approve", "Decline"], cut.FindAll("form button").Select(b => b.TextContent));
        Assert.Contains("Waiting on you", cut.Find("header").TextContent);
        Assert.Empty(cut.FindAll(".description"));
        // The description is behind "Details", closed at first. What is approved on stands outside it.
        var details = Assert.Single(cut.FindAll("details"));
        Assert.Equal("Details", details.QuerySelector("summary")!.TextContent);
        Assert.False(details.HasAttribute("open"));
        Assert.NotNull(details.QuerySelector("textarea"));
        Assert.Empty(details.QuerySelectorAll("button, p.fork, p.flow, dl.facts, .why"));
    }

    [Fact]
    public void A_proposal_is_approved_with_its_details_folded_and_an_emptied_box_says_why_it_cannot_be()
    {
        var answers = new List<(string? Option, string? Text)>();
        var cut = Render(Open(), answer: (option, text) =>
        {
            answers.Add((option, text));
            return Task.FromResult<string?>(null);
        });

        cut.Find("form").Submit();

        Assert.Equal([("approve", "Do the thing\nin full")], answers);
        Assert.False(cut.Find("details").HasAttribute("open"));
        Assert.Empty(cut.FindAll(".no-description"));

        cut.Find("textarea").Input("  ");

        var note = cut.Find("p.no-description");
        Assert.Null(note.Closest("details"));
        Assert.True(cut.FindAll("form button")[0].HasAttribute("disabled"));
    }

    [Theory]
    [InlineData(ProposalState.Open)]
    [InlineData(ProposalState.Approved)]
    [InlineData(ProposalState.Declined)]
    public void A_proposal_shows_its_address_beside_its_name_in_every_state_and_nothing_where_it_has_none(ProposalState state)
    {
        var with = Render(Open() with { State = state, Address = "SAL-PR-7" });
        var without = Render(Open() with { State = state });

        Assert.Equal("SAL-PR-7", with.Find("p.fork .tag").TextContent);
        Assert.Empty(without.FindAll("p.fork .tag"));
        Assert.Equal("Fix the login", without.Find("p.fork").TextContent);
    }

    [Fact]
    public void A_budget_of_nothing_is_the_repositorys_own_and_with_no_why_there_is_no_why()
    {
        var cut = Render(Open(budget: 0, why: ""));

        Assert.Equal("Default", cut.FindAll("dl.facts dd")[0].TextContent);
        Assert.Empty(cut.FindAll(".why"));
    }

    [Theory]
    [InlineData("main", "Main tree", true)]
    [InlineData("after:t-1", "After t-1", true)]
    [InlineData("alongside", "Own worktree", true)]
    [InlineData("somewhere else", "somewhere else", false)]
    public void Where_it_would_run_is_short_and_a_known_place_has_its_caveat_as_a_tip(string where, string shown, bool caveat)
    {
        var dd = Render(Open(where: where)).FindAll("dl.facts dd")[1];

        Assert.Equal(shown, dd.FirstChild!.TextContent);
        Assert.Equal(caveat, dd.HasAttribute("data-tip"));
    }

    [Theory]
    [InlineData("main", true)]
    [InlineData("after:t-1", true)]
    [InlineData("alongside", false)]
    public void A_run_location_of_main_or_after_says_in_plain_sight_that_it_is_not_available_and_runs_now_in_its_own_worktree(string where, bool noted)
    {
        var cut = Render(Open(where: where));
        var dd = cut.FindAll("dl.facts dd")[1];

        var tags = dd.QuerySelectorAll("span.tag.unavailable");
        // Only the run location carries the note.
        Assert.Equal(tags.Length, cut.FindAll("span.tag.unavailable").Count);
        if (!noted)
        {
            Assert.Empty(tags);
            Assert.Equal(where == Desk.Alongside ? "Own worktree" : where, dd.TextContent);
            return;
        }

        var tag = Assert.Single(tags);
        Assert.Same(dd, tag.ParentElement);
        Assert.Same(tag, dd.LastChild);
    }

    [Fact]
    public void Approve_answers_approve_with_the_text_as_proposed_or_as_edited()
    {
        var answers = new List<(string? Option, string? Text)>();
        var cut = Render(Open(), answer: (option, text) =>
        {
            answers.Add((option, text));
            return Task.FromResult<string?>(null);
        });

        cut.Find("form").Submit();
        cut.Find("textarea").Input("A smaller thing");
        cut.Find("form").Submit();

        Assert.Equal([("approve", "Do the thing\nin full"), ("approve", "A smaller thing")], answers);
    }

    [Fact]
    public void Decline_answers_decline_with_no_text()
    {
        var answers = new List<(string? Option, string? Text)>();
        var cut = Render(Open(), answer: (option, text) =>
        {
            answers.Add((option, text));
            return Task.FromResult<string?>(null);
        });

        cut.Find("textarea").Input("edited but not wanted");
        cut.FindAll("form button")[1].Click();

        Assert.Equal([("decline", (string?)null)], answers);
    }

    private static ProposalWidget Waiting() => Open() with { State = ProposalState.Waiting, Waits = ["SAL-TK-5"] };

    private static ProposalWidget Held() => Open() with { State = ProposalState.Held, HeldWhy = "SAL-TK-5 was declined" };

    [Fact]
    public void A_waiting_proposal_that_may_not_be_answered_has_no_start_or_drop_buttons()
    {
        var cut = Render(Waiting(), canAnswer: false);

        Assert.Empty(cut.FindAll("header button"));
        Assert.DoesNotContain("Start now", cut.Markup);
    }

    [Fact]
    public void A_waiting_proposal_offers_start_now_and_drop_wait_in_its_header_while_its_body_is_folded()
    {
        var cut = Render(Waiting());

        Assert.Equal(["Start now", "Drop wait"], cut.FindAll("header button").Select(b => b.TextContent));
        Assert.DoesNotContain(cut.FindAll("details.fold button"), b => b.TextContent is "Start now" or "Drop wait");
        Assert.Null(cut.Find("details.fold").GetAttribute("open"));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public void Start_now_and_drop_wait_send_their_options(int button, bool start)
    {
        var answers = new List<(string? Option, string? Text)>();
        var cut = Render(Waiting(), answer: (o, text) =>
        {
            answers.Add((o, text));
            return Task.FromResult<string?>(null);
        });

        cut.FindAll("header button")[button].Click();

        Assert.Equal([(start ? Widgets.StartNow : Widgets.DropWait, (string?)null)], answers);
    }

    [Fact]
    public void A_held_proposal_has_start_now_and_drop_wait_once()
    {
        var cut = Render(Held());

        Assert.Equal(["Start now", "Drop wait"], cut.FindAll("button").Select(b => b.TextContent).Where(t => t is "Start now" or "Drop wait"));
    }

    [Fact]
    public void Approve_is_disabled_while_the_text_is_empty()
    {
        var cut = Render(Open());

        cut.Find("textarea").Input("   ");

        Assert.True(cut.FindAll("form button")[0].HasAttribute("disabled"));
        Assert.False(cut.FindAll("form button")[1].HasAttribute("disabled"));
    }

    [Fact]
    public void While_an_answer_is_awaited_both_buttons_are_off_and_a_second_submit_is_not_sent()
    {
        var gate = new TaskCompletionSource<string?>();
        var sent = 0;
        var cut = Render(Open(), answer: (_, _) =>
        {
            sent++;
            return gate.Task;
        });

        cut.Find("form").Submit();
        cut.Find("form").Submit();
        cut.FindAll("form button")[1].Click();

        Assert.Equal(1, sent);
        Assert.All(cut.FindAll("form button"), b => Assert.True(b.HasAttribute("disabled")));
        Assert.True(cut.Find("textarea").HasAttribute("disabled"));

        gate.SetResult(null);
        cut.WaitForAssertion(() => Assert.All(cut.FindAll("form button"), b => Assert.False(b.HasAttribute("disabled"))));
    }

    [Fact]
    public void A_refusal_is_shown_as_an_alert_and_as_text_and_the_form_stays()
    {
        var cut = Render(Open(), answer: (_, _) => Task.FromResult<string?>(Samples.Markup));

        cut.Find("form").Submit();

        cut.WaitForAssertion(() => Assert.Equal(Samples.Markup, cut.Find("p.banner.failed").TextContent));
        Assert.Equal("alert", cut.Find("p.banner.failed").GetAttribute("role"));
        Assert.Empty(cut.FindAll("script"));
        Assert.NotNull(cut.Find("form textarea"));
    }

    [Fact]
    public void An_approved_proposal_has_no_form_and_shows_the_task_it_started_and_what_it_was_asked()
    {
        var cut = Render(Open() with { State = ProposalState.Approved, TaskId = "20261126-0900-direct", Description = "Changed text" });

        Assert.NotNull(cut.Find("article.widget.proposal.approved"));
        Assert.Empty(cut.FindAll("form"));
        Assert.Empty(cut.FindAll("textarea"));
        Assert.Equal("Changed text", cut.Find(".description .markdown").TextContent.Trim());
        Assert.Equal("20261126-0900-direct", cut.Find("header code").TextContent);
        Assert.Contains("Approved", cut.Find("header").TextContent);
    }

    [Fact]
    public void A_proposal_turned_down_shows_its_note_and_no_form()
    {
        var cut = Render(Open() with { State = ProposalState.Declined, Note = "not now" });

        Assert.NotNull(cut.Find("article.widget.proposal.declined"));
        Assert.Empty(cut.FindAll("form"));
        Assert.Contains("not now", cut.Find("p.muted").TextContent);
        Assert.Empty(cut.FindAll("header code"));
        Assert.Contains("Declined", cut.Find("header").TextContent);
        Assert.Empty(Render(Open() with { State = ProposalState.Declined, Note = "" }).FindAll("p.muted"));
    }

    [Fact]
    public void An_open_proposal_that_may_not_be_answered_shows_its_text_and_no_form()
    {
        var cut = Render(Open(), canAnswer: false);

        Assert.Empty(cut.FindAll("form"));
        Assert.Equal("Do the thing", cut.Find(".description .first-line").TextContent);
        Assert.Contains("Waiting on you", cut.Find("header").TextContent);
    }

    [Fact]
    public void Nothing_is_rendered_as_markup()
    {
        var widget = new ProposalWidget(Samples.Markup, At, Samples.Markup, Samples.Markup, Samples.Markup, 1, Samples.Markup, Samples.Markup, ProposalState.Open, null, "");
        var open = Render(widget);
        var approved = Render(widget with { State = ProposalState.Approved, TaskId = Samples.Markup, Note = Samples.Markup });
        var declined = Render(widget with { State = ProposalState.Declined, Note = Samples.Markup });

        foreach (var cut in new[] { open, approved, declined })
        {
            Assert.Empty(cut.FindAll("script"));
            Assert.DoesNotContain(cut.FindAll("article b"), b => b.TextContent.Contains("bold", StringComparison.Ordinal));
            Assert.Contains("&lt;script&gt;", cut.Markup);
        }

        Assert.Equal(Samples.Markup, open.Find("p.fork").TextContent);
        Assert.Equal(Samples.Markup, open.Find("textarea").GetAttribute("value"));
        Assert.Equal(Samples.Markup, approved.Find("header code").TextContent);
    }

    [Fact]
    public void The_description_offered_is_the_proposals_once_and_what_the_person_typed_is_kept_when_the_same_proposal_is_drawn_again()
    {
        var cut = Render(Open());
        cut.Find("textarea").Input("mine");

        cut.Render(p => p.Add(x => x.Item, new ConversationItem("P1", Widget: Open(why: "changed why"))).Add(x => x.CanAnswer, true));

        Assert.Equal("mine", cut.Find("textarea").GetAttribute("value"));
        Assert.Contains("changed why", cut.Find(".why").TextContent);

        cut.Render(p => p.Add(x => x.Item, new ConversationItem("P2", Widget: Open(description: "second"))).Add(x => x.CanAnswer, true));

        Assert.Equal("second", cut.Find("textarea").GetAttribute("value"));
    }

    [Fact]
    public void Without_an_answer_to_call_nothing_happens_on_approve()
    {
        var cut = Render<ProposalView>(p => p.Add(x => x.Item, new ConversationItem("P1", Widget: Open())).Add(x => x.CanAnswer, true));

        cut.Find("form").Submit();
        cut.FindAll("form button")[1].Click();

        Assert.Empty(cut.FindAll("p.banner"));
    }
}

public class ProposalInConversationTests : PlaneContext
{
    private static readonly DateTimeOffset Stamp = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    private IRenderedComponent<ConversationView> View(Conversation conversation, ITaskCommands? commands = null)
    {
        Services.AddSingleton<IWorldFeed>(new OneConversationFeed(conversation));
        var node = new WorldNode { Id = "r/@desk", Kind = NodeKind.Desk, Label = "Desk", Repository = "r", MayBeTalkedTo = true };
        return Render<ConversationView>(p =>
        {
            p.Add(x => x.Id, node.Id).Add(x => x.Node, node);
            if (commands is not null)
            {
                p.Add(x => x.Commands, commands);
            }
        });
    }

    private static ProposalWidget Proposal(string name, ProposalState state = ProposalState.Open) =>
        new("Desk", Stamp, name, "d", "direct", 0, "alongside", "", state, null, "");

    [Fact]
    public void An_open_proposal_is_an_open_card_with_its_name_and_a_decided_one_is_not()
    {
        var cut = View(new Conversation([
            new ConversationItem("m1", new WorldMessage("you", "hello", Stamp, true)),
            new ConversationItem("P1", Widget: Proposal("Fix the login")),
            new ConversationItem("P2", Widget: Proposal("Already done", ProposalState.Approved)),
            new ConversationItem("P3", Widget: Proposal("Turned down", ProposalState.Declined)),
        ]));

        var open = Assert.Single(cut.FindAll("[data-open-action]"));
        Assert.Equal("P1", open.GetAttribute("data-item"));
        Assert.Contains("Fix the login", open.TextContent);
        Assert.Equal(3, cut.FindAll("li.holds-widget").Count);
        Assert.NotNull(cut.Find("li[data-item=P1] article.widget.proposal.open"));
    }

    [Fact]
    public void A_proposal_in_a_conversation_with_no_commands_cannot_be_answered()
    {
        var cut = View(new Conversation([new ConversationItem("P1", Widget: Proposal("x"))]));

        Assert.Empty(cut.FindAll("article.proposal form"));
        Assert.NotNull(cut.Find("article.proposal .description"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_waiting_or_held_proposal_draws_its_buttons_only_on_a_page_that_may_write(bool mayWrite)
    {
        var cut = View(new Conversation([
            new ConversationItem("P1", Widget: Proposal("a", ProposalState.Waiting)),
            new ConversationItem("P2", Widget: Proposal("b", ProposalState.Held)),
        ]), mayWrite ? new AnswerRecorder() : null);

        var expected = mayWrite ? 2 : 0;
        Assert.Equal(expected, Regex.Matches(cut.Markup, "Start now").Count);
        Assert.Equal(expected, Regex.Matches(cut.Markup, "Drop wait").Count);
    }

    [Fact]
    public void Starting_a_waiting_proposal_in_the_conversation_asks_the_commands_to_answer_that_item()
    {
        var commands = new AnswerRecorder();
        var cut = View(new Conversation([new ConversationItem("P1", Widget: Proposal("x", ProposalState.Waiting))]), commands);

        cut.FindAll("article.proposal button").Single(b => b.TextContent.Contains("Start now")).Click();

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "P1", Widgets.StartNow, (string?)null)], commands.Answers));
    }

    [Fact]
    public void Approving_in_the_conversation_asks_the_commands_to_answer_that_item_with_approve_and_the_text()
    {
        var commands = new AnswerRecorder();
        var cut = View(new Conversation([new ConversationItem("P1", Widget: Proposal("x"))]), commands);

        cut.Find("article.proposal textarea").Input("new words");
        cut.Find("article.proposal form").Submit();

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "P1", "approve", "new words")], commands.Answers));
    }

    [Fact]
    public void A_refusal_from_the_commands_is_shown_on_the_proposal()
    {
        var commands = new AnswerRecorder { Reply = new CommandOutcome(false, "nope, no") };
        var cut = View(new Conversation([new ConversationItem("P1", Widget: Proposal("x"))]), commands);

        cut.Find("article.proposal form").Submit();

        cut.WaitForAssertion(() => Assert.Equal("nope, no", cut.Find("article.proposal p.banner.failed").TextContent));
    }

    private sealed class AnswerRecorder : ITaskCommands
    {
        public List<(string Node, string Item, string? Option, string? Text)> Answers { get; } = [];

        public CommandOutcome Reply { get; set; } = new(true, "");

        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Task.FromResult(Reply);

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Task.FromResult(Reply);

        public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(Reply);

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(Reply);

        public Task<CommandOutcome> SendAsync(string nodeId, string text) => Task.FromResult(Reply);

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text)
        {
            Answers.Add((nodeId, itemId, option, text));
            return Task.FromResult(Reply);
        }
    }
}

public class AssembledProposalViewTests : BunitContext
{
    private static readonly DateTimeOffset At = new(2026, 11, 28, 9, 0, 0, TimeSpan.Zero);

    private static readonly SalonConfig Config = SalonJson.ParseConfig("""
        {
          "provider": "claude-code",
          "models": { "cheap": "m-small", "strong": "m-mid", "verifier": "m-big" },
          "checks": { "build": "make", "test": "make test" },
          "scopes": { "code": { "paths": ["src/**", "tests/**"] }, "docs": { "paths": ["notes/**"] } }
        }
        """, new RegisteredProviders([]));

    private static Workflow Built(string id = Assembly.Id) => Assembly.Build("""
        { "steps": [
          { "id": "make", "step": "implement", "model": "strong", "territories": ["code", "docs"] },
          { "id": "check", "step": "check" },
          { "id": "review", "step": "review", "model": "verifier", "verifies": ["make"] },
          { "id": "approve", "step": "approve" } ],
          "loops": [ { "from": "check", "backTo": "make", "limit": 3 } ] }
        """, Config, id).Workflow!;

    private IRenderedComponent<ProposalView> Render(Workflow? assembled, string workflow = Assembly.Id, ProposalState state = ProposalState.Open) =>
        Render<ProposalView>(p => p
            .Add(x => x.Item, new ConversationItem("P1", Widget: new ProposalWidget("Desk", At, "Fix it", "d", workflow, 0, "alongside", "", state, null, "", assembled)))
            .Add(x => x.CanAnswer, true));

    private static string[] Words(AngleSharp.Dom.IElement element) =>
        [.. element.Children.Select(c => c.TextContent.Trim())];

    // The workflow's line as it is seen or, without what is hidden from a screen reader, as it is read out.
    private static string Line(IRenderedComponent<ProposalView> cut, bool spoken = false)
    {
        var line = (AngleSharp.Dom.IElement)cut.Find("p.flow").Clone();
        foreach (var unheard in spoken ? line.QuerySelectorAll("[aria-hidden=true]").ToArray() : [])
        {
            unheard.Remove();
        }

        return Plain(line.TextContent);
    }

    [Fact]
    public void A_proposal_that_builds_steps_of_a_plan_names_them_and_one_that_builds_none_does_not()
    {
        var builds = Render<ProposalView>(p => p
            .Add(x => x.Item, new ConversationItem("P1", Widget: new ProposalWidget("Desk", At, "Fix it", "d", "direct", 0, "alongside", "", ProposalState.Open, null, "", Builds: ["SAL-PL-3a", "SAL-PL-3b"])))
            .Add(x => x.CanAnswer, true));

        var fact = Assert.Single(builds.FindAll("dl.facts > div"), d => d.QuerySelector("dt")!.TextContent == "Builds");
        Assert.Equal("SAL-PL-3a, SAL-PL-3b", fact.QuerySelector("dd")!.TextContent);
        Assert.DoesNotContain(Render(null, "direct").FindAll("dt"), dt => dt.TextContent == "Builds");
    }

    [Fact]
    public void A_proposal_that_rewrites_a_plan_names_it_and_one_that_rewrites_none_does_not()
    {
        var rewrites = Render<ProposalView>(p => p
            .Add(x => x.Item, new ConversationItem("P1", Widget: new ProposalWidget("Desk", At, "Plan it", "d", "plan", 0, "alongside", "", ProposalState.Open, null, "", Rewrites: "SAL-PL-3")))
            .Add(x => x.CanAnswer, true));

        var fact = Assert.Single(rewrites.FindAll("dl.facts > div"), d => d.QuerySelector("dt")!.TextContent == "Rewrites");
        Assert.Equal("SAL-PL-3", fact.QuerySelector("dd")!.TextContent);
        Assert.DoesNotContain(Render(null, "plan").FindAll("dt"), dt => dt.TextContent == "Rewrites");
    }

    [Fact]
    public void An_assembled_workflow_is_shown_as_its_steps_in_order_with_level_territories_and_checks()
    {
        var cut = Render(Built());

        var steps = cut.FindAll("ol.assembled > li");
        Assert.Equal(4, steps.Count);
        Assert.Equal(["make", "implement", "strong", "code, docs"], Words(steps[0]));
        Assert.Equal(["check", "build", "test"], Words(steps[1]));
        Assert.Equal(["review", "verifier"], Words(steps[2]));
        Assert.Equal(["approve"], Words(steps[3]));
        Assert.Equal("src/**, tests/**, notes/**", steps[0].QuerySelectorAll(".tag")[1].GetAttribute("data-tip"));
        var loop = Assert.Single(cut.FindAll("ul.loops > li"));
        Assert.Equal("check → make ×3", loop.TextContent.Trim());
        Assert.Equal("When check fails, back to make, at most 3 times", loop.GetAttribute("data-tip"));
        Assert.DoesNotContain(cut.FindAll("dt"), dt => dt.TextContent == "Workflow");
        // No step holds a right, so there is no right mark, no list of them and no web line.
        Assert.Empty(cut.FindAll("ul.rights, .tag.right"));
        Assert.Empty(cut.FindAll("p.banner"));
    }

    [Fact]
    public void A_workflow_known_only_by_name_is_named_and_no_more()
    {
        var cut = Render(null, "reviewed");

        Assert.Equal("Workflow: reviewed", Line(cut));
        Assert.Empty(cut.FindAll(".assembled"));
        Assert.Empty(cut.FindAll("ul.rights, .tag.right"));
    }

    [Fact]
    public void A_named_workflow_is_given_under_the_proposals_name_with_its_steps_in_order_and_its_arrows_are_not_read_out()
    {
        var cut = Render<ProposalView>(p => p
            .Add(x => x.Item, new ConversationItem("P1", Widget: new ProposalWidget("Desk", At, "Fix it", "d", "reviewed", 0, "alongside", "", ProposalState.Open, null, "", Named: Built("reviewed"))))
            .Add(x => x.CanAnswer, true));

        Assert.Equal("Workflow: reviewed: make → check → review → approve", Line(cut));
        Assert.Equal("Workflow: reviewed: make check review approve", Line(cut, spoken: true));
        var line = cut.Find("p.flow");
        Assert.Equal("reviewed", line.QuerySelector("strong")!.TextContent);
        Assert.True(line.PreviousElementSibling!.ClassList.Contains("fork"));
        Assert.Null(line.Closest("details.proposal-details"));
    }

    [Theory]
    [InlineData(ProposalState.Open)]
    [InlineData(ProposalState.Waiting)]
    [InlineData(ProposalState.Held)]
    [InlineData(ProposalState.Approved)]
    [InlineData(ProposalState.Declined)]
    [InlineData(ProposalState.Withdrawn)]
    public void An_assembled_workflow_says_so_with_its_steps_outside_Details_in_every_state(ProposalState state)
    {
        var cut = Render(Built(), state: state);

        Assert.Equal("Workflow: Assembled for this task: make → check → review → approve", Line(cut));
        Assert.Null(cut.Find("p.flow").Closest("details.proposal-details"));
    }

    private static Workflow Choosing(string? effort) => new()
    {
        Id = "reviewed",
        Steps = [new Step { Id = "make", Kind = StepKind.Author, Assignment = new ModelChoice("strong", "claude", "claude-x", 2, effort) }],
    };

    [Theory]
    [InlineData("high", " high")]
    [InlineData(null, "")]
    public void An_assembled_workflow_shows_the_effort_of_a_step_only_where_one_is_set(string? effort, string shown)
    {
        var cut = Render(Choosing(effort));

        Assert.Equal($"claude / claude-x ×2{shown}", cut.Find("ol.assembled .tag").TextContent.Trim());
    }

    [Theory]
    [InlineData("high", " high")]
    [InlineData(null, "")]
    public void A_named_workflow_shows_the_effort_of_a_step_only_where_one_is_set(string? effort, string shown)
    {
        var cut = Render<ProposalView>(p => p
            .Add(x => x.Item, new ConversationItem("P1", Widget: new ProposalWidget("Desk", At, "Fix it", "d", "reviewed", 0, "alongside", "", ProposalState.Open, null, "", Named: Choosing(effort))))
            .Add(x => x.CanAnswer, true));

        var fact = cut.FindAll(".facts > div").Single(d => d.QuerySelector("dt")!.TextContent == "make");
        Assert.Equal($"claude / claude-x ×2{shown}", fact.QuerySelector("dd")!.TextContent.Trim());
    }

    private static Workflow WithRight(string rightJson, bool offerAny = true)
    {
        var built = Build(rightJson, offerAny);
        return built.Workflow ?? throw new InvalidOperationException(string.Join("; ", built.Problems));
    }

    private static Assembled Build(string rightJson, bool offerAny) => Assembly.Build($$"""
        { "steps": [
          { "id": "make", "step": "implement", "model": "strong", "territories": ["docs"], "rights": [ {{rightJson}} ] },
          { "id": "check", "step": "check" },
          { "id": "review", "step": "review", "model": "verifier", "verifies": ["make"] },
          { "id": "approve", "step": "approve" } ] }
        """, Config with { Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["github.com", "example.org"], Any = offerAny } } }, Assembly.Id);

    private static string Plain(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ").Trim();

    [Fact]
    public void An_assembled_step_shows_each_right_it_would_hold_with_its_hosts()
    {
        var cut = Render(WithRight("""{ "name": "web-read", "hosts": ["github.com", "example.org"] }"""));

        var tag = Assert.Single(cut.FindAll("ol.assembled > li")[0].QuerySelectorAll(".tag.right"));
        Assert.Equal("web-read: github.com, example.org", tag.TextContent.Trim());
        Assert.Empty(cut.FindAll("ol.assembled > li")[2].QuerySelectorAll(".tag.right"));
    }

    [Fact]
    public void An_assembled_workflows_rights_and_web_line_are_in_sight_and_its_steps_are_behind_Details()
    {
        var cut = Render(WithRight("""{ "name": "web-read", "hosts": ["github.com", "example.org"] }"""));

        var item = Assert.Single(cut.FindAll("ul.rights > li"));
        Assert.Equal(["make", "web-read: github.com, example.org"], Words(item));
        Assert.Null(item.Closest("details.proposal-details"));
        Assert.NotNull(Assert.Single(cut.FindAll("ol.assembled")).Closest("details.proposal-details"));

        var wide = Render(WithRight("""{ "name": "web-read", "any": true }"""));

        Assert.Null(wide.Find("p.banner").Closest("details.proposal-details"));

        // Answered, the steps stand unfolded with their rights, which are not listed a second time.
        var answered = Render(WithRight("""{ "name": "web-read", "any": true }"""), state: ProposalState.Approved);

        Assert.Empty(answered.FindAll("ul.rights"));
    }

    [Fact]
    public void A_right_for_any_host_says_in_plain_words_that_the_step_can_read_the_whole_web()
    {
        var cut = Render(WithRight("""{ "name": "web-read", "any": true }"""));

        Assert.Equal("web-read: any host", cut.Find("ol.assembled .tag.right").TextContent.Trim());
        Assert.Single(cut.FindAll("p.banner"));
    }

    [Fact]
    public void A_named_workflow_shows_the_rights_its_steps_hold_and_the_web_line_for_any()
    {
        var named = new Workflow
        {
            Id = "research",
            Steps =
            [
                new Step { Id = "read", Kind = StepKind.Author, Role = "x", Model = "strong", WriteScope = ["notes/**"], Rights = [new StepRight { Name = "web-read", Hosts = ["github.com"] }] },
                new Step { Id = "approve", Kind = StepKind.HumanGate, Role = "" },
            ],
        };
        var widget = new ProposalWidget("Desk", At, "Read", "d", "research", 0, "alongside", "", ProposalState.Open, null, "", null, named);

        var cut = Render<ProposalView>(p => p.Add(x => x.Item, new ConversationItem("P1", Widget: widget)).Add(x => x.CanAnswer, true));

        var item = Assert.Single(cut.FindAll("ul.rights > li"));
        Assert.Equal(["read", "web-read: github.com"], [.. item.Children.Select(c => c.TextContent.Trim())]);
        Assert.Empty(cut.FindAll("p.banner"));

        var open = new ProposalWidget("Desk", At, "Read", "d", "research", 0, "alongside", "", ProposalState.Open, null, "", null,
            named with { Steps = [named.Steps[0] with { Rights = [new StepRight { Name = "web-read", Any = true }] }, named.Steps[1]] });
        var wide = Render<ProposalView>(p => p.Add(x => x.Item, new ConversationItem("P1", Widget: open)).Add(x => x.CanAnswer, true));

        Assert.Single(wide.FindAll("p.banner"));
    }

    [Fact]
    public void What_was_assembled_is_shown_as_steps_whatever_it_is_called()
    {
        var cut = Render(Built("reviewed"), "reviewed");

        Assert.Equal(4, cut.FindAll("ol.assembled > li").Count);
        Assert.DoesNotContain(cut.FindAll("dt"), dt => dt.TextContent == "Workflow");
    }

    [Fact]
    public void A_step_that_is_not_the_librarys_as_it_stands_is_shown_by_its_kind_and_its_patterns()
    {
        var own = Built() with
        {
            Steps =
            [
                new Step { Id = "make", Kind = StepKind.Author, Library = "implement", Role = "Do as you like.", Model = "strong", WriteScope = ["lib/**", "bin/**"] },
                new Step { Id = "second", Kind = StepKind.Author, Role = "x", Model = "strong", WriteScope = ["src/**"] },
                new Step { Id = "review", Kind = StepKind.Verify, Library = "approve", Role = "", Model = "cheap", Verifies = ["make", "second"] },
            ],
            Loops = [],
        };

        var steps = Render(own).FindAll("ol.assembled > li");

        Assert.Equal(["make", "Author", "strong", "lib/**", "bin/**"], Words(steps[0]));
        Assert.Equal(["second", "Author", "strong", "src/**"], Words(steps[1]));
        Assert.Equal(["review", "Verify", "cheap", "of make, second"], Words(steps[2]));
        Assert.Empty(Render(own).FindAll("ul.loops"));
    }

    [Fact]
    public void A_steps_inputs_and_a_gate_that_goes_to_the_desk_are_shown()
    {
        var built = Assembly.Build("""
            { "steps": [
              { "id": "make", "step": "implement-contained", "model": "strong", "territories": ["code"] },
              { "id": "check", "step": "check" },
              { "id": "confirm", "step": "confirm", "model": "verifier", "verifies": ["make"], "inputs": ["make"] },
              { "id": "first", "step": "approve", "goesTo": "desk" },
              { "id": "approve", "step": "approve", "goesTo": "user" } ] }
            """, Config, Assembly.Id);
        Assert.Empty(built.Problems);

        var steps = Render(built.Workflow).FindAll("ol.assembled > li");

        Assert.Equal(["confirm", "verifier", "from make"], Words(steps[2]));
        Assert.Equal(["first", "approve", "Desk"], Words(steps[3]));
        Assert.Equal(["approve"], Words(steps[4]));
    }

    [Fact]
    public void Nothing_of_an_assembled_workflow_is_drawn_as_markup()
    {
        var hostile = Built() with
        {
            Steps = [new Step { Id = Samples.Markup, Kind = StepKind.Author, Library = Samples.Markup, Model = Samples.Markup, WriteScope = [Samples.Markup], Territories = [Samples.Markup], Checks = [Samples.Markup], Verifies = [Samples.Markup] }],
            Loops = [new Loop(Samples.Markup, Samples.Markup, 1)],
        };

        var cut = Render(hostile);

        Assert.Empty(cut.FindAll(".assembled script, .assembled b, .assembled a, .assembled img"));
        Assert.Equal(Samples.Markup, cut.Find("ol.assembled .step-id").TextContent);
        Assert.Contains(Samples.Markup, cut.Find("ul.loops li").TextContent);
    }
}
