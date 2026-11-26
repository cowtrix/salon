using System.Globalization;
using System.Text;

namespace Salon.Core;

/// <summary>The name and the icon an agent gives its task, and what makes them acceptable.</summary>
public static class TaskNames
{
    /// <summary>The tool by which an agent names its task. It is called with the name, then the icon.</summary>
    public const string Tool = "name_task";

    public const int Longest = 40;

    /// <summary>Why a name and an icon are not taken, or null when they are. Both are judged as given, untrimmed.</summary>
    public static string? Refusal(string name, string icon)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return "The name is empty.";
        }

        if (name.Length > Longest)
        {
            return $"The name is {name.Length} characters long, and the most is {Longest}. Use a few plain words, not a sentence.";
        }

        if (name.Any(char.IsControl))
        {
            return "The name must be one line of plain text.";
        }

        return IsOneEmoji(icon) ? null : "The icon must be exactly one emoji.";
    }

    // One thing as a person sees it, beginning with a symbol: a letter, a digit or a word is not an icon.
    private static bool IsOneEmoji(string icon) =>
        icon.Length is > 0 and <= 16
        && new StringInfo(icon).LengthInTextElements == 1
        && Rune.TryGetRuneAt(icon, 0, out var first)
        && Rune.GetUnicodeCategory(first) == UnicodeCategory.OtherSymbol;
}
