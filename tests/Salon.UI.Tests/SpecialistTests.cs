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

    private static string Panel<TComponent>(IRenderedComponent<TComponent> cut)
        where TComponent : IComponent => cut.Find("[role=tabpanel]").TextContent;

    private static string[] TabsOf<TComponent>(IRenderedComponent<TComponent> cut)
        where TComponent : IComponent => [.. cut.FindAll("[role=tab]").Select(tab => tab.TextContent.Trim())];

    private static string Chosen<TComponent>(IRenderedComponent<TComponent> cut)
        where TComponent : IComponent => cut.Find("[role=tab][aria-selected=true]").TextContent.Split(' ')[0];

    private static void Choose<TComponent>(IRenderedComponent<TComponent> cut, string name)
        where TComponent : IComponent => cut.FindAll("[role=tab]").Single(tab => tab.TextContent.StartsWith(name, StringComparison.Ordinal)).Click();

    /// <summary>A long text is not drawn whole where it stands, so what would give it away is its opening words.</summary>
    private static string Opening(string text) => text[..Math.Min(40, text.Length)];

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
        Assert.Single(mark.QuerySelectorAll(":scope > path.body"));
        Assert.Empty(mark.QuerySelectorAll(".glyph, .icon"));
        Assert.Equal("\U0001F4E4", mark.QuerySelector(".persistent-text")!.TextContent);

        mark.Click();
        await Task.Yield();

        Assert.Equal(Exports, Session.Selected);
        Assert.Equal(Exports, Session.Listener?.Id);
        var bar = Render<CommandBar>();
        Assert.Contains("To Exports", bar.Find(".bar-to").TextContent);
        Assert.Equal("\U0001F4E4", bar.Find(".speaker .agent-mark .persistent-text").TextContent);
        var column = plane.Find("aside.column");
        Assert.Contains("Exports", column.QuerySelector("h2")!.TextContent);
        Assert.Empty(column.QuerySelectorAll("textarea"));
    }

    [Theory]
    [InlineData(null, "E")]
    [InlineData("\U0001F4E6", "\U0001F4E6")]
    public void A_specialists_row_and_heading_show_its_emoji_or_initial_once_beside_its_name(string? icon, string shown)
    {
        Scene();
        var world = new WorldView([.. World.World.Nodes.Select(n => n.Id == Exports ? n with { Icon = icon } : n)], World.World.Links);
        Session.Show(world);
        Session.Open(Desk);
        Session.Select(Exports);

        var row = Render<Outline>(p => p.Add(x => x.World, world).Add(x => x.Session, Session)).Find($"[id='row:{Exports}']");
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        Assert.Equal(shown, row.QuerySelector(".agent-mark .persistent-text")!.TextContent);
        Assert.Equal("Exports", row.QuerySelector(".what")!.TextContent);
        Assert.Equal(shown, column.Find(".column-head .agent-mark .persistent-text").TextContent);
        Assert.Equal("Exports", column.Find(".column-head h2").TextContent.Trim());
    }

    [Fact]
    public void The_desks_row_and_heading_show_its_lamp()
    {
        Scene();
        Session.Select(Desk);

        var row = Render<Outline>(p => p.Add(x => x.World, World.World).Add(x => x.Session, Session)).Find($"[id='row:{Desk}']");
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        Assert.EndsWith("#lamp-desk", row.QuerySelector(".agent-mark use")!.GetAttribute("href"));
        Assert.EndsWith("#lamp-desk", column.Find(".column-head .agent-mark use").GetAttribute("href"));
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
    public void Each_thing_a_specialist_holds_is_in_its_tab_and_the_question_it_passed_up_is_in_none()
    {
        Scene();
        Services.AddSingleton<ISpecialistCommands>(World);
        var exports = World.Specialist(Exports)!;
        Session.Select(Exports);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        var status = Panel(column);
        Assert.Equal("Status", Chosen(column));
        Assert.Contains(exports.Goal, status);
        Assert.Contains(exports.Progress, status);
        Assert.Contains("Last turn", status);
        Assert.Contains("Resumable export", column.Find("[role=tabpanel] .specialist-running").TextContent);
        Assert.Contains("is at its gate", status);
        Assert.Contains("180,000 of 500,000", status);
        Assert.Contains("420,000 of 2.0M", status);
        Assert.DoesNotContain("DEM-PL-1-exports-resume", status);
        Assert.DoesNotContain("Ask the Desk before changing", status);
        Assert.Empty(column.FindAll(".specialist-tasks li, .specialist-listeners li"));
        Assert.DoesNotContain("Export file format", status);

        Choose(column, "Work");
        Assert.Contains("DEM-PL-1-exports-resume", Panel(column));
        Assert.Equal(2, column.FindAll(".specialist-tasks li").Count);
        Assert.DoesNotContain(exports.Goal, Panel(column));
        Assert.DoesNotContain("Export file format", Panel(column));

        Choose(column, "Notes");
        Assert.All(exports.Notes, note => Assert.Contains(Opening(note.Text), Panel(column)));
        Assert.Empty(column.FindAll(".specialist-tasks li, .specialist-listeners li"));
        Assert.DoesNotContain("Export file format", Panel(column));

        Choose(column, "Listeners");
        Assert.Equal(6, column.FindAll("[role=tabpanel] .specialist-listeners li").Count);
        Assert.DoesNotContain(exports.Goal, Panel(column));
        Assert.DoesNotContain("Ask the Desk before changing", Panel(column));

        var turning = Column(exports with { Turning = true });
        Assert.Contains("Taking a turn", Panel(turning));
    }

    [Fact]
    public void Each_tab_but_status_has_its_count_and_one_with_nothing_in_it_stays_with_a_line()
    {
        Scene();
        var commands = new GivingRetries(World);
        Services.AddSingleton<ISpecialistCommands>(commands);
        var exports = World.Specialist(Exports)!;

        // Salon gives every Specialist five listeners, and one with samples a sixth.
        Assert.Equal(["Status", "Work 3", "Notes 3", "Listeners 6"], TabsOf(Column(exports)));
        Assert.Equal(["Status", "Work 0", "Notes 1", "Listeners 6"], TabsOf(Column(World.Specialist(Reports)!)));
        commands.Unheard = true;
        var column = Column(exports with { Plans = [], Tasks = [], Notes = [] });
        Assert.Equal(["Status", "Work 0", "Notes 0", "Listeners 0"], TabsOf(column));

        foreach (var (tab, line) in new[] { ("Work", "No plans or tasks."), ("Notes", "No notes yet."), ("Listeners", "No listeners.") })
        {
            Choose(column, tab);
            column.Render(p => p.Add(x => x.Tab, tab.ToLowerInvariant()));

            Assert.Equal(line, column.Find("[role=tabpanel] p").TextContent);
            Assert.Empty(column.FindAll("[role=tabpanel] ul, [role=tabpanel] ol, [role=tabpanel] h3"));
        }
    }

    [Fact]
    public void Notes_that_cannot_be_read_have_a_tab_with_no_count_and_a_line_that_says_so()
    {
        Scene();
        var exports = World.Specialist(Exports)!;

        var column = Column(exports with { Notes = [], NotesProblem = "The notes file is broken." }, "notes");

        Assert.Equal(["Status", "Work 3", "Notes"], TabsOf(column));
        Assert.Equal("Notes not read.", Panel(column).Trim());
        Assert.Equal("The notes file is broken.", Assert.Single(column.FindAll(".banner.failed")).TextContent);
    }

    [Theory]
    [InlineData(true, false, "Plans 1")]
    [InlineData(false, true, "Tasks 2")]
    public void Work_leaves_out_plans_or_tasks_where_there_are_none(bool plans, bool tasks, string heading)
    {
        Scene();
        var exports = World.Specialist(Exports)!;

        var column = Column(exports with { Plans = plans ? exports.Plans : [], Tasks = tasks ? exports.Tasks : [] }, "work");

        Assert.Equal(heading, Assert.Single(column.FindAll("[role=tabpanel] h3")).TextContent);
    }

    [Fact]
    public void Every_reason_for_a_turn_stands_in_place_however_many_there_are()
    {
        Scene();
        var exports = World.Specialist(Exports)!;
        var given = Enumerable.Range(1, 8).Select(n => $"Reason {n}").ToList();

        var column = Column(exports with { Reasons = given });

        Assert.Equal(given, column.FindAll("[role=tabpanel] section > .specialist-reasons li").Select(li => li.TextContent));
        Assert.Empty(column.FindAll("[role=tabpanel] details"));
    }

    [Fact]
    public void A_long_goal_progress_or_note_shows_its_first_line_and_opens_whole()
    {
        Scene();
        var exports = World.Specialist(Exports)!;
        var goal = "Exports finish.\nAnd a broken one is taken up.";
        var progress = string.Join(' ', Enumerable.Repeat("Invoices resume.", 20));
        var column = Column(exports with { Goal = goal, Progress = progress });

        Assert.Equal(2, column.FindAll("[role=tabpanel] .long-preview").Count);
        Assert.DoesNotContain("taken up", Panel(column));

        var note = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        Session.Select(Exports);
        note.Render();
        Choose(note, "Notes");
        Assert.DoesNotContain("half a month", Panel(note));

        Assert.Single(note.FindAll("[role=tabpanel] .long-preview")).Click();

        Assert.Contains("half a month", note.Find("[role=dialog]").TextContent);
    }

    [Fact]
    public void A_chosen_tab_is_kept_for_its_own_specialist_while_other_nodes_are_selected()
    {
        Scene();
        Services.AddSingleton<ISpecialistCommands>(World);
        Session.Select(Exports);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        Choose(column, "Notes");

        Session.Select(Reports);
        column.Render();
        Assert.Equal("Status", Chosen(column));
        Choose(column, "Listeners");

        Session.Select(Desk);
        column.Render();
        Session.Select(Exports);
        column.Render();
        Assert.Equal("Notes", Chosen(column));

        Session.Select(Reports);
        column.Render();
        Assert.Equal("Listeners", Chosen(column));
    }

    [Fact]
    public async Task A_kept_listeners_tab_is_shown_at_once_while_the_listeners_are_read()
    {
        Scene();
        var commands = new GivingRetries(World);
        Services.AddSingleton<ISpecialistCommands>(commands);
        Session.Select(Exports);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        Choose(column, "Listeners");
        Session.Select(Reports);
        column.Render();

        commands.Holding = new TaskCompletionSource();
        Session.Select(Exports);
        column.Render();
        Assert.Equal("Listeners", Chosen(column));
        Assert.Contains("Listeners", TabsOf(column));
        Assert.Equal("Listeners not read yet.", Panel(column).Trim());

        await column.InvokeAsync(commands.Holding.SetResult);

        column.WaitForAssertion(() => Assert.Contains("Listeners 6", TabsOf(column)));
        Assert.Equal(6, column.FindAll("[role=tabpanel] .specialist-listeners li").Count);
    }

    [Fact]
    public async Task A_listeners_read_that_ends_after_a_later_one_does_not_put_back_the_old_count()
    {
        Scene();
        var commands = new GivingRetries(World) { Holding = new TaskCompletionSource() };
        Services.AddSingleton<ISpecialistCommands>(commands);
        Session.Select(Exports);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        var first = commands.Holding;

        commands.Holding = null;
        await World.SetListenerAsync("demo", "Exports", new SpecialistListener { Name = "guides", Paths = ["docs/guides/**"], Origin = "any" });
        column.FindAll(".toolbar button").Single(b => b.TextContent == "Pause").Click();
        column.WaitForAssertion(() => Assert.Contains("Listeners 7", TabsOf(column)));

        await column.InvokeAsync(first.SetResult);

        Assert.Contains("Listeners 7", TabsOf(column));
    }

    [Fact]
    public void A_wait_on_a_task_is_named_and_selects_it_and_does_not_wait_on_the_person()
    {
        Scene();
        var waiting = World.Specialist(Reports)!;
        var task = Assert.Single(waiting.WaitsOn);
        var node = World.World.Find(Reports)!;

        Assert.Equal(task.Label, NodeTips.Of(node)!.Rows.Single(r => r.Name == "Waits on").Value);
        Assert.Contains($"waits on {task.Label}", WorldSession.SpokenName(node, World.World), StringComparison.Ordinal);
        Assert.False(node.WaitsOnHuman);
        Assert.Null(node.WaitingFor);
        Assert.False(node.WaitsInside);
        Column(waiting).Find(".specialist-waits button").Click();
        Assert.Equal(task.TaskId, Session.Selected);
    }

    [Fact]
    public void Listeners_that_cannot_be_read_have_a_tab_with_no_count_and_are_told_of_after_a_failed_turn()
    {
        Scene();
        Services.AddSingleton<ISpecialistCommands>(new GivingRetries(World) { Unread = "The listeners cannot be read." });

        var column = Column(World.Specialist(Exports)! with { Problem = "The provider refused.", TurnFailed = true }, "listeners");

        Assert.Equal(["The provider refused.", "The listeners cannot be read."], column.FindAll(".banner.failed").Select(b => b.TextContent));
        Assert.Equal(["Status", "Work 3", "Notes 3", "Listeners"], TabsOf(column));
        Assert.Equal("Listeners not read.", Panel(column).Trim());
    }

    [Fact]
    public void What_a_move_said_is_drawn_once_where_the_listeners_can_no_longer_be_read()
    {
        Scene();
        var commands = new GivingRetries(World);
        Services.AddSingleton<ISpecialistCommands>(commands);
        Session.Select(Exports);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        Choose(column, "Listeners");

        column.FindAll(".specialist-operations button").Single(b => b.TextContent.Trim() == "Add listener").Click();
        column.FindAll(".listener-form input")[0].Change("notes");
        column.FindAll(".listener-form input")[2].Change("docs/notes/**");
        commands.Unread = "The listeners cannot be read.";
        column.Find(".listener-form").Submit();

        column.WaitForAssertion(() => Assert.Contains("Listeners", TabsOf(column)));
        Assert.Single(column.FindAll(".specialist-operations .banner.passed"));
        Choose(column, "Status");
        Assert.Empty(column.FindAll(".specialist-operations .banner.passed"));
    }

    [Fact]
    public void A_chosen_tab_that_empties_stays_chosen()
    {
        Scene();
        var exports = World.Specialist(Exports)!;
        var column = Column(exports, "work");
        Assert.Equal("Work", Chosen(column));

        column.Render(p => p.Add(x => x.Picture, exports with { Plans = [], Tasks = [] }));

        Assert.Equal("Work", Chosen(column));
        Assert.Equal("No plans or tasks.", Panel(column).Trim());
    }

    [Fact]
    public void The_mocks_pill_beside_a_specialists_name_follows_pause_and_resume()
    {
        Scene("specialist-operations");
        Services.AddSingleton<ISpecialistCommands>(World);
        Session.Select("demo/@specialist/quiet");
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        // The page shows the session what the feed holds now, as it does when the feed says it changed.
        bool PausedBeside(string act)
        {
            column.FindAll(".toolbar button").Single(b => b.TextContent == act).Click();
            Session.Show(World.World);
            column.Render();
            return column.Find(".column-head").TextContent.Contains("paused", StringComparison.OrdinalIgnoreCase);
        }

        Assert.True(PausedBeside("Pause"));
        Assert.False(PausedBeside("Resume"));
    }

    [Fact]
    public void The_count_of_listeners_follows_a_move_on_one_and_an_act_in_the_toolbar()
    {
        Scene();
        Services.AddSingleton<ISpecialistCommands>(World);
        Session.Select(Exports);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        Choose(column, "Listeners");

        column.FindAll(".specialist-operations button").Single(b => b.TextContent.Trim() == "Add listener").Click();
        column.FindAll(".listener-form input")[0].Change("notes");
        column.FindAll(".listener-form input")[2].Change("docs/notes/**");
        // An open form and what was typed in it outlast a change of tab.
        Choose(column, "Status");
        Choose(column, "Listeners");
        Assert.Equal("docs/notes/**", column.FindAll(".listener-form input")[2].GetAttribute("value"));
        column.Find(".listener-form").Submit();
        column.WaitForAssertion(() => Assert.Contains("Listeners 7", TabsOf(column)));

        // What a move said is still there after another tab was looked at.
        Choose(column, "Status");
        Choose(column, "Listeners");
        Assert.Contains("notes is set", Panel(column));

        // Set elsewhere, so only the read after the toolbar's act can bring it.
        Choose(column, "Status");
        World.SetListenerAsync("demo", "Exports", new SpecialistListener { Name = "guides", Paths = ["docs/guides/**"], Origin = "any" });
        column.FindAll(".toolbar button").Single(b => b.TextContent == "Pause").Click();

        column.WaitForAssertion(() => Assert.Contains("Listeners 8", TabsOf(column)));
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
        Services.AddSingleton<ISpecialistCommands>(World);
        var mine = World.Specialist(selected)!;
        var theirs = World.Specialist(other)!;
        Session.SelectToTalk(selected);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        var bar = Render<CommandBar>();
        var shown = bar.Find(".bar-panel").TextContent;
        var tasks = "";
        foreach (var tab in TabsOf(column))
        {
            Choose(column, tab);
            shown += Text(column);
            tasks += string.Concat(column.FindAll(".specialist-tasks li").Select(li => li.TextContent));
        }

        Assert.Contains(mine.Goal, shown);
        Assert.DoesNotContain(theirs.Goal, shown);
        Assert.DoesNotContain(theirs.Progress, shown);
        Assert.All(theirs.Notes, note => Assert.DoesNotContain(Opening(note.Text), shown));
        Assert.All(theirs.Reasons, reason => Assert.DoesNotContain(reason, shown));
        Assert.All(theirs.Tasks, task => Assert.DoesNotContain(task.Label, tasks));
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

        Assert.Equal(Exports, Session.Selected);
        // On a narrow window the stylesheet shows the column only under this class.
        list.WaitForAssertion(() => Assert.DoesNotContain("detail", list.Find(".world").ClassList));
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

    private IRenderedComponent<SpecialistColumn> Column(SpecialistPicture picture, string tab = "status") =>
        Render<SpecialistColumn>(p => p.Add(x => x.Picture, picture).Add(x => x.Repository, "demo").Add(x => x.Session, Session).Add(x => x.Tab, tab));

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

    /// <summary>
    /// Answers Done to a retry and leaves the picture as it was, as a turn held back or failing again the same way does.
    /// Where <see cref="Holding"/> is set, a read of the listeners is answered only once it is, with what they were when it began,
    /// as a host that is slow to read them does. Where <see cref="Unread"/> is set, they cannot be read, and where
    /// <see cref="Unheard"/> is, there are none.
    /// </summary>
    private sealed class GivingRetries(ISpecialistCommands inner) : ISpecialistCommands
    {
        public TaskCompletionSource? Holding { get; set; }

        public string? Unread { get; set; }

        public bool Unheard { get; set; }

        public Task<CommandOutcome> RetryTurnAsync(string repository, string specialist) => Task.FromResult(new CommandOutcome(true, $"{specialist} takes its turn again."));

        public async Task<(ListenerView? View, string? Problem)> ListenersAsync(string repository, string specialist)
        {
            var held = Holding;
            var found = Unread is { } problem ? (null, problem) : await inner.ListenersAsync(repository, specialist);
            if (Unheard && found.Item1 is { } view)
            {
                found.Item1 = view with { Rules = [] };
            }

            if (held is not null)
            {
                await held.Task;
            }

            return found;
        }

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
        Choose(column, "Work");

        column.FindAll(".specialist-tasks li button").First().Click();

        Assert.Equal(NodeKind.Task, Session.Subject!.Kind);
    }
}
