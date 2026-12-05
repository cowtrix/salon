namespace Parcel;

public sealed class Quoter(RateTable table)
{
    public Price Quote(string zone, decimal kilograms) => new(table.Rate(zone) * kilograms, table.Currency);
}
