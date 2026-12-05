using System.Globalization;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneDependencyTests
{
    private static readonly WorldView World = Scenes.Load("plan-tree")!.World;

    private static string Plan(int number) => WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, number));

    private static string Step(int plan, string letter) => $"{Plan(plan)}/{letter}";

    private static WorldLink Link(string from, string to) => World.Links.Single(l => l.From == from && l.To == to);

    private static void AssertBeforeAboveAndAfterBelow(PlaneLayout layout)
    {
        var box = layout.Bound!.Box;
        string[] before = [Step(1, "a"), Step(1, "b")];
        string[] after = [Step(1, "f"), Step(2, "b")];

        Assert.All(before, id => Assert.True(layout.ProxyFor(World, id)!.Mark.Y + PlaneLayout.PartRadius < box.Y));
        Assert.All(after, id => Assert.True(layout.ProxyFor(World, id)!.Mark.Y - PlaneLayout.PartRadius > box.Y + box.Height));
        Assert.All(before.Concat(after), id => Assert.Equal(id, layout.ProxyFor(World, id)!.Of));
        Assert.All(before, id => Assert.True(layout.NameLine < layout.ProxyFor(World, id)!.Mark.Y - PlaneLayout.PartRadius));
        InScene.AssertApart(layout.Proxies.Select(p => p.Mark).Concat(layout.Marks), "proxies and marks");
        Assert.Equal(
            before.Select(id => Link(id, Step(1, "d")).Id).Concat(after.Select(id => Link(Step(1, "d"), id).Id)),
            layout.Joins.Select(j => j.Link));
        AssertNoJoinCrossesAName(layout);
    }

    private static void AssertNoJoinCrossesAName(PlaneLayout layout) => Assert.All(layout.Joins, join =>
    {
        var ends = join.Path.Split(['M', 'L', ' '], StringSplitOptions.RemoveEmptyEntries).Select(n => double.Parse(n, CultureInfo.InvariantCulture)).ToArray();
        Assert.All(layout.Proxies, proxy =>
        {
            var name = PlaneLayout.NameOf(proxy.Mark);
            Assert.DoesNotContain(Enumerable.Range(0, 1001).Select(i => i / 1000d), t =>
            {
                var (x, y) = (ends[0] + (t * (ends[2] - ends[0])), ends[1] + (t * (ends[3] - ends[1])));
                return x > name.X + 0.1 && x < name.X + name.Width - 0.1 && y > name.Y + 0.1 && y < name.Y + name.Height - 0.1;
            });
        });
    });

    [Fact]
    public void A_steps_scene_has_what_it_comes_after_above_and_what_comes_after_it_below_from_either_plan() =>
        AssertBeforeAboveAndAfterBelow(InScene.AssertSound(World, Step(1, "d")));

    [Fact]
    public void The_scene_of_a_steps_task_has_the_same_for_the_step_and_its_flow_still_comes_in_at_the_left()
    {
        var task = World.Children(Step(1, "d")).First(n => n.Kind == NodeKind.Task).Id;

        var layout = InScene.AssertSound(World, task);

        AssertBeforeAboveAndAfterBelow(layout);
        Assert.Equal(Step(1, "d"), layout.FlowIn!.Of);
        Assert.True(layout.FlowIn.Mark.X < layout.Bound!.Box.X);
    }

    [Theory]
    [InlineData(1, "e", 2, "a")]
    [InlineData(2, "b", 1, "d")]
    public void A_plans_scene_has_a_proxy_of_each_step_of_another_plan_that_is_waited_on_and_none_of_one_that_waits(int plan, string waiting, int other, string waited)
    {
        var layout = InScene.AssertSound(World, Plan(plan));

        var proxy = Assert.Single(layout.Proxies, p => World.Find(p.Of)!.Kind != NodeKind.Desk);
        Assert.Equal(Step(other, waited), proxy.Of);
        Assert.Same(proxy, layout.ProxyFor(World, Step(other, waited)));
        var link = Link(Step(other, waited), Step(plan, waiting));
        Assert.NotNull(layout.AcrossOf(link.Id));
        Assert.True(layout.Clear(proxy.Mark, layout.Find(Step(plan, waiting))!));
        Assert.Empty(layout.Joins);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    [InlineData(8)]
    public void Many_steps_on_one_side_stand_apart_and_the_name_stays_over_them(int many)
    {
        // The first step comes after every other of the first half, and every other of the second after it.
        var made = MadePlan.World((2 * many) + 1, s => s == 0 ? [.. Enumerable.Range(1, many)] : s > many ? [0] : [], tasks: s => s == 0 ? 2 : 0);

        var layout = InScene.AssertSound(made, MadePlan.Step(0));

        Assert.Equal(2 * many, layout.Joins.Count);
        AssertNoJoinCrossesAName(layout);
        var box = layout.Bound!.Box;
        Assert.Equal(many, layout.Proxies.Count(p => p.Mark.Y < box.Y));
        Assert.Equal(many, layout.Proxies.Count(p => p.Mark.Y > box.Y + box.Height));
        Assert.All(layout.Proxies, p => Assert.All(layout.Proxies.Where(q => q != p && q.Mark.Y == p.Mark.Y), q => Assert.True(Math.Abs(q.Mark.X - p.Mark.X) >= PlaneLayout.NamedPitch)));
    }

    [Fact]
    public void Several_steps_of_another_plan_waited_on_stand_apart_with_lines_through_no_mark()
    {
        var made = MadePlan.World(3, s => s == 0 ? [] : [s - 1]);
        var there = WorldView.PlanNodeId("r", new Address("TST", Addresses.Plan, 2));
        var others = Enumerable.Range(0, 5).Select(n => new WorldNode { Id = $"{there}/o{n}", Kind = NodeKind.PlanStep, Label = $"o{n}", Parent = there, Repository = "r" }).ToList();
        var world = new WorldView(
            [.. made.Nodes, new WorldNode { Id = there, Kind = NodeKind.Plan, Label = "other", Parent = WorldView.DeskNodeId("r"), Repository = "r" }, .. others],
            [.. made.Links, .. others.Select((o, n) => new WorldLink(o.Id, MadePlan.Step(n % 3), LinkKind.ComesBefore, LinkState.Waiting))]);

        var layout = InScene.AssertSound(world, MadePlan.Plan);

        Assert.All(others, o => Assert.NotNull(layout.ProxyFor(world, o.Id)));
        Assert.All(others.Select((o, n) => (o, n)), w => Assert.True(layout.Clear(layout.ProxyFor(world, w.o.Id)!.Mark, layout.Find(MadePlan.Step(w.n % 3))!)));
    }

    [Fact]
    public void A_selected_wait_on_another_plans_step_stays_in_the_plan_of_the_step_that_waits()
    {
        var session = new WorldSession();
        session.Show(World);

        session.Select(Link(Step(2, "a"), Step(1, "e")).Id);

        Assert.Equal(Plan(1), session.Scope);
    }
}
