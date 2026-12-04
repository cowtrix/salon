namespace Salon.Core;

/// <summary>How a step's agent says what got in its way, which its log cannot show.</summary>
public static class ReportFriction
{
    public const string Tool = "report_friction";

    /// <summary>The most reports one attempt of a step may leave. A refused call is none.</summary>
    public const int Most = 2;

    /// <summary>In characters.</summary>
    public const int Longest = 600;

    /// <summary>The text as it is judged and kept: line endings made one, and no blank lines before it or space after it.</summary>
    public static string Text(string given) => given.ReplaceLineEndings("\n").TrimStart('\n').TrimEnd();

    /// <summary>Why a text, as <see cref="Text"/> gives it, is not taken from an attempt that has left <paramref name="made"/> reports, or null when it is.</summary>
    public static string? Refusal(string text, int made)
    {
        if (made >= Most)
        {
            return $"This attempt has made its {Most} reports, the most it may make. Go on with your work.";
        }

        if (text.Length == 0)
        {
            return "The text is empty. Say what got in your way, what it cost and what would have spared it.";
        }

        return text.Length > Longest ? $"The text is {text.Length} characters. Say it in at most {Longest}." : null;
    }
}
