using AngleSharp.Dom;
using Bunit;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>What the column leads with: what waits on the person is drawn, open, and above the figures; what is folded can be opened.</summary>
public static class ColumnOrder
{
    /// <summary>What asks the person, wherever the column draws it.</summary>
    public const string Waiting = ".banner, .escalations, .plan-landing, .plan-left, .gate-quote, .widget.choose, .talk button.waits";

    /// <summary>Figures and findings: what comes after what waits.</summary>
    public const string Figures = ".tabs, .plan-steps, .plan-budget, .graph-frame";

    /// <summary>The marks of an element that is the person's to answer must not sit in a fold, and a fold must have a summary that opens it.</summary>
    public static void Holds(IRenderedComponent<WorldColumn> cut)
    {
        var all = cut.FindAll("aside.column *").ToList();

        foreach (var fold in cut.FindAll("aside.column details"))
        {
            var summary = fold.Children.FirstOrDefault(c => c.LocalName == "summary");
            Assert.True(summary is { TextContent.Length: > 0 }, $"A fold has no summary to open it: {fold.ClassName}");
            Assert.True(fold.Children.Length > 1 || fold.ChildNodes.Any(n => n.NodeType == NodeType.Text && !string.IsNullOrWhiteSpace(n.TextContent)), $"A fold holds nothing to open: {summary!.TextContent}");

            // The quotation of a gate folds its own text; that is the only fold a waiting matter may hold.
            if (!fold.ClassList.Contains("quoted"))
            {
                Assert.Empty(fold.QuerySelectorAll(Waiting));
            }
        }

        var folded = cut.FindAll("aside.column details:not(.quoted)").SelectMany(d => d.QuerySelectorAll("*")).ToHashSet();
        var firstFigure = cut.FindAll(Figures).Where(f => !folded.Contains(f)).Select(f => all.IndexOf(f)).DefaultIfEmpty(int.MaxValue).Min();
        // The line of a task's facts stands under its toolbar, above what waits.
        var firstFold = cut.FindAll("aside.column > .column-detail > details:not(.task-facts), aside.column details.about").Select(f => all.IndexOf(f)).DefaultIfEmpty(int.MaxValue).Min();
        foreach (var waiting in cut.FindAll(Waiting))
        {
            var at = all.IndexOf(waiting);
            Assert.True(at < firstFigure, $"Waiting matter after the figures: {waiting.OuterHtml[..Math.Min(80, waiting.OuterHtml.Length)]}");
            Assert.True(at < firstFold, $"Waiting matter after a fold: {waiting.OuterHtml[..Math.Min(80, waiting.OuterHtml.Length)]}");
        }
    }
}

public class ColumnOrderTests : PlaneContext
{
    [Theory]
    [InlineData("questions")]
    [InlineData("quiet-task")]
    [InlineData("failing-checks")]
    [InlineData("landing-shows")]
    public void In_every_scene_what_waits_on_the_person_comes_before_the_figures_and_folds_have_summaries(string scene)
    {
        Open(scene);
        WithCommands();
        var drawn = 0;
        foreach (var node in World.World.Nodes.Where(n => n.Kind is NodeKind.Task or NodeKind.Plan or NodeKind.PlanStep or NodeKind.Gate or NodeKind.Agent or NodeKind.Check))
        {
            Session.Select(node.Id);
            var cut = Render<WorldColumn>(p => p.Add(x => x.Session, Session));
            ColumnOrder.Holds(cut);
            drawn += cut.FindAll(ColumnOrder.Waiting).Count;
        }

        Assert.True(drawn > 0 || scene is "quiet-task", $"The scene {scene} drew nothing that waits.");
    }
}
