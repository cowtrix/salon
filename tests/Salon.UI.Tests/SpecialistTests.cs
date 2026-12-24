using AngleSharp.Dom;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Layout;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>What a person meets of a repository's Specialists: pressing one, its column, and what it passes to the Desk.</summary>
public class SpecialistTests : PlaneContext
{
    private const string Exports = "demo/@specialist/exports";
    private const string Reports = "demo/@specialist/reports";
    private const string Desk = "demo/@desk";

    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    private SpecialistTests Scene(string scene = "specialists")
    {
        Open(scene);
        WithCommands();
        return this;
    }

    private static string Text(IRenderedComponent<WorldColumn> column) => column.Find(".column-detail").TextContent;

    [Theory]
    [InlineData("dormant", false)]
    [InlineData("resting", true)]
    [InlineData("retired", false)]
    [InlineData("broken", false)]
    public void Pressing_a_specialist_that_takes_no_turn_selects_it_and_leaves_the_bar_alone(string name, bool talks)
    {
        Scene("specialist-states");
        var id = $"demo/@specialist/{name}";

        Session.SelectToTalk(id);

        Assert.Equal(id, Session.Selected);
        Assert.Equal(talks ? id : Desk, Session.Listener?.Id);
    }

    [Fact]
    public void The_states_that_do_not_work_each_show_their_own_banner_in_the_column_and_an_active_one_shows_none()
    {
        Scene("specialist-states");
        var banners = new List<string>();
        foreach (var name in new[] { "dormant", "resting", "retired", "broken" })
        {
            Session.Select($"demo/@specialist/{name}");
            var banner = Render<WorldColumn>(p => p.Add(x => x.Session, Session)).FindAll(".column .specialist-why").Single();
            banners.Add(banner.TextContent);
            Assert.Equal(name == "broken", banner.ClassList.Contains("failed"));
        }

        Assert.Equal(4, banners.Distinct().Count());
    }

    [Fact]
    public void A_specialist_that_cannot_run_is_told_its_problem_once_in_its_column()
    {
        Scene("specialist-states");
        Services.AddSingleton<ISpecialistCommands>(World);
        Session.Select("demo/@specialist/broken");

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        column.WaitForAssertion(() => Assert.NotEmpty(column.FindAll(".toolbar button")));
        Assert.Equal(2, Text(column).Split("The cap of 3000000").Length);
    }

    [Fact]
    public void An_active_specialist_shows_no_banner()
    {
        Scene();
        Session.Select(Exports);
        Assert.Empty(Render<WorldColumn>(p => p.Add(x => x.Session, Session)).FindAll(".column .specialist-why"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task On_a_narrow_window_a_specialist_pressed_or_linked_to_shows_its_column_with_a_way_back(bool linked)
    {
        Scene();
        var frame = Render<WorldFrame>(p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, (RenderFragment)(_ => { })).Add(x => x.At, linked ? Exports : null));
        await frame.InvokeAsync(() => frame.Instance.Narrowed(true));
        if (!linked)
        {
            await frame.InvokeAsync(() => Session.Select(Exports));
        }

        Assert.Equal(Exports, Session.Selected);
        Assert.Equal("Exports", frame.Find("aside.column h2").TextContent.Trim());
        Assert.NotEmpty(frame.FindAll("aside.column > .back"));
        Assert.Empty(frame.FindAll("aside.column textarea"));
    }

    [Fact]
    public async Task A_specialist_is_drawn_as_a_persistent_agent_and_pressing_it_selects_it_and_points_the_bar_at_it()
    {
        Scene();
        var plane = RenderPage();
        plane.WaitForState(() => plane.FindAll(".mark").Count > 0);

        var mark = plane.Find($"[id='mark:{Exports}']");
        Assert.Single(mark.QuerySelectorAll(":scope > circle.persistent-ring"));
        Assert.Empty(mark.QuerySelectorAll(".glyph, .icon"));

        mark.Click();
        await Task.Yield();

        Assert.Equal(Exports, Session.Selected);
        Assert.Equal(Exports, Session.Listener?.Id);
        var bar = Render<CommandBar>();
        Assert.Contains("To Exports", bar.Find(".bar-to").TextContent);
        var column = plane.Find("aside.column");
        Assert.Contains("Exports", column.QuerySelector("h2")!.TextContent);
        Assert.Empty(column.QuerySelectorAll("textarea"));
    }

    [Fact]
    public void An_address_naming_a_specialist_opens_the_plane_and_the_list_with_it_selected()
    {
        Scene();
        Navigation.NavigateTo($"/plane?at={Uri.EscapeDataString(Exports)}");
        var plane = RenderPage();
        plane.WaitForState(() => plane.FindAll(".mark").Count > 0);

        Assert.Equal(Exports, Session.Selected);
        Assert.Equal("Exports", plane.Find("aside.column h2").TextContent.Trim());
        Assert.Contains("Exports finish", plane.Find("aside.column .specialist").TextContent);

        Session.Clear();
        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(Reports)}");
        var list = RenderList();

        Assert.Equal(Reports, Session.Selected);
        Assert.Contains("selected", list.Find($"[id='row:{Reports}']").ClassList);
        Assert.Contains("Reports", list.Find("aside.column h2").TextContent);
    }

    [Fact]
    public void The_column_shows_a_specialists_goal_spending_tasks_reasons_and_notes_and_not_the_question_it_passed_up()
    {
        Scene();
        Session.Select(Exports);

        var text = Text(Render<WorldColumn>(p => p.Add(x => x.Session, Session)));

        Assert.Contains("Exports finish", text);
        Assert.Contains("180,000 of 500,000", text);
        Assert.Contains("420,000 of 2,000,000", text);
        Assert.Contains("DEM-PL-1-exports-resume", text);
        Assert.Contains("is at its gate", text);
        Assert.DoesNotContain("Export file format", text);
        Assert.Contains("Ask the Desk before changing", text);
        Assert.Equal(2, Render<WorldColumn>(p => p.Add(x => x.Session, Session)).FindAll(".specialist-tasks li").Count);
    }

    [Fact]
    public void A_specialists_open_question_and_fork_are_in_the_bar_and_the_column_only_says_they_wait()
    {
        Scene("specialist-asks");
        Session.SelectToTalk(Exports);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        var bar = Render<CommandBar>();
        var asked = bar.Find(".bar-panel").TextContent;

        Assert.Contains("Which day of the month does the yearly archive close?", asked);
        Assert.Contains("How should a broken export be resumed?", asked);
        Assert.Contains("docs/salon/design.md", asked);
        Assert.Contains("2 questions wait on you in the chat", Text(column));
        Assert.DoesNotContain("yearly archive close", Text(column));
        Assert.DoesNotContain("broken export", Text(column));
        Assert.Empty(column.FindAll(".column-detail textarea, .column-detail .waits, .column-detail .ask, .column-detail .choose"));
    }

    [Theory]
    [InlineData(Exports, Reports)]
    [InlineData(Reports, Exports)]
    public void One_specialists_column_and_conversation_never_hold_what_belongs_to_another(string selected, string other)
    {
        Scene();
        var mine = World.Specialist(selected)!;
        var theirs = World.Specialist(other)!;
        Session.SelectToTalk(selected);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        var bar = Render<CommandBar>();
        var shown = Text(column) + bar.Find(".bar-panel").TextContent;

        Assert.Contains(mine.Goal, shown);
        Assert.DoesNotContain(theirs.Goal, shown);
        Assert.DoesNotContain(theirs.Progress, shown);
        Assert.All(theirs.Notes, note => Assert.DoesNotContain(note.Text, shown));
        Assert.All(theirs.Reasons, reason => Assert.DoesNotContain(reason, shown));
        Assert.All(theirs.Tasks, task => Assert.DoesNotContain(task.Label, column.FindAll(".specialist-tasks li").Select(li => li.TextContent).Aggregate("", (a, b) => a + b)));
        Assert.All(theirs.Questions, question => Assert.DoesNotContain(question.Title, shown));
        Assert.DoesNotContain($"{theirs.Spend!.Spent:N0} of", shown);
        Assert.DoesNotContain(World.Conversation(other)!.Items.Select(i => i.Message?.Text).First(t => t is not null)!, shown);
    }

    [Fact]
    public void A_question_passed_to_the_desk_is_drawn_in_the_desks_bar_with_the_specialist_who_passed_it()
    {
        Scene();

        Session.SelectToTalk(Desk);
        var bar = Render<CommandBar>();

        Assert.Contains("Export file format", bar.Find(".bar-panel").TextContent);
        Assert.Contains("Exports", bar.Find(".bar-panel").TextContent);
    }

    [Fact]
    public async Task Leaving_a_specialist_for_the_desk_selects_the_desk_and_on_a_narrow_window_back_returns_in_the_history()
    {
        Scene();
        var frame = Render<WorldFrame>(p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, (RenderFragment)(_ => { })).Add(x => x.At, null));
        await frame.InvokeAsync(() => frame.Instance.Narrowed(true));
        await frame.InvokeAsync(() => Session.Select(Exports));
        Assert.NotEmpty(frame.FindAll("aside.column > .back"));
        var crumb = frame.FindAll("aside.column .column-crumbs button").Single(b => b.TextContent == "Desk");

        crumb.Click();

        Assert.Equal(Desk, Session.Selected);
        Assert.Contains("Desk", frame.Find("aside.column h2").TextContent);

        await frame.InvokeAsync(() => Session.Select(Reports));
        frame.Find("aside.column > .back").Click();

        frame.WaitForAssertion(() => Assert.Single(Script.Of("back")));
    }

    [Fact]
    public void Back_from_a_specialist_that_was_linked_straight_to_shows_the_skin_without_leaving_the_page()
    {
        Scene();
        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(Exports)}");
        var list = RenderList();

        list.Find("aside.column > .back").Click();

        Assert.Null(Session.Selected);
        Assert.Empty(list.FindAll("aside.column > .back"));
    }

    [Fact]
    public void A_specialist_whose_last_turn_failed_shows_its_reason_in_one_line_with_retry_and_retrying_clears_it()
    {
        Scene("specialist-failed");
        Services.AddSingleton<ISpecialistCommands>(World);
        Session.Select("demo/@specialist/migration");
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        Assert.DoesNotContain("<workflow>", column.Find(".specialist-failure").TextContent);

        Retries(column).Single().Click();

        column.WaitForAssertion(() =>
        {
            Assert.Contains("takes its turn again", column.Find(".column .banner.passed").TextContent);
            Assert.Empty(column.FindAll(".specialist-failure"));
            Assert.Empty(Retries(column));
        });
    }

    private static IEnumerable<IElement> Retries<TComponent>(IRenderedComponent<TComponent> cut)
        where TComponent : IComponent => cut.FindAll(".toolbar button").Where(b => b.TextContent == "Retry");

    private IRenderedComponent<SpecialistColumn> Column(SpecialistPicture picture) =>
        Render<SpecialistColumn>(p => p.Add(x => x.Picture, picture).Add(x => x.Repository, "demo").Add(x => x.Session, Session));

    [Fact]
    public void A_retry_that_fails_again_for_the_same_reason_shows_the_failure_and_retry_again_and_a_redraw_alone_does_not()
    {
        Scene("specialist-failed");
        Services.AddSingleton<ISpecialistCommands>(new GivingRetries(World));
        var failed = new SpecialistPicture("Migration", SpecialistPhase.Active) { Problem = "The provider refused.", TurnFailed = true, ProblemAt = 7 };
        var panel = Column(failed);

        Retries(panel).Single().Click();

        Assert.Contains("takes its turn again", panel.Find(".banner.passed").TextContent);
        Assert.Empty(panel.FindAll(".specialist-failure"));

        // The feed gives a new object at each look, whether or not anything in it differs.
        panel.Render(p => p.Add(x => x.Picture, failed with { }));
        panel.Render(p => p.Add(x => x.Picture, failed with { }));
        panel.Render(p => p.Add(x => x.Picture, failed with { }));
        Assert.Empty(panel.FindAll(".specialist-failure"));

        panel.Render(p => p.Add(x => x.Picture, failed with { ProblemAt = 9 }));
        Assert.Contains("The provider refused.", panel.Find(".specialist-failure").TextContent);
        Assert.Single(Retries(panel));
        Assert.Empty(panel.FindAll(".banner.passed"));
    }

    [Fact]
    public void A_specialist_held_at_the_providers_limit_shows_when_the_hold_ends_and_offers_no_retry_until_it_has_passed()
    {
        Scene("specialist-failed");
        Services.AddSingleton<ISpecialistCommands>(World);
        var held = new SpecialistPicture("Migration", SpecialistPhase.Active)
        {
            Problem = "The provider's usage limit was reached.", TurnFailed = true, Held = "Held at the provider's usage limit until 2026-12-17 13:00 UTC.",
        };
        var panel = Column(held);

        Assert.Contains("until 2026-12-17 13:00 UTC", panel.Find(".specialist-failure").TextContent);
        Assert.Empty(Retries(panel));

        panel.Render(p => p.Add(x => x.Picture, held with { Held = null }));

        Assert.Single(Retries(panel));
    }

    /// <summary>Answers Done to a retry and leaves the picture as it was, as a turn held back or failing again the same way does.</summary>
    private sealed class GivingRetries(ISpecialistCommands inner) : ISpecialistCommands
    {
        public Task<CommandOutcome> RetryTurnAsync(string repository, string specialist) => Task.FromResult(new CommandOutcome(true, $"{specialist} takes its turn again."));

        public Task<(ListenerView? View, string? Problem)> ListenersAsync(string repository, string specialist) => inner.ListenersAsync(repository, specialist);

        public Task<CommandOutcome> ActivateAsync(string repository, string specialist, SpecialistDifference shown) => inner.ActivateAsync(repository, specialist, shown);

        public Task<CommandOutcome> ConfirmAsync(string repository, string specialist, SpecialistDifference shown) => inner.ConfirmAsync(repository, specialist, shown);

        public Task<CommandOutcome> DeclineAsync(string repository, string specialist, SpecialistDifference shown) => inner.DeclineAsync(repository, specialist, shown);

        public Task<CommandOutcome> SetListenerAsync(string repository, string specialist, SpecialistListener listener) => inner.SetListenerAsync(repository, specialist, listener);

        public Task<CommandOutcome> RemoveListenerAsync(string repository, string specialist, string listener) => inner.RemoveListenerAsync(repository, specialist, listener);

        public Task<CommandOutcome> PromoteAsync(string repository, string specialist, IReadOnlyList<string> listeners) => inner.PromoteAsync(repository, specialist, listeners);

        public Task<(IReadOnlyList<string> Lines, string? Problem)> PreviewAsync(string repository, string specialist, string? since) => inner.PreviewAsync(repository, specialist, since);

        public Task<(SpecialistControlState? State, string? Problem)> LookAsync(string repository, string specialist) => inner.LookAsync(repository, specialist);

        public Task<CommandOutcome> PauseAsync(string repository, string specialist) => inner.PauseAsync(repository, specialist);

        public Task<CommandOutcome> ResumeAsync(string repository, string specialist) => inner.ResumeAsync(repository, specialist);

        public Task<CommandOutcome> AbortAsync(string repository, string specialist) => inner.AbortAsync(repository, specialist);

        public Task<CommandOutcome> ArchiveAsync(string repository, string specialist) => inner.ArchiveAsync(repository, specialist);

        public Task<CommandOutcome> RescanAsync(string repository, string specialist) => inner.RescanAsync(repository, specialist);
    }

    [Fact]
    public void A_specialist_whose_last_turn_did_not_fail_offers_no_retry()
    {
        Scene("specialist-failed");
        Services.AddSingleton<ISpecialistCommands>(World);
        Session.Select("demo/@specialist/reports");

        Assert.Empty(Retries(Render<WorldColumn>(p => p.Add(x => x.Session, Session))));
    }

    [Fact]
    public void A_task_a_specialist_delegated_is_opened_from_its_column()
    {
        Scene();
        Session.Select(Exports);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        column.FindAll(".specialist-tasks li button").First().Click();

        Assert.Equal(NodeKind.Task, Session.Subject!.Kind);
    }
}
