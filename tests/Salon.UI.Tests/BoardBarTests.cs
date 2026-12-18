using Bunit;
using Salon.Core;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

public class BoardBarTests : PlaneContext
{
    private const string Board = "demo/@board/notes";

    [Fact]
    public void An_archived_post_is_reached_behind_a_closed_disclosure()
    {
        Open("concept");
        Session.Select(Board);

        var cut = Render<CommandBar>();

        var archived = cut.Find("details.board-archived");
        Assert.False(archived.HasAttribute("open"));
        Assert.Contains("The nightly index is rebuilt by hand this week.", archived.TextContent);
    }
}
