using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.UI.Pages;

namespace Salon.UI.Tests;

public class UnchangedPassPageTests : BunitContext
{
    private static readonly DateTimeOffset Now = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private sealed class Passes(IReadOnlyList<UnchangedPass>? kept) : IUnchangedPassFeed
    {
        IReadOnlyList<UnchangedPass>? IUnchangedPassFeed.Passes() => kept;
    }

    private IRenderedComponent<UsagePage> Open(IReadOnlyList<UnchangedPass>? kept)
    {
        Services.AddSingleton<ITaskFeed>(new ArchiveFeed { Repositories = [new(FakeFeed.Demo, FakeFeed.DemoPath)] });
        Services.AddSingleton<IUsageFeed>(new FakeUsageFeed());
        Services.AddSingleton<IUnchangedPassFeed>(new Passes(kept));
        JSInterop.Mode = JSRuntimeMode.Loose;
        return Render<UsagePage>();
    }

    [Fact]
    public void Each_test_is_listed_once_with_its_check_repository_count_and_last_time()
    {
        UnchangedPass Pass(string check, int minutes) => new(FakeFeed.Demo, check, "A.B", "abc", Now.AddMinutes(minutes));

        var cut = Open([Pass("test", -60), Pass("test", -5), Pass("slow", -1)]);

        var rows = cut.FindAll("section.usage-passed tbody tr")
            .Select(r => r.QuerySelectorAll("td").Select(c => c.TextContent.Trim()).ToArray())
            .ToList();
        Assert.Equal(2, rows.Count);
        Assert.Equal(["test", FakeFeed.Demo, "2", "2026-11-25 11:55"], rows[0][1..]);
        Assert.Equal("slow", rows[1][1]);
    }

    [Fact]
    public void One_method_in_two_classes_and_each_parameter_case_keep_their_own_rows_and_counts()
    {
        string[] names =
        [
            "Demo.QueueTests.A_claim_is_granted",
            "Demo.LeaseTests.A_claim_is_granted",
            "Demo.ImportTests.A_date_is_read(text: \"1.2, noon)\", strict: True)",
            "Demo.ImportTests.A_date_is_read(text: \"(1.3)\", strict: False)",
        ];
        // The first name is kept once, the second twice, and so on.
        var passes = names.SelectMany((name, at) => Enumerable.Repeat(new UnchangedPass(FakeFeed.Demo, "test", name, "abc", Now), at + 1));

        var cut = Open([.. passes]);

        var rows = cut.FindAll("section.usage-passed tbody tr")
            .Select(r => (
                Name: r.QuerySelector(".test-name .test-exact")!.TextContent,
                Method: r.QuerySelector(".test-method")!.TextContent,
                Parameters: r.QuerySelector(".test-parameters")?.TextContent,
                Class: r.QuerySelector(".test-class")!.TextContent.Trim(),
                Count: r.QuerySelectorAll("td")[3].TextContent))
            .OrderBy(r => r.Count)
            .ToList();
        Assert.Equal(
            [
                (names[0], "A claim is granted", null, "Demo.QueueTests", "1"),
                (names[1], "A claim is granted", null, "Demo.LeaseTests", "2"),
                (names[2], "A date is read", "(text: \"1.2, noon)\", strict: True)", "Demo.ImportTests", "3"),
                (names[3], "A date is read", "(text: \"(1.3)\", strict: False)", "Demo.ImportTests", "4"),
            ],
            rows);
    }

    [Theory]
    [InlineData("The page is drawn again, when the feed changes.")]
    [InlineData("Demo.Tests(\"sqlite\").Reads_a_row(1)")]
    [InlineData("Demo.QueueTests.Reads(text: \"a\"")]
    [InlineData("tests/queue.py::test_claim")]
    public void A_name_in_another_form_is_shown_intact(string name)
    {
        var cut = Open([new UnchangedPass(FakeFeed.Demo, "test", name, "abc", Now)]);

        var cell = cut.Find("section.usage-passed tbody td");
        Assert.Equal(name, cell.QuerySelector("code")!.TextContent);
        Assert.Empty(cell.QuerySelectorAll(".test-method"));
    }

    [Fact]
    public void The_full_test_name_is_in_the_page_without_a_click_and_no_details_holds_it()
    {
        var cut = Open([new UnchangedPass(FakeFeed.Demo, "test", "Demo.QueueTests.A_claim_is_granted", "abc", Now)]);

        var name = cut.Find("section.usage-passed .test-name");
        Assert.Equal("Demo.QueueTests.A_claim_is_granted", name.QuerySelector("code.test-exact")!.TextContent);
        Assert.Empty(name.QuerySelectorAll("details"));
    }

    [Fact]
    public void With_no_test_kept_nothing_is_shown()
    {
        var cut = Open([]);

        Assert.Empty(cut.FindAll("section.usage-passed"));
    }

    [Fact]
    public void Where_the_tests_kept_cannot_be_read_the_page_says_so()
    {
        var cut = Open(null);

        Assert.Single(cut.FindAll("section.usage-passed p"));
        Assert.Empty(cut.FindAll("section.usage-passed table"));
    }
}
