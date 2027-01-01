using System.Globalization;

namespace Salon.Core;

/// <summary>A follow-up as its tool was given it, trimmed and with its days read.</summary>
public sealed record GivenFollowUp(string Title, string Try, string Judge, int Days);

/// <summary>
/// How the author of a task of no plan leaves the person something to try or measure, which salon records when the
/// task's work merges.
/// </summary>
public static class LeaveFollowUp
{
    public const string Tool = "leave_follow_up";

    /// <summary>In characters.</summary>
    public const int LongestTitle = 100;

    /// <summary>In characters, of each of the two texts.</summary>
    public const int Longest = 2000;

    /// <summary>Ten years. A date further off than a calendar holds cannot be reckoned.</summary>
    public const int MostDays = 3650;

    /// <summary>When a follow-up that waits this many days is due, as the person is told at the gate.</summary>
    public static string Due(int days) => days switch
    {
        0 => "When the work lands",
        1 => "1 day after the work lands",
        _ => $"{days} days after the work lands",
    };

    /// <summary>A task of a plan leaves its follow-ups as steps of the plan.</summary>
    public static bool OfferedTo(TaskState task) => task.Plan is null && task.PlanSteps.Count == 0;

    /// <param name="days">Empty where the tool was given none: due when the work lands.</param>
    /// <returns>The follow-up, or why it is not taken.</returns>
    public static (GivenFollowUp? FollowUp, string? Refusal) Read(string title, string toTry, string tell, string days)
    {
        title = title.Trim();
        toTry = DescribeChange.Text(toTry);
        tell = DescribeChange.Text(tell);
        var due = 0;
        var why = TitleRefusal(title)
            ?? Refusal(toTry, "what to try or measure")
            ?? Refusal(tell, "how to tell good from bad")
            ?? (days.Length == 0 || int.TryParse(days, NumberStyles.None, CultureInfo.InvariantCulture, out due) && due <= MostDays
                ? null
                : $"Give the days as a whole number from 0 to {MostDays}.");
        return why is null ? (new GivenFollowUp(title, toTry, tell, due), null) : (null, why);
    }

    private static string? TitleRefusal(string title) =>
        title.Length == 0 ? "Give a title."
        : title.Any(char.IsControl) ? "Give the title as one line of plain text."
        : title.Length > LongestTitle ? $"The title is {title.Length} characters. Say it in at most {LongestTitle}."
        : null;

    private static string? Refusal(string text, string what) =>
        text.Length == 0 ? $"Say {what}."
        : text.Length > Longest ? $"The text on {what} is {text.Length} characters. Say it in at most {Longest}."
        : text.Any(c => char.IsControl(c) && c is not ('\n' or '\t')) ? $"The text on {what} holds a control character. Give plain text."
        : null;
}
