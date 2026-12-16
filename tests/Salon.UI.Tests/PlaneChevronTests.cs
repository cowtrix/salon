using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using Salon.Core;
using Salon.UI.Plane;

namespace Salon.UI.Tests;

public class PlaneChevronTests : PlaneContext
{
    private static List<(double X, double Y)> Numbers(string d) =>
        [.. Regex.Matches(d, @"-?\d+(\.\d+)?").Chunk(2).Select(c => (double.Parse(c[0].Value, CultureInfo.InvariantCulture), double.Parse(c[1].Value, CultureInfo.InvariantCulture)))];

    /// <summary>The tip of each head: the middle point of its three.</summary>
    private static List<(double X, double Y)> Tips(string chevrons) => [.. Numbers(chevrons).Chunk(3).Select(c => c[1])];

    [Theory]
    [InlineData(440)]
    [InlineData(1000)]
    public void Heads_along_a_long_link_leave_equal_wide_gaps_with_their_points_forward_and_one_at_each_end(int length)
    {
        var heads = Numbers(PlaneChevrons.Along($"M0 0 L{length} 0")).Chunk(3).ToList();

        // Each gap is what is seen: from a tip to the back of the next head.
        var gaps = heads.Zip(heads.Skip(1), (one, next) => next[0].X - one[1].X).ToList();
        Assert.True(gaps.Count >= 2);
        Assert.All(gaps, gap => Assert.Equal(gaps[0], gap, 0.1));
        // Wider than the 78 that was about the least before, and not so wide that the direction is lost.
        Assert.InRange(gaps[0], 85, 190);
        Assert.InRange(heads[0][1].X, 10, 20);
        Assert.Equal(length, heads[^1][1].X, 0.1);
        Assert.All(heads, head => Assert.True(head[0].X < head[1].X && head[2].X < head[1].X));
    }

    [Fact]
    public async Task A_link_from_a_step_to_the_next_has_one_head_just_clear_of_the_first_and_one_at_the_second()
    {
        Open("plan-pair");
        var cut = RenderPlane();
        await SettleOver(cut, 0.5);
        var plan = World.World.Nodes.Single(n => n.Kind == NodeKind.Plan).Id;
        Enter(cut, plan);

        var line = PlanePath.Of(cut.Find("path.link").GetAttribute("d")!);
        var tips = Tips(cut.Find("path.chevrons").GetAttribute("d")!);
        var first = cut.Instance.Layout.Find(World.World.Children(plan).First(n => n.Kind == NodeKind.PlanStep).Id)!;

        Assert.Equal(2, tips.Count);
        Assert.Equal(line[^1].X, tips[1].X, 0.1);
        Assert.Equal(line[^1].Y, tips[1].Y, 0.1);
        // The first is past the ring and the name under the first step, and much nearer to it than to the second.
        var back = tips[0].Y - PlaneChevrons.Reach - first.Y;
        Assert.InRange(back, first.R + PlaneShape.NameDrop, first.R + PlaneShape.NameDrop + 10);
        Assert.True(tips[1].Y - PlaneChevrons.Reach - tips[0].Y > 85, $"{tips[0]} and {tips[1]}");
    }

    [Fact]
    public void Heads_follow_a_routed_path_round_its_corners_and_arcs()
    {
        var tips = Tips(PlaneChevrons.Along("M0 0 L300 0 L300 100 Q300 150 350 150 A200 200 0 0 1 550 350"));

        Assert.True(tips.Count >= 6);
        Assert.Equal(tips.Count, tips.Distinct().Count());
        Assert.Equal(550, tips[^1].X, 0.1);
        Assert.Equal(350, tips[^1].Y, 0.1);
    }

    [Theory]
    [InlineData(50, 0)]
    [InlineData(200, 180)]
    public void A_link_with_little_of_it_to_be_seen_shows_only_its_end_head(int length, int covered)
    {
        var tips = Tips(PlaneChevrons.Along($"M0 0 L{length} 0", covered));

        Assert.Single(tips);
        Assert.Equal(length, tips[0].X, 0.1);
    }

    [Fact]
    public void No_head_stands_where_the_path_turns_sharply_and_one_that_turns_gently_has_its_heads()
    {
        // Heads of a link this long are due at 12, at about 112 and at its end: the corner is at 112.
        var tight = Tips(PlaneChevrons.Along("M0 0 L112 0 L112 100"));
        var gentle = Tips(PlaneChevrons.Along("M0 0 L112 0 L212 14"));

        Assert.DoesNotContain(tight, t => Math.Abs(t.X - 112) < 1 && Math.Abs(t.Y) < 1);
        Assert.Equal(2, tight.Count);
        Assert.Contains(gentle, t => Math.Abs(t.X - 112) < 1 && Math.Abs(t.Y) < 1);
        Assert.Equal(3, gentle.Count);
    }

    [Fact]
    public void A_link_that_is_one_tight_turn_still_shows_its_direction_by_its_end_head()
    {
        var tips = Tips(PlaneChevrons.Along("M0 0 L44 0 L44 44"));

        Assert.Equal((44, 44), (Math.Round(tips[^1].X), Math.Round(tips[^1].Y)));
    }

    [Fact]
    public void A_link_with_no_length_has_no_heads() => Assert.Equal("", PlaneChevrons.Along("M5 5 L5 5"));

    [Fact]
    public void A_link_between_neighbours_stays_a_straight_line_and_ends_on_the_edges_of_its_marks()
    {
        Mark a = new("a", 0, 0, 30), b = new("b", 300, 100, 30), far = new("c", 150, 400, 30);

        var path = PlaneLayout.Bent(a, b with { R = 33 }, [a, b, far]);

        var line = PlanePath.Of(path);
        Assert.Equal(30, PlanePath.Apart(line[0], (0, 0)), 0.1);
        Assert.Equal(33, PlanePath.Apart(line[^1], (300, 100)), 0.1);
        Assert.All(line, p => Assert.Equal(p.Y, p.X / 3, 0.2));
    }

    [Fact]
    public void An_external_link_with_nothing_in_its_way_bows_aside_and_still_ends_on_the_edges_of_its_marks()
    {
        Mark a = new("a", 0, 0, 30), b = new("b", 300, 100, 30), far = new("c", 150, 600, 30);

        var path = PlaneLayout.Bent(a, b with { R = 33 }, [a, b, far], PlaneLayout.ExternalBow);

        var line = PlanePath.Of(path);
        Assert.Equal(30, PlanePath.Apart(line[0], (0, 0)), 0.1);
        Assert.Equal(33, PlanePath.Apart(line[^1], (300, 100)), 0.1);
        Assert.Contains(line, p => Math.Abs(p.Y - (p.X / 3)) > 10);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(-10)]
    public void An_external_link_bows_away_from_a_mark_it_passes(double across)
    {
        Mark a = new("a", 0, 0, 30), b = new("b", 400, 0, 30), between = new("m", 200, across, 30);

        var line = PlanePath.Of(PlaneLayout.Bent(a, b with { R = 33 }, [a, b, between], PlaneLayout.ExternalBow));

        Assert.All(line, p => Assert.True(PlanePath.Apart(p, (between.X, between.Y)) >= between.R));
        Assert.Contains(line, p => Math.Sign(p.Y - across) == -Math.Sign(across) && Math.Abs(p.X - 200) < 3);
    }

    [Theory]
    [InlineData(10)]
    [InlineData(-10)]
    public void A_link_that_would_pass_a_mark_bends_away_from_it_and_still_ends_on_the_edges_of_its_marks(double across)
    {
        Mark a = new("a", 0, 0, 30), b = new("b", 400, 0, 30), between = new("m", 200, across, 30);

        var path = PlaneLayout.Bent(a, b with { R = 33 }, [a, b, between]);

        var line = PlanePath.Of(path);
        Assert.Equal(30, PlanePath.Apart(line[0], (0, 0)), 0.1);
        Assert.Equal(33, PlanePath.Apart(line[^1], (400, 0)), 0.1);
        Assert.All(line, p => Assert.True(PlanePath.Apart(p, (between.X, between.Y)) >= between.R, $"{p} is in the mark: {path}"));
        Assert.Contains(line, p => Math.Sign(p.Y - across) == -Math.Sign(across) && Math.Abs(p.X - 200) < 3);
    }

    [Fact]
    public async Task A_complete_link_is_not_drawn_at_the_top_and_is_dimmed_in_the_scene_of_its_plan()
    {
        var mock = Open("complete-link");
        var cut = RenderPlane();
        await SettleOver(cut, 0.5);
        var done = mock.World.Links.Where(l => l.State == LinkState.Done).ToList();
        Assert.NotEmpty(done);

        var names = cut.FindAll("path.link").Select(p => p.GetAttribute("aria-label")).ToList();

        Assert.DoesNotContain(names, n => done.Any(l => Session.SpokenName(l) == n));
        Assert.Empty(cut.FindAll("path.link.done"));

        // A plan's other wait on the same plan still waits, and is drawn at the top in that state.
        var waiting = mock.World.Links.Where(l => l.State == LinkState.Waiting && PlaneLayout.BetweenSteps(mock.World, l)
            && done.Any(d => mock.World.Find(d.From)?.Parent == mock.World.Find(l.From)?.Parent && mock.World.Find(d.To)?.Parent == mock.World.Find(l.To)?.Parent)).ToList();
        Assert.NotEmpty(waiting);
        Assert.Contains(names, n => waiting.Any(l => Session.SpokenName(l) == n));

        var plan = mock.World.Nodes.First(n => n.Kind == NodeKind.Plan && mock.World.Links.Any(l => l.State == LinkState.Done && mock.World.Find(l.To)?.Parent == n.Id)).Id;
        Enter(cut, plan);

        Assert.NotEmpty(cut.FindAll("path.link.done"));
    }

    [Theory]
    [MemberData(nameof(PlaneRegionCircleTests.SceneNames), MemberType = typeof(PlaneRegionCircleTests))]
    public async Task Every_link_drawn_at_the_top_or_in_a_scene_has_its_chevrons_and_none_takes_a_press(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        await SettleOver(cut, 0.5);

        foreach (var holder in InScene.Holders(World.World).Prepend(null))
        {
            Enter(cut, holder);

            var chevrons = cut.FindAll("path.chevrons");

            Assert.Equal(cut.FindAll("path.link").Count + cut.FindAll("path.join").Count, chevrons.Count);
            Assert.All(chevrons, c =>
            {
                Assert.StartsWith("M", c.GetAttribute("d"), StringComparison.Ordinal);
                Assert.Equal("true", c.GetAttribute("aria-hidden"));
                Assert.Null(c.GetAttribute("role"));
            });
        }
    }

    [Fact]
    public async Task An_external_link_of_a_plans_scene_starts_at_its_proxys_edge_and_ends_at_the_edge_of_the_step_it_reaches()
    {
        var mock = Open("external-links");
        var cut = RenderPlane();
        await SettleOver(cut, 0.5);
        var plans = mock.World.Nodes.Where(n => n.Kind == NodeKind.Plan).ToList();
        var seen = 0;
        foreach (var plan in plans)
        {
            Enter(cut, plan.Id);
            var layout = cut.Instance.Layout;
            foreach (var link in mock.World.Links.Where(l => layout.AcrossOf(l.Id) is not null))
            {
                var line = PlanePath.Of(layout.AcrossOf(link.Id)!);
                var (proxy, to) = (layout.ProxyFor(mock.World, link.From)!.Mark, layout.Find(link.To)!);

                Assert.Equal(proxy.R, PlanePath.Apart(line[0], (proxy.X, proxy.Y)), 0.1);
                Assert.Equal(to.R + 3, PlanePath.Apart(line[^1], (to.X, to.Y)), 0.1);
                seen++;
            }
        }

        Assert.True(seen >= 2);
    }
}
