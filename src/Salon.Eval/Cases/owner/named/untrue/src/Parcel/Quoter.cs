namespace Parcel;

public sealed class Quoter(RateTable table)
{
    public decimal Quote(string zone, decimal kilograms) => PriceCalculator.Total(table.Rate(zone), kilograms);
}
