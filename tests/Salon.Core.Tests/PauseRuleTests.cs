using Salon.Core;

namespace Salon.Core.Tests;

public class PauseRuleTests
{
    private const string Plan = "TST-PL-1";
    private const string Name = "migration";
    private static readonly PauseSubject Task = PauseSubject.Task("t", Plan, Name);

    private static PauseHolds Holds(PauseSubject subject, params PauseNode[] paused) => PauseHolds.Of(subject, paused.Contains);

    [Fact]
    public void A_task_is_held_by_its_repository_its_plan_and_its_specialist_each_by_name()
    {
        var holds = Holds(Task, PauseNode.Task("t"), PauseNode.Plan(Plan), PauseNode.Specialist(Name), PauseNode.Repository);

        Assert.Equal(["its own pause", "held by plan TST-PL-1", "held by the Specialist migration", "held by the repository"], holds.Reasons);
    }

    [Fact]
    public void A_pause_of_the_desk_or_an_owner_holds_no_task_and_no_plan()
    {
        PauseNode[] paused = [PauseNode.Desk, PauseNode.Owner(Plan)];

        Assert.False(Holds(Task, paused).Held);
        Assert.False(Holds(PauseSubject.Plan(Plan), paused).Held);
    }

    [Fact]
    public void A_specialist_is_under_its_repository_and_not_the_desk()
    {
        Assert.False(Holds(PauseSubject.Specialist(Name), PauseNode.Desk).Held);
        Assert.True(Holds(PauseSubject.Specialist(Name), PauseNode.Repository).Held);
    }

    [Fact]
    public void An_owner_is_under_its_plan_and_the_desk_under_its_repository()
    {
        Assert.True(Holds(PauseSubject.Owner(Plan), PauseNode.Plan(Plan)).Held);
        Assert.True(Holds(PauseSubject.Owner(Plan), PauseNode.Repository).Held);
        Assert.True(Holds(PauseSubject.Desk, PauseNode.Repository).Held);
    }

    [Fact]
    public void A_resume_is_refused_while_a_parent_holds_the_node_and_names_the_parent()
    {
        var refusal = Holds(Task, PauseNode.Task("t"), PauseNode.Plan(Plan)).ResumeRefusal;

        Assert.Contains("plan TST-PL-1", refusal);
        Assert.Null(Holds(Task, PauseNode.Task("t")).ResumeRefusal);
    }
}
