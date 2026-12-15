using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>A plan's choices are asked in its owner's conversation; the column only points the bar there.</summary>
public class PlanChoiceBarTests : PlaneContext
{
    public PlanChoiceBarTests() => Open("gate-asks");

    [Fact]
    public async Task A_plans_open_choices_are_buttons_that_point_the_bar_at_its_owner_and_approve_waits_until_the_bar_has_answered_the_gates()
    {
        WithCommands();
        Services.AddSingleton<IPlanMoves>(World);
        var plan = World.World.Nodes.Single(n => n.Kind == NodeKind.Plan).Id;
        Session.Select(plan);
        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        var opened = World.Conversation(plan)!.OpenWidgets.ToList();
        Assert.Equal(5, opened.Count);
        Assert.Equal(opened.Count, column.FindAll(".talk button.waits").Count);
        Assert.Empty(column.FindAll(".widget.choose, section.conversation"));
        var asked = 0;
        Session.TalkAsked += () => asked++;
        column.FindAll(".talk button.waits")[0].Click();
        Assert.Equal(1, asked);
        Assert.Equal(plan, Session.Selected);

        AngleSharp.Dom.IElement Approval() =>
            column.FindAll(".plan-moves .toolbar button").Single(b => b.TextContent == "Approve" || b.TextContent.EndsWith("to answer", StringComparison.Ordinal));
        Assert.Equal("4 choices to answer", Approval().TextContent);
        Assert.True(Approval().HasAttribute("disabled"));

        // The fifth is asked away from the gate, so Approve does not wait for it.
        foreach (var item in opened.Select(w => w.Id).Where(id => !id.EndsWith('e')))
        {
            var widget = (ChooseWidget)World.Conversation(plan)!.Items.Single(i => i.Id == item).Widget!;
            Assert.True((await World.AnswerAsync(plan, item, widget.Ticks is null ? widget.Options[0].Id : "none", null)).Done);
        }

        // The page shows the world again when the feed says it changed.
        await column.InvokeAsync(() => Session.Show(World.World));
        column.Render();
        column.WaitForAssertion(() => Assert.Equal("Approve", Approval().TextContent));
        Assert.False(Approval().HasAttribute("disabled"));
    }
}
