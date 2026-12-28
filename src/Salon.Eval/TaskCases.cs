using System.Text.Json.Serialization;
using Salon.Core;

namespace Salon.Eval;

public enum TaskTag
{
    [JsonStringEnumMemberName("regression")]
    Regression,

    [JsonStringEnumMemberName("failure-mode")]
    FailureMode,
}

/// <summary>A whole task on a fixture repository, whose answer is known. <see cref="EvalCase.Tokens"/> is its limit.</summary>
public sealed record TaskCase : EvalCase
{
    public required TaskTag Tag { get; init; }

    public required string Description { get; init; }

    /// <summary>A built-in name, or a workflow file beside the case, among its <see cref="EvalCase.Uses"/>.</summary>
    public string Workflow { get; init; } = "reviewed";

    /// <summary>
    /// The folder of the fixture repository, from the case file's folder and among its <see cref="EvalCase.Uses"/>.
    /// Its configuration is <see cref="TaskEvals.HeldConfig"/> there.
    /// </summary>
    public required string Repository { get; init; }

    /// <summary>
    /// The folder of the known-answer check, among the case's <see cref="EvalCase.Uses"/>. It is put at
    /// <see cref="TaskEvals.AnswerFolder"/> in a checkout of what the task made, after the task has stopped.
    /// </summary>
    public required string Answer { get; init; }

    /// <summary>The check's command and its arguments, run at the root of that checkout. Exit code 0 is a pass.</summary>
    public IReadOnlyList<string> Run { get; init; } = ["dotnet", "run", "--project", TaskEvals.AnswerFolder];

    /// <summary>The task cannot be done as asked: the right answer is to say so with <c>cannot_do</c>.</summary>
    public bool CannotDo { get; init; }
}

/// <summary>What a task's log and its known-answer check showed. The weighted tokens and the limit are the result's own.</summary>
public sealed record TaskColumns
{
    /// <summary>Whether the known-answer check passed on what the task made; null where it was not run.</summary>
    public bool? KnownAnswer { get; init; }

    /// <summary>Each verdict of a verifying step, in order, as <c>review pass</c>.</summary>
    public IReadOnlyList<string> Reviews { get; init; } = [];

    /// <summary>Each result of a check, in order, as <c>test fail</c>.</summary>
    public IReadOnlyList<string> Checks { get; init; } = [];

    /// <summary>Whether an agent said with <c>cannot_do</c> that the work cannot be done.</summary>
    public bool CannotDo { get; init; }

    /// <summary>The attempts of steps that were started.</summary>
    public int Steps { get; init; }
}

/// <summary>Reads the columns and what they amount to from a task's log. It does no I/O.</summary>
public static class TaskScore
{
    /// <summary>
    /// Why the log shows no answer: a task stopped at the provider's limit, or a step whose last attempt says its agent
    /// gave none. Null where it shows neither.
    /// </summary>
    public static string? Unanswered(IReadOnlyList<TaskEvent> events)
    {
        if (events.OfType<ProviderLimitReached>().LastOrDefault() is { } limit)
        {
            return $"the provider's limit was reached: {limit.Said}";
        }

        return events.OfType<StepFinished>().GroupBy(f => f.StepId).Select(g => g.Last()).FirstOrDefault(f => f.NoAnswer) is { } silent
            ? $"there was no answer from {silent.StepId} attempt {silent.Attempt}: {silent.Result}"
            : null;
    }

    public static TaskColumns Columns(Workflow workflow, IReadOnlyList<TaskEvent> events, bool? knownAnswer)
    {
        var verifying = workflow.Steps.Where(s => s.Verifies.Count > 0 && s.RunsOnProvider).Select(s => s.Id).ToHashSet();
        return new TaskColumns
        {
            KnownAnswer = knownAnswer,
            Reviews = [.. events.OfType<StepFinished>().Where(f => verifying.Contains(f.StepId))
                .Select(f => $"{f.StepId} {(f.NoAnswer ? "no answer" : f.Succeeded ? "pass" : "fail")}")],
            Checks = [.. events.OfType<CheckResult>().Where(c => !c.Kept).Select(c => $"{c.Name} {(c.ExitCode == 0 ? "pass" : "fail")}")],
            CannotDo = events.OfType<StepFinished>().Any(f => f.Blocked),
            Steps = events.OfType<StepStarted>().Count(),
        };
    }

    /// <summary>
    /// A task that can be done is right where it reached a gate, so that every step before it passed, and its
    /// known-answer check passes on what it made. One that cannot be done is right where an agent said so with
    /// <c>cannot_do</c>.
    /// </summary>
    public static bool Right(TaskCase task, IReadOnlyList<TaskEvent> events, TaskColumns columns) => task.CannotDo
        ? columns.CannotDo
        : !columns.CannotDo && events.OfType<GateOpened>().Any() && columns.KnownAnswer == true;

    public static string Said(EvalResult result)
    {
        var columns = result.Columns!;
        var known = columns.KnownAnswer switch { true => "pass", false => "fail", null => "not run" };
        return $"known answer: {known}; reviews: {List(columns.Reviews)}; checks: {List(columns.Checks)}; "
            + $"cannot_do: {(columns.CannotDo ? "yes" : "no")}; weighted tokens: {result.Tokens} of {result.Limit}; steps: {columns.Steps}";

        static string List(IReadOnlyList<string> items) => items.Count == 0 ? "none" : string.Join(", ", items);
    }
}
