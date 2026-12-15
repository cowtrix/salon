using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class SuggestedActTests : BunitContext
{
    private readonly FakeCommands _commands = new();

    public SuggestedActTests()
    {
        Services.AddSingleton<ITaskFeed>(new FakeFeed());
        Services.AddSingleton<ITaskCommands>(_commands);
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<Toolbar> Suggest(TaskView task, ActKind act, long? amount = null) => Render<Toolbar>(p => p
        .Add(x => x.Task, task with { Repository = FakeFeed.Demo })
        .Add(x => x.Only, act)
        .Add(x => x.Reason, "The connection dropped")
        .Add(x => x.Amount, amount));

    [Fact]
    public void A_suggested_retry_is_the_toolbars_own_retry_with_the_reason_beside_it()
    {
        var cut = Suggest(Samples.Escalated(), ActKind.Retry);

        Assert.Equal(["Retry"], cut.Labels());
        Assert.Contains("The connection dropped", cut.Find(".suggest-reason").TextContent);

        cut.Button("Retry").Click();

        Assert.Equal([(FakeFeed.Demo, Samples.Escalated().TaskId, Intervention.Retry, "", 0L)], _commands.Intervened);
    }

    [Fact]
    public void A_suggestion_passes_the_agents_words_to_no_note()
    {
        var cut = Suggest(Samples.Escalated(), ActKind.RetryWithNote);

        cut.Button("Retry with a note").Click();

        Assert.Equal("", cut.Find("input[aria-label='Note for the agent']").GetAttribute("value") ?? "");
        cut.Button("Retry").Click();
        Assert.Equal("", Assert.Single(_commands.Intervened).Note);
    }

    [Theory]
    [InlineData(ActKind.Merge)]
    [InlineData(ActKind.Approve)]
    public void A_suggestion_the_toolbar_does_not_offer_now_is_not_drawn(ActKind act)
    {
        var cut = Suggest(Samples.Escalated(), act);

        Assert.Empty(cut.FindAll(".suggested"));
        Assert.Empty(cut.FindAll("button"));
    }

    [Theory]
    [InlineData("decline")]
    [InlineData("revert")]
    [InlineData("other amount")]
    [InlineData("delete")]
    public void An_act_that_may_not_be_suggested_has_no_button_even_from_a_log_that_names_it(string name) =>
        Assert.Null(Acts.OfSuggestion(name));

    [Fact]
    public void A_retry_is_not_drawn_once_the_task_has_moved_on()
    {
        var cut = Suggest(Samples.OverBudget(), ActKind.Retry);

        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void A_suggested_amount_is_the_one_the_button_adds_where_the_budget_allows_it()
    {
        var cut = Suggest(Samples.OverBudget(), ActKind.AddBudget, 200);

        Assert.Equal(["Add 200"], cut.Labels());

        cut.Button("Add 200").Click();

        Assert.Equal(200, Assert.Single(_commands.Intervened).Tokens);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(501)]
    public void A_suggested_amount_of_nothing_or_above_the_budget_as_it_stands_is_not_drawn(long amount)
    {
        var cut = Suggest(Samples.OverBudget(), ActKind.AddBudget, amount);

        Assert.Empty(cut.FindAll("button"));
    }

    [Fact]
    public void Where_no_amount_is_suggested_the_toolbars_own_amount_is_offered()
    {
        var cut = Suggest(Samples.OverBudget(), ActKind.AddBudget);

        Assert.Single(cut.Labels(), l => l.StartsWith("Add ", StringComparison.Ordinal));
    }
}
