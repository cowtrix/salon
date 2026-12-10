using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public class StepLibraryTemplateTests
{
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
