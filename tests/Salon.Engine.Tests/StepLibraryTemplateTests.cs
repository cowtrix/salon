using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public class StepLibraryTemplateTests
{
    /// <summary>What each built-in workflow told its agents before its steps were taken from the library.</summary>
    [Theory]
    [InlineData("direct", "implement", "Implement the task.")]
    [InlineData("direct", "review", "Review the change against the task. Succeed only if it is correct and complete.")]
    [InlineData("reviewed", "implement", "Implement the task.")]
    [InlineData("reviewed", "review", "Review the change against the task. Succeed only if it is correct and complete.")]
    [InlineData("light", "implement", "Implement the task. This workflow is for changes with no effect beyond the task itself. End with a short account of what you changed and why nothing else is affected.")]
    [InlineData("light", "confirm", "Confirm that the change does what the task asks and has no effect beyond it. The author's account is below; hold it against the diff. Fail if the change could alter any behaviour the task did not ask for, or if the account does not match the diff.")]
    [InlineData("docs", "write", "Write or change the documentation the task asks for. Read the code and the other documents first, and say nothing they do not bear out. Change no code.")]
    [InlineData("docs", "review", "Review the change against the task, and against the code and the other documents. Succeed only if it is correct, complete and agrees with them.")]
    [InlineData("direct", "check", "")]
    [InlineData("docs", "approve", "")]
    public void A_built_in_workflow_tells_each_agent_what_it_always_has(string template, string step, string role) =>
        Assert.Equal(role, Templates.Load(template).FindStep(step)!.Role);

    [Fact]
    public void Every_step_of_every_built_in_workflow_is_the_librarys()
    {
        foreach (var name in Templates.Names)
        {
            var workflow = Templates.Load(name);

            Assert.All(workflow.Steps, s =>
            {
                var library = StepLibrary.Find(s.Library!)!;
                Assert.Equal((library.Kind, library.Role), (s.Kind, s.Role));
            });
            Assert.Empty(Validator.Validate(workflow));
        }
    }

    [Fact]
    public void The_built_in_workflows_keep_their_shape()
    {
        string Shape(string name) => string.Join(" ", Templates.Load(name).Steps.Select(s => $"{s.Id}:{s.Kind}:{s.Model}")) + " | "
            + string.Join(" ", Templates.Load(name).Loops.Select(l => $"{l.From}>{l.BackTo}x{l.Limit}"));

        Assert.Equal("implement:Author:strong check:Check: review:Verify:verifier approve:HumanGate: | ", Shape("direct"));
        Assert.Equal("implement:Author:strong check:Check: review:Verify:verifier approve:HumanGate: | check>implementx2 review>implementx2", Shape("reviewed"));
        Assert.Equal("implement:Author:cheap check:Check: confirm:Verify:strong approve:HumanGate: | ", Shape("light"));
        Assert.Equal("write:Author:strong review:Verify:verifier approve:HumanGate: | review>writex2", Shape("docs"));
        Assert.Equal("plan:Author:strong check:Check: review:Verify:verifier approve:HumanGate: | check>planx2 review>planx2", Shape("plan"));
    }
}
