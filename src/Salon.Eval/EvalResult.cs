using System.Text.Json.Serialization;

namespace Salon.Eval;

/// <summary>
/// How one repeat of a case came out. In a pass rate, <see cref="OverBudget"/> is an answer that did not pass, so that
/// a text that makes an agent dearer shows; <see cref="Blocked"/> is left out, being neither a pass nor a failure.
/// </summary>
public enum EvalOutcome
{
    [JsonStringEnumMemberName("pass")]
    Pass,

    /// <summary>Right, but above the case's weighted tokens.</summary>
    [JsonStringEnumMemberName("over budget")]
    OverBudget,

    [JsonStringEnumMemberName("fail")]
    Fail,

    /// <summary>No answer: a broken process, a provider's limit, a time limit or a missing verdict.</summary>
    [JsonStringEnumMemberName("blocked")]
    Blocked,
}

public static class Outcomes
{
    /// <param name="right">Whether the answer was right; null when there was none, whatever it cost.</param>
    /// <param name="tokens">The weighted tokens used.</param>
    /// <param name="limit">The case's weighted tokens.</param>
    public static EvalOutcome Of(bool? right, long tokens, long limit) => right switch
    {
        null => EvalOutcome.Blocked,
        false => EvalOutcome.Fail,
        true => tokens > limit ? EvalOutcome.OverBudget : EvalOutcome.Pass,
    };
}

/// <summary>What gave a result. A later result can be set beside it only knowing these.</summary>
public sealed record EvalSource
{
    /// <summary>The commit of salon that was run.</summary>
    public required string Commit { get; init; }

    /// <summary>Whether that checkout held changes that were not committed.</summary>
    public required bool Changed { get; init; }

    /// <summary>The mark of the text or prompt the agent was given, as <see cref="Marks.OfText"/> makes it.</summary>
    public required string TextMark { get; init; }

    /// <summary><see cref="EvalCase.Mark"/>.</summary>
    public required string CaseMark { get; init; }

    public required string Model { get; init; }
    public required string Provider { get; init; }

    /// <summary>
    /// The effort the model ran at; for task evals, <c>level=effort</c> for each level that has one, in name order.
    /// Null where none was set, and in results saved before this was recorded.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Effort { get; init; }
}

/// <summary>One repeat of one case.</summary>
public sealed record EvalResult
{
    public required string Case { get; init; }

    /// <summary>Starts at 1.</summary>
    public required int Repeat { get; init; }

    public required EvalOutcome Outcome { get; init; }

    /// <summary>The weighted tokens used.</summary>
    public required long Tokens { get; init; }

    /// <summary>The case's weighted tokens when it ran.</summary>
    public required long Limit { get; init; }

    public required EvalSource Source { get; init; }

    public required DateTimeOffset At { get; init; }

    /// <summary>What a reader needs to judge the outcome, such as why there was no answer. May be empty.</summary>
    public string Detail { get; init; } = "";

    /// <summary>The whole of what a verifying step that answered said. Null for other results.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Findings { get; init; }

    /// <summary>The whole of what a case that expects words of the reply was answered with. Null for other results.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Reply { get; init; }

    /// <summary>What a fixture task's log and check showed. Null for other results.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public TaskColumns? Columns { get; init; }
}
