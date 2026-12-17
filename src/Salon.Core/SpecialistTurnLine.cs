using System.Text.RegularExpressions;

namespace Salon.Core;

/// <summary>
/// How a Specialist's turns are told in a line, for the page and for <c>salon specialist show</c> alike. What is
/// recorded of a failed turn stays whole in its log; only what is shown is short.
/// </summary>
public static partial class SpecialistTurnLine
{
    public const int LongestReason = 160;

    private const string UsageStart = "salon validate <workflow>";

    private const string UsageOnly = "salon refused the command and printed its usage. The log has what was said.";

    /// <summary>
    /// The reason a turn failed as one short line: the first line of the problem that is not a frame of a stack or salon's
    /// usage text, with its spaces made single and cut at <see cref="LongestReason"/> characters.
    /// </summary>
    public static string Reason(string problem)
    {
        var lines = problem.ReplaceLineEndings("\n").Split('\n').Select(l => l.Trim()).ToList();
        var usage = lines.FindIndex(l => l.StartsWith(UsageStart, StringComparison.Ordinal));
        if (usage >= 0)
        {
            lines = lines[..usage];
        }

        var first = lines.FirstOrDefault(l => l.Length > 0 && !StackFrame().IsMatch(l));
        if (first is null)
        {
            return usage >= 0 ? UsageOnly : "The turn failed, and no reason was given.";
        }

        first = Spaces().Replace(first, " ");
        return first.Length <= LongestReason ? first : first[..(LongestReason - 1)].TrimEnd() + "…";
    }

    /// <summary>How a Specialist's conversation stands: why its last turn failed, or that a turn is under way, or what waits, or that it is idle.</summary>
    /// <param name="heard">How many reasons its listeners heard wait for a turn, besides what was said in the conversation.</param>
    public static string Standing(ConversationState state, int heard = 0) =>
        state.OpenTurn is not null ? "running, a turn is under way"
        : state.LastProblem is { } problem ? $"last turn failed: {Reason(problem)}"
        : state.Pending.Count() + heard is var waiting and > 0 ? $"waiting, {(waiting == 1 ? "1 matter waits" : $"{waiting} matters wait")} for its next turn"
        : "idle, nothing waits for a turn";

    [GeneratedRegex(@"^at\s+\S+\(.*\)")]
    private static partial Regex StackFrame();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();
}
