using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Rendering;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Layout;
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

/// <summary>A report an agent sent with a message is drawn under that message and under no other.</summary>
public class MessageReportDrawingTests : PlaneContext
{
    public MessageReportDrawingTests() => Open("message-reports");

    [Fact]
    public void A_report_is_drawn_under_the_message_it_was_sent_with_and_the_replies_without_one_are_drawn_as_before()
    {
        var items = World.Conversation("demo/@desk")!.Items;
        var cut = Render<ConversationView>(p => p.Add(x => x.Id, "demo/@desk").Add(x => x.Node, World.World.Find("demo/@desk")!));

        var drawn = cut.FindAll(".said > li")
            .Where(li => !li.ClassList.Contains("mine"))
            .ToDictionary(li => li.QuerySelector("p")?.TextContent ?? li.TextContent, li => li.QuerySelector(".agent-report") is not null);
        var sent = items.Where(i => i.Message is { Mine: false }).ToDictionary(i => i.Message!.Text, i => i.Message!.Report is not null);

        Assert.Equal(3, sent.Count);
        Assert.Equal(2, sent.Values.Count(r => r));
        foreach (var (text, reported) in sent)
        {
            Assert.Equal(reported, drawn.Single(d => d.Key.Contains(text)).Value);
        }

        Assert.Equal(2, cut.FindAll(".agent-report").Count);
    }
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

    private IRenderedComponent<CommandBar> Panel(ITaskCommands? commands = null)
    {
        WithCommands(commands);
        return Render<CommandBar>();
    }

    private async Task Select<T>(IRenderedComponent<T> cut, string id) where T : IComponent
    {
        await cut.InvokeAsync(() => Session.Select(id));
        cut.WaitForAssertion(() => Assert.Equal(id, Session.Selected));
    }

    private static AngleSharp.Dom.IElement Column(IRenderedComponent<TasksPage> cut) => cut.Find("aside.column");

    private static AngleSharp.Dom.IElement Li(IRenderedComponent<ConversationView> cut, string item) => cut.Find($"li[data-item={item}]");

    // An answered or ended card is one line until it is pressed.
    private static void OpenEndedLines(IRenderedComponent<ConversationView> cut)
    {
        while (cut.FindAll("button.ended-line[aria-expanded=false]") is { Count: > 0 } shut)
        {
            shut[0].Click();
        }
    }

    private static void PressLine(IRenderedComponent<ConversationView> cut, string item) => cut.Find($"li[data-item={item}] button.ended-line").Click();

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
    public async Task With_a_conversation_it_is_docked_in_the_bars_panel_and_the_column_holds_detail_only()
    {
        var list = List();
        var bar = Render<CommandBar>();

        foreach (var id in new[] { Agent, Desk })
        {
            await Select(list, id);

            var column = Column(list);
            Assert.Single(column.QuerySelectorAll(".column > .column-detail"));
            Assert.Empty(column.QuerySelectorAll("section.conversation, .docked, form.say"));
            Assert.NotNull(column.QuerySelector(".column-head"));
            var docked = Assert.Single(bar.FindAll(".bar-panel section.conversation.docked"));
            Assert.Equal($"Conversation with {Session.Listener!.Label}", docked.GetAttribute("aria-label"));
        }
    }

    [Fact]
    public async Task The_task_column_has_a_message_button_and_no_box_however_long_the_detail_is()
    {
        var cut = List();
        await Select(cut, TaskNode);

        var column = Column(cut);
        var detail = column.QuerySelector(".column-detail")!;
        Assert.NotNull(detail.QuerySelector("a.full-width"));
        Assert.NotEmpty(detail.QuerySelectorAll("[role=tab]"));
        var speaker = Session.Children(TaskNode).First(n => n.MayBeTalkedTo).Label;
        Assert.Equal($"Message {speaker}", column.QuerySelector("button.message")!.TextContent);
        Assert.Empty(column.QuerySelectorAll("form.say, textarea"));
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

            Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, .docked"));
            Assert.Empty(Column(cut).QuerySelectorAll("form.say"));
        }
    }

    // B2

    [Fact]
    public void Messages_and_actions_are_listed_newest_first_and_an_open_one_is_not_moved_above_a_later_message()
    {
        var cut = View(Agent);

        string[] Shown() => [.. cut.FindAll(".said-scroll .row > ol.said > li").Select(li => li.QuerySelector("[data-item]")?.GetAttribute("data-item") ?? $"m:{li.QuerySelector("p")!.TextContent}")];
        string[] Expected() => [.. World.Conversation(Agent)!.Items.Reverse().OrderByDescending(i => i.Message?.At ?? i.Widget!.At).Select(i => i.Widget is not null ? i.Id : $"m:{i.Message!.Text}")];
        Assert.Equal(Expected(), Shown());
        Assert.Equal(4, Shown().Length);

        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start.AddSeconds(4));
        World.Say(Agent, "implement", "A message later than every question.");
        cut.Render();

        Assert.Equal(Expected(), Shown());
        Assert.Equal(6, Shown().Length);
        Assert.Equal("m:A message later than every question.", Shown()[0]);
    }

    // chat.js takes the newest, first in the list, to be at scroll position zero.
    [Fact]
    public void The_stylesheet_does_not_turn_the_list_around()
    {
        var rules = Regex.Matches(Sources.Wwwroot("salon.css"), @"\.said(-scroll)?(?![\w-])[^{}]*\{(?<body>[^}]*)\}");

        Assert.NotEmpty(rules);
        Assert.All(rules, rule => Assert.DoesNotContain("-reverse", rule.Groups["body"].Value));
    }

    // B3

    // chat.js sends on Enter only in a box marked data-enter-sends.
    [Fact]
    public void Only_the_conversations_own_box_sends_on_enter_and_a_thread_or_something_else_does_not()
    {
        var cut = View(Agent);

        Assert.Single(cut.FindAll("textarea[data-enter-sends]"));
        Assert.NotNull(cut.Find("section.conversation > form.say textarea[data-enter-sends]"));
        Assert.Equal(2, cut.FindAll("li.holds-widget textarea").Count);
        Assert.All(cut.FindAll("li.holds-widget textarea"), box => Assert.False(box.HasAttribute("data-enter-sends")));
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
        var cut = Panel();
        int Imports() => Script.Imports.Count(i => i == Chat);
        int Starts() => Script.Of("start").Count() - 1;

        Assert.Equal((1, 1), (Imports(), Starts()));
        Assert.Equal(Starts(), Script.Of("start").Count(a => a is [ElementReference, DotNetObjectReference<ConversationView>]));

        await Select(cut, Agent);

        cut.WaitForAssertion(() => Assert.Equal((2, 2), (Imports(), Starts())));

        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start.AddSeconds(10));
        cut.WaitForAssertion(() => Assert.Equal(4, cut.FindAll("li[data-item]").Count));
        Assert.Equal((2, 2), (Imports(), Starts()));
    }

    // C1

    [Fact]
    public void A_thread_shows_its_question_what_it_blocks_its_state_and_how_many_replies_it_has()
    {
        var one = World.Ask(Agent, "implement", "One reply?", "Why.", "the build");
        World.Reply(Agent, one, "you", "Yes.", mine: true);
        World.Show();
        var cut = View(Agent);
        PressLine(cut, "w3");

        var open = Widget<AskWidget>(Agent, "w2");
        var article = Li(cut, "w2").QuerySelector("article.widget.ask.open")!;
        Assert.Equal(open.Question, article.QuerySelector(".ask-question")!.TextContent);
        Assert.Contains(open.Blocks, article.QuerySelector(".blocks")!.TextContent);
        Assert.Contains("Waiting on you", article.QuerySelector("header")!.TextContent);
        // With no earlier reply there is nothing to fold.
        Assert.Null(article.QuerySelector("button.thread-toggle"));
        Assert.Contains("1 reply", Li(cut, one).QuerySelector("button.thread-toggle")!.TextContent);
        Assert.Contains("2 replies", Li(cut, "w3").QuerySelector("button.thread-toggle")!.TextContent);
        Assert.Contains("Answered", Li(cut, "w3").QuerySelector(".ended-line")!.TextContent);
        Assert.NotNull(Li(cut, "w3").QuerySelector("article.widget.ask.answered"));
    }

    [Fact]
    public void An_answered_thread_shows_no_replies_or_box_until_its_line_is_pressed_and_still_folds()
    {
        var cut = View(Agent);
        var thread = Widget<AskWidget>(Agent, "w3");

        Assert.Equal("false", Li(cut, "w3").QuerySelector("button.ended-line")!.GetAttribute("aria-expanded"));
        Assert.Empty(Li(cut, "w3").QuerySelectorAll(".thread, ol.said, .background, textarea"));
        Assert.DoesNotContain(thread.Background, Li(cut, "w3").TextContent);

        PressLine(cut, "w3");

        Assert.Equal("true", Li(cut, "w3").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));
        Assert.Equal(thread.Background, Li(cut, "w3").QuerySelector(".background")!.TextContent);
        Assert.Equal(thread.Replies.Select(r => r.Text), Li(cut, "w3").QuerySelectorAll(".thread ol.said li p").Select(p => p.TextContent));

        Expand(cut, "w3");

        Assert.Equal("false", Li(cut, "w3").QuerySelector("button.thread-toggle")!.GetAttribute("aria-expanded"));
        Assert.Empty(Li(cut, "w3").QuerySelectorAll(".thread"));
    }

    [Fact]
    public void An_open_question_shows_its_background_and_box_at_once_and_folds_only_its_earlier_replies()
    {
        var long_ = $"What stands in the way.\n{new string('x', 300)}";
        var ask = new AskWidget("a", MockWorld.Start, "Q?", long_, "", AskState.Open, [new WorldMessage("a", "Still stuck.", MockWorld.Start, false)]);

        var cut = RenderAsk(this, ask, expanded: false);

        // A long background shows its first line, which opens the whole.
        Assert.Equal("What stands in the way.", cut.Find(".background .first-line").TextContent);
        Assert.Single(cut.FindAll("form textarea"));
        Assert.Contains("1 reply", cut.Find("button.thread-toggle").TextContent);
        Assert.DoesNotContain("Still stuck.", cut.Markup);
    }

    [Fact]
    public void A_reply_box_is_there_only_where_the_question_can_be_answered()
    {
        var cut = View(Agent);
        PressLine(cut, "w3");

        Assert.Single(Li(cut, "w2").QuerySelectorAll(".thread form.say textarea"));
        Assert.Equal("Reply", Li(cut, "w2").QuerySelector(".thread form.say button")!.TextContent);
        Assert.Empty(Li(cut, "w3").QuerySelectorAll("form, textarea"));

        var open = new AskWidget("a", MockWorld.Start, "Q?", "Why.", "", AskState.Open, []);
        Assert.Empty(RenderAsk(this, open, canAnswer: false).FindAll("form, textarea"));
        Assert.Single(RenderAsk(this, open).FindAll("form textarea"));
        Assert.Empty(RenderAsk(this, open with { State = AskState.Withdrawn }).FindAll("form, textarea"));
        Assert.Empty(RenderAsk(this, open with { State = AskState.Answered }).FindAll("form, textarea"));
        Assert.NotNull(RenderAsk(this, open with { State = AskState.Withdrawn }).Find("article.widget.ask.withdrawn"));
        Assert.Contains("Withdrawn", RenderAsk(this, open with { State = AskState.Withdrawn }).Find("header").TextContent);
    }

    [Fact]
    public void An_open_question_is_replied_to_with_nothing_opened_first_and_the_words_go_to_its_node_and_item()
    {
        var commands = new FakeCommands();
        var cut = View(Agent, commands);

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
            Assert.Contains(option.CostToUndo, shown.QuerySelectorAll("p").Last().TextContent);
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
        Assert.Contains(label, article.QuerySelector(".why")!.TextContent);
        Assert.Contains(label, article.QuerySelector("header [data-tip]")!.GetAttribute("data-tip"));

        var staked = RenderChoose(this, choose with { Stake = "A stale index would be wrong.", ProceedsMeanwhile = false });
        Assert.Contains("A stale index would be wrong.", staked.Find(".stake").TextContent);
        var waits = staked.Find("header [data-tip]").GetAttribute("data-tip");
        Assert.DoesNotContain(label, waits);

        // With nothing elevated there is nothing to go on with, whatever the widget says of meanwhile.
        var none = RenderChoose(this, choose with { Elevated = null });
        Assert.Equal(waits, none.Find("header [data-tip]").GetAttribute("data-tip"));
        Assert.Empty(none.FindAll(".tag.recommended, .why"));
    }

    [Fact]
    public void Taking_an_option_sends_its_id_and_something_else_sends_words_and_no_option()
    {
        var commands = new FakeCommands();
        var cut = View(Agent, commands);
        var choose = Widget<ChooseWidget>(Agent, "w4");
        var take = Li(cut, "w4").QuerySelectorAll("button").Where(b => b.TextContent == "Choose").ToList();

        Assert.Equal(choose.Options.Select(o => $"Take the option {o.Label}"), take.Select(b => b.GetAttribute("aria-label")));

        // A choice that was taken stands as sent until the conversation shows it, so each answer is given to a page of its own.
        take[1].Click();
        Services.GetRequiredService<SentMoves>().Forget($"answer {Agent} w4");
        take = [.. Li(cut, "w4").QuerySelectorAll("button").Where(b => b.TextContent == "Choose")];
        take[2].Click();

        Assert.Equal([(Agent, "w4", "row-per-try", (string?)null), (Agent, "w4", "event-log", (string?)null)], commands.Answered);

        Services.GetRequiredService<SentMoves>().Forget($"answer {Agent} w4");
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
        var cut = Panel();
        await Select(cut, Agent);

        cut.Find("li[data-item=w4] button[aria-label='Take the option An event log']").Click();

        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("li[data-item=w4] article.widget.choose.chosen")));
        cut.Find("li[data-item=w4] button.ended-line").Click();
        var article = cut.Find("li[data-item=w4] article");
        Assert.Equal("Taken by you", article.QuerySelector(".tag.taken")!.TextContent);
        Assert.Contains("An event log", article.QuerySelector("li.taken")!.TextContent);
        Assert.Empty(article.QuerySelectorAll("button:not(.ended-line), textarea, form, details:not(.fold)"));
        Assert.Contains("Chosen", article.QuerySelector(".ended-line")!.TextContent);
    }

    [Fact]
    public async Task Words_in_place_of_an_option_answer_the_choices_which_keep_their_place_in_time()
    {
        var cut = Panel();
        await Select(cut, Agent);
        string[] Order() => [.. cut.FindAll(".said-scroll .row > ol.said > li").Select(li => li.QuerySelector("[data-item]")?.GetAttribute("data-item") ?? "message")];
        var before = Order();

        cut.Find("li[data-item=w4] details.something-else textarea").Input("None of these");
        cut.Find("li[data-item=w4] details.something-else form").Submit();

        cut.WaitForAssertion(() => Assert.DoesNotContain(cut.FindAll("[data-open-action]"), e => e.GetAttribute("data-item") == "w4"));
        Assert.Equal(before, Order());
        cut.Find("li[data-item=w4] button.ended-line").Click();
        Assert.Contains("None of these", cut.Find("li[data-item=w4]").TextContent);
        Assert.Empty(cut.FindAll("li[data-item=w4] article.widget.ask"));
        Assert.Equal("None of these", Widget<ChooseWidget>(Agent, "w4").Replies[0].Text);
    }

    // C3

    [Fact]
    public void A_widget_that_is_not_open_has_no_controls()
    {
        var cut = View(Desk);

        foreach (var item in new[] { "w3", "w4" })
        {
            PressLine(cut, item);
            Assert.Empty(Li(cut, item).QuerySelectorAll("button:not(.ended-line), textarea, form, details:not(.fold), input"));
            Assert.NotNull(Li(cut, item).QuerySelector("article.widget.choose.chosen"));
        }

        var agent = View(Agent);
        PressLine(agent, "w3");
        Assert.Empty(Li(agent, "w3").QuerySelectorAll("form, textarea"));
        Assert.Equal(["thread-toggle"], Li(agent, "w3").QuerySelectorAll("button:not(.ended-line)").Select(b => b.ClassName));

        // Nor have chosen choices where answering is allowed.
        var choose = Widget<ChooseWidget>(Agent, "w4") with { State = ChooseState.Chosen, Taken = "one-row", TakenBy = "you" };

        var chosen = RenderChoose(this, choose, canAnswer: true);

        Assert.Empty(chosen.FindAll("button, textarea, form, details:not(.fold)"));
        Assert.Equal("Taken by you", chosen.Find(".tag.taken").TextContent);
        Assert.Single(chosen.FindAll(".tag.taken"));
        Assert.Empty(chosen.FindAll(".meanwhile"));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Without_a_node_that_may_be_talked_to_or_without_commands_no_widget_can_be_answered(bool talk, bool commands)
    {
        var recorded = new FakeCommands();
        var cut = View(Agent, recorded, talk: talk, withCommands: commands);

        Assert.Empty(cut.FindAll("form, textarea, details:not(.fold), button[aria-label^='Take the option']"));
        Assert.Empty(cut.FindAll("section.conversation > form.say"));
        Assert.Empty(Li(cut, "w2").QuerySelectorAll("button"));
        // What waits is still shown as waiting.
        Assert.Equal(2, cut.FindAll("[data-open-action]").Count);
        Assert.Empty(recorded.Answered);
    }

    // C4

    [Fact]
    public void A_widget_of_an_unknown_tool_shows_its_name_and_arguments_as_text_and_nothing_to_press()
    {
        var cut = View(Desk);
        var other = Widget<OtherWidget>(Desk, "w5");
        PressLine(cut, "w5");

        var article = Li(cut, "w5").QuerySelector("article.widget.other")!;
        Assert.Equal("estimate", article.QuerySelector(".tool")!.TextContent);
        Assert.Equal(other.Arguments.Select(a => a.Key), article.QuerySelectorAll("dl dt").Select(d => d.TextContent));
        Assert.Equal(other.Arguments.Select(a => a.Value), article.QuerySelectorAll("dl dd").Select(d => d.TextContent));
        Assert.Empty(article.QuerySelectorAll("button:not(.ended-line), textarea, form, input, details, a"));

        // An argument that looks like markup is shown as text.
        other = new OtherWidget("estimate", "Desk", MockWorld.Start, [new("size", Samples.Markup)]);
        var drawn = Render<OtherView>(p => p.Add(x => x.Item, new ConversationItem("x", Widget: other)));

        Assert.Equal(Samples.Markup, drawn.Find("dd").TextContent);
        Assert.Empty(drawn.FindAll("script"));
    }

    // C5

    [Fact]
    public void The_open_cards_are_exactly_the_open_widgets_each_with_its_question()
    {
        var cut = View(Agent);

        var open = cut.FindAll("[data-open-action]").OrderBy(e => e.GetAttribute("data-item"), StringComparer.Ordinal).ToList();

        Assert.Equal(["w2", "w4"], open.Select(e => e.GetAttribute("data-item")));
        Assert.Contains(Widget<AskWidget>(Agent, "w2").Question, open[0].TextContent);
        Assert.Contains(Widget<ChooseWidget>(Agent, "w4").Fork, open[1].TextContent);
        Assert.Empty(View(Desk).FindAll("[data-open-action]"));
    }

    [Fact]
    public async Task No_card_is_left_open_once_nothing_is_open()
    {
        var cut = Panel();
        await Select(cut, Agent);
        Assert.Equal(2, cut.FindAll("[data-open-action]").Count);

        cut.Find("li[data-item=w4] button[aria-label^='Take the option']").Click();
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-open-action]")));
        cut.Find("li[data-item=w2] .thread textarea").Input("Skip it");
        cut.Find("li[data-item=w2] .thread form").Submit();
        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start.AddSeconds(2));

        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-open-action]")));
    }

    // C6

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

    // C7

    [Fact]
    public void Every_control_in_a_widget_has_a_name_to_be_spoken()
    {
        var cut = View(Agent);
        OpenEndedLines(cut);
        foreach (var toggle in cut.FindAll("button.thread-toggle[aria-expanded=false]").Select((_, n) => n).ToList())
        {
            cut.FindAll("button.thread-toggle[aria-expanded=false]")[0].Click();
        }

        var controls = cut.FindAll(".widget button, .widget textarea, .widget summary, .widget input");
        Assert.True(controls.Count >= 10, $"Only {controls.Count} controls were found.");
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

        Assert.Equal(7, seen);
    }

    [Fact]
    public void Advice_is_marked_so_can_be_chosen_and_is_not_among_what_waits()
    {
        var item = World.Conversation(Desk)!.Items.Single(i => i.Widget is ChooseWidget { Advice: true });

        var card = Li(View(Desk), item.Id).QuerySelector("article")!;

        Assert.Contains("Advice", card.TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Waiting on you", card.TextContent, StringComparison.Ordinal);
        Assert.Contains(card.QuerySelectorAll("button"), b => b.TextContent.Trim() == "Choose");
        Assert.DoesNotContain(World.Conversation(Desk)!.OpenWidgets, open => open.Id == item.Id);
    }

    [Fact]
    public void A_question_that_is_advice_is_marked_so_and_can_be_replied_to()
    {
        var card = RenderAsk(this, new AskWidget("a", MockWorld.Start, "Q?", "", "", AskState.Open, []) { Advice = true });

        Assert.Contains("Advice", card.Find("header").TextContent, StringComparison.Ordinal);
        Assert.DoesNotContain("Waiting on you", card.Markup, StringComparison.Ordinal);
        Assert.Single(card.FindAll("form textarea"));
    }

    [Fact]
    public void Everything_that_can_be_pressed_in_a_widget_is_a_native_control()
    {
        var cut = View(Agent);
        var desk = View(Desk);

        foreach (var view in new[] { cut, desk })
        {
            OpenEndedLines(view);
            var clickable = view.FindAll(".widget *").Where(e => e.Attributes.Any(a => a.Name.StartsWith("blazor:onclick", StringComparison.Ordinal))).ToList();
            Assert.All(clickable, e => Assert.Contains(e.LocalName, new[] { "button", "a", "summary" }));
        }

        Assert.Contains(cut.FindAll(".widget *"), e => e.HasAttribute("blazor:onclick"));
        Assert.Empty(cut.FindAll(".widget [onclick], .widget [role=button]"));
    }
}

/// <summary>A tool nobody built a view for: it can be open, so it can be answered.</summary>
public sealed record VoteWidget(string From, DateTimeOffset At, string Motion) : Widget("vote", From, At)
{
    public override PendingState Pending => PendingState.Open;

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

/// <summary>A third widget, open, is drawn by the component its row names, as an open card, and answered through the commands.</summary>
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
    public void An_open_widget_of_a_third_tool_is_drawn_by_its_row_as_an_open_card_and_may_be_answered()
    {
        var commands = new FakeCommands();
        var cut = View(commands, WidgetTable.Default.With<VoteView>("vote"));

        var drawn = cut.Find("li[data-item=v1] .vote-view");
        Assert.Equal("yes", drawn.GetAttribute("data-can-answer"));
        Assert.Empty(cut.FindAll("li[data-item=v1] article"));
        Assert.Contains(cut.FindAll("[data-open-action]"), e => e.GetAttribute("data-item") == "v1");
        Assert.Equal(3, cut.FindAll("[data-open-action]").Count);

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
        Assert.Contains(cut.FindAll("[data-open-action]"), e => e.GetAttribute("data-item") == "v1");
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
        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        // The task stands at the top and the agent in the task's scene.
        foreach (var id in new[] { task, agent })
        {
            var waits = Waits(cut, id)!;
            Assert.Contains("sign-awaiting", waits.ClassList);
            Assert.Equal(AwaitingPath, waits.QuerySelector("path")!.GetAttribute("d"));
            Assert.NotEqual(NodeState.AwaitingHuman, World.World.Find(id)!.State);
            Assert.All(Marks(cut).Where(m => m.Key != id), m => Assert.Null(m.Value.QuerySelector(".sign.waits")));
            Enter(cut, task);
        }

        await World.AnswerAsync(agent, "w4", "one-row", null);
        await World.AnswerAsync(agent, "w2", null, "Skip it.");
        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start.AddSeconds(2));
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Null(Waits(cut, agent));
        Session.Show(World.World);
        Enter(cut, null);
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
        // WorldColumn.razor compares a badge's label with "Waiting on you".
        Assert.Equal("Waiting on you", GroupOf(cut, task.Id));
        Assert.Equal(["Running"], row.QuerySelectorAll(".badge").Select(b => b.TextContent));

        await cut.InvokeAsync(() => Session.Select(task.Id));

        cut.WaitForAssertion(() => Assert.Equal(["Running", "Waiting on you"], cut.FindAll("aside.column .column-head .badge").Select(b => b.TextContent)));
    }

    [Fact]
    public async Task The_row_never_and_the_columns_head_once_says_waiting_on_you_for_a_task_at_its_gate()
    {
        Open("three-repositories");
        var cut = RenderList();

        foreach (var node in World.World.Nodes.Where(n => n.Kind == NodeKind.Task))
        {
            Assert.DoesNotContain("Waiting on you", cut.Find($"[id='row:{node.Id}']").QuerySelectorAll(".badge").Select(b => b.TextContent));
            await cut.InvokeAsync(() => Session.Select(node.Id));
            var badges = cut.FindAll("aside.column .column-head .badge").Select(b => b.TextContent).ToList();
            Assert.Equal(node.WaitsOnHuman ? 1 : 0, badges.Count(b => b == "Waiting on you"));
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

    // In the column the heading, the toolbar and the line of facts are drawn above the detail, not by it.
    private static string Headless(string markup) => Regex.Replace(markup, @"<div class=""(task-head|toolbar)[^""]*""[^>]*>.*?</div>\s*|<details class=""task-facts"".*?</details>\s*", "", RegexOptions.Singleline);

    private static string Plain(string markup) => Regex.Replace(markup, @"blazor:(on[a-z]+|elementReference)=""[^""]*""", "");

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

        Assert.Equal(Headless(Plain(onPage.Markup)).Trim(), Plain(inColumn.Markup).Trim());
        Assert.NotEmpty(inColumn.Markup);
        Assert.Equal(task, inColumn.Instance.Task);
        Assert.Empty(list.FindAll("aside.column section.conversation, aside.column .docked, aside.column form.say, aside.column textarea"));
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
    public void The_column_shows_the_tasks_own_facts_and_steps(string name)
    {
        var task = Sample(name);
        var detail = Column(task).Find("aside.column .column-detail");

        Assert.Equal(Format.FirstLine(task.Description, 200), detail.QuerySelector(".column-head h2")!.TextContent);
        Assert.Equal(Format.Label(task), detail.QuerySelector(".column-head .badge")!.TextContent);
        var facts = detail.QuerySelectorAll("details.task-facts .facts div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent.Trim());
        Assert.Equal(task.TaskId, facts["Id"]);
        Assert.Equal(FakeFeed.DemoPath, facts["Folder"]);
        Assert.Equal("reviewed", facts["Workflow"]);
        Assert.Equal($"salon/{task.TaskId}", facts["Branch"]);
        Assert.StartsWith("aaaaaaaa to ", facts["Commits"]);
        Assert.StartsWith($"{task.EventCount} ", facts["Events"]);
        Assert.Equal(Format.Day(task.StartedAt), facts["Started"]);
        Assert.EndsWith($"(last {Format.Day(task.LastEventAt)})", facts["Events"]);
        Assert.NotEqual(task.StartedAt, task.LastEventAt);
    }

    [Fact]
    public void A_task_at_its_gate_shows_the_decision_in_the_column()
    {
        var task = Samples.AtGate();
        var column = Column(task).Find("aside.column");

        Assert.Contains("At approve", column.QuerySelector(".banner.awaiting")!.TextContent);
        Assert.Contains($"salon decide {task.TaskId} approve", column.QuerySelector(".commands")!.TextContent);
    }

    [Fact]
    public void An_escalated_task_says_why_it_stopped()
    {
        var escalated = Column(Samples.Escalated()).Find("aside.column .column-detail .banner.escalated").TextContent;

        Assert.Contains("At check", escalated);
        Assert.Contains("Loop limit of 3 used up", escalated);
    }

    [Fact]
    public void A_task_over_budget_says_how_much_was_used()
    {
        var budget = Column(Samples.OverBudget()).Find("aside.column .column-detail .banner.escalated").TextContent;

        Assert.Contains("tokens", budget);
        Assert.Contains("575", budget);
        Assert.Contains("500", budget);
    }

    [Fact]
    public void A_running_task_with_nothing_driving_it_says_so_and_how_to_resume()
    {
        var idle = Samples.Running();

        var column = Column(idle).Find("aside.column");

        Assert.Contains("Stalled", column.QuerySelector(".banner.failed[role=alert]")!.TextContent);
        Assert.Contains($"salon resume {idle.TaskId}", column.QuerySelector(".commands")!.TextContent);
    }

    [Fact]
    public void A_running_task_names_the_process_driving_it()
    {
        var driven = Column(Samples.Running() with { DrivenBy = 4242 }).Find("aside.column .column-detail");

        Assert.Contains("<dt>Process</dt><dd><code>4242</code></dd>", driven.InnerHtml);
        Assert.DoesNotContain("salon resume", driven.TextContent);
    }

    [Fact]
    public void A_long_description_is_read_whole_in_the_brief_tab()
    {
        var column = Column(Samples.Running() with { Description = "First line of it\nSecond line of it" });

        column.FindAll("aside.column [role=tab]").Single(t => t.TextContent == "Brief").Click();

        Assert.Equal("First line of it", column.Find("aside.column .column-head h2").TextContent);
        Assert.Contains("Second line of it", column.Find("aside.column [role=tabpanel] .task-description").TextContent);
    }

    [Fact]
    public void A_log_that_cannot_be_read_is_said_in_the_column()
    {
        var detail = Column(Samples.Running() with { Problem = "line 4 cannot be read" }).Find("aside.column .column-detail");

        var banner = detail.QuerySelector(".banner.failed[role=alert]")!.TextContent;
        Assert.Contains("line 4 cannot be read", banner);
    }
}
