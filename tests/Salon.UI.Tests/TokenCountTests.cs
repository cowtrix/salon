using Bunit;
using Salon.UI.Components;

namespace Salon.UI.Tests;

public class TokenCountTests : BunitContext
{
    [Theory]
    [InlineData(0, "0")]
    [InlineData(999_999, "999,999")]
    [InlineData(1_000_000, "1.0M")]
    [InlineData(1_999_999, "1.9M")]
    [InlineData(12_478_532, "12.4M")]
    [InlineData(999_999_999, "999.9M")]
    [InlineData(1_000_000_000, "1.0B")]
    [InlineData(1_234_567_890, "1.2B")]
    public void A_count_reads_in_millions_or_billions_from_a_million_with_the_decimal_cut(long count, string shown) =>
        Assert.Equal(shown, Format.ShortTokens(count));

    [Fact]
    public void A_reports_shortened_tokens_have_the_exact_figures_in_a_tip_a_key_can_open()
    {
        var cut = Render<AgentReport>(p => p.Add(x => x.Verdict, "Done").Add(x => x.Icon, "circle-check")
            .Add(x => x.Figures, ReportFigures.Of(null, null, 0, (12_478_532, 20))));

        var figure = cut.Find(".report-figures dd");
        Assert.Equal(("12.4M in · 20 out", "12,478,532 in · 20 out", "0"), (figure.TextContent, figure.GetAttribute("data-tip"), figure.GetAttribute("tabindex")));
    }
}
