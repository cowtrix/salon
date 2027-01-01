using System.Text.RegularExpressions;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Salon.Core;
using Salon.UI.Layout;
using Salon.UI.Pages;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>What any skin must do. Each skin supplies the hands and eyes; the tests are written once.</summary>
public abstract class SkinContract : PlaneContext
{
    protected abstract IRenderedComponent<IComponent> Page { get; }

    protected abstract Task Start(string scene, bool commands = true);

    protected abstract void Click(string nodeId);

    protected abstract void ClickLink(WorldLink link);

    protected abstract void Press(string key);

    protected abstract bool IsSelected(string nodeId);

    protected abstract bool IsFocused(string nodeId);

    protected abstract bool OnPage(string nodeId);

    protected AngleSharp.Dom.IElement Column => Page.Find("aside.column");

    protected string? Head => Column.QuerySelector(".column-head .kind")?.TextContent;

    protected string Name => Column.QuerySelector(".column-head h2")!.TextContent;

    protected bool HasMessage => Column.QuerySelector("button.message") is not null && Column.QuerySelector("form.say, textarea") is null;

    /// <summary>Opens what a node sits inside, so that a skin that folds things away shows it.</summary>
    protected virtual async Task Reveal(string nodeId)
    {
        await Page.InvokeAsync(() =>
        {
            for (var parent = Session.World.Find(nodeId)?.Parent; parent is not null; parent = Session.World.Find(parent)?.Parent)
            {
                if (Session.World.Find(parent)?.Kind != NodeKind.Repository)
                {
                    Session.Open(parent);
                }
            }
        });
    }

    protected async Task ClickAt(string nodeId)
    {
        await Reveal(nodeId);
        Click(nodeId);
    }

    protected WorldNode Find(Func<WorldNode, bool> where) => World.World.Nodes.First(where);

    /// <summary>The keys that take focus from a thing to the first thing inside it.</summary>
    protected virtual void GoInto() => Press("Enter");

    [Fact]
    public async Task Selecting_a_node_marks_it_and_only_it_and_shows_it_in_the_column()
    {
        await Start("swarm");
        WorldNode[] chosen =
        [
            Find(n => n.Kind == NodeKind.Task),
            Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo),
            Find(n => n.Kind == NodeKind.Gate),
            Find(n => n.Kind == NodeKind.Check),
            Find(n => n.Kind == NodeKind.Board),
            Find(n => n.Kind == NodeKind.Desk),
        ];

        foreach (var node in chosen)
        {
            await ClickAt(node.Id);

            Assert.Equal(node.Id, Session.Selected);
            Assert.True(IsSelected(node.Id));
            Assert.All(chosen.Where(n => n.Id != node.Id), other => Assert.False(IsSelected(other.Id)));
            var kind = string.Equals(WorldSession.KindName(node.Kind), node.Label, StringComparison.OrdinalIgnoreCase) ? null : WorldSession.KindName(node.Kind);
            Assert.Equal(Format.Title(node), Name);
            Assert.Contains(Head, node.Kind == NodeKind.Agent ? ["Author", "Review"] : new[] { kind });
        }
    }

    [Fact]
    public async Task Escape_clears_the_selection_and_the_column_goes_back_to_the_desk()
    {
        await Start("swarm");
        var task = Find(n => n.Kind == NodeKind.Task);
        await ClickAt(task.Id);
        Assert.True(IsSelected(task.Id));

        Press("Escape");

        Assert.Null(Session.Selected);
        Assert.False(IsSelected(task.Id));
        Assert.Null(Head);
        Assert.Equal("Desk", Name);
    }

    [Fact]
    public async Task Arrows_move_between_siblings_enter_goes_in_and_escape_comes_out()
    {
        await Start("review-loop");
        var repository = Find(n => n.Kind == NodeKind.Repository);
        var siblings = Session.Children(repository.Id);
        var desk = siblings[0];
        var followUps = siblings[1];
        var task = siblings[2];
        var other = siblings[3];

        // The plane stops at the control of the follow-ups; a list has no row for them where there are none.
        var stops = this is PlaneSkinContractTests;
        void PressPast(string key)
        {
            Press(key);
            Assert.Equal(stops, Session.Focus == followUps.Id);
            if (stops)
            {
                Press(key);
            }
        }

        var part = Session.Children(task.Id)[0];
        Assert.Equal((NodeKind.Desk, NodeKind.Task, NodeKind.Task), (desk.Kind, task.Kind, other.Kind));

        Press("ArrowRight");
        Assert.Equal(repository.Id, Session.Focus);
        Assert.True(IsFocused(repository.Id));

        Press("Enter");
        Assert.Equal(desk.Id, Session.Focus);
        Assert.True(IsFocused(desk.Id));
        Assert.False(IsFocused(repository.Id));
        Assert.Null(Session.Selected);

        PressPast("ArrowDown");
        Assert.Equal(task.Id, Session.Focus);
        Assert.True(IsFocused(task.Id));

        Press("ArrowDown");
        Assert.Equal(other.Id, Session.Focus);
        Assert.True(IsFocused(other.Id));

        Press("ArrowUp");
        Assert.Equal(task.Id, Session.Focus);

        PressPast("ArrowLeft");
        Assert.Equal(desk.Id, Session.Focus);

        Press("ArrowLeft");
        Assert.Equal(desk.Id, Session.Focus);

        PressPast("ArrowRight");
        Assert.Equal(task.Id, Session.Focus);

        GoInto();
        Assert.Equal(part.Id, Session.Focus);
        Assert.True(OnPage(part.Id));
        Assert.True(IsFocused(part.Id));

        Press("Escape");
        Assert.Equal(task.Id, Session.Focus);
        Assert.True(IsFocused(task.Id));

        Press("Escape");
        Assert.Equal(repository.Id, Session.Focus);
        Assert.True(IsFocused(repository.Id));
    }

    [Fact]
    public async Task Enter_on_a_node_with_nothing_inside_and_space_on_any_node_select_it()
    {
        await Start("review-loop");
        var gate = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.Waiting);
        await Reveal(gate.Id);
        await Page.InvokeAsync(() => Session.Select(gate.Id));
        await Page.InvokeAsync(() => Session.Clear());
        Assert.Equal(gate.Id, Session.Focus);
        Assert.Null(Session.Selected);

        Press("Enter");

        Assert.Equal(gate.Id, Session.Selected);
        Assert.True(IsSelected(gate.Id));

        Press("Escape");
        Assert.Null(Session.Selected);
        await Page.InvokeAsync(() => Session.ClearTo(gate.Id));

        Press(" ");

        Assert.Equal(gate.Id, Session.Selected);
        Assert.True(IsSelected(gate.Id));
    }

    [Fact]
    public async Task A_task_shows_its_detail_and_a_link_to_its_full_width_page_in_the_column()
    {
        await Start("three-repositories");
        var task = Find(n => n.Kind == NodeKind.Task && n.Repository == "demo" && n.Live);

        await ClickAt(task.Id);

        Assert.Equal($"r/demo/tasks/{task.TaskId}", Column.QuerySelector("a.full-width")!.GetAttribute("href"));
        Assert.NotEmpty(Page.FindComponents<Components.TaskDetail>());
    }

    [Fact]
    public async Task A_gate_waiting_on_you_shows_the_decision_in_the_column_and_another_gate_does_not()
    {
        await Start("three-repositories");
        var waiting = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.AwaitingHuman);
        var other = Find(n => n.Kind == NodeKind.Gate && n.State == NodeState.Waiting);

        await ClickAt(waiting.Id);
        Assert.Contains(Column.QuerySelectorAll(".toolbar button"), b => b.TextContent == "Approve");

        await ClickAt(other.Id);
        Assert.DoesNotContain(Column.QuerySelectorAll("button"), b => b.TextContent == "Approve");
    }

    [Fact]
    public async Task A_desk_shows_what_it_is_doing_and_a_boards_posts_are_in_the_bar_and_not_in_the_column()
    {
        await Start("swarm");
        var bar = Render<CommandBar>();
        var board = Find(n => n.Kind == NodeKind.Board);

        await Page.InvokeAsync(() => Session.Select("demo/@desk"));
        Assert.Equal("Watching one task.",Column.QuerySelector(".doing")!.TextContent);

        await ClickAt(board.Id);
        var posts = World.Board(board.Id)!.Posts;
        Assert.NotEmpty(posts);
        bar.WaitForAssertion(() => Assert.All(posts, post => Assert.Contains(post.Text, bar.Markup)));
        Assert.All(posts, post => Assert.DoesNotContain(post.Text, Column.TextContent));
    }

    [Fact]
    public async Task A_link_chosen_in_the_skin_is_selected_and_shows_in_the_column()
    {
        await Start("review-loop");
        var link = World.World.Links.First(l => l.Kind == LinkKind.SendsBack);
        await Reveal(link.From);
        await Page.InvokeAsync(() => Session.Open(link.From));

        ClickLink(link);

        Assert.Equal(link.Id, Session.Selected);
        Assert.Equal("Link", Head);
        Assert.Equal(WorldSession.KindName(link.Kind), Name);
    }

    [Fact]
    public async Task A_message_button_is_drawn_only_for_a_node_that_may_be_talked_to()
    {
        await Start("swarm");
        var plan = Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);
        var worker = Find(n => n.Kind == NodeKind.Agent && !n.MayBeTalkedTo);
        var task = Find(n => n.Kind == NodeKind.Task);

        await ClickAt(plan.Id);
        Assert.True(HasMessage);
        await ClickAt(worker.Id);
        Assert.False(HasMessage);
        await Page.InvokeAsync(() => Session.Select("demo/@desk"));
        Assert.True(HasMessage);
        await ClickAt(Find(n => n.Kind == NodeKind.Board).Id);
        Assert.True(HasMessage);
        await ClickAt(Find(n => n.Kind == NodeKind.Gate).Id);
        Assert.False(HasMessage);
        await ClickAt(task.Id);
        Assert.True(HasMessage);
    }

    [Fact]
    public async Task An_open_widget_on_an_agent_that_may_be_talked_to_is_listed_in_the_column_and_answered_in_the_bar()
    {
        await Start("questions");
        var agent = Find(n => n.Kind == NodeKind.Agent && n.MayBeTalkedTo);
        var task = Find(n => n.Kind == NodeKind.Task);
        var bar = Render<CommandBar>();
        await ClickAt(agent.Id);
        Assert.True(HasMessage);
        Assert.Equal(2, Column.QuerySelectorAll(".talk button.waits").Length);
        string[] Open() => [.. bar.FindAll("[data-open-action]").Select(e => e.GetAttribute("data-item")!)];
        Assert.Equal(["w2", "w4"], Open().Order());
        Assert.Empty(Column.QuerySelectorAll("li[data-item]"));

        bar.Find("li[data-item=w4] button[aria-label='Take the option An event log']").Click();

        Page.WaitForAssertion(() => Assert.NotNull(bar.Find("li[data-item=w4] article.widget.choose.chosen")));
        bar.Find("li[data-item=w4] button.ended-line").Click();
        Assert.Single(bar.FindAll("li[data-item=w4] .tag.taken"));
        Assert.Equal(["w2"], Open());
        Page.WaitForAssertion(() => Assert.Single(Column.QuerySelectorAll(".talk button.waits")));
        Assert.True(HasMessage);
        Assert.True(World.World.Find(task.Id)!.WaitsOnHuman);
    }

    [Fact]
    public async Task Without_commands_no_message_button_is_drawn_for_anything()
    {
        await Start("swarm", commands: false);

        foreach (var node in World.World.Nodes.Where(n => n.Kind is NodeKind.Agent or NodeKind.Desk or NodeKind.Task))
        {
            await ClickAt(node.Id);

            Assert.False(HasMessage);
        }
    }
}

public class PlaneSkinContractTests : SkinContract
{
    private IRenderedComponent<PlanePage>? _page;

    protected override IRenderedComponent<IComponent> Page => _page!;

    protected override async Task Start(string scene, bool commands = true)
    {
        Open(scene);
        if (commands)
        {
            WithCommands();
        }

        _page = RenderPage();
        _page.WaitForState(() => _page.FindAll(".mark").Count > 0);
        var plane = _page.FindComponent<SkinPlane>().Instance;
        var box = plane.Layout.Regions[0].Box;
        await _page.InvokeAsync(() => plane.ViewSettled(box.CentreX - 500, box.CentreY - 500, 1000, 1000, 1));
    }

    protected override void Click(string nodeId) => Marks(_page!)[nodeId].Click();

    protected override void ClickLink(WorldLink link) => _page!.FindAll("path.link").Single(p => p.GetAttribute("aria-label") == Session.SpokenName(link)).Click();

    protected override void Press(string key) => _page!.Find(".plane").KeyDown(new KeyboardEventArgs { Key = key });

    /// <summary>A selected thing is a mark, or the thing the scene is of with no mark in it selected.</summary>
    protected override bool IsSelected(string nodeId) => Marks(_page!).TryGetValue(nodeId, out var mark)
        ? mark.ClassList.Contains("selected")
        : BoundOf(_page!) == nodeId && _page!.FindAll(".mark.selected").Count == 0;

    /// <summary>Focus on a finished task, which has no mark at the top, shows on its repository's Archive control.</summary>
    protected override bool IsFocused(string nodeId) =>
        Marks(_page!).TryGetValue(nodeId, out var mark)
            ? mark.ClassList.Contains("focused")
            : _page!.FindAll($"g.region[data-repository='{nodeId}'] circle.region-box.focused").Count > 0
                || _page!.FindAll(".bound.focused").Any(b => b.GetAttribute("data-of") == nodeId)
                || (Session.World.Find(nodeId) is { Kind: NodeKind.Task, Live: false, Repository: { } repository }
                    && _page!.FindAll($"[id='{SkinPlane.ArchiveId(repository)}'].focused").Count > 0);

    protected override bool OnPage(string nodeId) => Marks(_page!).ContainsKey(nodeId);

    /// <summary>The scene a thing stands in is drawn: that of what holds it, or the top.</summary>
    protected override Task Reveal(string nodeId) => Page.InvokeAsync(() =>
    {
        if (Session.World.Find(nodeId)?.Parent is { } parent && Session.HoldsScene(parent))
        {
            Session.Select(parent);
        }
        else
        {
            Session.Clear();
        }
    });

    /// <summary>Enter on a thing shows its scene, with focus on its bound; Enter again goes to the first thing in it.</summary>
    protected override void GoInto()
    {
        Press("Enter");
        Assert.True(IsFocused(Session.Focus!));
        Assert.Equal(Session.Focus, BoundOf(_page!));
        Press("Enter");
    }

    [Fact]
    public async Task A_selected_agent_stands_in_its_tasks_scene_with_a_piece_of_its_ring_for_each_attempt_and_no_attempt_is_drawn()
    {
        await Start("review-loop");
        var agent = Find(n => n.Kind == NodeKind.Agent && n.Live == false && World.World.Children(n.Id).Count() > 1);
        var attempts = World.World.Children(agent.Id).Select(a => a.Id).ToList();
        await Reveal(agent.Id);
        Assert.All(attempts, a => Assert.False(OnPage(a)));

        Click(agent.Id);

        Assert.All(attempts, a => Assert.False(OnPage(a)));
        Assert.True(IsSelected(agent.Id));
        Assert.Equal(agent.Parent, BoundOf(_page!));
        Assert.Equal(attempts.Count, Marks(_page!)[agent.Id].QuerySelectorAll("circle.held").Length);

        Press("Escape");

        Assert.Null(BoundOf(_page!));
        Assert.False(OnPage(agent.Id));
        Assert.True(OnPage(agent.Parent!));
    }
}

public class OutlineSkinContractTests : SkinContract
{
    private IRenderedComponent<TasksPage>? _page;

    protected override IRenderedComponent<IComponent> Page => _page!;

    protected override Task Start(string scene, bool commands = true)
    {
        Open(scene);
        if (commands)
        {
            WithCommands();
        }

        _page = RenderList();
        return Task.CompletedTask;
    }

    private AngleSharp.Dom.IElement? Row(string nodeId) => _page!.FindAll(".outline .row").FirstOrDefault(r => r.GetAttribute("id") == $"row:{nodeId}");

    protected override void Click(string nodeId) => Row(nodeId)!.Click();

    protected override void ClickLink(WorldLink link) => _page!.FindAll(".outline .row.is-link").Single(r => r.GetAttribute("aria-label") == Session.SpokenName(link)).Click();

    protected override void Press(string key) => _page!.Find(".outline").KeyDown(new KeyboardEventArgs { Key = key });

    protected override bool IsSelected(string nodeId) => Row(nodeId)?.ClassList.Contains("selected") ?? false;

    protected override bool IsFocused(string nodeId) => Row(nodeId)?.ClassList.Contains("focused") ?? false;

    protected override bool OnPage(string nodeId) => Row(nodeId) is not null;

    [Fact]
    public async Task An_agents_attempts_appear_when_it_is_selected_and_go_when_the_selection_is_cleared()
    {
        await Start("review-loop");
        var agent = Find(n => n.Kind == NodeKind.Agent && n.Live == false && World.World.Children(n.Id).Count() > 1);
        var attempts = World.World.Children(agent.Id).Select(a => a.Id).ToList();
        await Reveal(agent.Id);
        Assert.All(attempts, a => Assert.False(OnPage(a)));

        Click(agent.Id);

        Assert.All(attempts, a => Assert.True(OnPage(a)));
        Assert.True(IsSelected(agent.Id));

        Press("Escape");

        Assert.All(attempts, a => Assert.False(OnPage(a)));
        Assert.True(OnPage(agent.Id));
    }
}

public class SkinSeamTests
{
    private static readonly string Root = FindRoot();

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Salon.slnx")))
        {
            dir = dir.Parent;
        }

        return Path.Combine(dir.FullName, "src", "Salon.UI");
    }

    /// <summary>The plane's rules are the last section of the stylesheet, so everything before its heading is what is not the plane's.</summary>
    private static string WithoutThePlane(string css) => css[..css.IndexOf("/* The plane */", StringComparison.Ordinal)];

    // "Mark area" closing a text is the feedback dialog's button, not the plane's type; a declaration such as `Mark area = …` is still found.
    private static readonly Regex Plain = new(@"\b(ZoomBand|PlaneLayout|PlaneMark|Box|Region|Mark(?! area[<'""]))\b", RegexOptions.None);

    private static readonly Regex Spoken = new(@"\b(ring|rings|slot|slots|zoom|zooms|zoomed|band|bands)\b", RegexOptions.IgnoreCase);

    private static IEnumerable<(string File, string Text)> Outside()
    {
        var planeFolder = Path.Combine(Root, "Plane") + Path.DirectorySeparatorChar;
        var skip = new[] { Path.DirectorySeparatorChar + "obj" + Path.DirectorySeparatorChar, Path.DirectorySeparatorChar + "bin" + Path.DirectorySeparatorChar };
        foreach (var file in Directory.EnumerateFiles(Root, "*", SearchOption.AllDirectories))
        {
            if (file.StartsWith(planeFolder, StringComparison.OrdinalIgnoreCase) || skip.Any(file.Contains) || file.EndsWith("plane.js", StringComparison.Ordinal))
            {
                continue;
            }

            if (Path.GetExtension(file) is not (".cs" or ".razor" or ".css" or ".js" or ".html"))
            {
                continue;
            }

            var text = File.ReadAllText(file);
            yield return (Path.GetRelativePath(Root, file), file.EndsWith("salon.css", StringComparison.Ordinal) ? WithoutThePlane(text) : text);
        }
    }

    [Fact]
    public void The_scan_looks_at_the_files_outside_the_plane_and_at_the_stylesheet_without_its_plane()
    {
        var files = Outside().ToList();

        Assert.Contains(files, f => f.File == Path.Combine("World", "WorldFrame.razor"));
        Assert.Contains(files, f => f.File == "WorldSession.cs");
        Assert.Contains(files, f => f.File == Path.Combine("wwwroot", "salon.css"));
        Assert.DoesNotContain(files, f => f.File.StartsWith("Plane" + Path.DirectorySeparatorChar, StringComparison.Ordinal));
        Assert.DoesNotContain(files, f => f.File.EndsWith("plane.js", StringComparison.Ordinal));
        var css = files.Single(f => f.File.EndsWith("salon.css", StringComparison.Ordinal)).Text;
        Assert.Contains("The outline", css);
        Assert.Contains("The column that follows the selection", css);
    }

    [Fact]
    public void Nothing_outside_the_planes_own_files_names_a_ring_a_slot_a_zoom_band_a_layout_or_a_position()
    {
        var found = Outside()
            .SelectMany(f => Plain.Matches(f.Text).Select(m => $"{f.File}: {m.Value}").Concat(Spoken.Matches(f.Text).Select(m => $"{f.File}: {m.Value}")))
            .Distinct()
            .ToList();

        Assert.Empty(found);
    }

    [Fact]
    public void Only_the_plane_page_outside_the_plane_names_its_namespace()
    {
        var files = Outside().Where(f => f.File.EndsWith(".cs", StringComparison.Ordinal) || f.File.EndsWith(".razor", StringComparison.Ordinal)).ToList();

        Assert.Contains(files, f => f.File == Path.Combine("Pages", "PlanePage.razor") && f.Text.Contains("Salon.UI.Plane", StringComparison.Ordinal));
        Assert.Contains(files, f => f.File == Path.Combine("World", "WorldFrame.razor"));
        // The small mark beside an agent's name draws the mark of an agent that lasts, which is the plane's component.
        var found = files
            .Where(f => f.File != Path.Combine("Pages", "PlanePage.razor") && f.File != Path.Combine("World", "AgentMark.razor") && f.Text.Contains("Salon.UI.Plane", StringComparison.Ordinal))
            .Select(f => f.File)
            .ToList();

        Assert.Empty(found);
    }
}
