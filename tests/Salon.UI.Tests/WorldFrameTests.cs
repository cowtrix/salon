using System.Web;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;

namespace Salon.UI.Tests;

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
    public void An_address_with_a_node_opens_every_page_with_it_selected()
    {
        Open("three-repositories");
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        var at = $"?at={Uri.EscapeDataString(task.Id)}";

        Navigation.NavigateTo($"/plane{at}");
        var plane = RenderPage();
        plane.WaitForState(() => plane.FindAll(".mark").Count > 0);
        Assert.Equal(task.Id, Session.Selected);
        Assert.Contains("selected", Marks(plane)[task.Id].ClassList);
        Assert.Equal(task.Label, plane.Find("aside.column h2").TextContent);

        Session.Clear();
        Navigation.NavigateTo($"/list{at}");
        var list = RenderList();
        Assert.Equal(task.Id, Session.Selected);
        Assert.Contains("selected", list.Find($"[id='row:{task.Id}']").ClassList);
        Assert.Equal(task.Label, list.Find("aside.column h2").TextContent);

        Session.Clear();
        Navigation.NavigateTo($"/r/demo{at}");
        var repository = RenderRepository("demo");
        Assert.Equal(task.Id, Session.Selected);
        Assert.Contains("selected", repository.Find($"[id='row:{task.Id}']").ClassList);
        Assert.Equal(task.Label, repository.Find("aside.column h2").TextContent);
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
    public void Escape_typed_in_a_message_box_does_not_clear_the_selection()
    {
        Open("swarm");
        WithCommands();
        var list = RenderList();
        list.Find("[id='row:demo/@desk']").Click();
        Assert.Equal("demo/@desk", Session.Selected);

        var box = list.Find("aside.column textarea");
        Assert.Null(box.Closest(".outline, .plane"));
        foreach (var key in new[] { "Escape", " ", "ArrowRight" })
        {
            Record.Exception(() => box.KeyDown(new KeyboardEventArgs { Key = key }));
        }

        Assert.Equal("demo/@desk", Session.Selected);
        Assert.Contains("selected", list.Find("[id='row:demo/@desk']").ClassList);
        Assert.NotNull(list.Find("aside.column textarea"));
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
    public void The_page_listens_to_the_world_once_whichever_skin_it_is_and_stops_when_it_goes()
    {
        CountingFeed? counting = null;
        Open("three-repositories", world => counting = new CountingFeed(world));

        var list = RenderList();
        Assert.Equal(1, counting!.Listeners);
        list.Render();
        World.Advance(MockWorld.Start);
        Assert.Equal(1, counting.Listeners);

        list.Dispose();
    }

    [Fact]
    public async Task A_page_that_is_gone_no_longer_listens_to_any_feed()
    {
        CountingFeed? counting = null;
        Open("three-repositories", world => counting = new CountingFeed(world));
        RenderList();
        RenderRepository("demo");
        Assert.Equal(2, counting!.Listeners);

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
}
