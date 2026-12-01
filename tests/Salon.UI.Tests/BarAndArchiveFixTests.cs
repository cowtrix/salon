using System.Reflection;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Layout;
using Salon.UI.Pages;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class WheelOnlyStepOutTests : PlaneContext
{
    private const string Repo = "r";

    private static readonly string Task = Made.TaskId(Repo, "L01");

    private static readonly string Part = Task + "/p0";

    private static readonly string Desk = WorldView.DeskNodeId(Repo);

    private WorldView _world = null!;

    private IRenderedComponent<SkinPlane> Draw()
    {
        Open("quiet-task", show: false);
        _world = Made.World(new Shape(Repo, 3, 0, Parts: 2, Attempts: 1), new Shape("other", 2, 0));
        Session.Show(_world);
        return Render<SkinPlane>(p => p.Add(x => x.World, _world).Add(x => x.Session, Session));
    }

    private static Task Rest(IRenderedComponent<SkinPlane> cut, Box view, double zoom, bool byWheel) =>
        cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom, byWheel));

    private static Box Times(Box box, double factor) =>
        new(box.CentreX - (box.Width * factor / 2), box.CentreY - (box.Height * factor / 2), box.Width * factor, box.Height * factor);

    private Box Around(IRenderedComponent<SkinPlane> cut, string id) => cut.Instance.Layout.Reach(_world, id)!.Value;

    /// <summary>The task is selected, its scene drawn, and the view come to rest on the scene's bound.</summary>
    private async Task<(IRenderedComponent<SkinPlane> Cut, Box Out)> TaskAtItsFit()
    {
        var cut = Draw();
        Enter(cut, Task);
        var bound = cut.Instance.Layout.Bound!.Box;
        await Rest(cut, bound, 1, false);
        return (cut, Times(bound, 2.5));
    }

    [Fact]
    public async Task A_glide_to_a_part_from_outside_the_plane_changes_nothing_however_far_it_zooms_out()
    {
        var (cut, wide) = await TaskAtItsFit();

        await cut.InvokeAsync(() => Session.GoTo(Part));
        await Rest(cut, wide, 0.4, false);

        Assert.Equal(Task, Session.Selected);
        Assert.Equal(Task, Session.Scope);
    }

    [Fact]
    public async Task Going_to_another_repository_from_the_sidebar_leaves_the_scene_for_the_top_and_puts_the_view_on_that_repository()
    {
        var (cut, wide) = await TaskAtItsFit();
        var passages = Passage(cut).Number;

        await cut.InvokeAsync(() => Session.GoTo("other"));
        cut.Render(p => p.Add(x => x.World, _world));

        Assert.Null(Session.Selected);
        Assert.Equal("other", Session.Focus);
        Assert.Null(cut.Instance.Layout.Scope);
        cut.WaitForAssertion(() => Assert.Equal(passages + 1, Passage(cut).Number));
        AssertSame(cut.Instance.Layout.RegionOf("other")!.Box, Passage(cut).To);

        await Rest(cut, wide, 0.4, false);

        Assert.Null(Session.Selected);
        Assert.Equal("other", Session.Focus);
    }

    [Fact]
    public async Task A_glide_that_follows_the_focus_to_the_desk_changes_nothing()
    {
        var (cut, wide) = await TaskAtItsFit();
        for (var i = 0; i < 6 && Session.Focus != Desk; i++)
        {
            await cut.InvokeAsync(() => Session.Press("ArrowLeft"));
        }

        Assert.Equal(Desk, Session.Focus);

        await Rest(cut, wide, 0.4, false);

        Assert.Equal((Task, Desk), (Session.Selected, Session.Focus));
    }

    [Fact]
    public async Task The_same_settle_with_the_wheel_turned_leaves_the_scene_and_a_settle_not_by_wheel_after_it_does_nothing_more()
    {
        var (cut, wide) = await TaskAtItsFit();
        for (var i = 0; i < 6 && Session.Focus != Desk; i++)
        {
            await cut.InvokeAsync(() => Session.Press("ArrowLeft"));
        }

        await Rest(cut, wide, 0.4, true);
        cut.Render(p => p.Add(x => x.World, _world));

        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
        Assert.Null(cut.Instance.Layout.Scope);

        await Rest(cut, Times(wide, 2), 0.1, false);

        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
    }

    [Fact]
    public async Task A_part_selected_and_zoomed_out_until_its_tasks_bound_fits_twice_over_selects_nothing_and_leaves_the_tasks_scene()
    {
        var cut = Draw();
        var region = cut.Instance.Layout.RegionOf(Repo)!.Box;
        await Rest(cut, region, 1, false);
        Enter(cut, Part);
        Assert.True(Session.IsOpened(Task));
        Assert.Equal(Task, cut.Instance.Layout.Scope);
        var moves = Script.Of("moveTo").Count();

        await Rest(cut, Times(region, 2.5), 0.2, true);
        cut.Render(p => p.Add(x => x.World, _world));

        Assert.Null(Session.Selected);
        Assert.Equal(Task, Session.Focus);
        Assert.Null(cut.Instance.Layout.Scope);
        Assert.False(Session.IsOpened(Task));
        Assert.Equal(moves, Script.Of("moveTo").Count());
    }
}

public class PlaneScriptFixTests
{
    private static readonly string Script = Sources.Wwwroot("plane.js");

    [Fact]
    public void The_report_passes_whether_the_wheel_was_turned_and_forgets_it()
    {
        var report = Sources.Block(Script, "const report = () =>");

        var taken = report.IndexOf("const byWheel = state.byWheel;", StringComparison.Ordinal);
        var cleared = report.IndexOf("state.byWheel = false;", StringComparison.Ordinal);
        var told = report.IndexOf("'ViewSettled', view.x, view.y, view.width, view.height, view.zoom, byWheel, state.passage)", StringComparison.Ordinal);

        Assert.True(taken >= 0 && cleared > taken && told > cleared, report);
    }

    [Fact]
    public void The_wheel_sets_the_flag_and_a_glide_clears_the_flag_and_the_report_waiting_to_be_sent()
    {
        var wheel = Sources.Block(Script, "state.onWheel = (e) =>");
        var glide = Sources.Block(Script, "const glide = (cx, cy, zoom, free) =>");

        Assert.Contains("state.byWheel = true;", wheel);
        Assert.Contains("clearTimeout(state.settle);", glide);
        Assert.Contains("state.byWheel = false;", glide);
        Assert.True(glide.IndexOf("state.byWheel = false;", StringComparison.Ordinal) < glide.IndexOf("still.matches", StringComparison.Ordinal));
        Assert.True(glide.IndexOf("clearTimeout(state.settle);", StringComparison.Ordinal) < glide.IndexOf("still.matches", StringComparison.Ordinal));
        Assert.Contains("byWheel: false", Script);
    }

    [Fact]
    public void The_wheel_and_a_press_that_land_on_the_key_return_before_they_do_anything()
    {
        var wheel = Sources.Block(Script, "state.onWheel = (e) =>");
        var down = Sources.Block(Script, "state.onDown = (e) =>");

        var guard = wheel.IndexOf("e.target.closest('.plane-key')", StringComparison.Ordinal);
        Assert.True(guard >= 0);
        Assert.True(guard < wheel.IndexOf("e.preventDefault()", StringComparison.Ordinal));
        Assert.True(guard < wheel.IndexOf("state.byWheel = true", StringComparison.Ordinal));
        Assert.Matches(@"if \(e\.target\.closest\('\.plane-key'\)\) \{\s*return;", wheel);

        Assert.Matches(@"if \(e\.button !== 0 \|\| e\.target\.closest\('\.plane-key'\)\) \{\s*return;", down);
        Assert.True(down.IndexOf("closest('.plane-key')", StringComparison.Ordinal) < down.IndexOf("state.drag = ", StringComparison.Ordinal));
    }
}

public class BarFindRoomTests
{
    private static WorldNode Node(int i) => BarWorld.Node($"r/t{i}", NodeKind.Task, "r", label: $"hit {i}");

    private static WorldView World(int count) => new(Enumerable.Range(0, count).Select(Node), []);

    private static TaskView Old(int i) => new() { TaskId = $"old-{i}", Description = $"hit old {i}", Repository = "r" };

    [Fact]
    public void A_word_that_most_nodes_hold_still_leaves_room_for_archived_tasks_that_match()
    {
        TaskView[] archived = [.. Enumerable.Range(0, 6).Select(Old)];

        var found = Bar.Find(World(30), archived, "hit");

        Assert.True(found.Count <= 12);
        Assert.True(found.Count(f => f.Archived) >= 3);
        Assert.Contains(found, f => f.NodeId is not null);
    }

    [Fact]
    public void With_no_archived_task_matching_the_list_is_twelve_nodes()
    {
        TaskView[] archived = [new() { TaskId = "other", Description = "nothing alike", Repository = "r" }];

        var found = Bar.Find(World(30), archived, "hit");

        Assert.Equal(12, found.Count);
        Assert.All(found, f => Assert.False(f.Archived));
    }

    [Fact]
    public void One_archived_match_is_kept_among_a_full_list_of_nodes()
    {
        var found = Bar.Find(World(30), [Old(1)], "hit");

        Assert.Equal(12, found.Count);
        Assert.Single(found, f => f.Archived);
    }

    [Fact]
    public void A_small_limit_is_still_kept_and_nodes_stay_before_archived_tasks()
    {
        var found = Bar.Find(World(30), [.. Enumerable.Range(0, 6).Select(Old)], "hit", 4);

        Assert.True(found.Count <= 4);
        Assert.True(found.Count(f => f.Archived) >= 1);
        var firstArchived = found.ToList().FindIndex(f => f.Archived);
        Assert.All(found.Skip(firstArchived), f => Assert.True(f.Archived));
    }
}

public class SelectionFallsToWhatSurvivesTests
{
    private static WorldView Without(WorldView world, Func<string, bool> gone, bool keepLinks = true) =>
        new(world.Nodes.Where(n => !gone(n.Id)), keepLinks ? world.Links.Where(l => !gone(l.From) && !gone(l.To)) : []);

    private static WorldSession Selecting(string id)
    {
        var session = BarWorld.Session();
        session.Select(id);
        return session;
    }

    [Fact]
    public void A_task_that_goes_leaves_its_repository_selected()
    {
        var session = Selecting("r/t2");

        session.Show(Without(session.World, id => id.StartsWith("r/t2", StringComparison.Ordinal)));

        Assert.Equal("r", session.Selected);
    }

    [Fact]
    public void An_attempt_that_goes_with_its_agent_still_there_leaves_the_agent_selected()
    {
        var session = Selecting("r/t1/b/1");

        session.Show(Without(session.World, id => id == "r/t1/b/1"));

        Assert.Equal("r/t1/b", session.Selected);
    }

    [Fact]
    public void An_agent_that_goes_with_its_task_still_there_leaves_the_task_selected()
    {
        var session = Selecting("r/t1/b/1");

        session.Show(Without(session.World, id => id.StartsWith("r/t1/b", StringComparison.Ordinal)));

        Assert.Equal("r/t1", session.Selected);
    }

    [Fact]
    public void A_link_that_goes_leaves_the_node_it_started_from_selected()
    {
        var link = new WorldLink("r/t1/c", "r/t1/b", LinkKind.HandsOverTo, LinkState.Done);
        var session = Selecting(link.Id);
        Assert.Equal(link.Id, session.Selected);

        session.Show(Without(session.World, _ => false, keepLinks: false));

        Assert.Equal("r/t1/c", session.Selected);
    }

    [Fact]
    public void A_link_that_goes_with_the_node_it_started_from_leaves_what_that_node_sat_inside()
    {
        var link = new WorldLink("r/t1/c", "r/t1/b", LinkKind.HandsOverTo, LinkState.Done);
        var session = Selecting(link.Id);

        session.Show(Without(session.World, id => id == "r/t1/c"));

        Assert.Equal("r/t1", session.Selected);
    }

    [Theory]
    [InlineData("q/t/x")]
    [InlineData("q/t")]
    [InlineData("q")]
    public void A_whole_repository_that_goes_leaves_nothing_selected(string selected)
    {
        var session = Selecting(selected);

        session.Show(Without(session.World, id => id == "q" || id.StartsWith("q/", StringComparison.Ordinal)));

        Assert.Null(session.Selected);
    }

    [Fact]
    public void What_is_still_there_stays_selected()
    {
        var session = Selecting("r/t1/b");

        session.Show(Without(session.World, id => id == "r/t2"));

        Assert.Equal("r/t1/b", session.Selected);
    }
}

public class ArchivingFallsToTheRepositoryTests : PlaneContext
{
    [Fact]
    public async Task Archiving_the_selected_task_of_another_repository_in_the_column_selects_that_repository()
    {
        Open("three-repositories");
        WithCommands();
        var cut = RenderList();
        var task = World.Tasks.First(t => t.Repository != World.Repositories[0].Key && ITaskCommands.MayArchive(t));
        var id = WorldView.TaskNodeId(task.Repository, task.TaskId);
        await cut.InvokeAsync(() => Session.Select(id));
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("aside.column").QuerySelector(".archive-control button")));

        cut.Find("aside.column .archive-control button").Click();

        cut.WaitForAssertion(() => Assert.Null(World.World.Find(id)));
        Assert.Equal(task.Repository, Session.Selected);
        Assert.Equal(task.Repository, Session.Focus);
    }
}

public class HeaderLayoutTests : BunitContext
{
    private static readonly string Css = Sources.Wwwroot("salon.css");

    private static string RuleOf(string selector)
    {
        var start = Css.IndexOf($"\n{selector} {{", StringComparison.Ordinal);
        Assert.True(start >= 0, $"{selector} has no rule");
        return Css[start..Css.IndexOf('}', start)];
    }

    [Fact]
    public void The_header_is_a_grid_of_three_columns_with_the_middle_one_for_the_bar()
    {
        var top = RuleOf(".top");
        var columns = System.Text.RegularExpressions.Regex.Match(top, @"grid-template-columns:\s*([^;]+);").Groups[1].Value;

        Assert.Contains("display: grid;", top);
        Assert.Equal(3, System.Text.RegularExpressions.Regex.Matches(columns, @"minmax\(").Count);
        Assert.Contains("grid-column: 2;", RuleOf(".bar-wrap"));
    }

    private IRenderedComponent<MainLayout> RenderLayout(PageBuild? build = null)
    {
        var feed = new ArchiveFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddSingleton(new WorldSession());
        Services.AddSingleton(new TooltipService());
        if (build is not null)
        {
            Services.AddSingleton(build);
        }

        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "page"))));
    }

    [Fact]
    public void The_bar_is_the_second_thing_in_the_header_after_the_name()
    {
        var header = RenderLayout().Find("header.top");

        Assert.Equal(["div", "div"], header.Children.Select(c => c.LocalName));
        Assert.Equal(["name", "bar-wrap"], header.Children.Select(c => c.ClassList.First()));
    }

    [Fact]
    public void The_build_the_host_names_is_beside_the_name()
    {
        var layout = RenderLayout(new PageBuild("dev 3d7acd64843e"));

        var name = layout.Find("header.top > div.name");
        Assert.Equal(["brand", "build"], name.Children.Select(c => c.ClassList.First()));
        Assert.Equal("salon", layout.Find("header a.brand").TextContent);
        Assert.Equal("dev 3d7acd64843e", layout.Find("header span.build").TextContent);
        Assert.Contains("color: var(--muted);", RuleOf(".build"));
    }

    [Fact]
    public void With_no_build_named_the_header_shows_none()
    {
        var layout = RenderLayout();

        Assert.Empty(layout.FindAll(".build"));
        Assert.Equal("salon", layout.Find("header.top > div.name").TextContent.Trim());
    }
}

public class DeskOfEveryRepositoryTests : PlaneContext
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void Every_scene_has_one_desk_for_each_repository_and_no_id_twice(string scene)
    {
        var world = Scenes.Load(scene)!;

        foreach (var repository in world.Repositories)
        {
            var desk = Assert.Single(world.World.Nodes, n => n.Kind == NodeKind.Desk && n.Repository == repository.Key);
            Assert.Equal((WorldView.DeskNodeId(repository.Key), repository.Key), (desk.Id, desk.Parent));
        }

        Assert.Equal(world.Repositories.Count, world.World.Nodes.Count(n => n.Kind == NodeKind.Desk));
        Assert.Equal(world.World.Nodes.Count, world.World.Nodes.Select(n => n.Id).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public async Task No_scene_draws_a_mark_for_a_repository_on_the_plane(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, World.Repositories[0].Key);

        Assert.NotEmpty(cut.FindAll(".mark.desk"));
        Assert.Empty(cut.FindAll(".mark.repository"));
        Assert.Empty(cut.FindAll("g.mark.repository"));
    }

    [Fact]
    public async Task A_world_the_tasks_alone_give_draws_a_desk_and_no_repository_mark_for_each_repository()
    {
        Open("quiet-task", show: false);
        var world = WorldView.Of([new("a"), new("b"), new("c", Missing: true)], [Samples.AtGate() with { Repository = "a" }, Samples.Running() with { Repository = "b" }]);
        Session.Show(world);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, "a");

        Assert.Equal(3, cut.FindAll(".mark.desk").Count);
        Assert.Empty(cut.FindAll(".mark.repository"));
    }

    [Fact]
    public void The_key_has_no_entry_for_a_repository_that_has_no_desk()
    {
        Open("quiet-task");
        var cut = Render<PlaneKey>();

        Assert.DoesNotContain("no Desk", cut.Markup);
        Assert.Contains("Desk", cut.Markup);
    }

    [Fact]
    public void With_nothing_selected_the_subject_is_the_desk_of_a_repository_with_no_tasks_and_no_one_is_listening()
    {
        var session = new WorldSession();
        session.Show(WorldView.Of([new("a"), new("b")], []));

        Assert.Equal(WorldView.DeskNodeId("a"), session.Subject!.Id);
        Assert.Equal(NodeKind.Desk, session.Subject.Kind);
        Assert.Null(session.Listener);

        session.LookAt("b");
        Assert.Equal(WorldView.DeskNodeId("b"), session.Subject!.Id);
        Assert.Null(session.Listener);
    }

    [Fact]
    public void The_desk_of_a_missing_repository_is_still_its_subject()
    {
        var session = new WorldSession();
        session.Show(WorldView.Of([new("gone", Missing: true)], []));

        Assert.Equal(WorldView.DeskNodeId("gone"), session.Subject!.Id);
        Assert.Null(session.Listener);
    }

    [Fact]
    public void The_column_of_a_desk_that_may_not_be_talked_to_says_so_and_offers_no_box()
    {
        Open("quiet-task");
        var cut = RenderList();

        var column = cut.Find("aside.column");
        Assert.Equal("Not available yet", column.QuerySelector(".column-head .unavailable")!.TextContent);
        Assert.Empty(column.QuerySelectorAll("form.say"));
    }
}

public class RegionNameCutTests : PlaneContext
{
    [Fact]
    public async Task A_repository_name_longer_than_sixteen_characters_is_cut_in_the_name_under_the_region()
    {
        const string name = "a-repository-with-a-very-long-name";
        Open("quiet-task", show: false);
        var world = Made.World(new Shape(name, 2, 0), new Shape("short", 1, 0));
        Session.Show(world);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, name);

        var names = cut.FindAll("text.region-name").Select(t => t.TextContent).ToList();

        Assert.Contains("short", names);
        var cutName = Assert.Single(names, n => n != "short");
        Assert.Equal(Format.Cut(name, 16), cutName);
        Assert.True(cutName.Length <= 16);
        Assert.StartsWith("a-repository-wi", cutName, StringComparison.Ordinal);
        Assert.Contains(name, cut.Find($"g.region[data-repository='{name}']").GetAttribute("aria-label"));
    }
}

public class BarSaysWhoTheMessageIsForTests : BunitContext
{
    private readonly ArchiveFeed _feed = new();
    private readonly RecordingCommands _commands = new();
    private readonly WorldSession _session = new();

    public BarSaysWhoTheMessageIsForTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        _feed.Archived =
        [
            new TaskView { TaskId = "old-1", Description = "an old thing", Repository = "r" },
            new TaskView { TaskId = "old-2", Description = "another old thing", Repository = "r" },
        ];
        Services.AddSingleton<ITaskFeed>(_feed);
        Services.AddSingleton(_session);
        Services.AddSingleton<ITaskCommands>(_commands);
        _session.Show(BarWorld.Of());
    }

    private static void Type(IRenderedComponent<CommandBar> cut, string text) => cut.Find("textarea.bar-input").Input(text);

    private static void Enter(IRenderedComponent<CommandBar> cut) => cut.Find("form.bar").Submit();

    private static string To(IRenderedComponent<CommandBar> cut) => cut.Find(".bar-to").TextContent.Trim();

    private static string Said(IRenderedComponent<CommandBar> cut) => cut.Find(".bar-said").TextContent.Trim();

    private static string Value(IRenderedComponent<CommandBar> cut) => cut.Find("textarea.bar-input").GetAttribute("value") ?? "";

    private void StopListening(IRenderedComponent<CommandBar> cut)
    {
        var field = typeof(WorldSession).GetField("Changed", BindingFlags.Instance | BindingFlags.NonPublic)!;
        foreach (var handler in ((Action?)field.GetValue(_session))!.GetInvocationList().Where(d => ReferenceEquals(d.Target, cut.Instance)))
        {
            _session.Changed -= (Action)handler;
        }
    }

    [Fact]
    public void Enter_on_unarchive_with_no_words_brings_nothing_back_says_so_and_still_offers_the_list()
    {
        var cut = Render<CommandBar>();
        Type(cut, "/unarchive");

        Enter(cut);

        Assert.Empty(_commands.Archives);
        Assert.Contains("Name a task", Said(cut));
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
        Assert.Equal("/unarchive", Value(cut));
        Assert.Equal(2, cut.FindAll("ul.found li button").Count);

        cut.FindAll("ul.found li button")[0].Click();

        cut.WaitForAssertion(() => Assert.Equal([("r", "old-1", false)], _commands.Archives));
    }

    [Fact]
    public void Enter_on_a_stroke_alone_lists_the_commands_and_does_not_say_there_is_no_command()
    {
        var cut = Render<CommandBar>();
        Type(cut, "/");

        Enter(cut);

        Assert.Empty(cut.FindAll(".bar-said"));
        Assert.Equal(6, cut.FindAll("ul.commands-offered li code").Count);
        Assert.Equal("/", Value(cut));
        Assert.DoesNotContain("no command", cut.Markup, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_message_is_not_sent_when_who_it_goes_to_has_changed_since_the_bar_last_named_them()
    {
        var cut = Render<CommandBar>();
        Type(cut, "hello");
        Assert.Equal("To Desk in r", To(cut));
        StopListening(cut);

        _session.Select("r/t1/a");
        Assert.Equal("To Desk in r", To(cut));
        Enter(cut);

        Assert.Empty(_commands.Sent);
        Assert.Contains("Recipient changed", Said(cut));
        Assert.Contains("failed", cut.Find(".bar-said").ClassList);
        Assert.Equal("hello", Value(cut));
        Assert.Equal("To a in r", To(cut));

        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r/t1/a", "hello")], _commands.Sent));
    }

    [Fact]
    public void A_message_is_sent_when_nothing_changed_since_the_bar_named_the_listener()
    {
        var cut = Render<CommandBar>();
        Type(cut, "hello");

        Enter(cut);

        cut.WaitForAssertion(() => Assert.Equal([("r/@desk", "hello")], _commands.Sent));
    }
}
