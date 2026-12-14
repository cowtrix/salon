using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>The title of a step or part of a plan, read from its text: a bold run it begins with, ending in a full stop.</summary>
public static partial class StepTitles
{
    /// <summary>The most characters a written title may have, and the most a title made of a text's first words has.</summary>
    public const int Longest = TaskNames.Longest;

    /// <summary>The right form of a written title, as refusals give it.</summary>
    public const string Form = "A title is a few words in bold, ending in a full stop, written first in the step's text: `**Retry after a merge.**`. The title names the part changed and what changes.";

    [GeneratedRegex(@"^\*\*(?!\s)((?:(?!\*\*).)+?)\.\*\*", RegexOptions.Singleline)]
    private static partial Regex Run();

    /// <summary>
    /// A bold run, or a span of code, which is matched so that nothing in it is taken for bold. Asterisks beside a
    /// slash are a path's, as in <c>src/**</c>.
    /// </summary>
    [GeneratedRegex(@"(`[^`]*`)|(?<![\w/*])\*\*(?![\s*/])((?:`[^`]*`|(?!\*\*)[^`])+?)(?<![\s/])\*\*(?![\w/*])")]
    private static partial Regex Bold();

    /// <summary>The bold run a text begins with, marks and all; null where it begins with no title.</summary>
    public static string? RunOf(string text) => Run().Match(text) is { Success: true } run && run.Groups[1].Value.Trim().Length > 0 ? run.Value : null;

    /// <summary>The title written in a text, without the bold marks and the full stop; null where none is written.</summary>
    public static string? Written(string text) => RunOf(text) is { } run ? run[2..^3].Trim() : null;

    /// <summary>The written title, or the text's first words where it has none.</summary>
    public static string Of(string text) => Written(text) ?? FirstWords(Plain(text).Trim());

    /// <summary>What is shown beneath the title: the text after a written title, and the whole text where none is written.</summary>
    public static string Beneath(string text) => Plain(RunOf(text) is { } run ? text[run.Length..] : text).Trim();

    /// <summary>A text without the marks of its bold runs.</summary>
    public static string Plain(string text) => Bold().Replace(text, found => found.Groups[1].Success ? found.Value : found.Groups[2].Value);

    private static string FirstWords(string text)
    {
        if (text.Length <= Longest)
        {
            return text.TrimEnd('.');
        }

        // One place is kept for the "…" that says the words go on.
        var keep = text.LastIndexOf(' ', Longest - 1);
        if (keep <= 0)
        {
            keep = char.IsHighSurrogate(text[Longest - 2]) ? Longest - 2 : Longest - 1;
        }

        return $"{text[..keep].TrimEnd(' ', ',', ';', ':', '.')}…";
    }
}
