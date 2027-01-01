using Salon.Core;

namespace Salon.Core.Tests;

public class TaskWorksForTests
{
    [Fact]
    public void A_task_works_for_itself_a_mend_for_its_plan_and_another_task_of_a_plan_for_no_one()
    {
        var alone = new TaskState { TaskId = "t" };
        var ofPlan = alone with { Plan = "TST-PL-2", PlanSteps = ["TST-PL-2c"] };

        Assert.Equal("t", alone.WorksFor);
        Assert.Null(ofPlan.WorksFor);
        Assert.Equal("TST-PL-2", (ofPlan with { PlanSteps = [] }).WorksFor);
    }
}
