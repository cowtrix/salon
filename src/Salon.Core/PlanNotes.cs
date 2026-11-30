namespace Salon.Core;

/// <summary>The note a plan's writer leaves for the agent that will own the plan once it is approved.</summary>
public static class PlanNotes
{
    public const string Tool = "plan_note";

    /// <summary>The longest a note may be, in characters. A longer one is refused, never cut.</summary>
    public const int Longest = 4000;

    /// <summary>Whether a step may write a plan's document, and so leave its note.</summary>
    public static bool OfferedTo(Step step) =>
        step.Kind == StepKind.Author
        && step.WriteScope.Any(pattern => Globs.Overlaps(pattern, $"{Plans.Folder}/**"));

    /// <summary>Why a note is not taken, or null when it is.</summary>
    public static string? Refusal(string text) =>
        text.Length == 0 ? "Give the note: what the plan's owner needs and the plan does not hold."
        : text.Length > Longest ? $"The note is {text.Length} characters, and may be at most {Longest}. Shorten it; nothing is cut for you."
        : text.Any(c => char.IsControl(c) && c != '\n') ? "The note may not contain a control character other than a newline."
        : null;
}
