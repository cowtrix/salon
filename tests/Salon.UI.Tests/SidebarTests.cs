using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Sections;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Components;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

public class SidebarTests : BunitContext
{
    private const string Other = "other";
    private const string OtherPath = @"D:\code\other";

    private readonly FakeFeed _feed = new() { Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, OtherPath)] };

    public SidebarTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton<IFeedback>(Scenes.Load("feedback")!);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private static TaskView In(string repository, TaskView task) => task with { Repository = repository };

    private static AngleSharp.Dom.IElement Everything(IRenderedComponent<Sidebar> side) => side.Find(".side-nav > a.side-link");

    private static IReadOnlyList<AngleSharp.Dom.IElement> Links(IRenderedComponent<Sidebar> side) => side.FindAll(".side-list a.side-link");

    /// <summary>The count beside each repository, empty where there is none.</summary>
    private static string[] Counts(IRenderedComponent<Sidebar> side) => [.. Links(side).Select(l => l.QuerySelector(".count")?.TextContent ?? "")];

    [Fact]
    public void It_has_one_entry_for_everything_and_one_for_each_repository_in_the_order_of_the_list()
    {
        var side = Render<Sidebar>();

        Assert.Equal(["", "usage", "friction", "feedback"], side.FindAll(".side-nav > a.side-link").Select(a => a.GetAttribute("href")));
        Assert.Equal(["r/demo", "r/other"], Links(side).Select(l => l.GetAttribute("href")));
        Assert.Equal(["demo", "other"], Links(side).Select(l => l.QuerySelector(".name")!.TextContent));
        Assert.Equal([FakeFeed.DemoPath, OtherPath], Links(side).Select(l => l.GetAttribute("data-tip")));
        Assert.All(Links(side), l => Assert.NotNull(l.QuerySelector(".repo-icon")));
        // A screen reader names the landmark by its aria-label.
        Assert.NotEmpty(side.Find("aside.side").GetAttribute("aria-label") ?? "");
    }

    // The focus goes back to the header's button as the drawer closes, and a browser drops it from a button the page draws anew.
    [Fact]
    public async Task The_Menu_button_stays_the_same_button_when_what_waits_changes()
    {
        var page = Render(builder =>
        {
            builder.OpenComponent<SectionOutlet>(0);
            builder.AddAttribute(1, nameof(SectionOutlet.SectionName), "menu");
            builder.CloseComponent();
            builder.OpenComponent<Sidebar>(2);
            builder.CloseComponent();
        });
        // The icon is inside the button, so it lasts as long as the button's element does.
        Icon Drawn() => page.FindComponents<Icon>().Single(i => i.Instance.Name == "menu").Instance;
        var before = Drawn();

        await page.InvokeAsync(() => _feed.Publish(Samples.AtGate()));

        page.WaitForAssertion(() => Assert.Equal("Menu, 1 waiting on you", page.Find("[data-drawer-open]").GetAttribute("aria-label")));
        Assert.Same(before, Drawn());
    }

    [Fact]
    public void A_count_is_shown_only_where_tasks_wait_on_you()
    {
        _feed.With(Samples.AtGate(), Samples.Escalated(), Samples.OverBudget(), Samples.Running(), Samples.Approved(), Samples.Rejected(), In(Other, Samples.Running()), In(Other, Samples.Approved()));

        var side = Render<Sidebar>();

        Assert.Equal(["3", ""], Counts(side));
        Assert.Equal("3", Everything(side).QuerySelector(".count")!.TextContent);
    }

    [Fact]
    public void With_nothing_waiting_on_you_there_is_no_count_at_all()
    {
        _feed.With(Samples.Running(), In(Other, Samples.Approved()));

        var side = Render<Sidebar>();

        Assert.Empty(side.FindAll(".count"));
    }

    [Fact]
    public void Everything_counts_what_waits_in_every_repository()
    {
        _feed.With(Samples.AtGate(), In(Other, Samples.AtGate()), In(Other, Samples.Escalated()));

        var side = Render<Sidebar>();

        Assert.Equal(["1", "2"], Counts(side));
        Assert.Equal("3", Everything(side).QuerySelector(".count")!.TextContent);
    }

    [Fact]
    public void A_missing_repository_says_so_in_place_of_a_count()
    {
        _feed.Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath), new(Other, OtherPath, Missing: true)];
        _feed.With(In(Other, Samples.AtGate()));

        var side = Render<Sidebar>();

        Assert.Equal([false, true], Links(side).Select(l => l.QuerySelector(".problem") is not null));
        Assert.Equal(["", ""], Counts(side));
    }

    [Fact]
    public async Task It_follows_the_feed_and_a_disposed_one_stops_listening()
    {
        var side = Render<Sidebar>();
        Assert.Equal(1, _feed.Listeners);

        _feed.Repositories = [new(Other, OtherPath), new("third", @"D:\code\third")];
        _feed.Publish(In("third", Samples.AtGate()));

        side.WaitForAssertion(() => Assert.Equal(["r/other", "r/third"], Links(side).Select(l => l.GetAttribute("href"))));
        Assert.Equal(["", "1"], Counts(side));

        await DisposeComponentsAsync();
        Assert.Equal(0, _feed.Listeners);
    }

    [Fact]
    public void It_folds_to_a_strip_of_icons_and_opens_again()
    {
        Services.AddSingleton<ITaskCommands>(new FakeCommands());
        Services.AddSingleton<IFolders>(new FakeFolders());
        _feed.With(Samples.AtGate());
        var side = Render<Sidebar>();
        Assert.False(side.Find("aside.side").ClassList.Contains("collapsed"));
        // A screen reader reads aria-expanded.
        Assert.Equal("true", side.Find(".side-toggle").GetAttribute("aria-expanded"));
        Assert.Equal("+ Add repository", side.Find("button.side-add").TextContent);

        side.Find(".side-toggle").Click();

        Assert.True(side.Find("aside.side").ClassList.Contains("collapsed"));
        Assert.Equal("false", side.Find(".side-toggle").GetAttribute("aria-expanded"));
        Assert.Equal(["demo", "other"], Links(side).Select(l => l.GetAttribute("data-tip")));
        Assert.Equal(["r/demo", "r/other"], Links(side).Select(l => l.GetAttribute("href")));
        Assert.Equal(2, side.FindAll(".side-list .repo-icon").Count);
        Assert.Equal(["1", ""], Counts(side));

        side.Find(".side-toggle").Click();

        Assert.False(side.Find("aside.side").ClassList.Contains("collapsed"));
        Assert.Equal("+ Add repository", side.Find("button.side-add").TextContent);
        Assert.Equal([FakeFeed.DemoPath, OtherPath], Links(side).Select(l => l.GetAttribute("data-tip")));
    }

    [Fact]
    public void A_separator_parts_the_views_from_the_repositories_open_and_collapsed()
    {
        var side = Render<Sidebar>();
        // The markup says nothing of what the stylesheet hides.
        var hidden = System.Text.RegularExpressions.Regex.Matches(Sources.Wwwroot("salon.css"), @"(?m)^\s*(\.side\.collapsed [^{]*)\{[^}]*display: none")
            .Select(m => m.Groups[1].Value.Trim()).ToList();
        Assert.NotEmpty(hidden);

        void Parted()
        {
            var separator = side.Find(".side-nav > a[href=feedback] + hr");
            Assert.Single(side.FindAll(".side-nav > hr ~ .side-list"));
            Assert.All(hidden, selector => Assert.False(separator.Matches(selector), selector));
        }

        Parted();
        side.Find(".side-toggle").Click();
        Parted();
    }

    [Theory]
    [InlineData("", new[] { false, false, false, false, false, false })]
    [InlineData("plane", new[] { true, false, false, false, false, false })]
    [InlineData("plane?at=demo", new[] { true, false, false, false, false, false })]
    [InlineData("list", new[] { true, false, false, false, false, false })]
    [InlineData("r/demo", new[] { false, false, false, false, true, false })]
    [InlineData("r/other/tasks/20261125-0900-reviewed", new[] { false, false, false, false, false, true })]
    [InlineData("r/demonstration", new[] { false, false, false, false, false, false })]
    [InlineData("usage", new[] { false, true, false, false, false, false })]
    [InlineData("friction", new[] { false, false, true, false, false, false })]
    [InlineData("feedback", new[] { false, false, false, true, false, false })]
    public void The_link_to_the_place_being_shown_is_marked(string address, bool[] marked)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        var side = Render<Sidebar>();

        Assert.Equal(marked, side.FindAll("a.side-link").Select(l => l.ClassList.Contains("active")));
    }

    [Theory]
    [InlineData("plane", "plane")]
    [InlineData("plane?at=demo", "plane")]
    [InlineData("list", "list")]
    [InlineData("r/demo", "")]
    public void Everything_leads_to_the_skin_being_shown_and_is_current_on_either(string address, string href)
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);

        var side = Render<Sidebar>();

        Assert.Equal(href, Everything(side).GetAttribute("href"));
        Assert.Equal(href != "" ? "page" : null, Everything(side).GetAttribute("aria-current"));
    }

    [Fact]
    public void The_mark_follows_the_address()
    {
        Services.GetRequiredService<NavigationManager>().NavigateTo("plane");
        var side = Render<Sidebar>();
        Assert.True(Everything(side).ClassList.Contains("active"));

        Services.GetRequiredService<NavigationManager>().NavigateTo("r/other");

        side.WaitForAssertion(() => Assert.Equal([false, false, false, false, false, true], side.FindAll("a.side-link").Select(l => l.ClassList.Contains("active"))));
    }

    private WorldSession Session()
    {
        var session = new WorldSession();
        session.Show(WorldView.Of([new WorldRepository(FakeFeed.Demo), new WorldRepository(Other)], []));
        Services.AddSingleton(session);
        return session;
    }

    [Fact]
    public void On_the_plane_choosing_a_repository_asks_the_session_to_go_there_and_goes_nowhere_else()
    {
        var session = Session();
        var wanted = new List<string>();
        session.Wanted += wanted.Add;
        var navigation = Services.GetRequiredService<NavigationManager>();
        navigation.NavigateTo("plane");
        var uri = navigation.Uri;
        var side = Render<Sidebar>();

        Links(side)[1].Click();

        Assert.Equal([Other], wanted);
        Assert.Equal(Other, session.Repository);
        Assert.Equal(uri, navigation.Uri);
        Assert.Contains("preventdefault", Links(side)[1].OuterHtml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void On_the_plane_with_something_selected_in_the_address_it_is_still_the_plane()
    {
        var session = Session();
        var wanted = new List<string>();
        session.Wanted += wanted.Add;
        Services.GetRequiredService<NavigationManager>().NavigateTo("plane?at=other");
        var side = Render<Sidebar>();

        Links(side)[0].Click();

        Assert.Equal([FakeFeed.Demo], wanted);
    }

    [Theory]
    [InlineData("list")]
    public void Off_the_plane_choosing_a_repository_is_a_link_and_the_session_is_not_asked_to_go(string address)
    {
        var session = Session();
        var wanted = new List<string>();
        session.Wanted += wanted.Add;
        Services.GetRequiredService<NavigationManager>().NavigateTo(address);
        var side = Render<Sidebar>();

        Links(side)[1].Click();

        Assert.Empty(wanted);
        Assert.Equal("r/other", Links(side)[1].GetAttribute("href"));
        Assert.DoesNotContain("preventdefault", Links(side)[1].OuterHtml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_sidebar_with_no_session_still_serves_as_links()
    {
        var side = Render<Sidebar>();

        Links(side)[0].Click();

        Assert.Equal("r/demo", Links(side)[0].GetAttribute("href"));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void A_host_without_both_commands_and_folders_gets_no_way_to_add_a_repository(bool commands, bool folders)
    {
        if (commands)
        {
            Services.AddSingleton<ITaskCommands>(new FakeCommands());
        }

        if (folders)
        {
            Services.AddSingleton<IFolders>(new FakeFolders());
        }

        Assert.Empty(Render<Sidebar>().FindAll("button.side-add"));
    }

    [Fact]
    public void Add_repository_opens_the_folder_dialog()
    {
        var folders = new FakeFolders();
        Services.AddSingleton<ITaskCommands>(new FakeCommands());
        Services.AddSingleton<IFolders>(folders);
        var side = Render<Sidebar>();

        side.Find("button.side-add").Click();

        side.WaitForAssertion(() => Assert.Equal(FakeFolders.Home, side.Find("[role=dialog] input.path").GetAttribute("value")));
        Assert.Equal([null], folders.Asked);
    }
}

public class RepositoryBadgeTests : BunitContext
{
    private IRenderedComponent<RepositoryBadge> Badge(string key, string? icon = null) =>
        Render<RepositoryBadge>(parameters => parameters.Add(p => p.Repository, new RepositoryView(key, @"C:\work\" + key, Icon: icon)));

    [Theory]
    [InlineData("demo", "D")]
    [InlineData("-9-lives", "9")]
    [InlineData("_été", "É")]
    [InlineData("--", "?")]
    public void Without_a_picture_it_is_the_names_first_letter_or_digit(string key, string letter)
    {
        var badge = Badge(key).Find("span.repo-icon");

        Assert.Equal(letter, badge.TextContent);
        Assert.Equal("true", badge.GetAttribute("aria-hidden"));
    }

    [Fact]
    public void Its_colour_comes_from_the_name_and_is_the_same_each_time()
    {
        string Style(string key) => Badge(key).Find("span.repo-icon").GetAttribute("style")!;

        Assert.Equal(Style("demo"), Style("demo"));
        Assert.NotEqual(Style("demo"), Style("other"));
        Assert.Matches(@"^background: hsl\(\d{1,3} 42% 30%\)$", Style(new string('z', 400)));
    }

    [Fact]
    public void A_repository_with_its_own_picture_shows_that_and_no_letter()
    {
        const string icon = "data:image/svg+xml;base64,PHN2Zy8+";

        var badge = Badge("demo", icon);

        Assert.Equal(icon, badge.Find("img.repo-icon").GetAttribute("src"));
        Assert.Equal("", badge.Find("img.repo-icon").GetAttribute("alt"));
        Assert.Empty(badge.FindAll("span"));
    }
}

public class LayoutTests : BunitContext
{
    private readonly FakeFeed _feed = new();

    public LayoutTests()
    {
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton(new WorldSession());
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public async Task Every_page_has_the_name_of_the_program_the_bar_the_sidebar_and_its_own_content()
    {
        var layout = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "the page"))));

        Assert.Equal(("salon", ""), (layout.Find("header a.brand").TextContent, layout.Find("header a.brand").GetAttribute("href")));
        Assert.Single(layout.FindAll("header > div.bar-wrap > button.bar-fake"));
        Assert.Single(layout.FindAll("header > div.bar-wrap > div.bar-panel > form.bar > textarea.bar-input"));
        Assert.Empty(layout.FindAll(".frame form.bar"));
        Assert.Equal(["r/demo"], layout.FindAll(".frame > aside.side .side-list a").Select(a => a.GetAttribute("href")));
        Assert.Equal("the page", layout.Find(".frame > main").TextContent.Trim());
        Assert.Empty(layout.FindAll(".banner"));

        await DisposeComponentsAsync();
        Assert.Equal(0, _feed.Listeners);
    }
}

/// <summary>The counts when the host has a world: what waits is what the world says waits.</summary>
public class SidebarWorldTests : BunitContext
{
    public SidebarWorldTests() => JSInterop.Mode = JSRuntimeMode.Loose;

    private static MockWorld Load(string scene) => Scenes.Load(scene)!;

    private IRenderedComponent<Sidebar> Render(MockWorld world, bool withWorld = true)
    {
        Services.AddSingleton<ITaskFeed>(world);
        if (withWorld)
        {
            Services.AddSingleton<IWorldFeed>(world);
        }

        return Render<Sidebar>();
    }

    private static string[] Counts(IRenderedComponent<Sidebar> side) =>
        [.. side.FindAll(".side-list a.side-link").Select(l => l.QuerySelector(".count")?.TextContent ?? "")];

    private static string AllTasks(IRenderedComponent<Sidebar> side) => side.FindAll(".side-nav > a.side-link")[0].QuerySelector(".count")?.TextContent ?? "";

    [Fact]
    public void A_task_that_waits_only_on_a_widget_is_counted_and_without_a_world_it_is_not()
    {
        var with = Render(Load("questions"));

        Assert.Equal(["1"], Counts(with));
        Assert.Equal("1", AllTasks(with));
    }

    [Fact]
    public void Without_a_world_the_counts_are_of_the_tasks_alone()
    {
        var world = Load("questions");
        Assert.DoesNotContain(world.Tasks, Format.Waiting);

        var side = Render(world, withWorld: false);

        Assert.Equal([""], Counts(side));
        Assert.Equal("", AllTasks(side));
    }

    [Fact]
    public async Task A_desk_with_an_open_widget_is_counted_beside_the_task_and_stops_when_it_is_answered()
    {
        var world = Load("questions");
        var fork = world.Offer("demo/@desk", "Desk", "Which?", [new("a", "A", "to a", "free"), new("b", "B", "to b", "free")], null, "", "", proceedsMeanwhile: false);
        world.Show();

        var side = Render(world);

        Assert.Equal(["2"], Counts(side));
        Assert.Equal("2", AllTasks(side));

        Assert.True((await world.AnswerAsync("demo/@desk", fork, "a", null)).Done);

        side.WaitForAssertion(() => Assert.Equal(["1"], Counts(side)));
    }

    [Fact]
    public void With_a_world_a_task_at_a_gate_is_counted_as_it_is_without_one()
    {
        var world = Load("three-repositories");
        var with = Render(world);
        var withCounts = Counts(with);

        using var other = new BunitContext();
        other.JSInterop.Mode = JSRuntimeMode.Loose;
        other.Services.AddSingleton<ITaskFeed>(world);
        var without = Counts(other.Render<Sidebar>());

        Assert.Equal(without, withCounts);
        Assert.Contains("1", withCounts);
    }
}
