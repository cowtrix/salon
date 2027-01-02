using Bunit;
using Microsoft.AspNetCore.Components;
using Salon.UI.Components;
using Xunit;

namespace Salon.UI.Tests;

public class ModalBackdropTests : BunitContext
{
    [Fact]
    public void Every_dialog_on_a_backdrop_is_drawn_on_the_shared_one()
    {
        var copies = Source.Files(".razor", ".cs")
            .Where(f => Path.GetFileName(f) != "ModalBackdrop.razor")
            .Where(f => File.ReadAllText(f).Contains("modal-backdrop", StringComparison.Ordinal))
            .Select(f => Path.GetRelativePath(Source.UI, f))
            .ToList();

        Assert.True(copies.Count == 0,
            $"{string.Join(", ", copies)} names modal-backdrop itself, so Tab can leave its dialog. Draw the dialog inside "
            + "<ModalBackdrop OnClose=\"…\">, with further classes in Class, and leave Escape and the press outside to it.");
    }

    // The script's own test cannot see that the page ever asks for it.
    [Fact]
    public void The_backdrop_has_the_script_keep_Tab_inside()
    {
        var script = JSInterop.SetupModule("./_content/Salon.UI/focus.js");
        script.SetupVoid("keepInside").SetVoidResult();

        var cut = Render<ModalBackdrop>(p => p
            .Add(x => x.OnClose, EventCallback.Empty)
            .AddChildContent("<div role=\"dialog\"></div>"));

        cut.WaitForAssertion(() => Assert.Single(script.Invocations["keepInside"]));
        // It turns Tab back at a span that is the backdrop's first or last child, which Tab reaches past the content.
        var children = cut.Find(".modal-backdrop").Children;
        Assert.Equal("dialog", children[1].GetAttribute("role"));
        Assert.All([children[0], children[^1]], end =>
        {
            Assert.True(end.Matches("span.focus-turn"));
            Assert.Equal("0", end.GetAttribute("tabindex"));
        });
        Assert.Equal(3, children.Length);
    }
}
