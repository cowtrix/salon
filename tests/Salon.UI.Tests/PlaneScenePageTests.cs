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

    private static List<string> Dots(AngleSharp.Dom.IElement mark) => [.. mark.QuerySelectorAll("circle.held").Select(d => d.ClassList.Single(c => c != "held"))];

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
        Assert.Equal(PlaneIcons.N(box.CentreX), name.GetAttribute("x"));
        Assert.True(Number(name.GetAttribute("y")) < box.Y);
        Assert.True(Number(name.GetAttribute("y")) > cut.Instance.Layout.Bounds.Y);
        Assert.Empty(cut.FindAll(".region"));
        Assert.Empty(cut.FindAll(".rest"));
        Assert.Equal(World.World.Children(within.Id).Select(n => n.Id).Order(StringComparer.Ordinal), Marks(cut).Keys.Order(StringComparer.Ordinal));
        Assert.All(Marks(cut), pair => Assert.Contains(At(cut.Instance.Layout.Find(pair.Key)!), pair.Value.GetAttribute("style")));
        return bound;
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
    public async Task Selecting_a_plan_draws_its_steps_alone_inside_a_square_bound_with_the_plans_name_over_it()
    {
        var cut = await Drawn("plans");
        var plan = Plan();

        Enter(cut, plan.Id);

        var bound = AssertBound(cut, plan, "plan", plan.Label);
        var box = cut.Instance.Layout.Bound!.Box;
        var rect = bound.QuerySelector("rect.bound-box")!;
        Assert.Equal(
            (PlaneIcons.N(box.X), PlaneIcons.N(box.Y), PlaneIcons.N(box.Width), PlaneIcons.N(box.Height)),
            (rect.GetAttribute("x"), rect.GetAttribute("y"), rect.GetAttribute("width"), rect.GetAttribute("height")));
        Assert.Empty(bound.QuerySelectorAll("circle"));
        Assert.Equal(8, Marks(cut).Count);
        Assert.All(Marks(cut).Values, m => Assert.Equal("planstep", Kind(m)));
    }

    [Fact]
    public async Task Selecting_a_step_that_has_tasks_draws_them_alone_inside_a_round_bound_named_by_the_steps_address_and_text()
    {
        var cut = await Drawn("plans");
        var step = World.World.Nodes.First(n => n.Kind == NodeKind.PlanStep && World.World.Children(n.Id).Count() > 1);

        Enter(cut, step.Id);

        var bound = AssertBound(cut, step, "planstep", $"{step.Address} {step.Text}");
        Assert.NotNull(bound.QuerySelector("circle.bound-box"));
        Assert.Empty(bound.QuerySelectorAll("rect"));
        Assert.All(Marks(cut).Values, m => Assert.Equal("task", Kind(m)));
        Assert.All(Marks(cut).Keys, id => Assert.Equal(PlaneLayout.TaskRadius, cut.Instance.Layout.Find(id)!.R));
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
        var box = cut.Instance.Layout.Bound!.Box;
        var circle = bound.QuerySelector("circle.bound-box")!;
        Assert.Equal(
            (PlaneIcons.N(box.CentreX), PlaneIcons.N(box.CentreY), PlaneIcons.N(box.Width / 2)),
            (circle.GetAttribute("cx"), circle.GetAttribute("cy"), circle.GetAttribute("r")));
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
            Assert.Equal(States(World.World.Children(agent.Id)), Dots(Marks(cut)[agent.Id]));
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
    public async Task A_plans_scene_has_a_line_in_from_its_left_edge_to_each_step_that_comes_after_none_and_a_line_out_from_each_gate()
    {
        var cut = await Drawn("plans");
        var plan = Plan();
        Enter(cut, plan.Id);
        var layout = cut.Instance.Layout;
        var box = layout.Bound!.Box;
        Mark At(string letter) => layout.Find(Step(plan, letter).Id)!;

        Assert.Equal([Step(plan, "a").Id, Step(plan, "b").Id], Of(cut, "path.spoke.out"));
        Assert.Equal([Step(plan, "e").Id, Step(plan, "h").Id], Of(cut, "path.spoke.back"));
        Assert.Equal(4, cut.FindAll("path.spoke").Count);
        Assert.All(cut.FindAll("path.spoke"), line =>
        {
            Assert.Contains("opened", line.ClassList);
            Assert.Equal("url(#plane-arrow)", line.GetAttribute("marker-end"));
            Assert.Equal("true", line.GetAttribute("aria-hidden"));
            Assert.Equal($"d: path('{line.GetAttribute("d")}')", line.GetAttribute("style"));
        });

        foreach (var (letter, line) in new[] { "a", "b" }.Zip(cut.FindAll("path.spoke.out")))
        {
            var (from, to) = Ends(line);
            Assert.Equal((box.X, At(letter).Y), from);
            Assert.Equal((At(letter).X - At(letter).R - 3, At(letter).Y), to);
        }

        // A step stands right of the first gate in its row, so its line goes down; nothing stands right of the last.
        var backs = cut.FindAll("path.spoke.back").Select(Ends).ToList();
        Assert.Contains(layout.Marks, m => m.X > At("e").X && Math.Abs(m.Y - At("e").Y) < 2 * m.R);
        Assert.Equal(((At("e").X, At("e").Y + At("e").R), (At("e").X, box.Y + box.Height)), backs[0]);
        Assert.Equal(((At("h").X + At("h").R, At("h").Y), (box.X + box.Width, At("h").Y)), backs[1]);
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
        Assert.Equal(within.Select(l => l.State.ToString().ToLowerInvariant()).Order(), drawn.Select(p => p.ClassList.ElementAt(2)).Order());
        Assert.Equal(["live", "waiting"], drawn.Select(p => p.ClassList.ElementAt(2)).Distinct().Order());
        Assert.All(drawn, p => Assert.Equal("url(#plane-arrow)", p.GetAttribute("marker-end")));
        Assert.Equal(drawn.Count, cut.FindAll("path.link").Count);

        foreach (var link in within)
        {
            var path = drawn.Single(p => p.GetAttribute("aria-label") == Session.SpokenName(link));
            var (from, to) = Ends(path);
            Assert.Equal(cut.Instance.Layout.Find(link.From)!.R, Far(from, cut.Instance.Layout.Find(link.From)!), 0.1);
            Assert.Equal(cut.Instance.Layout.Find(link.To)!.R + 3, Far(to, cut.Instance.Layout.Find(link.To)!), 0.1);
        }

        Enter(cut, Plan(live: false).Id);

        Assert.Equal(["done", "done"], cut.FindAll("path.link.comesbefore").Select(p => p.ClassList.ElementAt(2)));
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

    [Theory]
    [InlineData("review-loop")]
    [InlineData("three-repositories")]
    public async Task A_tasks_scene_has_its_links_between_its_parts_and_one_line_in_to_the_first_and_one_out_from_the_last(string scene)
    {
        var cut = await Drawn(scene);
        var world = World.World;
        var task = world.Nodes.First(n => n.Kind == NodeKind.Task && world.Links.Any(l => l.Kind == LinkKind.HandsOverTo && world.Find(l.From)!.Parent == n.Id));
        var within = world.Links.Where(l => world.Find(l.From)!.Parent == task.Id && world.Find(l.To)!.Parent == task.Id).ToList();
        var flow = world.Children(task.Id).Where(PlaneLayout.IsFlow).ToList();
        Assert.DoesNotContain(cut.FindAll("path.link").Select(p => p.GetAttribute("aria-label")), within.Select(Session.SpokenName).Contains);

        Enter(cut, task.Id);

        var hands = within.Where(l => l.Kind == LinkKind.HandsOverTo).ToList();
        Assert.NotEmpty(hands);
        Assert.Equal(hands.Select(Session.SpokenName).Order(), cut.FindAll("path.link.handsoverto").Select(p => p.GetAttribute("aria-label")!).Order());
        Assert.Subset(cut.FindAll("path.link").Select(p => p.GetAttribute("aria-label")!).ToHashSet(), within.Select(Session.SpokenName).ToHashSet());
        Assert.Equal([flow[0].Id], Of(cut, "path.spoke.out"));
        Assert.Equal([flow[^1].Id], Of(cut, "path.spoke.back"));
        Assert.Equal(2, cut.FindAll("path.spoke").Count);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_task_with_one_part_has_its_line_in_from_the_left_and_its_line_out_to_the_right_and_they_share_no_ground(bool board)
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
        var (start, into) = Ends(cut.Find("path.spoke.out"));
        var (from, end) = Ends(cut.Find("path.spoke.back"));
        Assert.All(new[] { start, into, from, end }, at => Assert.Equal(part.Y, at.Y, 0.5));
        Assert.True(start.X < into.X && into.X < part.X, "the line in comes from the left");
        Assert.True(part.X < from.X && from.X < end.X, "the line out goes to the right");
        var radius = layout.Bound!.Box.Width / 2;
        var centre = new Mark("", layout.Bound.Box.CentreX, layout.Bound.Box.CentreY, 0);
        Assert.Equal(radius, Far(start, centre), 0.5);
        Assert.Equal(radius, Far(end, centre), 0.5);
    }

    [Theory]
    [InlineData("concept")]
    [InlineData("swarm")]
    public async Task A_link_between_an_agent_and_the_Desk_ends_at_the_tasks_mark_at_the_top_and_in_the_tasks_scene_runs_between_the_agent_and_far_out_of_the_picture(string scene)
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
        var (a, b) = Ends(Path());
        var (atTask, atDesk) = fromAgent ? (a, b) : (b, a);
        Assert.Null(top.Find(agent.Id));
        Assert.InRange(Far(atTask, top.Find(task)!), top.Find(task)!.R - 0.1, top.Find(task)!.R + 3.1);
        Assert.InRange(Far(atDesk, top.Find(desk)!), top.Find(desk)!.R - 0.1, top.Find(desk)!.R + 3.1);

        Enter(cut, task);

        var layout = cut.Instance.Layout;
        var box = layout.Bound!.Box;
        var centre = new Mark("", box.CentreX, box.CentreY, 0);
        var mark = layout.Find(agent.Id)!;
        (a, b) = Ends(Path());
        var (near, far) = fromAgent ? (a, b) : (b, a);
        Assert.InRange(Far(near, mark), mark.R - 0.1, mark.R + 3.1);
        Assert.Equal(SkinPlane.FarOff * Math.Max(box.Width, box.Height), Far(far, mark), 0.5);
        var picture = layout.Bounds;
        Assert.False(picture.Holds(far.X, far.Y));

        // Turned from straight out, so that it lies on no line from the mark to the bound's edge.
        var outward = Made.Apart(mark, centre) < 1 ? -Math.PI / 2 : Math.Atan2(mark.Y - centre.Y, mark.X - centre.X);
        Assert.Equal(Math.Cos(outward + SkinPlane.FarTurn) * Far(far, mark), far.X - mark.X, 0.5);
        Assert.Equal(Math.Sin(outward + SkinPlane.FarTurn) * Far(far, mark), far.Y - mark.Y, 0.5);
        Assert.Contains(link.Kind.ToString().ToLowerInvariant(), Path().ClassList);
        Assert.Equal("url(#plane-arrow)", Path().GetAttribute("marker-end"));
    }

    [Fact]
    public void A_link_between_two_things_that_one_mark_stands_for_is_not_drawn_and_neither_is_one_to_a_thing_with_no_mark_at_the_top()
    {
        var made = Made.World(new Shape("r", 2, 25, Parts: 2));
        var (first, second, hidden) = (Made.TaskId("r", "L00"), Made.TaskId("r", "L01"), Made.TaskId("r", "F24"));
        WorldLink within = new($"{first}/p0", $"{first}/p1", LinkKind.HandsOverTo, LinkState.Done);
        WorldLink across = new($"{first}/p1", $"{second}/p0", LinkKind.Spawned, LinkState.Done);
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

        Enter(cut, second);

        Assert.Equal([Session.SpokenName(across)], cut.FindAll("path.link").Select(p => p.GetAttribute("aria-label")));
        (from, to) = Ends(cut.Find("path.link"));
        Assert.Equal(PlaneLayout.PartRadius + 3, Far(to, cut.Instance.Layout.Find($"{second}/p0")!), 0.1);
        Assert.False(cut.Instance.Layout.Bounds.Holds(from.X, from.Y));
    }

    [Fact]
    public async Task At_the_top_a_plan_that_runs_has_a_dot_for_each_step_in_its_state_and_a_task_one_for_each_part_of_its_flow_and_a_small_mark_none()
    {
        var cut = await Drawn("plans");
        var world = World.World;
        var layout = cut.Instance.Layout;
        var marks = Marks(cut);
        var plan = Plan();

        Assert.Equal(States(world.Children(plan.Id)), Dots(marks[plan.Id]));
        Assert.Equal(8, Dots(marks[plan.Id]).Count);
        Assert.True(Dots(marks[plan.Id]).Distinct().Count() > 1);

        var tasks = marks.Keys.Select(id => world.Find(id)!).Where(n => n.Kind == NodeKind.Task).ToList();
        var large = tasks.Where(t => layout.Find(t.Id)!.R >= PlaneLayout.PartRadius).ToList();
        var small = tasks.Except(large).ToList();
        Assert.NotEmpty(large);
        Assert.NotEmpty(small);
        Assert.Contains(small, t => world.Children(t.Id).Any());
        Assert.All(large, t => Assert.Equal(States(world.Children(t.Id).Where(PlaneLayout.IsFlow)), Dots(marks[t.Id])));
        Assert.Contains(large, t => Dots(marks[t.Id]).Count > 1);
        Assert.All(small, t => Assert.Empty(Dots(marks[t.Id])));

        Assert.Equal(PlaneLayout.FinishedRadius, layout.Find(Plan(live: false).Id)!.R);
        Assert.Empty(Dots(marks[Plan(live: false).Id]));
        Assert.Empty(Dots(marks[WorldView.DeskNodeId("demo")]));
    }

    [Fact]
    public async Task In_a_plans_scene_a_step_has_a_dot_for_each_of_its_tasks_and_a_step_with_none_has_no_dot()
    {
        var cut = await Drawn("plans");
        foreach (var plan in new[] { Plan(), Plan(live: false) })
        {
            Enter(cut, plan.Id);
            var marks = Marks(cut);

            Assert.All(World.World.Children(plan.Id), step => Assert.Equal(States(World.World.Children(step.Id)), Dots(marks[step.Id])));
            Assert.Contains(World.World.Children(plan.Id), step => Dots(marks[step.Id]).Count > 0);
            Assert.Contains(World.World.Children(plan.Id), step => Dots(marks[step.Id]).Count == 0);
        }
    }

    [Fact]
    public async Task In_a_tasks_scene_a_part_that_holds_nothing_has_no_dot_and_a_board_none()
    {
        var cut = await Drawn("swarm");
        var task = World.World.Nodes.First(n => n.Kind == NodeKind.Task && World.World.Children(n.Id).Any(c => c.Kind == NodeKind.Board));

        Enter(cut, task.Id);

        Assert.All(Marks(cut), pair => Assert.Equal(
            World.World.Find(pair.Key)!.Kind == NodeKind.Agent ? States(World.World.Children(pair.Key)) : [],
            Dots(pair.Value)));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(40)]
    [InlineData(60)]
    public void However_many_dots_a_mark_has_each_lies_inside_the_mark_and_on_no_other_and_takes_no_press(int steps)
    {
        var cut = Draw(MadePlan.Chain(steps));
        var mark = Marks(cut)[MadePlan.Plan];
        var r = cut.Instance.Layout.Find(MadePlan.Plan)!.R;

        var dots = mark.QuerySelectorAll("circle.held").Select(d => new Mark("", Number(d.GetAttribute("cx")), Number(d.GetAttribute("cy")), Number(d.GetAttribute("r")))).ToList();

        Assert.Equal(steps, dots.Count);
        Assert.All(dots, d => Assert.True(d.R > 0 && Math.Sqrt((d.X * d.X) + (d.Y * d.Y)) + d.R <= r, $"a dot at {d.X}, {d.Y} leaves the mark"));
        Assert.All(dots, d => Assert.True(d.Y > 0, "a dot stands in the upper half, where the sign is"));
        for (var i = 0; i < dots.Count; i++)
        {
            for (var j = i + 1; j < dots.Count; j++)
            {
                Assert.True(Made.Apart(dots[i], dots[j]) >= dots[i].R + dots[j].R, $"dots {i} and {j} of {steps} overlap");
            }
        }

        Assert.Equal(0, dots.Sum(d => d.X), 0.5);
        Assert.Matches(@"\.mark \.held \{[^}]*pointer-events: none", Sources.Wwwroot("salon.css"));
        Assert.Empty(mark.QuerySelectorAll("circle.held[role], circle.held title"));
    }

    [Fact]
    public async Task What_is_drawn_in_a_mark_with_dots_is_lifted_and_in_a_mark_without_is_not()
    {
        var cut = await Drawn("plans");
        var marks = Marks(cut);
        var plan = marks[Plan().Id];
        var ended = marks[Plan(live: false).Id];

        Assert.StartsWith("translate(0, -", plan.QuerySelector("path.glyph")!.GetAttribute("transform"));
        Assert.StartsWith("scale(", ended.QuerySelector("path.glyph")!.GetAttribute("transform")!.TrimStart());

        Enter(cut, Plan().Id);
        var steps = Marks(cut).Values.Where(m => m.QuerySelector("text.letter") is not null).ToList();

        Assert.Contains(steps, m => Dots(m).Count > 0);
        Assert.Contains(steps, m => Dots(m).Count == 0);
        Assert.All(steps, m => Assert.Equal(Dots(m).Count > 0, m.QuerySelector("text.letter")!.GetAttribute("y") is { } y && Number(y) < 0));
    }

    [Fact]
    public async Task A_step_is_labelled_with_the_start_of_its_text_and_a_gate_with_its_letter_before_it()
    {
        var cut = await Drawn("plans");
        var plan = Plan();
        Enter(cut, plan.Id);
        var marks = Marks(cut);

        Assert.All(World.World.Children(plan.Id), step =>
        {
            var gate = step.Marks.Contains("gate");
            var label = marks[step.Id].QuerySelector("text.label")!.TextContent;
            var whole = gate ? $"{step.Letter} {step.Text}" : step.Text!;
            Assert.InRange(label.Length, 2, 22);
            Assert.True(label == whole || whole.StartsWith(label[..^1], StringComparison.Ordinal), $"'{label}' is not the start of '{whole}'");
            Assert.Equal(gate, marks[step.Id].QuerySelector("text.letter") is null);
        });
        Assert.Contains(World.World.Children(plan.Id), step => step.Text!.Length > 22);
    }

    private static void Press<T>(IRenderedComponent<T> cut, string key)
        where T : Microsoft.AspNetCore.Components.IComponent => cut.Find(".plane").KeyDown(new KeyboardEventArgs { Key = key });

    [Fact]
    public async Task Escape_goes_up_one_scene_at_a_time_with_focus_on_what_was_left_and_the_module_is_shown_each_scene()
    {
        Open("plans");
        var page = RenderPage();
        page.WaitForState(() => page.FindAll(".mark").Count > 0);
        var plane = page.FindComponent<SkinPlane>().Instance;
        var world = World.World;
        var plan = Plan();
        var step = world.Children(plan.Id).First(s => world.Children(s.Id).Any(t => world.Children(t.Id).Any()));
        var task = world.Children(step.Id).First(t => world.Children(t.Id).Any());
        var part = world.Children(task.Id).First();

        await page.InvokeAsync(() => Session.Select(part.Id));
        page.WaitForAssertion(() => Assert.Equal(task.Id, BoundOf(page)));
        Assert.Contains("selected", Marks(page)[part.Id].ClassList);
        page.WaitForAssertion(() => AssertShowsScene(Assert.Single(Script.Of("show"))[1], plane.Layout));

        void AssertWent(string? selected, string focus, int shows)
        {
            Assert.Equal((selected, focus), (Session.Selected, Session.Focus));
            page.WaitForAssertion(() => Assert.Equal(selected, BoundOf(page)));
            Assert.Equal([focus], page.FindAll(".mark.focused").Select(NodeId));
            Assert.Empty(page.FindAll(".mark.selected"));
            Assert.Equal($"mark:{focus}", page.Find(".plane").GetAttribute("aria-activedescendant"));
            page.WaitForAssertion(() => Assert.Equal(shows, Script.Of("show").Count()));
            Assert.Equal(selected, plane.Layout.Scope);
        }

        Press(page, "Escape");
        AssertWent(step.Id, task.Id, 2);
        AssertShowsScene(Script.Of("show").Last()[1], plane.Layout);

        Press(page, "Escape");
        AssertWent(plan.Id, step.Id, 3);
        AssertShowsScene(Script.Of("show").Last()[1], plane.Layout);

        Press(page, "Escape");
        AssertWent(null, plan.Id, 4);
        Assert.NotEmpty(page.FindAll(".region"));
        Assert.Empty(Script.Of("moveTo"));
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

        Press(page, "Enter");

        Assert.Equal((first.Id, first.Id), (Session.Selected, Session.Focus));
        page.WaitForAssertion(() => Assert.Equal(first.Id, BoundOf(page)));

        Press(page, "Enter");

        Assert.Equal(Session.Children(first.Id)[0].Id, Session.Focus);
        Assert.Equal(first.Id, Session.Selected);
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
    public async Task Enter_on_a_step_with_no_task_selects_it_in_its_plans_scene()
    {
        var cut = await Drawn("plans");
        var plan = Plan();
        var gate = Step(plan, "h");
        Enter(cut, plan.Id);
        while (Session.Focus != gate.Id)
        {
            Assert.True(Session.Focus == plan.Id ? Session.Move(FocusMove.In) : Session.Move(FocusMove.Next));
        }

        Press(cut, "Enter");
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Equal(gate.Id, Session.Selected);
        Assert.Equal(plan.Id, BoundOf(cut));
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
    public async Task The_module_is_told_to_show_a_scene_when_the_scope_changes_and_its_size_and_nothing_when_the_selection_moves_within_it()
    {
        var cut = await Drawn("three-repositories");
        var tasks = World.World.Nodes.Where(n => n.Kind == NodeKind.Task && n.Live && World.World.Children(n.Id).Count() > 1).Take(2).ToList();
        var top = cut.Instance.Layout.Bounds;
        Assert.Empty(Script.Of("show"));
        Assert.Empty(Script.Of("resize"));

        Enter(cut, tasks[0].Id);

        cut.WaitForAssertion(() => Assert.Single(Script.Of("show")));
        AssertShowsScene(Script.Of("show").Single()[1], cut.Instance.Layout);
        Assert.NotEqual(top, cut.Instance.Layout.Bounds);
        Assert.Equal(cut.Instance.Layout.Bounds, Assert.Single(Script.Of("resize"))[1]);
        Assert.True(
            Script.Calls.FindIndex(c => c.Name == "resize") < Script.Calls.FindIndex(c => c.Name == "show"),
            "the view is put on the scene before the module knows how large the picture is");
        Assert.Empty(Script.Of("moveTo"));
        var calls = Script.Calls.Count;

        await SettleOver(cut, 0.5);
        Enter(cut, World.World.Children(tasks[0].Id).First().Id);
        Enter(cut, World.World.Children(tasks[0].Id).Last().Id);
        Enter(cut, tasks[0].Id);

        Assert.Equal(calls, Script.Calls.Count);

        Enter(cut, World.World.Children(tasks[1].Id).First().Id);

        cut.WaitForAssertion(() => Assert.Equal(2, Script.Of("show").Count()));
        Assert.Equal(tasks[1].Id, cut.Instance.Layout.Scope);
        AssertShowsScene(Script.Of("show").Last()[1], cut.Instance.Layout);

        Enter(cut, null);

        cut.WaitForAssertion(() => Assert.Equal(3, Script.Of("show").Count()));
        Assert.Equal(top, cut.Instance.Layout.Bounds);
        Assert.Equal(top, Script.Of("resize").Last()[1]);
        Assert.Empty(Script.Of("moveTo"));
    }

    [Fact]
    public async Task Going_to_a_thing_that_is_in_the_scene_moves_the_view_to_the_scene_and_to_one_outside_it_leaves_the_scene_and_shows_that_thing_at_the_top()
    {
        var cut = await Drawn("three-repositories");
        var tasks = World.World.Nodes.Where(n => n is { Kind: NodeKind.Task, Live: true, Repository: "demo" } && World.World.Children(n.Id).Any()).Take(2).ToList();
        Enter(cut, tasks[0].Id);
        var part = World.World.Children(tasks[0].Id).First();

        await cut.InvokeAsync(() => Session.GoTo(part.Id));

        cut.WaitForAssertion(() => Assert.Equal(SkinPlane.Frame(cut.Instance.Layout.Bound!.Box), Assert.Single(Script.Of("moveTo"))[1]));
        Assert.Equal(tasks[0].Id, Session.Selected);

        await cut.InvokeAsync(() => Session.GoTo(tasks[1].Id));
        cut.Render(p => p.Add(x => x.World, World.World));

        Assert.Null(Session.Selected);
        Assert.Equal(tasks[1].Id, Session.Focus);
        Assert.Null(BoundOf(cut));
        cut.WaitForAssertion(() => Assert.Equal(2, Script.Of("show").Count()));
        Assert.Equal(cut.Instance.Layout.Reach(World.World, tasks[1].Id), Script.Of("show").Last()[1]);
        Assert.Single(Script.Of("moveTo"));
    }
}
