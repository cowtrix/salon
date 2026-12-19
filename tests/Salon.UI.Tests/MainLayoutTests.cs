using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Layout;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class HeaderLayoutTests : BunitContext
{
    private IRenderedComponent<MainLayout> RenderLayout(PageBuild? build = null)
    {
        var feed = new ArchiveFeed();
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddSingleton(new WorldSession());
        if (build is not null)
        {
            Services.AddSingleton(build);
        }

        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "page"))));
    }

    [Fact]
    public void The_bar_comes_after_the_name_and_stays_in_the_middle_of_the_header()
    {
        // The order a person reads and tabs through.
        Assert.NotNull(RenderLayout().Find("header.top > .name ~ .bar-wrap"));
        // Without its column the bar moves when something beside it is left out.
        Assert.Matches(@"(?m)^\.bar-wrap \{[^}]*grid-column: 2;", Sources.Wwwroot("salon.css"));
    }

    [Fact]
    public void The_build_the_host_names_is_beside_the_name()
    {
        var layout = RenderLayout(new PageBuild("dev 3d7acd64843e"));

        Assert.Equal("dev 3d7acd64843e", layout.Find("header.top .name span.build").TextContent);
    }

    [Fact]
    public void Collapsing_the_sidebar_leaves_the_header_as_it_was()
    {
        var layout = RenderLayout(new PageBuild("dev 3d7acd64843e"));
        var open = layout.Find("header.top").OuterHtml;

        layout.Find("[aria-label='Hide sidebar']").Click();

        Assert.NotEmpty(layout.FindAll("aside.side.collapsed"));
        Assert.Equal(open, layout.Find("header.top").OuterHtml);
        // The markup says nothing of what the stylesheet hides or moves.
        Assert.DoesNotMatch(@":has\(\.side\.collapsed\)[^,{]*(header|\.(top|name|brand|build|bar-wrap)\b)", Sources.Wwwroot("salon.css"));
    }

    [Fact]
    public void A_pauses_file_that_cannot_be_read_is_told_of_with_its_reason()
    {
        var feed = new FakeFeed { Repositories = [new("demo", @"C:\work\demo") { PauseProblem = "pauses.json is not JSON." }] };
        Services.AddSingleton<ITaskFeed>(feed);
        Services.AddSingleton(new WorldSession());
        JSInterop.Mode = JSRuntimeMode.Loose;

        var layout = Render<MainLayout>(parameters => parameters.Add(p => p.Body, (RenderFragment)(builder => builder.AddContent(0, "page"))));

        Assert.Equal("The pauses of demo cannot be read. pauses.json is not JSON.", layout.Find("[role=alert]").TextContent.Trim());
    }

    [Fact]
    public void With_no_build_named_the_header_shows_none()
    {
        var layout = RenderLayout();

        Assert.Empty(layout.FindAll(".build"));
    }
}
