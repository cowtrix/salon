using Salon.Core;

namespace Salon.UI.Tests;

public class EscalationItemsTests
{
    private static readonly Address Plan = new("TST", "PL", 1);
    private const string Repository = "demo";

    private static RepositoryPlan Holding(params PlanEscalationView[] escalations) =>
        new(Repository, new PlanView { Address = Plan, Title = "T", Runs = true, Escalations = escalations });

    private static PlanEscalationView Escalation(string with, string key = "budget:1") =>
        new(key, "budget", "Used up.", with) { Open = true, Passes = ["The Desk passed it up, saying: \"No.\""] };

    [Fact]
    public void An_escalation_waiting_on_the_person_is_open_in_the_conversation_of_the_Desk_and_one_with_the_owner_or_the_Desk_is_not_there()
    {
        var seen = new Dictionary<string, EscalationWidget>();

        var items = EscalationWidgets.Items(Repository, [Holding(Escalation(Escalations.User), Escalation(Escalations.Desk, "branch:1"), Escalation(Escalations.Owner, "conflict:1"))], seen, DateTimeOffset.UnixEpoch);

        var item = Assert.Single(items);
        var widget = Assert.IsType<EscalationWidget>(item.Widget);
        Assert.True(widget.Open);
        Assert.Equal("Desk", widget.From);
        Assert.Contains("The Desk passed it up", widget.Passing);
        Assert.Equal([item], new Conversation(items).OpenWidgets);
    }

    [Fact]
    public void An_escalation_answered_elsewhere_is_ended_and_stays_and_one_of_another_repository_is_not_shown()
    {
        var seen = new Dictionary<string, EscalationWidget>();
        EscalationWidgets.Items(Repository, [Holding(Escalation(Escalations.User))], seen, DateTimeOffset.UnixEpoch);

        var items = EscalationWidgets.Items(Repository, [Holding()], seen, DateTimeOffset.UnixEpoch.AddMinutes(1));

        var widget = Assert.IsType<EscalationWidget>(Assert.Single(items).Widget);
        Assert.Equal(EscalationState.Ended, widget.State);
        Assert.Empty(new Conversation(items).OpenWidgets);
        Assert.Empty(EscalationWidgets.Items("other", [Holding()], seen, DateTimeOffset.UnixEpoch));
    }

    [Fact]
    public void A_failed_step_that_came_with_no_title_is_named_as_the_step_that_failed()
    {
        var failed = Escalation(Escalations.User, "failed:b:3") with { About = "failed-b", Step = "b" };

        var item = Assert.Single(EscalationWidgets.Items(Repository, [Holding(failed)], new Dictionary<string, EscalationWidget>(), DateTimeOffset.UnixEpoch));

        Assert.Equal("Step b failed", Assert.IsType<EscalationWidget>(item.Widget).Title);
    }

    [Fact]
    public void An_escalation_keeps_the_time_it_was_first_shown_at()
    {
        var seen = new Dictionary<string, EscalationWidget>();
        EscalationWidgets.Items(Repository, [Holding(Escalation(Escalations.User))], seen, DateTimeOffset.UnixEpoch);

        var items = EscalationWidgets.Items(Repository, [Holding(Escalation(Escalations.User))], seen, DateTimeOffset.UnixEpoch.AddHours(1));

        Assert.Equal(DateTimeOffset.UnixEpoch, Assert.Single(items).Widget!.At);
    }
}
