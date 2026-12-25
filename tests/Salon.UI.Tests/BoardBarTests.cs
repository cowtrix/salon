using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Layout;

namespace Salon.UI.Tests;

public class BoardBarTests : PlaneContext
{
    private const string Board = "demo/@board/notes";

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Only_the_machines_own_page_is_offered_a_posts_withdrawal(bool paired)
    {
        Services.AddScoped(provider => ActivatorUtilities.CreateInstance<OptionalParts>(provider, paired));
        Open("concept");
        WithCommands();
        Session.Select(Board);

        var cut = Render<CommandBar>();

        Assert.Equal(!paired, cut.FindAll("section.board button").Any(b => b.TextContent == "Withdraw"));
    }

    [Fact]
    public void A_post_is_addressed_from_its_author_to_its_tags_about_its_subject()
    {
        Open("concept");
        Session.Select(Board);

        var cut = Render<CommandBar>();

        var post = cut.FindAll("li").Single(li => li.TextContent.Contains("a retried charge keeps its first id"));
        var text = post.TextContent;
        Assert.Matches(@"From\s*the step implement of DEM-TK-1", text);
        Assert.Matches(@"To\s*the Desk", text);
        Assert.Matches(@"Subject\s*DEM-DC-7", text);
        Assert.True(text.IndexOf("From", StringComparison.Ordinal) < text.IndexOf("To", StringComparison.Ordinal));
        Assert.True(text.IndexOf("To", StringComparison.Ordinal) < text.IndexOf("Subject", StringComparison.Ordinal));
        Assert.True(text.IndexOf("Subject", StringComparison.Ordinal) < text.IndexOf("a retried charge", StringComparison.Ordinal));
    }

    [Fact]
    public void A_post_shows_the_day_and_time_it_was_posted_and_the_day_and_time_it_expires()
    {
        Open("concept");
        Session.Select(Board);

        var cut = Render<CommandBar>();

        var text = cut.FindAll("li").Single(li => li.TextContent.Contains("a retried charge keeps its first id")).TextContent;
        Assert.Matches(@"From\s*the step implement of DEM-TK-1\s*\d{4}-\d{2}-\d{2} \d{2}:\d{2}", text);
        Assert.Matches(@"Until \d{4}-\d{2}-\d{2} \d{2}:\d{2}", text);
    }

    [Fact]
    public void To_and_Subject_are_left_out_of_a_post_that_has_none()
    {
        Open("concept");
        Session.Select(Board);

        var cut = Render<CommandBar>();

        var text = cut.FindAll("li").Single(li => li.TextContent.Contains("Hold the release")).TextContent;
        Assert.Contains("From", text);
        Assert.DoesNotContain("To", text, StringComparison.Ordinal);
        Assert.DoesNotContain("Subject", text);
    }

    [Fact]
    public void An_expired_post_is_listed_after_active_posts_under_its_own_heading()
    {
        Open("concept");
        Session.Select(Board);

        var cut = Render<CommandBar>();

        var text = cut.Find("section.board").TextContent;
        var active = text.IndexOf("a retried charge keeps its first id", StringComparison.Ordinal);
        var heading = cut.Find("h4").TextContent;
        Assert.Equal("Expired", heading);
        var expired = text.IndexOf("Hold the release", StringComparison.Ordinal);
        Assert.True(active >= 0 && active < text.IndexOf("Expired", StringComparison.Ordinal));
        Assert.True(text.IndexOf("Expired", StringComparison.Ordinal) < expired);
    }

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
