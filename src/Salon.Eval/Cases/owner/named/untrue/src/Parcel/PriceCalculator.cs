namespace Parcel;

public static class PriceCalculator
{
    public static decimal Total(decimal rate, decimal kilograms) =>
        Math.Round(rate * kilograms, 2, MidpointRounding.AwayFromZero);
}
