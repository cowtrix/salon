using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Mock;
using Salon.UI.Layout;
using Salon.UI.World;

namespace Salon.UI.Tests;

public class ChangeItemsTests : PlaneContext
{
    private const string Item = ".bar-panel .widget.plan-change";

    private static readonly string Owner = WorldView.PlanNodeId("demo", new Address("DEM", Addresses.Plan, 1));

    /// <summary>An approval that finishes its plan, so that the bar no longer listens to the owner.</summary>
    private sealed class Finishing(MockWorld world) : IPlanMoves
    {
        public Task<CommandOutcome> ApproveChangeAsync(string repository, Address plan, int number)
        {
            world.ShownAs(view => view with { Change = null, Finished = true });
            world.MayNotTalkTo(Owner);
            return Task.FromResult(new CommandOutcome(true, "") { Plan = new PlanResult("Approved", PlanStanding.Done) { Warnings = ["The branch was not tagged."] } });
        }
    }

    private IRenderedComponent<CommandBar> Bar(string scene, bool commands = true, Func<MockWorld, IPlanMoves>? moves = null)
    {
        var world = Open(scene);
        Services.AddSingleton(moves?.Invoke(world) ?? world);
        if (commands)
        {
            WithCommands();
        }

        Session.Select(Owner);
        return Render<CommandBar>();
    }

    private static IEnumerable<string> Buttons(IRenderedComponent<CommandBar> bar) => bar.FindAll($"{Item} .commands button").Select(b => b.TextContent);

    private static void Press(IRenderedComponent<CommandBar> bar, string label) => bar.FindAll($"{Item} .commands button").Single(b => b.TextContent == label).Click();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_waiting_change_is_read_whole_and_has_buttons_only_where_the_server_takes_commands(bool commands)
    {
        var bar = Bar("change-refused", commands);

        var item = bar.Find(Item);
        Assert.Contains("Change 1", item.TextContent);
        Assert.Contains("The record is to say when it was written.", item.TextContent);
        Assert.Contains("It says how old the record is.", item.QuerySelector(".difference")!.TextContent);
        Assert.Contains("Can no longer be approved", item.TextContent);
        Assert.Contains("Step a is done", item.TextContent);
        Assert.Equal(commands ? ["Approve", "Decline"] : [], Buttons(bar));
    }

    // The paired device reads "Approved at the machine" where Approve would be, and is still told what is recommended.
    [Theory]
    [InlineData("change-refused", 1, "Recommended by the Desk: The plan is better for it.")]
    [InlineData("change-refused", 2, "Recommended by the Desk before the work changed")]
    [InlineData("change-paired", 1, "Recommended by the Desk: The plan is better for it.")]
    public async Task A_waiting_change_shows_what_is_recommended_of_it(string scene, int change, string line)
    {
        if (scene == "change-paired")
        {
            Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider, true));
        }

        var bar = Bar(scene);

        await bar.InvokeAsync(() => World.Recommends("demo", null, "DEM-PL-1", Recommendable.Change(true, false, false, change)!, "The plan is better for it."));

        bar.WaitForAssertion(() => Assert.Equal(line, bar.Find($"{Item} .recommendation").TextContent.Trim()));
    }

    [Fact]
    public void A_paired_device_declines_a_change_that_adds_budget_and_is_told_where_it_is_approved()
    {
        Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider, true));

        var bar = Bar("change-paired");

        Assert.Equal(["Decline"], Buttons(bar));
        Assert.Contains("Approved at the machine", bar.Find(Item).TextContent);
        Assert.Contains("8,000 tokens added", bar.Find(Item).TextContent);
    }

    [Fact]
    public void A_declined_change_folds_to_its_reason_and_is_answered_above_the_conversation()
    {
        var bar = Bar("change-paired");

        bar.Find($"{Item} .commands input").Change("Not this week.");
        Press(bar, "Decline");

        bar.WaitForAssertion(() =>
        {
            Assert.Contains("Declined", bar.Find(Item).TextContent);
            Assert.Contains("Not this week.", bar.Find(Item).TextContent);
            Assert.Empty(Buttons(bar));
            Assert.Contains("DEM-PL-1", bar.Find(".bar-answer").TextContent);
            Assert.Contains("Declined", bar.Find(".bar-answer .plan-answer").TextContent);
            Assert.Null(bar.Find(".bar-answer").Closest("section.conversation"));
        });
    }

    [Fact]
    public void The_answer_keeps_its_warnings_after_the_approval_finished_the_plan()
    {
        var bar = Bar("change-paired", moves: world => new Finishing(world));

        Press(bar, "Approve");

        bar.WaitForAssertion(() =>
        {
            Assert.Empty(bar.FindAll(Item));
            Assert.Contains("The branch was not tagged.", bar.Find(".bar-answer").TextContent);
        });

        // It would otherwise stay over every conversation opened afterwards.
        bar.Find("button[aria-label='Close the answer']").Click();

        bar.WaitForAssertion(() => Assert.Empty(bar.FindAll(".bar-answer")));
    }

    [Fact]
    public void A_change_put_in_place_of_the_one_read_is_not_approved_by_it()
    {
        var bar = Bar("change-paired");
        World.ShownAs(plan => plan with { Change = plan.Change! with { Number = 2 } });

        Press(bar, "Approve");

        bar.WaitForAssertion(() => Assert.Contains("Change 1 of DEM-PL-1 is not waiting", bar.Find(".bar-answer").TextContent));
    }

    [Fact]
    public void Each_past_change_says_how_it_ended()
    {
        var bar = Bar("change-decided");

        var items = bar.FindAll(Item).Select(item => item.TextContent).ToList();
        Assert.Equal(3, items.Count);
        Assert.Contains(items, text => text.Contains("Change 1") && text.Contains("Replaced") && text.Contains("By change 2"));
        Assert.Contains(items, text => text.Contains("Change 2") && text.Contains("Declined") && text.Contains("Sort it when it is shown"));
        Assert.Contains(items, text => text.Contains("Change 3") && text.Contains("Approved"));
        Assert.Empty(Buttons(bar));
    }

    [Fact]
    public void The_column_counts_a_waiting_change_also_where_the_server_takes_no_commands()
    {
        Open("change-refused");
        Session.Select(Owner);

        var column = Render<WorldColumn>(p => p.Add(x => x.Session, Session));

        Assert.Contains("Change 1", Assert.Single(column.FindAll(".talk button.waits")).TextContent);
        Assert.Empty(column.FindAll(".difference"));
    }
}
