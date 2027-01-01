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

    private Func<string, IElement> Receipts()
    {
        Open("board-receipts");
        Session.Select(Board);
        var cut = Render<CommandBar>();
        return words => cut.FindAll("section.board .said > li").Single(li => li.TextContent.Contains(words));
    }

    private IElement Post(string words) => Receipts()(words);

    private static IElement[] Marks(IElement post) => [.. post.QuerySelectorAll(".board-given [role=img]")];

    private static string Spoken(IElement mark) => mark.GetAttribute("aria-label")!;

    [Fact]
    public void Each_agent_has_one_mark_whose_name_and_hint_say_how_the_post_stands_with_it()
    {
        var marks = Marks(Post("assume one currency"));

        Assert.Collection(
            marks.Select(Spoken),
            name => Assert.Matches(@"^the Desk: Given \d{2}:\d{2} · 1 turn since$", name),
            name => Assert.Equal("the Specialist docs: Not yet given", name),
            name => Assert.Matches(@"^the owner of DEM-PL-2: Given \d{2}:\d{2} · 2 turns since$", name));
        Assert.Equal(marks.Select(Spoken), marks.Select(m => m.GetAttribute("data-tip")!));
        Assert.All(marks, m => Assert.Equal("0", m.GetAttribute("tabindex")));
    }

    [Fact]
    public void Given_not_yet_given_and_no_record_are_drawn_apart()
    {
        var post = Receipts();
        var given = Marks(post("assume one currency"));
        var unrecorded = Marks(post("retry key"));

        Assert.Equal("the Specialist docs: No record", Spoken(unrecorded[1]));
        // The stylesheet tells the three apart by the classes of what holds a mark.
        Assert.Equal(3, new[] { given[0], given[1], unrecorded[1] }.Select(m => m.ClassName).Distinct().Count());
    }

    [Fact]
    public void A_receipt_of_a_later_day_than_its_post_shows_its_day()
    {
        var names = Marks(Post("moves the payments index")).Select(Spoken).ToList();

        Assert.Matches(@"^the Desk: Given \d{4}-\d{2}-\d{2} \d{2}:\d{2} · 4 turns since$", names[0]);
        Assert.Matches(@"^the Specialist docs: Given \d{2}:\d{2} · no turn since$", names[1]);
    }

    [Fact]
    public void Every_agent_given_a_post_has_its_mark_and_two_plans_owners_are_told_apart_by_address()
    {
        var post = Post("keeps its first id");

        Assert.Equal(5, Marks(post).Length);
        Assert.Equal(["DEM-PL-3", "DEM-PL-2"], post.QuerySelectorAll(".board-given code.address").Select(c => c.TextContent));
    }

    [Fact]
    public void A_specialist_shows_its_icon_and_one_the_world_no_longer_holds_its_initial()
    {
        var marks = Marks(Post("keeps its first id"));

        string Within(string agent) => marks.Single(m => Spoken(m).StartsWith(agent + ":", StringComparison.Ordinal)).TextContent.Trim();
        Assert.Equal("\U0001F4DA", Within("the Specialist docs"));
        Assert.Equal("C", Within("the Specialist critic"));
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
        var post = Post("retry key");

        Assert.Contains(Marks(post), m => Spoken(m).StartsWith("the owner of DEM-PL-2: Given", StringComparison.Ordinal));
        Assert.Contains("Earlier receipts not recorded", post.TextContent);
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
