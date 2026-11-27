using Bunit;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class IconTests : BunitContext
{
    [Theory]
    [InlineData("info")]
    [InlineData("chevron-down")]
    public void An_icon_is_a_hidden_unfocusable_svg_that_uses_its_name_from_the_sheet(string name)
    {
        var cut = Render<Icon>(p => p.Add(x => x.Name, name));

        var svg = cut.Find("svg.icon");
        Assert.Equal("true", svg.GetAttribute("aria-hidden"));
        Assert.Equal("false", svg.GetAttribute("focusable"));
        var href = svg.QuerySelector("use")!.GetAttribute("href")!;
        Assert.EndsWith("lucide.svg#" + name, href);
    }
}
