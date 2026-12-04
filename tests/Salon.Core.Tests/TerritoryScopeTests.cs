using Salon.Core;

namespace Salon.Core.Tests;

public class TerritoryScopeTests
{
    private static readonly Step Implement = new() { Id = "implement", Kind = StepKind.Author, WriteScope = ["src/**", "tests/**"] };
    private static readonly Step Review = new() { Id = "review", Kind = StepKind.Verify, Verifies = ["implement"] };
    private static readonly Workflow Flow = new() { Id = "w", Steps = [Implement, Review] };

    [Fact]
    public void The_territory_takes_the_place_of_a_writing_steps_scope_only()
    {
        var within = Flow.WithinTerritory(["docs/salon/design.md"]);

        Assert.Equal(["docs/salon/design.md"], within.Steps[0].WriteScope);
        Assert.Empty(within.Steps[1].WriteScope);
        Assert.Same(Flow, Flow.WithinTerritory(null));
    }

    [Theory]
    [InlineData(new[] { "docs/salon/design.md" }, false)]
    [InlineData(new[] { "src/**", "docs/salon/design.md" }, true)]
    [InlineData(new[] { "tests/**" }, true)]
    public void A_plans_task_is_offered_build_and_test_where_its_territory_reaches_past_documentation(string[] territory, bool offered)
    {
        var within = Flow.WithinTerritory(territory);

        Assert.All(within.Steps, step => Assert.Equal(offered, Rights.ChecksOffered(step, within)));
    }

    [Fact]
    public void A_view_of_a_plans_task_shows_the_territory_as_what_its_author_may_write()
    {
        var started = new TaskStarted { TaskId = "t", WorkflowId = "w", BaseCommit = "c0", TaskBranch = "tst/tk-1", Plan = "TST-PL-1", Territory = ["docs/salon/design.md"], Seq = 1 };

        var view = TaskView.Build("t", Flow, [started]);

        Assert.Equal(["docs/salon/design.md"], view.Steps[0].Step.WriteScope);
        Assert.Contains("may write docs/salon/design.md", Desk.Status(view, Flow), StringComparison.Ordinal);
    }
}
