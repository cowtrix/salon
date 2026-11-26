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
        if (!name.Any(char.IsLetterOrDigit))
        {
            return "The name is empty.";
        }

        if (name.Length > Longest)
        {
            return $"The name is {name.Length} characters long, and the most is {Longest}. Use a few plain words, not a sentence.";
        }

        if (!IsPlain(name))
        {
            return "The name must be one line of plain text.";
        }

        return IsOneEmoji(icon) ? null : "The icon must be exactly one emoji.";
    }

    // Nothing that is not seen yet changes how the text about it is drawn: no control or formatting characters,
    // no second line, and no pile of marks on one letter.
    private static bool IsPlain(string name)
    {
        var marks = 0;
        foreach (var rune in name.EnumerateRunes())
        {
            // The two joiners that some scripts spell words with are let through; half a pair of surrogates
            // is read as the replacement character, and is not.
            if (rune.Value is 0x200C or 0x200D)
            {
                continue;
            }

            if (rune.Value == 0xFFFD)
            {
                return false;
            }

            switch (Rune.GetUnicodeCategory(rune))
            {
                case UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator
                    or UnicodeCategory.PrivateUse or UnicodeCategory.OtherNotAssigned:
                    return false;
                case UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark:
                    if (++marks > 2)
                    {
                        return false;
                    }

                    break;
                default:
                    marks = 0;
                    break;
            }
        }

        return true;
    }

    // One thing as a person sees it: a pictograph, with at most what joins or colours pictographs after it.
    // A letter, a digit, a word or a sign of plain text is not an icon.
    private static bool IsOneEmoji(string icon)
    {
        if (icon.Length is 0 or > 16 || new StringInfo(icon).LengthInTextElements != 1)
        {
            return false;
        }

        var (first, last) = (true, 0);
        foreach (var rune in icon.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            var pictograph = rune.Value >= 0x203C && rune.Value != 0xFFFD && category == UnicodeCategory.OtherSymbol;
            var after = category == UnicodeCategory.ModifierSymbol || rune.Value is 0x200D or 0xFE0F or (>= 0xE0020 and <= 0xE007F);
            if (!(pictograph || (!first && after)))
            {
                return false;
            }

            (first, last) = (false, rune.Value);
        }

        return last != 0x200D;
    }
}
