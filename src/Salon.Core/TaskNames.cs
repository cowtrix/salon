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
    public static string? Refusal(string name, string icon) =>
        NameRefusal(name) ?? (IsOneEmoji(icon) ? null : "The icon must be exactly one emoji.");

    /// <summary>Why a name is not taken, or null when it is. Judged as given, untrimmed.</summary>
    public static string? NameRefusal(string name)
    {
        if (!name.EnumerateRunes().Any(r => Rune.IsLetterOrDigit(r) && !Blank(r)))
        {
            return "The name is empty.";
        }

        if (name.Length > Longest)
        {
            return $"The name is {name.Length} characters long, and the most is {Longest}. Use a few plain words, not a sentence.";
        }

        if (!IsPlain(name) || name.Zip(name.Skip(1)).Any(pair => char.IsWhiteSpace(pair.First) && char.IsWhiteSpace(pair.Second)))
        {
            return "The name must be one line of plain text.";
        }

        return null;
    }

    // Nothing that is not seen yet changes how the text about it is drawn: no control or formatting characters,
    // no second line, and no pile of marks on one letter.
    private static bool IsPlain(string name)
    {
        var marks = 0;
        var afterLetter = false;
        foreach (var rune in name.EnumerateRunes())
        {
            // The two joiners that some scripts spell words with are let through where they spell: one at a
            // time, after a letter or its mark. Half a pair of surrogates is read as the replacement character.
            if (rune.Value is 0x200C or 0x200D)
            {
                if (!afterLetter)
                {
                    return false;
                }

                afterLetter = false;
                continue;
            }

            if (rune.Value == 0xFFFD || Blank(rune))
            {
                return false;
            }

            afterLetter = Rune.IsLetter(rune) || Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;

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

    // What is drawn as nothing and is not a space: the Hangul fillers and the empty braille pattern.
    private static bool Blank(Rune rune) => rune.Value is 0x115F or 0x1160 or 0x3164 or 0xFFA0 or 0x2800;

    // One thing as a person sees it: a pictograph, with at most what joins or colours pictographs after it; or
    // a keycap; or an arrow or mark of punctuation shown as an emoji. A letter, a digit, a word, a sign of
    // plain text, a line of a box or a blank is not an icon.
    private static bool IsOneEmoji(string icon)
    {
        if (icon.Length is 0 or > 16 || new StringInfo(icon).LengthInTextElements != 1)
        {
            return false;
        }

        if (icon is [(>= '0' and <= '9') or '#' or '*', '\uFE0F', '\u20E3'])
        {
            return true;
        }

        if (icon is [>= '\u203C' and < '\u2500', '\uFE0F']
            && Rune.GetUnicodeCategory(new Rune(icon[0])) is UnicodeCategory.MathSymbol or UnicodeCategory.OtherPunctuation or UnicodeCategory.OtherSymbol)
        {
            return true;
        }

        var (first, last) = (true, 0);
        foreach (var rune in icon.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            var pictograph = rune.Value >= 0x203C && rune.Value != 0xFFFD && category == UnicodeCategory.OtherSymbol
                && rune.Value is not ((>= 0x2500 and <= 0x259F) or (>= 0x2800 and <= 0x28FF) or 0xFFFC or 0x1D159);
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
