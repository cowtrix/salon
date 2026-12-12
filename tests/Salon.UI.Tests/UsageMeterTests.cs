using Bunit;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class UsageMeterTests : BunitContext
{
    [Theory]
    [InlineData(749, 1000, "meter ", "width: 74")]
    [InlineData(750, 1000, "meter near", "width: 75")]
    [InlineData(999, 1000, "meter near", "width: 99")]
    [InlineData(1000, 1000, "meter over", "width: 100")]
    [InlineData(2000, 1000, "meter over", "width: 100")]
    [InlineData(5, 0, "meter ", "width: 0")]
    public void A_meter_is_amber_from_three_quarters_and_red_once_used_up(long used, long limit, string level, string width)
    {
        var meter = Render<UsageMeter>(p => p.Add(m => m.Used, used).Add(m => m.Limit, limit).Add(m => m.Tip, "figures"));

        Assert.Equal(level, meter.Find(".meter").GetAttribute("class"));
        Assert.StartsWith(width, meter.Find(".meter span").GetAttribute("style"));
        Assert.Equal("figures", meter.Find(".meter").GetAttribute("aria-label"));
    }

    [Fact]
    public void A_titled_tip_shows_rows_and_the_label_keeps_its_own_words()
    {
        var tip = Tip.Titled("Weighted tokens", new TipRow("Used", "5"), new TipRow("Limit", "10"), new TipRow("Left", "5"));

        var meter = Render<UsageMeter>(p => p.Add(m => m.Used, 5).Add(m => m.Limit, 10).Add(m => m.Tip, tip).Add(m => m.Label, "5 of 10 tokens used")).Find(".meter");

        Assert.Equal("Weighted tokens", meter.GetAttribute("data-tip"));
        Assert.Equal("[[\"Used\",\"5\"],[\"Limit\",\"10\"],[\"Left\",\"5\"]]", meter.GetAttribute("data-tip-rows"));
        Assert.Equal("5 of 10 tokens used", meter.GetAttribute("aria-label"));
    }
}
