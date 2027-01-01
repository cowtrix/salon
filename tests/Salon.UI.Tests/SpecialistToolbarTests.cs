using AngleSharp.Dom;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>What each state of a Specialist offers.</summary>
public sealed class SpecialistActsTests
{
    private const string RepositoryHolds = "The Specialist Exports is held by the repository. Resume that instead.";

    private static string Shown(IReadOnlyList<Act> acts) => string.Join("|", acts.Select(a =>
        a.Label + (a.Main ? "*" : "") + (a.Withheld ? "?" : "") + (a.Disabled ? "-" : "") + (a.Ends ? "!" : "")));

    private static SpecialistActState State(
        bool active = true, bool difference = false, bool declined = false, bool paused = false, bool archived = false,
        bool failed = false, bool repositoryPaused = false, bool work = false, bool unable = false)
    {
        var grant = new Specialist("docs/salon/specialists/exports.json", new SpecialistDefinition { Name = "exports", Cap = 1 }, []);
        var standing = new SpecialistStanding("exports", active, unable ? null : grant, difference ? new SpecialistDifference(active ? grant : null, grant) : null, declined, [])
        {
            Paused = paused,
            Archived = archived,
        };
        return new SpecialistActState
        {
            Control = SpecialistControlState.Of(standing, new SpecialistWork(work, [])),
            Message = archived ? null : "Message",
            TurnFailed = failed,
            Pause = PauseHolds.Of(PauseSubject.Specialist("Exports"), node => repositoryPaused && node == PauseNode.Repository),
        };
    }

    [Fact]
    public void Each_state_offers_its_acts_in_order_with_the_main_one_first()
    {
        Assert.Equal("Activate*|Message", Shown(Acts.For(State(active: false, difference: true))));
        Assert.Equal("Message*|Pause|Abort|Rescan|Archive!", Shown(Acts.For(State())));
        Assert.Equal("Confirm*|Decline|Retry|Message|Pause|Abort|Rescan|Archive!", Shown(Acts.For(State(difference: true, failed: true))));
        Assert.Equal("Retry*|Message|Confirm|Pause|Abort|Rescan|Archive!", Shown(Acts.For(State(difference: true, declined: true, failed: true))));
        Assert.Equal("Resume*|Message|Abort|Rescan|Archive!", Shown(Acts.For(State(paused: true))));
        Assert.Equal("Confirm*|Decline|Resume|Message|Abort|Rescan|Archive!", Shown(Acts.For(State(difference: true, paused: true))));
        Assert.Equal("Message*|Resume?|Confirm|Pause|Abort|Rescan|Archive!", Shown(Acts.For(State(difference: true, declined: true, repositoryPaused: true))));
        Assert.Equal("", Shown(Acts.For(State(archived: true, difference: true))));
    }

    [Fact]
    public void Nothing_is_offered_that_the_engine_would_refuse()
    {
        // A turn is not given to what is paused, by itself or by its repository, or cannot run.
        Assert.DoesNotContain(Acts.For(State(failed: true, paused: true)), a => a.Kind == ActKind.Retry);
        Assert.DoesNotContain(Acts.For(State(failed: true, unable: true)), a => a.Kind is ActKind.Retry or ActKind.Rescan);
        var held = Acts.For(State(failed: true, repositoryPaused: true));
        Assert.DoesNotContain(held, a => a.Kind == ActKind.Retry);
        Assert.Equal(RepositoryHolds, held.Single(a => a is { Kind: ActKind.Resume, Withheld: true }).Tip);
        var archive = Acts.For(State(work: true)).Single(a => a.Kind == ActKind.Archive);
        Assert.True(archive.Disabled);
        Assert.Contains("has running work", archive.Tip);
    }

    [Fact]
    public void Where_no_act_is_one_to_be_taken_first_none_is_the_main_one()
    {
        var state = State(difference: true, declined: true, repositoryPaused: true) with { Message = null };

        Assert.DoesNotContain(Acts.For(state), a => a.Main);
    }
}

/// <summary>The person's acts on a Specialist, made from its column and walked in the mock's operating scene.</summary>
public sealed class SpecialistToolbarTests : PlaneContext
{
    private readonly Recording _commands;

    public SpecialistToolbarTests()
    {
        Open("specialist-operations");
        _commands = new Recording(World);
        Services.AddSingleton<ISpecialistCommands>(_commands);
    }

    private SpecialistPicture Picture(string name) => World.Specialist($"demo/@specialist/{name}")!;

    private IRenderedComponent<SpecialistColumn> Column(string name) =>
        Render<SpecialistColumn>(p => p.Add(x => x.Picture, Picture(name)).Add(x => x.Repository, "demo").Add(x => x.Session, Session).Add(x => x.Message, "Message"));

    private static IElement Button(IRenderedComponent<SpecialistColumn> column, string text) =>
        column.FindAll(".toolbar button").Single(b => b.TextContent == text);

    private static string[] Buttons(IRenderedComponent<SpecialistColumn> column) =>
        [.. column.FindAll(".toolbar button").Select(b => b.TextContent)];

    [Fact]
    public void A_difference_stands_drawn_with_what_is_the_same_behind_a_count_and_what_was_withdrawn()
    {
        var column = Column("mixed");

        Assert.Equal("Local grant", column.Find(".specialist-difference h3").TextContent);
        var waiting = column.FindAll(".specialist-difference > .grant-field");
        Assert.NotEmpty(waiting);
        Assert.All(waiting, field => Assert.Contains("waits for you", field.TextContent));
        Assert.Equal(["Current: light", "Proposed: light, reviewed"], Values(Field(column, "Workflows")));
        var same = column.Find(".grant-same");
        var unchanged = same.QuerySelectorAll(".grant-field");
        Assert.Equal($"{unchanged.Length} the same", same.QuerySelector("summary")!.TextContent);
        // One value, once, under no label.
        Assert.Empty(same.QuerySelectorAll("dt"));
        Assert.Single(Field(column, "Territory").QuerySelectorAll(".markdown"));
        Assert.Contains("Cap: 300,000 tokens, now 150,000 tokens", column.Find(".grant-withdrawn").TextContent);
        // Said to a paired device alone.
        Assert.Empty(column.FindAll(".at-machine"));
    }

    [Fact]
    public void With_nothing_accepted_only_the_proposed_values_are_shown()
    {
        var column = Column("dormant");

        Assert.All(column.FindAll(".grant-field"), field => Assert.Equal("Proposed", Assert.Single(field.QuerySelectorAll("dt")).TextContent));
        // A proposed value that is "None" is still shown.
        Assert.Equal(["Proposed: None"], Values(Field(column, "Rights")));
    }

    [Fact]
    public void A_long_goal_shows_its_first_line_and_opens_whole_and_stays_open_as_the_feed_reports_a_change()
    {
        var column = Column("mixed");
        var preview = column.Find("[aria-label^='Proposed goal:']");
        Assert.Equal("Mixed keep the documents true to what salon does.", preview.QuerySelector(".first-line")!.TextContent);

        preview.Click();
        column.Render(p => p.Add(x => x.Picture, Picture("mixed") with { Turning = true }));

        var dialog = column.Find("[role=dialog]");
        Assert.Equal("Proposed goal", dialog.GetAttribute("aria-label"));
        Assert.Contains("followed by one that mends it", dialog.TextContent);
    }

    private static IElement Field(IRenderedComponent<SpecialistColumn> column, string name) =>
        column.FindAll(".grant-field").Single(f => f.QuerySelector("h4")!.TextContent.Trim().StartsWith(name, StringComparison.Ordinal));

    private static string[] Values(IElement field) =>
        [.. field.QuerySelectorAll("dt").Zip(field.QuerySelectorAll("dd"), (label, value) => $"{label.TextContent}: {value.TextContent.Trim()}")];

    [Fact]
    public void Confirm_sends_the_difference_that_is_drawn_and_then_nothing_waits()
    {
        var column = Column("mixed");
        var drawn = _commands.Look("mixed").Standing.Difference!;

        Button(column, "Confirm").Click();

        column.WaitForAssertion(() => Assert.Empty(column.FindAll(".specialist-difference")));
        Assert.Equal(drawn.Fingerprint, _commands.Sent!.Fingerprint);
        Assert.Equal("mixed definition updated.", column.Find(".banner.passed").TextContent);
    }

    [Fact]
    public void Activate_on_a_dormant_specialist_is_refused_once_its_definition_changed_then_sent_again_from_the_redrawn_difference()
    {
        // The mock commits a new definition on the first act, so the first press is refused and the column draws that one.
        var column = Column("dormant");
        Button(column, "Activate").Click();
        column.WaitForAssertion(() => Assert.Contains("has changed since it was shown", column.Find(".banner.failed").TextContent));

        Button(column, "Activate").Click();

        column.WaitForAssertion(() => Assert.Equal("dormant is activated on this machine.", column.Find(".banner.passed").TextContent));
    }

    [Fact]
    public void State_read_again_from_the_feed_leaves_the_drawn_difference_and_what_the_buttons_send()
    {
        var column = Column("dormant");
        var drawn = _commands.Look("dormant").Standing.Difference!;
        _commands.Change("dormant");

        column.Render(p => p.Add(x => x.Picture, Picture("dormant") with { Turning = true }));

        Assert.Contains("200,000 tokens", column.Find(".specialist-difference").TextContent);
        Button(column, "Activate").Click();
        column.WaitForAssertion(() => Assert.Contains("has changed since it was shown", column.Find(".banner.failed").TextContent));
        Assert.Equal(drawn.Fingerprint, _commands.Sent!.Fingerprint);
        // A refused act draws the difference as it now is.
        Assert.Contains("300,000 tokens", column.Find(".specialist-difference").TextContent);
    }

    [Theory]
    [InlineData("phase")]
    [InlineData("turn")]
    [InlineData("tasks")]
    [InlineData("failure")]
    public async Task The_acts_follow_a_specialist_that_changed_outside_the_column_when_the_feed_says_so(string said)
    {
        var column = Column("quiet");
        var before = Picture("quiet");
        Assert.Contains("Pause", Buttons(column));

        await World.PauseAsync("demo", "quiet");
        column.Render(p => p.Add(x => x.Picture, said switch
        {
            "phase" => before with { Phase = SpecialistPhase.Paused },
            "turn" => before with { Turning = true },
            "tasks" => before with { Tasks = [new("DEM-TK-9", "Another export")] },
            _ => before with { Problem = "The turn was not given.", ProblemAt = 1 },
        }));

        column.WaitForAssertion(() => Assert.Contains("Resume", Buttons(column)));
        Assert.DoesNotContain("Pause", Buttons(column));
    }

    [Fact]
    public async Task A_paused_specialist_of_a_paused_repository_has_Resume_withheld_and_names_the_repository()
    {
        await World.PauseAsync("demo", "quiet");
        await ((IPauseCommands)World).PauseAsync("demo", PauseNode.Repository);

        var column = Column("quiet");

        var withheld = column.Find(".toolbar .withheld");
        Assert.Equal("Resume", withheld.TextContent);
        Assert.Contains("held by the repository", withheld.OuterHtml);
        Assert.DoesNotContain("Resume", Buttons(column));
    }

    [Theory]
    [InlineData(300_000, 420_000)]
    [InlineData(0, 2_000_000)]
    public void No_Retry_is_offered_where_a_spending_limit_would_stop_the_turn(long spent, long repositorySpent)
    {
        var failed = Picture("quiet") with { TurnFailed = true, Problem = "The turn was not given.", Spend = new(0, 300_000, 420_000, 2_000_000) };
        var column = Render<SpecialistColumn>(p => p.Add(x => x.Picture, failed).Add(x => x.Repository, "demo").Add(x => x.Session, Session));
        Assert.Contains("Retry", Buttons(column));

        column.Render(p => p.Add(x => x.Picture, failed with { Spend = new(spent, 300_000, repositorySpent, 2_000_000) }));

        Assert.DoesNotContain("Retry", Buttons(column));
    }

    [Fact]
    public void A_specialist_that_cannot_be_read_is_told_so_once()
    {
        var column = Render<SpecialistColumn>(p => p.Add(x => x.Picture, new SpecialistPicture("Unlisted", SpecialistPhase.Active))
            .Add(x => x.Repository, "demo").Add(x => x.Session, Session));

        Assert.Equal("No Specialist 'Unlisted' is listed.", Assert.Single(column.FindAll(".banner.failed")).TextContent);
    }

    [Fact]
    public void A_problem_with_the_listeners_alone_is_still_said()
    {
        _commands.ListenersProblem = "The listeners cannot be read.";

        var column = Column("quiet");

        Assert.Equal("The listeners cannot be read.", Assert.Single(column.FindAll(".banner.failed")).TextContent);
    }

    [Fact]
    public void Declining_a_difference_acts_at_once_and_leaves_it_drawn_as_declined_and_open_to_confirm()
    {
        var column = Column("mixed");

        Button(column, "Decline").Click();

        column.WaitForAssertion(() => Assert.Equal("Declined", column.Find(".grant-declined").TextContent));
        Assert.Equal("mixed definition update declined. Anything already withdrawn stays withdrawn.", column.Find(".banner.passed").TextContent);
        Assert.Empty(column.FindAll("[role=alertdialog], [role=dialog]"));
        Assert.Contains("Confirm", Buttons(column));
        Assert.DoesNotContain("Decline", Buttons(column));
    }

    [Fact]
    public void Abort_asks_in_the_toolbar_and_does_nothing_until_confirmed()
    {
        var column = Column("quiet");

        Button(column, "Abort").Click();
        Button(column, "Cancel").Click();
        Assert.Empty(column.FindAll(".banner.passed"));

        Button(column, "Abort").Click();
        Assert.Equal("Confirm aborting", column.Find(".toolbar").GetAttribute("aria-label"));
        Button(column, "Abort").Click();

        column.WaitForAssertion(() => Assert.Contains("is paused", column.Find(".banner.passed").TextContent));
    }

    [Fact]
    public void Archive_asks_in_a_dialog_that_names_the_specialist_and_escape_or_cancel_changes_nothing()
    {
        var column = Column("quiet");

        Button(column, "Archive").Click();
        Assert.Equal("Archive Quiet", column.Find("[role=dialog]").GetAttribute("aria-label"));
        column.Find(".modal-backdrop").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.Empty(column.FindAll("[role=dialog]"));

        Button(column, "Archive").Click();
        column.Find(".modal-foot button").Click();

        Assert.Empty(column.FindAll("[role=dialog], .banner.passed"));
        Assert.Equal(SpecialistPhase.Active, Picture("quiet").Phase);
    }

    [Fact]
    public void Confirming_the_archive_of_a_quiet_specialist_archives_it()
    {
        var column = Column("quiet");
        Button(column, "Archive").Click();

        column.Find(".modal-foot button.primary").Click();

        column.WaitForAssertion(() => Assert.Contains("is archived", column.Find(".banner.passed").TextContent));
        Assert.Empty(column.FindAll("[role=dialog]"));
        Assert.Equal(SpecialistPhase.Archived, Picture("quiet").Phase);
    }

    [Fact]
    public void An_archive_refused_because_work_began_stays_in_the_dialog_and_archives_nothing()
    {
        var column = Column("racing");
        Button(column, "Archive").Click();

        column.Find(".modal-foot button.primary").Click();

        column.WaitForAssertion(() => Assert.Contains("DEM-TK-5", column.Find("[role=dialog] .banner.failed").TextContent));
        Assert.Equal(SpecialistPhase.Active, Picture("racing").Phase);
        Assert.True(Button(column, "Archive").HasAttribute("disabled"));
    }

    private string? Focused =>
        ((ElementReference?)Script.Direct.LastOrDefault(c => c.Name == "Blazor._internal.domWrapper.focus").Arguments?[0])?.Id;

    private static string? Reference(IElement element) => element.GetAttribute("blazor:elementreference");

    [Theory]
    [InlineData("Escape")]
    [InlineData("Cancel")]
    [InlineData("backdrop")]
    public void A_closed_Archive_dialog_gives_the_focus_back_to_Archive(string how)
    {
        // Drawn on its own: bUnit keeps an element's reference only until the next render, and a column renders several times.
        var row = Column("quiet").FindComponent<SpecialistToolbar>().Instance.Row;
        var toolbar = Render<SpecialistToolbar>(p => p.Add(x => x.Row, row));
        IElement Archive() => toolbar.FindAll(".toolbar button").Single(b => b.TextContent == "Archive");
        var archive = Reference(Archive());
        Archive().Click();

        switch (how)
        {
            case "Escape":
                toolbar.Find(".modal-backdrop").KeyDown(new KeyboardEventArgs { Key = "Escape" });
                break;
            case "Cancel":
                toolbar.Find(".modal-foot button").Click();
                break;
            default:
                toolbar.Find(".modal-backdrop").Click();
                break;
        }

        toolbar.WaitForAssertion(() => Assert.Equal(archive, Focused));
    }

    [Fact]
    public void A_dropped_Abort_question_gives_the_focus_back_to_the_Abort_that_is_drawn_again()
    {
        var column = Column("quiet");
        Button(column, "Abort").Click();

        Button(column, "Cancel").Click();

        column.WaitForAssertion(() => Assert.Equal(Reference(Button(column, "Abort")), Focused));
    }

    [Fact]
    public void Once_archived_no_act_is_left_and_the_focus_goes_to_the_selected_tab()
    {
        // With no Message to offer, as the page draws an archived Specialist.
        var column = Render<SpecialistColumn>(p => p.Add(x => x.Picture, Picture("quiet")).Add(x => x.Repository, "demo").Add(x => x.Session, Session));
        // The tab strip focuses its tab on an arrow, which says what the first tab's element is.
        column.Find("[role=tab][aria-selected=true]").KeyDown("ArrowRight");
        var tab = Focused;
        Button(column, "Archive").Click();

        column.Find(".modal-foot button.primary").Click();

        column.WaitForAssertion(() => Assert.Equal(tab, Focused));
    }

    [Fact]
    public void A_specialist_at_work_says_what_runs()
    {
        var column = Column("busy");

        Assert.Contains("DEM-TK-4", column.Find(".specialist-running").TextContent);
    }

    [Fact]
    public void The_column_of_a_specialist_has_no_message_button_outside_its_toolbar()
    {
        Services.AddSingleton<ITaskCommands>(World);
        Session.Select("demo/@specialist/quiet");

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        Assert.NotNull(column.Find(".toolbar button.message"));
        Assert.Empty(column.FindAll(".talk button.message"));
    }

    /// <summary>The mock's commands, keeping the difference that was last sent.</summary>
    private sealed class Recording(ISpecialistCommands inner) : ISpecialistCommands
    {
        public SpecialistDifference? Sent { get; private set; }

        public SpecialistControlState Look(string name) => inner.LookAsync("demo", name).Result.State!;

        /// <summary>Commits another definition, as the mock does once a difference has been sent for the first time.</summary>
        public void Change(string name) => _ = inner.ActivateAsync("demo", name, new SpecialistDifference(null, Look(name).Standing.Difference!.To with { Path = "" })).Result;

        private SpecialistDifference Keep(SpecialistDifference shown) => Sent = shown;

        public Task<(SpecialistControlState? State, string? Problem)> LookAsync(string repository, string specialist) => inner.LookAsync(repository, specialist);

        public string? ListenersProblem { get; set; }

        public Task<(ListenerView? View, string? Problem)> ListenersAsync(string repository, string specialist) =>
            ListenersProblem is { } problem ? Task.FromResult<(ListenerView?, string?)>((null, problem)) : inner.ListenersAsync(repository, specialist);

        public Task<CommandOutcome> ActivateAsync(string repository, string specialist, SpecialistDifference shown) => inner.ActivateAsync(repository, specialist, Keep(shown));

        public Task<CommandOutcome> ConfirmAsync(string repository, string specialist, SpecialistDifference shown) => inner.ConfirmAsync(repository, specialist, Keep(shown));

        public Task<CommandOutcome> DeclineAsync(string repository, string specialist, SpecialistDifference shown) => inner.DeclineAsync(repository, specialist, Keep(shown));

        public Task<CommandOutcome> SetListenerAsync(string repository, string specialist, SpecialistListener listener) => inner.SetListenerAsync(repository, specialist, listener);

        public Task<CommandOutcome> RemoveListenerAsync(string repository, string specialist, string listener) => inner.RemoveListenerAsync(repository, specialist, listener);

        public Task<CommandOutcome> PromoteAsync(string repository, string specialist, IReadOnlyList<string> listeners) => inner.PromoteAsync(repository, specialist, listeners);

        public Task<(IReadOnlyList<string> Lines, string? Problem)> PreviewAsync(string repository, string specialist, string? since) => inner.PreviewAsync(repository, specialist, since);

        public Task<CommandOutcome> RetryTurnAsync(string repository, string specialist) => inner.RetryTurnAsync(repository, specialist);

        public Task<CommandOutcome> PauseAsync(string repository, string specialist) => inner.PauseAsync(repository, specialist);

        public Task<CommandOutcome> ResumeAsync(string repository, string specialist) => inner.ResumeAsync(repository, specialist);

        public Task<CommandOutcome> AbortAsync(string repository, string specialist) => inner.AbortAsync(repository, specialist);

        public Task<CommandOutcome> RescanAsync(string repository, string specialist) => inner.RescanAsync(repository, specialist);

        public Task<CommandOutcome> ArchiveAsync(string repository, string specialist) => inner.ArchiveAsync(repository, specialist);
    }
}
