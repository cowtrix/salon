using System.Globalization;
using Bunit;
using Microsoft.AspNetCore.Components.Web;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneScenePageTests : PlaneContext
{
    private static double Number(string? text) => double.Parse(text!, CultureInfo.InvariantCulture);

    private static double Far((double X, double Y) point, Mark from) => Math.Sqrt(Math.Pow(point.X - from.X, 2) + Math.Pow(point.Y - from.Y, 2));

    private static List<string> Of(IRenderedComponent<SkinPlane> cut, string selector) => [.. cut.FindAll(selector).Select(s => s.GetAttribute("data-of")!)];

    /// <summary>The states of the pieces of a mark's ring, in the order they are drawn.</summary>
    private static List<string> Ring(AngleSharp.Dom.IElement mark) => [.. mark.QuerySelectorAll(".held").Select(d => d.ClassList.Single(c => c != "held"))];

    private static string? Attribute(AngleSharp.Dom.IElement element, string name) => element.GetAttribute(name) ?? element.GetAttribute(name.ToLowerInvariant());

    /// <summary>
    /// The pieces of a ring as drawn: one for each thing held, each as long as the others, in order along a path
    /// 100 long, none on another, with the gaps between them making up the rest, and all of it outside the mark.
    /// </summary>
    private static void AssertRing(AngleSharp.Dom.IElement mark, double r, int count, string shape)
    {
        var pieces = mark.QuerySelectorAll(".held").ToList();
        Assert.Equal(count, pieces.Count);
        Assert.All(pieces, p => Assert.Equal(shape, p.LocalName));
        Assert.All(pieces, p => Assert.Equal("100", Attribute(p, "pathLength")));
        Assert.Empty(mark.QuerySelectorAll(".held[role], .held title, .held[cx], .held[cy]"));

        var dashes = pieces.Select(p => p.GetAttribute("stroke-dasharray")!.Split(' ').Select(Number).ToArray()).ToList();
        var starts = pieces.Select(p => -Number(p.GetAttribute("stroke-dashoffset"))).ToList();
        Assert.All(dashes, d => Assert.Equal(2, d.Length));
        Assert.All(dashes, d => Assert.True(d[0] > 0, "a piece has no length"));
        Assert.All(dashes, d => Assert.Equal(100, d[0] + d[1], 0.011));
        Assert.Single(dashes.Select(d => d[0]).Distinct());

        // A rect's path begins after its top left corner, so its first piece is set on to the middle of its top.
        var toTop = shape == "rect" ? 70 / (5.6 + (0.6 * Math.PI)) : 0;
        var length = dashes[0][0];
        var gap = (100d / count) - length;
        Assert.Equal(count == 1 ? 0 : Math.Min(3, 100d / count / 3), gap, 0.006);
        for (var i = 0; i < count; i++)
        {
            Assert.Equal((i * 100d / count) + (gap / 2) + toTop, starts[i], 0.011);
            Assert.True(i == 0 || starts[i] >= starts[i - 1] + length - 0.011, $"pieces {i - 1} and {i} of {count} overlap");
        }

        Assert.True(starts[^1] + length <= 100.011 + starts[0], "the last piece runs on over the first");

        var wide = Number(pieces[0].GetAttribute("stroke-width"));
        Assert.All(pieces, p => Assert.Equal(wide, Number(p.GetAttribute("stroke-width"))));
        Assert.True(wide >= 4);
        if (shape == "circle")
        {
            // A circle is drawn from three o'clock: turned a quarter back, the first piece begins at the top.
            Assert.All(pieces, p => Assert.Equal("rotate(-90)", p.GetAttribute("transform")));
            Assert.All(pieces, p => Assert.True(Number(p.GetAttribute("r")) - (wide / 2) > r, "the ring lies on the mark"));
        }
        else
        {
            Assert.All(pieces, p =>
            {
                var (x, y, width, height) = (Number(p.GetAttribute("x")), Number(p.GetAttribute("y")), Number(p.GetAttribute("width")), Number(p.GetAttribute("height")));
                Assert.Equal((x, width), (y, height));
                Assert.Equal(-x, width / 2, 0.011);
                Assert.True(-x - (wide / 2) > r, "the ring lies on the mark");
                Assert.Null(p.GetAttribute("transform"));
            });
        }
    }

    /// <summary>How far a point is from the edge of a bound.</summary>
    private static double FromEdge(Bound bound, (double X, double Y) at)
    {
        var box = bound.Box;
        if (!bound.Square)
        {
            return Math.Abs(Math.Sqrt(Math.Pow(at.X - box.CentreX, 2) + Math.Pow(at.Y - box.CentreY, 2)) - (box.Width / 2));
        }

        var (dx, dy) = (Math.Abs(at.X - box.CentreX) - (box.Width / 2), Math.Abs(at.Y - box.CentreY) - (box.Height / 2));
        return dx > 0 || dy > 0 ? Math.Sqrt(Math.Pow(Math.Max(0, dx), 2) + Math.Pow(Math.Max(0, dy), 2)) : Math.Min(-dx, -dy);
    }

    /// <summary>A line that leaves a mark begins at its edge.</summary>
    private static void AssertAt((double X, double Y) end, Mark mark, string what) =>
        Assert.True(Far(end, mark) >= mark.R - 0.1 && Far(end, mark) <= mark.R + 3.1, $"{what}: an end at {end.X}, {end.Y} is {Far(end, mark):0.0} from {mark.Id}, of radius {mark.R}");

    /// <summary>An arrow into a mark ends just off it, where its head is.</summary>
    private void AssertInto(IRenderedComponent<SkinPlane> cut, (double X, double Y) end, Mark mark, string what) =>
        Assert.True(Math.Abs(Far(end, mark) - Into(cut, mark)) < 0.1, $"{what}: an arrow's end at {end.X}, {end.Y} is {Far(end, mark):0.0} from {mark.Id}, not {Into(cut, mark):0.0}");

    /// <summary>
    /// The lines of a scene as drawn: flow between the proxy of what holds it and its steps or parts, each link
    /// between the marks or proxies of its ends, and no end at the bound's edge or out of the picture.
    /// </summary>
    private void AssertLines(IRenderedComponent<SkinPlane> cut, string what)
    {
        var world = Session.World;
        var layout = cut.Instance.Layout;
        var bound = layout.Bound!;
        var within = world.Find(bound.Id)!;
        var marks = Marks(cut);
        var proxies = Proxies(cut);

        Assert.Equal(layout.Proxies.Select(p => p.Key).Order(StringComparer.Ordinal), proxies.Keys.Order(StringComparer.Ordinal));
        Assert.All(layout.Proxies, p =>
        {
            var drawn = proxies[p.Key];
            var node = world.Find(p.Of)!;
            Assert.Equal(PlaneMark.ProxyId(p.Key), drawn.GetAttribute("id"));
            Assert.Contains("proxy", drawn.ClassList);
            Assert.Contains(node.Kind.ToString().ToLowerInvariant(), drawn.ClassList);
            Assert.Contains(At(p.Mark), drawn.GetAttribute("style"));
            Assert.Equal(Session.SpokenNameOf(node), drawn.GetAttribute("aria-label"));
            Assert.Equal("false", drawn.GetAttribute("aria-pressed"));
            Assert.False(string.IsNullOrWhiteSpace(drawn.QuerySelector(":scope > text.label")?.TextContent), $"{what}: the proxy {p.Key} has no name");
            Assert.Empty(drawn.QuerySelectorAll(".held, .progress"));
        });

        var ins = cut.FindAll("path.spoke.out").ToList();
        var backs = cut.FindAll("path.spoke.back").ToList();
        var joins = cut.FindAll("path.join");
        Assert.Equal(layout.Joins.Select(j => j.Link), joins.Select(l => l.GetAttribute("data-of")));
        Assert.Equal(ins.Count + backs.Count, cut.FindAll("path.spoke").Count);
        if (layout.FlowIn is not { } holder)
        {
            Assert.Empty(ins);
            Assert.Empty(backs);
        }
        else if (within.Kind == NodeKind.Plan)
        {
            var after = world.Links.Where(l => l.Kind is LinkKind.ComesBefore or LinkKind.Holds && world.Find(l.From)!.Parent == within.Id).Select(l => l.To).ToHashSet(StringComparer.Ordinal);
            var steps = world.Children(within.Id).Where(n => n.Kind == NodeKind.PlanStep).ToList();
            Assert.Equal(steps.Where(s => !after.Contains(s.Id)).Select(s => s.Id), ins.Select(l => l.GetAttribute("data-of")));
            Assert.Equal(steps.Where(s => s.Marks.Contains("gate") && layout.FlowOut(s.Id) is not null).Select(s => s.Id), backs.Select(l => l.GetAttribute("data-of")));
            Assert.All(ins, line =>
            {
                AssertAt(Ends(line).From, holder.Mark, what);
                AssertInto(cut, Ends(line).To, layout.Find(line.GetAttribute("data-of")!)!, what);
            });
            Assert.All(backs, line =>
            {
                AssertAt(Ends(line).From, layout.Find(line.GetAttribute("data-of")!)!, what);
                AssertInto(cut, Ends(line).To, layout.FlowOut(line.GetAttribute("data-of")!)!.Mark, what);
            });
        }
        else
        {
            var flow = world.Children(within.Id).Where(PlaneLayout.IsFlow).ToList();
            Assert.Equal([flow[0].Id], ins.Select(l => l.GetAttribute("data-of")));
            Assert.Equal([flow[^1].Id], backs.Select(l => l.GetAttribute("data-of")));
            AssertAt(Ends(ins[0]).From, holder.Mark, what);
            AssertInto(cut, Ends(ins[0]).To, layout.Find(flow[0].Id)!, what);
            AssertAt(Ends(backs[0]).From, layout.Find(flow[^1].Id)!, what);
            AssertInto(cut, Ends(backs[0]).To, holder.Mark, what);
        }

        var links = world.Links
            .Select(l => (Link: l, From: InScene.Stand(world, layout, l.From) ?? layout.ProxyFor(world, l.From)?.Mark, To: InScene.Stand(world, layout, l.To) ?? layout.ProxyFor(world, l.To)?.Mark))
            .Where(l => l.From is not null && l.To is not null && l.From != l.To && (layout.Find(l.From.Id) is not null || layout.Find(l.To.Id) is not null))
            .ToList();
        var paths = cut.FindAll("path.link").ToList();
        Assert.Equal(links.Select(l => Session.SpokenName(l.Link)).Order(), paths.Select(p => p.GetAttribute("aria-label")!).Order());
        foreach (var group in links.GroupBy(l => Session.SpokenName(l.Link)))
        {
            var drawn = paths.Where(p => p.GetAttribute("aria-label") == group.Key).ToList();
            Assert.All(drawn, p => Assert.Contains(group, l => layout.RouteOf(l.Link.Id) is { } route
                // In a lane: from the part's edge, or from just past what is drawn about it, to where an arrow into it ends.
                ? p.GetAttribute("d") == route.Path
                    && JustOff(Ends(p).From, l.From!, l.From!.R, PastHeld(l.From!)) && JustOff(Ends(p).To, l.To!, Into(cut, l.To!))
                : Far(Ends(p).From, l.From!) <= l.From!.R + 3.1 && JustOff(Ends(p).To, l.To!, Into(cut, l.To!))));
        }

        var lanes = links.Select(l => layout.RouteOf(l.Link.Id)?.Path).OfType<string>().ToHashSet(StringComparer.Ordinal);

        static bool JustOff((double X, double Y) end, Mark mark, params double[] off) => off.Any(by => Math.Abs(Far(end, mark) - by) < 0.1);

        // A step further than this from a lane's start would leave the lane hanging in the air.
        static double PastHeld(Mark mark) => mark.R + 6 + Math.Max(4, mark.R * 0.11) + 1;

        var picture = layout.Picture;
        // A step has no mark in its own scene, so what joins a proxy to it alone ends at the bound.
        Assert.All(joins, line =>
        {
            var (from, to) = Ends(line);
            var into = FromEdge(bound, from) < FromEdge(bound, to);
            var (atBound, atProxy) = into ? (from, to) : (to, from);
            Assert.True(FromEdge(bound, atBound) <= 3.1, $"{what}: a join stops short of the bound, at {atBound.X}, {atBound.Y}");
            // Below the bound a join ends at a proxy's mark; above it, it starts under the proxy's name.
            Assert.Contains(layout.Proxies, p => p.Mark.Y < bound.Box.Y
                ? Math.Abs(atProxy.X - p.Mark.X) < 0.1 && Math.Abs(atProxy.Y - PlaneLayout.NameOf(p.Mark).Y - PlaneLayout.NameOf(p.Mark).Height) < 0.1
                : Far(atProxy, p.Mark) >= p.Mark.R - 0.1 && Far(atProxy, p.Mark) <= p.Mark.R + 3.1);
            Assert.True(picture.Holds(from.X, from.Y) && picture.Holds(to.X, to.Y), $"{what}: a join ends out of the picture");
        });

        Assert.All(cut.FindAll("path.spoke, path.link"), line =>
        {
            var (from, to) = Ends(line);
            var lane = lanes.Contains(line.GetAttribute("d")!);
            Assert.All(new[] { from, to }, end =>
            {
                Assert.True(FromEdge(bound, end) > 20, $"{what}: a line ends at the bound's edge, at {end.X}, {end.Y}");
                Assert.True(picture.Holds(end.X, end.Y), $"{what}: a line ends out of the picture, at {end.X}, {end.Y}");
                Assert.Contains(marks.Keys.Select(id => layout.Find(id)!).Concat(layout.Proxies.Select(p => p.Mark)), m =>
                    Far(end, m) >= m.R - 0.1 && (Far(end, m) <= (lane ? PastHeld(m) : m.R + 3) + 0.1 || JustOff(end, m, Into(cut, m))));
            });
        });
    }

    private static List<string> States(IEnumerable<WorldNode> nodes) => [.. nodes.Select(n => PlaneIcons.Sign(n.State).Name)];

    private WorldNode Plan(bool live = true) => World.World.Nodes.First(n => n.Kind == NodeKind.Plan && n.Live == live);

    private WorldNode Step(WorldNode plan, string letter) => World.World.Children(plan.Id).Single(s => s.Letter == letter);

    private async Task<IRenderedComponent<SkinPlane>> Drawn(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, World.Repositories[0].Key);
        return cut;
    }

    private IRenderedComponent<SkinPlane> Draw(WorldView world)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        return Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
    }

    /// <summary>The bound as drawn: its group, with the name of the thing over its box and hidden from the spoken page, which has the group's own.</summary>
    private AngleSharp.Dom.IElement AssertBound(IRenderedComponent<SkinPlane> cut, WorldNode within, string kind, string named)
    {
        var bound = Assert.Single(cut.FindAll(".bound"));
        var box = cut.Instance.Layout.Bound!.Box;
        Assert.Equal(within.Id, cut.Instance.Layout.Scope);
        Assert.Equal((SkinPlane.BoundId, within.Id), (bound.GetAttribute("id"), bound.GetAttribute("data-of")));
        Assert.Contains(kind, bound.ClassList);
        Assert.Equal("group", bound.GetAttribute("role"));
        Assert.Equal(Session.SpokenNameOf(within), bound.GetAttribute("aria-label"));
        Assert.Single(bound.QuerySelectorAll(".bound-box"));
        var name = bound.QuerySelector("text.bound-name")!;
        var written = name.TextContent;
        Assert.True(written.Length >= Math.Min(12, named.Length), $"'{written}' is no name");
        Assert.True(written == named || named.StartsWith(written[..^1], StringComparison.Ordinal), $"'{written}' is not the start of '{named}'");
        Assert.Equal("true", name.GetAttribute("aria-hidden"));
        Assert.True(Number(name.GetAttribute("y")) < box.Y);
        Assert.True(Number(name.GetAttribute("y")) > cut.Instance.Layout.Bounds.Y);
        Assert.Empty(cut.FindAll(".region"));
        Assert.Empty(cut.FindAll(".archive"));
        Assert.Equal(World.World.Children(within.Id).Select(n => n.Id).Order(StringComparer.Ordinal), Marks(cut).Keys.Order(StringComparer.Ordinal));
        Assert.All(Marks(cut), pair => Assert.Contains(At(cut.Instance.Layout.Find(pair.Key)!), pair.Value.GetAttribute("style")));
        AssertLines(cut, within.Id);
        return bound;
    }

    [Fact]
    public async Task In_a_plan_of_26_steps_fitted_to_the_view_no_name_lies_on_a_link_across_and_links_that_run_together_have_their_end_heads_alone()
    {
        var cut = await Drawn("large-plans");
        Enter(cut, World.World.Nodes.Single(n => n.Address == "DEM-PL-2").Id);
        var layout = cut.Instance.Layout;
        var view = layout.Bounds;
        await cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, 0.17));

        var across = World.World.Links.Select(l => layout.WayOf(l.Id)).OfType<Way>()
            .Select(w => PlaneChevrons.Flatten(w.Path))
            .SelectMany(p => p.Zip(p.Skip(1)))
            .Where(leg => leg.First.Y == leg.Second.Y)
            .Select(leg => new Box(Math.Min(leg.First.X, leg.Second.X), leg.First.Y, Math.Abs(leg.Second.X - leg.First.X), 0.01))
            .ToList();
        var named = 0;
        foreach (var (id, mark) in Marks(cut))
        {
            // Far out, the stylesheet hides words that have no size of their own.
            if (mark.QuerySelector(":scope > text.label.sized") is not { } label)
            {
                continue;
            }

            var size = Number(label.GetAttribute("style")!.Split(' ')[1].TrimEnd('p', 'x'));
            var words = PlaneLabels.BoxOf(layout.Find(id)!, label.TextContent, size, Number(label.GetAttribute("y")));
            Assert.All(across, run => Assert.False(PlaneLabels.Overlap(words, run), $"'{label.TextContent}' lies on a link at {run.Y}"));
            named++;
        }

        // Keeping off the links must not leave the plan with few names.
        var unfinished = Marks(cut).Keys.Count(id => PlaneLabels.Rank(World.World.Find(id)!, false) != LabelRank.Finished);
        Assert.True(named > unfinished / 2, $"only {named} of {unfinished} unfinished steps are named");

        var shared = layout.Shared.SelectMany(s => s.Links).ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(shared);
        Assert.All(cut.FindAll("path.chevrons").Where(c => shared.Contains(c.GetAttribute("data-of")!)), c =>
            Assert.Equal(1, c.GetAttribute("d")!.Count(letter => letter == 'M')));
    }

    [Fact]
    public async Task Far_out_the_steps_of_a_plan_of_one_column_are_named_within_the_sides_of_its_background()
    {
        var cut = Draw(MadePlan.Chain(12));
        Enter(cut, MadePlan.Plan);
        var layout = cut.Instance.Layout;
        var (box, view) = (layout.Bound!.Box, layout.Bounds);

        // About the zoom a tall plan opens at on a phone, where a whole name is wider than the background.
        await cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, 0.18));

        var named = 0;
        foreach (var (id, mark) in Marks(cut))
        {
            if (mark.QuerySelector(":scope > text.label.sized") is not { } label)
            {
                continue;
            }

            var size = Number(label.GetAttribute("style")!.Split(' ')[1].TrimEnd('p', 'x'));
            var words = PlaneLabels.BoxOf(layout.Find(id)!, label.TextContent, size, Number(label.GetAttribute("y")));
            Assert.True(words.X >= box.X && words.X + words.Width <= box.X + box.Width, $"'{label.TextContent}' reaches past the background");
            named++;
        }

        Assert.True(named > 0, "no step is named");
    }

    [Fact]
    public void A_gates_hold_on_a_step_it_comes_after_bows_within_the_background_of_a_plan_of_one_column()
    {
        // No row can put the held step below a gate that comes after it, so the hold has no routed way.
        var chain = MadePlan.Chain(12);
        var cut = Draw(new WorldView(chain.Nodes, [.. chain.Links, new WorldLink(MadePlan.Step(11), MadePlan.Step(0), LinkKind.Holds, LinkState.Waiting)]));

        Enter(cut, MadePlan.Plan);

        var box = cut.Instance.Layout.Bound!.Box;
        var drawn = PlaneChevrons.Flatten(cut.Find("path.link.holds").GetAttribute("d")!);
        Assert.All(drawn, p => Assert.InRange(p.X, box.X, box.X + box.Width));
    }

    [Fact]
    public async Task The_top_has_no_bound_and_a_region_for_each_repository()
    {
        var cut = await Drawn("plans");

        Assert.Empty(cut.FindAll(".bound"));
        Assert.Empty(cut.FindAll(".bound-box"));
        Assert.Single(cut.FindAll(".region"));
        Assert.Null(cut.Instance.Layout.Scope);
    }

    [Fact]
    public async Task Selecting_a_plan_draws_its_steps_alone_inside_a_rounded_bound_with_the_plans_name_over_it()
    {
        var cut = await Drawn("plans");
        var plan = Plan();

        Enter(cut, plan.Id);

        var bound = AssertBound(cut, plan, "plan", plan.Label);
        var rect = bound.QuerySelector("rect.bound-box")!;
        var (wide, high) = (Number(rect.GetAttribute("width")) / 2, Number(rect.GetAttribute("height")) / 2);
        var (x, y) = (Number(rect.GetAttribute("x")) + wide, Number(rect.GetAttribute("y")) + high);
        Assert.InRange(Number(rect.GetAttribute("rx")), 1, Math.Min(wide, high));
        Assert.All(Marks(cut).Keys.Select(id => cut.Instance.Layout.Find(id)!), m =>
            Assert.True(Math.Abs(m.X - x) + m.R <= wide && Math.Abs(m.Y - y) + m.R <= high, $"{m.Id} is drawn outside the background"));
        Assert.Equal(x, Number(bound.QuerySelector("text.bound-name")!.GetAttribute("x")), 0.1);
        Assert.Empty(bound.QuerySelectorAll("circle"));
        Assert.Equal(8, Marks(cut).Count);
        Assert.All(Marks(cut).Values, m => Assert.Equal("planstep", Kind(m)));
    }

    [Fact]
    public async Task Selecting_a_step_that_has_tasks_draws_them_alone_inside_a_round_bound_named_by_the_steps_address_and_title()
    {
        var cut = await Drawn("plans");
        var step = World.World.Nodes.First(n => n.Kind == NodeKind.PlanStep && World.World.Children(n.Id).Count() > 1);

        Enter(cut, step.Id);

        var bound = AssertBound(cut, step, "planstep", $"{step.Address} {StepTitles.Of(step.Text!)}");
        Assert.NotNull(bound.QuerySelector("circle.bound-box"));
        Assert.Empty(bound.QuerySelectorAll("rect"));
        Assert.All(Marks(cut).Values, m => Assert.Equal("task", Kind(m)));
        Assert.All(Marks(cut).Keys, id => Assert.Equal(PlaneLayout.TaskRadius, cut.Instance.Layout.Find(id)!.R));
    }

    [Fact]
    public void A_steps_mark_says_its_letter_once_and_its_title_and_no_bold_marks()
    {
        var world = WorldView.Of([new("a")], [], [new RepositoryPlan("a", new PlanView
        {
            Address = new Address("TST", "PL", 1),
            Title = "A plan",
            Runs = true,
            Steps =
            [
                new PlanStepView { Letter = "a", Text = "**Retry.** The task runs again." },
                new PlanStepView { Letter = "b", Text = "**Land.** It lands.", Gate = true },
            ],
        })]);
        var cut = Draw(world);

        Enter(cut, world.Nodes.Single(n => n.Kind == NodeKind.Plan).Id);

        var marks = Marks(cut);
        var step = marks[world.Nodes.Single(n => n.Letter == "a").Id];
        var gate = marks[world.Nodes.Single(n => n.Letter == "b").Id];
        Assert.Equal("a", step.QuerySelector("text.letter")!.TextContent);
        Assert.Equal("Retry", step.QuerySelector("text.label")!.TextContent);
        Assert.Equal("b", gate.QuerySelector("text.letter")!.TextContent);
        Assert.Equal("Land", gate.QuerySelector("text.label")!.TextContent);
        Assert.DoesNotContain("**", cut.Markup);
    }

    [Fact]
    public async Task A_split_step_is_one_mark_and_selecting_it_draws_the_tasks_of_its_parts()
    {
        var cut = await Drawn("plans");
        var step = World.World.Nodes.Single(n => n.Kind == NodeKind.PlanStep && n.Parts.Count > 0);

        Assert.DoesNotContain(World.World.Nodes, n => n.Letter?.Contains('.') == true);
        Enter(cut, step.Parent);
        Assert.Contains(step.Id, Marks(cut).Keys);

        Enter(cut, step.Id);

        AssertBound(cut, step, "planstep", $"{step.Address} {StepTitles.Of(step.Text!)}");
        Assert.Equal(World.World.Children(step.Id).Select(n => n.Id).Order(StringComparer.Ordinal), Marks(cut).Keys.Order(StringComparer.Ordinal));
        Assert.Equal(2, Marks(cut).Count);
    }

    [Theory]
    [InlineData("plans")]
    [InlineData("three-repositories")]
    [InlineData("swarm")]
    public async Task Selecting_a_task_draws_its_parts_alone_inside_a_round_bound_with_the_tasks_name_over_it(string scene)
    {
        var cut = await Drawn(scene);
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Live && World.World.Children(n.Id).Count() > 1);

        Enter(cut, task.Id);

        var bound = AssertBound(cut, task, "task", Format.Title(task));
        var circle = bound.QuerySelector("circle.bound-box")!;
        var (x, y, r) = (Number(circle.GetAttribute("cx")), Number(circle.GetAttribute("cy")), Number(circle.GetAttribute("r")));
        Assert.All(Marks(cut).Keys.Select(id => cut.Instance.Layout.Find(id)!), m =>
            Assert.True(Math.Sqrt(Math.Pow(m.X - x, 2) + Math.Pow(m.Y - y, 2)) + m.R <= r, $"{m.Id} is drawn outside the circle"));
        Assert.Equal(x, Number(bound.QuerySelector("text.bound-name")!.GetAttribute("x")), 0.1);
        Assert.Empty(bound.QuerySelectorAll("rect"));
        Assert.DoesNotContain(Marks(cut).Values, m => Kind(m) is "task" or "desk" or "repository" or "attempt");
    }

    [Fact]
    public async Task Selecting_a_step_with_no_task_or_a_part_or_an_agent_with_attempts_draws_the_scene_it_stands_in_with_its_mark_selected()
    {
        var cut = await Drawn("plans");
        var plan = Plan();
        var gate = Step(plan, "h");
        Assert.Empty(World.World.Children(gate.Id));

        Enter(cut, gate.Id);

        AssertBound(cut, plan, "plan", plan.Label);
        Assert.Equal([gate.Id], cut.FindAll(".mark.selected").Select(NodeId));

        var agent = World.World.Nodes.First(n => n.Kind == NodeKind.Agent);
        Enter(cut, agent.Id);

        var task = World.World.Find(agent.Parent!)!;
        AssertBound(cut, task, "task", Format.Title(task));
        Assert.Equal([agent.Id], cut.FindAll(".mark.selected").Select(NodeId));
    }

    [Fact]
    public async Task An_agent_with_attempts_is_a_mark_in_its_tasks_scene_and_selecting_it_or_an_attempt_keeps_that_scene()
    {
        var cut = await Drawn("review-loop");
        var agent = World.World.Nodes.First(n => n.Kind == NodeKind.Agent && World.World.Children(n.Id).Count() > 1);
        var task = World.World.Find(agent.Parent!)!;
        var attempt = World.World.Children(agent.Id).Last();

        foreach (var id in new[] { task.Id, agent.Id, attempt.Id })
        {
            Enter(cut, id);

            AssertBound(cut, task, "task", Format.Title(task));
            Assert.Equal(States(World.World.Children(agent.Id)), Ring(Marks(cut)[agent.Id]));
            Assert.DoesNotContain(Marks(cut).Values, m => Kind(m) == "attempt");
        }

        Assert.Empty(cut.FindAll(".mark.selected"));
    }

    [Fact]
    public async Task A_press_on_the_bound_selects_the_thing_the_scene_is_of()
    {
        var cut = await Drawn("three-repositories");
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Live && World.World.Children(n.Id).Any());
        var part = World.World.Children(task.Id).First();
        Enter(cut, part.Id);
        Assert.Equal(part.Id, Session.Selected);

        cut.Find(".bound").Click();

        Assert.Equal(task.Id, Session.Selected);
        Assert.Equal(task.Id, Session.Scope);
    }

    [Fact]
    public async Task A_plans_scene_has_a_line_in_from_the_Desk_above_it_to_each_step_that_comes_after_none_and_a_line_out_from_each_gate_to_the_Desk_again()
    {
        var cut = await Drawn("plans");
        var plan = Plan();
        Enter(cut, plan.Id);
        var layout = cut.Instance.Layout;
        var box = layout.Bound!.Box;
        var desk = WorldView.DeskNodeId("demo");
        Mark At(string letter) => layout.Find(Step(plan, letter).Id)!;

        Assert.Equal([Step(plan, "a").Id, Step(plan, "b").Id], Of(cut, "path.spoke.out"));
        Assert.Equal([Step(plan, "e").Id, Step(plan, "h").Id], Of(cut, "path.spoke.back"));
        Assert.Equal(4, cut.FindAll("path.spoke").Count);
        Assert.All(cut.FindAll("path.spoke"), line =>
        {
            Assert.Contains("opened", line.ClassList);
            Assert.Equal("true", line.GetAttribute("aria-hidden"));
            Assert.Equal($"d: path('{line.GetAttribute("d")}')", line.GetAttribute("style"));
        });

        var holder = layout.FlowIn!.Mark;
        Assert.Equal(desk, layout.FlowIn.Of);
        Assert.True(holder.Y + holder.R < box.Y);
        Assert.True(Number(cut.Find("text.bound-name").GetAttribute("y")) < holder.Y - holder.R);
        foreach (var (letter, line) in new[] { "a", "b" }.Zip(cut.FindAll("path.spoke.out")))
        {
            var (from, to) = Ends(line);
            Assert.Equal(holder.R, Far(from, holder), 0.1);
            Assert.Equal(At(letter).R + 3, Far(to, At(letter)), 0.1);
        }

        // A step stands beneath the first gate, so its Desk stands beside it; nothing stands beneath the last.
        var backs = cut.FindAll("path.spoke.back").Select(Ends).ToList();
        var (beside, beneath) = (layout.FlowOut(Step(plan, "e").Id)!, layout.FlowOut(Step(plan, "h").Id)!);
        Assert.Contains(layout.Marks, m => m.Y > At("e").Y && Math.Abs(m.X - At("e").X) < m.R);
        Assert.Equal((desk, desk), (beside.Of, beneath.Of));
        Assert.Equal(3, new[] { layout.FlowIn.Key, beside.Key, beneath.Key }.Distinct().Count());
        Assert.Equal(At("e").Y, beside.Mark.Y);
        Assert.True(beside.Mark.X - beside.Mark.R > box.X + box.Width);
        Assert.True(beneath.Mark.Y - beneath.Mark.R > box.Y + box.Height);
        Assert.Equal(At("e").R, Far(backs[0].From, At("e")), 0.1);
        Assert.Equal(beside.Mark.R + 3, Far(backs[0].To, beside.Mark), 0.1);
        Assert.Equal(At("h").R, Far(backs[1].From, At("h")), 0.1);
        Assert.Equal(beneath.Mark.R + 3, Far(backs[1].To, beneath.Mark), 0.1);
        Assert.All(new[] { layout.FlowIn, beside, beneath }, proxy => Assert.Contains(PlaneContext.At(proxy.Mark), Proxies(cut)[proxy.Key].GetAttribute("style")));
    }

    [Fact]
    public async Task A_plans_scene_has_a_link_for_each_step_a_step_comes_after_in_its_state_and_none_at_the_top()
    {
        var cut = await Drawn("plans");
        var plan = Plan();
        var within = World.World.Links.Where(l => l.Kind == LinkKind.ComesBefore && World.World.Find(l.To)!.Parent == plan.Id).ToList();
        Assert.Equal(8, within.Count);
        Assert.Empty(cut.FindAll("path.link.comesbefore"));

        Enter(cut, plan.Id);

        var drawn = cut.FindAll("path.link.comesbefore");
        Assert.Equal(within.Select(Session.SpokenName).Order(), drawn.Select(p => p.GetAttribute("aria-label")!).Order());
        Assert.Equal([LinkState.Dropped, LinkState.Live, LinkState.Waiting], within.Select(l => l.State).Distinct().OrderBy(s => s.ToString()));
        Assert.Equal(drawn.Count, cut.FindAll("path.chevrons.comesbefore").Count);
        Assert.Equal(drawn.Count, cut.FindAll("path.link").Count);

        foreach (var link in within)
        {
            var path = drawn.Single(p => p.GetAttribute("aria-label") == Session.SpokenName(link));
            var (from, to) = Ends(path);
            // The stylesheet draws a link by the class of its state.
            Assert.Contains(link.State.ToString().ToLowerInvariant(), path.ClassList);
            Assert.Equal(cut.Instance.Layout.Find(link.From)!.R, Far(from, cut.Instance.Layout.Find(link.From)!), 0.1);
            Assert.Equal(cut.Instance.Layout.Find(link.To)!.R + 3, Far(to, cut.Instance.Layout.Find(link.To)!), 0.1);
        }

        Enter(cut, Plan(live: false).Id);

        var done = cut.FindAll("path.link.comesbefore");
        Assert.Equal(2, done.Count);
        Assert.All(done, p => Assert.Contains("done", p.ClassList));
    }

    [Fact]
    public async Task A_press_on_a_link_between_steps_selects_it_and_the_plans_scene_stays()
    {
        var cut = await Drawn("plans");
        var plan = Plan();
        var link = World.World.Links.First(l => l.Kind == LinkKind.ComesBefore && World.World.Find(l.To)!.Parent == plan.Id);
        Enter(cut, plan.Id);

        cut.FindAll("path.link").Single(p => p.GetAttribute("aria-label") == Session.SpokenName(link)).Click();
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Equal(link.Id, Session.Selected);
        Assert.Equal(plan.Id, BoundOf(cut));
        Assert.Contains("selected", cut.FindAll("path.link").Single(p => p.GetAttribute("aria-label") == Session.SpokenName(link)).ClassList);
    }

    [Fact]
    public async Task A_press_where_links_run_together_takes_each_in_turn_and_the_selected_one_is_painted_over_the_rest()
    {
        var cut = await Drawn("plan-tree");
        Enter(cut, World.World.Nodes.Single(n => n.Address == "DEM-PL-1").Id);
        var most = cut.FindAll("path.shared").Count;
        Assert.NotEqual(0, most);

        var taken = new List<string>();
        for (var press = 0; press < 4; press++)
        {
            cut.FindAll("path.shared")[0].Click();
            cut.Render(p => p.Add(x => x.World, World.World));
            taken.Add(Session.Selected!);
            Assert.Contains("selected", cut.FindAll("path.link")[^1].ClassList);
        }

        Assert.True(taken.Distinct().Count() > 1);
        Assert.Equal(most, cut.FindAll("path.shared").Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_task_with_one_part_has_a_curve_in_from_the_proxy_at_its_left_and_a_curve_back_to_it_and_they_share_no_ground(bool board)
    {
        List<WorldNode> nodes =
        [
            new() { Id = "r", Kind = NodeKind.Repository, Repository = "r" },
            new() { Id = "r/t", Kind = NodeKind.Task, Parent = "r", Repository = "r", Live = true },
            new() { Id = "r/t/a", Kind = NodeKind.Agent, Parent = "r/t", Repository = "r" },
        ];
        if (board)
        {
            nodes.Add(new() { Id = "r/t/@board/b", Kind = NodeKind.Board, Parent = "r/t", Repository = "r" });
        }

        var cut = Draw(new WorldView(nodes, []));
        Enter(cut, "r/t");

        var layout = cut.Instance.Layout;
        var part = layout.Find("r/t/a")!;
        var holder = layout.FlowIn!.Mark;
        var (start, into) = Ends(cut.Find("path.spoke.out"));
        var (from, end) = Ends(cut.Find("path.spoke.back"));
        Assert.Equal("r", layout.FlowIn.Of);
        Assert.Equal(board, part.X < 0);
        Assert.Equal(holder.Y, part.Y, 0.01);
        Assert.True(holder.X + holder.R < layout.Bound!.Box.X && layout.Bound.Box.X < part.X - part.R, "the proxy is not outside the bound at the left of the part");
        Assert.Equal(holder.R, Far(start, holder), 0.1);
        AssertInto(cut, into, part, "one part");
        Assert.Equal(part.R, Far(from, part), 0.1);
        AssertInto(cut, end, holder, "one part");

        // Each bends to its own side of the straight line between the two.
        double Bend(string selector) => Number(System.Text.RegularExpressions.Regex.Match(cut.Find(selector).GetAttribute("d")!, @"^M-?[\d.]+ -?[\d.]+ Q-?[\d.]+ (?<y>-?[\d.]+) -?[\d.]+ -?[\d.]+$").Groups["y"].Value) - part.Y;
        Assert.True(Bend("path.spoke.out") * Bend("path.spoke.back") < 0, "the two curves bend the same way");
        Assert.True(Math.Abs(Bend("path.spoke.out")) > 20 && Math.Abs(Bend("path.spoke.back")) > 20);
        Assert.True((start.Y - part.Y) * (end.Y - part.Y) < 0 && (into.Y - part.Y) * (from.Y - part.Y) < 0, "the two curves meet at a mark");
        AssertLines(cut, "one part");
    }

    [Theory]
    [InlineData("concept")]
    [InlineData("swarm")]
    public async Task A_link_between_an_agent_and_the_Desk_ends_at_the_tasks_mark_at_the_top_and_in_the_tasks_scene_runs_between_the_agent_and_a_proxy_of_the_Desk_outside_the_bound(string scene)
    {
        var cut = await Drawn(scene);
        var world = World.World;
        var desk = WorldView.DeskNodeId("demo");
        var link = world.Links.First(l => (l.From == desk) != (l.To == desk) && world.Find(l.From == desk ? l.To : l.From)!.Kind == NodeKind.Agent);
        var agent = world.Find(link.From == desk ? link.To : link.From)!;
        var task = agent.Parent!;
        var fromAgent = link.From == agent.Id;
        AngleSharp.Dom.IElement Path() => cut.FindAll("path.link").Single(p => p.GetAttribute("aria-label") == Session.SpokenName(link));

        var top = cut.Instance.Layout;
        Assert.Null(top.Find(agent.Id));
        if (link.State == LinkState.Done)
        {
            Assert.DoesNotContain(cut.FindAll("path.link"), p => p.GetAttribute("aria-label") == Session.SpokenName(link));
        }
        else
        {
            var (topFrom, topTo) = Ends(Path());
            var (atTask, atDesk) = fromAgent ? (topFrom, topTo) : (topTo, topFrom);
            Assert.InRange(Far(atTask, top.Find(task)!), top.Find(task)!.R - 0.1, top.Find(task)!.R + 3.1);
            Assert.InRange(Far(atDesk, top.Find(desk)!), top.Find(desk)!.R - 0.1, top.Find(desk)!.R + 3.1);
        }

        Enter(cut, task);

        var layout = cut.Instance.Layout;
        var box = layout.Bound!.Box;
        var centre = new Mark("", box.CentreX, box.CentreY, 0);
        var mark = layout.Find(agent.Id)!;
        var (a, b) = Ends(Path());
        var (near, far) = fromAgent ? (a, b) : (b, a);
        var proxy = layout.ProxyFor(world, desk)!.Mark;
        var (leaves, arrives) = fromAgent ? (mark, proxy) : (proxy, mark);
        AssertAt(a, leaves, scene);
        AssertInto(cut, b, arrives, scene);
        Assert.Equal(fromAgent ? (a, b) : (b, a), (near, far));
        Assert.True(Made.Apart(proxy, centre) >= (box.Width / 2) + proxy.R);
        Assert.Contains("proxy", cut.Find($"[id='{PlaneMark.ProxyId(desk)}']").ClassList);
        Assert.Contains(link.Kind.ToString().ToLowerInvariant(), Path().ClassList);
    }

    [Fact]
    public void A_link_between_two_things_that_one_mark_stands_for_is_not_drawn_and_neither_is_one_to_a_thing_with_no_mark_at_the_top()
    {
        var made = Made.World(new Shape("r", 2, 25, Parts: 2));
        var (first, second, hidden) = (Made.TaskId("r", "L00"), Made.TaskId("r", "L01"), Made.TaskId("r", "F24"));
        WorldLink within = new($"{first}/p0", $"{first}/p1", LinkKind.HandsOverTo, LinkState.Done);
        WorldLink across = new($"{first}/p1", $"{second}/p0", LinkKind.Spawned, LinkState.Live);
        WorldLink behind = new($"{first}/p0", $"{hidden}/p0", LinkKind.Spawned, LinkState.Done);
        var world = new WorldView(made.Nodes, [within, across, behind]);
        var cut = Draw(world);
        Assert.Null(cut.Instance.Layout.Find(hidden));

        Assert.Equal([Session.SpokenName(across)], cut.FindAll("path.link").Select(p => p.GetAttribute("aria-label")));
        var (from, to) = Ends(cut.Find("path.link"));
        Assert.Equal(PlaneLayout.TaskRadius, Far(from, cut.Instance.Layout.Find(first)!), 0.1);
        Assert.Equal(PlaneLayout.TaskRadius + 3, Far(to, cut.Instance.Layout.Find(second)!), 0.1);

        Enter(cut, first);

        Assert.Equal(
            new[] { within, across, behind }.Select(Session.SpokenName).Order(),
            cut.FindAll("path.link").Select(p => p.GetAttribute("aria-label")!).Order());
        var layout = cut.Instance.Layout;
        Assert.Equal((second, hidden), (layout.ProxyFor(world, across.To)!.Key, layout.ProxyFor(world, behind.To)!.Key));
        Assert.Equal(new[] { WorldView.DeskNodeId("r"), second, hidden }.Order(StringComparer.Ordinal), Proxies(cut).Keys.Order(StringComparer.Ordinal));
        foreach (var (link, proxy) in new[] { (across, second), (behind, hidden) })
        {
            (from, to) = Ends(cut.FindAll("path.link").Single(p => p.GetAttribute("aria-label") == Session.SpokenName(link)));
            Assert.Equal(PlaneLayout.StepRadius, Far(from, layout.Find(link.From)!), 0.1);
            AssertInto(cut, to, layout.ProxyFor(world, proxy)!.Mark, "the first task");
        }

        AssertLines(cut, "the first task");
        Enter(cut, second);

        layout = cut.Instance.Layout;
        Assert.Equal([Session.SpokenName(across)], cut.FindAll("path.link").Select(p => p.GetAttribute("aria-label")));
        (from, to) = Ends(cut.Find("path.link"));
        AssertInto(cut, to, layout.Find($"{second}/p0")!, "the second task");
        Assert.Equal(first, layout.ProxyFor(world, across.From)!.Key);
        Assert.Equal(PlaneLayout.PartRadius, Far(from, layout.ProxyFor(world, first)!.Mark), 0.1);
        Assert.True(layout.Picture.Holds(from.X, from.Y));
        Assert.Contains("task", Proxies(cut)[first].ClassList);
        AssertLines(cut, "the second task");
    }

    [Fact]
    public async Task At_the_top_a_plan_that_runs_has_a_piece_of_its_ring_for_each_step_in_its_state_and_a_task_one_for_each_part_of_its_flow_and_a_small_mark_none()
    {
        var cut = await Drawn("plans");
        var world = World.World;
        var layout = cut.Instance.Layout;
        var marks = Marks(cut);
        var plan = Plan();

        Assert.Equal(States(world.Children(plan.Id).Where(n => n.State != NodeState.Dropped)), Ring(marks[plan.Id]));
        Assert.Equal(7, Ring(marks[plan.Id]).Count);
        Assert.True(Ring(marks[plan.Id]).Distinct().Count() > 1);
        AssertRing(marks[plan.Id], layout.Find(plan.Id)!.R, 7, "rect");

        var tasks = marks.Keys.Select(id => world.Find(id)!).Where(n => n.Kind == NodeKind.Task).ToList();
        Assert.NotEmpty(tasks);
        Assert.All(tasks, t => Assert.Equal(States(world.Children(t.Id).Where(PlaneLayout.IsFlow)), Ring(marks[t.Id])));
        Assert.Contains(tasks, t => Ring(marks[t.Id]).Count > 1);
        Assert.All(tasks.Where(t => Ring(marks[t.Id]).Count > 0), t => AssertRing(marks[t.Id], layout.Find(t.Id)!.R, Ring(marks[t.Id]).Count, "circle"));

        Assert.Null(layout.Find(Plan(live: false).Id));
        Assert.Empty(Ring(marks[WorldView.DeskNodeId("demo")]));
    }

    [Fact]
    public async Task In_a_plans_scene_a_step_has_a_piece_of_its_ring_for_each_of_its_tasks_and_a_step_with_none_has_no_ring()
    {
        var cut = await Drawn("plans");
        foreach (var plan in new[] { Plan(), Plan(live: false) })
        {
            Enter(cut, plan.Id);
            var marks = Marks(cut);

            Assert.All(World.World.Children(plan.Id), step => Assert.Equal(States(World.World.Children(step.Id)), Ring(marks[step.Id])));
            Assert.Contains(World.World.Children(plan.Id), step => Ring(marks[step.Id]).Count > 0);
            Assert.Contains(World.World.Children(plan.Id), step => Ring(marks[step.Id]).Count == 0);
            Assert.All(marks.Values, m => Assert.Empty(m.QuerySelectorAll("rect.held")));
        }
    }

    [Fact]
    public async Task In_a_tasks_scene_a_part_that_holds_nothing_has_no_ring_and_a_board_none()
    {
        var cut = await Drawn("swarm");
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && World.World.Children(n.Id).Any(c => c.Kind == NodeKind.Board));

        Enter(cut, task.Id);

        Assert.All(Marks(cut), pair => Assert.Equal(
            World.World.Find(pair.Key)!.Kind == NodeKind.Agent ? States(World.World.Children(pair.Key)) : [],
            Ring(pair.Value)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(40)]
    [InlineData(60)]
    public void However_many_steps_a_plan_holds_its_square_ring_has_a_piece_for_each_outside_the_mark_and_on_no_other(int steps)
    {
        var cut = Draw(MadePlan.Chain(steps));
        var mark = Marks(cut)[MadePlan.Plan];
        var r = cut.Instance.Layout.Find(MadePlan.Plan)!.R;

        AssertRing(mark, r, steps, "rect");
        Assert.Empty(mark.QuerySelectorAll("circle.held"));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(7)]
    [InlineData(33)]
    [InlineData(34)]
    [InlineData(60)]
    public void However_many_parts_a_task_holds_or_attempts_an_agent_its_round_ring_has_a_piece_for_each_from_the_top_outside_the_mark_and_on_no_other(int held)
    {
        var world = Made.World(new Shape("r", 1, 0, Parts: held, Attempts: held));
        var task = Made.TaskId("r", "L00");
        var cut = Draw(world);

        AssertRing(Marks(cut)[task], cut.Instance.Layout.Find(task)!.R, held, "circle");
        Assert.Empty(Marks(cut)[task].QuerySelectorAll("rect.held"));

        Enter(cut, task);

        Assert.Equal(held, Marks(cut).Count);
        Assert.All(Marks(cut), pair => AssertRing(pair.Value, cut.Instance.Layout.Find(pair.Key)!.R, held, "circle"));
    }

    [Fact]
    public void A_plans_ring_has_no_piece_for_a_dropped_step()
    {
        var made = MadePlan.World(3, _ => []);
        var dropped = MadePlan.Step(1);
        var world = new WorldView([.. made.Nodes.Select(n => n.Id == dropped ? n with { State = NodeState.Dropped } : n)], [.. made.Links]);

        var cut = Draw(world);

        AssertRing(Marks(cut)[MadePlan.Plan], cut.Instance.Layout.Find(MadePlan.Plan)!.R, 2, "rect");
    }

    [Fact]
    public void The_pieces_of_a_ring_are_in_the_order_of_what_is_held_each_with_the_class_of_its_state()
    {
        NodeState[] states = [NodeState.Passed, NodeState.Running, NodeState.Failed, NodeState.Waiting, NodeState.Escalated, NodeState.AwaitingHuman, NodeState.Passed, NodeState.Paused, NodeState.Pausing, NodeState.Dropped];
        var made = Made.World(new Shape("r", 1, 0, Parts: states.Length));
        var task = Made.TaskId("r", "L00");
        var world = new WorldView(
            [.. made.Nodes.Select(n => n.Parent == task ? n with { State = states[int.Parse(n.Id[^1..], CultureInfo.InvariantCulture)] } : n)],
            []);

        var cut = Draw(world);

        Assert.Equal(["passed", "running", "failed", "waiting", "escalated", "awaiting", "passed", "paused", "pausing", "dropped"], Ring(Marks(cut)[task]));
        Assert.Equal(Enum.GetValues<NodeState>().Length, Ring(Marks(cut)[task]).Distinct().Count());
    }

    [Fact]
    public void A_mark_with_a_ring_has_no_arc_of_progress_and_no_turning_arc_and_a_mark_without_has_them()
    {
        var made = Made.World(new Shape("r", 2, 0, Parts: 2));
        var (ringed, plain) = (Made.TaskId("r", "L00"), Made.TaskId("r", "L01"));
        var world = new WorldView(
            [
                .. made.Nodes.Where(n => n.Parent != plain).Select(n => n.Kind == NodeKind.Task ? n with { Progress = new Progress(1, 2) } : n),
                new WorldNode { Id = $"{ringed}/p0/a0", Kind = NodeKind.Attempt, Label = "a0", Parent = $"{ringed}/p0", Repository = "r", Attempt = 1, State = NodeState.Running },
            ],
            []);
        var cut = Draw(world);
        var marks = Marks(cut);

        Assert.Equal(2, Ring(marks[ringed]).Count);
        Assert.Empty(marks[ringed].QuerySelectorAll(".progress"));
        Assert.Empty(Ring(marks[plain]));
        Assert.Equal("50 100", Assert.Single(marks[plain].QuerySelectorAll(".progress")).GetAttribute("stroke-dasharray"));

        Enter(cut, ringed);
        marks = Marks(cut);

        Assert.All(new[] { "p0", "p1" }, p => Assert.Equal(NodeState.Running, world.Find($"{ringed}/{p}")!.State));
        Assert.Equal(["running"], Ring(marks[$"{ringed}/p0"]));
        Assert.Empty(marks[$"{ringed}/p0"].QuerySelectorAll(".progress"));
        Assert.Empty(Ring(marks[$"{ringed}/p1"]));
        Assert.Equal("25 75", Assert.Single(marks[$"{ringed}/p1"].QuerySelectorAll(".progress.turning")).GetAttribute("stroke-dasharray"));
    }

    [Fact]
    public async Task A_letter_stands_where_it_does_with_a_ring_or_without_and_only_the_label_under_a_ring_is_lower()
    {
        var cut = await Drawn("plans");
        Enter(cut, Plan().Id);
        var steps = Marks(cut).Where(m => m.Value.QuerySelector("text.letter") is not null).ToList();

        Assert.Contains(steps, m => Ring(m.Value).Count > 0);
        Assert.Contains(steps, m => Ring(m.Value).Count == 0);
        Assert.All(steps, m => Assert.Null(m.Value.QuerySelector("text.letter")!.GetAttribute("y")));
        var labels = steps.Select(m =>
        {
            var r = cut.Instance.Layout.Find(m.Key)!.R;
            var y = Number(m.Value.QuerySelector(":scope > text.label")!.GetAttribute("y"));
            Assert.True(y > OuterEdge(m.Value, r), $"{m.Key}: the label is on its mark");
            return (Ringed: Ring(m.Value).Count > 0, Below: y - r);
        }).ToList();
        Assert.True(labels.Where(l => l.Ringed).Min(l => l.Below) > labels.Where(l => !l.Ringed).Max(l => l.Below), "a label under a ring is not lower");
    }

    [Fact]
    public async Task A_step_is_labelled_with_the_start_of_its_title_a_gate_as_any_other()
    {
        var cut = await Drawn("plans");
        var plan = Plan();
        Enter(cut, plan.Id);
        var marks = Marks(cut);

        Assert.All(World.World.Children(plan.Id), step =>
        {
            var label = marks[step.Id].QuerySelector("text.label")!.TextContent;
            var whole = StepTitles.Of(step.Text!);
            Assert.InRange(label.Length, 2, 22);
            Assert.True(label == whole || whole.StartsWith(label[..^1], StringComparison.Ordinal), $"'{label}' is not the start of '{whole}'");
        });
        Assert.Contains(World.World.Children(plan.Id), step => step.Text!.Length > 22);
    }

    private static void Press<T>(IRenderedComponent<T> cut, string key)
        where T : Microsoft.AspNetCore.Components.IComponent => cut.Find(".plane").KeyDown(new KeyboardEventArgs { Key = key });

    [Fact]
    public async Task Escape_goes_up_one_scene_at_a_time_with_focus_on_what_was_left_and_a_passage_out_is_written_for_each_scene()
    {
        Open("plans");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var plane = page.FindComponent<SkinPlane>().Instance;
        var world = World.World;
        var plan = Plan();
        var step = world.Children(plan.Id).First(s => Session.HoldsScene(s.Id) && world.Children(s.Id).Any(t => world.Children(t.Id).Any()));
        var task = world.Children(step.Id).First(t => world.Children(t.Id).Any());
        var part = world.Children(task.Id).First();

        await page.InvokeAsync(() => Session.Select(part.Id));
        page.WaitForAssertion(() => Assert.Equal(task.Id, BoundOf(page)));
        Assert.Contains("selected", Marks(page)[part.Id].ClassList);
        page.WaitForAssertion(() => Assert.Equal(1, Passage(page).Number));
        AssertShowsScene(Passage(page).To, plane.Layout);
        var left = plane.Layout.Bound!.Box;

        void AssertWent(string? selected, string focus, int passages)
        {
            Assert.Equal((selected, focus), (Session.Selected, Session.Focus));
            page.WaitForAssertion(() => Assert.Equal(selected, BoundOf(page)));
            Assert.Equal([focus], page.FindAll(".mark.focused").Select(NodeId));
            // A plan's owner shows as selected while its plan is.
            Assert.Empty(page.FindAll(".mark.selected:not(.owner)"));
            Assert.Equal($"mark:{focus}", page.Find(".plane").GetAttribute("aria-activedescendant"));
            page.WaitForAssertion(() => Assert.Equal(passages, Passage(page).Number));
            Assert.Equal(selected, plane.Layout.Scope);

            // The bound that was left, a plan's as the square of its longer side, and the mark it has become.
            var side = Math.Max(left.Width, left.Height);
            AssertSame(new Box(left.CentreX - (side / 2), left.CentreY - (side / 2), side, side), Passage(page).Was);
            AssertSame(Square(plane.Layout.Find(focus)!), Passage(page).Now);
            AssertSame(plane.Layout.Bounds, Passage(page).Bounds);
            left = plane.Layout.Bound?.Box ?? default;
        }

        Press(page, "Escape");
        AssertWent(step.Id, task.Id, 2);
        AssertShowsScene(Passage(page).To, plane.Layout);

        Press(page, "Escape");
        AssertWent(plan.Id, step.Id, 3);
        AssertShowsScene(Passage(page).To, plane.Layout);

        Press(page, "Escape");
        AssertWent(null, plan.Id, 4);
        Assert.NotEmpty(page.FindAll(".region"));
        Assert.Empty(Script.Of("moveTo"));
        Assert.Empty(Script.Of("show"));
    }

    [Fact]
    public async Task Enter_on_a_thing_that_holds_a_scene_shows_it_with_focus_on_its_bound_and_a_key_from_the_bound_goes_to_the_first_thing_in_it()
    {
        Open("plans");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var world = World.World;
        var plan = Plan();
        await page.InvokeAsync(() => Session.ClearTo(plan.Id));
        Assert.Contains("focused", Marks(page)[plan.Id].ClassList);

        Press(page, "Enter");

        Assert.Equal((plan.Id, plan.Id), (Session.Selected, Session.Focus));
        page.WaitForAssertion(() => Assert.Equal(plan.Id, BoundOf(page)));
        Assert.Contains("focused", page.Find(".bound").ClassList);
        Assert.Equal(SkinPlane.BoundId, page.Find(".plane").GetAttribute("aria-activedescendant"));

        Press(page, "ArrowRight");

        var first = Session.Children(plan.Id)[0];
        Assert.Equal((plan.Id, first.Id), (Session.Selected, Session.Focus));
        Assert.DoesNotContain("focused", page.Find(".bound").ClassList);
        Assert.Contains("focused", Marks(page)[first.Id].ClassList);
        Assert.NotEmpty(world.Children(first.Id));
        // The first step holds one task, which is what Enter on it shows.
        var shown = Session.OnlyTask(first.Id) ?? first;

        Press(page, "Enter");

        Assert.Equal((shown.Id, shown.Id), (Session.Selected, Session.Focus));
        page.WaitForAssertion(() => Assert.Equal(shown.Id, BoundOf(page)));

        Press(page, "Enter");

        Assert.Equal(Session.Children(shown.Id)[0].Id, Session.Focus);
        Assert.Equal(shown.Id, Session.Selected);
    }

    [Theory]
    [InlineData("ArrowLeft")]
    [InlineData("ArrowUp")]
    [InlineData("ArrowDown")]
    public async Task Any_arrow_from_the_bound_goes_to_the_first_thing_in_the_scene_and_not_to_what_stands_beside_the_thing_at_the_top(string key)
    {
        var cut = await Drawn("three-repositories");
        var task = Session.Children("demo").First(n => n.Kind == NodeKind.Task && World.World.Children(n.Id).Any());
        Enter(cut, task.Id);

        Press(cut, key);

        Assert.Equal(Session.Children(task.Id)[0].Id, Session.Focus);
        Assert.Equal(task.Id, Session.Selected);
    }

    [Fact]
    public async Task Enter_on_an_agent_with_attempts_shows_no_other_scene()
    {
        var other = await Drawn("review-loop");
        var agent = World.World.Nodes.First(n => n.Kind == NodeKind.Agent && World.World.Children(n.Id).Count() > 1);
        Enter(other, agent.Id);

        Press(other, "Enter");
        other.Render(p => p.Add(x => x.World, World.World));

        Assert.Equal(agent.Parent, Session.Scope);
        Assert.Equal(agent.Parent, BoundOf(other));
        Assert.DoesNotContain(Marks(other).Values, m => Kind(m) == "attempt");
    }

    [Fact]
    public async Task A_passage_is_written_with_the_scene_when_the_scope_changes_and_carries_its_size_and_none_is_when_the_selection_moves_within_it()
    {
        var cut = await Drawn("three-repositories");
        var tasks = World.World.Nodes.Where(n => n.Kind == NodeKind.Task && n.Live && World.World.Children(n.Id).Count() > 1).Take(2).ToList();
        var top = cut.Instance.Layout;
        Assert.Equal("", cut.Find("g.plane-view").GetAttribute("data-passage"));
        Assert.Equal(0, Passage(cut).Number);
        Assert.Empty(Script.Of("resize"));

        Enter(cut, tasks[0].Id);

        Assert.Equal(1, Passage(cut).Number);
        Assert.Equal(tasks[0].Id, BoundOf(cut));
        AssertShowsScene(Passage(cut).To, cut.Instance.Layout);
        AssertSame(SkinPlane.Frame(cut.Instance.Layout.Picture), Passage(cut).To);
        Assert.NotEqual(top.Bounds, cut.Instance.Layout.Bounds);
        AssertSame(cut.Instance.Layout.Bounds, Passage(cut).Bounds);
        AssertSame(Square(top.Find(tasks[0].Id)!), Passage(cut).Was);
        AssertSame(cut.Instance.Layout.Bound!.Box, Passage(cut).Now);
        Assert.Equal(cut.Instance.Layout.Bounds, Assert.Single(Script.Of("resize"))[1]);
        Assert.Empty(Script.Of("moveTo"));
        Assert.Empty(Script.Of("show"));
        var calls = Script.Calls.Count;
        var written = cut.Find("g.plane-view").GetAttribute("data-passage");

        await SettleOver(cut, 0.5);
        Enter(cut, World.World.Children(tasks[0].Id).First().Id);
        Enter(cut, World.World.Children(tasks[0].Id).Last().Id);
        Enter(cut, tasks[0].Id);

        Assert.Equal(calls, Script.Calls.Count);
        Assert.Equal(written, cut.Find("g.plane-view").GetAttribute("data-passage"));

        // Neither task's scene holds the other: the view is cut from one to the other.
        Enter(cut, World.World.Children(tasks[1].Id).First().Id);

        Assert.Equal(2, Passage(cut).Number);
        Assert.Equal(tasks[1].Id, cut.Instance.Layout.Scope);
        AssertShowsScene(Passage(cut).To, cut.Instance.Layout);
        AssertSame(cut.Instance.Layout.Bounds, Passage(cut).Bounds);
        Assert.Null(Passage(cut).Was);
        Assert.Null(Passage(cut).Now);
        Assert.EndsWith($"|||{tasks[1].Id}", cut.Find("g.plane-view").GetAttribute("data-passage"));

        var left = cut.Instance.Layout.Bound!.Box;
        Enter(cut, null);

        Assert.Equal(3, Passage(cut).Number);
        Assert.Equal(top.Bounds, cut.Instance.Layout.Bounds);
        Assert.Equal(top.Bounds, Script.Of("resize").Last()[1]);
        AssertSame(top.Bounds, Passage(cut).Bounds);
        AssertSame(left, Passage(cut).Was);
        AssertSame(Square(top.Find(tasks[1].Id)!), Passage(cut).Now);
        Assert.Empty(Script.Of("moveTo"));
        Assert.Empty(Script.Of("show"));
    }

    [Fact]
    public async Task Going_into_a_thing_writes_the_square_of_its_mark_and_the_bound_it_opens_into_and_coming_out_writes_them_the_other_way_about_and_the_number_rises_by_one_each_time()
    {
        var cut = await Drawn("plans");
        var world = World.World;
        var plan = Plan();
        var step = world.Children(plan.Id).First(s => Session.HoldsScene(s.Id) && world.Children(s.Id).Any(t => world.Children(t.Id).Any()));
        var task = world.Children(step.Id).First(t => world.Children(t.Id).Any());
        var number = 0;

        void AssertPassed(PlaneLayout before, Box was, Box now)
        {
            var passed = Passage(cut);
            var layout = cut.Instance.Layout;
            Assert.NotEqual(before.Scope, layout.Scope);
            Assert.Equal(++number, passed.Number);
            AssertSame(layout.Bounds, passed.Bounds);
            AssertSame(was, passed.Was);
            AssertSame(now, passed.Now);
            if (layout.Bound is not null)
            {
                AssertSame(SkinPlane.Frame(layout.Picture), passed.To);
            }
        }

        // A plan's background goes as the square of its longer side, which plane.js scales by width.
        static Box Longer(Box box)
        {
            var side = Math.Max(box.Width, box.Height);
            return new Box(box.CentreX - (side / 2), box.CentreY - (side / 2), side, side);
        }

        // In, a scene at a time.
        foreach (var into in new[] { plan, step, task })
        {
            var before = cut.Instance.Layout;
            Enter(cut, into.Id);
            var box = cut.Instance.Layout.Bound!.Box;
            Assert.Equal(into == plan, box.Width != box.Height);
            AssertPassed(before, Square(before.Find(into.Id)!), Longer(box));
        }

        // Out, a scene at a time.
        foreach (var (onto, from) in new[] { (step, task), (plan, step) })
        {
            var before = cut.Instance.Layout;
            Enter(cut, onto.Id);
            AssertPassed(before, before.Bound!.Box, Square(cut.Instance.Layout.Find(from.Id)!));
        }

        // Past a scene: the thing with a mark that holds the scene stands for it.
        var inPlan = cut.Instance.Layout;
        Enter(cut, task.Id);
        AssertPassed(inPlan, Square(inPlan.Find(step.Id)!), cut.Instance.Layout.Bound!.Box);

        var inTask = cut.Instance.Layout;
        Enter(cut, null);
        Assert.Null(cut.Instance.Layout.Find(task.Id));
        Assert.Null(cut.Instance.Layout.Find(step.Id));
        AssertPassed(inTask, inTask.Bound!.Box, Square(cut.Instance.Layout.Find(plan.Id)!));

        var top = cut.Instance.Layout;
        Enter(cut, task.Id);
        AssertPassed(top, Square(top.Find(plan.Id)!), cut.Instance.Layout.Bound!.Box);

        var inside = cut.Instance.Layout;
        Enter(cut, plan.Id);
        AssertPassed(inside, inside.Bound!.Box, Square(cut.Instance.Layout.Find(step.Id)!));

        var planned = cut.Instance.Layout;
        Enter(cut, null);
        AssertPassed(planned, Longer(planned.Bound!.Box), Square(cut.Instance.Layout.Find(plan.Id)!));
        Assert.Equal(10, number);
        Assert.Empty(Script.Of("show"));
    }

    [Fact]
    public async Task Leaving_the_scene_of_a_finished_task_of_another_repository_than_the_top_was_left_on_ends_on_its_Archive_control()
    {
        var cut = await Drawn("three-repositories");
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && n.Repository == "atlas" && n.Parent == "atlas" && !World.World.Stays(n) && World.World.Children(n.Id).Any());
        var control = cut.Instance.Layout.RegionOf("atlas")!.Archive;

        Enter(cut, task.Id);
        var scene = cut.Instance.Layout.Bound!.Box;
        Enter(cut, null);

        var to = Assert.NotNull(Passage(cut).To);
        Assert.True(to.Holds(control.X, control.Y), "the view does not show the control the focus stands on");
        AssertSame(scene, Passage(cut).Was);
        AssertSame(Square(control), Passage(cut).Now);
    }

    [Fact]
    public async Task A_finished_task_of_a_plan_on_the_plane_comes_out_of_and_goes_into_its_plans_mark_and_its_focus_is_not_on_the_Archive_control()
    {
        var cut = await Drawn("plans");
        var world = World.World;
        var plan = Plan();
        var task = world.Children(plan.Id).SelectMany(s => world.Children(s.Id)).First(t => !world.Stays(t) && world.Children(t.Id).Any());
        var mark = Square(cut.Instance.Layout.Find(plan.Id)!);

        Enter(cut, task.Id);
        AssertSame(mark, Passage(cut).Was);
        Enter(cut, null);
        AssertSame(mark, Passage(cut).Now);

        Assert.Equal(task.Id, Session.Focus);
        cut.WaitForAssertion(() => Assert.Equal(SkinPlane.RegionId(plan.Repository!), cut.Find(".plane").GetAttribute("aria-activedescendant")));
    }

    [Fact]
    public async Task A_view_reported_with_the_number_of_an_earlier_passage_is_ignored_and_one_with_the_number_of_the_last_or_with_none_is_taken()
    {
        var cut = await Drawn("three-repositories");
        var task = World.World.Nodes.First(n => n is { Kind: NodeKind.Task, Live: true, Repository: "demo" } && World.World.Children(n.Id).Count() > 1);
        var kept = cut.Instance.Layout.Reach(World.World, task.Id)!.Value;
        var elsewhere = cut.Instance.Layout.RegionOf("garden")!.Box;
        Task Report(Box view, double zoom, bool byWheel, int passage) =>
            cut.InvokeAsync(() => cut.Instance.ViewSettled(view.X, view.Y, view.Width, view.Height, zoom, byWheel, passage));
        await Report(kept, 1, false, 0);
        Assert.Equal("demo", Session.Repository);

        Enter(cut, task.Id);
        var bound = cut.Instance.Layout.Bound!.Box;
        var wide = new Box(bound.CentreX - (bound.Width * 1.5), bound.CentreY - (bound.Height * 1.5), bound.Width * 3, bound.Height * 3);
        Assert.Equal(1, Passage(cut).Number);

        // From before the scene was entered: the wheel turned far out over the top is not a turn out of the scene.
        await Report(wide, 0.2, true, 0);
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Equal(task.Id, Session.Selected);
        Assert.Equal(task.Id, BoundOf(cut));

        Enter(cut, null);
        Assert.Equal(2, Passage(cut).Number);
        AssertSame(kept, Passage(cut).To);

        // From the scene, after the top is drawn again: it is not taken for where the top was left.
        await Report(elsewhere, 1, false, 1);

        Assert.Equal("demo", Session.Repository);
        Enter(cut, task.Id);
        Enter(cut, null);
        Assert.Equal(4, Passage(cut).Number);
        AssertSame(kept, Passage(cut).To);

        // With the number of the last passage, and with none, a report is taken.
        var moved = new Box(kept.X - 40, kept.Y - 40, kept.Width + 80, kept.Height + 80);
        await Report(moved, 1, false, 4);
        Enter(cut, task.Id);
        Enter(cut, null);
        AssertSame(moved, Passage(cut).To);

        await cut.InvokeAsync(() => cut.Instance.ViewSettled(elsewhere.X, elsewhere.Y, elsewhere.Width, elsewhere.Height, 1));
        Assert.Equal("garden", Session.Repository);

        Enter(cut, task.Id);
        await Report(wide, 1, false, 7);
        await Report(wide, 0.2, true, 7);
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Null(Session.Selected);
        Assert.Null(BoundOf(cut));
    }

    [Fact]
    public async Task A_proxy_is_drawn_as_its_thing_smaller_with_its_name_and_no_ring_and_pressing_it_selects_the_thing()
    {
        var cut = await Drawn("plans");
        var world = World.World;
        var plan = Plan();
        var desk = WorldView.DeskNodeId("demo");
        var step = world.Children(plan.Id).First(s => Session.HoldsScene(s.Id) && world.Children(s.Id).Any(t => world.Children(t.Id).Any(PlaneLayout.IsFlow)));
        var task = world.Children(step.Id).First(t => world.Children(t.Id).Any(PlaneLayout.IsFlow));
        Assert.Empty(Proxies(cut));

        Enter(cut, plan.Id);

        var layout = cut.Instance.Layout;
        var proxies = Proxies(cut);
        Assert.Equal(3, proxies.Count);
        Assert.All(layout.Proxies, p =>
        {
            Assert.Equal(desk, p.Of);
            // The stylesheet draws a proxy as the Desk it stands for, dashed and fainter.
            Assert.Contains("desk", proxies[p.Key].ClassList);
            Assert.Contains("proxy", proxies[p.Key].ClassList);
            Assert.Equal("Desk", proxies[p.Key].QuerySelector(":scope > text.label")!.TextContent);
            // A proxy is drawn smaller than any step beside it, and than the Desk where it stands.
            var drawn = Number(proxies[p.Key].QuerySelector("circle.body")!.GetAttribute("r"));
            Assert.All(layout.Marks, m => Assert.True(drawn < m.R, $"{p.Key} is as large as {m.Id}"));
            Assert.True(drawn < PlaneLayout.Of(world).Find(desk)!.R);
            Assert.Single(proxies[p.Key].QuerySelectorAll("circle.persistent-ring"));
            Assert.Equal("button", proxies[p.Key].GetAttribute("role"));
        });
        Assert.Empty(cut.FindAll($"[id='{PlaneMark.ElementId(desk)}']"));

        Enter(cut, task.Id);

        var holder = Assert.Single(Proxies(cut), p => p.Key == step.Id).Value;
        Assert.Contains("planstep", holder.ClassList);
        Assert.Equal(Format.Cut($"{step.Address} {StepTitles.Of(step.Text!)}", 28), holder.QuerySelector(":scope > text.label")!.TextContent);
        Assert.Empty(holder.QuerySelectorAll(".held"));
        Assert.NotEmpty(world.Children(step.Id));

        holder.Click();
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Equal(step.Id, Session.Selected);
        Assert.Equal(step.Id, BoundOf(cut));
        Assert.DoesNotContain(step.Id, Proxies(cut).Keys);

        Enter(cut, plan.Id);
        Proxies(cut)[cut.Instance.Layout.FlowOut(Step(plan, "h").Id)!.Key].Click();
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Equal(desk, Session.Selected);
        Assert.Null(BoundOf(cut));
        Assert.Empty(Proxies(cut));
        Assert.Contains("selected", Marks(cut)[desk].ClassList);
    }

    public static TheoryData<string> SceneNames() => [.. Salon.Mock.Scenes.All.Select(s => s.Name)];

    [Theory]
    [MemberData(nameof(SceneNames))]
    public async Task In_each_scene_of_a_mock_world_the_proxies_are_drawn_and_every_line_runs_between_marks_or_proxies_and_none_ends_at_the_bounds_edge(string scene)
    {
        var cut = await Drawn(scene);
        var holders = InScene.Holders(World.World);
        var proxies = 0;

        Assert.Empty(Proxies(cut));
        foreach (var id in holders)
        {
            Enter(cut, id);

            Assert.Equal(id, BoundOf(cut));
            AssertLines(cut, $"{scene}, {id}");
            proxies += Proxies(cut).Count;
        }

        Assert.Equal(holders.Count > 0, proxies > 0);
    }

    [Fact]
    public async Task Going_to_a_thing_that_is_in_the_scene_moves_the_view_to_the_scene_and_to_one_outside_it_leaves_the_scene_and_shows_that_thing_at_the_top()
    {
        var cut = await Drawn("three-repositories");
        var tasks = World.World.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true, Repository: "demo" } && World.World.Children(n.Id).Any()).Take(2).ToList();
        Enter(cut, tasks[0].Id);
        var part = World.World.Children(tasks[0].Id).First();

        await cut.InvokeAsync(() => Session.GoTo(part.Id));

        cut.WaitForAssertion(() => Assert.Equal(SkinPlane.Frame(cut.Instance.Layout.Picture), Assert.Single(Script.Of("moveTo"))[1]));
        Assert.Equal(tasks[0].Id, Session.Selected);

        await cut.InvokeAsync(() => Session.GoTo(tasks[1].Id));
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Null(Session.Selected);
        Assert.Equal(tasks[1].Id, Session.Focus);
        Assert.Null(BoundOf(cut));
        cut.WaitForAssertion(() => Assert.Equal(2, Passage(cut).Number));
        AssertSame(cut.Instance.Layout.Reach(World.World, tasks[1].Id), Passage(cut).To);
        Assert.Single(Script.Of("moveTo"));
    }
}
