using Salon.Core;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>
/// What this machine shows of each Specialist of a repository: how it stands, its goal, plans, icon, local notes,
/// what waits for its turn, its spending, its last sample and what it passed up. It reads the committed definitions,
/// the activations, the Specialist's own conversation, notes and icon, and the repository's logs, and writes nothing.
/// </summary>
public sealed class SpecialistPictures(ReadingRepositoryFactory readers, TimeProvider time, SpendingLimitFactory spending, SpecialistObservations observations)
{
    private readonly System.Collections.Concurrent.ConcurrentDictionary<(string DataFolder, string Key, string Root), SpendingLimit> _limits = new();

    private sealed record KeptConversation(long Length, DateTime Written, ConversationState State, long? Batch, IReadOnlyList<Spent> Spent);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, KeptConversation> _conversations = new();

    /// <summary>Every Specialist committed to the repository or activated on this machine, by name. One that cannot be read is left out.</summary>
    public IReadOnlyList<SpecialistPicture> Read(string dataFolder, string repositoryKey, string repositoryRoot)
    {
        var reader = readers.Reader();
        var repository = SourceRepositories.OpenOrThrow(reader, repositoryRoot);
        var observed = observations.Look(dataFolder, repository, reader.Forget).Specialists;
        if (observed.Count == 0)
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

        var limit = _limits.GetOrAdd((dataFolder, repositoryKey, repositoryRoot), of => spending.ListedRemembering(of.DataFolder, of.Key, of.Root));
        // The same for every Specialist, so counted once, and only where one needs it. A failure is kept too.
        var total = new Lazy<LimitState?>(() => config is null ? null : limit.Read(config));
        var plans = HeldPlans(repository);
        return [.. observed.Select(specialist => Picture(dataFolder, repositoryKey, repository, specialist, config, limit, total, plans))];
    }

    private SpecialistPicture Picture(
        string dataFolder, string repositoryKey, IRepository repository, ObservedSpecialist observed,
        SalonConfig? config, SpendingLimit limit, Lazy<LimitState?> total, IReadOnlyList<(string Name, string Text)> plans)
    {
        var standing = observed.Standing;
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

        DrawnSample? drawn = null;
        if (phase is SpecialistPhase.Active or SpecialistPhase.Paused && standing.Effective!.Definition.Samples is not null)
        {
            drawn = observed.Record?.Inbox?.LastSample;
            picture = picture with { Sampling = new(drawn is null ? null : new(drawn.At, drawn.Address, drawn.Title, Cost: null)) };
        }

        var folder = SpecialistRoom.Folder(dataFolder, repositoryKey, name);
        if (Directory.Exists(folder))
        {
            picture = Conversation(picture, folder, name, drawn?.Batch, config);
        }

        if (phase is SpecialistPhase.Active or SpecialistPhase.Paused)
        {
            picture = picture with
            {
                Reasons = Reasons(observed.Record),
                WaitsOn = [.. SpecialistEvents.OpenWaits(repository, observed.Record?.Inbox?.Waits ?? []).Select(w => new SpecialistTaskLink(w.Id, w.Address))],
                Spend = config is null ? null : Spend(limit, config, standing, total),
            };
        }

        return picture;
    }

    /// <param name="sampled">The batch a turn took the last sample in, where its cost is to be shown.</param>
    private SpecialistPicture Conversation(SpecialistPicture picture, string folder, string name, long? sampled, SalonConfig? config)
    {
        try
        {
            var kept = Conversation(folder, sampled);
            var state = kept.State;
            if (picture.Sampling?.Last is { } last && config is not null && kept.Spent.Count > 0)
            {
                picture = picture with { Sampling = new(last with { Cost = Spending.Weighted(kept.Spent, config) }) };
            }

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

        picture = picture with { Icon = SpecialistIcon.Read(folder) };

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

    /// <summary>A Specialist's conversation and what its turns on a batch spent, read again only where its log has moved or another batch is asked of.</summary>
    private KeptConversation Conversation(string folder, long? batch)
    {
        var log = new FileInfo(Path.Combine(folder, ConversationHost.LogFile));
        // Taken before the read, so that a line written meanwhile is seen at the next ask.
        var (length, written) = log.Exists ? (log.Length, log.LastWriteTimeUtc) : (-1, default);
        if (_conversations.TryGetValue(folder, out var kept) && kept.Length == length && kept.Written == written && kept.Batch == batch)
        {
            return kept;
        }

        // Read once for both the state and the cost, which needs the turns themselves.
        var read = new EventStore(log.FullName).ReadFrom(0);
        var state = ConversationState.Fold(read.Events);
        // A line that cannot be read ends what was read, so a sum over it could be short.
        var fresh = new KeptConversation(length, written, state, batch, batch is { } asked && read.Problem is null ? SpentOn(read.Events, state, asked) : []);
        if (read.Problem is null)
        {
            _conversations[folder] = fresh;
        }

        return fresh;
    }

    /// <summary>
    /// What every turn spent from the first told of a batch to the one that answered it, or to the latest where none
    /// has: each was paid for, failed or cut off too. Empty where none of them has reported usage.
    /// </summary>
    private static List<Spent> SpentOn(IReadOnlyList<TaskEvent> events, ConversationState conversation, long batch)
    {
        if (!conversation.Told.TryGetValue(SpecialistTurns.BatchKey(batch), out var line))
        {
            return [];
        }

        var told = new HashSet<int>();
        var turns = new Dictionary<int, TurnStarted>();
        var spent = new List<Spent>();
        foreach (var e in events)
        {
            if (e is TurnStarted start)
            {
                if (start.UpTo >= line && start.Withheld?.Contains(line) != true)
                {
                    told.Add(start.Turn);
                }

                if (told.Count > 0)
                {
                    turns[start.Turn] = start;
                }
            }
            else if (e is TurnUsage usage && turns.TryGetValue(usage.Turn, out var turn))
            {
                spent.Add(new(usage.At, turn.Provider, turn.Model, usage.InputTokens, usage.OutputTokens, usage.CachedInputTokens));
            }
            else if (e is TurnFinished { Succeeded: true, Aborted: false, AtLimit: false } ended && told.Contains(ended.Turn))
            {
                break;
            }
        }

        return spent;
    }

    /// <summary>The reasons its listeners heard that wait for a Specialist's turn, read as the page reads them, without taking any.</summary>
    public static IReadOnlyList<string> Heard(IRepository repository, string dataFolder, string name) =>
        Reasons(new SpecialistActivations(dataFolder).Holding(repository, name, (_, record, _) => ((SpecialistActivation?)null, record)));

    private static IReadOnlyList<string> Reasons(SpecialistActivation? record) =>
        [.. (record?.Inbox?.Reasons ?? []).Select(reason => string.Join("; ", reason.Matches.Select(m =>
            m.Assignment is { } assignment ? $"{assignment}{(m.Task is { } task ? $" ({task})" : "")}" : $"{m.Rule.Listener.Name}: {string.Join(", ", m.Paths)}")))];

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
