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

    // A button is found by the name it is spoken by.
    private static void Press(IRenderedComponent<SpecialistListeners> moves, string name) =>
        moves.FindAll("button").Single(b => (b.GetAttribute("aria-label") ?? b.TextContent.Trim()) == name).Click();

    private static string[] Typed(IRenderedComponent<SpecialistListeners> moves) =>
        [.. moves.FindAll(".listener-form input, .listener-form select").Select(field => field.GetAttribute("value") ?? "")];

    private static void Type(IRenderedComponent<SpecialistListeners> moves, string name, string events, string paths)
    {
        moves.FindAll(".listener-form input")[0].Change(name);
        moves.FindAll(".listener-form input")[1].Change(events);
        moves.FindAll(".listener-form input")[2].Change(paths);
    }

    [Fact]
    public void No_form_is_drawn_until_it_is_asked_for_and_one_is_open_at_a_time()
    {
        var moves = Listeners("quiet");
        Assert.Empty(moves.FindAll("form, input, select"));

        Press(moves, "Add listener");
        Assert.Single(moves.FindAll("form"));
        Assert.Equal(["", "", "", "any"], Typed(moves));

        Press(moves, "Preview rescan");
        Assert.Empty(moves.FindAll(".listener-form"));
        Assert.Single(moves.FindAll("form"));

        Press(moves, "Edit notes");
        Assert.Empty(moves.FindAll(".listener-preview"));
        Assert.Single(moves.FindAll("form"));

        Press(moves, "Cancel");
        Assert.Empty(moves.FindAll("form"));
    }

    [Fact]
    public void Edit_shows_the_listener_that_was_pressed_and_add_after_it_is_empty()
    {
        var moves = Listeners("quiet");

        Press(moves, "Edit docs-changed");
        Assert.Equal(["docs-changed", "", "docs/**", "others"], Typed(moves));

        Press(moves, "Edit notes");
        Assert.Equal(["notes", "", "docs/notes/**", "any"], Typed(moves));

        Press(moves, "Edit docs-changed");
        Press(moves, "Add listener");
        Assert.Equal(["", "", "", "any"], Typed(moves));
    }

    [Fact]
    public void A_listener_set_outside_what_the_specialist_concerns_is_refused_in_the_engines_words_and_what_was_typed_stays()
    {
        var moves = Listeners("quiet");
        Press(moves, "Add listener");
        Type(moves, "far", "task-landed", "../outside/**");
        moves.Find(".listener-form select").Change("own");

        moves.Find(".listener-form").Submit();

        moves.WaitForAssertion(() => Assert.Contains("not a path inside the repository", moves.Find(".banner.failed").TextContent));
        Assert.Equal(["far", "task-landed", "../outside/**", "own"], Typed(moves));
    }

    [Fact]
    public void A_listener_set_here_is_listed_with_who_set_it_and_may_be_removed()
    {
        var moves = Listeners("quiet");
        Press(moves, "Add listener");
        Type(moves, "guides", "", "docs/guides/**");

        moves.Find(".listener-form").Submit();

        moves.WaitForAssertion(() => Assert.Contains(moves.FindAll(".specialist-listeners li"), li => li.TextContent.Contains("guides")));
        Assert.Empty(moves.FindAll("form"));
        Assert.Contains("last changed by the person", moves.FindAll(".specialist-listeners li").Single(li => li.TextContent.Contains("guides")).TextContent);

        Press(moves, "Remove guides");
        moves.WaitForAssertion(() => Assert.DoesNotContain(moves.FindAll(".specialist-listeners li"), li => li.TextContent.Contains("guides")));
    }

    [Fact]
    public void Removing_a_listener_the_definition_shares_leaves_a_change_that_may_be_promoted()
    {
        var moves = Listeners("busy");
        Assert.Empty(moves.FindAll(".listener-promotion"));

        Press(moves, "Remove docs-changed");

        moves.WaitForAssertion(() => Assert.DoesNotContain(moves.FindAll(".specialist-listeners li"), li => li.TextContent.Contains("docs-changed")));
        Press(moves, "Promote docs-changed");
        // The made-up page offers no 'specialist' workflow: only a promotion that gets as far as starting its task is told so.
        moves.WaitForAssertion(() => Assert.Contains("workflow 'specialist'", moves.Find(".banner").TextContent));
    }

    [Fact]
    public void Where_the_listeners_cannot_be_changed_add_is_not_offered_and_preview_says_why_it_cannot()
    {
        var moves = Listeners("dormant");
        Assert.DoesNotContain(moves.FindAll("button"), b => b.TextContent.Trim() == "Add listener");

        Press(moves, "Preview rescan");
        moves.Find(".listener-preview").Submit();

        moves.WaitForAssertion(() => Assert.NotEmpty(moves.Find(".listener-preview + p.muted").TextContent));
    }
}
