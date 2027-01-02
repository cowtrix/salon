using System.Globalization;
using Salon.Core;

namespace Salon.UI;

internal static class Format
{
    public const string NoValue = "–";

    public static string Address(TaskView task) => Address(task.Repository, task.TaskId);

    /// <summary>What a task is called: the name and icon its agent gave it, or the first line of what was asked, or its id.</summary>
    public static string Title(TaskView task) =>
        task.Name is { } name ? (task.Icon is { Length: > 0 } icon ? $"{icon} {name}" : name)
        : string.IsNullOrWhiteSpace(task.Description) ? task.TaskId : FirstLine(task.Description, 200);

    /// <summary>A node's label with its icon before it, when it has one.</summary>
    public static string Title(WorldNode node) => node.Icon is { Length: > 0 } icon ? $"{icon} {node.Label}" : node.Label;

    /// <summary>The address of a task's page, relative to the site's root.</summary>
    public static string Address(string repository, string taskId) => $"r/{repository}/tasks/{taskId}";

    public static string Address(RepositoryView repository) => $"r/{repository.Key}";

    public static bool Waiting(TaskView task) => WaitRule.Task(task);

    public static string Tokens(long count) => count.ToString("N0", CultureInfo.InvariantCulture);

    /// <summary>Whether <see cref="ShortTokens"/> leaves digits out, so that the exact figure belongs in a tip.</summary>
    public static bool Shortened(long count) => count >= 1_000_000;

    /// <summary>A count as the page draws it: from a million in millions or billions, the one decimal cut and not rounded.</summary>
    public static string ShortTokens(long count) => count switch
    {
        >= 1_000_000_000 => Tenths(count / 100_000_000, "B"),
        >= 1_000_000 => Tenths(count / 100_000, "M"),
        _ => Tokens(count),
    };

    /// <summary>The tip of an element that draws a count: <paramref name="tip"/>, with the exact figure where the count is shortened.</summary>
    public static Tip? TokensTip(long count, string? tip = null) =>
        !Shortened(count) ? tip : tip is null ? Tokens(count) : $"{tip}: {Tokens(count)}";

    private static string Tenths(long tenths, string unit) => string.Create(CultureInfo.InvariantCulture, $"{tenths / 10:N0}.{tenths % 10}{unit}");

    /// <summary>What an assembled step is called: the library step it is of, or else its kind.</summary>
    public static string Called(Step step) =>
        step.Library is { } name && StepLibrary.Find(name) is { } library && library.Kind == step.Kind && library.Role == step.Role
            ? name
            : step.Kind.ToString();

    public static string Right(StepRight right) =>
        right.Any ? $"{right.Name}: any host" : right.Hosts is { Count: > 0 } hosts ? $"{right.Name}: {string.Join(", ", hosts)}" : right.Name;

    public static string Time(DateTimeOffset? at) =>
        at is { } value ? value.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture) : NoValue;

    public static string TimeOfDay(DateTimeOffset at) => at.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);

    /// <summary>A plan's wait as its tip says it: the cause, and when it should go on where that is known.</summary>
    public static string Cause(PlanWait wait) => wait.Resumes is { } resumes ? $"{wait.Cause}. Resets at {TimeOfDay(resumes)}." : $"{wait.Cause}.";

    public static string Day(DateTimeOffset? at) =>
        at is { } value ? value.ToLocalTime().ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture) : NoValue;

    public static string Date(DateTimeOffset at) => at.ToLocalTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    /// <summary>A moment to the second, for the tip of a time the page draws shorter.</summary>
    public static string Exact(DateTimeOffset at) => at.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    /// <summary>
    /// How long before <paramref name="now"/> a moment was, cut and not rounded; from seven days on, its date and time.
    /// A moment ahead of the clock is "just now".
    /// </summary>
    public static string Age(DateTimeOffset at, DateTimeOffset now) => (now - at) switch
    {
        { TotalMinutes: < 1 } => "just now",
        { TotalHours: < 1 } age => Ago((int)age.TotalMinutes, "minute"),
        { TotalDays: < 1 } age => Ago((int)age.TotalHours, "hour"),
        { TotalDays: < 7 } age => Ago((int)age.TotalDays, "day"),
        _ => Day(at),
    };

    private static string Ago(int count, string unit) => $"{count} {unit}{(count == 1 ? "" : "s")} ago";

    public static string Duration(TimeSpan span) => span switch
    {
        { TotalSeconds: < 1 } => "under 1s",
        { TotalMinutes: < 1 } => $"{span.Seconds}s",
        { TotalHours: < 1 } => $"{span.Minutes}m {span.Seconds}s",
        _ => $"{(int)span.TotalHours}h {span.Minutes}m",
    };

    public static string Commit(string? hash) => hash is { Length: > 8 } ? hash[..8] : hash ?? NoValue;

    public static string FirstLine(string text, int limit = 120)
    {
        var line = text.AsSpan().Trim();
        var end = line.IndexOfAny('\r', '\n');
        if (end >= 0)
        {
            line = line[..end];
        }

        return Cut(line.ToString(), limit + 1);
    }

    /// <summary>At most <paramref name="limit"/> characters, the last an ellipsis when something was removed. A surrogate pair is never split.</summary>
    public static string Cut(string text, int limit)
    {
        if (text.Length <= limit)
        {
            return text;
        }

        var keep = limit - 1;
        if (char.IsHighSurrogate(text[keep - 1]))
        {
            keep--;
        }

        return $"{text[..keep]}…";
    }

    public static string Label(TaskView task) => task.GivenUp ? "Declined" : task.Outcome switch
    {
        TaskOutcome.Running or TaskOutcome.Approved when task.Queued is not null => MergeWait.Waiting,
        TaskOutcome.Running when task.WaitsOnAnswers => "Waiting on you",
        TaskOutcome.Running when task.Stalled => "Stalled",
        TaskOutcome.Running => "Running",
        TaskOutcome.Paused => "Paused",
        TaskOutcome.AwaitingGate => "Waiting on you",
        TaskOutcome.Approved when task.MergeWaits => "Not merged",
        TaskOutcome.Approved when task.Merge is not null => "Merged",
        TaskOutcome.Approved => "Approved",
        TaskOutcome.Rejected => "Declined",
        TaskOutcome.Escalated => "Escalated",
        TaskOutcome.BudgetExceeded => task.BudgetStop is { Until: not null } ? "At limit" : task.BudgetStop is { Plan: not null } ? "Plan over budget" : "Over budget",
        TaskOutcome.ProviderLimit => "Provider limit",
        _ => task.Outcome.ToString(),
    };

    /// <summary>
    /// <see cref="Label(TaskView)"/>, or what the task's node says where it is quiet, which the task alone does not tell.
    /// A badge above the task's panel says <paramref name="causeShown"/> as in <see cref="WorldSession.HeadStateWithCause"/>.
    /// </summary>
    public static string Label(TaskView task, WorldNode? node, bool causeShown = false) => node is not null && Quiet(node) ? WorldSession.HeadStateWithCause(node, causeShown) : Label(task);

    public static string Css(TaskView task, WorldNode? node) => node is not null && Quiet(node) ? Css(node) : Css(task);

    private static bool Quiet(WorldNode node) => WorldSession.StateName(node) == WorldSession.StateName(NodeState.Quiet);

    public static string Css(TaskView task) => task.GivenUp ? "failed" : task.Outcome switch
    {
        TaskOutcome.Running or TaskOutcome.Approved when task.Queued is not null => "waiting",
        TaskOutcome.Running when task.WaitsOnAnswers || task.Stalled => "awaiting",
        TaskOutcome.Running => "running",
        TaskOutcome.Paused => "paused",
        TaskOutcome.AwaitingGate => "awaiting",
        TaskOutcome.Approved when task.MergeWaits => "awaiting",
        TaskOutcome.Approved => "passed",
        TaskOutcome.Rejected => "failed",
        TaskOutcome.Escalated => "escalated",
        TaskOutcome.BudgetExceeded => "escalated",
        TaskOutcome.ProviderLimit => "awaiting",
        _ => "waiting",
    };

    /// <summary>A node's colour: a stalled one is never shown as running.</summary>
    public static string Css(WorldNode node) => node.State is NodeState.Paused or NodeState.Pausing ? Css(node.State) : node.Stalled ? "awaiting" : node.WaitsToMerge ? "quiet" : node.Next is not null && node.State == NodeState.Waiting ? "next" : node.Checking ? "running" : Css(node.State);

    public static string Css(LinkState state) => state switch
    {
        LinkState.Live => "running",
        LinkState.Done => "passed",
        LinkState.Refused => "failed",
        LinkState.Quiet => "quiet",
        LinkState.AwaitingHuman => "awaiting",
        _ => "waiting",
    };

    public static string Css(NodeState state) => state switch
    {
        NodeState.Running => "running",
        NodeState.AwaitingHuman => "awaiting",
        NodeState.Passed => "passed",
        NodeState.Failed => "failed",
        NodeState.Escalated => "escalated",
        NodeState.Paused => "paused",
        NodeState.Pausing => "pausing",
        NodeState.Dropped => "dropped",
        NodeState.Quiet => "quiet",
        _ => "waiting",
    };

    public static string Label(StepStatus status) => status switch
    {
        StepStatus.AwaitingDecision or StepStatus.Asking => "Waiting on you",
        StepStatus.Waiting => "Not started",
        StepStatus.AtLimit => "Provider limit",
        _ => status.ToString(),
    };

    public static string Css(StepStatus status) => status switch
    {
        StepStatus.Running => "running",
        StepStatus.AwaitingDecision or StepStatus.Asking or StepStatus.AtLimit => "awaiting",
        StepStatus.Passed => "passed",
        StepStatus.Failed => "failed",
        StepStatus.Escalated => "escalated",
        StepStatus.Paused => "paused",
        _ => "waiting",
    };

    public static string Label(StepView step) => (step.Step.Kind, step.Status) switch
    {
        (StepKind.HumanGate, StepStatus.Passed) => "Approved",
        (StepKind.HumanGate, StepStatus.Failed) => "Declined",
        _ => Label(step.Status),
    };

    /// <summary>As <see cref="Label(StepView)"/>, for a step of a task that may have stalled: the step under way has then stalled with it.</summary>
    public static string Label(StepView step, bool stalled) => stalled && step.Status == StepStatus.Running ? "Stalled" : Label(step);

    public static string Css(StepStatus status, bool stalled) => stalled && status == StepStatus.Running ? "awaiting" : Css(status);

    public static string Label(AttemptView attempt, bool stalled) => stalled && Unended(attempt) ? "Stalled" : Label(attempt);

    public static string Css(AttemptView attempt, bool stalled) => stalled && Unended(attempt) ? "awaiting" : Css(attempt);

    /// <summary>
    /// As <see cref="Label(StepView, bool)"/>, for a task a pause may hold: what would read stalled or at a limit reads paused.
    /// A step that only waits in the queue for resources reads waiting, without the cause where a line beside it gives it.
    /// </summary>
    public static string Label(StepView step, bool stalled, bool held, bool causeShown = false) =>
        held && Rests(step, stalled) ? "Paused" : Queued(step, stalled) ? QueuedWords(causeShown) : Label(step, stalled);

    public static string Css(StepView step, bool stalled, bool held) =>
        held && Rests(step, stalled) ? "paused" : Queued(step, stalled) ? Css(NodeState.Quiet) : Css(step.Status, stalled);

    /// <summary>Whether the step reads as waiting for resources: a stalled one reads stalled.</summary>
    public static bool Queued(StepView step, bool stalled) => !stalled && WorldView.AwaitsResources(step);

    /// <summary>What a queued step reads: the cause is left out where a line beside it gives it.</summary>
    public static string QueuedWords(bool causeShown)
    {
        var words = causeShown ? WorldSession.StateName(NodeState.Quiet) : WorldSession.Quiet(WaitCause.Resources);
        return char.ToUpperInvariant(words[0]) + words[1..];
    }

    public static string Label(AttemptView attempt, bool stalled, bool held) => held && stalled && Unended(attempt) ? "Paused" : Label(attempt, stalled);

    public static string Css(AttemptView attempt, bool stalled, bool held) => held && stalled && Unended(attempt) ? "paused" : Css(attempt, stalled);

    private static bool Rests(StepView step, bool stalled) => step.Status == StepStatus.AtLimit || (stalled && step.Status == StepStatus.Running);

    private static bool Unended(AttemptView attempt) => attempt is { Asked: false, Succeeded: null, Interrupted: false, Held: false };

    public static string Label(ChangeKind kind) => kind.ToString();

    public static string Css(ChangeKind kind) => kind.ToString().ToLowerInvariant();

    public static string Sign(ChangeKind kind) => kind switch
    {
        ChangeKind.Added => "+",
        ChangeKind.Deleted => "−",
        ChangeKind.Renamed => "→",
        ChangeKind.Copied => "⧉",
        _ => "~",
    };

    public static string Label(StepKind kind) => kind switch { StepKind.HumanGate => "Gate", StepKind.Verify => "Review", _ => kind.ToString() };

    public static string Label(AttemptView attempt) => attempt switch
    {
        { Interrupted: true } => "Interrupted",
        { Held: true } => "Paused",
        { Succeeded: true } => "Passed",
        { Succeeded: false } => "Failed",
        _ => "Running",
    };

    public static string Css(AttemptView attempt) => attempt switch
    {
        { Interrupted: true } => "waiting",
        { Held: true } => "paused",
        { Succeeded: true } => "passed",
        { Succeeded: false } => "failed",
        _ => "running",
    };

    /// <summary>A share of a whole as a CSS width, never over 100%.</summary>
    public static string Percent(long part, long whole) =>
        whole <= 0 ? "0%" : string.Create(CultureInfo.InvariantCulture, $"{Math.Min(100d, 100d * part / whole):0.#}%");
}
