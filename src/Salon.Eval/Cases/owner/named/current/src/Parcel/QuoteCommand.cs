using System.Globalization;

namespace Parcel;

public static class QuoteCommand
{
    public static string Print(Quoter quoter, string zone, decimal kilograms) =>
        Math.Round(quoter.Quote(zone, kilograms), 2, MidpointRounding.AwayFromZero).ToString("F2", CultureInfo.InvariantCulture);
}
