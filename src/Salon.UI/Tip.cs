using System.Text.Json;

namespace Salon.UI;

public sealed record TipRow(string Name, string Value);

/// <summary>
/// A hint: plain words, or a title with rows of name and value. It is put on an element only with
/// <c>@attributes="Tip.On(…)"</c>; <c>tooltip.js</c> reads what that writes.
/// </summary>
public sealed class Tip
{
    public const int MostRows = 8;

    private readonly TipRow[] _rows;

    private Tip(string words, TipRow[] rows)
    {
        Words = words;
        _rows = rows;
    }

    /// <summary>The whole tip, or the title where it has rows.</summary>
    public string Words { get; }

    public IReadOnlyList<TipRow> Rows => _rows;

    /// <summary>As it is read aloud, and as <c>tooltip.js</c> writes it into the tip's text.</summary>
    public string Spoken => string.Join(". ", _rows.Select(row => $"{row.Name}: {row.Value}").Prepend(Words));

    /// <summary>Null where there are no words to show.</summary>
    public static implicit operator Tip?(string? words) => string.IsNullOrWhiteSpace(words) ? null : new Tip(words, []);

    public static Tip Titled(string title, params TipRow[] rows)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(rows.Length, MostRows, nameof(rows));
        return new Tip(title, [.. rows]);
    }

    /// <summary>The attributes that give an element the tip; null, which adds none, where there is no tip.</summary>
    public static IReadOnlyDictionary<string, object>? On(Tip? tip)
    {
        if (tip is null)
        {
            return null;
        }

        var attributes = new Dictionary<string, object> { ["data-tip"] = tip.Words };
        if (tip._rows.Length > 0)
        {
            attributes["data-tip-rows"] = JsonSerializer.Serialize(tip._rows.Select(row => new[] { row.Name, row.Value }));
        }

        return attributes;
    }
}
