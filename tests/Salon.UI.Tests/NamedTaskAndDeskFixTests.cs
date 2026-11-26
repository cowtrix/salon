using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;
using Salon.UI.World;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class NamedTaskDrawingTests : PlaneContext
{
    private static readonly TaskView Named = Samples.AtGate() with { Name = "Fix the login", Icon = "\U0001F527" };
    private static readonly TaskView Plain = Samples.Running();

    private static WorldView WorldOf(params TaskView[] tasks) => WorldView.Of([new(FakeFeed.Demo)], tasks);

    private async Task<IRenderedComponent<SkinPlane>> Drawn(WorldView world)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        await Settle(cut, 1, FakeFeed.Demo);
        return cut;
    }

    private static string Id(TaskView task) => WorldView.TaskNodeId(task.Repository, task.TaskId);

    [Fact]
    public async Task A_named_tasks_mark_draws_its_icon_in_place_of_the_glyph_and_keeps_the_state_sign_at_the_corner()
    {
        var world = WorldOf(Named, Plain);
        var cut = await Drawn(world);

        var mark = cut.Find($".mark[id='{PlaneMarkId(world, Named)}']");
        var node = world.Find(Id(Named))!;

        Assert.Equal(node.Icon, mark.QuerySelector(":scope > text.icon")!.TextContent);
        Assert.Contains("font-size", mark.QuerySelector(":scope > text.icon")!.GetAttribute("style"));
        Assert.Null(mark.QuerySelector(":scope > path.glyph.state"));
        var sign = mark.QuerySelector(":scope > g.sign")!;
        Assert.Equal(PlaneIcons.Sign(node.State).Path, sign.QuerySelector("path")!.GetAttribute("d"));
        Assert.Contains("translate(", sign.GetAttribute("transform"));
        Assert.DoesNotContain("translate(0", sign.GetAttribute("transform"));
    }

    [Fact]
    public async Task An_unnamed_tasks_mark_keeps_the_state_glyph_and_has_no_icon()
    {
        var world = WorldOf(Named, Plain);
        var cut = await Drawn(world);

        var mark = cut.Find($".mark[id='{PlaneMarkId(world, Plain)}']");

        Assert.NotNull(mark.QuerySelector(":scope > path.glyph.state"));
        Assert.Null(mark.QuerySelector(":scope > text.icon"));
    }

    [Fact]
    public async Task A_name_and_icon_that_look_like_markup_are_shown_as_text_in_the_mark_the_list_and_the_column()
    {
        var task = Named with { Name = Samples.Markup, Icon = "<b>" };
        var world = WorldOf(task);
        var cut = await Drawn(world);
        Assert.Empty(cut.FindAll("script"));
        Assert.Empty(cut.FindAll(".mark b"));

        var outline = Render<Outline>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        Assert.Empty(outline.FindAll("script"));
        Assert.Empty(outline.FindAll("b"));
        Assert.Contains(outline.FindAll("span.what"), w => w.TextContent == $"<b> {Samples.Markup}");

        await cut.InvokeAsync(() => Session.Select(Id(task)));
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
        Assert.Equal($"<b> {Samples.Markup}", column.Find(".column-head h2").TextContent);
        Assert.Empty(column.FindAll(".column-head b"));
    }

    [Fact]
    public async Task The_list_and_the_column_show_the_icon_before_the_name_and_an_unnamed_task_its_description()
    {
        var world = WorldOf(Named, Plain);
        await Drawn(world);
        var outline = Render<Outline>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));

        var whats = outline.FindAll("span.what").Select(w => w.TextContent).ToList();
        Assert.Contains("\U0001F527 Fix the login", whats);
        Assert.Contains("Fix the importer", whats);

        Session.Select(Id(Named));
        Assert.Equal("\U0001F527 Fix the login", Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find(".column-head h2").TextContent);
        Session.Select(Id(Plain));
        Assert.Equal("Fix the importer", Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find(".column-head h2").TextContent);
    }

    private static string PlaneMarkId(WorldView world, TaskView task) => PlaneMark.ElementId(world.Find(Id(task))!.Id);
}

public class DeskOfAMissingRepositoryTests : PlaneContext
{
    private static readonly WorldView Missing = WorldView.Of([new("demo"), new("gone", Missing: true)], []);

    [Fact]
    public async Task The_region_of_a_missing_repository_carries_the_missing_class_and_a_listed_one_does_not()
    {
        Open("quiet-task", show: false);
        Session.Show(Missing);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, Missing).Add(x => x.Session, Session));
        await Settle(cut, 1, "demo");

        Assert.Contains("missing", cut.Find("g.region[data-repository='gone'] circle.region-box").ClassList);
        Assert.DoesNotContain("missing", cut.Find("g.region[data-repository='demo'] circle.region-box").ClassList);
    }

    [Fact]
    public void The_column_of_a_missing_repositorys_desk_shows_its_problem_in_a_failed_banner_and_no_conversation()
    {
        Open("quiet-task", show: false);
        Session.Show(Missing);
        Session.Select(WorldView.DeskNodeId("gone"));

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find("aside.column");

        Assert.Equal("The repository's folder is missing.", column.QuerySelector("div.banner.failed")!.TextContent);
        Assert.DoesNotContain("has-chat", column.ClassList);
        Assert.Empty(column.QuerySelectorAll("section.conversation"));
        Assert.Empty(column.QuerySelectorAll("form.say"));
    }

    [Fact]
    public void A_desk_with_no_problem_shows_no_banner()
    {
        Open("quiet-task", show: false);
        Session.Show(Missing);
        Session.Select(WorldView.DeskNodeId("demo"));

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find("aside.column");

        Assert.Empty(column.QuerySelectorAll("div.banner.failed"));
    }

    [Fact]
    public void A_desk_that_may_not_be_talked_to_is_not_the_speaker()
    {
        Open("quiet-task");
        Session.Select(WorldView.DeskNodeId(World.Repositories[0].Key));
        Assert.False(World.World.Find(Session.Selected!)!.MayBeTalkedTo);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find("aside.column");

        Assert.DoesNotContain("has-chat", column.ClassList);
        Assert.Empty(column.QuerySelectorAll("section.conversation"));
    }

    [Fact]
    public void A_desk_that_may_be_talked_to_is_the_speaker()
    {
        Open("three-repositories");
        Session.Select("demo/@desk");
        Assert.True(World.World.Find("demo/@desk")!.MayBeTalkedTo);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session)).Find("aside.column");

        Assert.Contains("has-chat", column.ClassList);
        Assert.NotEmpty(column.QuerySelectorAll("section.conversation"));
    }
}

public class SurvivingSelectionTests
{
    private static WorldNode Node(string id, string? parent, NodeKind kind = NodeKind.Task) =>
        new() { Id = id, Kind = kind, Label = id, Parent = parent, Repository = "r" };

    [Fact]
    public async Task A_world_whose_parents_form_a_cycle_does_not_hold_the_walk_to_a_survivor_for_ever()
    {
        var session = new WorldSession();
        session.Show(new WorldView([Node("r", null, NodeKind.Repository), Node("a", "b"), Node("b", "a")], []));
        session.Select("a");

        var walk = Task.Run(() => session.Show(new WorldView([Node("r", null, NodeKind.Repository)], [])));

        Assert.Same(walk, await Task.WhenAny(walk, Task.Delay(TimeSpan.FromSeconds(10))));
        Assert.Null(session.Selected);
        Assert.Null(session.Focus);
    }

    [Fact]
    public void A_selection_and_a_focus_that_have_gone_fall_to_the_nearest_ancestor_that_is_left()
    {
        var session = new WorldSession();
        session.Show(new WorldView([Node("r", null, NodeKind.Repository), Node("t", "r"), Node("s", "t")], []));
        session.Select("s");

        session.Show(new WorldView([Node("r", null, NodeKind.Repository)], []));

        Assert.Equal(("r", "r"), (session.Selected, session.Focus));
    }
}

public class PlaneScriptPressTests
{
    private static readonly string Script = File.ReadAllText(Path.Combine(Root(), "src", "Salon.UI", "wwwroot", "plane.js"));

    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Salon.slnx")))
        {
            dir = dir.Parent;
        }

        return dir.FullName;
    }

    [Fact]
    public void A_press_reports_a_wheel_turn_not_yet_reported_and_clears_its_timer_before_the_press_is_handled()
    {
        var down = Script[Script.IndexOf("state.onDown = (e) =>", StringComparison.Ordinal)..];
        down = down[..down.IndexOf("state.onMove", StringComparison.Ordinal)];

        var branch = down[down.IndexOf("else if (state.byWheel)", StringComparison.Ordinal)..];
        var clear = branch.IndexOf("clearTimeout(state.settle)", StringComparison.Ordinal);
        var report = branch.IndexOf("report();", StringComparison.Ordinal);
        var press = down.IndexOf("state.drag = {", StringComparison.Ordinal);

        Assert.True(clear >= 0 && report > clear, "the timer is cleared and then the turn reported");
        Assert.True(down.IndexOf("else if (state.byWheel)", StringComparison.Ordinal) < press);
        Assert.True(report < branch.IndexOf("state.drag = {", StringComparison.Ordinal));
    }
}

public class MockTaskNamesTests
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    [Fact]
    public void Every_wanted_description_has_a_name_and_an_icon_that_salon_would_take()
    {
        Assert.Equal(12, Scenes.Named.Count);
        Assert.All(Scenes.Named, n => Assert.Null(TaskNames.Refusal(n.Value.Name, n.Value.Icon)));
        Assert.Equal(Scenes.Named.Count, Scenes.Named.Values.Select(v => v.Name).Distinct().Count());
        Assert.Equal(Scenes.Named.Count, Scenes.Named.Values.Select(v => v.Icon).Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public void A_scenes_task_with_a_wanted_description_is_named_and_one_without_is_not(string scene)
    {
        var tasks = Scenes.Load(scene)!.Tasks;

        foreach (var task in tasks)
        {
            if (Scenes.Named.TryGetValue(task.Description, out var named))
            {
                Assert.Equal((named.Name, named.Icon), (task.Name, task.Icon));
                Assert.Null(TaskNames.Refusal(task.Name!, task.Icon!));
            }
            else
            {
                Assert.Equal((null, null), (task.Name, task.Icon));
            }
        }
    }

    [Fact]
    public void The_scenes_between_them_name_some_tasks()
    {
        Assert.Contains(Scenes.All, s => Scenes.Load(s.Name)!.Tasks.Any(t => t.Name is not null));
        var world = Scenes.Load("three-repositories")!;
        var named = world.Tasks.Where(t => t.Name is not null).ToList();
        Assert.NotEmpty(named);
        Assert.All(named, t =>
        {
            var node = world.World.Find(WorldView.TaskNodeId(t.Repository, t.TaskId))!;
            Assert.Equal((t.Name, t.Icon), (node.Label, node.Icon));
        });
    }

    [Fact]
    public async Task A_task_started_by_hand_with_other_text_has_no_name_and_no_icon()
    {
        var world = Scenes.Load("quiet-task")!;
        var repository = world.Repositories[0].Key;
        var workflow = world.Workflows(repository)[0];

        var started = await world.StartAsync(repository, "Do something nobody has named", workflow, null);

        Assert.True(started.Done);
        var task = world.Tasks.Single(t => t.TaskId == started.TaskId);
        Assert.Equal((null, null), (task.Name, task.Icon));
        var node = world.World.Find(WorldView.TaskNodeId(repository, task.TaskId))!;
        Assert.Equal(("Do something nobody has named", null), (node.Label, node.Icon));
    }
}
