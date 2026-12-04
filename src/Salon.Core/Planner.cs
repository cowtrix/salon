namespace Salon.Core;

public abstract record DriverAction;

/// <param name="RewindTo">Set when re-running an interrupted attempt: the task branch goes back to this commit first.</param>
public sealed record RunStep(Step Step, int Attempt, string? RewindTo) : DriverAction;

public sealed record OpenGate(Step Step) : DriverAction;

public sealed record LoopBack(Loop Loop, int Count) : DriverAction;

public sealed record Escalate(string StepId, string Reason) : DriverAction;

public sealed record StopForBudget(long Used, long Budget) : DriverAction;

public sealed record Finish(TaskOutcome Outcome) : DriverAction;

public sealed record WaitForGate(string StepId) : DriverAction;

/// <summary>The task escalated or stopped for budget, and goes no further until the human acts.</summary>
public sealed record WaitForHuman : DriverAction;

/// <summary>A step ended asking, and goes no further until the person has answered what it waits on.</summary>
public sealed record WaitForAnswers(string StepId) : DriverAction;

public sealed record Done : DriverAction;

/// <summary>Decides what the driver does next. A pure function of the state and the workflow.</summary>
public static class Planner
{
    public static DriverAction Next(TaskState state, Workflow workflow)
    {
        if (state.Finished)
        {
            return new Done();
        }

        switch (state.Outcome)
        {
            case TaskOutcome.AwaitingGate:
                return new WaitForGate(state.CurrentStep!);
            case TaskOutcome.Escalated or TaskOutcome.BudgetExceeded when !state.GivenUp:
                return new WaitForHuman();
            case TaskOutcome.Escalated or TaskOutcome.BudgetExceeded or TaskOutcome.Rejected or TaskOutcome.Approved:
                return new Finish(state.Outcome);
        }

        switch (state.Phase)
        {
            case StepPhase.NotStarted:
                return workflow.Steps.Count == 0 ? new Finish(TaskOutcome.Approved) : Start(workflow.Steps[0], state);

            case StepPhase.Ready:
                return Start(workflow.FindStep(state.CurrentStep!)!, state);

            case StepPhase.InProgress:
                var interrupted = workflow.FindStep(state.CurrentStep!)!;
                return OverBudget(interrupted, state)
                    ? new StopForBudget(state.TokensUsed, state.Budget)
                    : new RunStep(interrupted, state.CurrentAttempt, state.CurrentBaseCommit);

            case StepPhase.Succeeded:
                var index = workflow.IndexOf(state.CurrentStep!) + 1;
                return index < workflow.Steps.Count ? Start(workflow.Steps[index], state) : new Finish(TaskOutcome.Approved);

            case StepPhase.Asking:
                return state.Unanswered.Count > 0
                    ? new WaitForAnswers(state.CurrentStep!)
                    : Start(workflow.FindStep(state.CurrentStep!)!, state);

            default:
                if (state.Blocked)
                {
                    return new Escalate(state.CurrentStep!, $"Cannot be done as asked: {state.Results.GetValueOrDefault(state.CurrentStep!, "")}");
                }

                // The result says of the fault; no loop count is used.
                if (state.Faulted)
                {
                    return new Escalate(state.CurrentStep!, state.Results.GetValueOrDefault(state.CurrentStep!, ""));
                }

                if (state.TimeOuts.GetValueOrDefault(state.CurrentStep!) is var stopped and > 0)
                {
                    return stopped == 1
                        ? Start(workflow.FindStep(state.CurrentStep!)!, state)
                        : new Escalate(state.CurrentStep!, $"Stopped at its time {stopped} times in a row");
                }

                var loop = workflow.Loops.FirstOrDefault(l => l.From == state.CurrentStep);
                var used = loop is null ? 0 : state.LoopCounts.GetValueOrDefault(loop.From);
                if (loop is not null && used < loop.Limit)
                {
                    return new LoopBack(loop, used + 1);
                }

                return new Escalate(state.CurrentStep!, loop is null
                    ? "No loop to retry"
                    : $"Loop limit of {loop.Limit} used up");
        }
    }

    private static bool OverBudget(Step step, TaskState state) =>
        step.RunsOnProvider && state.Budget > 0 && state.TokensUsed >= state.Budget;

    private static DriverAction Start(Step step, TaskState state)
    {
        if (step.Kind == StepKind.HumanGate)
        {
            return new OpenGate(step);
        }

        if (OverBudget(step, state))
        {
            return new StopForBudget(state.TokensUsed, state.Budget);
        }

        return new RunStep(step, state.FinishedAttempts.GetValueOrDefault(step.Id) + 1, RewindTo: null);
    }
}
