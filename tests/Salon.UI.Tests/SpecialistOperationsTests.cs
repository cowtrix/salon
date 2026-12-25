using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Mock;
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

    private string? Focused =>
        ((ElementReference?)Script.Direct.LastOrDefault(c => c.Name == "Blazor._internal.domWrapper.focus").Arguments?[0])?.Id;

    private static string? Reference(IRenderedComponent<SpecialistListeners> moves, string selector) =>
        moves.Find(selector).GetAttribute("blazor:elementreference");

    private static string? ButtonReference(IRenderedComponent<SpecialistListeners> moves, string name) =>
        moves.FindAll("button").Single(b => (b.GetAttribute("aria-label") ?? b.TextContent.Trim()) == name).GetAttribute("blazor:elementreference");

    [Theory]
    [InlineData("Add listener")]
    [InlineData("Edit notes")]
    [InlineData("Preview rescan")]
    public void A_cancelled_listener_form_gives_the_focus_back_to_the_button_that_opened_it(string opener)
    {
        var moves = Listeners("quiet");
        var button = ButtonReference(moves, opener);
        Press(moves, opener);

        Press(moves, "Cancel");

        moves.WaitForAssertion(() => Assert.Equal(button, Focused));
    }

    [Theory]
    [InlineData("Add listener")]
    [InlineData("Edit notes")]
    public void A_listener_that_was_set_gives_the_focus_back_to_the_button_that_opened_the_form(string opener)
    {
        var moves = Listeners("quiet");
        var button = ButtonReference(moves, opener);
        Press(moves, opener);
        if (opener == "Add listener")
        {
            Type(moves, "guides", "", "docs/guides/**");
        }

        moves.Find(".listener-form").Submit();

        moves.WaitForAssertion(() => Assert.Equal(button, Focused));
    }

    [Fact]
    public void A_form_opened_from_another_keeps_the_focus_in_its_first_field()
    {
        var moves = Listeners("quiet");
        Press(moves, "Add listener");

        Press(moves, "Preview rescan");

        moves.WaitForAssertion(() => Assert.Equal(Reference(moves, ".listener-preview input"), Focused));

        Press(moves, "Edit notes");

        moves.WaitForAssertion(() => Assert.Equal(Reference(moves, ".listener-form input"), Focused));
    }

    [Fact]
    public void A_refused_Set_brings_its_refusal_into_view()
    {
        var moves = Listeners("quiet");
        Press(moves, "Add listener");

        moves.Find(".listener-form").Submit();

        moves.WaitForAssertion(() => Assert.NotNull(moves.Find(".listener-form .banner.failed")));
        Assert.IsType<ElementReference>(Assert.Single(Script.Of("reveal"))[0]);
    }
}

/// <summary>A focus that the person has put elsewhere, such as in the command bar, is left where it is.</summary>
public sealed class SpecialistFocusElsewhereTests : BunitContext
{
    public SpecialistFocusElsewhereTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
        JSInterop.SetupModule("./_content/Salon.UI/focus.js").Setup<bool>("held").SetResult(true);
        Services.AddSingleton<ISpecialistCommands>(Scenes.Load("specialist-operations")!);
    }

    [Fact]
    public void Closing_the_listener_form_then_moves_nothing()
    {
        var moves = Render<SpecialistListeners>(p => p.Add(x => x.Repository, "demo").Add(x => x.Name, "quiet"));
        moves.FindAll("button").Single(b => b.TextContent.Trim() == "Add listener").Click();

        moves.FindAll("button").Single(b => b.TextContent.Trim() == "Cancel").Click();

        // The one focus is the form's first field, as it opened.
        Assert.Single(JSInterop.Invocations, i => i.Identifier == "Blazor._internal.domWrapper.focus");
    }
}
