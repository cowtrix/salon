using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Reads what holds a plan that its log does not say, and gives its view with <see cref="PlanActivity"/> told.</summary>
public static class PlanActivityReading
{
    /// <param name="state">Without the checks of a run that is gone, as <see cref="RunningChecks.Standing"/> gives it.</param>
    /// <param name="dataFolder">Where the owners' conversations are, under <paramref name="key"/>; with neither, no brief is known to be waited for.</param>
    public static PlanView Tell(IRepository repository, ISourceControl sourceControl, PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, string tip, string from, string? dataFolder = null, string? key = null) =>
        view.Runs ? PlanActivity.Told(view, document, state, met, Held(repository, sourceControl, view, document, state, met, tip, from, dataFolder, key), tip) : view;

    // What cannot be read holds nothing: the page then says less, never something untrue.
    private static PlanHeldBy Held(IRepository repository, ISourceControl sourceControl, PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, string tip, string from, string? dataFolder, string? key)
    {
        var held = new PlanHeldBy { SpentOut = view.Spent is { Out: true } };
        var onBranch = HumanSteps.Ticked(document, state);
        var ready = PlanSchedule.Ready(state with { Owed = null }, onBranch, met);
        // A reached gate has nothing ready, and a checkout still keeps its branch from taking the repository's in.
        if (ready.Count == 0 && PlanSchedule.Reached(state, onBranch, met) is null)
        {
            return held;
        }

        try
        {
            var root = repository.MainRootFolder;
            var others = new RunningTasks(root, sourceControl).Others("");
            var most = ConfigLoader.Load(root).RunningOrDefault;
            if (others.Running + others.Waiting.Count >= most)
            {
                held = held with { Full = most };
            }

            if (dataFolder is not null && key is not null && Addresses.Parse(state.Plan!) is { } plan)
            {
                var conversation = ConversationHost.Read(OwnerRoom.Folder(dataFolder, key, plan));
                held = held with
                {
                    Unbriefed = ready.Select(step => (step.Letter, Step: new StepAddress(plan, step.Letter).ToString()))
                        .Where(step => conversation.Told.ContainsKey(Owner.ReadyKey(step.Step)) && !conversation.Briefs.ContainsKey(step.Step) && Owner.Waits(conversation, Owner.ReadyKey(step.Step)))
                        .Select(step => step.Letter)
                        .ToHashSet(),
                };
            }

            if (repository.CheckedOutBranch() == state.Branch && !new PlanBranches(PlanLandings.Open(root, sourceControl), sourceControl).HoldsAllOf(tip, from))
            {
                held = held with { CheckedOut = true };
            }
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or JsonException or IOException or UnauthorizedAccessException)
        {
        }

        return held;
    }
}
