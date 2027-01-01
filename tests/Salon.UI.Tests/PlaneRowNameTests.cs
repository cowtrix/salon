using System.Globalization;
using Bunit;
using Salon.Core;
using Salon.UI.Plane;
using SkinPlane = Salon.UI.Plane.Plane;

namespace Salon.UI.Tests;

/// <summary>The names of what stands in the rows above and below a step's or a task's circle, as the page draws them.</summary>
public class PlaneRowNameTests : PlaneContext
{
    private const string LongTitle = "**The names of a row stay clear of the title.**";

    /// <summary>
    /// A plan's step with two tasks, the first with a part, after <paramref name="before"/> gates and before
    /// <paramref name="after"/> steps, every step and task with a long title.
    /// </summary>
    private static WorldView Rows(int before, int after)
    {
        var made = MadePlan.World(
            before + 1 + after,
            s => s == before ? [.. Enumerable.Range(0, before)] : s > before ? [before] : [],
            gate: s => s < before,
            tasks: s => s == before ? 2 : 0);
        var task = MadePlan.TaskOf(before, 0);
        return new WorldView(
            [
                .. made.Nodes.Select(n => n.Kind switch
                {
                    NodeKind.PlanStep => n with { Text = LongTitle, State = NodeState.Waiting },
                    NodeKind.Task => n with { Label = "A task with a title as long as its step's" },
                    _ => n,
                }),
                new WorldNode { Id = $"{task}/p0", Kind = NodeKind.Agent, Label = "p0", Parent = task, Repository = "r" },
            ],
            made.Links);
    }

    /// <summary>The scene as a window of 1440 by 900 pixels shows it at a zoom.</summary>
    private async Task<IRenderedComponent<SkinPlane>> Drawn(WorldView world, string scope, double zoom)
    {
        Open("quiet-task", show: false);
        Session.Show(world);
        var cut = Render<SkinPlane>(p => p.Add(x => x.World, world).Add(x => x.Session, Session));
        Enter(cut, scope);
        Assert.Equal(scope, cut.Instance.Layout.Scope);
        var box = cut.Instance.Layout.Bound!.Box;
        await cut.InvokeAsync(() => cut.Instance.ViewSettled(box.CentreX - (720 / zoom), box.CentreY - (450 / zoom), 1440 / zoom, 900 / zoom, zoom));
        return cut;
    }

    private static double Number(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    /// <summary>The words drawn under or over the marks of one row, with the room each takes.</summary>
    private static List<(string Text, Box Box)> Names(IRenderedComponent<SkinPlane> cut, bool above)
    {
        var layout = cut.Instance.Layout;
        var names = new List<(string, Box)>();
        foreach (var proxy in layout.Proxies.Where(p => p.Key != layout.FlowIn?.Key && p.Mark.Y < layout.Bound!.Box.CentreY == above))
        {
            if (cut.Find($".mark[id='{PlaneMark.ProxyId(proxy.Key)}']").QuerySelector(":scope > text.label") is { } words)
            {
                var size = words.GetAttribute("style") is { } style
                    ? Number(style.Replace("font-size:", "").Replace("px", "").Trim(' ', ';'))
                    : PlaneLabels.SizeOf(NodeKind.PlanStep, 1);
                names.Add((words.TextContent, PlaneLabels.BoxOf(proxy.Mark, words.TextContent, size, Number(words.GetAttribute("y")!))));
            }
        }

        return names;
    }

    private static Box TitleBox(IRenderedComponent<SkinPlane> cut)
    {
        var title = cut.Find("g.bound > text.bound-name");
        var at = new Mark("title", Number(title.GetAttribute("x")!), Number(title.GetAttribute("y")!), 0);
        // The size of .bound-name in salon.css.
        return PlaneLabels.BoxOf(at, title.TextContent, 34, -34);
    }

    private static void AssertClear(IRenderedComponent<SkinPlane> cut, List<(string Text, Box Box)> names)
    {
        var title = TitleBox(cut);
        Assert.All(names, name => Assert.False(PlaneLabels.Overlap(name.Box, title), $"'{name.Text}' lies on the title"));
        Assert.All(names, name => Assert.Single(names, other => PlaneLabels.Overlap(name.Box, other.Box)));
    }

    // A place 340 wide holds 26 letters of the size drawn at zoom 1, 15 at 0.337 and 6 at 0.14.
    [Theory]
    [InlineData(false, 1, 26)]
    [InlineData(false, 0.337, 15)]
    [InlineData(false, 0.14, 6)]
    [InlineData(true, 1, 26)]
    [InlineData(true, 0.337, 15)]
    public async Task Each_name_of_a_row_is_cut_to_its_own_place_and_none_lies_on_another_or_on_the_title(bool ofTask, double zoom, int letters)
    {
        var world = Rows(3, 3);

        var cut = await Drawn(world, ofTask ? MadePlan.TaskOf(3, 0) : MadePlan.Step(3), zoom);

        foreach (var above in new[] { true, false })
        {
            var names = Names(cut, above);
            Assert.Equal(3, names.Count);
            Assert.All(names, name => Assert.Equal(letters, name.Text.Length));
            AssertClear(cut, names);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_name_alone_in_its_row_is_not_cut_to_the_place_of_a_row(bool ofTask)
    {
        var world = Rows(1, 1);

        var cut = await Drawn(world, ofTask ? MadePlan.TaskOf(1, 0) : MadePlan.Step(1), 0.337);

        foreach (var above in new[] { true, false })
        {
            var names = Names(cut, above);
            Assert.Equal(28, Assert.Single(names).Text.Length);
            AssertClear(cut, names);
        }
    }
}
