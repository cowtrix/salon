using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Pages;
using Salon.UI.World;
using Salon.UI.World.Widgets;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>A component a test puts in the table: it shows what it was given.</summary>
public sealed class TestWidget : ComponentBase
{
    [Parameter]
    public ConversationItem Item { get; set; } = default!;

    [Parameter]
    public bool CanAnswer { get; set; }

    [Parameter]
    public AnswerWidget? Answer { get; set; }

    [Parameter]
    public bool Expanded { get; set; }

    [Parameter]
    public EventCallback<bool> OnExpand { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "p");
        builder.AddAttribute(1, "class", "test-widget");
        builder.AddAttribute(2, "data-item", Item.Id);
        builder.AddAttribute(3, "data-can-answer", CanAnswer ? "yes" : "no");
        builder.AddContent(4, $"drawn by the test: {Item.Widget!.Tool}");
        builder.CloseElement();
    }
}

internal static class Source
{
    public static readonly string UI = Path.Combine(FindRoot(), "src", "Salon.UI");

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Salon.slnx")))
        {
            dir = dir.Parent;
        }

        return dir.FullName;
    }

    public static IEnumerable<string> Files(params string[] extensions) =>
        Directory.EnumerateFiles(UI, "*", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .Where(f => extensions.Contains(Path.GetExtension(f)));
}

/// <summary>The conversation in the column: docked beneath the detail, newest at the bottom, with the widgets agents raise.</summary>
public class ChatTests : PlaneContext
{
    private const string Desk = "demo/@desk";
    private const string Chat = "./_content/Salon.UI/chat.js";

    public ChatTests() => Open("questions");

    private string Agent => World.World.Nodes.Single(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id;

    private string TaskNode => World.World.Nodes.Single(n => n.Kind == NodeKind.Task).Id;

    private IRenderedComponent<ConversationView> View(string id, ITaskCommands? commands = null, bool talk = true, bool withCommands = true, WidgetTable? table = null)
    {
        var node = World.World.Find(id)! with { MayBeTalkedTo = talk };
        return Render<ConversationView>(p =>
        {
            p.Add(x => x.Id, id).Add(x => x.Node, node);
            if (withCommands)
            {
                p.Add(x => x.Commands, commands ?? World);
            }

            if (table is not null)
            {
                p.Add(x => x.Table, table);
            }
        });
    }

    private IRenderedComponent<TasksPage> List(ITaskCommands? commands = null)
    {
        WithCommands(commands);
        return RenderList();
    }

    private async Task Select(IRenderedComponent<TasksPage> cut, string id)
    {
        await cut.InvokeAsync(() => Session.Select(id));
        cut.WaitForAssertion(() => Assert.Equal(id, Session.Selected));
    }

    private static AngleSharp.Dom.IElement Column(IRenderedComponent<TasksPage> cut) => cut.Find("aside.column");

    private static AngleSharp.Dom.IElement Li(IRenderedComponent<ConversationView> cut, string item) => cut.Find($"li[data-item={item}]");

    private static void Expand(IRenderedComponent<ConversationView> cut, string item) => cut.Find($"li[data-item={item}] button.thread-toggle").Click();

    private T Widget<T>(string conversation, string item) where T : Widget =>
        Assert.IsType<T>(World.Conversation(conversation)!.Items.Single(i => i.Id == item).Widget);

    private static IRenderedComponent<AskView> RenderAsk(BunitContext context, AskWidget ask, bool canAnswer = true, bool expanded = true, AnswerWidget? answer = null) =>
        context.Render<AskView>(p => p
            .Add(x => x.Item, new ConversationItem("x", Widget: ask))
            .Add(x => x.CanAnswer, canAnswer)
            .Add(x => x.Expanded, expanded)
            .Add(x => x.Answer, answer ?? ((_, _) => Task.FromResult<string?>(null))));

    private static IRenderedComponent<ChooseView> RenderChoose(BunitContext context, ChooseWidget choose, bool canAnswer = true, AnswerWidget? answer = null) =>
        context.Render<ChooseView>(p => p
            .Add(x => x.Item, new ConversationItem("x", Widget: choose))
            .Add(x => x.CanAnswer, canAnswer)
            .Add(x => x.Answer, answer ?? ((_, _) => Task.FromResult<string?>(null))));

    // B1

    [Fact]
    public async Task With_a_conversation_the_column_is_in_two_parts_and_the_conversation_is_docked_outside_the_detail()
    {
        var cut = List();

        foreach (var id in new[] { Agent, Desk })
        {
            await Select(cut, id);

            var column = Column(cut);
            Assert.Contains("has-chat", column.ClassList);
            var detail = Assert.Single(column.QuerySelectorAll(".column > .column-detail"));
            var docked = Assert.Single(column.QuerySelectorAll("section.conversation.docked"));
            Assert.Null(docked.Closest(".column-detail"));
            Assert.Equal(column, docked.Closest("aside.column"));
            Assert.Empty(detail.QuerySelectorAll("section.conversation"));
            Assert.NotNull(detail.QuerySelector(".column-head"));
        }
    }

    [Fact]
    public async Task The_box_is_in_the_docked_part_however_long_the_detail_of_a_task_is()
    {
        var cut = List();
        await Select(cut, TaskNode);

        var column = Column(cut);
        var detail = column.QuerySelector(".column-detail")!;
        Assert.NotNull(detail.QuerySelector("a.full-width"));
        Assert.NotEmpty(detail.QuerySelectorAll("[role=tab]"));
        var form = column.QuerySelector("section.conversation.docked > form.say")!;
        Assert.Null(form.Closest(".column-detail"));
        Assert.NotNull(form.QuerySelector("textarea[data-enter-sends]"));
        Assert.Equal($"With {Session.Children(TaskNode).First(n => n.MayBeTalkedTo).Label}", column.QuerySelector("p.chat-with")!.TextContent);
        Assert.Empty(detail.QuerySelectorAll("form.say, textarea"));
    }

    [Fact]
    public async Task A_check_a_gate_and_a_board_have_no_docked_conversation()
    {
        var cut = List();
        var check = World.World.Nodes.First(n => n.Kind == NodeKind.Check).Id;
        var gate = World.World.Nodes.First(n => n.Kind == NodeKind.Gate).Id;

        foreach (var id in new[] { check, gate })
        {
            await Select(cut, id);

            Assert.DoesNotContain("has-chat", Column(cut).ClassList);
            Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, .docked"));
            Assert.Empty(Column(cut).QuerySelectorAll("form.say"));
        }
    }

    // B2

    [Fact]
    public void Items_are_in_the_order_of_the_feed_with_the_newest_last()
    {
        var cut = View(Agent);

        string[] Shown() => [.. cut.FindAll(".said-scroll > ol.said > li").Select(li => li.GetAttribute("data-item") ?? $"m:{li.QuerySelector("p")!.TextContent}")];
        string[] Expected() => [.. World.Conversation(Agent)!.Items.Select(i => i.Widget is not null ? i.Id : $"m:{i.Message!.Text}")];
        Assert.Equal(Expected(), Shown());
        Assert.Equal(4, Shown().Length);

        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start.AddSeconds(4));
        cut.Render();

        Assert.Equal(Expected(), Shown());
        Assert.Equal(5, Shown().Length);
        Assert.Equal("w5", Shown()[^1]);
    }

    [Fact]
    public void The_stylesheet_anchors_the_list_at_its_end_and_gives_the_docked_list_its_own_scroll()
    {
        var css = File.ReadAllText(Path.Combine(Source.UI, "wwwroot", "salon.css"));
        var part = css[css.IndexOf("/* The conversation: newest at the bottom", StringComparison.Ordinal)..];

        Assert.Matches(new Regex(@"\.conversation \.said-scroll \{[^}]*flex-direction: column-reverse"), part);
        Assert.Matches(new Regex(@"\.conversation\.docked \.said-scroll \{[^}]*overflow-y: auto"), part);
    }

    // B3

    [Fact]
    public void Only_the_conversations_own_box_sends_on_enter_and_a_thread_or_something_else_does_not()
    {
        var cut = View(Agent);
        Expand(cut, "w2");

        Assert.Single(cut.FindAll("textarea[data-enter-sends]"));
        Assert.NotNull(cut.Find("section.conversation > form.say textarea[data-enter-sends]"));
        Assert.Equal(2, cut.FindAll("li.holds-widget textarea").Count);
        Assert.All(cut.FindAll("li.holds-widget textarea"), box => Assert.False(box.HasAttribute("data-enter-sends")));
    }

    [Fact]
    public void The_script_sends_on_enter_without_shift_or_composing_and_tells_when_the_list_is_scrolled_up()
    {
        var js = File.ReadAllText(Path.Combine(Source.UI, "wwwroot", "chat.js"));

        Assert.Contains("e.key === 'Enter' && !e.shiftKey && !e.isComposing", js);
        Assert.Contains("box.hasAttribute('data-enter-sends')", js);
        Assert.Contains("e.preventDefault()", js);
        Assert.Contains("box.form?.requestSubmit()", js);
        Assert.Contains("classList.toggle('scrolled-up'", js);
        Assert.Contains("closest('[data-jump]')", js);
        Assert.Contains("list.scrollTop = 0", js);
    }

    [Fact]
    public void The_script_tells_scrolled_up_by_a_negative_position_starts_a_section_once_and_sends_only_what_is_not_blank()
    {
        var js = File.ReadAllText(Path.Combine(Source.UI, "wwwroot", "chat.js"));

        Assert.Contains("list.scrollTop < -40", js);
        Assert.DoesNotContain("scrollTop >", js);
        Assert.Matches(new Regex(@"if \(!section \|\| started\.has\(section\)\) \{\s*return;\s*\}\s*started\.add\(section\);"), js);
        Assert.Matches(new Regex(@"if \(box\.value\.trim\(\)\.length > 0\) \{\s*box\.form\?\.requestSubmit\(\);\s*\}"), js);
    }

    [Fact]
    public async Task A_refused_send_keeps_the_text_and_shows_why_and_a_send_that_is_taken_clears_it()
    {
        var commands = new FakeCommands { Answer = new CommandOutcome(false, Samples.Markup) };
        var cut = View(Desk, commands);

        cut.Find("section.conversation > form.say textarea").Input("hello");
        cut.Find("section.conversation > form.say").Submit();

        cut.WaitForAssertion(() => Assert.Equal(Samples.Markup, cut.Find("p.banner.failed").TextContent));
        Assert.Equal([(Desk, "hello")], commands.Sent);
        Assert.Equal("hello", cut.Find("section.conversation > form.say textarea").GetAttribute("value"));

        commands.Answer = new CommandOutcome(true, "");
        cut.Find("section.conversation > form.say").Submit();

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("p.banner.failed")));
        Assert.Equal("", cut.Find("section.conversation > form.say textarea").GetAttribute("value") ?? "");
        Assert.Equal(2, commands.Sent.Count);
        await Task.CompletedTask;
    }

    [Fact]
    public async Task The_script_is_imported_once_for_each_conversation_and_started_with_its_section()
    {
        var cut = List();
        int Imports() => Script.Imports.Count(i => i == Chat);

        Assert.Equal((1, 1), (Imports(), Script.Of("start").Count()));
        Assert.IsType<ElementReference>(Assert.Single(Script.Of("start").First()));

        await Select(cut, Agent);

        cut.WaitForAssertion(() => Assert.Equal((2, 2), (Imports(), Script.Of("start").Count())));

        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start.AddSeconds(10));
        cut.WaitForAssertion(() => Assert.Equal(4, cut.FindAll("li[data-item]").Count));
        Assert.Equal((2, 2), (Imports(), Script.Of("start").Count()));
    }

    // C1

    [Fact]
    public void A_thread_shows_its_question_what_it_blocks_its_state_and_how_many_replies_it_has()
    {
        var one = World.Ask(Agent, "implement", "One reply?", "Why.", "the build");
        World.Reply(Agent, one, "you", "Yes.", mine: true);
        World.Show();
        var cut = View(Agent);

        var open = Widget<AskWidget>(Agent, "w2");
        var article = Li(cut, "w2").QuerySelector("article.widget.ask.open")!;
        Assert.Equal(open.Question, article.QuerySelector(".ask-question")!.TextContent);
        Assert.Contains(open.Blocks, article.QuerySelector(".blocks")!.TextContent);
        Assert.Contains("open", article.QuerySelector("header")!.TextContent);
        Assert.Contains("No replies yet", article.QuerySelector("button.thread-toggle")!.TextContent);
        Assert.Contains("1 reply", Li(cut, one).QuerySelector("button.thread-toggle")!.TextContent);
        Assert.Contains("2 replies", Li(cut, "w3").QuerySelector("button.thread-toggle")!.TextContent);
        Assert.Contains("answered", Li(cut, "w3").QuerySelector("header")!.TextContent);
        Assert.NotNull(Li(cut, "w3").QuerySelector("article.widget.ask.answered"));
    }

    [Fact]
    public void A_collapsed_thread_shows_no_replies_background_or_box_and_the_toggle_opens_and_closes_it()
    {
        var cut = View(Agent);
        var thread = Widget<AskWidget>(Agent, "w3");

        Assert.Equal("false", Li(cut, "w3").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));
        Assert.Empty(Li(cut, "w3").QuerySelectorAll(".thread, ol.said, .background, textarea"));
        Assert.DoesNotContain(thread.Background, Li(cut, "w3").TextContent);

        Expand(cut, "w3");

        Assert.Equal("true", Li(cut, "w3").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));
        Assert.Equal(thread.Background, Li(cut, "w3").QuerySelector(".background")!.TextContent);
        Assert.Equal(thread.Replies.Select(r => r.Text), Li(cut, "w3").QuerySelectorAll(".thread ol.said li p").Select(p => p.TextContent));
        Assert.Equal("false", Li(cut, "w2").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));

        Expand(cut, "w3");

        Assert.Equal("false", Li(cut, "w3").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));
        Assert.Empty(Li(cut, "w3").QuerySelectorAll(".thread"));
    }

    [Fact]
    public void A_reply_box_is_there_only_when_the_thread_is_open_and_can_be_answered()
    {
        var cut = View(Agent);
        Expand(cut, "w2");
        Expand(cut, "w3");

        Assert.Single(Li(cut, "w2").QuerySelectorAll(".thread form.say textarea"));
        Assert.Equal("Reply", Li(cut, "w2").QuerySelector(".thread form.say button")!.TextContent);
        Assert.Empty(Li(cut, "w3").QuerySelectorAll("form, textarea"));

        var open = new AskWidget("a", MockWorld.Start, "Q?", "Why.", "", AskState.Open, []);
        Assert.Empty(RenderAsk(this, open, canAnswer: false).FindAll("form, textarea"));
        Assert.Single(RenderAsk(this, open).FindAll("form textarea"));
        Assert.Empty(RenderAsk(this, open with { State = AskState.Withdrawn }).FindAll("form, textarea"));
        Assert.Empty(RenderAsk(this, open with { State = AskState.Answered }).FindAll("form, textarea"));
        Assert.NotNull(RenderAsk(this, open with { State = AskState.Withdrawn }).Find("article.widget.ask.withdrawn"));
        Assert.Contains("withdrawn", RenderAsk(this, open with { State = AskState.Withdrawn }).Find("header").TextContent);
    }

    [Fact]
    public void Replying_sends_the_words_to_the_node_and_item_with_no_option_and_clears_the_box()
    {
        var commands = new FakeCommands();
        var cut = View(Agent, commands);
        Expand(cut, "w2");

        Assert.True(Li(cut, "w2").QuerySelector(".thread form.say button")!.HasAttribute("disabled"));
        Li(cut, "w2").QuerySelector(".thread textarea")!.Input("Skip it");
        Li(cut, "w2").QuerySelector(".thread form.say")!.Submit();

        Assert.Equal([(Agent, "w2", (string?)null, (string?)"Skip it")], commands.Answered);
        Assert.Equal("", Li(cut, "w2").QuerySelector(".thread textarea")!.GetAttribute("value") ?? "");
        Assert.Empty(Li(cut, "w2").QuerySelectorAll("p.banner"));
    }

    [Fact]
    public void A_reply_the_host_refuses_is_shown_as_text_and_stays_in_the_box()
    {
        var commands = new FakeCommands { Answer = new CommandOutcome(false, Samples.Markup) };
        var cut = View(Agent, commands);
        Expand(cut, "w2");

        Li(cut, "w2").QuerySelector(".thread textarea")!.Input("Skip it");
        Li(cut, "w2").QuerySelector(".thread form.say")!.Submit();

        Assert.Equal(Samples.Markup, Li(cut, "w2").QuerySelector("p.banner.failed")!.TextContent);
        Assert.Equal("Skip it", Li(cut, "w2").QuerySelector(".thread textarea")!.GetAttribute("value"));
        Assert.Empty(cut.FindAll("script"));
    }

    [Fact]
    public void A_blank_reply_sends_nothing()
    {
        var commands = new FakeCommands();
        var cut = View(Agent, commands);
        Expand(cut, "w2");

        Li(cut, "w2").QuerySelector(".thread textarea")!.Input("   ");
        Li(cut, "w2").QuerySelector(".thread form.say")!.Submit();

        Assert.Empty(commands.Answered);
    }

    // C2

    [Fact]
    public void Choices_show_the_fork_each_option_and_only_the_elevated_one_as_recommended()
    {
        var cut = View(Agent);
        var choose = Widget<ChooseWidget>(Agent, "w4");
        var article = Li(cut, "w4").QuerySelector("article.widget.choose.open")!;

        Assert.Equal(choose.Fork, article.QuerySelector(".fork")!.TextContent);
        var options = article.QuerySelectorAll("ul.options > li").ToList();
        Assert.Equal(choose.Options.Count, options.Count);
        foreach (var (option, shown) in choose.Options.Zip(options))
        {
            Assert.Equal(option.Label, shown.QuerySelector("b")!.TextContent);
            Assert.Contains(option.LeadsTo, shown.QuerySelectorAll("p").First().TextContent);
            Assert.Contains("Leads to", shown.QuerySelectorAll("p").First().TextContent);
            Assert.Contains(option.CostToUndo, shown.QuerySelectorAll("p").Last().TextContent);
            Assert.Contains("To undo", shown.QuerySelectorAll("p").Last().TextContent);
            Assert.Equal(option.Id == choose.Elevated ? 1 : 0, shown.QuerySelectorAll(".tag.recommended").Length);
        }

        Assert.Single(article.QuerySelectorAll(".tag.recommended"));
        Assert.Contains(choose.Options.Single(o => o.Id == choose.Elevated).Label, options.Single(o => o.QuerySelector(".tag.recommended") is not null).TextContent);
    }

    [Fact]
    public void Choices_give_the_reason_and_the_stake_only_when_there_is_one_and_say_what_happens_meanwhile()
    {
        var cut = View(Agent);
        var choose = Widget<ChooseWidget>(Agent, "w4");
        var label = choose.Options.Single(o => o.Id == choose.Elevated).Label;
        var article = Li(cut, "w4").QuerySelector("article.widget.choose")!;

        Assert.Equal("", choose.Stake);
        Assert.Empty(article.QuerySelectorAll(".stake"));
        Assert.Contains(choose.Why, article.QuerySelector(".why")!.TextContent);
        Assert.Contains($"Why {label}", article.QuerySelector(".why")!.TextContent);
        Assert.Equal($"Work goes on with {label} meanwhile, and can be undone.", article.QuerySelector(".meanwhile")!.TextContent);

        var staked = RenderChoose(this, choose with { Stake = "A stale index would be wrong.", ProceedsMeanwhile = false });
        Assert.Contains("A stale index would be wrong.", staked.Find(".stake").TextContent);
        Assert.Equal("Work that depends on this waits.", staked.Find(".meanwhile").TextContent);

        var none = RenderChoose(this, choose with { Elevated = null });
        Assert.Equal("Work that depends on this waits.", none.Find(".meanwhile").TextContent);
        Assert.Empty(none.FindAll(".tag.recommended, .why"));
    }

    [Fact]
    public void Taking_an_option_sends_its_id_and_something_else_sends_words_and_no_option()
    {
        var commands = new FakeCommands();
        var cut = View(Agent, commands);
        var choose = Widget<ChooseWidget>(Agent, "w4");
        var take = Li(cut, "w4").QuerySelectorAll("button").Where(b => b.TextContent == "Take this").ToList();

        Assert.Equal(choose.Options.Select(o => $"Take the option {o.Label}"), take.Select(b => b.GetAttribute("aria-label")));

        take[1].Click();
        take = [.. Li(cut, "w4").QuerySelectorAll("button").Where(b => b.TextContent == "Take this")];
        take[2].Click();

        Assert.Equal([(Agent, "w4", "row-per-try", (string?)null), (Agent, "w4", "event-log", (string?)null)], commands.Answered);

        Li(cut, "w4").QuerySelector("details.something-else textarea")!.Input("None of these");
        Li(cut, "w4").QuerySelector("details.something-else form")!.Submit();

        Assert.Equal((Agent, "w4", (string?)null, (string?)"None of these"), commands.Answered[^1]);
        Assert.Equal("", Li(cut, "w4").QuerySelector("details.something-else textarea")!.GetAttribute("value") ?? "");
    }

    [Fact]
    public void A_refusal_of_choices_is_shown_and_blank_words_send_nothing()
    {
        var commands = new FakeCommands { Answer = new CommandOutcome(false, "Not now.") };
        var cut = View(Agent, commands);

        Li(cut, "w4").QuerySelector("button[aria-label^='Take the option']")!.Click();
        Assert.Equal("Not now.", Li(cut, "w4").QuerySelector("p.banner.failed")!.TextContent);

        var before = commands.Answered.Count;
        Li(cut, "w4").QuerySelector("details.something-else textarea")!.Input("  ");
        Li(cut, "w4").QuerySelector("details.something-else form")!.Submit();

        Assert.Equal(before, commands.Answered.Count);
    }

    [Fact]
    public async Task Taking_an_option_in_the_made_up_world_shows_it_taken_by_you_with_no_controls()
    {
        var cut = List();
        await Select(cut, Agent);

        cut.Find("li[data-item=w4] button[aria-label='Take the option An event log']").Click();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("li[data-item=w4] article.widget.choose.chosen")));
        var article = cut.Find("li[data-item=w4] article");
        Assert.Equal("taken by you", article.QuerySelector(".tag.taken")!.TextContent);
        Assert.Contains("An event log", article.QuerySelector("li.taken")!.TextContent);
        Assert.Empty(article.QuerySelectorAll("button, textarea, form, details"));
        Assert.Contains("chosen", article.QuerySelector("header")!.TextContent);
    }

    [Fact]
    public async Task Words_in_place_of_an_option_turn_the_choices_into_a_thread_at_the_same_place_in_the_list()
    {
        var cut = List();
        await Select(cut, Agent);
        string[] Order() => [.. cut.FindAll(".said-scroll > ol.said > li").Select(li => li.GetAttribute("data-item") ?? "message")];
        var before = Order();

        cut.Find("li[data-item=w4] details.something-else textarea").Input("None of these");
        cut.Find("li[data-item=w4] details.something-else form").Submit();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("li[data-item=w4] article.widget.ask.open")));
        Assert.Equal(before, Order());
        Assert.Empty(cut.FindAll("li[data-item=w4] article.widget.choose"));
        Assert.Equal(Widget<AskWidget>(Agent, "w4").Question, cut.Find("li[data-item=w4] .ask-question").TextContent);
    }

    // C3

    [Fact]
    public void A_widget_that_is_not_open_has_no_controls()
    {
        var cut = View(Desk);

        foreach (var item in new[] { "w3", "w4" })
        {
            Assert.Empty(Li(cut, item).QuerySelectorAll("button, textarea, form, details, input"));
            Assert.NotNull(Li(cut, item).QuerySelector("article.widget.choose.chosen"));
        }

        var agent = View(Agent);
        Expand(agent, "w3");
        Assert.Empty(Li(agent, "w3").QuerySelectorAll("form, textarea"));
        Assert.Equal(["thread-toggle"], Li(agent, "w3").QuerySelectorAll("button").Select(b => b.ClassName));
    }

    [Fact]
    public void Choices_that_are_chosen_have_no_controls_even_where_answering_is_allowed()
    {
        var choose = Widget<ChooseWidget>(Agent, "w4") with { State = ChooseState.Chosen, Taken = "one-row", TakenBy = "you" };

        var cut = RenderChoose(this, choose, canAnswer: true);

        Assert.Empty(cut.FindAll("button, textarea, form, details"));
        Assert.Equal("taken by you", cut.Find(".tag.taken").TextContent);
        Assert.Single(cut.FindAll(".tag.taken"));
        Assert.Empty(cut.FindAll(".meanwhile"));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(false, false)]
    public void Without_a_node_that_may_be_talked_to_or_without_commands_no_widget_can_be_answered(bool talk, bool commands)
    {
        var recorded = new FakeCommands();
        var cut = View(Agent, recorded, talk: talk, withCommands: commands);
        Expand(cut, "w2");

        Assert.Empty(cut.FindAll("form, textarea, details, button[aria-label^='Take the option']"));
        Assert.Empty(cut.FindAll("section.conversation > form.say"));
        Assert.Equal(["thread-toggle"], Li(cut, "w2").QuerySelectorAll("button").Select(b => b.ClassName));

        // The strip still lists what waits, and its buttons only open the widget.
        var strip = cut.FindAll("nav.waiting-strip button");
        Assert.Equal(2, strip.Count);
        strip[0].Click();
        cut.FindAll("nav.waiting-strip button")[1].Click();
        Assert.Empty(recorded.Answered);
        Assert.Empty(cut.FindAll("form, textarea"));
    }

    // C4

    [Fact]
    public void A_widget_of_an_unknown_tool_shows_its_name_and_arguments_as_text_and_nothing_to_press()
    {
        var cut = View(Desk);
        var other = Widget<OtherWidget>(Desk, "w5");

        var article = Li(cut, "w5").QuerySelector("article.widget.other")!;
        Assert.Equal("estimate", article.QuerySelector(".tool")!.TextContent);
        Assert.Equal(other.Arguments.Select(a => a.Key), article.QuerySelectorAll("dl dt").Select(d => d.TextContent));
        Assert.Equal(other.Arguments.Select(a => a.Value), article.QuerySelectorAll("dl dd").Select(d => d.TextContent));
        Assert.Empty(article.QuerySelectorAll("button, textarea, form, input, details, a"));
    }

    [Fact]
    public void An_argument_that_looks_like_markup_is_shown_as_text()
    {
        var other = new OtherWidget("estimate", "Desk", MockWorld.Start, [new("size", Samples.Markup)]);
        var cut = Render<OtherView>(p => p.Add(x => x.Item, new ConversationItem("x", Widget: other)));

        Assert.Equal(Samples.Markup, cut.Find("dd").TextContent);
        Assert.Empty(cut.FindAll("script"));
    }

    // C5

    [Fact]
    public void The_strip_lists_exactly_the_open_widgets_in_order_with_their_labels()
    {
        var cut = View(Agent);
        var open = World.Conversation(Agent)!.OpenWidgets.ToList();

        var labels = cut.FindAll("nav.waiting-strip button").Select(b => b.TextContent).ToList();

        Assert.Equal(
            open.Select(i => i.Widget is AskWidget a ? $"Question: {Format.Cut(a.Question, 40)}" : $"Choice: {Format.Cut(((ChooseWidget)i.Widget!).Fork, 40)}"),
            labels);
        Assert.Equal(["w2", "w4"], open.Select(i => i.Id));
        Assert.StartsWith("Question: When a row of the import", labels[0]);
        Assert.EndsWith("…", labels[0]);
        Assert.Equal("Choice: How should a retried charge be stored?", labels[1]);
        Assert.Empty(View(Desk).FindAll("nav.waiting-strip"));
    }

    [Fact]
    public void Going_to_a_widget_from_the_strip_opens_it_and_gives_its_item_the_focus()
    {
        var cut = View(Agent);
        Assert.Equal("-1", Li(cut, "w2").GetAttribute("tabindex"));
        Assert.Equal("false", Li(cut, "w2").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));

        cut.Find("nav.waiting-strip button").Click();

        Assert.Equal("true", Li(cut, "w2").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));
        Assert.Equal("false", Li(cut, "w3").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));
        var focused = Assert.Single(Script.Direct, c => c.Name == "Blazor._internal.domWrapper.focus");
        Assert.IsType<ElementReference>(focused.Arguments[0]);

        cut.FindAll("nav.waiting-strip button")[1].Click();

        var all = Script.Direct.Where(c => c.Name == "Blazor._internal.domWrapper.focus").ToList();
        Assert.Equal(2, all.Count);
        Assert.NotEqual(((ElementReference)all[0].Arguments[0]!).Id, ((ElementReference)all[1].Arguments[0]!).Id);
    }

    [Fact]
    public async Task The_strip_goes_when_nothing_is_open()
    {
        var cut = List();
        await Select(cut, Agent);
        Assert.Equal(2, cut.FindAll("nav.waiting-strip button").Count);

        cut.Find("li[data-item=w4] button[aria-label^='Take the option']").Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("nav.waiting-strip button")));
        cut.Find("li[data-item=w2] button.thread-toggle").Click();
        cut.Find("li[data-item=w2] .thread textarea").Input("Skip it");
        cut.Find("li[data-item=w2] .thread form").Submit();
        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start.AddSeconds(2));

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("nav.waiting-strip")));
    }

    // C6

    [Fact]
    public void The_default_table_draws_ask_and_choose_with_their_own_views_and_anything_else_as_plain_text()
    {
        Assert.Equal(typeof(AskView), WidgetTable.Default.For("ask"));
        Assert.Equal(typeof(ChooseView), WidgetTable.Default.For("choose"));
        Assert.Equal(typeof(OtherView), WidgetTable.Default.For("estimate"));
        Assert.Equal(typeof(OtherView), WidgetTable.Default.For(""));
    }

    [Fact]
    public void A_row_added_makes_a_new_table_and_leaves_the_one_it_was_added_to_as_it_was()
    {
        var table = WidgetTable.Default.With<TestWidget>("estimate");

        Assert.NotSame(WidgetTable.Default, table);
        Assert.Equal(typeof(OtherView), WidgetTable.Default.For("estimate"));
        Assert.Equal(typeof(TestWidget), table.For("estimate"));
        Assert.Equal(typeof(AskView), table.For("ask"));
        Assert.Equal(typeof(ChooseView), table.For("choose"));
        Assert.Equal(typeof(AskView), WidgetTable.Default.With<AskView>("other").For("ask"));
    }

    [Fact]
    public void A_conversation_draws_a_widget_with_the_component_its_table_names_and_gives_it_the_item_and_no_right_to_answer()
    {
        var cut = View(Desk, table: WidgetTable.Default.With<TestWidget>("estimate"));

        var drawn = Li(cut, "w5").QuerySelector("p.test-widget")!;
        Assert.Equal(("w5", "no", "drawn by the test: estimate"), (drawn.GetAttribute("data-item"), drawn.GetAttribute("data-can-answer"), drawn.TextContent));
        Assert.Empty(Li(cut, "w5").QuerySelectorAll("article"));
        Assert.NotNull(Li(cut, "w3").QuerySelector("article.widget.choose"));
        Assert.Equal(typeof(TestWidget), cut.FindComponent<TestWidget>().Instance.GetType());
        Assert.Equal("w5", cut.FindComponent<TestWidget>().Instance.Item.Id);
    }

    [Fact]
    public void A_conversation_without_a_table_given_uses_the_default_one()
    {
        var cut = View(Desk);

        Assert.Empty(cut.FindAll("p.test-widget"));
        Assert.NotNull(Li(cut, "w5").QuerySelector("article.widget.other"));
    }

    [Fact]
    public void Nothing_but_the_table_names_the_views_of_ask_and_choose_as_what_to_draw()
    {
        var own = new[] { "WidgetTable.cs", "AskView.razor", "ChooseView.razor" };
        var found = Source.Files(".cs", ".razor")
            .Where(f => !own.Contains(Path.GetFileName(f)))
            .Where(f => Regex.IsMatch(File.ReadAllText(f), @"\b(AskView|ChooseView)\b"))
            .Select(f => Path.GetRelativePath(Source.UI, f))
            .ToList();

        Assert.Empty(found);
        Assert.Contains("AskView", File.ReadAllText(Path.Combine(Source.UI, "World", "Widgets", "WidgetTable.cs")));
    }

    // C7

    [Fact]
    public void Every_control_in_a_widget_and_in_the_strip_has_a_name_to_be_spoken()
    {
        var cut = View(Agent);
        foreach (var toggle in cut.FindAll("button.thread-toggle").Select((_, n) => n).ToList())
        {
            cut.FindAll("button.thread-toggle")[toggle].Click();
        }

        var controls = cut.FindAll(".widget button, .widget textarea, .widget summary, .widget input, .waiting-strip button");
        Assert.True(controls.Count >= 12);
        Assert.All(controls, c =>
        {
            var named = !string.IsNullOrWhiteSpace(c.GetAttribute("aria-label"));
            Assert.True(c.LocalName == "textarea" || c.LocalName == "input" ? named : named || !string.IsNullOrWhiteSpace(c.TextContent), c.OuterHtml);
        });
        Assert.Contains(controls, c => c.LocalName == "summary");
        Assert.Contains(controls, c => c.LocalName == "textarea");
    }

    [Fact]
    public void Each_widget_is_labelled_with_who_raised_it_and_what_it_asks()
    {
        var seen = 0;
        foreach (var conversation in new[] { Agent, Desk })
        {
            var cut = View(conversation);
            foreach (var item in World.Conversation(conversation)!.Items.Where(i => i.Widget is not null))
            {
                var label = Li(cut, item.Id).QuerySelector("article")!.GetAttribute("aria-label")!;
                Assert.Contains(item.Widget!.From, label);
                Assert.Contains(item.Widget switch { AskWidget a => a.Question, ChooseWidget c => c.Fork, _ => item.Widget.Tool }, label);
                seen++;
            }

            Assert.Equal(World.Conversation(conversation)!.Items.Count(i => i.Widget is not null), cut.FindAll("article.widget").Count);
        }

        Assert.Equal(6, seen);
    }

    [Fact]
    public void Everything_that_can_be_pressed_in_a_widget_or_the_strip_is_a_native_control()
    {
        var cut = View(Agent);
        Expand(cut, "w2");
        var desk = View(Desk);

        foreach (var view in new[] { cut, desk })
        {
            var clickable = view.FindAll(".widget *, .waiting-strip *").Where(e => e.Attributes.Any(a => a.Name.StartsWith("blazor:onclick", StringComparison.Ordinal))).ToList();
            Assert.All(clickable, e => Assert.Contains(e.LocalName, new[] { "button", "a", "summary" }));
        }

        Assert.Contains(cut.FindAll(".widget *, .waiting-strip *"), e => e.HasAttribute("blazor:onclick"));
        Assert.Empty(cut.FindAll(".widget [onclick], .widget [role=button], .waiting-strip [role=button]"));
    }
}

/// <summary>A tool nobody built a view for: it can be open, so it can be answered.</summary>
public sealed record VoteWidget(string From, DateTimeOffset At, string Motion) : Widget("vote", From, At)
{
    public override bool Open => true;

    public override string Label => "Vote";

    public override string Summary => Motion;
}

public sealed class VoteView : ComponentBase
{
    [Parameter]
    public ConversationItem Item { get; set; } = default!;

    [Parameter]
    public bool CanAnswer { get; set; }

    [Parameter]
    public AnswerWidget? Answer { get; set; }

    [Parameter]
    public bool Expanded { get; set; }

    [Parameter]
    public EventCallback<bool> OnExpand { get; set; }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "class", "vote-view");
        builder.AddAttribute(2, "data-can-answer", CanAnswer ? "yes" : "no");
        builder.OpenElement(3, "button");
        builder.AddAttribute(4, "type", "button");
        builder.AddAttribute(5, "onclick", EventCallback.Factory.Create(this, (Func<Task>)(async () => await Answer!("yes", null))));
        builder.AddContent(6, "Vote yes");
        builder.CloseElement();
        builder.CloseElement();
    }
}

/// <summary>A conversation with one more item, so that a widget of a third tool can be given to a page.</summary>
public sealed class VotingFeed(IWorldFeed inner, string node) : IWorldFeed
{
    public WorldView World => inner.World;

    public string? Notice => inner.Notice;

    public DeskDetail? Desk(string nodeId) => inner.Desk(nodeId);

    public BoardDetail? Board(string nodeId) => inner.Board(nodeId);

    public Conversation? Conversation(string id) => id == node && inner.Conversation(id) is { } held
        ? new([.. held.Items, new ConversationItem("v1", Widget: new VoteWidget("implement", MockWorld.Start, "Ship it?"))])
        : inner.Conversation(id);

    public event Action? Changed
    {
        add => inner.Changed += value;
        remove => inner.Changed -= value;
    }
}

/// <summary>A third widget, open, is drawn by the component its row names, listed in the strip, and answered through the commands.</summary>
public class WidgetSeamTests : PlaneContext
{
    private string _agent = "";

    private IRenderedComponent<ConversationView> View(FakeCommands commands, WidgetTable? table = null)
    {
        Open("questions", world => new VotingFeed(world, _agent = world.World.Nodes.Single(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id));
        var node = World.World.Find(_agent)!;
        return Render<ConversationView>(p =>
        {
            p.Add(x => x.Id, _agent).Add(x => x.Node, node).Add(x => x.Commands, commands);
            if (table is not null)
            {
                p.Add(x => x.Table, table);
            }
        });
    }

    [Fact]
    public void An_open_widget_of_a_third_tool_is_drawn_by_its_row_may_be_answered_and_is_in_the_strip()
    {
        var commands = new FakeCommands();
        var cut = View(commands, WidgetTable.Default.With<VoteView>("vote"));

        var drawn = cut.Find("li[data-item=v1] .vote-view");
        Assert.Equal("yes", drawn.GetAttribute("data-can-answer"));
        Assert.Empty(cut.FindAll("li[data-item=v1] article"));
        Assert.Contains("Vote: Ship it?", cut.FindAll("nav.waiting-strip button").Select(b => b.TextContent));
        Assert.Equal(3, cut.FindAll("nav.waiting-strip button").Count);

        cut.Find("li[data-item=v1] .vote-view button").Click();

        Assert.Equal([(_agent, "v1", "yes", (string?)null)], commands.Answered);
    }

    [Fact]
    public void Without_a_row_for_its_tool_the_widget_is_drawn_as_plain_text()
    {
        var cut = View(new FakeCommands());

        Assert.Empty(cut.FindAll(".vote-view"));
        Assert.Equal("vote", cut.Find("li[data-item=v1] article.widget.other .tool").TextContent);
        Assert.Empty(cut.FindAll("li[data-item=v1] button, li[data-item=v1] textarea"));
        Assert.Contains("Vote: Ship it?", cut.FindAll("nav.waiting-strip button").Select(b => b.TextContent));
    }

    [Fact]
    public void The_conversation_names_no_widget_type_of_its_own_to_draw_or_to_list()
    {
        var text = File.ReadAllText(Path.Combine(Source.UI, "World", "ConversationView.razor"));

        Assert.DoesNotContain("AskWidget", text);
        Assert.DoesNotContain("ChooseWidget", text);
    }
}

/// <summary>A node that waits on the human with a state of its own carries the sign of waiting beside it.</summary>
public class WaitingSignTests : PlaneContext
{
    private static readonly string AwaitingPath = Salon.UI.Plane.PlaneIcons.Sign(NodeState.AwaitingHuman).Path;

    private static AngleSharp.Dom.IElement? Waits(IRenderedComponent<SkinPlane> cut, string id) => Marks(cut)[id].QuerySelector("g.sign.waits");

    [Fact]
    public async Task An_agent_and_its_task_wait_while_a_widget_is_open_and_stop_when_all_are_answered()
    {
        Open("questions");
        var agent = World.World.Nodes.Single(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true }).Id;
        var task = World.World.Nodes.Single(n => n.Kind == NodeKind.Task).Id;
        Session.Open(task);
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        foreach (var id in new[] { agent, task })
        {
            var waits = Waits(cut, id)!;
            Assert.Contains("sign-awaiting", waits.ClassList);
            Assert.Equal(AwaitingPath, waits.QuerySelector("path")!.GetAttribute("d"));
            Assert.NotEqual(NodeState.AwaitingHuman, World.World.Find(id)!.State);
        }

        Assert.All(Marks(cut).Where(m => m.Key != agent && m.Key != task), m => Assert.Null(m.Value.QuerySelector(".sign.waits")));

        await World.AnswerAsync(agent, "w4", "one-row", null);
        await World.AnswerAsync(agent, "w2", null, "Skip it.");
        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start.AddSeconds(2));
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Null(Waits(cut, agent));
        Assert.Null(Waits(cut, task));
    }

    [Fact]
    public async Task A_node_whose_state_already_says_it_waits_has_no_second_sign_and_one_that_does_not_wait_has_none()
    {
        Open("three-repositories");
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        var drawn = Marks(cut).Keys.Select(id => World.World.Find(id)!).ToList();

        Assert.Contains(drawn, n => n.State == NodeState.AwaitingHuman);
        Assert.Contains(drawn, n => !n.WaitsOnHuman);
        Assert.All(drawn, n => Assert.Equal(n.WaitsOnHuman && n.State != NodeState.AwaitingHuman, Waits(cut, n.Id) is not null));
        Assert.All(drawn.Where(n => n.State == NodeState.AwaitingHuman), n => Assert.NotNull(Marks(cut)[n.Id].QuerySelector(".sign.sign-awaiting")));
    }
}

/// <summary>The outline groups by what waits on the human, and keeps a selected link in view.</summary>
public class WaitingOutlineTests : PlaneContext
{
    private static string GroupOf(IRenderedComponent<TasksPage> cut, string nodeId)
    {
        var inside = cut.Find(".outline > .branch > .inside");
        var group = "";
        foreach (var child in inside.Children)
        {
            if (child.ClassList.Contains("group-name"))
            {
                group = child.TextContent;
            }
            else if (child.ClassList.Contains("branch") && child.QuerySelector(".row")!.GetAttribute("id") == $"row:{nodeId}")
            {
                return group;
            }
        }

        return "none";
    }

    [Fact]
    public async Task A_task_that_waits_only_on_a_widget_is_in_the_group_waiting_on_you_with_a_second_badge_in_the_row_and_the_head()
    {
        Open("questions");
        WithCommands();
        var cut = RenderList();
        var task = World.World.Nodes.Single(n => n.Kind == NodeKind.Task);
        var row = cut.Find($"[id='row:{task.Id}']");

        Assert.Equal(NodeState.Running, task.State);
        Assert.Equal("Waiting on you", GroupOf(cut, task.Id));
        Assert.Equal([WorldSession.StateName(NodeState.Running), "waiting on you"], row.QuerySelectorAll(".badge").Select(b => b.TextContent));
        Assert.Contains("awaiting", row.QuerySelectorAll(".badge").Last().ClassList);

        await cut.InvokeAsync(() => Session.Select(task.Id));

        cut.WaitForAssertion(() => Assert.Equal([WorldSession.StateName(NodeState.Running), "waiting on you"], cut.FindAll("aside.column .column-head .badge").Select(b => b.TextContent)));
    }

    [Fact]
    public void A_task_at_its_gate_and_one_that_does_not_wait_have_no_second_badge()
    {
        Open("three-repositories");
        var cut = RenderList();

        foreach (var node in World.World.Nodes.Where(n => n.Kind == NodeKind.Task))
        {
            var badges = cut.Find($"[id='row:{node.Id}']").QuerySelectorAll(".badge").Select(b => b.TextContent).ToList();
            var expected = (node.State == NodeState.AwaitingHuman ? 1 : 0) + (node.WaitsOnHuman && node.State != NodeState.AwaitingHuman ? 1 : 0);
            Assert.Equal(expected, badges.Count(b => b == "waiting on you"));
        }
    }

    [Fact]
    public async Task The_columns_head_says_waiting_on_you_once_for_a_task_at_its_gate_and_not_at_all_for_one_that_does_not_wait()
    {
        Open("three-repositories");
        var cut = RenderList();

        foreach (var node in World.World.Nodes.Where(n => n.Kind == NodeKind.Task))
        {
            await cut.InvokeAsync(() => Session.Select(node.Id));
            var badges = cut.FindAll("aside.column .column-head .badge").Select(b => b.TextContent).ToList();
            Assert.Equal(node.WaitsOnHuman ? 1 : 0, badges.Count(b => b == "waiting on you"));
        }

        Assert.Contains(World.World.Nodes, n => n is { Kind: NodeKind.Task, State: NodeState.AwaitingHuman });
        Assert.Contains(World.World.Nodes, n => n is { Kind: NodeKind.Task, WaitsOnHuman: false });
    }

    [Fact]
    public async Task A_link_selected_through_the_session_keeps_the_agent_it_starts_from_and_itself_in_view()
    {
        Open("swarm");
        var cut = RenderList();
        var plan = World.World.Nodes.First(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true });
        var link = World.World.Links.First(l => l.From == plan.Id && l.To.EndsWith("/work-1", StringComparison.Ordinal));

        await cut.InvokeAsync(() => Session.Select("demo/@desk"));
        Assert.Empty(cut.FindAll($"[id='row:{plan.Id}']"));
        await cut.InvokeAsync(() => Session.Select(link.Id));

        cut.WaitForAssertion(() => Assert.Single(cut.FindAll($"[id='row:{plan.Id}']")));
        var chosen = Assert.Single(cut.FindAll(".row.is-link.selected"));
        Assert.Equal(Session.SpokenName(link), chosen.GetAttribute("aria-label"));
    }

    [Fact]
    public void A_link_in_the_address_is_selected_with_the_agent_it_starts_from_and_itself_in_view()
    {
        Open("swarm");
        var plan = World.World.Nodes.First(n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true });
        var link = World.World.Links.First(l => l.From == plan.Id && l.To.EndsWith("/work-1", StringComparison.Ordinal));
        Services.GetRequiredService<NavigationManager>().NavigateTo($"/list?at={Uri.EscapeDataString(link.Id)}");

        var cut = RenderList();

        Assert.Equal(link.Id, Session.Selected);
        Assert.Single(cut.FindAll($"[id='row:{plan.Id}']"));
        Assert.Equal(Session.SpokenName(link), Assert.Single(cut.FindAll(".row.is-link.selected")).GetAttribute("aria-label"));
    }
}

/// <summary>For a real task the column shows what the task page showed before the column held it.</summary>
public class TaskDetailParityTests : BunitContext
{
    public static TheoryData<string> Tasks() => ["AtGate", "Running", "Approved", "Rejected", "Escalated", "OverBudget"];

    private static TaskView Sample(string name) => name switch
    {
        "AtGate" => Samples.AtGate(),
        "Running" => Samples.Running(),
        "Approved" => Samples.Approved(),
        "Rejected" => Samples.Rejected(),
        "Escalated" => Samples.Escalated(),
        _ => Samples.OverBudget(),
    };

    private static string Plain(string markup) => Regex.Replace(markup, @"blazor:on[a-z]+=""\d+""", "");

    [Theory]
    [MemberData(nameof(Tasks))]
    public async Task The_column_and_the_task_page_hold_the_same_detail_and_no_conversation_for_a_real_task(string name)
    {
        var feed = new FakeFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
        var task = Sample(name);
        feed.With(task);

        var list = Render<TasksPage>();
        await list.InvokeAsync(() => Services.GetRequiredService<WorldSession>().Select(WorldView.TaskNodeId(task.Repository, task.TaskId)));
        var inColumn = Assert.Single(list.FindComponents<TaskDetail>());
        var page = Render<TaskPage>(p => p.Add(x => x.Repository, task.Repository).Add(x => x.TaskId, task.TaskId));
        var onPage = Assert.Single(page.FindComponents<TaskDetail>());

        Assert.Equal(Plain(onPage.Markup), Plain(inColumn.Markup));
        Assert.NotEmpty(inColumn.Markup);
        Assert.Equal(task, inColumn.Instance.Task);
        Assert.Empty(list.FindAll("aside.column section.conversation, aside.column .docked, aside.column form.say, aside.column textarea"));
        Assert.DoesNotContain("has-chat", list.Find("aside.column").ClassList);
        Assert.Empty(page.FindAll("section.conversation, form.say"));
    }

    public static TheoryData<string> Pending() => ["AtGate", "Escalated", "OverBudget", "Running"];

    private IRenderedComponent<TasksPage> Column(TaskView task)
    {
        var feed = new FakeFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);
        JSInterop.Mode = JSRuntimeMode.Loose;
        feed.With(task);
        var list = Render<TasksPage>();
        list.InvokeAsync(() => Services.GetRequiredService<WorldSession>().Select(WorldView.TaskNodeId(task.Repository, task.TaskId))).GetAwaiter().GetResult();
        return list;
    }

    // The stylesheet hides the h1 and the badge in the column; they are in the markup all the same.
    [Theory]
    [MemberData(nameof(Pending))]
    public void The_column_holds_everything_the_task_page_held_before_it_was_split(string name)
    {
        var task = Sample(name);
        var detail = Column(task).Find("aside.column .column-detail");

        Assert.Equal(Format.FirstLine(task.Description, 200), detail.QuerySelector(".task-head h1")!.TextContent);
        Assert.Equal(Format.Label(task), detail.QuerySelector(".task-head .badge")!.TextContent);
        Assert.Equal("Details", detail.QuerySelector("details.about summary")!.TextContent);
        Assert.Equal(["Id", "Repository", "Workflow", "Branch", "Commits", "Started", "Last event", "Tokens"], detail.QuerySelectorAll("details.about dt").Select(d => d.TextContent));
        var facts = detail.QuerySelectorAll("details.about .facts div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent.Trim());
        Assert.Equal(task.TaskId, facts["Id"]);
        Assert.Equal(FakeFeed.DemoPath, facts["Repository"]);
        Assert.Equal("reviewed", facts["Workflow"]);
        Assert.Equal($"salon/{task.TaskId}", facts["Branch"]);
        Assert.StartsWith("aaaaaaaa to ", facts["Commits"]);
        Assert.Contains($"({task.EventCount} events)", facts["Last event"]);
        Assert.Equal(Format.Day(task.StartedAt), facts["Started"]);
        Assert.StartsWith(Format.Day(task.LastEventAt), facts["Last event"]);
        Assert.NotEqual(task.StartedAt, task.LastEventAt);
        Assert.Equal(4, detail.QuerySelectorAll("svg g.node").Length);
        Assert.Equal(["Step", "Budget", "Change", "Records"], detail.QuerySelectorAll(".tabs[aria-label='Views of the task'] [role=tab]").Select(t => t.TextContent));
        Assert.Empty(detail.QuerySelectorAll("details.whole-description"));
        Assert.DoesNotContain("The log cannot be read", detail.TextContent);
    }

    [Fact]
    public void A_task_at_its_gate_shows_the_decision_in_the_column()
    {
        var task = Samples.AtGate();
        var banner = Column(task).Find("aside.column .column-detail .banner.awaiting");

        Assert.Contains("Waiting on you at gate approve.", banner.TextContent);
        Assert.Contains($"salon decide {task.TaskId} approve", banner.TextContent);
    }

    [Fact]
    public void An_escalated_task_says_why_it_stopped()
    {
        var escalated = Column(Samples.Escalated()).Find("aside.column .column-detail .banner.escalated").TextContent;

        Assert.Contains("Escalated at step check.", escalated);
        Assert.Contains("Step 'check' failed and its loop limit is used up.", escalated);
    }

    [Fact]
    public void A_task_over_budget_says_how_much_was_used()
    {
        var budget = Column(Samples.OverBudget()).Find("aside.column .column-detail .banner.escalated").TextContent;

        Assert.Contains("Stopped for budget.", budget);
        Assert.Contains("575", budget);
        Assert.Contains("500", budget);
    }

    [Fact]
    public void A_running_task_with_nothing_driving_it_says_so_and_how_to_resume()
    {
        var idle = Samples.Running();

        var note = Column(idle).Find("aside.column .column-detail .banner.failed[role=alert]").TextContent;

        Assert.Contains("Nothing is working on this task.", note);
        Assert.Contains($"salon resume {idle.TaskId}", note);
    }

    [Fact]
    public void A_running_task_names_the_process_driving_it()
    {
        var driven = Column(Samples.Running() with { DrivenBy = 4242 }).Find("aside.column .column-detail");

        Assert.Contains("Being driven by process 4242.", driven.QuerySelector("p.note")!.TextContent);
        Assert.DoesNotContain("salon resume", driven.TextContent);
    }

    [Fact]
    public void A_long_description_has_its_whole_text_in_a_disclosure()
    {
        var detail = Column(Samples.Running() with { Description = "First line of it\nSecond line of it" }).Find("aside.column .column-detail");

        Assert.Equal("First line of it", detail.QuerySelector(".task-head h1")!.TextContent);
        Assert.Equal("The whole description", detail.QuerySelector("details.whole-description summary")!.TextContent);
        Assert.Equal("First line of it\nSecond line of it", detail.QuerySelector("details.whole-description pre")!.TextContent);
    }

    [Fact]
    public void A_log_that_cannot_be_read_is_said_in_the_column()
    {
        var detail = Column(Samples.Running() with { Problem = "line 4 cannot be read" }).Find("aside.column .column-detail");

        var banner = detail.QuerySelector(".banner.failed[role=alert]")!.TextContent;
        Assert.Contains("The log cannot be read past a point.", banner);
        Assert.Contains("line 4 cannot be read", banner);
    }
}
