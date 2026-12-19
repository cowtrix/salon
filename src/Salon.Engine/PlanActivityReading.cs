using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Reads what holds a plan that its log does not say, and gives its view with <see cref="PlanActivity"/> told.</summary>
<<<<<<< deba5701154c136713968c6f3c7d3b747238083c
public sealed class PlanActivityReading(ISourceControl sourceControl, PlanBranchesFactory branches, OutsideMet outside, TimeProvider time)
=======
public sealed class PlanActivityReading(ISourceControl sourceControl, PlanBranchesFactory branches, TimeProvider time)
>>>>>>> fa339ecc92be3e1b17dd2a6948d6f8653bbe31f4
{
    /// <param name="state">Without the checks of a run that is gone, as <see cref="RunningChecks.Standing"/> gives it.</param>
    /// <param name="dataFolder">Where the owners' conversations are, under <paramref name="key"/>; with neither, no brief is known to be waited for.</param>
    public PlanView Tell(IRepository repository, PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, string tip, string from, string? dataFolder, string? key) =>
        view.Runs ? PlanActivity.Told(view, document, state, met, Held(repository, view, document, state, met, tip, from, dataFolder, key), tip) : view;

    // What cannot be read holds nothing: the page then says less, never something untrue.
    private PlanHeldBy Held(IRepository repository, PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, string tip, string from, string? dataFolder, string? key)
    {
        var held = new PlanHeldBy { SpentOut = view.Spent is { Out: true } };
        var onBranch = HumanSteps.Ticked(document, state);
        var ready = PlanSchedule.Ready(state with { Owed = null }, onBranch, met);
        try
        {
            var plan = Addresses.Parse(state.Plan!).GetValueOrDefault();
            var conversation = dataFolder is not null && key is not null && Addresses.Parse(state.Plan!) is not null
                ? ConversationHost.Read(OwnerRoom.Folder(dataFolder, key, plan))
                : null;
            if (conversation?.Limited is { } limit && conversation.HeldAtLimit(time.GetUtcNow()))
            {
                held = held with { OwnerLimit = new OwnerLimit(limit.Until) };
            }

            // A reached gate has nothing ready, and a checkout still keeps its branch from taking the repository's in.
            if (ready.Count == 0 && PlanSchedule.Reached(state, onBranch, met) is null)
            {
                return held;
            }

            var root = repository.MainRootFolder;
            var others = new RunningTasks(root, sourceControl).Others("");
            var config = ConfigLoader.Load(root);
            var most = config.RunningOrDefault;
            if (others.Running + others.Waiting.Count >= most)
            {
                held = held with { Full = most };
            }

            if (conversation is not null)
            {
                held = held with
                {
                    Unbriefed = ready.Select(step => (step.Letter, Step: new StepAddress(plan, step.Letter).ToString()))
                        .Where(step => conversation.Told.ContainsKey(Owner.ReadyKey(step.Step)) && !conversation.Briefs.ContainsKey(step.Step) && Owner.Waits(conversation, Owner.ReadyKey(step.Step)))
                        .Select(step => step.Letter)
                        .ToHashSet(),
                };
            }

            // A step that starts on the branch as it is waits on no taking in.
            var unmet = false;
            if (repository.CheckedOutBranch() == state.Branch && !branches.For(PlanLandings.Open(root, sourceControl), resources: null, dataFolder: null).HoldsAllOf(tip, from)
                && !PlanSchedule.StartsAsItIs(state with { Owed = null }, onBranch, ready, after => outside.Holds(repository, tip, after, ref unmet), config.TakeInInterval, time.GetUtcNow()))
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
