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
        Assert.Equal(["A.B", "test", FakeFeed.Demo, "2", "2026-11-25 11:55"], rows[0]);
        Assert.Equal("slow", rows[1][1]);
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
