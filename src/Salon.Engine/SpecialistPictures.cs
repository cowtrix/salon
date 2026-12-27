using System.Collections.Concurrent;
using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// What this machine shows of each Specialist of a repository: how it stands, its goal, plans, local notes,
/// what waits for its turn, its spending and what it passed up. It reads the committed definitions, the activations,
/// the Specialist's own conversation and notes, and the repository's logs, and writes nothing.
/// </summary>
public sealed class SpecialistPictures(ReadingRepositoryFactory readers, TimeProvider time, SpendingLimitFactory spending)
{
    /// <summary>
    /// The definitions last loaded from each repository's folder, the head commit they are of, and git's records of what
    /// that commit is, which <c>git replace</c> changes while its id stands.
    /// </summary>
    private readonly ConcurrentDictionary<string, (string Head, string Records, SpecialistSet Set)> _loaded = new(StringComparer.Ordinal);

    /// <summary>Every Specialist committed to the repository or activated on this machine, by name. One that cannot be read is left out.</summary>
    public IReadOnlyList<SpecialistPicture> Read(string dataFolder, string repositoryKey, string repositoryRoot)
    {
        var reader = readers.Reader();
        var repository = SourceRepositories.OpenOrThrow(reader, repositoryRoot);
        var activations = new SpecialistActivations(dataFolder)
        {
            // Forgotten under the lock: what was asked before it may be older than what another has since judged.
            Committed = held =>
            {
                reader.Forget();
                return Loaded(repositoryRoot, held);
            },
        };
        var standings = activations.Look(repository);
        if (standings.Count == 0)
        {
            return [];
        }

        SalonConfig? config;
        try
        {
            config = ConfigLoader.Load(repository.MainRootFolder);
        }
        catch (SalonSetupException)
        {
            config = null;
        }

        var limit = spending.Listed(dataFolder, repositoryKey, repositoryRoot);
        // The same for every Specialist, so counted once, and only where one needs it. A failure is kept too.
        var total = new Lazy<LimitState?>(() => config is null ? null : limit.Read(config));
        var plans = HeldPlans(repository);
        return [.. standings.Select(standing => Picture(dataFolder, repositoryKey, repository, activations, standing, config, limit, total, plans))];
    }

    private SpecialistSet Loaded(string repositoryRoot, IRepository repository)
    {
        var head = repository.Head();
        // Read before the definitions: records newer than what was loaded would keep it for good.
        var records = repository.AncestryRecords();
        if (_loaded.TryGetValue(repositoryRoot, out var kept) && (kept.Head, kept.Records) == (head, records))
        {
            return kept.Set;
        }

        var set = SpecialistLoader.Load(repository);
        _loaded[repositoryRoot] = (head, records, set);
        return set;
    }

    private SpecialistPicture Picture(
        string dataFolder, string repositoryKey, IRepository repository, SpecialistActivations activations, SpecialistStanding standing,
        SalonConfig? config, SpendingLimit limit, Lazy<LimitState?> total, IReadOnlyList<(string Name, string Text)> plans)
    {
        var name = standing.Name;
        var phase = standing.Archived ? SpecialistPhase.Archived
            : standing.Active ? (standing.Effective is null ? SpecialistPhase.NotHolding : standing.Paused ? SpecialistPhase.Paused : SpecialistPhase.Active)
            : standing.Problems.Count > 0 ? SpecialistPhase.NotHolding
            : SpecialistPhase.Inactive;
        var why = phase switch
        {
            SpecialistPhase.Archived => "Archived on this machine. It takes no turn and dispatches nothing.",
            SpecialistPhase.Inactive => "Not activated on this machine. It takes no turn, dispatches nothing and spends nothing.",
            SpecialistPhase.Paused => "Paused. It takes no new turn and dispatches nothing. Its tasks stop at their next safe point.",
            SpecialistPhase.NotHolding => standing.CannotRun()!,
            _ => "",
        };
        var shown = standing.Effective ?? standing.Retired ?? standing.Difference?.To;
        var picture = new SpecialistPicture(name, phase)
        {
            Why = why,
            Goal = shown?.Definition.Goal ?? "",
            Progress = shown?.Definition.Progress ?? "",
            Plans = [.. plans.Where(p => SpecialistAgent.Holds(p.Text, name)).Select(p => p.Name)],
        };

        var folder = SpecialistRoom.Folder(dataFolder, repositoryKey, name);
        if (Directory.Exists(folder))
        {
            picture = Conversation(picture, folder, name);
        }

        if (phase is SpecialistPhase.Active or SpecialistPhase.Paused)
        {
            picture = picture with
            {
                Reasons = Reasons(repository, activations, name),
                WaitsOn = WaitsOn(repository, activations, name),
                Spend = config is null ? null : Spend(limit, config, standing, total),
            };
        }

        return picture;
    }

    private SpecialistPicture Conversation(SpecialistPicture picture, string folder, string name)
    {
        try
        {
            var state = ConversationHost.Read(folder);
            picture = picture with
            {
                Turning = state.OpenTurn is not null,
                Abandoned = ConversationHost.Abandoned(folder, state),
                Problem = state.OpenTurn is null && state.LastProblem is { } problem ? SpecialistTurnLine.Reason(problem) : null,
                TurnFailed = state.OpenTurn is null && state.LastProblem is not null,
                ProblemAt = state.LastProblem is not null ? state.ProblemAt : 0,
                Held = SpecialistTurnLine.HeldUntil(state, time.GetUtcNow()) is { } held ? $"Held at the provider's usage limit {held}." : null,
                LastTurn = state.Lines.Where(l => l.From == ConversationState.Agent).Select(l => (DateTimeOffset?)l.At).LastOrDefault(),
                Questions = [.. state.PassedAt.OrderBy(p => p.Value.Seq).Select(p => new SpecialistQuestion(
                    p.Key, state.PassedWith.TryGetValue(p.Key, out var note) ? note.Title : "", state.Passed[p.Key], p.Value.At))],
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            picture = picture with { Problem = $"The conversation could not be read: {e.Message}" };
        }

        try
        {
            picture = picture with
            {
                Notes = [.. DeskNotes.OfSpecialist(folder, name, time).Read().Select(n => new SpecialistNote(n.Section, n.Text, n.At))],
            };
        }
        catch (DeskNotesException e)
        {
            picture = picture with { NotesProblem = e.Message };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            picture = picture with { NotesProblem = $"The notes could not be read: {e.Message}" };
        }

        return picture;
    }

    /// <summary>The reasons its listeners heard that wait for a Specialist's turn, read as the page reads them, without taking any.</summary>
    public static IReadOnlyList<string> Heard(IRepository repository, string dataFolder, string name) =>
        Reasons(repository, new SpecialistActivations(dataFolder), name);

    private static IReadOnlyList<string> Reasons(IRepository repository, SpecialistActivations activations, string name)
    {
        var held = activations.Holding(repository, name, (_, record, _) => ((SpecialistActivation?)null, record?.Inbox?.Reasons ?? []));
        return [.. held.Select(reason => string.Join("; ", reason.Matches.Select(m =>
            m.Assignment is { } assignment ? $"{assignment}{(m.Task is { } task ? $" ({task})" : "")}" : $"{m.Rule.Listener.Name}: {string.Join(", ", m.Paths)}")))];
    }

    private static IReadOnlyList<SpecialistTaskLink> WaitsOn(IRepository repository, SpecialistActivations activations, string name)
    {
        var held = activations.Holding(repository, name, (_, record, _) => ((SpecialistActivation?)null, record?.Inbox?.Waits ?? []));
        return [.. SpecialistEvents.OpenWaits(repository, held).Select(w => new SpecialistTaskLink(w.Id, w.Address))];
    }

    private static SpecialistSpend? Spend(SpendingLimit limit, SalonConfig config, SpecialistStanding standing, Lazy<LimitState?> total)
    {
        try
        {
            var cap = limit.Cap(config, standing);
            var repository = total.Value;
            return new((long)Math.Round(cap.Spent), cap.Cap, repository is null ? null : (long)Math.Round(repository.Spent), repository is null ? null : repository.Limit + repository.Allowed);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or SalonSetupException)
        {
            return null;
        }
    }

    /// <summary>The unfinished plans of the repository's head, each with its text.</summary>
    private static List<(string Name, string Text)> HeldPlans(IRepository repository)
    {
        var head = repository.Head();
        return [.. repository.ListFilesAt(head, Plans.Folder)
            .Where(path => path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) && !PlanFiles.IsFinished(path) && !PlanFiles.IsDeclined(path))
            .Order(StringComparer.Ordinal)
            .Select(path => (Path.GetFileNameWithoutExtension(path), repository.ReadFileAt(head, path)?.TrimStart('﻿') ?? ""))];
    }
}
