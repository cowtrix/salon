using Bunit;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class UsageMeterTests : BunitContext
{
    [Theory]
    [InlineData(749, 1000, "meter ", "width: 74")]
    [InlineData(750, 1000, "meter near", "width: 75")]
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
}
