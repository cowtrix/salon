using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Pages;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

internal static class Sources
{
    private static string Root()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(dir!.FullName, "Salon.slnx")))
        {
            dir = dir.Parent;
        }

        return dir.FullName;
    }

    public static string Wwwroot(string name) => File.ReadAllText(Path.Combine(Root(), "src", "Salon.UI", "wwwroot", name));

    public static IEnumerable<(string Name, string Text)> Plane() =>
        Directory.GetFiles(Path.Combine(Root(), "src", "Salon.UI", "Plane")).Select(f => (Path.GetFileName(f), File.ReadAllText(f)));

    /// <summary>The text of the braces that follow the first appearance of a marker.</summary>
    public static string Block(string source, string marker)
    {
        var start = source.IndexOf(marker, StringComparison.Ordinal);
        Assert.True(start >= 0, $"{marker} is not there");
        var open = source.IndexOf('{', start);
        var depth = 0;
        for (var i = open; i < source.Length; i++)
        {
            depth += source[i] == '{' ? 1 : source[i] == '}' ? -1 : 0;
            if (depth == 0)
            {
                return source[start..(i + 1)];
            }
        }

        throw new InvalidOperationException($"{marker} is never closed");
    }
}

public class PlaneSpokeTests : PlaneContext
{
    private static readonly Regex Spoke = new(@"^M(?<x1>-?[\d.]+) (?<y1>-?[\d.]+) L(?<x2>-?[\d.]+) (?<y2>-?[\d.]+)$");

    private static double Number(Match m, string group) => double.Parse(m.Groups[group].Value, CultureInfo.InvariantCulture);

    private static Dictionary<string, AngleSharp.Dom.IElement> Spokes(IRenderedComponent<SkinPlane> cut) =>
        cut.FindAll("path.spoke:not(.out):not(.back)").Where(s => s.GetAttribute("data-of") is not null).ToDictionary(s => s.GetAttribute("data-of")!);

    /// <summary>A step or merge of a task has no line of its own: the flow arrows go out of the task and back into it.</summary>
    private bool IsFlowPart(WorldNode node) =>
        node.Kind is NodeKind.Agent or NodeKind.Check or NodeKind.Gate or NodeKind.Merge && node.Parent is { } p && World.World.Find(p)!.Kind == NodeKind.Task;

    private async Task<IRenderedComponent<SkinPlane>> Drawn(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, World.Repositories[0].Key);
        return cut;
    }

    [Theory]
    [InlineData("three-repositories")]
    [InlineData("sixty-finished")]
    [InlineData("concept")]
    [InlineData("plans")]
    public async Task Every_mark_of_the_top_but_the_centre_has_a_line_from_the_edge_of_what_it_sits_inside_to_its_own_edge(string scene)
    {
        var cut = await Drawn(scene);
        var layout = cut.Instance.Layout;
        var spokes = Spokes(cut);
        var marks = Marks(cut);

        Assert.NotEmpty(marks);
        foreach (var (id, _) in marks)
        {
            var node = World.World.Find(id)!;
            if (node.Kind == NodeKind.Repository)
            {
                Assert.DoesNotContain(id, spokes.Keys);
                continue;
            }

            if (node.Kind == NodeKind.Desk)
            {
                Assert.DoesNotContain(id, spokes.Keys);
                continue;
            }

            if (IsFlowPart(node))
            {
                Assert.DoesNotContain(id, spokes.Keys);
                continue;
            }

            var line = Spoke.Match(spokes[id].GetAttribute("d")!);
            Assert.True(line.Success, $"{id}: {spokes[id].GetAttribute("d")}");
            var (parent, child) = (layout.Find(node.Parent!)!, layout.Find(id)!);
            Assert.Equal(parent.R, Math.Sqrt(Math.Pow(Number(line, "x1") - parent.X, 2) + Math.Pow(Number(line, "y1") - parent.Y, 2)), 0.1);
            Assert.Equal(child.R, Math.Sqrt(Math.Pow(Number(line, "x2") - child.X, 2) + Math.Pow(Number(line, "y2") - child.Y, 2)), 0.1);
        }

        var earlier = cut.Instance.Layout.Regions.Count(r => r.Earlier is not null);
        Assert.Equal(marks.Count(m => World.World.Find(m.Key)!.Kind is not (NodeKind.Repository or NodeKind.Desk) && !IsFlowPart(World.World.Find(m.Key)!)), spokes.Count);
        Assert.DoesNotContain(cut.FindAll("path.spoke"), x => x.GetAttribute("data-of") is { } of && World.World.Find(of)!.Kind == NodeKind.Desk);
        Assert.Equal(spokes.Count + earlier, cut.FindAll("path.spoke:not(.out):not(.back)").Count);
    }

    [Theory]
    [InlineData("review-loop")]
    [InlineData("three-repositories")]
    [InlineData("plans")]
    public async Task In_a_scene_nothing_has_a_line_to_what_holds_it_and_the_only_lines_are_the_flow_in_and_out(string scene)
    {
        var cut = await Drawn(scene);
        var holders = InScene.Holders(World.World);

        Assert.NotEmpty(holders);
        foreach (var scope in holders)
        {
            Enter(cut, scope);

            Assert.NotEmpty(Marks(cut));
            Assert.Empty(Spokes(cut));
            Assert.Empty(cut.FindAll("path.spoke:not(.out):not(.back)"));
            Assert.All(cut.FindAll("path.spoke"), line => Assert.Contains(line.GetAttribute("data-of")!, Marks(cut).Keys));
        }
    }

    [Fact]
    public async Task A_line_is_neither_named_nor_focusable_nor_a_link_and_is_given_to_the_stylesheet_as_well()
    {
        var cut = await Drawn("three-repositories");

        void AssertPlain()
        {
            var spokes = cut.FindAll("path.spoke");

            Assert.NotEmpty(spokes);
            Assert.All(spokes, s =>
            {
                Assert.Equal("true", s.GetAttribute("aria-hidden"));
                Assert.All(new[] { "role", "aria-label", "tabindex", "title" }, a => Assert.False(s.HasAttribute(a), $"a line has {a}"));
                Assert.DoesNotContain("link", s.ClassList);
                Assert.Equal($"d: path('{s.GetAttribute("d")}')", s.GetAttribute("style"));
            });
            Assert.Empty(cut.FindAll("path.spoke title"));
        }

        AssertPlain();
        Enter(cut, World.World.Nodes.First(n => n.Kind == NodeKind.Task && World.World.Children(n.Id).Any(PlaneLayout.IsFlow)).Id);
        Assert.NotEmpty(cut.FindAll("path.spoke.out"));
        AssertPlain();
        Assert.Matches(@"\.spoke\b[^{]*\{[^}]*pointer-events:\s*none", Sources.Wwwroot("salon.css"));
    }

    [Fact]
    public async Task The_line_to_the_earlier_mark_is_hidden_from_the_spoken_page_too()
    {
        var cut = await Drawn("sixty-finished");

        var earlier = cut.FindAll("path.spoke").Where(x => x.GetAttribute("data-of") is null).ToList();

        var line = Assert.Single(earlier);
        Assert.Equal("true", line.GetAttribute("aria-hidden"));
        Assert.All(new[] { "role", "aria-label", "tabindex", "title" }, a => Assert.False(line.HasAttribute(a)));
        Assert.Equal($"d: path('{line.GetAttribute("d")}')", line.GetAttribute("style"));
    }

    [Fact]
    public async Task Pressing_on_a_line_changes_no_selection()
    {
        var cut = await Drawn("three-repositories");

        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task);
        await cut.InvokeAsync(() => Session.Select(task.Id));

        Assert.Throws<Bunit.MissingEventHandlerException>(() => cut.Find("path.spoke").Click());

        Assert.Equal(task.Id, Session.Selected);
    }

    [Fact]
    public async Task The_mark_for_the_tasks_behind_earlier_has_a_line_from_the_centre()
    {
        var cut = await Drawn("sixty-finished");
        var region = cut.Instance.Layout.Regions.Single();
        var centre = cut.Instance.Layout.Find("demo")!;

        var small = cut.FindAll("path.spoke.small").Where(s => s.GetAttribute("data-of") is null).ToList();

        var line = Spoke.Match(Assert.Single(small).GetAttribute("d")!);
        Assert.Equal(centre.R, Math.Sqrt(Math.Pow(Number(line, "x1") - centre.X, 2) + Math.Pow(Number(line, "y1") - centre.Y, 2)), 0.1);
        Assert.Equal(region.Earlier!.R, Math.Sqrt(Math.Pow(Number(line, "x2") - region.Earlier.X, 2) + Math.Pow(Number(line, "y2") - region.Earlier.Y, 2)), 0.1);
    }
}

public class PlaneByStateNotZoomTests : PlaneContext
{
    [Fact]
    public void Nothing_in_Plane_reads_a_zoom_band()
    {
        var files = Sources.Plane().ToList();

        Assert.Contains(files, f => f.Name == "Plane.razor");
        Assert.All(files, f =>
        {
            Assert.DoesNotMatch(@"ZoomBand|\bBand\b|NearFrom|MiddleFrom|\bFar\b", f.Text);
            Assert.DoesNotContain("zoom >", f.Text);
            if (f.Name != "Plane.razor")
            {
                Assert.DoesNotContain("zoom <", f.Text);
            }
        });
        var plane = files.Single(f => f.Name == "Plane.razor").Text;
        var drawn = plane[..plane.IndexOf("@code", StringComparison.Ordinal)];
        Assert.DoesNotContain("zoom", drawn, StringComparison.OrdinalIgnoreCase);
        var code = string.Join('\n', plane.Split('\n').Where(l => !l.TrimStart().StartsWith("///", StringComparison.Ordinal)));
        Assert.Single(Regex.Matches(code, @"zoom <"));
        Assert.Contains("var zoomedOut = zoom < _zoom - 0.0001;", code);
        Assert.Equal(3, Regex.Matches(code, @"\bzoom\b").Count);
        Assert.Contains("public void ViewSettled(double x, double y, double width, double height, double zoom, bool byWheel = false, int passage = -1)", plane);
    }

    [Fact]
    public async Task What_is_drawn_is_the_same_at_every_zoom_the_module_reports()
    {
        Open("three-repositories");
        var cut = RenderPlane();

        foreach (var selected in new[] { null, FirstOf(World.World, NodeKind.Task, n => n.Live).Id })
        {
            Enter(cut, selected);
            await Settle(cut, 1, 0, 0);
            var at = cut.Find(".plane-view").InnerHtml;
            Assert.Contains("mark", at);

            foreach (var zoom in new[] { 0.05, 0.29, 0.31, 0.7, 2 })
            {
                await Settle(cut, zoom, 0, 0);

                Assert.Equal(at, cut.Find(".plane-view").InnerHtml);
            }
        }
    }
}

public class PlaneFitTests : PlaneContext
{
    private IRenderedComponent<SkinPlane> Live(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);
        return cut;
    }

    private void Choose(IRenderedComponent<SkinPlane> cut, string id)
    {
        Session.Select(id);
        cut.Render(p => p.Add(x => x.World, World.World));
    }

    [Theory]
    [InlineData("atlas")]
    [InlineData("garden")]
    public void Selecting_a_repository_asks_the_script_to_fit_its_region(string repository)
    {
        var cut = Live("three-repositories");

        Choose(cut, repository);

        cut.WaitForAssertion(() => Assert.Single(Script.Of("moveTo")));
        Assert.Equal(cut.Instance.Layout.RegionOf(repository)!.Box, Script.Of("moveTo").Single()[1]);
    }

    [Fact]
    public void Selecting_a_desk_asks_the_script_to_fit_its_repositorys_region()
    {
        var cut = Live("three-repositories");

        Choose(cut, WorldView.DeskNodeId("atlas"));

        cut.WaitForAssertion(() => Assert.Single(Script.Of("moveTo")));
        Assert.Equal(cut.Instance.Layout.RegionOf("atlas")!.Box, Script.Of("moveTo").Single()[1]);
    }

    [Fact]
    public void Selecting_a_task_shows_the_script_its_scene_with_every_part_in_it()
    {
        var cut = Live("three-repositories");
        var task = World.World.Nodes.First(n => n is { Kind: NodeKind.Task, Live: true } && World.World.Children(n.Id).Count() > 1);

        Choose(cut, task.Id);

        cut.WaitForAssertion(() => Assert.Equal(1, Passage(cut).Number));
        Assert.Empty(Script.Of("moveTo"));
        var box = Assert.NotNull(Passage(cut).To);
        var layout = cut.Instance.Layout;
        Assert.Equal(task.Id, layout.Scope);
        AssertShowsScene(box, layout);
        Assert.All(World.World.Children(task.Id), part =>
        {
            var mark = layout.Find(part.Id)!;
            Assert.True(box.Holds(mark.X - mark.R, mark.Y - mark.R) && box.Holds(mark.X + mark.R, mark.Y + mark.R), $"{part.Id} is outside the box asked for");
        });
    }

    [Fact]
    public async Task Selecting_a_part_shows_its_tasks_scene_and_in_that_scene_one_in_view_asks_for_nothing_and_one_out_of_view_asks_for_the_scene()
    {
        var cut = Live("three-repositories");
        var part = World.World.Nodes.First(n => n.Kind == NodeKind.Agent && World.World.Find(n.Parent!)!.Live && n.Repository == "demo");
        var other = World.World.Children(part.Parent).First(n => n.Id != part.Id);
        await SettleOver(cut, 0.1);

        await cut.InvokeAsync(() => Choose(cut, part.Id));

        Assert.Equal(part.Parent, cut.Instance.Layout.Scope);
        Assert.NotNull(cut.Instance.Layout.Find(part.Id));
        cut.WaitForAssertion(() => Assert.Equal(1, Passage(cut).Number));
        AssertShowsScene(Passage(cut).To, cut.Instance.Layout);
        Assert.Empty(Script.Of("moveTo"));

        await SettleOver(cut, 0.5);
        await cut.InvokeAsync(() => Choose(cut, other.Id));
        Assert.Empty(Script.Of("moveTo"));

        await cut.InvokeAsync(() => cut.Instance.ViewSettled(-5000, -5000, 100, 100, 2));
        await cut.InvokeAsync(() => Choose(cut, part.Id));

        cut.WaitForAssertion(() => Assert.Equal(SkinPlane.Frame(cut.Instance.Layout.Picture), Assert.Single(Script.Of("moveTo"))[1]));
        Assert.Equal(1, Passage(cut).Number);
    }

    [Fact]
    public void The_script_is_started_with_the_grids_step_and_the_furthest_zoom()
    {
        var cut = Live("three-repositories");

        var options = Assert.Single(Script.Of("start"))[2]!;

        Assert.Equal(100d, options.GetType().GetProperty("grid")!.GetValue(options));
        Assert.Equal(2d, options.GetType().GetProperty("maxZoom")!.GetValue(options));
        Assert.NotNull(cut.Instance);
    }

    [Fact]
    public void Selecting_a_task_after_another_lays_the_plane_out_again_and_shows_the_new_ones_scene()
    {
        var cut = Live("thirty-live");
        var tasks = World.World.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true, Repository: "demo" }).Take(2).ToList();

        Choose(cut, tasks[0].Id);
        cut.WaitForAssertion(() => Assert.Equal(1, Passage(cut).Number));
        Assert.Equal(tasks[0].Id, cut.Instance.Layout.Scope);
        Assert.NotNull(cut.Instance.Layout.Find(World.World.Children(tasks[0].Id).First().Id));
        Choose(cut, tasks[1].Id);
        cut.WaitForAssertion(() => Assert.Equal(2, Passage(cut).Number));

        Assert.Equal(tasks[1].Id, cut.Instance.Layout.Scope);
        AssertShowsScene(Passage(cut).To, cut.Instance.Layout);
        Assert.NotNull(cut.Instance.Layout.Find(World.World.Children(tasks[1].Id).First().Id));
        Assert.Null(cut.Instance.Layout.Find(World.World.Children(tasks[0].Id).First().Id));
        Assert.Empty(Script.Of("moveTo"));
    }
}

public class PlaneLabelTests : PlaneContext
{
    private async Task<IRenderedComponent<SkinPlane>> Drawn(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, World.Repositories[0].Key);
        return cut;
    }

    private static string? LabelOf(AngleSharp.Dom.IElement mark) => mark.QuerySelector(":scope > text.label")?.TextContent;

    [Fact]
    public async Task A_desk_is_labelled_Desk_and_a_repository_with_a_desk_has_no_mark_of_its_own()
    {
        var cut = await Drawn("three-repositories");

        var desks = cut.FindAll(".mark.desk");

        Assert.Equal(3, desks.Count);
        Assert.All(desks, d => Assert.Equal("Desk", LabelOf(d)));
        Assert.Empty(cut.FindAll(".mark.repository"));
    }

    [Fact]
    public async Task A_repository_with_no_desk_of_the_scenes_making_has_the_plain_desk_and_no_mark_of_its_own()
    {
        var cut = await Drawn("quiet-task");

        var mark = Assert.Single(cut.FindAll(".mark.desk"));

        Assert.Equal("Desk", LabelOf(mark));
        Assert.Empty(cut.FindAll(".mark.repository"));
    }

    [Fact]
    public async Task A_tasks_label_is_its_name_under_its_mark_and_a_small_finished_task_has_none()
    {
        var cut = await Drawn("sixty-finished");
        var layout = cut.Instance.Layout;

        var tasks = Marks(cut).Where(m => Kind(m.Value) == "task").ToList();

        Assert.Contains(tasks, t => World.World.Find(t.Key)!.Live);
        Assert.Contains(tasks, t => !World.World.Find(t.Key)!.Live);
        Assert.All(tasks, t =>
        {
            var node = World.World.Find(t.Key)!;
            var mark = layout.Find(t.Key)!;
            var label = t.Value.QuerySelector(":scope > text.label");
            if (node.Live)
            {
                // Under a ring the label stands clear of it.
                var ring = World.World.Children(t.Key).Any(PlaneLayout.IsFlow);
                Assert.Equal(ring, t.Value.QuerySelector(".held") is not null);
                Assert.Equal(Format.Cut(node.Label, 20), label!.TextContent);
                Assert.Equal(PlaneIcons.N(ring ? mark.R + Math.Max(4, mark.R * 0.11) + 14 : mark.R + 8), label.GetAttribute("y"));
                Assert.Null(label.GetAttribute("x"));
            }
            else
            {
                Assert.Null(label);
            }
        });
    }

    [Fact]
    public async Task A_task_shows_its_icon_or_else_its_state_glyph_inside_and_no_label_inside()
    {
        var cut = await Drawn("three-repositories");

        var tasks = cut.FindAll(".mark.task");

        Assert.NotEmpty(tasks);
        Assert.All(tasks, t =>
        {
            var node = World.World.Find(NodeId(t))!;
            var glyph = t.QuerySelector(":scope > path.glyph.state");
            var icon = t.QuerySelector(":scope > text.icon");
            if (node.Icon is null)
            {
                Assert.Equal(PlaneIcons.Sign(node.State).Path, glyph!.GetAttribute("d"));
                Assert.Null(icon);
            }
            else
            {
                Assert.Null(glyph);
                Assert.Equal(node.Icon, icon!.TextContent);
            }

            Assert.All(t.QuerySelectorAll(":scope > text"), x => Assert.Contains(x.ClassName, new[] { "label", "icon" }));
        });
    }

    [Fact]
    public async Task The_count_of_what_waits_on_the_human_is_on_the_centre_mark()
    {
        var cut = await Drawn("three-repositories");

        var waiting = cut.FindAll(".mark.desk").ToDictionary(d => NodeId(d), d => d.QuerySelector(".waiting-count text")?.TextContent);

        Assert.Equal(
            World.World.Nodes.Where(n => n.Kind == NodeKind.Desk).ToDictionary(d => d.Id, d => World.World.Children(d.Repository).Count(n => n.WaitsOnHuman) is var c and > 0 ? c.ToString(CultureInfo.InvariantCulture) : null),
            waiting);
        Assert.Contains(waiting.Values, v => v is not null);
        Assert.All(cut.FindAll(".mark.task"), t => Assert.Null(t.QuerySelector(".waiting-count")));
    }
}

public class PlaneScriptSecondPassTests
{
    private static readonly string Script = Sources.Wwwroot("plane.js");

    [Fact]
    public void The_grid_is_drawn_from_the_view_by_the_background_it_moves_with_the_view_and_steps_to_coarser_lines()
    {
        var apply = Sources.Block(Script, "const apply = () =>");

        Assert.Contains("element.style.backgroundPosition = `${-state.x * state.zoom}px ${-state.y * state.zoom}px`", apply);
        Assert.Contains("let cell = state.grid * state.zoom", apply);
        Assert.Contains("while (cell > 0 && cell < 24)", apply);
        Assert.Contains("cell *= 5", apply);
        Assert.Contains("element.style.backgroundSize = `${cell}px ${cell}px`", apply);
        Assert.Contains("element.classList.toggle('far', state.zoom < FAR)", apply);
        Assert.Contains("const FAR = 0.3", Script);
        Assert.Contains("grid: options.grid > 0 ? options.grid : 100", Script);
    }

    [Fact]
    public void A_glide_moves_the_centre_and_the_zoom_together_a_frame_at_a_time_and_a_new_one_stops_the_last()
    {
        var glide = Sources.Block(Script, "const glide = (cx, cy, zoom, free) =>");

        Assert.StartsWith("const glide", glide);
        Assert.Contains("halt();", glide);
        Assert.Contains("requestAnimationFrame(step)", glide);
        Assert.Contains("performance.now()", glide);
        Assert.Contains("Math.pow(to.zoom / from.zoom, e)", glide);
        Assert.Contains("(free && t < 1 ? put : set)(from.cx + (to.cx - from.cx) * e - w / z / 2, from.cy + (to.cy - from.cy) * e - h / z / 2, z)", glide);
        Assert.Contains("const GLIDE = 450", Script);
        Assert.Contains("cancelAnimationFrame(state.frame)", Sources.Block(Script, "const halt = () =>"));
        Assert.Contains("halt();", Sources.Block(Script, "state.onDown = (e) =>"));
        Assert.Contains("state.fit(box, true)", Sources.Block(Script, "export function moveTo"));
        Assert.DoesNotContain("transition", Script);
        Assert.DoesNotContain("gliding", Script);
    }

    [Fact]
    public void The_wheel_sets_where_the_zoom_is_going_and_the_view_closes_a_share_of_the_way_each_frame()
    {
        var wheel = Sources.Block(Script, "state.onWheel = (e) =>");

        Assert.Contains("const aim = state.wheel ? state.wheel.zoom : state.zoom", wheel);
        Assert.Contains("clamp(aim * Math.exp(-turn * 0.0015), minZoom(), state.maxZoom)", wheel);
        Assert.Contains("state.wheel = { zoom, about }", wheel);
        Assert.Contains("const left = Math.log(wheel.zoom / state.zoom)", wheel);
        Assert.Contains("wheel.about(state.zoom * Math.exp(left * 0.3))", wheel);
        Assert.Contains("requestAnimationFrame(step)", wheel);
        Assert.Contains("e.deltaMode === 1", wheel);
    }

    [Fact]
    public void Reduced_motion_is_asked_of_the_browser_and_makes_a_glide_and_a_wheel_turn_arrive_at_once()
    {
        Assert.Contains("window.matchMedia('(prefers-reduced-motion: reduce)')", Script);

        var glide = Sources.Block(Script, "const glide = (cx, cy, zoom, free) =>");
        var stillInGlide = glide[glide.IndexOf("if (still.matches)", StringComparison.Ordinal)..];
        stillInGlide = stillInGlide[..stillInGlide.IndexOf("return;", StringComparison.Ordinal)];
        Assert.Contains("set(to.cx - w / to.zoom / 2, to.cy - h / to.zoom / 2, to.zoom)", stillInGlide);
        Assert.DoesNotContain("requestAnimationFrame", stillInGlide);

        var wheel = Sources.Block(Script, "state.onWheel = (e) =>");
        var stillInWheel = wheel[wheel.IndexOf("if (still.matches)", StringComparison.Ordinal)..];
        stillInWheel = stillInWheel[..stillInWheel.IndexOf("return;", StringComparison.Ordinal)];
        Assert.Contains("about(zoom)", stillInWheel);
        Assert.DoesNotContain("requestAnimationFrame", stillInWheel);
    }

    [Fact]
    public void A_change_of_scene_is_taken_from_the_passage_written_on_the_group_once_for_each_number_and_no_longer_asked_for_by_a_call()
    {
        var pass = Sources.Block(Script, "const pass = () =>");
        var flat = Regex.Replace(pass, @"\s+", " ");

        Assert.Contains("state.passing = new MutationObserver(pass);", Script);
        Assert.Contains("state.passing.observe(group, { attributes: true, attributeFilter: ['data-passage'] });", Script);
        Assert.Contains("state.passing.disconnect();", Sources.Block(Script, "export function stop"));
        Assert.Contains("const [number, bounds, to, was, now] = (group.dataset.passage ?? '').split('|');", pass);
        Assert.Contains("if (!to || Number(number) === state.passage) { return; }", flat);
        Assert.Contains("const [x, y, width, height] = text.split(',').map(Number);", pass);
        Assert.Contains("state.passage = Number(number);", pass);
        Assert.Contains("state.bounds = box(bounds);", pass);
        Assert.Contains("halt();", pass);
        Assert.Contains("clearTimeout(state.settle);", pass);
        Assert.Contains("state.byWheel = false;", pass);
        Assert.True(pass.IndexOf("state.bounds = box(bounds);", StringComparison.Ordinal) < pass.IndexOf("state.fit(", StringComparison.Ordinal), "the view is fitted before the picture's size is known");
        Assert.DoesNotContain("export function show", Script);
        Assert.DoesNotContain("state.told", Script);
    }

    [Fact]
    public void Going_in_or_out_the_new_scene_is_put_with_its_box_where_the_old_one_was_on_the_screen_and_the_view_glides_free_from_there()
    {
        var pass = Sources.Block(Script, "const pass = () =>");
        var moving = Sources.Block(pass, "if (was && now && sized() && !still.matches)");
        var put = Sources.Block(Script, "const put = (x, y, zoom) =>");
        var fit = Sources.Block(Script, "state.fit = (box, moving, free) =>");

        Assert.Contains("const a = box(was), b = box(now);", moving);
        Assert.Contains("const zoom = state.zoom * a.width / b.width;", moving);
        Assert.Contains("const sx = (a.x + a.width / 2 - state.x) * state.zoom, sy = (a.y + a.height / 2 - state.y) * state.zoom;", moving);
        Assert.Contains("put(b.x + b.width / 2 - sx / zoom, b.y + b.height / 2 - sy / zoom, zoom);", moving);
        Assert.Contains("state.fit(box(to), true, true);", moving);
        Assert.True(moving.IndexOf("put(", StringComparison.Ordinal) < moving.IndexOf("state.fit(", StringComparison.Ordinal));
        Assert.DoesNotContain("settle()", moving);

        // The view is put as told, outside the limits a set keeps it to.
        Assert.Contains("state.x = x;", put);
        Assert.Contains("state.y = y;", put);
        Assert.Contains("state.zoom = zoom;", put);
        Assert.Contains("apply();", put);
        Assert.DoesNotContain("clamp", put);
        Assert.DoesNotContain("sized", put);
        Assert.Contains("glide(box.x + box.width / 2, box.y + box.height / 2, zoom, free);", fit);
    }

    [Fact]
    public void A_free_glide_is_held_to_the_limits_only_where_it_ends_and_no_other_glide_is_free()
    {
        var glide = Sources.Block(Script, "const glide = (cx, cy, zoom, free) =>");

        Assert.Contains("(free && t < 1 ? put : set)(", glide);
        Assert.Contains("const to = { cx, cy, zoom: clamp(zoom, minZoom(), state.maxZoom) };", glide);
        Assert.Contains("state.fit(box, true);", Sources.Block(Script, "export function moveTo"));
        Assert.Single(Regex.Matches(Script, @"state\.fit\([^)]*\)?, true, true\)"));
    }

    [Fact]
    public void A_passage_with_no_boxes_or_with_reduced_motion_or_before_the_element_has_a_size_is_a_cut()
    {
        var pass = Sources.Block(Script, "const pass = () =>");
        var moving = Sources.Block(pass, "if (was && now && sized() && !still.matches)");
        var cut = Regex.Replace(pass[(pass.IndexOf(moving, StringComparison.Ordinal) + moving.Length)..], @"\s+", " ");

        Assert.StartsWith(" else { state.fit(box(to)); settle(); }", cut);
        Assert.DoesNotContain("glide", cut);
        Assert.DoesNotContain("requestAnimationFrame", pass);
    }

    [Fact]
    public void The_module_starts_with_the_number_of_the_passage_written_and_reports_it_with_the_view()
    {
        Assert.Contains("passage: Number((group.dataset.passage ?? '').split('|')[0]) || 0,", Script);
        Assert.Contains("byWheel, state.passage);", Sources.Block(Script, "const report = () =>"));
    }

    [Fact]
    public void A_wheel_turn_whose_zoom_does_not_change_ends_the_turn()
    {
        var wheel = Regex.Replace(Sources.Block(Script, "state.onWheel = (e) =>"), @"\s+", " ");

        Assert.Contains("const before = state.zoom; wheel.about(state.zoom * Math.exp(left * 0.3)); if (state.zoom === before) { state.wheel = null; state.frame = 0; settle(); return; } state.frame = requestAnimationFrame(step);", wheel);
    }

    [Fact]
    public void A_press_that_stops_a_running_frame_holds_the_view_to_its_limits_and_reports_where_it_is_at_once()
    {
        var down = Regex.Replace(Regex.Replace(Sources.Block(Script, "state.onDown = (e) =>"), @"//[^
]*", ""), @"\s+", " ");

        Assert.Contains("if (state.frame) { halt(); set(state.x, state.y, state.zoom); report(); }", down);
        Assert.DoesNotContain("settle()", down);
        Assert.True(down.IndexOf("report();", StringComparison.Ordinal) < down.IndexOf("state.drag = {", StringComparison.Ordinal));
    }

    [Fact]
    public void Stopping_cancels_a_glide_in_flight()
    {
        var stop = Sources.Block(Script, "export function stop");

        Assert.Contains("state.halt()", stop);
    }
}

public class PlaneAroundTests : PlaneContext
{
    private static readonly string Css = Sources.Wwwroot("salon.css");

    private static string Rule(string selector) => Regex.Match(Css, @"(?m)^" + Regex.Escape(selector) + @" \{(?<body>[^}]*)\}").Groups["body"].Value;

    [Fact]
    public void The_plane_has_a_background_darker_than_the_page_and_a_grid_of_lines_on_it()
    {
        var plane = Rule(".plane");

        Assert.Contains("background-color: var(--plane)", plane);
        Assert.Contains("linear-gradient(var(--plane-line) 1px, transparent 1px)", plane);
        Assert.Contains("linear-gradient(90deg, var(--plane-line) 1px, transparent 1px)", plane);
        Assert.Matches(@"--plane: #0[0-9a-f]{5};\s+--plane-line: #1[0-9a-f]{5};", Css);
    }

    [Fact]
    public void Labels_are_hidden_by_the_stylesheet_when_far_out_and_the_centres_keep_theirs()
    {
        Assert.Contains("display: none", Rule(".plane.far .mark .label"));
        Assert.Contains("display: block", Rule(".plane.far .mark.desk .label, .plane.far .mark.repository .label"));
    }

    [Fact]
    public void The_column_is_about_twice_as_wide_as_before_and_wider_still_when_widened()
    {
        var column = Rule(".column");
        var wide = Rule(".world.wide .column");

        Assert.Contains("width: clamp(22rem, 48vw, 50rem)", column);
        Assert.DoesNotContain("24rem", column);
        Assert.Contains("width: min(76rem, 68vw)", wide);
        double Number(string text, string pattern) => double.Parse(Regex.Match(text, pattern).Groups[1].Value, CultureInfo.InvariantCulture);
        var (narrowMax, narrowShare) = (Number(column, @"clamp\([\d.]+rem, [\d.]+vw, ([\d.]+)rem\)"), Number(column, @"clamp\([\d.]+rem, ([\d.]+)vw"));
        var (wideMax, wideShare) = (Number(wide, @"min\(([\d.]+)rem"), Number(wide, @"min\([\d.]+rem, ([\d.]+)vw"));
        Assert.True(narrowMax >= 2 * 24, "its widest is at least twice the old 24rem");
        Assert.True(narrowShare >= 45, "it is about half the window");
        Assert.True(wideMax > narrowMax && wideShare > narrowShare, "wider still when widened");
    }

    [Fact]
    public async Task The_skins_switch_is_a_menu_that_names_the_current_skin_and_lists_every_skin()
    {
        Open("three-repositories");
        var task = FirstOf(World.World, NodeKind.Task, n => n.Live);
        var plane = RenderPage();
        var list = RenderList();

        Assert.Equal("Plane", plane.Find("nav.skins details > summary").TextContent);
        Assert.Equal("Plane", plane.Find("nav.skins summary b").TextContent);
        Assert.Equal("List", list.Find("nav.skins details > summary").TextContent);
        Assert.Equal(Skins.All.Select(s => s.Label), plane.FindAll("nav.skins details > ul > li > a").Select(a => a.TextContent));
        Assert.Equal(Skins.All.Count, plane.FindAll("nav.skins ul li").Count);
        Assert.Equal(["active", ""], plane.FindAll("nav.skins li a").Select(a => a.GetAttribute("class")));
        Assert.Equal(["", "active"], list.FindAll("nav.skins li a").Select(a => a.GetAttribute("class")));
        Assert.Equal(["page", null], plane.FindAll("nav.skins li a").Select(a => a.GetAttribute("aria-current")));

        await list.InvokeAsync(() => Session.Select(task.Id));

        var expected = Skins.All.Select(s => $"{s.Address}?at={Uri.EscapeDataString(task.Id)}").ToList();
        list.WaitForAssertion(() => Assert.Equal(expected, list.FindAll("nav.skins li a").Select(a => a.GetAttribute("href"))));
        Assert.DoesNotContain(plane.FindAll("nav.skins a"), a => a.GetAttribute("href") is null);
    }

    [Fact]
    public void The_skins_stylesheet_makes_a_menu_of_it()
    {
        Assert.Contains("list-style: none", Rule(".skins summary"));
        Assert.Contains("position: absolute", Rule(".skins ul"));
        Assert.DoesNotContain("border-radius: 999px", Rule(".skins"));
    }
}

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

        Assert.StartsWith("The repository's agent.", Column(cut).QuerySelector(".column-head button.about")!.GetAttribute("data-tip"));
        Assert.Equal("Idle.", Column(cut).QuerySelector(".doing")!.TextContent);
        Assert.Equal(
            new Dictionary<string, string>
            {
                ["Running"] = held.Count(n => n.Kind == NodeKind.Task && n.Live && !n.WaitsOnHuman).ToString(CultureInfo.InvariantCulture),
                ["Finished"] = held.Count(n => n.Kind == NodeKind.Task && !n.Live).ToString(CultureInfo.InvariantCulture),
                ["Boards"] = held.Count(n => n.Kind == NodeKind.Board).ToString(CultureInfo.InvariantCulture),
            },
            Facts(cut));
        Assert.True(held.Count(n => n.Kind == NodeKind.Task && n.WaitsOnHuman) > 0);
        Assert.True(held.Count(n => n.Kind == NodeKind.Task && !n.Live) > 0);
    }

    [Fact]
    public void The_facts_have_no_repository_row_because_the_crumb_above_names_it()
    {
        var cut = Selected("three-repositories", "demo/@desk");

        Assert.DoesNotContain("Repository", Facts(cut).Keys);
        Assert.Empty(Column(cut).QuerySelectorAll("dl.desk-facts button"));
        cut.Find("nav.column-crumbs li button").Click();

        Assert.Equal("demo", Session.Selected);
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
        buttons[0].Click();
        Assert.Equal(waiting[0].Id, Session.Selected);
    }

    [Fact]
    public void A_desk_with_nothing_waiting_lists_nobody_and_counts_zero()
    {
        var cut = Selected("swarm", "demo/@desk");

        Assert.Empty(Column(cut).QuerySelectorAll("ul.waiting-list"));
        Assert.DoesNotContain("Waiting on you", Column(cut).TextContent);
    }
}

public class DeskColumnCountsTests : PlaneContext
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

    private static Dictionary<string, string> Facts(IRenderedComponent<TasksPage> cut) =>
        cut.Find("aside.column").QuerySelectorAll("dl.desk-facts > div").ToDictionary(d => d.QuerySelector("dt")!.TextContent, d => d.QuerySelector("dd")!.TextContent);

    [Fact]
    public void The_counts_of_a_known_scene_are_these_numbers()
    {
        var cut = Selected("three-repositories", "demo/@desk");

        Assert.Equal(
            new Dictionary<string, string> { ["Running"] = "2", ["Finished"] = "2", ["Boards"] = "0" },
            Facts(cut));
        Assert.Equal(["Waiting on you 1"], cut.FindAll("aside.column h3").Select(h => h.TextContent).Where(t => t.StartsWith("Waiting on you", StringComparison.Ordinal)));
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

public class PlaneLinkFollowTests : PlaneContext
{
    [Fact]
    public async Task A_selected_link_that_is_in_view_asks_the_module_for_nothing_and_one_out_of_view_asks_for_where_it_starts()
    {
        Open("swarm");
        var cut = RenderPlane();
        cut.WaitForState(() => cut.FindAll(".mark").Count > 0);
        var link = World.World.Links.First(l => World.World.Find(l.From)!.Parent is { } task && task == World.World.Find(l.To)!.Parent && World.World.Find(task)!.Kind == NodeKind.Task);
        var within = World.World.Find(link.From)!.Parent!;
        Enter(cut, within);
        await SettleOver(cut, 0.1);
        Assert.NotNull(cut.Instance.Layout.Find(link.From));
        Assert.NotNull(cut.Instance.Layout.Find(link.To));

        Enter(cut, link.Id);

        Assert.NotNull(Session.SelectedLink);
        Assert.Empty(Script.Of("moveTo"));

        Enter(cut, within);
        await cut.InvokeAsync(() => cut.Instance.ViewSettled(-9000, -9000, 100, 100, 2));
        Enter(cut, link.Id);

        cut.WaitForAssertion(() => Assert.Single(Script.Of("moveTo")));
        Assert.Equal(SkinPlane.Frame(cut.Instance.Layout.Picture), Script.Of("moveTo").Single()[1]);
    }
}

public class PlaneKeyboardFollowTests : PlaneContext
{
    private static void Press(IRenderedComponent<SkinPlane> cut, string key) =>
        cut.Find(".plane").KeyDown(new Microsoft.AspNetCore.Components.Web.KeyboardEventArgs { Key = key });

    private static void AssertBoxHolds(Box box, PlaneLayout layout, WorldView world, string task)
    {
        var parts = world.Children(task).ToList();
        Assert.True(parts.Count > 1);
        Assert.All(parts, part =>
        {
            var mark = layout.Find(part.Id)!;
            Assert.True(box.Holds(mark.X - mark.R, mark.Y - mark.R) && box.Holds(mark.X + mark.R, mark.Y + mark.R), $"{part.Id} is outside the box");
        });
    }

    [Fact]
    public async Task Enter_on_a_task_shows_its_scene_and_again_goes_to_its_first_part_and_Escape_shows_the_top_with_focus_on_the_task()
    {
        Open("three-repositories");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var plane = page.FindComponent<SkinPlane>();
        var tasks = World.World.Children("demo").Where(n => n.Kind == NodeKind.Task).ToList();
        var at = tasks.FindIndex(t => t.Live && World.World.Children(t.Id).Count() > 1 && tasks.ElementAtOrDefault(tasks.IndexOf(t) + 1) is { Live: true } next && World.World.Children(next.Id).Count() > 1);
        Assert.True(at >= 0);
        var (a, b) = (tasks[at], tasks[at + 1]);
        await page.InvokeAsync(() => Session.Select(a.Id));
        Press(plane, "Escape");
        Assert.Null(Session.Selected);
        Assert.Equal(a.Id, Session.Focus);
        page.WaitForAssertion(() => Assert.Null(plane.Instance.Layout.Scope));
        await page.InvokeAsync(() => plane.Instance.ViewSettled(-9000, -9000, 100, 100, 2));
        lock (Script.Calls)
        {
            Script.Calls.Clear();
        }

        var passages = Passage(page).Number;

        Press(plane, "ArrowRight");

        Assert.Equal(b.Id, Session.Focus);
        page.WaitForAssertion(() => Assert.Single(Script.Of("moveTo")));
        Assert.Equal(plane.Instance.Layout.Reach(World.World, b.Id), Script.Of("moveTo").Single()[1]);
        Assert.Null(plane.Instance.Layout.Find(World.World.Children(b.Id).First().Id));
        Assert.Equal(passages, Passage(page).Number);

        Press(plane, "Enter");

        Assert.Equal(b.Id, Session.Selected);
        Assert.Equal(b.Id, Session.Focus);
        page.WaitForAssertion(() => Assert.Equal(passages + 1, Passage(page).Number));
        var layout = plane.Instance.Layout;
        Assert.Equal(b.Id, layout.Scope);
        var box = Assert.NotNull(Passage(page).To);
        AssertShowsScene(box, layout);
        AssertBoxHolds(box, layout, World.World, b.Id);
        Assert.Equal(SkinPlane.BoundId, page.Find(".plane").GetAttribute("aria-activedescendant"));

        Press(plane, "Enter");

        Assert.Equal(Session.Children(b.Id)[0].Id, Session.Focus);
        Assert.Equal(b.Id, Session.Selected);
        page.WaitForAssertion(() => Assert.Equal(2, Script.Of("moveTo").Count()));
        Assert.Equal(SkinPlane.Frame(layout.Picture), Script.Of("moveTo").Last()[1]);

        Press(plane, "Escape");

        Assert.Null(Session.Selected);
        Assert.Equal(b.Id, Session.Focus);
        page.WaitForAssertion(() => Assert.Equal(passages + 2, Passage(page).Number));
        Assert.Null(plane.Instance.Layout.Scope);
        Assert.Null(plane.Instance.Layout.Find(World.World.Children(b.Id).First().Id));
        AssertSame(plane.Instance.Layout.RegionOf("demo")!.Box, Passage(page).To);
        Assert.Equal(2, Script.Of("moveTo").Count());
    }
}
