namespace Parcel.Tests;

public class QuoterTests
{
    [Fact]
    public void A_quote_is_the_rate_times_the_weight()
    {
        var quoter = new Quoter(new RateTable(new Dictionary<string, decimal> { ["north"] = 1.20m }));

        Assert.Equal(6.00m, quoter.Quote("north", 5));
    }
}
