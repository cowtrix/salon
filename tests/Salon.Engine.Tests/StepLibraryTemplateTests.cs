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
            Assert.Empty(Validator.Validate(workflow, Policy.ProtectedPaths(Salon.Cli.ProviderRegistrations.Shipped.ForCore)));
        }
    }
}
