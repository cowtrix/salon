using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.UI.World;

namespace Salon.UI.Tests;

/// <summary>The person's moves on a Specialist's listeners, walked in the mock's operating scene.</summary>
public class SpecialistOperationsTests : PlaneContext
{
    public SpecialistOperationsTests()
    {
        Open("specialist-operations");
        Services.AddSingleton<ISpecialistCommands>(World);
    }

    private IRenderedComponent<SpecialistListeners> Listeners(string name) =>
        Render<SpecialistListeners>(p => p.Add(x => x.Repository, "demo").Add(x => x.Name, name));

    [Fact]
    public void A_listener_set_outside_what_the_specialist_concerns_is_refused_in_the_engines_words()
    {
        var moves = Listeners("quiet");
        moves.FindAll(".listener-form input")[0].Change("far");
        moves.FindAll(".listener-form input")[1].Change("task-landed");
        moves.FindAll(".listener-form input")[2].Change("../outside/**");

        moves.Find(".listener-form").Submit();

        moves.WaitForAssertion(() => Assert.Contains("not a path inside the repository", moves.Find(".banner.failed").TextContent));
    }

    [Fact]
    public void A_listener_set_here_is_listed_with_who_set_it_and_may_be_removed()
    {
        var moves = Listeners("quiet");
        moves.FindAll(".listener-form input")[0].Change("notes");
        moves.FindAll(".listener-form input")[2].Change("docs/notes/**");

        moves.Find(".listener-form").Submit();

        moves.WaitForAssertion(() => Assert.Contains(moves.FindAll(".specialist-listeners li"), li => li.TextContent.Contains("notes")));
        moves.FindAll(".specialist-listeners li").First(li => li.TextContent.Contains("notes")).QuerySelectorAll("button").Last().Click();
        moves.WaitForAssertion(() => Assert.DoesNotContain(moves.FindAll(".specialist-listeners li"), li => li.TextContent.Contains("notes")));
    }

    [Fact]
    public void Previewing_an_inactive_specialist_without_a_starting_point_says_why_it_cannot()
    {
        var moves = Listeners("dormant");

        moves.Find(".listener-preview").Submit();

        moves.WaitForAssertion(() => Assert.NotEmpty(moves.Find(".listener-preview + p.muted").TextContent));
    }
}
