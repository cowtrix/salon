using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>The person adds to an approved plan's budget.</summary>
public static class PlanBudgets
{
    /// <summary>
    /// Records the tokens as added, and gives the plan as it then stands. Throws <see cref="SalonSetupException"/>
    /// when the plan is not approved or was declined, or the tokens are not more than none.
    /// </summary>
    public static PlanState Raise(IRepository repository, Address plan, long tokens, TimeProvider time)
    {
        if (tokens <= 0)
        {
            throw new SalonSetupException(SetupError.NothingToActOn, $"A plan's budget is added to in weighted tokens, more than none, not {tokens}.");
        }

        var log = new PlanLog(repository.MainRootFolder, plan);
        log.Append(time, state =>
        {
            if (!state.Approved)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Plan {plan} is not approved, and only an approved plan has a budget.");
            }

            if (state.Declined is not null)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Plan {plan} was declined, and spends nothing more.");
            }

            if (tokens > long.MaxValue - state.Budget)
            {
                throw new SalonSetupException(SetupError.NothingToActOn, $"Plan {plan} has a budget of {state.Budget} weighted tokens, and that many more cannot be added to it.");
            }

            return new PlanBudgetRaised { Tokens = tokens, By = repository.UserName() };
        });
        return log.State();
    }

    /// <summary>The plan's tasks that wait because its budget was used up, by id.</summary>
    public static IReadOnlyList<string> Stopped(IRepository repository, PlanState state, ISourceControl? sourceControl = null)
    {
        var archive = new TaskArchive(repository.MainRootFolder, sourceControl);
        var stopped = new List<string>();
        foreach (var task in state.Tasks.Where(task => !task.Dropped && task.Merged is null))
        {
            try
            {
                if (TaskState.Fold(archive.Events(task.TaskId).ReadFrom(0).Events) is { PlanStop: true, Finished: false, GivenUp: false })
                {
                    stopped.Add(task.TaskId);
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
            {
            }
        }

        return stopped;
    }
}
