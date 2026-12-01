using Bunit;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneStateTests : PlaneContext
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    private static AngleSharp.Dom.IElement StateSign(AngleSharp.Dom.IElement mark) =>
        mark.Children.First(c => c.ClassList.Contains("sign") && !c.ClassList.Contains("sign-stalled") && !c.ClassList.Contains("waiting-count"));

    [Fact]
    public void Every_state_has_a_sign_of_its_own_name_and_its_own_shape()
    {
        var signs = Enum.GetValues<NodeState>().Select(PlaneIcons.Sign).ToList();

        Assert.Equal(signs.Count, signs.Select(s => s.Name).Distinct().Count());
        Assert.Equal(signs.Count, signs.Select(s => s.Path).Distinct().Count());
        Assert.DoesNotContain(PlaneIcons.Stalled, signs.Select(s => s.Path));
        Assert.All(signs, s => Assert.NotEmpty(s.Path));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public async Task A_mark_shows_its_state_by_a_colour_class_and_by_the_sign_of_that_state(string scene)
    {
        var mock = Open(scene);
        var cut = RenderPlane();
        await Settle(cut, 1, mock.Repositories[0].Key);

        var centres = Marks(cut).Where(m => (Kind(m.Value) == "repository" || (Kind(m.Value) == "desk" && m.Value.QuerySelector(".waiting-count") is not null)) && mock.World.Find(m.Key)!.State != NodeState.Failed).ToList();
        var shown = Marks(cut).Where(m => !centres.Contains(m)).ToList();

        Assert.All(centres, m => Assert.DoesNotContain(m.Value.Children, c => c.ClassList.Contains("sign") && !c.ClassList.Contains("waiting-count") && !c.ClassList.Contains("sign-stalled")));

        Assert.NotEmpty(shown);
        Assert.All(shown, pair =>
        {
            var sign = PlaneIcons.Sign(mock.World.Find(pair.Key)!.State);
            Assert.Contains(sign.Name, pair.Value.ClassList);
            Assert.Contains($"sign-{sign.Name}", StateSign(pair.Value).ClassList);
            Assert.Equal(sign.Path, StateSign(pair.Value).QuerySelector("path")!.GetAttribute("d"));
        });
        var shapes = shown.GroupBy(p => mock.World.Find(p.Key)!.State, p => StateSign(p.Value).QuerySelector("path")!.GetAttribute("d")).ToList();
        Assert.All(shapes, g => Assert.Single(g.Distinct()));
        Assert.Equal(shapes.Count, shapes.Select(g => g.First()).Distinct().Count());
    }

    [Fact]
    public async Task A_tasks_mark_with_no_ring_has_an_arc_whose_dash_is_the_share_of_its_steps_done_and_one_with_a_ring_has_none()
    {
        var mock = Open("three-repositories");
        var cut = RenderPlane();
        await Settle(cut, 0.4, "demo");

        var tasks = Marks(cut).Where(m => Kind(m.Value) == "task").ToList();
        var ringed = tasks.Where(t => t.Value.QuerySelector(".held") is not null).ToList();
        var plain = tasks.Except(ringed).ToList();

        Assert.NotEmpty(ringed);
        Assert.NotEmpty(plain);
        Assert.All(ringed, t => Assert.DoesNotContain(t.Value.Children, c => c.ClassList.Contains("progress")));
        Assert.All(plain, t =>
        {
            var progress = mock.World.Find(t.Key)!.Progress!;
            var arc = t.Value.Children.Single(c => c.ClassList.Contains("progress"));
            Assert.Equal($"{PlaneIcons.N(100d * progress.Done / progress.Total)} 100", arc.GetAttribute("stroke-dasharray"));
            Assert.Equal("rotate(-90)", arc.GetAttribute("transform"));
        });
    }

    [Theory]
    [InlineData(0, 4, "0 100")]
    [InlineData(1, 3, "33.33 100")]
    [InlineData(3, 4, "75 100")]
    [InlineData(5, 5, "100 100")]
    public void The_dash_of_a_tasks_arc_is_the_share_of_its_steps_done(int done, int total, string dash)
    {
        Open("quiet-task", show: false);
        var world = new WorldView(
            [
                new WorldNode { Id = "r", Kind = NodeKind.Repository, Label = "r", Repository = "r" },
                new WorldNode { Id = "r/t", Kind = NodeKind.Task, Label = "t", Parent = "r", Repository = "r", TaskId = "t", Live = true, Progress = new Progress(done, total) },
            ],
            []);
        Session.Show(world);

        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));

        Assert.Equal(dash, Marks(cut)["r/t"].Children.Single(c => c.ClassList.Contains("progress")).GetAttribute("stroke-dasharray"));
    }

    [Fact]
    public async Task A_running_agent_with_no_ring_has_a_turning_arc_and_no_other_agent_has_one()
    {
        var mock = Open("swarm");

        var cut = RenderPlane();
        await Settle(cut, 1, "demo");

        var agents = new List<(bool Running, bool Ring, bool Turning)>();
        foreach (var task in mock.World.Nodes.Where(n => n.Kind == NodeKind.Task && mock.World.Children(n.Id).Any()))
        {
            Enter(cut, task.Id);
            agents.AddRange(Marks(cut).Where(m => Kind(m.Value) == "agent")
                .Select(a => (mock.World.Find(a.Key)!.State == NodeState.Running, a.Value.QuerySelector(".held") is not null, a.Value.Children.Any(c => c.ClassList.Contains("turning")))));
        }

        Assert.Contains(agents, a => a.Running && a.Ring);
        Assert.Contains(agents, a => !a.Running);
        Assert.All(agents, a => Assert.Equal(a.Running && !a.Ring, a.Turning));
    }

    [Fact]
    public async Task A_stalled_node_carries_the_stalled_sign_and_no_other_does()
    {
        var mock = Open("three-repositories");
        var cut = RenderPlane();
        await Settle(cut, 0.4, "demo");

        var marks = Marks(cut);

        Assert.Contains(marks, m => mock.World.Find(m.Key)!.Stalled);
        Assert.All(marks, pair =>
        {
            var stalled = pair.Value.Children.Where(c => c.ClassList.Contains("sign-stalled")).ToList();
            Assert.Equal(mock.World.Find(pair.Key)!.Stalled, stalled.Count == 1);
            Assert.Equal(mock.World.Find(pair.Key)!.Stalled, pair.Value.ClassList.Contains("stalled"));
            Assert.All(stalled, s => Assert.Equal(PlaneIcons.Stalled, s.QuerySelector("path")!.GetAttribute("d")));
        });
    }
}
