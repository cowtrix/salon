using System.Globalization;

namespace Salon.Core;

/// <summary>
/// The one agreed way to refer to a thing: a project's prefix, the kind of thing, and its number among that
/// kind, written <c>SAL-TK-7</c> with no leading zeroes.
/// </summary>
public readonly record struct Address(string Prefix, string Kind, long Number)
{
    public override string ToString() => string.Create(CultureInfo.InvariantCulture, $"{Prefix}-{Kind}-{Number}");

    /// <summary>The branch of what the address names: <c>sal/tk-5</c> for SAL-TK-5.</summary>
    public string Branch => string.Create(CultureInfo.InvariantCulture, $"{Prefix.ToLowerInvariant()}/{Kind.ToLowerInvariant()}-{Number}");
}

/// <summary>What is and is not an address. Nothing here knows what any kind is.</summary>
public static class Addresses
{
    /// <summary>The kind of a request made to salon.</summary>
    public const string Task = "TK";

    public const int PrefixLength = 3;
    public const int KindLength = 2;

    /// <summary>Three capital letters or digits.</summary>
    public static bool IsPrefix(string? text) => text is { Length: PrefixLength } && text.All(c => c is (>= 'A' and <= 'Z') or (>= '0' and <= '9'));

    /// <summary>Two capital letters.</summary>
    public static bool IsKind(string? text) => text is { Length: KindLength } && text.All(c => c is >= 'A' and <= 'Z');

    /// <summary>
    /// Reads an address. One written with leading zeroes is read as the same address. Null for anything else,
    /// a number of nought among it.
    /// </summary>
    public static Address? Parse(string? text)
    {
        if (text?.Split('-') is not [var prefix, var kind, var digits] || !IsPrefix(prefix) || !IsKind(kind)
            || digits.Length is 0 or > 18 || !digits.All(char.IsAsciiDigit)
            || !long.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var number) || number <= 0)
        {
            return null;
        }

        return new Address(prefix, kind, number);
    }

    /// <summary>
    /// The prefix of a project: the one its settings give, or else the first three letters and digits of the
    /// name it goes by, in capitals, filled out with X where the name is shorter.
    /// </summary>
    public static string PrefixFor(string? configured, string name)
    {
        if (IsPrefix(configured))
        {
            return configured!;
        }

        var letters = new string([.. name.ToUpperInvariant().Where(c => c is (>= 'A' and <= 'Z') or (>= '0' and <= '9')).Take(PrefixLength)]);
        return letters.PadRight(PrefixLength, 'X');
    }
}
