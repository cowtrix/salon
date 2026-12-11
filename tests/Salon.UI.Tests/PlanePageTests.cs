using System.Text.RegularExpressions;
using System.Web;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.JSInterop;
using Salon.Core;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class PlanePageTests : PlaneContext
{
    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    private IRenderedComponent<PlanePage> Page()
    {
        var cut = RenderPage();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);
        return cut;
    }

    private static string? At(string uri) => HttpUtility.ParseQueryString(new Uri(uri).Query)["at"];

    [Fact]
    public void The_address_with_a_node_in_it_opens_the_page_with_that_node_selected()
    {
        Open("three-repositories");
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        Navigation.NavigateTo($"/plane?at={Uri.EscapeDataString(task.Id)}");

        var cut = Page();

        Assert.Equal(task.Id, Session.Selected);
        Assert.Equal(task.Id, BoundOf(cut));
        Assert.Equal(World.World.Children(task.Id).Select(n => n.Id).Order(StringComparer.Ordinal), Marks(cut).Keys.Order(StringComparer.Ordinal));
        Assert.Empty(cut.FindAll(".mark.selected"));
    }

    [Fact]
    public void The_address_with_a_part_in_it_opens_the_page_on_its_tasks_scene_with_that_part_selected()
    {
        Open("three-repositories");
        var part = World.World.Children(FirstOf(World.World, NodeKind.Task, n => n.Live).Id).First();
        Navigation.NavigateTo($"/plane?at={Uri.EscapeDataString(part.Id)}");

        var cut = Page();

        Assert.Equal(part.Id, Session.Selected);
        Assert.Equal(part.Parent, BoundOf(cut));
        Assert.Contains("selected", Marks(cut)[part.Id].ClassList);
        Assert.Single(cut.FindAll(".mark.selected"));
    }

    [Fact]
    public void An_address_naming_nothing_in_the_world_selects_nothing()
    {
        Open("three-repositories");
        Navigation.NavigateTo("/plane?at=no%2Fsuch%2Fthing");

        var cut = Page();

        Assert.Null(Session.Selected);
        Assert.Empty(cut.FindAll(".mark.selected"));
    }

    [Fact]
    public void Selecting_a_mark_writes_it_into_the_address_in_place_of_the_entry_and_a_press_on_the_background_leaves_it_and_close_takes_it_out()
    {
        Open("three-repositories");
        var cut = Page();
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);

        Marks(cut)[task.Id].Click();

        cut.WaitForAssertion(() => Assert.Equal(task.Id, At(Navigation.Uri)));
        Assert.Equal(task.Id, Session.Selected);
        Assert.True(Navigation.History.First().Options.ReplaceHistoryEntry);
        Assert.Equal(task.Id, BoundOf(cut));

        Assert.Throws<Bunit.MissingEventHandlerException>(() => cut.Find(".plane").Click());

        Assert.Equal(task.Id, Session.Selected);
        Assert.Equal(task.Id, At(Navigation.Uri));
        Assert.Equal(task.Id, BoundOf(cut));

        cut.Find("button.close").Click();

        cut.WaitForAssertion(() => Assert.Null(At(Navigation.Uri)));
        Assert.Null(Session.Selected);
        Assert.True(Navigation.History.First().Options.ReplaceHistoryEntry);
        Assert.Null(BoundOf(cut));
        Assert.DoesNotContain("selected", Marks(cut)[task.Id].ClassList);
    }

    [Fact]
    public void A_click_on_a_mark_does_not_reach_the_background_and_clear_what_it_chose()
    {
        Open("three-repositories");
        var cut = Page();
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);

        Marks(cut)[task.Id].Click();

        cut.WaitForAssertion(() => Assert.Equal(task.Id, Session.Selected));
        Assert.Equal(task.Id, BoundOf(cut));

        var part = Marks(cut).Keys.First();
        Marks(cut)[part].Click();

        cut.WaitForAssertion(() => Assert.Equal(part, Session.Selected));
        Assert.Contains("selected", Marks(cut)[part].ClassList);
        Assert.Equal(task.Id, BoundOf(cut));
    }

    [Fact]
    public void A_made_up_world_says_so_on_the_page()
    {
        Open("swarm");

        var cut = Page();

        Assert.Equal(World.Notice, cut.Find(".world-notice").TextContent);
    }

    [Fact]
    public void The_real_world_gives_no_such_notice()
    {
        var feed = new FakeFeed().With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddSingleton<IWorldFeed>(new TaskWorldFeed(feed));

        var cut = Render<PlanePage>();

        Assert.Empty(cut.FindAll(".world-notice"));
        Assert.Single(cut.FindAll(".plane"));
    }

    [Fact]
    public void The_page_remembers_that_the_plane_is_the_skin_last_opened_once()
    {
        Open("swarm");

        var cut = Page();
        cut.Render();
        Session.Select(FirstOf(World.World, NodeKind.Task).Id);

        Assert.Equal(["plane"], Script.Writes);
        Assert.Equal("plane", Script.Stored[Skins.StorageKey]);
    }
}

public class HomePageTests : BunitContext
{
    private readonly FakeScript _script = new();

    public HomePageTests() => Services.AddSingleton<IJSRuntime>(_script);

    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    private (string Path, bool Replaced) Led()
    {
        var last = Navigation.History.First();
        return (last.Uri.Replace("http://localhost/", "").TrimStart('/'), last.Options.ReplaceHistoryEntry);
    }

    [Fact]
    public void With_no_skin_chosen_it_leads_to_the_plane_in_place_of_itself()
    {
        var cut = Render<HomePage>();

        Assert.Equal(("plane", true), Led());
        Assert.Equal("world", cut.Find("div").ClassName);
        Assert.Empty(cut.Find("div").Children);
    }

    [Fact]
    public void With_the_outline_chosen_it_leads_to_the_list()
    {
        _script.Stored[Skins.StorageKey] = "outline";

        Render<HomePage>();

        Assert.Equal(("list", true), Led());
    }

    [Fact]
    public void With_the_plane_chosen_it_leads_to_the_plane()
    {
        _script.Stored[Skins.StorageKey] = "plane";

        Render<HomePage>();

        Assert.Equal(("plane", true), Led());
    }

    [Fact]
    public void A_name_it_does_not_know_leads_to_the_plane()
    {
        _script.Stored[Skins.StorageKey] = "hologram";

        Render<HomePage>();

        Assert.Equal(("plane", true), Led());
    }

    [Fact]
    public void A_selection_in_the_address_is_carried_to_whichever_skin()
    {
        Navigation.NavigateTo("/?at=demo%2Ftask");
        Render<HomePage>();
        Assert.Equal(("plane?at=demo%2Ftask", true), Led());

        _script.Stored[Skins.StorageKey] = "outline";
        Navigation.NavigateTo("/?at=demo%2Ftask");
        Render<HomePage>();
        Assert.Equal(("list?at=demo%2Ftask", true), Led());
    }

    [Fact]
    public void Storage_that_is_refused_is_no_choice_and_it_leads_to_the_plane()
    {
        _script.Stored[Skins.StorageKey] = "outline";
        _script.StorageThrows = true;

        Render<HomePage>();

        Assert.Equal(("plane", true), Led());
    }

    [Fact]
    public void It_does_not_lead_anywhere_until_it_has_read_the_choice()
    {
        _script.StorageGate = new TaskCompletionSource();
        _script.Stored[Skins.StorageKey] = "outline";
        var entries = Navigation.History.Count;

        var cut = Render<HomePage>();

        Assert.Equal(entries, Navigation.History.Count);
        Assert.Empty(cut.Find("div").Children);

        _script.StorageGate.SetResult();

        cut.WaitForAssertion(() => Assert.Equal(("list", true), Led()));
        Assert.Equal(entries + 1, Navigation.History.Count);
    }

    [Fact]
    public void It_leads_only_once()
    {
        var cut = Render<HomePage>();
        var entries = Navigation.History.Count;

        cut.Render();
        cut.Render();

        Assert.Equal(entries, Navigation.History.Count);
    }
}

public class SkinsTests
{
    [Fact]
    public void A_skin_an_earlier_build_stored_is_still_found()
    {
        // A browser keeps the key and the name from one build to the next.
        Assert.Equal("salon.skin", Skins.StorageKey);
        Assert.Equal("outline", Skins.Find("outline").Name);
        Assert.Equal("plane", Skins.Find("plane").Name);
    }
}

public class TasksPageSkinTests : BunitContext
{
    [Fact]
    public void The_list_remembers_that_the_outline_is_the_skin_last_opened_once()
    {
        var script = new FakeScript();
        Services.AddSingleton<IJSRuntime>(script);
        var feed = new FakeFeed().With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);

        var cut = Render<TasksPage>();
        cut.Render();

        Assert.Equal(["outline"], script.Writes);
        Assert.Equal("outline", script.Stored[Skins.StorageKey]);
    }

    [Fact]
    public void Storage_that_is_refused_does_not_break_the_list()
    {
        Services.AddSingleton<IJSRuntime>(new FakeScript { StorageThrows = true });
        var feed = new FakeFeed().With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddWorld(feed);

        var cut = Render<TasksPage>();

        Assert.NotEmpty(cut.FindAll("h1"));
    }
}

public class TaskWorldFeedTests
{
    private readonly FakeFeed _feed = new FakeFeed { Repositories = [new("demo", @"C:\work\demo"), new("gone", @"C:\work\gone", Missing: true)] }.With(Samples.AtGate(), Samples.Running(), Samples.Approved());

    private static WorldView Expected(FakeFeed feed) => WorldView.Of(feed.Repositories.Select(r => new WorldRepository(r.Key, r.Missing)), feed.Tasks);

    [Fact]
    public void Its_world_is_the_mapping_of_the_repositories_and_tasks_the_feed_holds()
    {
        var world = new TaskWorldFeed(_feed).World;

        var expected = Expected(_feed);
        Assert.Equal(expected.Nodes, world.Nodes);
        Assert.Equal(expected.Links, world.Links);
        Assert.Contains(world.Nodes, n => n is { Kind: NodeKind.Repository, Id: "gone", State: NodeState.Failed });
        Assert.Equal(3, world.Nodes.Count(n => n.Kind == NodeKind.Task));
    }

    [Fact]
    public void The_same_snapshot_gives_the_same_world_and_a_new_one_gives_a_new_world()
    {
        var feed = new TaskWorldFeed(_feed);
        var first = feed.World;

        Assert.Same(first, feed.World);

        _feed.Publish(Samples.AtGate());

        var second = feed.World;
        Assert.NotSame(first, second);
        Assert.Same(second, feed.World);
        Assert.Equal(Expected(_feed).Nodes, second.Nodes);
        Assert.Single(second.Nodes, n => n.Kind == NodeKind.Task);
    }

    [Fact]
    public void A_new_list_of_repositories_gives_a_new_world()
    {
        var feed = new TaskWorldFeed(_feed);
        var first = feed.World;

        _feed.Repositories = [new("demo", @"C:\work\demo")];

        Assert.NotSame(first, feed.World);
        Assert.DoesNotContain(feed.World.Nodes, n => n.Id == "gone");
    }

    [Fact]
    public void A_change_in_the_task_feed_is_forwarded_until_the_listener_goes()
    {
        var feed = new TaskWorldFeed(_feed);
        var heard = 0;
        void Heard() => heard++;

        feed.Changed += Heard;
        Assert.Equal(1, _feed.Listeners);
        _feed.Publish(Samples.AtGate());
        Assert.Equal(1, heard);

        feed.Changed -= Heard;
        Assert.Equal(0, _feed.Listeners);
        _feed.Publish();
        Assert.Equal(1, heard);
    }

    [Fact]
    public void It_has_no_notice_and_no_detail_to_give()
    {
        var feed = new TaskWorldFeed(_feed);
        var task = feed.World.Nodes.First(n => n.Kind == NodeKind.Task).Id;

        Assert.Null(feed.Notice);
        Assert.Null(feed.Desk("demo/@desk"));
        Assert.Null(feed.Board("demo/@board/x"));
        Assert.Null(feed.Conversation(task));
    }
}

public class PlaneSelectionByPressTests : PlaneContext
{
    private IRenderedComponent<PlanePage> Page()
    {
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        return page;
    }

    [Fact]
    public void A_press_on_the_empty_plane_has_no_handler_and_a_mark_still_selects()
    {
        Open("three-repositories");
        var page = Page();
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Live);
        Marks(page)[task.Id].Click();
        Assert.Equal(task.Id, Session.Selected);

        Assert.Throws<MissingEventHandlerException>(() => page.Find(".plane").Click());
        Assert.Throws<MissingEventHandlerException>(() => page.Find("svg.plane-svg").Click());

        Assert.Equal(task.Id, Session.Selected);
    }

    [Fact]
    public void Escape_in_the_plane_and_the_close_control_in_the_column_clear_the_selection()
    {
        Open("three-repositories");
        WithCommands();
        var page = Page();
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Live);

        Marks(page)[task.Id].Click();
        page.Find(".plane").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = "Escape" });
        Assert.Null(Session.Selected);

        Marks(page)[task.Id].Click();
        page.Find("aside.column button.close").Click();
        Assert.Null(Session.Selected);
    }
}

public class PlaneStylesheetTests
{
    private static readonly string Css = Read();

    // plane.js sets `far` on the plane when zoomed far out (PlaneViewTests); only these rules read it.
    [Fact]
    public void Zoomed_far_out_labels_are_hidden_and_the_centres_keep_theirs()
    {
        Assert.Matches(@"\.plane\.far \.mark \.label \{[^}]*display: none", Css);
        Assert.All(new[] { "desk", "repository", "owner" }, centre =>
            Assert.Matches($@"\.plane\.far \.mark\.{centre} \.label[^{{}}]*\{{[^}}]*display: block", Css));
    }

    [Fact]
    public void A_press_on_a_line_or_a_ring_goes_through_to_what_is_behind()
    {
        Assert.Matches(@"(?m)^\.spoke \{[^}]*pointer-events: none", Css);
        Assert.Matches(@"(?m)^\.mark \.held \{[^}]*pointer-events: none", Css);
    }

    private static readonly Regex Reduced = new(@"@media \(prefers-reduced-motion: reduce\) \{(?<body>.*?)\n\}", RegexOptions.Singleline);

    private static string PlanePart => Css[Css.IndexOf("/* The plane */", StringComparison.Ordinal)..];

    private static string Read()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Salon.slnx")))
        {
            dir = dir.Parent;
        }

        return File.ReadAllText(Path.Combine(dir.FullName, "src", "Salon.UI", "wwwroot", "salon.css"));
    }

    private static string ReducedPart(string part) => Reduced.Matches(part).Select(m => m.Groups["body"].Value).Aggregate("", (a, b) => a + b);

    private static List<string> Selectors(string css, string property) =>
        [.. Regex.Matches(css, @"(?<selectors>[^{}]+)\{[^{}]*\b" + property + @":[^{}]*\}")
            .SelectMany(m => m.Groups["selectors"].Value.Split(',').Select(s => s.Trim()))
            .Where(s => s.StartsWith('.'))];

    [Fact]
    public void With_reduced_motion_asked_for_nothing_in_the_plane_that_animates_still_does()
    {
        var part = PlanePart;
        var reduced = ReducedPart(part);
        var animated = Selectors(Reduced.Replace(part, ""), "animation");

        Assert.NotEmpty(animated);
        Assert.Contains(".mark .progress.turning", animated);
        Assert.All(animated, selector => Assert.Contains(selector, reduced));
        Assert.Matches(@"\{[^{}]*animation:\s*none", reduced);
    }

    // plane.js marks the plane `pointed` when it is used with a pointer, which is to leave no focus drawn.
    [Fact]
    public void The_focus_on_a_mark_is_drawn_only_on_a_plane_with_visible_focus_that_is_not_marked_pointed()
    {
        var focused = Regex.Matches(Css, @"(?<selectors>[^{}]+)\{(?<body>[^{}]*)\}")
            .Where(m => m.Groups["selectors"].Value.Contains(".mark.focused", StringComparison.Ordinal))
            .ToList();

        Assert.NotEmpty(focused);
        Assert.All(focused, m => Assert.All(m.Groups["selectors"].Value.Split(','), selector => Assert.Contains(".plane:focus-visible:not(.pointed) ", selector)));
    }

    // The plane writes a piece of a ring with its state as a class, and the colour is all that tells the states apart.
    [Fact]
    public void Each_state_of_a_ring_piece_has_a_colour_of_its_own()
    {
        var colours = new[] { "running", "awaiting", "passed", "failed", "escalated" }
            .Select(state => Regex.Match(PlanePart, @"\.mark \.held\." + state + @" \{[^}]*\bstroke: (?<colour>[^;]+);"))
            .ToList();

        Assert.All(colours, c => Assert.True(c.Success));
        Assert.Equal(colours.Count, colours.Select(c => c.Groups["colour"].Value).Distinct().Count());
    }

    [Fact]
    public void Everything_in_the_plane_that_has_a_transition_is_stilled_too()
    {
        var part = PlanePart;
        var reduced = ReducedPart(part);
        var moving = Selectors(Reduced.Replace(part, ""), "transition");

        Assert.NotEmpty(moving);
        Assert.All(moving, selector => Assert.Contains(selector, reduced));
    }
}
