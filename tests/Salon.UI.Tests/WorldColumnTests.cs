using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Layout;
using Salon.UI.Pages;
using Salon.UI.World;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class DeskColumnTests : PlaneContext
{
    private IRenderedComponent<TasksPage> Selected(string scene, string id)
    {
        Open(scene);
        WithCommands();
        var cut = RenderList();
        cut.InvokeAsync(() => Session.Select(id)).GetAwaiter().GetResult();
        cut.WaitForAssertion(() => Assert.Equal(id, Session.Selected));
        return cut;
    }

    private static AngleSharp.Dom.IElement Column(IRenderedComponent<TasksPage> cut) => cut.Find("aside.column");

    private static Dictionary<string, string> Facts(IRenderedComponent<TasksPage> cut) =>
        Column(cut).QuerySelectorAll("dl.desk-facts > div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent);

    [Fact]
    public void A_selected_desk_says_what_a_desk_is_what_it_is_doing_and_its_counts()
    {
        var cut = Selected("three-repositories", "demo/@desk");
        var held = World.World.Children("demo").ToList();

        Assert.NotEmpty(Column(cut).QuerySelector(".column-head button.about")!.GetAttribute("data-tip")!);
        Assert.Equal("Idle.", Column(cut).QuerySelector(".doing")!.TextContent);
        // A count that is zero is left out; running tasks are rows, not a count.
        var counts = new Dictionary<string, int>
        {
            ["Finished"] = held.Count(n => n.Kind == NodeKind.Task && !n.Live),
            ["Specialists"] = held.Count(n => n.Kind == NodeKind.Specialist),
            ["Boards"] = held.Count(n => n.Kind == NodeKind.Board),
        };
        Assert.Equal(
            counts.Where(c => c.Value > 0).ToDictionary(c => c.Key, c => c.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)),
            Facts(cut));
        cut.Find("aside.column #desk-tab-tasks").Click();
        Assert.Equal(
            held.Count(n => n.Kind == NodeKind.Task && n.Live && !n.WaitsOnHuman),
            Column(cut).QuerySelectorAll("ul.desk-tasks > li").Length);
        Assert.True(held.Count(n => n.Kind == NodeKind.Task && n.WaitsOnHuman) > 0);
        Assert.True(held.Count(n => n.Kind == NodeKind.Task && !n.Live) > 0);
    }

    [Fact]
    public void Each_task_that_waits_on_the_human_is_a_way_to_select_it_and_no_other_is_listed()
    {
        var cut = Selected("three-repositories", "demo/@desk");
        var waiting = World.World.Children("demo").Where(n => n.Kind == NodeKind.Task && n.WaitsOnHuman).ToList();

        var buttons = Column(cut).QuerySelectorAll("ul.waiting-list > li > button").ToList();

        Assert.NotEmpty(waiting);
        Assert.All(waiting, w => Assert.False(string.IsNullOrEmpty(w.Icon)));
        Assert.Equal(waiting.Select(w => $"{w.Icon} {w.Label}"), buttons.Select(b => b.TextContent));
        Assert.Equal($"Waiting on you {waiting.Count}", cut.Find("aside.column #desk-tab-waiting").TextContent);
        buttons[0].Click();
        Assert.Equal(waiting[0].Id, Session.Selected);
    }

    [Fact]
    public void A_desk_with_nothing_waiting_lists_nobody_and_counts_zero()
    {
        var cut = Selected("swarm", "demo/@desk");

        Assert.Equal("Waiting on you 0", cut.Find("aside.column #desk-tab-waiting").TextContent);
        cut.Find("aside.column #desk-tab-waiting").Click();
        Assert.Empty(Column(cut).QuerySelectorAll("ul.waiting-list"));
    }

    [Fact]
    public async Task Only_tasks_are_listed_as_waiting_though_a_desk_and_a_board_wait_on_the_human_too()
    {
        Open("questions");
        WithCommands();
        var cut = RenderList();
        var nodes = World.World.Nodes.Select(n => n.Kind == NodeKind.Desk ? n with { WaitsOnHuman = true, State = NodeState.AwaitingHuman } : n)
            .Append(new WorldNode { Id = "demo/@board/b", Kind = NodeKind.Board, Label = "b", Parent = "demo", Repository = "demo", WaitsOnHuman = true });
        var world = new WorldView(nodes, World.World.Links);
        var task = Assert.Single(world.Nodes, n => n.Kind == NodeKind.Task);

        await cut.InvokeAsync(() =>
        {
            Session.Show(world);
            Session.Select("demo/@desk");
        });

        cut.WaitForAssertion(() => Assert.Equal("1", Facts(cut)["Boards"]));
        Assert.True(task.WaitsOnHuman);
        Assert.False(string.IsNullOrEmpty(task.Icon));
        Assert.Equal([$"{task.Icon} {task.Label}"], cut.FindAll("ul.waiting-list > li > button").Select(b => b.TextContent));
    }
}

/// <summary>The plans and the folded history in a Desk's column.</summary>
public class DeskPlansTests : PlaneContext
{
    private IRenderedComponent<TasksPage> Desk(string repository = "demo")
    {
        Open("busy-desk");
        var cut = RenderList();
        Select(cut, $"{repository}/@desk");
        return cut;
    }

    private void Select(IRenderedComponent<TasksPage> cut, string id)
    {
        cut.InvokeAsync(() => Session.Select(id)).GetAwaiter().GetResult();
        cut.WaitForAssertion(() => Assert.Equal(id, Session.Selected));
    }

    private static List<string> Titles(IRenderedComponent<TasksPage> cut, string list) =>
        [.. cut.FindAll($"aside.column ul.{list} > li > button").Select(b => b.TextContent)];

    private static void Choose(IRenderedComponent<TasksPage> cut, string tab) => cut.Find($"aside.column #desk-tab-{tab}").Click();

    /// <summary>The addresses of the rows of the Plans tab, which is chosen first.</summary>
    private static List<string> PlanRows(IRenderedComponent<TasksPage> cut)
    {
        Choose(cut, "plans");
        return [.. cut.FindAll("aside.column #desk-panel ul.desk-plans > li").Select(li => li.QuerySelector("code.address")!.TextContent)];
    }

    private static string Chosen(IRenderedComponent<TasksPage> cut) =>
        cut.Find("aside.column [role=tab][aria-selected=true]").Id!["desk-tab-".Length..];

    private string Label(int plan) => World.World.Find($"demo/@plan/DEM-PL-{plan}")!.Label;

    [Fact]
    public async Task Each_live_plan_is_listed_once_and_of_those_not_waiting_one_that_holds_something_comes_first()
    {
        var cut = Desk();

        // Plan 2 is not approved and plan 3 has a change proposed, so both are among what waits; plan 4 has finished.
        Assert.Contains("🔁 The export may be resumed", Titles(cut, "waiting-list"));
        Assert.Contains("The page shows exports", Titles(cut, "waiting-list"));
        Assert.Equal(["DEM-PL-2", "DEM-PL-3"], cut.FindAll("aside.column ul.waiting-list > li code.address").Select(a => a.TextContent).Where(a => a.StartsWith("DEM-PL-", StringComparison.Ordinal)));
        Assert.Equal(["DEM-PL-1"], PlanRows(cut));

        await cut.InvokeAsync(() => Session.Show(new WorldView(
            Session.World.Nodes.Select(n => n.Id == "demo/@plan/DEM-PL-3" ? n with { WaitsOnHuman = false, WaitsInside = true } : n),
            Session.World.Links)));

        cut.WaitForAssertion(() => Assert.Equal(["DEM-PL-3", "DEM-PL-1"], PlanRows(cut)));
    }

    [Fact]
    public async Task A_waiting_plan_steps_address_is_a_badge_that_selects_the_step_beside_its_title_button()
    {
        var cut = Desk();
        var step = Session.World.Nodes.First(n => n.Repository == "demo" && n.Kind == NodeKind.PlanStep && n.Address is not null);
        await cut.InvokeAsync(() => Session.Show(new WorldView(
            Session.World.Nodes.Select(n => n.Id == step.Id ? n with { WaitsOnHuman = true } : n),
            Session.World.Links)));

        var badge = () => cut.FindAll("aside.column ul.waiting-list code.address").Single(a => a.TextContent == step.Address);
        cut.WaitForAssertion(() => Assert.NotNull(badge()));
        var row = badge().ParentElement!.ParentElement!;
        Assert.Equal("LI", row.TagName);
        Assert.Empty(row.QuerySelectorAll("button button"));

        badge().ParentElement!.Click();

        Assert.Equal(step.Id, Session.Selected);
    }

    [Fact]
    public void A_plan_in_the_desks_column_is_a_way_to_select_it()
    {
        var cut = Desk();
        Choose(cut, "plans");

        cut.FindAll("aside.column #desk-panel ul.desk-plans > li > button").Last().Click();

        Assert.Equal("demo/@plan/DEM-PL-1", Session.Selected);
    }

    [Fact]
    public async Task A_plan_that_finishes_leaves_the_tab_and_the_emptied_tab_stays_and_stays_shown()
    {
        var cut = Desk();
        Choose(cut, "plans");
        Task Finish(params int[] plans) => cut.InvokeAsync(() => Session.Show(new WorldView(
            Session.World.Nodes.Select(n => plans.Any(p => n.Id == $"demo/@plan/DEM-PL-{p}") ? n with { Live = false, State = NodeState.Passed, WaitsOnHuman = false } : n),
            Session.World.Links)));

        await Finish(3);
        cut.WaitForAssertion(() => Assert.Equal(["DEM-PL-1"], PlanRows(cut)));

        await Finish(1);
        cut.WaitForAssertion(() => Assert.Equal("0", cut.Find("aside.column #desk-tab-plans .count").TextContent));
        Assert.Equal("plans", Chosen(cut));
        Assert.Empty(cut.FindAll("aside.column ul.desk-plans"));
        // Plan 2 is not approved, so it is still under way, and is listed as waiting.
        Assert.Equal("No other plans under way.", cut.Find("aside.column #desk-panel").TextContent.Trim());
    }

    [Fact]
    public async Task A_tab_says_how_many_entries_it_holds_and_its_count_follows_what_is_loaded()
    {
        var cut = Desk();
        Assert.Equal("12", cut.Find("aside.column #desk-tab-notes .count").TextContent);
        Assert.Equal("30", cut.Find("aside.column #desk-tab-commits .count").TextContent);
        Assert.Empty(cut.FindAll("aside.column .commit-history li"));

        Choose(cut, "commits");
        await cut.InvokeAsync(() => World.Commit("demo", "one more", "Robin Vale", null));

        cut.WaitForAssertion(() => Assert.Equal(31, cut.FindAll("aside.column .commit-history li").Count));
        Assert.Equal("31", cut.Find("aside.column #desk-tab-commits .count").TextContent);
        // Only the chosen tab's panel is drawn.
        Assert.Empty(cut.FindAll("aside.column .desk-notes li"));
    }

    [Fact]
    public async Task Each_repositorys_desk_has_its_own_plans_and_its_own_chosen_tab()
    {
        var cut = Desk();
        await cut.InvokeAsync(() =>
        {
            World.AddRepository("atlas");
            World.AddDesk("atlas", "Idle.");
            World.AddPlan("atlas", "Maps are drawn", finished: false, budget: null, new PlanStepView { Letter = "a", Text = "Draw.", State = PlanStepState.Running });
            World.Commit("atlas", "a map", "Robin Vale", null);
            World.Show();
            Session.Show(World.World);
        });
        Choose(cut, "commits");

        Select(cut, "atlas/@desk");

        Assert.Equal("plans", Chosen(cut));
        Assert.Equal(["ATL-PL-1"], PlanRows(cut));

        Select(cut, "demo/@desk");

        Assert.Equal("commits", Chosen(cut));
    }
}

/// <summary>The tabs of a Desk's column, which of them is shown, what is drawn above them and the rows of its Tasks.</summary>
public class DeskTabsTests : PlaneContext
{
    private sealed class NotesFeed(IWorldFeed inner, DeskNotesView? notes, bool quiet = false) : IWorldFeed
    {
        public event Action? Changed { add => inner.Changed += value; remove => inner.Changed -= value; }

        public WorldView World => inner.World;

        public string? Notice => inner.Notice;

        public DeskDetail? Desk(string nodeId) => quiet ? null : inner.Desk(nodeId);

        public BoardDetail? Board(string nodeId) => inner.Board(nodeId);

        public DeskNotesView? Notes(string nodeId) => notes;

        public IReadOnlyList<CommitHistoryEntry>? CommitHistory(string nodeId) => inner.CommitHistory(nodeId);

        public Conversation? Conversation(string id) => inner.Conversation(id);
    }

    private IRenderedComponent<TasksPage> Desk(string scene, Func<MockWorld, IWorldFeed>? feed = null)
    {
        Open(scene, feed);
        var cut = RenderList();
        Select(cut, "demo/@desk");
        return cut;
    }

    private void Select(IRenderedComponent<TasksPage> cut, string id)
    {
        cut.InvokeAsync(() => Session.Select(id)).GetAwaiter().GetResult();
        cut.WaitForAssertion(() => Assert.Equal(id, Session.Selected));
    }

    [Fact]
    public async Task A_desk_with_commits_and_nothing_else_says_that_it_is_idle()
    {
        var cut = Desk("busy-desk", w => new NotesFeed(w, null, quiet: true));
        await cut.InvokeAsync(() =>
        {
            World.AddRepository("atlas");
            World.AddDesk("atlas", "Idle.");
            World.Commit("atlas", "a map", "Robin Vale", null);
            World.Show();
            Session.Show(World.World);
        });

        Select(cut, "atlas/@desk");

        Assert.Equal("Idle.", cut.Find("aside.column .doing").TextContent);
        Assert.NotEmpty(cut.FindAll("aside.column #desk-tab-commits"));
    }

    [Fact]
    public void An_address_in_a_note_on_the_Notes_tab_is_a_link()
    {
        var note = new DeskNoteEntry("f1", "facts", "After DEM-PL-1.", DateTimeOffset.UnixEpoch);
        var cut = Desk("busy-desk", w => new NotesFeed(w, new DeskNotesView("Heading", [note])));

        Choose(cut, "notes");

        Assert.Equal("DEM-PL-1", cut.Find("aside.column .desk-notes .work-link").TextContent);
    }

    private static void Choose(IRenderedComponent<TasksPage> cut, string tab) => cut.Find($"aside.column #desk-tab-{tab}").Click();

    private static List<string> Tabs(IRenderedComponent<TasksPage> cut) =>
        [.. cut.FindAll("aside.column [role=tab]").Select(t => t.Id!["desk-tab-".Length..])];

    private static string Chosen(IRenderedComponent<TasksPage> cut) =>
        cut.Find("aside.column [role=tab][aria-selected=true]").Id!["desk-tab-".Length..];

    private static List<string> Addresses(IEnumerable<AngleSharp.Dom.IElement> rows) => [.. rows.Select(r => r.QuerySelector("code.address")!.TextContent)];

    private static IEnumerable<AngleSharp.Dom.IElement> InPlace(IRenderedComponent<TasksPage> cut) => cut.FindAll("aside.column #desk-panel > ul.desk-tasks > li");

    /// <summary>The Desk of a scene with tasks, whose live tasks are put by those, one for each state given, numbered from 1.</summary>
    private async Task<IRenderedComponent<TasksPage>> DeskWithTasks(params string[] states)
    {
        var cut = Desk("three-repositories");
        var template = Session.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Repository == "demo" && World.Find("demo", n.TaskId!)?.CurrentStep is not null);
        var nodes = Session.World.Nodes.Where(n => !(n.Kind == NodeKind.Task && n.Repository == "demo" && n.Live))
            .Concat(states.Select((state, i) => template with
            {
                Id = $"{template.Id}-{i + 1}",
                Address = $"TST-TK-{i + 1}",
                Live = true,
                WaitsOnHuman = state == "waiting",
                State = state switch { "paused" => NodeState.Paused, "pausing" => NodeState.Pausing, "waiting" => NodeState.AwaitingHuman, _ => NodeState.Running },
                Stalled = state == "stalled",
                PausedBy = null,
            }));
        await cut.InvokeAsync(() => Session.Show(new WorldView(nodes, Session.World.Links)));
        cut.WaitForAssertion(() => Assert.Contains("tasks", Tabs(cut)));
        Choose(cut, "tasks");
        return cut;
    }

    private string Clone(int i) => Session.World.Nodes.First(n => n.Address == $"TST-TK-{i}").Id;

    private Task Show(IRenderedComponent<TasksPage> cut, Func<WorldNode, WorldNode?> change) => cut.InvokeAsync(() =>
        Session.Show(new WorldView(Session.World.Nodes.Select(change).OfType<WorldNode>(), Session.World.Links)));

    /// <summary>Changes what the mock's repositories hold, which its feed shows only once it is told.</summary>
    private Task Held(IRenderedComponent<TasksPage> cut, Action change) => cut.InvokeAsync(() =>
    {
        change();
        World.Show();
        Session.Show(World.World);
    });

    [Fact]
    public async Task The_tabs_are_in_order_and_each_has_its_count_the_waiting_one_marked()
    {
        var cut = Desk("busy-desk");

        await Held(cut, () => World.Queue("demo", "main", "mending", "DEM-PL-1", "DEM-PL-2"));

        cut.WaitForAssertion(() => Assert.Equal(["waiting", "tasks", "queue", "plans", "notes", "commits"], Tabs(cut)));
        Assert.Equal(["3", "1", "2", "1", "12", "30"], cut.FindAll("aside.column [role=tab] .count").Select(c => c.TextContent));
        Assert.Equal("desk-tab-waiting", cut.Find("aside.column [role=tab] .count.waiting-on-you").ParentElement!.Id);
    }

    [Fact]
    public async Task Each_list_is_drawn_only_inside_the_panel_of_its_own_tab()
    {
        var cut = Desk("busy-desk");
        await Held(cut, () => World.Queue("demo", "main", "mending", "DEM-PL-1", "DEM-PL-2"));
        (string Tab, string List)[] lists =
        [
            ("waiting", "ul.waiting-list"), ("tasks", "ul.desk-tasks:not(.desk-queue)"), ("queue", "ol.desk-queue"),
            ("plans", "ul.desk-plans"), ("notes", ".desk-notes"), ("commits", ".commit-history"),
        ];
        cut.WaitForElement("aside.column #desk-tab-queue");

        foreach (var (tab, list) in lists)
        {
            Choose(cut, tab);

            Assert.Single(cut.FindAll(string.Join(", ", lists.Select(l => $"aside.column {l.List}"))));
            Assert.Single(cut.FindAll($"aside.column #desk-panel {list}"));
            Assert.Equal($"desk-tab-{tab}", cut.Find("aside.column #desk-panel[role=tabpanel]").GetAttribute("aria-labelledby"));
        }
    }

    [Fact]
    public async Task The_merge_queue_tab_counts_the_places_of_every_queue_and_each_queue_says_its_branch()
    {
        var cut = Desk("merge-queue");

        await Held(cut, () => World.Queue("demo", "release", "checking", "one", "two"));

        cut.WaitForAssertion(() => Assert.Equal("5", cut.Find("aside.column #desk-tab-queue .count").TextContent));
        Choose(cut, "queue");
        Assert.Equal(["Merge queue into main", "Merge queue into release"], cut.FindAll("aside.column #desk-panel h3").Select(h => h.TextContent));
        cut.FindAll("aside.column ol.desk-queue button").Single(b => b.TextContent == "Webhooks are kept").Click();
        Assert.Equal("demo/@plan/DEM-PL-1", Session.Selected);
    }

    [Fact]
    public async Task A_wait_that_arrives_leaves_the_shown_tab_open_and_is_the_default_on_coming_back()
    {
        var cut = Desk("merge-queue");
        Assert.Equal("tasks", Chosen(cut));

        await Show(cut, n => n.Id == "demo/@plan/DEM-PL-2" ? n with { WaitsOnHuman = true } : n);

        cut.WaitForAssertion(() => Assert.Equal("waiting", Tabs(cut)[0]));
        Assert.Equal("tasks", Chosen(cut));

        Select(cut, "demo/@plan/DEM-PL-1");
        Select(cut, "demo/@desk");

        Assert.Equal("waiting", Chosen(cut));
    }

    [Fact]
    public async Task A_narrow_windows_desk_that_was_not_in_view_opens_on_what_waits()
    {
        Open("merge-queue");
        Session.SetNarrow(true);
        var cut = RenderList();

        await Show(cut, n => n.Id == "demo/@plan/DEM-PL-2" ? n with { WaitsOnHuman = true } : n);
        Select(cut, "demo/@desk");

        Assert.Equal("waiting", Chosen(cut));
    }

    [Fact]
    public async Task A_desk_with_nothing_has_every_tab_with_a_count_of_none_and_shows_the_first_ones_line()
    {
        var cut = Desk("busy-desk", w => new NotesFeed(w, new DeskNotesView("Heading", [])));
        await cut.InvokeAsync(() =>
        {
            World.AddRepository("atlas");
            World.AddDesk("atlas", "Idle.");
            World.Show();
            Session.Show(World.World);
        });

        Select(cut, "atlas/@desk");

        // The mock has read no commits of a repository with none, so that tab bears no count.
        Assert.Equal(["waiting", "tasks", "queue", "plans", "notes", "commits"], Tabs(cut));
        Assert.Equal(["0", "0", "0", "0", "0"], cut.FindAll("aside.column [role=tab] .count").Select(c => c.TextContent));
        Assert.Empty(cut.FindAll("aside.column .count.waiting-on-you"));
        Assert.Equal("waiting", Chosen(cut));
        Assert.Equal("Nothing waits on you.", cut.Find("aside.column #desk-panel").TextContent.Trim());
        foreach (var tab in Tabs(cut))
        {
            Choose(cut, tab);

            Assert.Single(cut.Find("aside.column #desk-panel").Children);
            Assert.NotEmpty(cut.Find("aside.column #desk-panel > p.muted").TextContent);
        }
    }

    [Fact]
    public async Task A_chosen_tab_that_empties_stays_shown_and_the_waiting_mark_goes_at_none()
    {
        var cut = Desk("busy-desk");
        Choose(cut, "waiting");

        await Show(cut, n => n with { WaitsOnHuman = false });

        cut.WaitForAssertion(() => Assert.Equal("0", cut.Find("aside.column #desk-tab-waiting .count").TextContent));
        Assert.Empty(cut.FindAll("aside.column .count.waiting-on-you"));
        Assert.Equal("waiting", Chosen(cut));

        Select(cut, "demo/@plan/DEM-PL-1");
        Select(cut, "demo/@desk");

        Assert.Equal("waiting", Chosen(cut));
    }

    [Fact]
    public void Where_nothing_is_chosen_the_first_tab_with_entries_is_shown()
    {
        var cut = Desk("merge-queue");

        Assert.Equal("0", cut.Find("aside.column #desk-tab-waiting .count").TextContent);
        Assert.Equal("tasks", Chosen(cut));
    }

    [Fact]
    public async Task A_problem_of_the_desk_and_a_failed_read_of_the_notes_or_the_queues_are_drawn_outside_the_panel_whichever_tab_is_chosen()
    {
        var cut = Desk("busy-desk", w => new NotesFeed(w, new DeskNotesView("Heading", [], "The notes cannot be read.")));
        await Held(cut, () => World.FailQueues("demo", "The merge queues cannot be read."));
        await Show(cut, n => n.Kind == NodeKind.Desk ? n with { Problem = "The Desk is gone." } : n);

        // Neither the notes nor the queues were read, so neither tab says none.
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("aside.column #desk-tab-notes .count, aside.column #desk-tab-queue .count")));
        Assert.Equal(["waiting", "tasks", "queue", "plans", "notes", "commits"], Tabs(cut));
        foreach (var tab in Tabs(cut))
        {
            Choose(cut, tab);

            Assert.Equal(["The Desk is gone.", "The notes cannot be read.", "The merge queues cannot be read."], cut.FindAll("aside.column div.banner.failed").Select(b => b.TextContent));
            Assert.Empty(cut.FindAll("aside.column #desk-panel div.banner"));
        }

        Choose(cut, "notes");
        Assert.Equal("Notes not read.", cut.Find("aside.column #desk-panel").TextContent.Trim());
        Choose(cut, "queue");
        Assert.Equal("Merge queues not read.", cut.Find("aside.column #desk-panel").TextContent.Trim());
    }

    [Fact]
    public async Task A_queue_read_before_a_failed_read_keeps_its_count_and_list()
    {
        var cut = Desk("merge-queue");

        await Held(cut, () => World.FailQueues("demo", "The merge queues cannot be read."));

        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("aside.column div.banner.failed")));
        Assert.Equal("3", cut.Find("aside.column #desk-tab-queue .count").TextContent);
        Choose(cut, "queue");
        Assert.Equal(3, cut.FindAll("aside.column ol.desk-queue > li").Count);
    }

    [Fact]
    public void The_chosen_tab_is_the_same_on_coming_back_to_the_desk()
    {
        var cut = Desk("busy-desk");
        Choose(cut, "commits");

        Select(cut, "demo/@plan/DEM-PL-1");
        Select(cut, "demo/@desk");

        Assert.Equal("commits", Chosen(cut));
        Assert.NotEmpty(cut.FindAll("aside.column #desk-panel .commit-history li"));
    }

    [Fact]
    public async Task Tasks_lists_each_task_under_way_as_a_row_with_its_badge_name_and_step_and_stalled_come_first_then_paused()
    {
        var cut = await DeskWithTasks("running", "pausing", "stalled", "running", "paused");

        Assert.Equal(["TST-TK-3", "TST-TK-2", "TST-TK-5", "TST-TK-1", "TST-TK-4"], Addresses(InPlace(cut)));
        Assert.Empty(cut.FindAll("aside.column details"));
        var row = InPlace(cut).First();
        var task = World.Find("demo", Session.World.Nodes.First(n => n.Address == "TST-TK-3").TaskId!)!;
        Assert.Equal(task.CurrentStep, row.QuerySelector("code.current-step")!.TextContent);
        var finished = Session.World.Nodes.Count(n => n.Kind == NodeKind.Task && n.Repository == "demo" && !n.Live);
        Assert.True(finished > 0);
        Assert.Equal(finished.ToString(System.Globalization.CultureInfo.InvariantCulture), cut.Find("aside.column dl.desk-facts").QuerySelectorAll("div").Single(d => d.QuerySelector("dt")!.TextContent == "Finished").QuerySelector("dd")!.TextContent);

        row.QuerySelectorAll("button").Last().Click();

        Assert.Equal(Clone(3), Session.Selected);
    }

    [Fact]
    public async Task Every_task_under_way_is_a_row_in_place_however_many_there_are()
    {
        var cut = await DeskWithTasks("running", "paused", "stalled", "running", "paused", "stalled", "paused", "stalled");

        Assert.Equal(["TST-TK-3", "TST-TK-6", "TST-TK-8", "TST-TK-2", "TST-TK-5", "TST-TK-7", "TST-TK-1", "TST-TK-4"], Addresses(InPlace(cut)));
        Assert.Empty(cut.FindAll("aside.column details"));
    }

    [Fact]
    public async Task A_task_that_waits_on_the_person_is_in_the_waiting_list_and_is_no_row()
    {
        var cut = await DeskWithTasks("running", "waiting");

        Assert.Equal(["TST-TK-1"], Addresses(InPlace(cut)));
        Choose(cut, "waiting");
        var waiting = cut.FindAll("aside.column ul.waiting-list > li > button");
        Assert.Equal(Session.World.Nodes.Count(n => n.Kind is NodeKind.Task or NodeKind.Plan or NodeKind.PlanStep && n.Repository == "demo" && n.WaitsOnHuman), waiting.Count);
        waiting.Last().Click();
        Assert.Equal(Clone(2), Session.Selected);
    }
}

public class DeskOfAMissingRepositoryTests : PlaneContext
{
    private static readonly WorldView Missing = WorldView.Of([new("demo"), new("gone", Missing: true)], []);

    [Fact]
    public async Task A_missing_repositorys_desk_has_every_tab_and_none_says_that_there_is_nothing()
    {
        Open("quiet-task");
        var cut = RenderList();
        await cut.InvokeAsync(() =>
        {
            World.AddRepository("gone");
            World.AddDesk("gone", "Idle.");
            World.Lose("gone");
            World.Show();
            Session.Show(World.World);
            Session.Select(WorldView.DeskNodeId("gone"));
        });

        cut.WaitForAssertion(() => Assert.Equal(6, cut.FindAll("aside.column [role=tab]").Count));
        Assert.Empty(cut.FindAll("aside.column [role=tab] .count"));
        foreach (var id in cut.FindAll("aside.column [role=tab]").Select(t => t.Id).ToList())
        {
            cut.Find($"aside.column #{id}").Click();

            Assert.Contains("not available", cut.Find("aside.column #desk-panel").TextContent, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Only_the_column_of_a_missing_repositorys_desk_shows_a_problem_in_a_failed_banner_and_it_has_no_conversation()
    {
        Open("quiet-task", show: false);
        Session.Show(Missing);
        Session.Select(WorldView.DeskNodeId("gone"));

        var cut = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        var column = cut.Find("aside.column");

        Assert.NotEmpty(column.QuerySelector("div.banner.failed")!.TextContent);
        Assert.Empty(column.QuerySelectorAll("section.conversation, form.say, .talk"));

        Session.Select(WorldView.DeskNodeId("demo"));
        Assert.Empty(Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find("aside.column").QuerySelectorAll("div.banner.failed"));
    }
}

public class WorldColumnTests : PlaneContext
{
    private IRenderedComponent<TasksPage> List(string scene, bool commands = true)
    {
        Open(scene);
        if (commands)
        {
            WithCommands();
        }

        return RenderList();
    }

    private static AngleSharp.Dom.IElement Column(IRenderedComponent<TasksPage> cut) => cut.Find("aside.column");

    private async Task Select(IRenderedComponent<TasksPage> cut, string id)
    {
        await cut.InvokeAsync(() => Session.Select(id));
        cut.WaitForAssertion(() => Assert.Equal(id, Session.Selected));
    }

    private static string Head(IRenderedComponent<TasksPage> cut) => Column(cut).QuerySelector(".column-head .kind")!.TextContent;

    private static void NoKind(IRenderedComponent<TasksPage> cut) => Assert.Null(Column(cut).QuerySelector(".column-head .kind"));

    private static string Name(IRenderedComponent<TasksPage> cut) => Column(cut).QuerySelector(".column-head h2")!.TextContent;

    private static IReadOnlyList<AngleSharp.Dom.IElement> Said(IRenderedComponent<TasksPage> cut) => Column(cut).QuerySelectorAll("ol.said li").ToList();

    private IRenderedComponent<CommandBar> OpenBar() => Render<CommandBar>();

    private static IReadOnlyList<AngleSharp.Dom.IElement> BarSaid(IRenderedComponent<CommandBar> bar) => bar.FindAll(".bar-panel ol.said li");

    private static void Say(IRenderedComponent<CommandBar> bar, string text)
    {
        bar.Find("textarea.bar-input").Input(text);
        bar.Find("form.bar").Submit();
    }

    private static string Plain(string markup) => System.Text.RegularExpressions.Regex.Replace(markup, @"blazor:on[a-z]+=""\d+""", "");

    private WorldNode Find(Func<WorldNode, bool> where) => World.World.Nodes.First(where);

    [Fact]
    public void With_nothing_selected_the_column_shows_the_conversation_with_the_desk_of_the_current_repository()
    {
        var cut = List("three-repositories");

        var desk = World.World.Find("demo/@desk")!;
        Assert.Null(Session.Selected);
        NoKind(cut);
        Assert.Equal(desk.Label, Name(cut));
        Assert.Equal("Idle.", Column(cut).QuerySelector(".doing")!.TextContent);
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say, textarea"));
        Assert.Equal("Message", Column(cut).QuerySelector("button.message")!.TextContent);
        Assert.Equal(desk.Address, Column(cut).QuerySelector("code.address")!.TextContent);
        Assert.Null(Column(cut).QuerySelector(".column-head .unavailable"));
    }

    [Fact]
    public async Task With_nothing_selected_the_column_follows_the_repository_under_the_middle_of_the_plane_view()
    {
        Open("three-repositories");
        WithCommands();
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var plane = page.FindComponent<SkinPlane>().Instance;

        foreach (var key in new[] { "atlas", "garden", "demo" })
        {
            var box = plane.Layout.RegionOf(key)!.Box;
            await page.InvokeAsync(() => plane.ViewSettled(box.CentreX - 500, box.CentreY - 500, 1000, 1000, 0.4));

            page.WaitForAssertion(() => Assert.Equal(World.World.Find($"{key}/@desk")!.Address, page.Find("aside.column code.address").TextContent));
        }
    }

    [Fact]
    public void With_nothing_selected_and_no_desk_made_the_column_shows_the_plain_desk_which_cannot_be_talked_to()
    {
        var cut = List("quiet-task");

        NoKind(cut);
        Assert.Equal("Desk", Name(cut));
        Assert.NotNull(Column(cut).QuerySelector(".column-head .unavailable"));
        Assert.Empty(Column(cut).QuerySelectorAll("form.say, section.conversation, .talk"));
        Assert.Null(Column(cut).QuerySelector(".column-head code.address"));
    }

    [Fact]
    public async Task A_repository_in_a_host_without_commands_has_neither_a_new_task_nor_removal()
    {
        var cut = List("three-repositories", commands: false);
        await Select(cut, "demo");

        Assert.Empty(Column(cut).QuerySelectorAll("button.new-task, button.danger"));
        Assert.NotNull(Column(cut).QuerySelector(".by-state"));
    }

    [Fact]
    public async Task A_desk_shows_what_it_is_doing_and_a_message_button_and_no_new_task_though_its_repository_panel_has_one()
    {
        var cut = List("swarm");
        await Select(cut, "demo/@desk");

        NoKind(cut);
        Assert.Equal("Watching one task.", Column(cut).QuerySelector(".doing")!.TextContent);
        Assert.Equal("Message", Column(cut).QuerySelector("button.message")!.TextContent);
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say"));
        Assert.Empty(Column(cut).QuerySelectorAll("button.new-task"));
        Assert.DoesNotContain(Column(cut).QuerySelectorAll("button"), b => b.TextContent == "New task");

        await Select(cut, "demo");

        Assert.NotNull(Column(cut).QuerySelector("button.new-task"));
    }

    [Fact]
    public async Task A_task_shows_its_detail_and_a_link_to_its_full_width_page_and_a_button_to_message_its_user_facing_agent()
    {
        var cut = List("three-repositories");
        var task = Find(n => n.Kind == NodeKind.Task && n.Id.EndsWith("0856-reviewed", StringComparison.Ordinal) && n.Repository == "demo");
        await Select(cut, task.Id);

        Assert.Equal(("Task", Format.Title(task)), (Head(cut), Name(cut)));
        Assert.Equal($"r/demo/tasks/{task.TaskId}", Column(cut).QuerySelector("a.full-width")!.GetAttribute("href"));
        Assert.Single(cut.FindComponents<TaskDetail>());
        var speaker = Session.Children(task.Id).First(n => n.MayBeTalkedTo);
        Assert.Equal($"Message {speaker.Label}", Column(cut).QuerySelector("button.message")!.TextContent);
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say, p.chat-with"));
    }

    [Fact]
    public async Task The_conversation_in_the_bar_for_a_task_and_the_one_on_its_page_are_with_the_same_speaker_and_show_the_same_items()
    {
        var cut = List("swarm");
        var bar = OpenBar();
        var task = Find(n => n.Kind == NodeKind.Task);
        await Select(cut, task.Id);

        var page = Render<TaskPage>(p => p.Add(x => x.Repository, task.Repository!).Add(x => x.TaskId, task.TaskId!));

        var speaker = Session.Children(task.Id).First(n => n.MayBeTalkedTo);
        Assert.Equal(speaker.Id, Session.Listener!.Id);
        Assert.Equal($"Conversation with {speaker.Label}", bar.Find(".bar-panel section.conversation").GetAttribute("aria-label"));
        Assert.Equal(speaker.Label, page.Find("h3.speaker").TextContent);
        var docked = BarSaid(bar).Select(li => li.TextContent).ToList();
        var full = page.FindAll("section.conversation ol.said li").Select(li => li.TextContent).ToList();
        Assert.NotEmpty(docked);
        Assert.Equal(full, docked);
        Assert.Equal(World.Conversation(speaker.Id)!.Items.Count, docked.Count);
    }

    [Fact]
    public async Task A_task_with_no_agent_that_may_be_talked_to_has_no_conversation()
    {
        var cut = List("quiet-task");
        var task = Find(n => n.Kind == NodeKind.Task);
        await Select(cut, task.Id);

        Assert.Single(cut.FindComponents<TaskDetail>());
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say, textarea"));
    }

    [Fact]
    public async Task An_agent_shows_its_step_and_a_conversation_only_when_it_may_be_talked_to()
    {
        var cut = List("swarm");
        var bar = OpenBar();
        var plan = Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);
        var worker = Find(n => n.Kind == NodeKind.Agent && !n.MayBeTalkedTo);

        await Select(cut, plan.Id);
        Assert.Contains(Head(cut), new[] { "Author", "Review" });
        Assert.Single(cut.FindComponents<StepDetail>());
        Assert.Equal(World.Conversation(plan.Id)!.Messages.Count, BarSaid(bar).Count);
        Assert.Equal("Message", Column(cut).QuerySelector("button.message")!.TextContent);
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say"));

        await Select(cut, worker.Id);
        Assert.Single(cut.FindComponents<StepDetail>());
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say, .talk"));
    }

    [Fact]
    public async Task An_agent_work_was_sent_back_to_says_how_many_times()
    {
        var cut = List("review-loop");
        var agent = Find(n => n.Kind == NodeKind.Agent && n.Id.Contains("0854", StringComparison.Ordinal) && n.Id.EndsWith("/implement", StringComparison.Ordinal));
        await Select(cut, agent.Id);

        Assert.Contains("Sent back 1 time", Column(cut).TextContent);

        var other = Find(n => n.Kind == NodeKind.Agent && n.Id.Contains("0854", StringComparison.Ordinal) && n.Id.EndsWith("/review", StringComparison.Ordinal));
        await Select(cut, other.Id);
        Assert.DoesNotContain("sent back to it", Column(cut).TextContent);
    }

    [Fact]
    public async Task An_attempt_shows_that_try_and_nothing_to_say_to_it()
    {
        var cut = List("review-loop");
        var agent = Find(n => n.Kind == NodeKind.Agent && n.Id.Contains("0854", StringComparison.Ordinal) && n.Id.EndsWith("/implement", StringComparison.Ordinal));
        var attempt = World.World.Children(agent.Id).Last();
        await Select(cut, attempt.Id);

        Assert.Equal("Attempt", Head(cut));
        var detail = Assert.Single(cut.FindComponents<StepDetail>());
        Assert.Equal(attempt.Attempt, detail.Instance.Attempt);
        Assert.True(attempt.Attempt > 1);
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say"));
    }

    [Fact]
    public async Task A_gate_waiting_on_you_offers_the_decision_and_shows_the_step_the_change_and_the_checks()
    {
        var cut = List("three-repositories");
        var gate = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.AwaitingHuman);
        await Select(cut, gate.Id);

        var task = World.Find(gate.Repository!, gate.TaskId!)!;
        Assert.Equal("Gate", Head(cut));
        Assert.Equal(1 + task.Steps.Count(s => s.Step.Kind == StepKind.Check), cut.FindComponents<StepDetail>().Count);

        cut.FindAll("aside.column [role=tab]").Single(t => t.TextContent == "Change").Click();

        Assert.Single(cut.FindComponents<ChangeView>());
        Assert.Contains(Column(cut).QuerySelectorAll(".toolbar button"), b => b.TextContent == "Approve");
    }

    [Theory]
    [InlineData(NodeKind.Gate)]
    [InlineData(NodeKind.Task)]
    public async Task A_planning_tasks_gate_with_an_answer_not_in_its_plan_offers_no_approval_in_the_column(NodeKind selected)
    {
        var cut = List("answer-not-in-plan");
        var gate = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.AwaitingHuman);
        await Select(cut, selected == NodeKind.Gate ? gate.Id : gate.Parent!);

        var task = World.Find(gate.Repository!, gate.TaskId!)!;
        var answered = Assert.Single(task.Questions, q => q.Replies.Count > 0);
        Assert.Equal([answered.Number], task.QuestionsNotInPlan);
        var toolbar = Assert.Single(Column(cut).QuerySelectorAll(".toolbar"));
        Assert.Equal($"Question {answered.Number}", toolbar.QuerySelector("span.withheld")!.GetAttribute("data-tip"));
        Assert.Equal(["Send back", "Archive", "Decline"], toolbar.QuerySelectorAll("button:not(.message)").Select(b => b.TextContent));
    }

    [Fact]
    public async Task A_gate_not_yet_reached_offers_no_decision()
    {
        var cut = List("three-repositories");
        var gate = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.Waiting);
        await Select(cut, gate.Id);

        Assert.DoesNotContain(Column(cut).QuerySelectorAll("button"), b => b.TextContent == "Approve");
        Assert.Empty(Column(cut).QuerySelectorAll(".banner.awaiting"));
        cut.FindAll("aside.column [role=tab]").Single(t => t.TextContent == "Change").Click();
        Assert.Single(cut.FindComponents<ChangeView>());
    }

    [Fact]
    public async Task The_kind_line_is_left_out_whenever_it_repeats_the_name_ignoring_case()
    {
        var cut = List("three-repositories");
        var task = Find(n => n.Kind == NodeKind.Task);
        var renamed = World.World.Nodes.Select(n => n.Id == task.Id ? n with { Label = "TASK", Icon = null } : n);
        await cut.InvokeAsync(() => Session.Show(new WorldView(renamed, World.World.Links)));

        await Select(cut, task.Id);

        Assert.Empty(Column(cut).QuerySelectorAll(".column-head .kind"));
    }

    [Fact]
    public async Task The_desk_hint_is_a_button_carrying_the_tip_once_and_the_head_is_named_aloud()
    {
        var cut = List("three-repositories");

        var hint = Column(cut).QuerySelector(".column-head button.about")!;
        var tip = hint.GetAttribute("data-tip");

        Assert.Equal("button", hint.GetAttribute("type"));
        Assert.False(string.IsNullOrEmpty(tip));
        // A screen reader names the button by this.
        Assert.False(string.IsNullOrEmpty(hint.GetAttribute("aria-label")));
        Assert.EndsWith("#info", hint.QuerySelector("svg.icon use")!.GetAttribute("href"));
        Assert.False(hint.HasAttribute("aria-describedby"));
        Assert.DoesNotContain(Column(cut).QuerySelectorAll("[hidden]"), e => e.TextContent == tip);
        Assert.Equal("Desk of demo", Column(cut).QuerySelector(".column-head h2")!.GetAttribute("aria-label"));

        var task = Find(n => n.Kind == NodeKind.Task);
        await Select(cut, task.Id);
        Assert.Equal(WorldSession.SpokenTitle(task, Session.World), Column(cut).QuerySelector(".column-head h2")!.GetAttribute("aria-label"));
        // Only a desk has the hint.
        Assert.Empty(Column(cut).QuerySelectorAll(".column-head .about, .column-head .unavailable"));
    }

    [Fact]
    public async Task A_check_shows_its_step_and_nothing_to_say_to_it()
    {
        var cut = List("three-repositories");
        var check = Find(n => n.Kind == NodeKind.Check);
        await Select(cut, check.Id);

        NoKind(cut);
        Assert.Equal(check.Label, Name(cut));
        Assert.Single(cut.FindComponents<StepDetail>());
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say, .banner.awaiting"));
    }

    [Fact]
    public async Task A_boards_posts_are_not_drawn_in_the_column_and_nothing_is_written_there()
    {
        var cut = List("swarm");
        var board = Find(n => n.Kind == NodeKind.Board);
        await Select(cut, board.Id);

        Assert.Equal("Board", Head(cut));
        var posts = World.Board(board.Id)!.Posts;
        Assert.NotEmpty(posts);
        Assert.All(posts, post => Assert.DoesNotContain(post.Text, Column(cut).TextContent));
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say, textarea"));
    }

    [Fact]
    public async Task A_step_chosen_in_the_workflow_opens_and_keeps_its_open_call_across_tabs()
    {
        var cut = List("inspector");
        // The task that has reached its gate, whose author made a call.
        await Select(cut, World.World.Nodes.Last(n => n.Kind == NodeKind.Gate).Id);
        void Open(string tab) => Column(cut).QuerySelectorAll("[role=tab]").Single(b => b.TextContent.Trim() == tab).Click();

        Open("Workflow");
        cut.Find("aside.column g.node[aria-label^=implement]").Click();

        cut.WaitForAssertion(() => Assert.Equal("Author", Head(cut)));
        Assert.Equal("Step", Column(cut).QuerySelector("[role=tab][aria-selected=true]")!.TextContent.Trim());

        cut.WaitForElement("aside.column .transcript details > summary").Click();
        Open("Budget");
        Open("Step");

        Assert.NotNull(Column(cut).QuerySelector(".transcript details[open]"));
    }

    [Fact]
    public async Task A_link_shows_its_ends_as_buttons_that_select_them_and_the_times_work_was_sent_back()
    {
        var cut = List("review-loop");
        var link = World.World.Links.First(l => l is { Kind: LinkKind.SendsBack });
        await cut.InvokeAsync(() => Session.Select(link.Id));
        cut.WaitForAssertion(() => Assert.Equal(link.Id, Session.Selected));

        Assert.Equal("Link", Head(cut));
        Assert.Equal(WorldSession.KindName(link.Kind), Name(cut));
        Assert.Equal($"{link.Count} of {link.Limit}", Column(cut).QuerySelectorAll(".facts div").Single(d => d.QuerySelector("dt")!.TextContent == "Count").QuerySelector("dd")!.TextContent);
        var ends = Column(cut).QuerySelectorAll(".facts button.as-link").ToList();
        Assert.Equal(2, ends.Count);

        ends[1].Click();

        cut.WaitForAssertion(() => Assert.Equal(link.To, Session.Selected));
        Assert.Contains(Head(cut), new[] { "Author", "Review" });
    }

    [Fact]
    public async Task A_link_shows_the_conversation_between_its_ends_and_no_box_to_write_in()
    {
        var cut = List("concept");
        var link = World.World.Links.First(l => l.Kind == LinkKind.TalksTo && World.Conversation(l.Id) is not null);
        await cut.InvokeAsync(() => Session.Select(link.Id));
        cut.WaitForAssertion(() => Assert.Equal(link.Id, Session.Selected));

        Assert.Equal(World.Conversation(link.Id)!.Messages.Select(m => m.Text), Said(cut).Select(li => li.QuerySelector("p")!.TextContent));
        Assert.Empty(Column(cut).QuerySelectorAll("form.say"));
        // While a link is selected the column does not show the desk.
        Assert.Equal("Link", Head(cut));
        Assert.Empty(Column(cut).QuerySelectorAll(".doing"));
    }

    [Fact]
    public async Task A_message_button_is_drawn_only_for_a_node_that_may_be_talked_to_and_only_with_commands()
    {
        var with = List("swarm");
        foreach (var node in World.World.Nodes.Where(n => n.Kind is NodeKind.Agent or NodeKind.Desk or NodeKind.Board or NodeKind.Gate or NodeKind.Check or NodeKind.Task or NodeKind.Repository))
        {
            await Select(with, node.Id);

            // A repository is written to through its Desk.
            var speaks = node.MayBeTalkedTo || node.Kind == NodeKind.Repository ||(node.Kind == NodeKind.Task && Session.Children(node.Id).Any(c => c.MayBeTalkedTo && c.Kind != NodeKind.Board));
            Assert.Equal(speaks, Column(with).QuerySelector("button.message") is not null);
            Assert.Empty(Column(with).QuerySelectorAll("form.say, textarea"));
        }
    }

    [Fact]
    public async Task Without_commands_a_node_that_may_be_talked_to_has_no_button_but_the_bar_still_shows_what_was_said()
    {
        var cut = List("swarm", commands: false);
        var bar = OpenBar();
        var plan = Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);
        await Select(cut, plan.Id);

        Assert.Empty(Column(cut).QuerySelectorAll("form.say, textarea, .talk"));
        Assert.Equal(2, BarSaid(bar).Count);
        Assert.Empty(bar.FindAll(".bar-panel form.say"));
    }

    [Fact]
    public async Task Sending_from_the_bar_shows_the_message_and_after_a_while_the_reply_in_that_conversation_and_in_no_other()
    {
        var cut = List("swarm");
        var bar = OpenBar();
        var plan = Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);
        var desk = World.World.Find("demo/@desk")!;
        await Select(cut, plan.Id);
        var before = BarSaid(bar).Count;

        Say(bar, "Please keep going");

        cut.WaitForAssertion(() => Assert.Equal(before + 1, BarSaid(bar).Count));
        var mine = BarSaid(bar).First();
        Assert.Contains("mine", mine.ClassList);
        Assert.Equal("Please keep going", mine.QuerySelector("p")!.TextContent);
        Assert.Equal("", bar.Find("textarea.bar-input").GetAttribute("value") ?? "");

        World.Advance(MockWorld.Start);
        World.Advance(MockWorld.Start + TimeSpan.FromSeconds(30));

        cut.WaitForAssertion(() => Assert.Equal(before + 2, BarSaid(bar).Count));
        Assert.DoesNotContain("mine", BarSaid(bar).First().ClassList);

        await Select(cut, desk.Id);
        Assert.Empty(BarSaid(bar));
        var board = Find(n => n.Kind == NodeKind.Board);
        await Select(cut, board.Id);
        Assert.DoesNotContain("Please keep going", bar.Find(".bar-panel").TextContent);
    }

    [Fact]
    public async Task A_message_to_the_desk_stays_in_the_desks_conversation()
    {
        var cut = List("swarm");
        var bar = OpenBar();
        var plan = Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);
        await Select(cut, "demo/@desk");

        Say(bar, "Start something");

        cut.WaitForAssertion(() => Assert.Single(BarSaid(bar)));
        await Select(cut, plan.Id);
        Assert.Equal(2, BarSaid(bar).Count);
        Assert.Equal(World.Conversation(plan.Id)!.Messages.Count, BarSaid(bar).Count);
    }

    [Fact]
    public async Task A_message_the_host_refuses_is_shown_as_text_and_stays_in_the_box()
    {
        Open("swarm");
        var commands = new FakeCommands { Answer = new CommandOutcome(false, Samples.Markup) };
        WithCommands(commands);
        var cut = RenderList();
        var bar = OpenBar();
        await Select(cut, "demo/@desk");

        Say(bar, "hello");

        cut.WaitForAssertion(() => Assert.Equal(Samples.Markup, bar.Find(".bar-said.failed").TextContent));
        Assert.Equal([("demo/@desk", "hello")], commands.Sent);
        Assert.Equal("hello", bar.Find("textarea.bar-input").GetAttribute("value"));
        Assert.Empty(bar.FindAll("script"));
    }

    [Fact]
    public async Task Approving_from_the_column_sends_the_same_decision_the_task_page_sends()
    {
        Open("three-repositories");
        var commands = new FakeCommands();
        WithCommands(commands);
        var cut = RenderList();
        var gate = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.AwaitingHuman);
        await Select(cut, gate.Id);

        Column(cut).QuerySelectorAll(".toolbar button").Single(b => b.TextContent == "Approve").Click();

        Assert.Equal([(gate.Repository!, gate.TaskId!, true, "")], commands.Decided);
    }

    [Fact]
    public async Task Rejecting_from_the_column_asks_first_and_sends_the_reason()
    {
        Open("three-repositories");
        var commands = new FakeCommands();
        WithCommands(commands);
        var cut = RenderList();
        var gate = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.AwaitingHuman);
        await Select(cut, gate.Id);

        Column(cut).QuerySelectorAll(".toolbar button").Single(b => b.TextContent == "Decline").Click();
        Assert.Empty(commands.Decided);
        Column(cut).QuerySelector("[role=alertdialog] input")!.Change("Not wanted");
        Column(cut).QuerySelectorAll("[role=alertdialog] button").Single(b => b.TextContent == "Decline").Click();

        Assert.Equal([(gate.Repository!, gate.TaskId!, false, "Not wanted")], commands.Decided);
    }

    [Fact]
    public async Task Once_a_task_is_approved_the_decision_goes_from_the_column()
    {
        var cut = List("three-repositories");
        var gate = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.AwaitingHuman);
        await Select(cut, gate.Id);

        Column(cut).QuerySelectorAll(".toolbar button").Single(b => b.TextContent == "Approve").Click();

        cut.WaitForAssertion(() => Assert.DoesNotContain(Column(cut).QuerySelectorAll("button"), b => b.TextContent == "Approve"));
    }

    [Fact]
    public void The_column_is_narrow_until_it_is_widened_and_narrow_again_when_widened_twice()
    {
        var cut = List("swarm");
        var button = () => Column(cut).QuerySelector("button.widen")!;
        Assert.DoesNotContain("wide", cut.Find(".world").ClassList);
        Assert.Equal("false", button().GetAttribute("aria-pressed"));

        button().Click();

        Assert.Contains("wide", cut.Find(".world").ClassList);
        Assert.Equal("true", button().GetAttribute("aria-pressed"));

        button().Click();

        Assert.DoesNotContain("wide", cut.Find(".world").ClassList);
        Assert.Equal("false", button().GetAttribute("aria-pressed"));
    }

    [Fact]
    public async Task The_column_is_made_of_the_task_pages_parts()
    {
        var cut = List("three-repositories");
        var task = Find(n => n.Kind == NodeKind.Task && n.Id.EndsWith("0856-reviewed", StringComparison.Ordinal));
        await Select(cut, task.Id);

        Assert.Single(cut.FindComponents<TaskDetail>());
        var tab = (string name) => cut.FindAll("[role=tab]").Single(t => t.TextContent == name);

        tab("Budget").Click();
        Assert.Single(cut.FindComponents<BudgetPanel>());
        tab("Change").Click();
        Assert.Single(cut.FindComponents<ChangeView>());
        tab("Records").Click();
        Assert.Single(cut.FindComponents<RecordsView>());
        tab("Step").Click();
        Assert.Single(cut.FindComponents<StepDetail>());
    }

    [Fact]
    public async Task The_task_page_and_the_column_show_the_same_task_detail()
    {
        var cut = List("three-repositories");
        var node = Find(n => n.Kind == NodeKind.Task && n.Id.EndsWith("0830-reviewed", StringComparison.Ordinal));
        await Select(cut, node.Id);
        var inColumn = Assert.Single(cut.FindComponents<TaskDetail>());
        Assert.Empty(cut.FindComponents<TaskSubject>());

        var page = Render<TaskPage>(p => p.Add(x => x.Repository, node.Repository!).Add(x => x.TaskId, node.TaskId!));
        Assert.Single(page.FindComponents<TaskSubject>());
        var onPage = Assert.Single(page.FindComponents<TaskDetail>());
        Assert.NotNull(page.Find("section.conversation"));

        Assert.Equal(inColumn.Instance.Task, onPage.Instance.Task);
        Assert.Equal(inColumn.Instance.Folder, onPage.Instance.Folder);
        // The page also holds the agent's conversation, at the end of the step's view, and focus references differ by render.
        static string Detail(string markup) => System.Text.RegularExpressions.Regex.Replace(Plain(markup),
            @"<div class=""(task-head|toolbar)""[^>]*>.*?</div>|<details class=""task-facts"".*?</details>|<h3 class=""speaker"".*(?=</div>\s*$)|blazor:elementReference=""[^""]*""|\s+(?=<|$)|^\s+", "",
            System.Text.RegularExpressions.RegexOptions.Singleline);

        Assert.Equal(Detail(inColumn.Markup), Detail(onPage.Markup));
    }

    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    public void A_conversation_has_a_box_only_for_a_node_that_may_be_talked_to_when_there_are_commands(bool mayBeTalkedTo, bool commands, bool box)
    {
        Open("swarm");
        var node = World.World.Find("demo/@desk")! with { MayBeTalkedTo = mayBeTalkedTo };

        var cut = Render<ConversationView>(p =>
        {
            p.Add(x => x.Id, node.Id).Add(x => x.Node, node);
            if (commands)
            {
                p.Add(x => x.Commands, World);
            }
        });

        Assert.Equal(box, cut.FindAll("form.say textarea").Count == 1);
        Assert.Single(cut.FindAll("section.conversation"));
    }

    [Fact]
    public void A_conversation_nobody_may_write_in_and_nothing_said_in_it_says_so_and_has_no_form()
    {
        Open("swarm");

        var cut = Render<ConversationView>(p => p.Add(x => x.Id, "demo/@desk").Add(x => x.Node, World.World.Find("demo/@desk")! with { MayBeTalkedTo = false }));

        Assert.Single(cut.FindAll(".none"));
        Assert.Empty(cut.FindAll("form"));
    }

    [Fact]
    public async Task The_full_width_page_shows_the_conversation_with_the_tasks_agent_and_writes_to_it_from_the_bar_when_there_are_commands()
    {
        Open("swarm");
        WithCommands();
        var task = Find(n => n.Kind == NodeKind.Task);
        var plan = Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);

        var page = Render<TaskPage>(p => p.Add(x => x.Repository, task.Repository!).Add(x => x.TaskId, task.TaskId!));

        Assert.Equal(plan.Label, page.Find("h3.speaker").TextContent);
        Assert.Equal(World.Conversation(plan.Id)!.Messages.Count, page.FindAll("section.conversation ol.said li").Count);
        Assert.Empty(page.FindAll("section.conversation > form.say"));
        var bar = Render<Salon.UI.Layout.CommandBar>();
        Assert.Equal(plan.Id, Session.Listener!.Id);
        bar.Find("textarea.bar-input").Input("from the bar");
        bar.Find("form.bar").Submit();
        await bar.WaitForAssertionAsync(() => Assert.Contains(World.Conversation(plan.Id)!.Messages, m => m.Mine && m.Text == "from the bar"));
    }

    [Fact]
    public void The_full_width_page_of_a_task_with_no_agent_to_talk_to_has_no_conversation()
    {
        Open("review-loop");
        WithCommands();
        var task = Find(n => n.Kind == NodeKind.Task);
        Assert.DoesNotContain(World.World.Nodes, n => n is { Kind: NodeKind.Agent, MayBeTalkedTo: true });

        var page = Render<TaskPage>(p => p.Add(x => x.Repository, task.Repository!).Add(x => x.TaskId, task.TaskId!));

        Assert.Empty(page.FindAll("section.conversation, form.say"));
    }

    [Fact]
    public void The_full_width_page_has_no_box_without_commands_but_still_shows_what_was_said()
    {
        Open("swarm");
        var task = Find(n => n.Kind == NodeKind.Task);

        var page = Render<TaskPage>(p => p.Add(x => x.Repository, task.Repository!).Add(x => x.TaskId, task.TaskId!));

        Assert.NotEmpty(page.FindAll("section.conversation ol.said li"));
        Assert.Empty(page.FindAll("form.say"));
    }

    [Fact]
    public async Task An_agent_that_may_not_be_talked_to_shows_no_conversation_even_when_the_feed_holds_one_for_it()
    {
        Open("swarm", world => new TalkativeFeed(world));
        WithCommands();
        var cut = RenderList();
        var worker = Find(n => n.Kind == NodeKind.Agent && !n.MayBeTalkedTo);
        var plan = Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);
        Assert.NotNull(Session.World.Find(worker.Id));

        await Select(cut, worker.Id);

        Assert.NotNull(cut.Services.GetRequiredService<IWorldFeed>().Conversation(worker.Id));
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say, ol.said, .talk"));

        await Select(cut, plan.Id);
        Assert.NotNull(Column(cut).QuerySelector("button.message"));
        Assert.Empty(Column(cut).QuerySelectorAll("section.conversation, form.say"));
    }

    [Theory]
    [InlineData("thirty-live", LinkKind.Reviews, LinkState.Refused, "Refused")]
    [InlineData("three-repositories", LinkKind.Reviews, LinkState.Done, "Done")]
    [InlineData("three-repositories", LinkKind.HandsOverTo, LinkState.Live, "Running")]
    [InlineData("three-repositories", LinkKind.HandsOverTo, LinkState.Waiting, "Not started")]
    [InlineData("three-repositories", LinkKind.HandsOverTo, LinkState.Done, "Done")]
    [InlineData("review-loop", LinkKind.SendsBack, LinkState.Live, "Running")]
    public async Task A_link_says_what_state_it_is_in_and_a_review_says_what_the_verdict_was(string scene, LinkKind kind, LinkState state, string said)
    {
        var cut = List(scene);
        var link = World.World.Links.First(l => l.Kind == kind && l.State == state);

        await cut.InvokeAsync(() => Session.Select(link.Id));
        cut.WaitForAssertion(() => Assert.Equal(link.Id, Session.Selected));

        var fact = Column(cut).QuerySelector(".column-head")!;
        Assert.Equal(said, fact.QuerySelector(".badge")!.TextContent);
    }

    [Fact]
    public async Task A_repository_shows_its_path_and_its_tasks_by_state_where_what_is_over_but_waits_on_you_is_waiting_and_offers_a_new_task_and_removal()
    {
        var cut = List("thirty-live");
        var own = World.Tasks.Where(t => t.Repository == "demo").ToList();
        Assert.Contains(own, t => t.Outcome == TaskOutcome.Escalated);
        Assert.Contains(own, t => t.Outcome == TaskOutcome.BudgetExceeded);
        Assert.Contains(own, t => t.Outcome is TaskOutcome.Approved or TaskOutcome.Rejected);
        await Select(cut, "demo");

        var counts = Column(cut).QuerySelectorAll(".by-state div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent);

        Assert.Equal(("Repository", "demo"), (Head(cut), Name(cut)));
        Assert.Equal(World.Repositories.Single(r => r.Key == "demo").Path, Column(cut).QuerySelector(".repository code")!.TextContent);
        Assert.NotNull(Column(cut).QuerySelector("button.new-task"));
        Assert.NotNull(Column(cut).QuerySelector("button.danger"));
        Assert.Equal(own.Count(t => t.Outcome is TaskOutcome.AwaitingGate or TaskOutcome.Escalated or TaskOutcome.BudgetExceeded).ToString(System.Globalization.CultureInfo.InvariantCulture), counts["Waiting on you"]);
        Assert.Equal(own.Count(t => t.Outcome == TaskOutcome.Running && !t.Stalled).ToString(System.Globalization.CultureInfo.InvariantCulture), counts["Running"]);
        Assert.Equal(own.Count(t => t.Outcome is TaskOutcome.Approved or TaskOutcome.Rejected).ToString(System.Globalization.CultureInfo.InvariantCulture), counts["Finished"]);
    }
}
