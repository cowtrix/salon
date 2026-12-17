using System.Web;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class WorldFrameWidthTests
{
    private static readonly string Css = Sources.Wwwroot("salon.css");

    private static string Rule(string selector) =>
        System.Text.RegularExpressions.Regex.Match(Css, @"(?m)^" + System.Text.RegularExpressions.Regex.Escape(selector) + @" \{(?<body>[^}]*)\}").Groups["body"].Value;

    // The widen button does no more than add `wide` to .world: the width is the stylesheet's.
    [Fact]
    public void The_column_is_wider_when_widened()
    {
        var column = Rule(".column");
        var wide = Rule(".world.wide .column");

        double Number(string text, string pattern) => double.Parse(System.Text.RegularExpressions.Regex.Match(text, pattern).Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        var (narrowMax, narrowShare) = (Number(column, @"clamp\([\d.]+rem, [\d.]+vw, ([\d.]+)rem\)"), Number(column, @"clamp\([\d.]+rem, ([\d.]+)vw"));
        var (wideMax, wideShare) = (Number(wide, @"min\(([\d.]+)rem"), Number(wide, @"min\([\d.]+rem, ([\d.]+)vw"));
        Assert.True(wideMax > narrowMax && wideShare > narrowShare, $"{wideShare}vw to {wideMax}rem against {narrowShare}vw to {narrowMax}rem");
    }
}

public class WorldFrameTests : PlaneContext
{
    private BunitNavigationManager Navigation => (BunitNavigationManager)Services.GetRequiredService<NavigationManager>();

    private static string? At(string uri) => HttpUtility.ParseQueryString(new Uri(uri).Query)["at"];

    private static IReadOnlyList<string?> SwitchHrefs(IRenderedComponent<IComponent> cut) => cut.FindAll("nav.skins a").Select(a => a.GetAttribute("href")).ToList();

    [Fact]
    public void Every_skins_page_remembers_its_own_skin_once()
    {
        Open("three-repositories");

        var plane = RenderPage();
        plane.Render();
        Assert.Equal(["plane"], Script.Writes);

        RenderList().Render();
        Assert.Equal(["plane", "outline"], Script.Writes);

        RenderRepository("atlas");
        Assert.Equal(["plane", "outline", "outline"], Script.Writes);
    }

    [Fact]
    public void The_switch_has_a_link_for_each_skin_and_marks_the_one_shown()
    {
        Open("three-repositories");

        var plane = RenderPage();
        var list = RenderList();

        Assert.Equal(Skins.All.Select(s => s.Label), plane.FindAll("nav.skins a").Select(a => a.TextContent));
        Assert.Equal("Plane", plane.Find("nav.skins details > summary").TextContent);
        Assert.Equal("List", list.Find("nav.skins details > summary").TextContent);
        Assert.Equal([true, false], plane.FindAll("nav.skins a").Select(a => a.ClassList.Contains("active")));
        Assert.Equal(["page", null], plane.FindAll("nav.skins a").Select(a => a.GetAttribute("aria-current")));
        Assert.Equal([false, true], list.FindAll("nav.skins a").Select(a => a.ClassList.Contains("active")));
        Assert.Equal([null, "page"], list.FindAll("nav.skins a").Select(a => a.GetAttribute("aria-current")));
        Assert.Equal(["plane", "list"], SwitchHrefs(list));
    }

    [Fact]
    public async Task The_switch_carries_what_is_selected_to_the_other_skin()
    {
        Open("three-repositories");
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        var list = RenderList();
        var plane = RenderPage();

        await list.InvokeAsync(() => Session.Select(task.Id));

        var expected = new[] { $"plane?at={Uri.EscapeDataString(task.Id)}", $"list?at={Uri.EscapeDataString(task.Id)}" };
        list.WaitForAssertion(() => Assert.Equal(expected, SwitchHrefs(list)));
        plane.WaitForAssertion(() => Assert.Equal(expected, SwitchHrefs(plane)));

        await list.InvokeAsync(() => Session.Clear());
        list.WaitForAssertion(() => Assert.Equal(["plane", "list"], SwitchHrefs(list)));
    }

    [Fact]
    public async Task A_parent_that_renders_again_with_the_address_it_had_does_not_undo_a_selection_made_since()
    {
        Open("three-repositories");
        var tasks = World.World.Nodes.Where(n => n.Kind == NodeKind.Task).Select(n => n.Id).Take(3).ToList();
        RenderFragment nothing = _ => { };
        Action<ComponentParameterCollectionBuilder<WorldFrame>> Params(string at) =>
            p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, nothing).Add(x => x.At, at);
        var frame = Render<WorldFrame>(Params(tasks[0]));
        Assert.Equal(tasks[0], Session.Selected);

        await frame.InvokeAsync(() => Session.Select(tasks[1]));
        frame.WaitForAssertion(() => Assert.Equal(tasks[1], At(Navigation.Uri)));

        frame.Render(Params(tasks[0]));
        Assert.Equal(tasks[1], Session.Selected);

        frame.Render(Params(tasks[2]));
        Assert.Equal(tasks[2], Session.Selected);
    }

    [Fact]
    public async Task A_link_back_to_the_address_the_page_opened_on_is_followed_once_the_address_has_caught_up()
    {
        Open("three-repositories");
        var tasks = World.World.Nodes.Where(n => n.Kind == NodeKind.Task).Select(n => n.Id).Take(2).ToList();
        RenderFragment nothing = _ => { };
        Action<ComponentParameterCollectionBuilder<WorldFrame>> Params(string at) =>
            p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, nothing).Add(x => x.At, at);
        var frame = Render<WorldFrame>(Params(tasks[0]));

        await frame.InvokeAsync(() => Session.Select(tasks[1]));
        frame.WaitForAssertion(() => Assert.Equal(tasks[1], At(Navigation.Uri)));
        frame.Render(Params(tasks[1]));
        // Being given the address it already holds changes nothing.
        Assert.Equal(tasks[1], Session.Selected);

        frame.Render(Params(tasks[0]));

        Assert.Equal(tasks[0], Session.Selected);
    }

    [Fact]
    public void An_address_with_a_node_opens_every_page_with_it_selected()
    {
        Open("three-repositories");
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        var at = $"?at={Uri.EscapeDataString(task.Id)}";

        Navigation.NavigateTo($"/plane{at}");
        var plane = RenderPage();
        plane.WaitForState(() => plane.FindAll(".mark").Count > 0);
        Assert.Equal(task.Id, Session.Selected);
        Assert.Equal(task.Id, plane.Find(".bound").GetAttribute("data-of"));
        Assert.Equal(Format.Title(task), plane.Find("aside.column h2").TextContent);

        Session.Clear();
        Navigation.NavigateTo($"/list{at}");
        var list = RenderList();
        Assert.Equal(task.Id, Session.Selected);
        Assert.Contains("selected", list.Find($"[id='row:{task.Id}']").ClassList);
        Assert.Equal(Format.Title(task), list.Find("aside.column h2").TextContent);

        Session.Clear();
        Navigation.NavigateTo($"/r/demo{at}");
        var repository = RenderRepository("demo");
        Assert.Equal(task.Id, Session.Selected);
        Assert.Contains("selected", repository.Find($"[id='row:{task.Id}']").ClassList);
        Assert.Equal(Format.Title(task), repository.Find("aside.column h2").TextContent);
    }

    [Fact]
    public void An_address_naming_a_link_opens_the_page_with_the_link_selected()
    {
        Open("review-loop");
        var link = World.World.Links.First(l => l.Kind == LinkKind.SendsBack);
        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(link.Id)}");

        var list = RenderList();

        Assert.Equal(link.Id, Session.Selected);
        Assert.Equal("Link", list.Find("aside.column .column-head .kind").TextContent);
    }

    [Fact]
    public void An_address_naming_nothing_selects_nothing_on_any_page()
    {
        Open("three-repositories");

        Navigation.NavigateTo("/list?at=no%2Fsuch%2Fthing");
        var list = RenderList();

        Assert.Null(Session.Selected);
        Assert.Empty(list.FindAll(".row.selected"));
    }

    [Fact]
    public void Selecting_writes_the_selection_into_the_address_in_place_of_the_entry_and_escape_takes_it_out()
    {
        Open("three-repositories");
        var list = RenderList();
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);

        list.Find($"[id='row:{task.Id}']").Click();

        list.WaitForAssertion(() => Assert.Equal(task.Id, At(Navigation.Uri)));
        Assert.True(Navigation.History.First().Options.ReplaceHistoryEntry);

        list.Find(".outline").KeyDown(new KeyboardEventArgs { Key = "Escape" });

        list.WaitForAssertion(() => Assert.Null(At(Navigation.Uri)));
        Assert.Null(Session.Selected);
        Assert.True(Navigation.History.First().Options.ReplaceHistoryEntry);
    }

    [Fact]
    public void Escape_typed_in_the_bars_box_does_not_clear_the_selection()
    {
        Open("swarm");
        WithCommands();
        var list = RenderList();
        list.Find("[id='row:demo/@desk']").Click();
        Assert.Equal("demo/@desk", Session.Selected);

        var bar = Render<Salon.UI.Layout.CommandBar>();
        var box = bar.Find("textarea.bar-input");
        Assert.Null(box.Closest(".outline, .plane"));
        Assert.Empty(list.FindAll("aside.column textarea"));
        foreach (var key in new[] { "Escape", " ", "ArrowRight" })
        {
            Record.Exception(() => box.KeyDown(new KeyboardEventArgs { Key = key }));
        }

        Assert.Equal("demo/@desk", Session.Selected);
        Assert.Contains("selected", list.Find("[id='row:demo/@desk']").ClassList);
        Assert.NotNull(bar.Find("textarea.bar-input"));
    }

    [Fact]
    public void A_page_about_one_repository_makes_it_the_current_one()
    {
        Open("three-repositories");

        var page = RenderRepository("atlas");

        Assert.Equal("atlas", Session.Repository);
        Assert.Equal(World.World.Find("atlas/@desk")!.Address, page.Find("aside.column code.address").TextContent);
    }

    [Fact]
    public async Task A_page_listens_to_the_world_once_whichever_skin_it_is_and_stops_when_it_goes()
    {
        CountingFeed? counting = null;
        Open("three-repositories", world => counting = new CountingFeed(world));
        var list = RenderList();
        Assert.Equal(1, counting!.Listeners);
        list.Render();
        World.Advance(MockWorld.Start);
        Assert.Equal(1, counting.Listeners);
        RenderRepository("demo");
        Assert.Equal(2, counting.Listeners);

        await DisposeComponentsAsync();

        Assert.Equal(0, counting.Listeners);
    }

    [Fact]
    public async Task A_change_in_the_world_shows_on_every_skin_without_a_reload()
    {
        Open("thirty-live");
        var list = RenderList();
        var before = list.FindAll(".row.is-task").Count;

        await World.StartAsync("demo", "One more", "direct", null);

        list.WaitForAssertion(() => Assert.Equal(before + 1, list.FindAll(".row.is-task").Count));
    }

    [Fact]
    public void A_made_up_world_says_so_on_every_skins_page_and_a_real_one_does_not()
    {
        Open("swarm");

        Assert.Equal(World.Notice, RenderList().Find(".world-notice").TextContent);
        Assert.Equal(World.Notice, RenderRepository("demo").Find(".world-notice").TextContent);
        Assert.Equal(World.Notice, RenderPage().Find(".world-notice").TextContent);
    }

    [Fact]
    public void The_real_world_gives_no_notice_on_the_list()
    {
        var feed = new FakeFeed().With(Samples.AtGate());
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddSingleton<IWorldFeed>(new TaskWorldFeed(feed));

        var list = RenderList();

        Assert.Empty(list.FindAll(".world-notice"));
        Assert.Single(list.FindAll(".outline"));
    }

    [Fact]
    public void A_fresh_session_is_shown_the_world_before_the_address_selects_in_it_on_the_plane()
    {
        Open("three-repositories", show: false);
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        Assert.Empty(Session.World.Nodes);
        Navigation.NavigateTo($"/plane?at={Uri.EscapeDataString(task.Id)}");

        var plane = RenderPage();

        Assert.Equal(task.Id, Session.Selected);
        Assert.Equal(Format.Title(task), plane.Find("aside.column h2").TextContent);
    }

    [Fact]
    public void A_fresh_session_is_shown_the_world_before_the_address_selects_in_it_on_the_list()
    {
        Open("three-repositories", show: false);
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        Assert.Empty(Session.World.Nodes);
        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(task.Id)}");

        var list = RenderList();

        Assert.Equal(task.Id, Session.Selected);
        Assert.Contains("selected", list.Find($"[id='row:{task.Id}']").ClassList);
    }

    [Fact]
    public void A_fresh_session_is_shown_the_world_before_the_address_selects_in_it_on_a_repositorys_page()
    {
        Open("three-repositories", show: false);
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live && n.Repository == "atlas");
        Navigation.NavigateTo($"/r/atlas?at={Uri.EscapeDataString(task.Id)}");

        var page = RenderRepository("atlas");

        Assert.Equal(task.Id, Session.Selected);
        Assert.Contains("selected", page.Find($"[id='row:{task.Id}']").ClassList);
    }

    private string? LastAt => At(Navigation.Uri);

    [Fact]
    public async Task On_a_narrow_window_each_selection_adds_an_entry_and_a_change_in_the_world_does_not()
    {
        var frame = Frame(null);
        await frame.InvokeAsync(() => frame.Instance.Narrowed(true));
        var repository = World.World.Nodes.First(n => n.Kind == NodeKind.Repository);
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);

        await frame.InvokeAsync(() => Session.Select(repository.Id));
        await frame.InvokeAsync(() => Session.Select(task.Id));

        frame.WaitForAssertion(() => Assert.Equal(task.Id, LastAt));
        Assert.Equal([false, false], Navigation.History.Take(2).Select(e => e.Options.ReplaceHistoryEntry));
    }

    /// <summary>A feed whose world the test replaces, as the host does when the work goes on.</summary>
    private sealed class ChangingFeed(MockWorld inner) : IWorldFeed
    {
        private WorldView? _world;

        public WorldView World => _world ?? inner.World;

        public string? Notice => inner.Notice;

        public DeskDetail? Desk(string nodeId) => inner.Desk(nodeId);

        public BoardDetail? Board(string nodeId) => inner.Board(nodeId);

        public Conversation? Conversation(string id) => inner.Conversation(id);

        public event Action? Changed;

        public void Replace(WorldView world)
        {
            _world = world;
            Changed?.Invoke();
        }
    }

    [Fact]
    public async Task A_selection_the_world_takes_away_while_detail_is_open_rewrites_the_entry_and_back_still_goes_back()
    {
        ChangingFeed? feed = null;
        Open("three-repositories", world => feed = new ChangingFeed(world));
        var frame = Render<World.WorldFrame>(p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, (RenderFragment)(_ => { })).Add(x => x.At, null));
        await frame.InvokeAsync(() => frame.Instance.Narrowed(true));
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live && n.Parent is not null);
        await frame.InvokeAsync(() => Session.Select(task.Parent!));
        await frame.InvokeAsync(() => Session.Select(task.Id));
        frame.WaitForAssertion(() => Assert.Equal(task.Id, LastAt));
        var entries = Navigation.History.Count;

        bool Beneath(WorldNode node)
        {
            for (var at = node; at is not null; at = at.Parent is { } parent ? World.World.Find(parent) : null)
            {
                if (at.Id == task.Id)
                {
                    return true;
                }
            }

            return false;
        }

        await frame.InvokeAsync(() => feed!.Replace(new WorldView(World.World.Nodes.Where(n => !Beneath(n)), World.World.Links.Where(l => l.From != task.Id && l.To != task.Id))));

        frame.WaitForAssertion(() => Assert.Equal(task.Parent, LastAt));
        Assert.Equal(task.Parent, Session.Selected);
        // The browser's history holds as many entries as before: the new address took the place of the old.
        Assert.Equal(entries, Navigation.History.Count);
        Assert.True(Navigation.History.First().Options.ReplaceHistoryEntry);
        Assert.Equal("salon-detail", Navigation.HistoryEntryState);

        frame.Find("aside.column > .back").Click();

        frame.WaitForAssertion(() => Assert.Single(Script.Of("back")));
        Assert.Equal(task.Parent, Session.Selected);
    }

    [Fact]
    public async Task A_decision_made_in_full_width_detail_is_sent_once_and_stays_pending_when_the_person_goes_back()
    {
        Open("three-repositories");
        var commands = new FakeCommands();
        WithCommands(commands);
        var frame = Render<World.WorldFrame>(p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, (RenderFragment)(_ => { })).Add(x => x.At, null));
        await frame.InvokeAsync(() => frame.Instance.Narrowed(true));
        var gate = FirstOf(World.World, NodeKind.Gate, n => n.State == NodeState.AwaitingHuman);
        await frame.InvokeAsync(() => Session.Select(gate.Repository!));
        await frame.InvokeAsync(() => Session.Select(gate.Id));
        frame.WaitForAssertion(() => Assert.Equal(gate.Id, LastAt));
        IEnumerable<AngleSharp.Dom.IElement> Buttons() => frame.FindAll("aside.column .toolbar button");

        Buttons().Single(b => b.TextContent == "Approve").Click();
        frame.WaitForAssertion(() => Assert.DoesNotContain(Buttons(), b => b.TextContent == "Approve"));
        frame.Find("aside.column > .back").Click();

        frame.WaitForAssertion(() => Assert.Single(Script.Of("back")));
        Assert.Equal([(gate.Repository!, gate.TaskId!, true, "")], commands.Decided);
        Assert.Equal(gate.Id, Session.Selected);
        Assert.DoesNotContain(Buttons(), b => b.TextContent == "Approve");
    }

    [Fact]
    public async Task Back_from_a_selection_that_was_linked_straight_to_shows_the_skin_without_leaving_the_page()
    {
        Open("three-repositories");
        var id = FirstOf(World.World, NodeKind.Task, n => n.Live).Id;
        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(id)}");
        var frame = Render<World.WorldFrame>(p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, (RenderFragment)(_ => { })).Add(x => x.At, id));
        await frame.InvokeAsync(() => frame.Instance.Narrowed(true));

        frame.Find("aside.column > .back").Click();

        frame.WaitForAssertion(() => Assert.Null(LastAt));
        Assert.Null(Session.Selected);
        Assert.True(Navigation.History.First().Options.ReplaceHistoryEntry);
        Assert.Empty(frame.FindAll("aside.column > .back"));
        Assert.Empty(Script.Of("back"));
    }

    [Fact]
    public async Task Back_after_a_selection_made_on_a_narrow_window_goes_back_in_the_browsers_history()
    {
        var frame = Frame(null);
        await frame.InvokeAsync(() => frame.Instance.Narrowed(true));
        await frame.InvokeAsync(() => Session.Select(FirstOf(World.World, NodeKind.Task, n => n.Live).Id));

        frame.Find("aside.column > .back").Click();

        frame.WaitForAssertion(() => Assert.Single(Script.Of("back")));
    }

    private IRenderedComponent<World.WorldFrame> Frame(string? at)
    {
        Open("three-repositories");
        return Render<World.WorldFrame>(p => p.Add(x => x.Skin, "outline").Add(x => x.ChildContent, (RenderFragment)(_ => { })).Add(x => x.At, at));
    }

    [Fact]
    public void A_frame_given_another_selection_by_its_address_follows_it_and_writes_at_most_one_replacing_entry_each_time()
    {
        var tasks = Scenes.Load("three-repositories")!.World.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true }).Take(2).ToList();
        var frame = Frame(tasks[0].Id);
        Assert.Equal(tasks[0].Id, Session.Selected);
        var entries = Navigation.History.Count;

        void Follows(string? at)
        {
            var before = Navigation.History.Count;
            frame.Render(p => p.Add(x => x.At, at));

            Assert.Equal(at, Session.Selected);
            Assert.InRange(Navigation.History.Count - before, 0, 1);
            Assert.All(Navigation.History.Take(Navigation.History.Count - before), entry => Assert.True(entry.Options.ReplaceHistoryEntry));
            var settled = Navigation.History.Count;
            frame.Render(p => p.Add(x => x.At, at));
            Assert.Equal(settled, Navigation.History.Count);
            Assert.Equal(at, Session.Selected);
        }

        Follows(tasks[1].Id);
        Follows(null);
        Follows(tasks[0].Id);
        Assert.InRange(Navigation.History.Count - entries, 0, 3);
    }

    [Fact]
    public void A_list_page_followed_to_the_same_page_with_another_at_selects_it()
    {
        Open("three-repositories");
        var tasks = World.World.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true }).Take(2).ToList();
        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(tasks[0].Id)}");
        var list = RenderList();
        Assert.Equal(tasks[0].Id, Session.Selected);

        Navigation.NavigateTo($"/list?at={Uri.EscapeDataString(tasks[1].Id)}");

        list.WaitForAssertion(() => Assert.Equal(tasks[1].Id, Session.Selected));
        Navigation.NavigateTo("/list");
        list.WaitForAssertion(() => Assert.Null(Session.Selected));
    }
}
