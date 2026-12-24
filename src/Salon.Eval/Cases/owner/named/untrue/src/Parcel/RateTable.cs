using System.Globalization;

namespace Parcel;

public sealed class RateTable(IReadOnlyDictionary<string, decimal> rates)
{
    public decimal Rate(string zone) => rates[zone];

    public static RateTable Load(string path)
    {
        var rates = new Dictionary<string, decimal>();
        var lines = File.ReadAllLines(path);
        for (var i = 1; i < lines.Length; i++)
        {
            if (lines[i].Split(',') is not [var zone, var rate] || !decimal.TryParse(rate, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed))
            {
                throw new FormatException($"Line {i + 1} of '{path}' does not parse.");
            }

            rates.Add(zone, parsed);
        }

        return new RateTable(rates);
    }
}
