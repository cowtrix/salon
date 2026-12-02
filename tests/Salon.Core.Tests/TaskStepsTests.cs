namespace Salon.Core.Tests;

public class TaskStepsTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);

    private static readonly PlanDocument[] Known =
    [
        Plans.Read(new("SAL", "PL", 1), "- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] {dropped} No.\n- [ ] [[e]] {human} Ask.\n- [ ] [[f]] {plan} Plan more.\n- [ ] [[g]] {gate} Land."),
        Plans.Read(new("SAL", "PL", 2), "- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land."),
    ];

    private static (IReadOnlyList<string> Steps, string? Refusal) For(params string[] given) => Plans.ForTask(given, "SAL", Known);

    [Fact]
    public void Steps_of_one_plan_still_to_be_done_are_taken_and_written_one_way_each_once()
    {
        var (steps, refusal) = For("sal-pl-1B", "SAL-PL-1c", "SAL-PL-001b", "SAL-PL-1f");

        Assert.Null(refusal);
        Assert.Equal(["SAL-PL-1b", "SAL-PL-1c", "SAL-PL-1f"], steps);
    }

    [Fact]
    public void No_steps_given_is_a_task_with_no_plan() => Assert.Equal(([], null), (For().Steps.ToArray(), For().Refusal));

    [Theory]
    [InlineData("b", "not a step of a plan")]
    [InlineData("SAL-PL-1", "not a step of a plan")]
    [InlineData("SAL-TK-1", "not a step of a plan")]
    [InlineData("SAL-PL-1b,SAL-PL-2a", "two plans")]
    [InlineData("SAL-PL-9a", "no plan SAL-PL-9")]
    [InlineData("OTH-PL-1b", "no plan OTH-PL-1")]
    [InlineData("SAL-PL-1z", "not a step of SAL-PL-1")]
    [InlineData("SAL-PL-1a", "done already")]
    [InlineData("SAL-PL-1d", "dropped")]
    [InlineData("SAL-PL-1e", "the person's")]
    [InlineData("SAL-PL-1g", "a gate")]
    [InlineData("SAL-PL-1b,SAL-PL-1a", "done already")]
    public void A_task_is_refused_steps_that(string given, string says)
    {
        var (steps, refusal) = For(given.Split(','));

        Assert.Empty(steps);
        Assert.Contains(says, refusal);
    }

    private static TaskStarted Started(IReadOnlyList<string>? steps) =>
        new() { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "sal/tk-1", Description = "write it", Address = "SAL-TK-1", Steps = steps, Seq = 1, At = At };

    [Fact]
    public void A_tasks_steps_are_in_its_first_event_its_state_its_view_and_what_the_desk_is_told()
    {
        var started = Assert.IsType<TaskStarted>(SalonJson.ParseEvent(SalonJson.SerializeEvent(Started(["SAL-PL-1b", "SAL-PL-1c"]))));
        var view = TaskView.Build("r", Workflows.WithLoops(), [started]);

        Assert.Equal(["SAL-PL-1b", "SAL-PL-1c"], started.Steps);
        Assert.Equal(["SAL-PL-1b", "SAL-PL-1c"], TaskState.Fold([started]).PlanSteps);
        Assert.Equal(["SAL-PL-1b", "SAL-PL-1c"], view.PlanSteps);
        Assert.EndsWith(" | for SAL-PL-1b, SAL-PL-1c", Desk.Line(view));
    }

    [Fact]
    public void A_task_with_no_plan_writes_no_steps_and_an_old_log_reads_as_none()
    {
        const string Old = """{"type":"taskStarted","seq":1,"at":"2026-11-26T09:00:00+00:00","taskId":"r","workflowId":"test","baseCommit":"c0","taskBranch":"salon/r","description":"do it","models":{},"budget":0}""";

        Assert.DoesNotContain("steps", SalonJson.SerializeEvent(Started(null)));
        var view = TaskView.Build("r", Workflows.WithLoops(), [SalonJson.ParseEvent(Old)]);
        Assert.Empty(view.PlanSteps);
        Assert.DoesNotContain(" | for ", Desk.Line(view));
    }

    [Fact]
    public void Steps_is_a_name_salon_keeps_for_itself() => Assert.Contains("steps", SalonConfig.ReservedOptions);
}
