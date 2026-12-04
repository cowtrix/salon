namespace Salon.Core;

/// <summary>How an author says what its change does, which becomes the body of the attempt's commit.</summary>
public static class DescribeChange
{
    public const string Tool = "describe_change";

    public const int MostWords = 100;

    /// <summary>In characters. A commit's message is passed to git on its command line, which has a limit of its own.</summary>
    public const int Longest = 2000;

    /// <summary>The text as it is judged and kept: line endings made one, and no blank lines before it or space after it.</summary>
    public static string Text(string given) => given.ReplaceLineEndings("\n").TrimStart('\n').TrimEnd();

    /// <summary>
    /// Why a text, as <see cref="Text"/> gives it, is not taken, or null when it is. A text that is taken must pass the
    /// check of a commit message's body, so words and lines are read here as they are there.
    /// </summary>
    public static string? Refusal(string text)
    {
        if (text.Length == 0)
        {
            return "The text is empty. Say in plain words what your change does.";
        }

        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length;
        if (words > MostWords)
        {
            return $"The text is {words} words. Say it in at most {MostWords}.";
        }

        if (text.Length > Longest)
        {
            return $"The text is {text.Length} characters. Say it in at most {Longest}.";
        }

        if (text.Any(c => char.IsControl(c) && c is not ('\n' or '\t')))
        {
            return "The text holds a control character. Give plain text.";
        }

        if (text.Split('\n').Any(line => line.StartsWith("Salon-", StringComparison.Ordinal)))
        {
            return "A line of the text begins `Salon-`, which only the commit's trailers do. Begin that line another way.";
        }

        return null;
    }
}
