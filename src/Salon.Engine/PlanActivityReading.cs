using System.Collections.Concurrent;
using System.Text.Json;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>Reads what holds a plan that its log does not say, and gives its view with <see cref="PlanActivity"/> told.</summary>
public sealed class PlanActivityReading(ISourceControl sourceControl, PlanBranchesFactory branches, OutsideMet outside, ForkHoldsFactory forks, TimeProvider time)
{
    private readonly ConcurrentDictionary<(string Root, Address Plan), WaitingAnswer> _waiting = new();

    /// <summary>What a waiting change was refused for, as read for one state.</summary>
    /// <param name="Mark">Of all else it was read from, as that was before the reading; null where it may not be given again.</param>
    /// <param name="Named">The files of <c>Does:</c> lines that the reading looked for.</param>
    private sealed record WaitingAnswer(PlanState State, string? Mark, IReadOnlyList<string> Named, IReadOnlyList<string> Refusals);

    /// <param name="state">Without the checks of a run that is gone, as <see cref="RunningChecks.Standing"/> gives it.</param>
    /// <param name="dataFolder">Where the owners' conversations are, under <paramref name="key"/>; with neither, no brief is known to be waited for.</param>
    public PlanView Tell(IRepository repository, PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, string tip, string from, string? dataFolder, string? key)
    {
        if (!view.Runs)
        {
            return view;
        }

        if (view.Change is { } change)
        {
            view = view with { Change = change with { Refusals = Unapprovable(repository, document.Address, state) } };
        }

        return PlanActivity.Told(view, document, state, met, Held(repository, view, document, state, met, tip, from, dataFolder, key), tip);
    }

    // PlanChanges.Unapprovable, read again only once something it reads has moved. A reading that failed, or that
    // could not read a plan, is not kept.
    private IReadOnlyList<string> Unapprovable(IRepository repository, Address plan, PlanState state)
    {
        var at = (repository.MainRootFolder, plan);
        var kept = _waiting.GetValueOrDefault(at);
        var named = kept?.Named ?? [];
        // Taken before the reading: what moves under it is found the next time.
        var mark = Mark(repository, named);
        if (kept is not null && mark is not null && kept.Mark == mark && ReferenceEquals(kept.State, state))
        {
            return kept.Refusals;
        }

        var read = PlanChanges.ReadWaiting(repository, plan, state);
        if (read is not { Unread: false })
        {
            _waiting.TryRemove(at, out _);
            return read?.Refusals ?? [];
        }

        // A file first named by this reading was not marked before it, so it is read once more before it is kept.
        _waiting[at] = new(state, read.Named.SequenceEqual(named) ? mark : null, read.Named, read.Refusals);
        return read.Refusals;
    }

    // Of all the reading takes that the state does not say: what a commit id stands for, the plans' documents and
    // salon.json, every plan's log and branch tip, the catalogue and its mark, and the named files. Null where that
    // cannot be told.
    private static string? Mark(IRepository repository, IReadOnlyList<string> named)
    {
        try
        {
            if (DraftedPlans.SharedFolderOf(repository) is not { } shared)
            {
                return null;
            }

            var root = repository.MainRootFolder;
            var tips = repository.BranchTips();
            var runs = Path.Combine(root, PlanRuns.Folder);
            var plans = (Directory.Exists(runs) ? Directory.GetDirectories(runs) : [])
                .Select(folder => Addresses.Parse(Path.GetFileName(folder)))
                .OfType<Address>()
                .Where(address => address.Kind == Addresses.Plan)
                .OrderBy(address => address.ToString(), StringComparer.Ordinal);
            return string.Join('\n', [
                repository.AncestryRecords(),
                PlanFiles.Stamp(root),
                .. plans.Select(plan => new PlanLog(root, plan).Stamp() is { } log
                    ? $"{plan} {log.Length}:{log.Written.Ticks} {tips.GetValueOrDefault(plan.Branch)}"
                    : $"{plan}"),
                FileMark(Path.Combine(root, Catalogue.RelativePath)),
                FileMark(Path.Combine(shared, Catalogue.MarkFile)),
                .. named.Select(path => $"{path} {FileMark(Path.Combine(root, path))}"),
            ]);
        }
        catch (Exception e) when (e is SourceControlException or IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static string FileMark(string path)
    {
        var file = new FileInfo(path);
        return file.Exists ? $"{file.Length}:{file.LastWriteTimeUtc.Ticks}" : "";
    }

    // Why sharedSubmodules keeps the merge of the two from being made; the merge is asked only while it does not resolve.
    private static string? Refusal(IRepository repository, string tip, string from)
    {
        if (repository.GivenLibraries()?.Unresolved is null)
        {
            return null;
        }

        try
        {
            repository.Conflicts(tip, from);
            return null;
        }
        catch (UnresolvedLibrariesException e)
        {
            return e.Message;
        }
    }

    // What cannot be read holds nothing: the page then says less, never something untrue.
    private PlanHeldBy Held(IRepository repository, PlanView view, PlanDocument document, PlanState state, Func<After, bool> met, string tip, string from, string? dataFolder, string? key)
    {
        var held = new PlanHeldBy { SpentOut = view.Spent is { Out: true } };
        var onBranch = HumanSteps.Ticked(document, state);
        var ready = PlanSchedule.Ready(state, onBranch, met);
        try
        {
            var plan = Addresses.Parse(state.Plan!).GetValueOrDefault();
            if (dataFolder is not null && key is not null && Addresses.Parse(state.Plan!) is not null)
            {
                var look = forks.For(dataFolder, key, repository.MainRootFolder).Look(stalls: true);
                held = held with
                {
                    Forked = view.Steps.SelectMany(step => step.Parts.Prepend(step))
                        .Where(step => step.State != PlanStepState.Done)
                        .Select(step => (step.Letter, Holds: look.On(new StepAddress(plan, step.Letter).ToString())))
                        .Where(step => step.Holds.Count > 0)
                        .ToDictionary(step => step.Letter, step => ForkHoldWords.Waits(key, step.Holds)),
                    Landing = view.Landing is { Waits: true, Approved: false } && state is { Landing: { } landing, Into: not null, Document: not null }
                        ? ForkHoldWords.Waits(key, PlanLandings.Holding(repository, plan, state, landing, look) ?? [])
                        : [],
                };
            }

            var conversation = dataFolder is not null && key is not null && Addresses.Parse(state.Plan!) is not null
                ? ConversationHost.Read(OwnerRoom.Folder(dataFolder, key, plan))
                : null;
            if (conversation?.Limited is { } limit && conversation.HeldAtLimit(time.GetUtcNow()))
            {
                // A reset not after the stop is not when the hold ends, so the page is told of none.
                held = held with { OwnerLimit = new OwnerLimit(limit.Until > limit.At ? limit.Until : null) };
            }

            // A reached gate has nothing ready, and a checkout still keeps its branch from taking the repository's in.
            if (ready.Count == 0 && PlanSchedule.Reached(state, onBranch, met) is null)
            {
                return held;
            }

            var root = repository.MainRootFolder;
            // Without the configuration no place can be counted, and no step starts as it is; the rest is still told.
            SalonConfig? config = null;
            try
            {
                config = ConfigLoader.Load(root);
            }
            catch (SalonSetupException)
            {
            }

            if (config is { RunningOrDefault: var most } && new RunningTasks(root, sourceControl).Others("") is var others
                && others.Running + others.Waiting.Count >= most)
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
            var checkedOut = repository.CheckedOutBranch() == state.Branch;
            var unshared = Refusal(repository, tip, from);
            if ((checkedOut || unshared is not null) && !branches.For(PlanLandings.Open(root, sourceControl), resources: null, dataFolder: null).HoldsAllOf(tip, from)
                && !(config is not null && PlanSchedule.StartsAsItIs(state, onBranch, ready, after => outside.Holds(repository, tip, after, ref unmet), config.TakeInInterval, time.GetUtcNow())))
            {
                held = held with { CheckedOut = checkedOut, Unshared = unshared };
            }
        }
        catch (Exception e) when (e is SalonSetupException or SourceControlException or JsonException or IOException or UnauthorizedAccessException)
        {
        }

        return held;
    }
}
