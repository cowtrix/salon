using AngleSharp.Dom;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Salon.Core;
using Salon.UI.Layout;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class AskAboutLandingTests : PlaneContext
{
    private static readonly Address Plan = new("TST", "PL", 1);

    private sealed class Feed : ITaskFeed
    {
        public event Action? Changed;

        public IReadOnlyList<RepositoryView> Repositories { get; set; } =
            [new("r", @"C:\work\r") { Checkout = "one" }, new("q", @"C:\work\q") { Checkout = "two" }];

        public IReadOnlyList<RepositoryPlan> Plans { get; set; } = [];

        public string? Problem => null;

        public IReadOnlyList<TaskView> Tasks => [];

        public IReadOnlyList<TaskView> Archived => [];

        public TaskView? Find(string repository, string taskId) => null;

        public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);

        public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);

        public void Publish() => Changed?.Invoke();
    }

    private sealed class Commands : ITaskCommands
    {
        public List<(QuoteReference About, string Question)> Asked { get; } = [];

        public List<(string Node, string Text)> Sent { get; } = [];

        public CommandOutcome Reply { get; set; } = new(true, "");

        public TaskCompletionSource<CommandOutcome>? Held { get; set; }

        public Task<CommandOutcome> AskDeskAsync(QuoteReference about, string question)
        {
            Asked.Add((about, question));
            return Held?.Task ?? Task.FromResult(Reply);
        }

        public TaskCompletionSource<CommandOutcome>? SendHeld { get; set; }

        public Task<CommandOutcome> SendAsync(string nodeId, string text)
        {
            Sent.Add((nodeId, text));
            return SendHeld?.Task ?? Task.FromResult(Reply);
        }

        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Task.FromResult(Reply);

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Task.FromResult(Reply);

        public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(Reply);

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(Reply);

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => Task.FromResult(Reply);

        public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive) => Task.FromResult(Reply);
    }

    private sealed class Moves : IPlanMoves;

    private readonly Feed _feed = new();
    private readonly ChattyFeed _world = new();
    private readonly Commands _commands = new();
    private readonly Calls _calls = new();
    private bool _talk;

    private static PlanLandingView Landing(long seq = 1, params GateQuote[] quotes) => new("d", "The moves land.", "abcdef0123456789", Waits: true, Approved: false)
    {
        Quotes = quotes.Length > 0 ? quotes : [new("docs/a.md", "First.", true), new("docs/a.md", "Second.", true), new("docs/b.md", "", false)],
        Record = new QuoteRecord(seq, "abcdef0123456789"),
        Checkout = "one",
    };

    private static PlanView With(PlanLandingView landing) => new()
    {
        Address = Plan,
        Title = "T",
        Runs = true,
        Steps = [new PlanStepView { Letter = "d", Text = "The moves land.", State = PlanStepState.AtGate }],
        Landing = landing,
    };

    private void Show(PlanLandingView landing)
    {
        _feed.Plans = [new RepositoryPlan("r", With(landing))];
        var world = WorldView.Of([new("r"), new("q")], [], _feed.Plans);
        // As the server marks them: a Desk and a live plan's owner may be talked to.
        _world.World = _talk ? new WorldView([.. world.Nodes.Select(n => n.Kind is NodeKind.Desk or NodeKind.Plan ? n with { MayBeTalkedTo = true } : n)], world.Links) : world;
        Session.Show(_world.World);
    }

    private (IRenderedComponent<WorldColumn> Column, IRenderedComponent<CommandBar> Bar) Page(PlanLandingView? landing = null, bool readOnly = false)
    {
        Open("quiet-task", show: false);
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<IWorldFeed>(_world);
        // A server takes both or neither.
        if (!readOnly)
        {
            Services.AddSingleton<IPlanMoves>(new Moves());
            WithCommands(_commands);
        }

        Services.AddSingleton<IJSRuntime>(_calls);
        Show(landing ?? Landing());
        Session.Select(WorldView.PlanNodeId("r", Plan));
        return (Render<WorldColumn>(p => p.Add(x => x.Session, Session)), Render<CommandBar>());
    }

    private static IReadOnlyList<IElement> Asks(IRenderedComponent<WorldColumn> column) => column.FindAll("button.ask-desk");

    private static IElement Box(IRenderedComponent<CommandBar> bar) => bar.Find("textarea.bar-input");

    private static string Value(IRenderedComponent<CommandBar> bar) => Box(bar).GetAttribute("value") ?? "";

    private static void Type(IRenderedComponent<CommandBar> bar, string text) => Box(bar).Input(text);

    private static void Enter(IRenderedComponent<CommandBar> bar) => bar.Find("form.bar").Submit();

    private static IElement Button(IRenderedComponent<CommandBar> bar, string text) => bar.FindAll("button").Single(b => b.TextContent.Trim() == text);

    private static string Subject(IRenderedComponent<CommandBar> bar) => bar.Find(".bar-subject").TextContent;

    private Task Select(IRenderedComponent<CommandBar> bar, string node) => bar.InvokeAsync(() => Session.Select(node));

    private static readonly GateQuote[] Accounts =
    [
        new("account of TST-PL-1a", "Built.", true),
        new("docs/a.md", "First.", true),
        new("account of TST-PL-1b", "", false),
    ];

    private static IReadOnlyList<IElement> Evidence(IRenderedComponent<WorldColumn> column) => column.FindAll(".evidence-source button.long-open");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_a_found_account_has_evidence_on_the_plan_and_its_gate_also_where_the_page_only_reads(bool readOnly)
    {
        _world.Came = new([], [new("TST-TK-1#4", ReferenceReport.Missing)]);
        var (column, bar) = Page(Landing(1, Accounts), readOnly);

        Assert.Equal("Evidence for TST-PL-1a", Assert.Single(Evidence(column)).GetAttribute("aria-label"));
        await column.InvokeAsync(() => Session.Select(WorldView.PlanStepNodeId("r", Plan, "d")));
        column.Render();
        Assert.Empty(_world.Read);
        var selected = Session.Selected;

        Evidence(column).Single().Click();

        var dialog = column.Find("[role=dialog]").TextContent;
        Assert.Contains("Origin unknown: ", dialog);
        Assert.Contains("TST-TK-1#4", dialog);
        column.Find("button.long-close").Click();
        Assert.Empty(column.FindAll("[role=dialog]"));
        Assert.Equal(new QuoteReference("r", "one", Plan, "d", "abcdef0123456789", 1, 0), Assert.Single(_world.Read));
        Assert.Equal(selected, Session.Selected);
        Assert.Empty(_commands.Asked);
        Assert.Empty(_commands.Sent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_origin_matched_by_its_words_says_that_salon_did_not_record_it(bool byWords)
    {
        var origin = new QuoteOrigin(new RecordReference(null, null, "TST-TK-1", "log", 4), "TST-TK-1", "implement", 2, byWords);
        _world.Came = new([new(origin, new StartEvidence(null, null, ReferenceReport.Missing))], []);
        var (column, _) = Page(Landing(1, Accounts));

        Evidence(column).Single().Click();

        var dialog = column.Find("[role=dialog]").TextContent;
        Assert.Contains("TST-TK-1, step implement, attempt 2", dialog);
        Assert.Equal(byWords, dialog.Contains("Matched by its words: salon did not record this origin."));
    }

    [Fact]
    public void Opening_evidence_leaves_a_draft_and_the_selection_as_they_were()
    {
        _world.Came = new([], [], "No finish holds these words.");
        var (column, bar) = Page(Landing(1, Accounts));
        Type(bar, "for the desk");

        Evidence(column).Single().Click();

        Assert.Contains("No finish holds these words.", column.Find("[role=dialog]").TextContent);
        column.Find("button.long-close").Click();
        Assert.Equal("for the desk", Value(bar));
        Assert.Equal(WorldView.PlanNodeId("r", Plan), Session.Selected);
    }

    [Theory]
    [InlineData("unrecorded", "cannot name the record")]
    [InlineData("unread", "The evidence cannot be read.")]
    public void Where_nothing_can_be_read_the_dialog_says_so(string how, string said)
    {
        var (column, _) = Page(how == "unrecorded" ? Landing(1, Accounts) with { Record = null } : Landing(1, Accounts));

        Evidence(column).Single().Click();

        Assert.Contains(said, column.Find("[role=dialog]").TextContent);
    }

    [Fact]
    public void Only_a_found_quotation_is_asked_about_and_passages_of_one_name_are_told_apart()
    {
        var (column, bar) = Page();

        Assert.Equal(["Ask Desk about docs/a.md (1 of 2)", "Ask Desk about docs/a.md (2 of 2)"], Asks(column).Select(b => b.GetAttribute("aria-label")));
        Asks(column)[1].Click();

        bar.WaitForAssertion(() => Assert.Contains("docs/a.md (2 of 2)", Subject(bar)));
        Assert.Contains("TST-PL-1 gate d", Subject(bar));
        Assert.Contains("abcdef012345", Subject(bar));
        Assert.Equal("To Desk in r · Question", System.Text.RegularExpressions.Regex.Replace(bar.Find(".bar-to").TextContent.Trim(), @"\s+", " "));
        Assert.Equal(WorldView.PlanNodeId("r", Plan), Session.Selected);
        Assert.Empty(column.FindAll("textarea"));
        // The panel is opened, then the box focused.
        bar.WaitForAssertion(() => Assert.Contains(_calls.Made, c => c.Name == "open"));
        Assert.Contains(_calls.Made, c => c.Name.EndsWith(".focus", StringComparison.Ordinal));

        Type(bar, "Why?");
        Enter(bar);

        bar.WaitForAssertion(() => Assert.Equal([(new QuoteReference("r", "one", Plan, "d", "abcdef0123456789", 1, 1), "Why?")], _commands.Asked));
        Assert.Empty(bar.FindAll(".bar-subject"));
        Assert.Empty(_commands.Sent);
    }

    private static readonly string PlanNode = WorldView.PlanNodeId("r", Plan);

    private const string DeskNode = "r/@desk";

    private (IRenderedComponent<WorldColumn> Column, IRenderedComponent<CommandBar> Bar) Talking()
    {
        _talk = true;
        return Page();
    }

    private void Ask(IRenderedComponent<WorldColumn> column, IRenderedComponent<CommandBar> bar, string words)
    {
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, words);
        Enter(bar);
    }

    [Fact]
    public void A_question_that_reads_as_a_hand_over_is_asked_in_those_words()
    {
        var (column, bar) = Page();

        Ask(column, bar, "/handover");

        bar.WaitForAssertion(() => Assert.Equal("/handover", Assert.Single(_commands.Asked).Item2));
    }

    [Fact]
    public void A_sent_question_holds_the_bar_on_the_desk_and_a_line_typed_there_goes_to_the_desk_alone()
    {
        var (column, bar) = Talking();
        Type(bar, "for the owner");
        Assert.Equal(PlanNode, Session.Listener?.Id);
        var opened = _calls.Made.Count(c => c.Name == "open");

        Ask(column, bar, "Why?");

        bar.WaitForAssertion(() => Assert.Equal(DeskNode, Session.Listener?.Id));
        Assert.Empty(bar.FindAll(".bar-subject"));
        Assert.Equal(PlanNode, Session.Selected);
        Assert.Equal("", Value(bar));
        Assert.Equal("To Desk in r", System.Text.RegularExpressions.Regex.Replace(bar.Find(".bar-to").TextContent.Trim(), @"\s+", " "));
        bar.WaitForAssertion(() => Assert.True(_calls.Made.Count(c => c.Name == "open") > opened));

        Type(bar, "And how?");
        Enter(bar);

        bar.WaitForAssertion(() => Assert.Equal([(DeskNode, "And how?")], _commands.Sent));
        Assert.Single(_commands.Asked);

        Button(bar, "Back to Owner of TST-PL-1").Click();

        Assert.Equal(PlanNode, Session.Listener?.Id);
        Assert.Equal(PlanNode, Session.Selected);
        Assert.Equal("for the owner", Value(bar));
        Enter(bar);
        bar.WaitForAssertion(() => Assert.Equal([(DeskNode, "And how?"), (PlanNode, "for the owner")], _commands.Sent));
    }

    [Fact]
    public async Task A_change_of_selection_turns_the_bar_back_and_unsent_words_to_the_desk_wait_for_the_next_hold()
    {
        var (column, bar) = Talking();
        Type(bar, "for the owner");
        Ask(column, bar, "Why?");
        bar.WaitForAssertion(() => Assert.Equal(DeskNode, Session.Listener?.Id));
        Type(bar, "half written");

        await Select(bar, WorldView.PlanStepNodeId("r", Plan, "d"));
        await Select(bar, PlanNode);

        Assert.Equal(PlanNode, Session.Listener?.Id);
        Assert.Equal("for the owner", Value(bar));
        column.Render();
        Ask(column, bar, "And?");
        bar.WaitForAssertion(() => Assert.Equal("half written", Value(bar)));
        Assert.Equal(DeskNode, Session.Listener?.Id);
    }

    [Fact]
    public void A_refused_question_holds_nothing()
    {
        _commands.Reply = new CommandOutcome(false, "Not sent. This landing no longer waits.");
        var (column, bar) = Talking();

        Ask(column, bar, "Why?");

        bar.WaitForAssertion(() => Assert.Equal("Not sent. This landing no longer waits.", bar.Find(".bar-said.failed").TextContent));
        Assert.Equal(PlanNode, Session.Listener?.Id);
        Assert.Equal("Why?", Value(bar));
        Assert.Empty(bar.FindAll("button.bar-back"));
    }

    [Fact]
    public void A_line_sent_with_nothing_held_goes_to_the_selections_listener()
    {
        var (_, bar) = Talking();

        Type(bar, "for the owner");
        Enter(bar);

        bar.WaitForAssertion(() => Assert.Equal([(PlanNode, "for the owner")], _commands.Sent));
    }

    [Fact]
    public async Task The_gate_step_offers_the_same_control()
    {
        var (column, bar) = Page();

        await Select(bar, WorldView.PlanStepNodeId("r", Plan, "d"));
        column.Render();
        Asks(column)[0].Click();

        bar.WaitForAssertion(() => Assert.Contains("docs/a.md (1 of 2)", Subject(bar)));
    }

    [Theory]
    [InlineData("approved")]
    [InlineData("unrecorded")]
    public async Task A_landing_that_is_approved_or_cannot_be_named_has_no_control(string how)
    {
        var (column, bar) = Page(how == "approved" ? Landing() with { Approved = true } : Landing() with { Record = null });

        Assert.Empty(Asks(column));
        await Select(bar, WorldView.PlanStepNodeId("r", Plan, "d"));
        column.Render();
        Assert.Empty(Asks(column));
    }

    [Fact]
    public async Task A_question_keeps_its_subject_and_leaves_an_ordinary_draft_as_it_was()
    {
        var (column, bar) = Page();
        Type(bar, "for the desk");
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.Equal("", Value(bar)));
        Type(bar, "Why?");

        await Select(bar, WorldView.PlanStepNodeId("r", Plan, "d"));

        Assert.Equal("Why?", Value(bar));
        Assert.Contains("docs/a.md (1 of 2)", Subject(bar));

        Button(bar, "Cancel").Click();

        Assert.Equal("for the desk", Value(bar));
        var back = Assert.Single(_calls.Made, c => c.Name == "back");
        Assert.Equal("[data-ask=\"r TST-PL-1 d 1 0\"]", ((string[])back.Args[0]!)[0]);

        bar.Find("button.bar-question").Click();

        Assert.Equal("Why?", Value(bar));
        Assert.Equal(WorldView.PlanNodeId("r", Plan), Session.Selected);
    }

    [Fact]
    public async Task A_plan_owners_draft_is_still_there_after_a_question()
    {
        var (column, bar) = Page();
        // An agent the person writes to, as they would a plan's owner.
        await bar.InvokeAsync(() =>
        {
            Session.Show(BarWorld.Of());
            Session.Select("r/t1/a");
        });
        Type(bar, "for the owner");
        await bar.InvokeAsync(() =>
        {
            Session.Show(_world.World);
            Session.Select(WorldView.PlanNodeId("r", Plan));
        });
        column.Render();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Assert.StartsWith("To Desk", bar.Find(".bar-to").TextContent.Trim());
        Type(bar, "Why?");

        await bar.InvokeAsync(() =>
        {
            Session.Show(BarWorld.Of());
            Session.Select("r/t1/a");
            Session.Talk();
        });

        bar.WaitForAssertion(() => Assert.Equal("for the owner", Value(bar)));
        Enter(bar);
        bar.WaitForAssertion(() => Assert.Equal([("r/t1/a", "for the owner")], _commands.Sent));
        Assert.Empty(_commands.Asked);
        Assert.NotEmpty(bar.FindAll("button.bar-question"));
    }

    [Fact]
    public async Task Another_repository_closes_the_composer_and_a_new_checkout_of_the_key_gets_nothing()
    {
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");

        await Select(bar, "q");

        Assert.Empty(bar.FindAll(".bar-subject"));
        Assert.Equal("", Value(bar));
        Assert.Equal("Question in r", bar.Find("button.bar-question").TextContent.Trim());

        bar.Find("button.bar-question").Click();

        Assert.Equal("Why?", Value(bar));
        Assert.Equal("r", Session.Repository);

        _feed.Repositories = [new("r", @"C:\work\other") { Checkout = "three" }];
        await bar.InvokeAsync(_feed.Publish);

        Assert.Empty(bar.FindAll(".bar-subject"));
        Assert.Empty(bar.FindAll("button.bar-question"));
        Assert.Equal("", Value(bar));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_second_ask_overwrites_an_unsent_question_only_when_told_to(bool discard)
    {
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why the first?");

        Asks(column)[1].Click();

        bar.WaitForAssertion(() => Assert.Equal("Why the first?", Value(bar)));
        Assert.Contains("docs/a.md (1 of 2)", bar.Find(".bar-source").TextContent);
        Button(bar, discard ? "Discard it and ask anew" : "Keep this question").Click();

        Assert.Equal(discard ? "" : "Why the first?", Value(bar));
        Assert.Contains(discard ? "(2 of 2)" : "(1 of 2)", bar.Find(".bar-source").TextContent);
        Assert.Empty(bar.FindAll("[aria-label='Unsent question']"));
    }

    [Fact]
    public void A_leading_stroke_is_words_in_a_question_and_a_command_otherwise()
    {
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));

        Type(bar, "/close");

        Assert.Empty(bar.FindAll("ul.commands-offered"));
        Assert.Empty(bar.FindAll("kbd.bar-key"));
        Assert.DoesNotContain("Command", bar.Find(".bar-to").TextContent);
        Enter(bar);
        bar.WaitForAssertion(() => Assert.Equal("/close", Assert.Single(_commands.Asked).Question));
        Assert.NotNull(Session.Selected);

        Type(bar, "/close");

        Assert.Contains("Command", bar.Find(".bar-to").TextContent);
        Enter(bar);
        bar.WaitForAssertion(() => Assert.Null(Session.Selected));
        Assert.Single(_commands.Asked);
    }

    [Fact]
    public async Task A_refused_question_is_kept_with_why_and_is_no_ordinary_message()
    {
        _commands.Reply = new CommandOutcome(false, "Not sent. This landing no longer waits.");
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Enter(bar);

        bar.WaitForAssertion(() => Assert.Equal("Not sent. This landing no longer waits.", bar.Find(".bar-said.failed").TextContent));
        Assert.Equal("Why?", Value(bar));

        await bar.InvokeAsync(async () =>
        {
            Show(Landing(seq: 2));
            _feed.Publish();
            await Task.CompletedTask;
        });
        column.Render();

        Assert.Contains("The landing has changed.", Subject(bar));
        Button(bar, "Go to the current landing").Click();
        Assert.Equal("Why?", Value(bar));

        // Only a new press takes the words to what is quoted now.
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.DoesNotContain("The landing has changed.", Subject(bar)));
        Assert.Equal("Why?", Value(bar));

        Button(bar, "Cancel").Click();
        await Select(bar, "r");

        Assert.Equal("", Value(bar));
        Assert.Empty(bar.FindAll(".bar-said"));
    }

    [Fact]
    public void A_saved_question_with_no_turn_is_sent_and_is_no_draft()
    {
        _commands.Reply = new CommandOutcome(true, "Said. The Desk has not taken its turn: no model");
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Enter(bar);

        bar.WaitForAssertion(() => Assert.Equal("Said. The Desk has not taken its turn: no model", bar.Find(".bar-said").TextContent));
        Assert.Equal("", Value(bar));
        Assert.Empty(bar.FindAll("button.bar-question"));
    }

    [Fact]
    public void A_question_can_be_written_while_the_desk_answers_and_only_send_is_held()
    {
        _world.Conversations["r/@desk"] = new([]) { Answering = true };
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");

        Assert.False(Box(bar).HasAttribute("disabled"));
        Assert.True(bar.Find("button.bar-send").HasAttribute("disabled"));
        Enter(bar);

        Assert.Empty(_commands.Asked);
        Assert.Equal("Why?", Value(bar));
    }

    [Fact]
    public async Task A_late_answer_sends_once_and_leaves_what_was_typed_since()
    {
        _commands.Held = new TaskCompletionSource<CommandOutcome>();
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Enter(bar);
        Enter(bar);
        Type(bar, "And how?");

        Assert.Single(_commands.Asked);
        await bar.InvokeAsync(() => _commands.Held.SetResult(new CommandOutcome(true, "")));

        bar.WaitForAssertion(() => Assert.False(bar.Find("button.bar-send").HasAttribute("disabled")));
        Assert.Equal("And how?", Value(bar));
    }

    [Fact]
    public async Task A_quotation_asked_for_while_a_question_is_on_its_way_is_opened_once_that_is_sent()
    {
        _commands.Held = new TaskCompletionSource<CommandOutcome>();
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Enter(bar);
        Asks(column)[1].Click();

        await bar.InvokeAsync(() => _commands.Held.SetResult(new CommandOutcome(true, "")));

        bar.WaitForAssertion(() => Assert.Contains("(2 of 2)", bar.Find(".bar-source").TextContent));
        Assert.Equal("", Value(bar));
        Assert.Empty(bar.FindAll("[aria-label='Unsent question']"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Words_on_their_way_go_to_a_new_quotation_only_if_the_send_is_refused(bool refused)
    {
        _commands.Held = new TaskCompletionSource<CommandOutcome>();
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Enter(bar);
        await bar.InvokeAsync(() =>
        {
            Show(Landing(seq: 2));
            _feed.Publish();
        });
        column.Render();

        Asks(column)[0].Click();

        Assert.Contains("The landing has changed.", Subject(bar));
        Assert.Empty(bar.FindAll("[aria-label='Unsent question']"));

        await bar.InvokeAsync(() => _commands.Held.SetResult(new CommandOutcome(!refused, refused ? "Not sent. The landing was quoted again." : "")));

        bar.WaitForAssertion(() => Assert.Equal(refused ? "Why?" : "", Value(bar)));
        Assert.DoesNotContain("The landing has changed.", Subject(bar));
    }

    [Fact]
    public async Task A_line_to_the_held_Desk_that_fails_after_the_hold_ended_waits_in_the_box_of_the_next_hold()
    {
        _talk = true;
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Enter(bar);
        bar.WaitForAssertion(() => Assert.NotNull(Session.Held));
        _commands.SendHeld = new TaskCompletionSource<CommandOutcome>();
        Type(bar, "And the keyboard?");
        Enter(bar);
        Assert.Equal("", Value(bar));

        await bar.InvokeAsync(Session.ReleaseHold);
        await bar.InvokeAsync(() => _commands.SendHeld.SetResult(new CommandOutcome(false, "Not sent.")));
        await bar.InvokeAsync(() => Session.HoldOnDesk("r"));

        bar.WaitForAssertion(() => Assert.Equal("And the keyboard?", Value(bar)));
    }

    [Fact]
    public async Task A_question_is_back_after_a_reload_behind_its_button_with_its_quotation_and_holds_nothing()
    {
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        var source = bar.Find(".bar-source").TextContent;
        var about = Assert.Single(Session.Questions.All).About;

        // As a reload leaves it: the session knows of no question and the browser still has it.
        await DisposeComponentsAsync();
        Session.Questions.Discard(Session.Questions.All[0]);
        var reloaded = Render<CommandBar>();

        reloaded.WaitForAssertion(() => Assert.NotEmpty(reloaded.FindAll("button.bar-question")));
        Assert.Null(Session.Questions.Composing);
        Assert.Null(Session.Held);
        Assert.Equal("", Value(reloaded));
        reloaded.Find("button.bar-question").Click();
        reloaded.WaitForAssertion(() => Assert.Equal("Why?", Value(reloaded)));
        Assert.Equal(source, reloaded.Find(".bar-source").TextContent);
        Assert.Equal(about, Session.Questions.Composing!.About);
    }

    [Fact]
    public async Task A_question_whose_words_only_the_browser_heard_is_back_after_a_reload()
    {
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        // The bar's script stores what is typed under the key on the box; the server hears none of it.
        _calls.Kept[bar.Find("textarea.bar-input").GetAttribute("data-keep")!] = "Why";

        await DisposeComponentsAsync();
        Session.Questions.Discard(Session.Questions.All[0]);
        var reloaded = Render<CommandBar>();

        reloaded.WaitForAssertion(() => Assert.NotEmpty(reloaded.FindAll("button.bar-question")));
        reloaded.Find("button.bar-question").Click();
        reloaded.WaitForAssertion(() => Assert.Equal("Why", Value(reloaded)));
    }

    [Fact]
    public async Task A_discarded_question_is_not_back_after_a_reload()
    {
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");

        Button(bar, "Discard").Click();
        Assert.Empty(_calls.Kept);
        await DisposeComponentsAsync();
        var reloaded = Render<CommandBar>();

        Assert.Empty(Session.Questions.All);
        Assert.Empty(reloaded.FindAll("button.bar-question"));
    }

    [Fact]
    public async Task A_question_on_its_way_is_not_kept_and_a_refused_one_is()
    {
        _commands.Held = new TaskCompletionSource<CommandOutcome>();
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Assert.Contains("Why?", _calls.Kept.Values);

        Enter(bar);
        Assert.Empty(_calls.Kept);

        await bar.InvokeAsync(() => _commands.Held.SetResult(new CommandOutcome(false, "Not sent.")));
        bar.WaitForAssertion(() => Assert.Contains("Why?", _calls.Kept.Values));
    }

    [Fact]
    public void A_stored_question_that_cannot_be_read_is_ignored()
    {
        var repository = new RepositoryView("r", @"C:\work\r") { Checkout = "one" };
        _calls.Kept[$"salon bar question {repository.Key} {repository.Checkout}"] = """{"About":{"Repository":"r"},"Source":1}""";
        _calls.Kept[$"salon bar question text {repository.Key} {repository.Checkout}"] = "Why?";

        var (_, bar) = Page();

        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll("textarea.bar-input")));
        Assert.Empty(Session.Questions.All);
        Assert.Empty(bar.FindAll("button.bar-question"));
    }

    [Fact]
    public async Task The_gate_named_over_the_question_leads_to_its_landing()
    {
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        await Select(bar, "r");

        Button(bar, "TST-PL-1 gate d").Click();

        Assert.Equal(WorldView.PlanNodeId("r", Plan), Session.Selected);
        Assert.Equal("Why?", Value(bar));
    }

    [Fact]
    public void A_question_set_aside_can_be_returned_to_from_inside_the_panel()
    {
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Button(bar, "Cancel").Click();

        bar.Find(".bar-panel .bar-kept button").Click();

        Assert.Equal("Why?", Value(bar));
    }

    [Fact]
    public async Task A_late_answer_touches_no_other_draft()
    {
        _commands.Held = new TaskCompletionSource<CommandOutcome>();
        var (column, bar) = Page();
        Asks(column)[0].Click();
        bar.WaitForAssertion(() => Assert.NotEmpty(bar.FindAll(".bar-subject")));
        Type(bar, "Why?");
        Enter(bar);
        Button(bar, "Cancel").Click();
        Type(bar, "for the desk");

        await bar.InvokeAsync(() => _commands.Held.SetResult(new CommandOutcome(true, "")));

        bar.WaitForAssertion(() => Assert.Empty(bar.FindAll("button.bar-question")));
        Assert.Equal("for the desk", Value(bar));
    }
}
