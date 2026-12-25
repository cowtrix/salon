namespace Salon.Core;

public enum ConversationRole
{
    Owner,
    Desk,
    Specialist,
}

/// <summary>A conversation's log, and whose it is.</summary>
/// <param name="Name">The plan's address for an owner, the Specialist's name for a Specialist, empty for the Desk.</param>
public sealed record MeasuredConversation(ConversationRole Role, string Name, IReadOnlyList<TaskEvent> Events);

public enum BreakLength
{
    UnderFive,
    FiveToFifteen,

    /// <summary>Fifteen minutes to an hour, the hour included.</summary>
    FifteenToSixty,

    OverSixty,

    /// <summary>The log holds no end of an earlier turn of the session.</summary>
    Unknown,
}

/// <summary>Where a turn's tokens are put: in one place only, the first of these that holds.</summary>
public enum TurnPlace
{
    AfterBreak,
    Began,
    Compressed,
    Rest,
}

/// <summary>One turn of a conversation and what its log holds of it.</summary>
public sealed record MeasuredTurn
{
    /// <summary>The <see cref="Cause"/> of a turn with none recorded that was told of something the person said.</summary>
    public const string PersonsWords = "told of the person's words";

    /// <summary>The <see cref="Cause"/> of a turn with none recorded that was told of salon's lines alone.</summary>
    public const string SalonsLines = "told of salon's lines only";

    /// <summary>The <see cref="Cause"/> of a turn with none recorded whose log holds nothing it was told of.</summary>
    public const string NoLines = "told of nothing the log holds";

    public required ConversationRole Role { get; init; }
    public required string Name { get; init; }

    /// <summary>As the log names it; empty in older logs.</summary>
    public required string Provider { get; init; }

    public required DateTimeOffset Started { get; init; }

    /// <summary>A session was begun for the turn.</summary>
    public required bool Fresh { get; init; }

    /// <summary>From the end of the last turn of the same session. Null for a turn that began one, and where no end is known.</summary>
    public required TimeSpan? Break { get; init; }

    /// <summary>The tokens the session was last recorded to hold before the turn; null where that is not known.</summary>
    public required long? SessionBefore { get; init; }

    /// <summary>The fresh tokens of the turn's first model call; null where that was not recorded.</summary>
    public required long? FirstCallFresh { get; init; }

    /// <summary>The turn's reports of tokens. Empty where its use was not recorded, which is not the same as none.</summary>
    public required IReadOnlyList<Spent> Spent { get; init; }

    public required int ToolCalls { get; init; }
    public required bool Compressed { get; init; }

    /// <summary>
    /// The tokens the session held when a turn that compressed it ended; null for a turn that did not, and where no
    /// size was recorded after the compression.
    /// </summary>
    public required long? CompressedSize { get; init; }

    /// <summary>Why salon gave the turn, or else one of the words above.</summary>
    public required string Cause { get; init; }

    /// <summary>Every line the turn was told of is salon's news that asked for nothing.</summary>
    public required bool ToldNothingAsked { get; init; }

    public bool Recorded => Spent.Count > 0;

    public long FreshTokens => Spent.Sum(s => s.Uncached);

    public long Output => Spent.Sum(s => s.Output);

    /// <summary>Whether its fresh tokens came to 80% of the earlier session; null where either is not known.</summary>
    public bool? ReachedShare => Recorded && SessionBefore is { } size ? FreshTokens * 5 >= size * 4 : null;

    private bool OverAnHour => Break > TimeSpan.FromHours(1);

    public bool AfterBreak => OverAnHour && ReachedShare == true;

    /// <summary>Over an hour after the session's last turn, with too little recorded to say whether the session was read again.</summary>
    public bool Unjudged => OverAnHour && ReachedShare is null;

    public long ReadAgain => AfterBreak ? Math.Min(FreshTokens, SessionBefore!.Value) : 0;

    public BreakLength Length => Break switch
    {
        null => BreakLength.Unknown,
        { TotalMinutes: < 5 } => BreakLength.UnderFive,
        { TotalMinutes: < 15 } => BreakLength.FiveToFifteen,
        { TotalMinutes: <= 60 } => BreakLength.FifteenToSixty,
        _ => BreakLength.OverSixty,
    };

    public TurnPlace Place => AfterBreak ? TurnPlace.AfterBreak
        : Fresh ? TurnPlace.Began
        : Compressed ? TurnPlace.Compressed
        : TurnPlace.Rest;
}

/// <summary>
/// What a set of turns came to. A turn with no recorded usage is in <see cref="Turns"/> and in no sum, so that a sum
/// over none but such turns is not known.
/// </summary>
public sealed record TurnFigures
{
    public required int Turns { get; init; }
    public required int Unrecorded { get; init; }
    public required long Fresh { get; init; }
    public required long Weighted { get; init; }
    public required long Output { get; init; }
    public required int ToolCalls { get; init; }
    public required int AfterBreak { get; init; }
    public required int Unjudged { get; init; }
    public required long FreshAfterBreak { get; init; }
    public required long ReadAgain { get; init; }

    /// <summary>Turns after a break that were told of nothing that asked for anything.</summary>
    public required int AfterBreakAskedNothing { get; init; }

    public static TurnFigures Of(IEnumerable<MeasuredTurn> turns, SalonConfig weights)
    {
        var all = turns.ToList();
        var recorded = all.Where(t => t.Recorded).ToList();
        var after = recorded.Where(t => t.AfterBreak).ToList();
        return new()
        {
            Turns = all.Count,
            Unrecorded = all.Count - recorded.Count,
            Fresh = recorded.Sum(t => t.FreshTokens),
            Weighted = Spending.Weighted(recorded.SelectMany(t => t.Spent), weights),
            Output = recorded.Sum(t => t.Output),
            ToolCalls = recorded.Sum(t => t.ToolCalls),
            AfterBreak = after.Count,
            Unjudged = all.Count(t => t.Unjudged),
            FreshAfterBreak = after.Sum(t => t.FreshTokens),
            ReadAgain = after.Sum(t => t.ReadAgain),
            AfterBreakAskedNothing = after.Count(t => t.ToldNothingAsked),
        };
    }
}

/// <summary>
/// What might be saved by beginning a session after a break: the median fresh tokens of a turn after a break, less
/// that of a turn that began a session, for each turn after a break. A median is null where it has no turns.
/// </summary>
public sealed record SavingEstimate(double? BeganMedian, int Began, double? AfterBreakMedian, int AfterBreak)
{
    public double? Saving => BeganMedian is { } began && AfterBreakMedian is { } after ? (after - began) * AfterBreak : null;

    public static SavingEstimate Of(IEnumerable<MeasuredTurn> turns)
    {
        var all = turns.Where(t => t.Recorded).ToList();
        var began = all.Where(t => t.Place == TurnPlace.Began).Select(t => (double)t.FreshTokens).ToList();
        var after = all.Where(t => t.AfterBreak).Select(t => (double)t.FreshTokens).ToList();
        return new(AttemptMeasure.Median(began), began.Count, AttemptMeasure.Median(after), after.Count);
    }
}

/// <summary>The median size a compressed session was left at, over the turns that record it.</summary>
public sealed record CompressedSizes(double? Median, int Turns)
{
    public static CompressedSizes Of(IEnumerable<MeasuredTurn> turns)
    {
        var sizes = turns.Where(t => t.CompressedSize is not null).Select(t => (double)t.CompressedSize!.Value).ToList();
        return new(AttemptMeasure.Median(sizes), sizes.Count);
    }
}

/// <summary>The turns of a repository's conversations. Pure: it reads the events it is given.</summary>
public static class TurnMeasure
{
    /// <summary>
    /// The turns that began in the range, the start included and the end not. Each log is read whole, so that a turn
    /// in the range knows the session before it.
    /// </summary>
    public static IReadOnlyList<MeasuredTurn> Of(IEnumerable<MeasuredConversation> conversations, DateTimeOffset? since = null, DateTimeOffset? until = null) =>
        [.. conversations.SelectMany(Turns).Where(t => Within(t.Started, since, until))];

    /// <summary>
    /// One entry for each session that was given up for age in the range, naming whose conversation held it. A session the
    /// provider lost, and one left for another provider, is none.
    /// </summary>
    public static IReadOnlyList<MeasuredConversation> GivenUp(IEnumerable<MeasuredConversation> conversations, DateTimeOffset? since = null, DateTimeOffset? until = null) =>
        [.. conversations.SelectMany(c => c.Events.OfType<SessionLost>().Where(e => e.ForAge && Within(e.At, since, until)).Select(_ => c))];

    private static bool Within(DateTimeOffset at, DateTimeOffset? since, DateTimeOffset? until) =>
        (since is not { } from || at >= from) && (until is not { } to || at < to);

    private sealed class Turn(TurnStarted start, IReadOnlyList<Line> told)
    {
        public TurnStarted Start => start;
        public IReadOnlyList<Line> Told => told;
        public TimeSpan? Break { get; init; }
        public long? SessionBefore { get; init; }
        public long? FirstCallFresh { get; set; }
        public List<Spent> Spent { get; } = [];
        public int ToolCalls { get; set; }
        public bool Compressed { get; set; }
        public long? CompressedSize { get; set; }
    }

    private static IEnumerable<MeasuredTurn> Turns(MeasuredConversation conversation)
    {
        var state = ConversationState.Initial;
        var turns = new Dictionary<int, Turn>();
        var sizes = new Dictionary<string, long>();
        var ends = new Dictionary<string, DateTimeOffset?>();
        var askNothing = new HashSet<long>();

        // A Desk hears of its own task by a report written just before the line that tells it.
        var mergeReported = false;
        foreach (var e in conversation.Events)
        {
            switch (e)
            {
                case TurnStarted x:
                    var told = state.Pending.Where(l => l.Seq <= x.UpTo && x.Withheld?.Contains(l.Seq) != true).ToList();
                    turns[x.Turn] = new Turn(x, told)
                    {
                        Break = !x.Fresh && ends.GetValueOrDefault(x.SessionId) is { } end ? x.At - end : null,
                        SessionBefore = !x.Fresh && sizes.TryGetValue(x.SessionId, out var size) ? size : null,
                    };
                    ends[x.SessionId] = null;
                    mergeReported = false;
                    break;
                case TurnUsage x when turns.TryGetValue(x.Turn, out var turn):
                    turn.Spent.Add(new Spent(x.At, turn.Start.Provider, turn.Start.Model, x.InputTokens, x.OutputTokens, x.CachedInputTokens));
                    turn.FirstCallFresh ??= x.FirstCallFresh;
                    if (x.SessionTokens > 0)
                    {
                        sizes[turn.Start.SessionId] = x.SessionTokens;
                        if (turn.Compressed)
                        {
                            turn.CompressedSize = x.SessionTokens;
                        }
                    }

                    break;
                case TurnToolCall x when turns.TryGetValue(x.Turn, out var turn):
                    turn.ToolCalls++;
                    break;
                case TurnCompressed x when turns.TryGetValue(x.Turn, out var turn):
                    turn.Compressed = true;
                    turn.CompressedSize = null;
                    sizes.Remove(turn.Start.SessionId);
                    break;
                case TurnFinished x when turns.TryGetValue(x.Turn, out var turn):
                    ends[turn.Start.SessionId] = x.At;
                    break;
                case OwnerTold x when Owner.AsksNothingKey(x.Key):
                    askNothing.Add(x.Line);
                    break;
                case TaskReported x:
                    mergeReported = Desk.MergedStanding(x.Standing);
                    break;
                case Said { From: ConversationState.Salon } x:
                    if (mergeReported)
                    {
                        askNothing.Add(x.Seq);
                        mergeReported = false;
                    }

                    break;
            }

            state = state.Apply(e);
        }

        // What a line told of may be recorded after it, so this waits for the whole log.
        return turns.Values.Select(t => new MeasuredTurn
        {
            Role = conversation.Role,
            Name = conversation.Name,
            Provider = t.Start.Provider,
            Started = t.Start.At,
            Fresh = t.Start.Fresh,
            Break = t.Break,
            SessionBefore = t.SessionBefore,
            FirstCallFresh = t.FirstCallFresh,
            Spent = t.Spent,
            ToolCalls = t.ToolCalls,
            Compressed = t.Compressed,
            CompressedSize = t.CompressedSize,
            Cause = t.Start.Cause
                ?? (t.Told.Any(l => l.From == ConversationState.Human) ? MeasuredTurn.PersonsWords
                    : t.Told.Count > 0 ? MeasuredTurn.SalonsLines
                    : MeasuredTurn.NoLines),
            ToldNothingAsked = t.Told.Count > 0 && t.Told.All(l => l.From == ConversationState.Salon && askNothing.Contains(l.Seq)),
        });
    }
}
