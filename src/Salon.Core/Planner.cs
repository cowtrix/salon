namespace Salon.Core;

public abstract record DriverAction;

/// <param name="RewindTo">Set when re-running an interrupted attempt: the task branch goes back to this commit first.</param>
public sealed record RunStep(Step Step, int Attempt, string? RewindTo) : DriverAction;

public sealed record OpenGate(Step Step) : DriverAction;

public sealed record LoopBack(Loop Loop, int Count) : DriverAction;

public sealed record Escalate(string StepId, string Reason) : DriverAction;

public sealed record StopForBudget(long Used, long Budget) : DriverAction
{
    /// <summary>It is the bound of the task's step that was reached.</summary>
    public bool Step { get; init; }
}

public sealed record Finish(TaskOutcome Outcome) : DriverAction;

public sealed record WaitForGate(string StepId) : DriverAction;

/// <summary>The task escalated, stopped for budget or at the provider's limit, or is paused, and goes no further until it is moved from outside.</summary>
public sealed record WaitForHuman : DriverAction;

/// <summary>A step ended asking, and goes no further until the person has answered what it waits on.</summary>
public sealed record WaitForAnswers(string StepId) : DriverAction;

public sealed record Done : DriverAction;

/// <summary>Decides what the driver does next. A pure function of the state and the workflow.</summary>
public static class Planner
{
    /// <summary>How the reason of an escalation for a used-up loop begins: <see cref="AttemptMeasure"/> knows one by it.</summary>
    internal const string LoopLimitReason = "Loop limit of ";

    /// <param name="weights">What the task's use is weighed with to hold it to its budget. When null, as where they cannot be read, no task is stopped for its budget.</param>
    public static DriverAction Next(TaskState state, Workflow workflow, SalonConfig? weights = null)
    {
        if (state.Finished)
        {
            return new Done();
        }

        switch (state.Outcome)
        {
            case TaskOutcome.AwaitingGate:
                return new WaitForGate(state.CurrentStep!);
            case TaskOutcome.Escalated or TaskOutcome.BudgetExceeded or TaskOutcome.ProviderLimit or TaskOutcome.Paused when !state.GivenUp:
                return new WaitForHuman();
            case TaskOutcome.Escalated or TaskOutcome.BudgetExceeded or TaskOutcome.ProviderLimit or TaskOutcome.Rejected or TaskOutcome.Approved:
                return new Finish(state.Outcome);
        }

        // A raise recorded as the task was declined comes ahead of the GivenUp in the log, and sets the task running.
        if (state.GivenUp)
        {
            return new Finish(TaskOutcome.Escalated);
        }

        switch (state.Phase)
        {
            case StepPhase.NotStarted:
                return workflow.Steps.Count == 0 ? new Finish(TaskOutcome.Approved) : Start(workflow.Steps[0], state, weights);

            case StepPhase.Ready:
                return Start(workflow.FindStep(state.CurrentStep!)!, state, weights);

            case StepPhase.InProgress:
                var interrupted = workflow.FindStep(state.CurrentStep!)!;
                return OverBudget(interrupted, state, weights) is { } over
                    ? over
                    : new RunStep(interrupted, state.CurrentAttempt, state.CurrentBaseCommit);

            case StepPhase.Succeeded:
                var index = workflow.IndexOf(state.CurrentStep!) + 1;
                // The last gate, once approved, is not asked again for what was merged in to resolve a conflict.
                var approved = index == workflow.Steps.Count - 1 && workflow.Steps[index].Id == state.ApprovedGate;
                return index < workflow.Steps.Count && !approved ? Start(workflow.Steps[index], state, weights) : new Finish(TaskOutcome.Approved);

            case StepPhase.Asking:
                return state.Unanswered.Count > 0
                    ? new WaitForAnswers(state.CurrentStep!)
                    : Start(workflow.FindStep(state.CurrentStep!)!, state, weights);

            default:
                if (state.Blocked)
                {
                    return new Escalate(state.CurrentStep!, $"Cannot be done as asked: {state.Results.GetValueOrDefault(state.CurrentStep!, "")}");
                }

                // The result says of the fault, or of the base's failures; no loop count is used.
                if (state.Faulted || state.BaseFailed)
                {
                    return new Escalate(state.CurrentStep!, state.Results.GetValueOrDefault(state.CurrentStep!, ""));
                }

                if (state.TimeOuts.GetValueOrDefault(state.CurrentStep!) is var stopped and > 0)
                {
                    return stopped == 1
                        ? Start(workflow.FindStep(state.CurrentStep!)!, state, weights)
                        : new Escalate(state.CurrentStep!, $"Stopped at its time {stopped} times in a row");
                }

                var loop = workflow.Loops.FirstOrDefault(l => l.From == state.CurrentStep);
                var used = loop is null ? 0 : state.LoopCounts.GetValueOrDefault(loop.From);
                if (loop is not null && used < loop.Limit)
                {
                    return new LoopBack(loop, used + 1);
                }

                return new Escalate(state.CurrentStep!, loop is null
                    ? "The workflow does not send the work back by itself"
                    : $"{LoopLimitReason}{loop.Limit} used up");
        }
    }

    /// <summary>The stop a step is held by because the task has used its budget; null when it may run.</summary>
    private static StopForBudget? OverBudget(Step step, TaskState state, SalonConfig? weights)
    {
        if (weights is null || !step.RunsOnProvider)
        {
            return null;
        }

        var used = state.WeightedTokens(weights);

        // Where both bounds are reached the stop is the step's, which the person alone extends.
        if (state.StepBound is { } bound && used >= bound)
        {
            return new StopForBudget(used, bound) { Step = true };
        }

        return state.Budget > 0 && used >= state.Budget ? new StopForBudget(used, state.Budget) : null;
    }

    private static DriverAction Start(Step step, TaskState state, SalonConfig? weights)
    {
        if (step.Kind == StepKind.HumanGate)
        {
            return new OpenGate(step);
        }

        if (OverBudget(step, state, weights) is { } over)
        {
            return over;
        }

        return new RunStep(step, state.FinishedAttempts.GetValueOrDefault(step.Id) + 1, RewindTo: null);
    }
}
