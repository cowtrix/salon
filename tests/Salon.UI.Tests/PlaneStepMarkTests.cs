using System.Globalization;
using System.Text.RegularExpressions;
using Bunit;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

public class PlaneStepMarkTests : PlaneContext
{
    public static TheoryData<string> SceneNames() => [.. Scenes.All.Select(s => s.Name)];

    [Theory]
    [InlineData("tall-plan")]
    [InlineData("wide-plan")]
    public void Every_step_shows_its_letter_once_and_in_the_small_circle_only_beside_icons_or_a_gates_diamond(string scene)
    {
        Open(scene);
        var cut = RenderPlane();
        Enter(cut, World.World.Nodes.Single(n => n.Kind == NodeKind.Plan).Id);

        var marks = Marks(cut);

        Assert.All(World.World.Nodes.Where(n => n.Kind == NodeKind.PlanStep), step =>
        {
            var mark = marks[step.Id];
            var icons = mark.QuerySelectorAll("text.icon");
            Assert.Equal(step.Letter, Assert.Single(mark.QuerySelectorAll("text.letter")).TextContent);
            Assert.Equal(icons.Length > 0 || step.Marks.Contains("gate"), mark.QuerySelector("g.letter-circle text.letter") is not null);
            Assert.All(icons, icon => Assert.Equal("true", icon.GetAttribute("aria-hidden")));
        });
    }

    [Fact]
    public void A_steps_mark_takes_its_tasks_icons_as_they_arrive_and_a_fourth_changes_none_of_the_three()
    {
        var made = MadePlan.World(1, _ => [], tasks: _ => 4);
        // The world with the first of the step's tasks, oldest first, given these icons. Its nodes are listed newest
        // first, as the feed lists tasks.
        WorldView With(params string[] icons) => new(
            made.Nodes.Select(n => n.Kind == NodeKind.Task && n.TaskId![^1] - '0' is var t && t < icons.Length ? n with { Icon = icons[t] } : n).Reverse(),
            made.Links);
        Open("quiet-task", show: false);
        var plain = With();
        Session.Show(plain);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, plain).Add(x => x.Session, Session));
        Enter(cut, MadePlan.Plan);

        List<string> Shown(WorldView world)
        {
            Session.Show(world);
            cut.Render(p => p.Add(x => x.World, world));
            return [.. Marks(cut)[MadePlan.Step(0)].QuerySelectorAll("text.icon").Select(i => i.TextContent)];
        }

        Assert.Empty(Shown(plain));
        Assert.Equal(["🧹"], Shown(With("🧹")));
        Assert.Equal(["🧹", "📦", "⚡"], Shown(With("🧹", "📦", "⚡")));
        Assert.Equal(["🧹", "📦", "⚡"], Shown(With("🧹", "📦", "⚡", "🔁")));
    }

    [Theory]
    [MemberData(nameof(SceneNames))]
    public async Task No_link_or_name_in_a_plans_scene_runs_through_a_steps_letter_circle(string scene)
    {
        Open(scene);
        var cut = RenderPlane();

        foreach (var plan in World.World.Nodes.Where(n => n.Kind == NodeKind.Plan).Select(n => n.Id))
        {
            Enter(cut, plan);
            // Names are written only once the view has a zoom, and at a far one they are large in the plane's units.
            foreach (var zoom in new[] { 1, 0.2 })
            {
                await SettleOver(cut, zoom);
                var layout = cut.Instance.Layout;
                var circles = World.World.Children(plan)
                    .Where(n => n.Kind == NodeKind.PlanStep && layout.Find(n.Id) is not null)
                    .Select(n => PlaneShape.LetterCircle(layout.Find(n.Id)!))
                    .ToList();
                var lines = cut.FindAll("path.link, path.spoke").Select(p => PlaneChevrons.Flatten(p.GetAttribute("d")!)).ToList();
                var names = Marks(cut)
                    .Select(m => (Mark: layout.Find(m.Key), Drawn: m.Value))
                    .Concat(Proxies(cut).Select(p => (Mark: (Mark?)layout.Proxies.Single(x => x.Key == p.Key).Mark, Drawn: p.Value)))
                    .Where(m => m.Mark is not null)
                    .Select(m => (Mark: m.Mark!, Label: m.Drawn.QuerySelector(":scope > text.label[y]")))
                    .Where(m => m.Label is not null)
                    .Select(m => (m.Label!.TextContent, Box: PlaneLabels.BoxOf(m.Mark, m.Label.TextContent, Size(m.Label, zoom), Number(m.Label.GetAttribute("y")!))))
                    .ToList();
                if (scene is "tall-plan" or "wide-plan")
                {
                    Assert.NotEmpty(names);
                }

                Assert.All(circles, circle =>
                {
                    Assert.All(lines, line => Assert.All(line.Zip(line.Skip(1)), leg =>
                        Assert.True(Far(circle, leg.First, leg.Second) >= circle.R, $"{scene} at {zoom}: a link runs through {circle.Id}")));
                    Assert.All(names, name =>
                    {
                        var (x, y) = (Math.Clamp(circle.X, name.Box.X, name.Box.X + name.Box.Width), Math.Clamp(circle.Y, name.Box.Y, name.Box.Y + name.Box.Height));
                        Assert.True(Math.Sqrt(Math.Pow(x - circle.X, 2) + Math.Pow(y - circle.Y, 2)) >= circle.R, $"{scene} at {zoom}: '{name.TextContent}' lies on {circle.Id}");
                    });
                });
            }
        }
    }

    /// <summary>The size a name is written at, in the plane's units: its own, or where it has none a step's.</summary>
    private static double Size(AngleSharp.Dom.IElement label, double zoom) =>
        label.GetAttribute("style") is { } style
            ? Number(Regex.Match(style, @"font-size:\s*([\d.]+)px").Groups[1].Value)
            : PlaneLabels.SizeOf(NodeKind.PlanStep, zoom);

    private static double Number(string value) => double.Parse(value, CultureInfo.InvariantCulture);

    /// <summary>How far a circle's middle is from the nearest point of a straight piece of line.</summary>
    private static double Far(Mark circle, (double X, double Y) from, (double X, double Y) to)
    {
        var (dx, dy) = (to.X - from.X, to.Y - from.Y);
        var along = dx == 0 && dy == 0 ? 0 : Math.Clamp((((circle.X - from.X) * dx) + ((circle.Y - from.Y) * dy)) / ((dx * dx) + (dy * dy)), 0, 1);
        return Math.Sqrt(Math.Pow(from.X + (along * dx) - circle.X, 2) + Math.Pow(from.Y + (along * dy) - circle.Y, 2));
    }
}
