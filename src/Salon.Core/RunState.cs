using System.Collections.Immutable;

namespace Salon.Core;

public enum StepPhase
{
    NotStarted,
    Ready,
    InProgress,
    Succeeded,
    Failed,
}

/// <summary>The state of a run, rebuilt by folding its events in order.</summary>
public sealed record RunState
{
    public static RunState Initial { get; } = new();

    public string? RunId { get; init; }
    public string? WorkflowId { get; init; }
    public string? RunBranch { get; init; }
    public string? BaseCommit { get; init; }
    public string Task { get; init; } = "";
    public long Budget { get; init; }
    public ImmutableDictionary<string, string> Models { get; init; } = ImmutableDictionary<string, string>.Empty;

    public string? CurrentStep { get; init; }
    public StepPhase Phase { get; init; }
    public int CurrentAttempt { get; init; }
    public string? CurrentBaseCommit { get; init; }

    /// <summary>The run branch head as far as the log knows.</summary>
    public string? Head { get; init; }

    /// <summary>Per step, the number of the last attempt that finished.</summary>
    public ImmutableDictionary<string, int> FinishedAttempts { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>Per loop, keyed by its From step. Never reset within a run.</summary>
    public ImmutableDictionary<string, int> LoopCounts { get; init; } = ImmutableDictionary<string, int>.Empty;

    /// <summary>Per step, the result text of its last finished attempt.</summary>
    public ImmutableDictionary<string, string> Results { get; init; } = ImmutableDictionary<string, string>.Empty;

    /// <summary>Per check name, its latest result.</summary>
    public ImmutableDictionary<string, CheckResult> Checks { get; init; } = ImmutableDictionary<string, CheckResult>.Empty;

    /// <summary>The step whose failure caused the latest loop back.</summary>
    public string? SentBackBy { get; init; }

    public long TokensUsed { get; init; }
    public RunOutcome Outcome { get; init; } = RunOutcome.Running;
    public bool Finished { get; init; }
    public bool SummaryRecorded { get; init; }
    public bool OutcomeRecorded { get; init; }
    public long LastSeq { get; init; }

    public static RunState Fold(IEnumerable<RunEvent> events) => events.Aggregate(Initial, (s, e) => s.Apply(e));

    public RunState Apply(RunEvent e)
    {
        var next = e switch
        {
            RunStarted x => this with
            {
                RunId = x.RunId,
                WorkflowId = x.WorkflowId,
                RunBranch = x.RunBranch,
                BaseCommit = x.BaseCommit,
                Task = x.Task,
                Budget = x.Budget,
                Models = x.Models.ToImmutableDictionary(),
                Head = x.BaseCommit,
            },
            StepStarted x => this with
            {
                CurrentStep = x.StepId,
                Phase = StepPhase.InProgress,
                CurrentAttempt = x.Attempt,
                CurrentBaseCommit = x.BaseCommit,
                Head = x.BaseCommit,
            },
            UsageReported x => this with { TokensUsed = TokensUsed + x.InputTokens + x.OutputTokens },
            StepFinished x => this with
            {
                CurrentStep = x.StepId,
                Phase = x.Succeeded ? StepPhase.Succeeded : StepPhase.Failed,
                CurrentBaseCommit = null,
                Head = x.Commit ?? Head,
                FinishedAttempts = FinishedAttempts.SetItem(x.StepId, x.Attempt),
                Results = Results.SetItem(x.StepId, x.Result),
            },
            LoopIteration x => this with
            {
                CurrentStep = x.BackTo,
                Phase = StepPhase.Ready,
                LoopCounts = LoopCounts.SetItem(x.From, x.Count),
                SentBackBy = x.From,
            },
            CheckResult x => this with { Checks = Checks.SetItem(x.Name, x) },
            Escalated => this with { Outcome = RunOutcome.Escalated },
            BudgetExceeded => this with { Outcome = RunOutcome.BudgetExceeded },
            GateOpened x => this with
            {
                CurrentStep = x.StepId,
                Phase = StepPhase.InProgress,
                Outcome = RunOutcome.AwaitingGate,
            },
            GateDecided x => x.Approved
                ? this with { CurrentStep = x.StepId, Phase = StepPhase.Succeeded, Outcome = RunOutcome.Running }
                : this with { CurrentStep = x.StepId, Phase = StepPhase.Failed, Outcome = RunOutcome.Rejected },
            RunFinished x => this with { Outcome = x.Outcome, Finished = true },
            SummaryRecorded x => this with { SummaryRecorded = true, Head = x.Commit ?? Head },
            OutcomeRecorded x => this with { OutcomeRecorded = true, Head = x.Commit ?? Head },
            _ => this,
        };

        return next with { LastSeq = e.Seq };
    }
}
