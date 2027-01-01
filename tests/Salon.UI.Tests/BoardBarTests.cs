using AngleSharp.Dom;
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

    private IElement Post(string words)
    {
        Open("board-receipts");
        Session.Select(Board);
        var cut = Render<CommandBar>();
        return cut.FindAll("section.board .said > li").Single(li => li.TextContent.Contains(words));
    }

    [Fact]
    public void A_tagged_agent_is_named_given_or_not_with_the_turns_since()
    {
        var text = Post("assume one currency").TextContent;

        Assert.Matches(@"Given to\s*the Desk\s*Given \d{2}:\d{2} · 1 turn since", text);
        Assert.Matches(@"the Specialist docs\s*Not yet given", text);
        Assert.Matches(@"the owner of DEM-PL-2\s*Given \d{2}:\d{2} · 2 turns since", text);
    }

    [Fact]
    public void A_receipt_of_a_later_day_than_its_post_shows_its_day()
    {
        var text = Post("moves the payments index").TextContent;

        Assert.Matches(@"the Desk\s*Given \d{4}-\d{2}-\d{2} \d{2}:\d{2} · 4 turns since", text);
        Assert.Matches(@"the Specialist docs\s*Given \d{2}:\d{2} · no turn since", text);
    }

    [Fact]
    public void The_agents_beyond_the_latest_three_are_a_count_that_opens()
    {
        var post = Post("keeps its first id");

        var more = post.QuerySelector("details")!;
        Assert.Equal("2 others", more.QuerySelector("summary")!.TextContent);
        Assert.Contains("the Specialist critic", more.TextContent);
        Assert.Contains("the owner of DEM-PL-2", more.TextContent);
        Assert.DoesNotContain("the Desk", more.TextContent);
        Assert.Contains("the Desk", post.TextContent);
    }

    [Theory]
    [InlineData("board-receipts", "Hold the release", "No one yet")]
    [InlineData("concept", "Hold the release", "No record")]
    public void A_post_with_nobody_to_name_says_nobody_yet_only_where_receipts_were_recorded_from_its_start(
        string scene, string words, string said)
    {
        Open(scene);
        Session.Select(Board);

        var cut = Render<CommandBar>();

        var text = cut.FindAll("li").Single(li => li.TextContent.Contains(words)).TextContent;
        Assert.Matches($@"Given to\s*{said}", text);
    }

    [Fact]
    public void An_older_post_that_has_receipts_says_earlier_ones_were_not_recorded()
    {
        var text = Post("retry key").TextContent;

        Assert.Contains("the owner of DEM-PL-2", text);
        Assert.Contains("Earlier receipts not recorded", text);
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
