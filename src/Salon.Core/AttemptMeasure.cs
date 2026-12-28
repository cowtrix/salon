namespace Salon.Core;

/// <summary>One report of tokens in an attempt. A null count of writes is one the provider did not give.</summary>
/// <param name="Spent">Its input includes the tokens read from the cache and those written to it.</param>
public sealed record AttemptUsage(Spent Spent, long? FiveMinuteWrites, long? HourWrites, bool AtLeast);

/// <summary>What a token of each kind costs, in fresh input tokens.</summary>
public sealed record CostShares
{
    public double CacheRead { get; init; } = 0.05;
    public double CacheWrite { get; init; } = 1.25;
    public double CacheHourWrite { get; init; } = 2;
    public double Output { get; init; } = 5;
}

/// <summary>One attempt of an implementer step and what its log holds of it, over all its starts.</summary>
public sealed record MeasuredStepAttempt
{
    public required string TaskId { get; init; }
    public required string StepId { get; init; }
    public required int Number { get; init; }

    /// <summary>When the attempt's first start was logged.</summary>
    public required DateTimeOffset Started { get; init; }

    /// <summary>The build all starts record; null unless <see cref="BuildState"/> is <see cref="Salon.Core.BuildState.Known"/>.</summary>
    public required string? Build { get; init; }

    public required BuildState BuildState { get; init; }

    /// <summary>The distinct builds the starts record, a null for a start that records none.</summary>
    public required IReadOnlyList<string?> Builds { get; init; }

    /// <summary>The log holds a finish of the attempt, whether it succeeded or not.</summary>
    public required bool Finished { get; init; }

    public required IReadOnlyList<AttemptUsage> Usage { get; init; }

    public required int ToolCalls { get; init; }

    /// <summary>The time of the starts, without the pauses between them.</summary>
    public required TimeSpan Time { get; init; }

    /// <summary>The tokens the session held at the attempt's end; null where that is not known.</summary>
    public required long? SessionAtEnd { get; init; }

    /// <summary>Of a repeat: <see cref="SessionAtEnd"/> of the attempt before.</summary>
    public required long? SessionBefore { get; init; }

    /// <summary>Of a repeat: from the finish of the attempt before to its own first start; null where the log holds no such finish.</summary>
    public required TimeSpan? SinceBefore { get; init; }

    /// <summary>Another agent step of the task had started before the attempt did.</summary>
    public required bool HasEarlierStep { get; init; }

    /// <summary>Distinct paths of successful textual reads.</summary>
    public required int ReadFiles { get; init; }

    /// <summary>Of <see cref="ReadFiles"/>, those an earlier step had read.</summary>
    public required int ReadEarlier { get; init; }

    /// <summary>The arm a start records; null where none does, and the attempt is in no arm. Never drawn here.</summary>
    public required TrialArm? Arm { get; init; }

    /// <summary>A loop or a person at a gate sent the step back to this attempt. Salon's own send-back does not count.</summary>
    public required bool SentBack { get; init; }

    /// <summary>A start of it went on in a session that the provider still had.</summary>
    public required bool WentOn { get; init; }

    /// <summary>The reports of a compression salon asked for. Their tokens are in <see cref="Usage"/>.</summary>
    public required int CompressionCalls { get; init; }

    /// <summary>The verdict of the first review of it, before the step's next attempt; null where there is none.</summary>
    public required bool? PassedReview { get; init; }

    /// <summary>The task escalated after it, the loop back to its step used up.</summary>
    public required bool ReachedLimit { get; init; }

    /// <summary>The findings of its reviews whose review step's attempt before sent a report too.</summary>
    public required int Findings { get; init; }

    /// <summary>Of <see cref="Findings"/>, those whose title that report before has.</summary>
    public required int RepeatedFindings { get; init; }

    public bool Repeat => Number > 1;

    public bool Recorded => Usage.Count > 0;

    /// <summary>Input not read from the cache, what was written to it included.</summary>
    public long FreshInput => Usage.Sum(u => u.Spent.Uncached);

    /// <summary>A report gives no count of one kind of write, or is itself a lower bound.</summary>
    public bool CostTooLow => Usage.Any(u => u.AtLeast || u.FiveMinuteWrites is null || u.HourWrites is null);

    /// <summary>In fresh input tokens, each report weighted by its model. A write with no record is counted as fresh input.</summary>
    public double Cost(CostShares shares, SalonConfig weights) => Usage.Sum(u =>
    {
        var five = u.FiveMinuteWrites ?? 0;
        var hour = u.HourWrites ?? 0;
        return (Math.Max(0, u.Spent.Uncached - five - hour)
            + five * shares.CacheWrite
            + hour * shares.CacheHourWrite
            + u.Spent.Cached * shares.CacheRead
            + u.Spent.Output * shares.Output) * weights.WeightOf(u.Spent.Model);
    });
}

/// <summary>
/// What the first or the repeat attempts of a set show. Only attempts with recorded usage are in a median or in the
/// cost; a median is null where it has none.
/// </summary>
public sealed record AttemptGroupFigures
{
    public required int Attempts { get; init; }
    public required int Recorded { get; init; }
    public required double? FreshInput { get; init; }
    public required double? ToolCalls { get; init; }
    public required double? Minutes { get; init; }
    public required double? SessionAtEnd { get; init; }

    /// <summary>The attempts behind <see cref="SessionAtEnd"/>.</summary>
    public required int Sized { get; init; }

    public required double Cost { get; init; }
    public required double? CostMedian { get; init; }

    /// <summary>The attempts whose cost is too low.</summary>
    public required int CostTooLow { get; init; }

    internal static AttemptGroupFigures Of(IReadOnlyList<MeasuredStepAttempt> attempts, SalonConfig weights, CostShares shares)
    {
        var recorded = attempts.Where(a => a.Recorded).ToList();
        var sizes = recorded.Where(a => a.SessionAtEnd is not null).Select(a => (double)a.SessionAtEnd!.Value).ToList();
        var costs = recorded.Select(a => a.Cost(shares, weights)).ToList();
        return new()
        {
            Attempts = attempts.Count,
            Recorded = recorded.Count,
            FreshInput = AttemptMeasure.Median(recorded.Select(a => (double)a.FreshInput)),
            ToolCalls = AttemptMeasure.Median(recorded.Select(a => (double)a.ToolCalls)),
            Minutes = AttemptMeasure.Median(recorded.Select(a => a.Time.TotalMinutes)),
            SessionAtEnd = AttemptMeasure.Median(sizes),
            Sized = sizes.Count,
            Cost = costs.Sum(),
            CostMedian = AttemptMeasure.Median(costs),
            CostTooLow = recorded.Count(a => a.CostTooLow),
        };
    }
}

/// <summary>
/// What the finished attempts of one arm of the trial show. The tokens, minutes, verdicts and compression calls are
/// those of its sent-back attempts.
/// </summary>
public sealed record ArmFigures
{
    public required int Attempts { get; init; }
    public required AttemptGroupFigures SentBack { get; init; }

    /// <summary>Weighted tokens as budgets count them.</summary>
    public required long Weighted { get; init; }

    public required double? WeightedMedian { get; init; }
    public required int WentOn { get; init; }

    /// <summary>Those whose attempt before ended at <see cref="StepSessions.CompressionLine"/> or over.</summary>
    public required int OverLine { get; init; }

    /// <summary>Those whose attempt before has no known size, so that it is not known whether it was over the line.</summary>
    public required int SizeUnknown { get; init; }

    public required int CompressionCalls { get; init; }
    public required int Reviewed { get; init; }
    public required int Passed { get; init; }

    /// <summary>The steps its attempts are of.</summary>
    public required int Steps { get; init; }

    public required int ReachedLimit { get; init; }
    public required int Findings { get; init; }
    public required int RepeatedFindings { get; init; }

    public double? PassShare => AttemptFigures.Share(Passed, Reviewed);

    internal static ArmFigures Of(IReadOnlyList<MeasuredStepAttempt> attempts, SalonConfig weights, CostShares shares)
    {
        var back = attempts.Where(a => a.SentBack).ToList();
        long Weighed(IEnumerable<MeasuredStepAttempt> of) => Spending.Weighted(of.SelectMany(a => a.Usage).Select(u => u.Spent), weights);
        return new()
        {
            Attempts = attempts.Count,
            SentBack = AttemptGroupFigures.Of(back, weights, shares),
            Weighted = Weighed(back),
            WeightedMedian = AttemptMeasure.Median(back.Where(a => a.Recorded).Select(a => (double)Weighed([a]))),
            WentOn = back.Count(a => a.WentOn),
            OverLine = back.Count(a => a.SessionBefore >= StepSessions.CompressionLine),
            SizeUnknown = back.Count(a => a.SessionBefore is null),
            CompressionCalls = back.Sum(a => a.CompressionCalls),
            Reviewed = back.Count(a => a.PassedReview is not null),
            Passed = back.Count(a => a.PassedReview == true),
            Steps = attempts.Select(a => (a.TaskId, a.StepId)).Distinct().Count(),
            ReachedLimit = attempts.Where(a => a.ReachedLimit).Select(a => (a.TaskId, a.StepId)).Distinct().Count(),
            Findings = attempts.Sum(a => a.Findings),
            RepeatedFindings = attempts.Sum(a => a.RepeatedFindings),
        };
    }
}

/// <summary>What a set of attempts shows. A share is null where its divisor is nothing.</summary>
public sealed record AttemptFigures
{
    /// <summary>The session sizes a repeat's attempt before is held against.</summary>
    public static IReadOnlyList<long> Sizes { get; } = [50_000, 75_000, 100_000, 150_000];

    public required AttemptGroupFigures First { get; init; }
    public required AttemptGroupFigures Repeat { get; init; }

    /// <summary>Weighted tokens as budgets count them.</summary>
    public required long FirstWeighted { get; init; }

    public required long RepeatWeighted { get; init; }

    public required int WithinHour { get; init; }
    public required int AfterHour { get; init; }
    public required int HourUnknown { get; init; }

    /// <summary>The repeats whose attempt before has a known size.</summary>
    public required int SizedBefore { get; init; }

    /// <summary>For each of <see cref="Sizes"/>, the repeats whose attempt before ended at or over it.</summary>
    public required IReadOnlyDictionary<long, int> AtOrOver { get; init; }

    /// <summary>Distinct paths, summed over the first attempts that had an earlier step and recorded their usage.</summary>
    public required int ReadFiles { get; init; }

    public required int ReadEarlier { get; init; }

    /// <summary>The attempts behind <see cref="ReadFiles"/>.</summary>
    public required int ReadShareAttempts { get; init; }

    public required int NoEarlierStep { get; init; }

    /// <summary>Every arm, one with no attempts too.</summary>
    public required IReadOnlyDictionary<TrialArm, ArmFigures> Arms { get; init; }

    public double? RepeatShare => Share(RepeatWeighted, FirstWeighted + RepeatWeighted);

    public double? ReadEarlierShare => Share(ReadEarlier, ReadFiles);

    public double? AtOrOverShare(long size) => Share(AtOrOver[size], SizedBefore);

    internal static double? Share(long part, long all) => all == 0 ? null : (double)part / all;

    /// <summary>The figures of any set of attempts. Those that never finished are in none of them.</summary>
    public static AttemptFigures Of(IEnumerable<MeasuredStepAttempt> attempts, SalonConfig weights, CostShares shares)
    {
        var finished = attempts.Where(a => a.Finished).ToList();
        var first = finished.Where(a => !a.Repeat).ToList();
        var repeat = finished.Where(a => a.Repeat).ToList();
        var shared = first.Where(a => a.HasEarlierStep && a.Recorded).ToList();
        var before = repeat.Where(a => a.SessionBefore is not null).Select(a => a.SessionBefore!.Value).ToList();
        long Weighted(List<MeasuredStepAttempt> of) => Spending.Weighted(of.SelectMany(a => a.Usage).Select(u => u.Spent), weights);
        return new()
        {
            First = AttemptGroupFigures.Of(first, weights, shares),
            Repeat = AttemptGroupFigures.Of(repeat, weights, shares),
            FirstWeighted = Weighted(first),
            RepeatWeighted = Weighted(repeat),
            WithinHour = repeat.Count(a => a.SinceBefore <= TimeSpan.FromHours(1)),
            AfterHour = repeat.Count(a => a.SinceBefore > TimeSpan.FromHours(1)),
            HourUnknown = repeat.Count(a => a.SinceBefore is null),
            SizedBefore = before.Count,
            AtOrOver = Sizes.ToDictionary(size => size, size => before.Count(b => b >= size)),
            ReadFiles = shared.Sum(a => a.ReadFiles),
            ReadEarlier = shared.Sum(a => a.ReadEarlier),
            ReadShareAttempts = shared.Count,
            NoEarlierStep = first.Count(a => !a.HasEarlierStep),
            Arms = Enum.GetValues<TrialArm>().ToDictionary(arm => arm, arm => ArmFigures.Of([.. finished.Where(a => a.Arm == arm)], weights, shares)),
        };
    }
}

/// <summary>The attempts of the implementer steps of a repository's tasks. Pure: it reads the tasks it is given.</summary>
public static class AttemptMeasure
{
    private const string Title = "Implementer";

    /// <summary>
    /// Whether a step's role is the implementer's. No id in a workflow says so: the word is the step's title, and a
    /// workflow saved before titles and library steps says it only by the step's id.
    /// </summary>
    public static bool Implements(Step step) =>
        step.Kind == StepKind.Author
        && (step.Title == Title
            || step.Library is "implement" or "implement-contained"
            || (step.Title is null && step.Library is null && step.Id == "implement"));

    /// <summary>Every attempt of every implementer step, of every workflow, each task read once.</summary>
    public static IReadOnlyList<MeasuredStepAttempt> Of(IEnumerable<SavedTask> tasks) =>
        [.. tasks.GroupBy(t => t.TaskId, StringComparer.Ordinal).SelectMany(g => Of(g.First()))];

    /// <summary>The median, that of an even number being the mean of the middle two; null of none.</summary>
    internal static double? Median(IEnumerable<double> values)
    {
        var sorted = values.Order().ToList();
        return sorted.Count == 0 ? null : (sorted[(sorted.Count - 1) / 2] + sorted[sorted.Count / 2]) / 2;
    }

    private static IEnumerable<MeasuredStepAttempt> Of(SavedTask task)
    {
        foreach (var step in task.Workflow.Steps.Where(Implements))
        {
            var attempts = task.Events.OfType<StepStarted>()
                .Where(s => s.StepId == step.Id)
                .Select(s => s.Attempt)
                .Distinct()
                .Select(number => StepSelection.Select(task, step.Id, number, out _)?.Record)
                .OfType<AttemptRecord>()
                .ToDictionary(a => a.Attempt);
            foreach (var attempt in attempts.Values)
            {
                yield return Measure(
                    task, step, attempt, attempts.GetValueOrDefault(attempt.Attempt - 1), attempts.GetValueOrDefault(attempt.Attempt + 1));
            }
        }
    }

    private static MeasuredStepAttempt Measure(SavedTask task, Step step, AttemptRecord attempt, AttemptRecord? before, AttemptRecord? next)
    {
        var starts = attempt.Starts;
        var first = starts[0];
        var read = Paths(starts.SelectMany(s => s.Calls));

        var agents = task.Workflow.Steps.Where(s => s.RunsOnProvider && s.Id != step.Id).Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        var ends = task.Events.OfType<ToolCallFinished>().ToLookup(f => f.Call);
        var earlier = Paths(task.Events.OfType<ToolCallStarted>()
            .Where(c => c.Seq < first.Seq && c.StepId != step.Id)
            .Select(c => new ToolCall(c, ends[c.Seq].LastOrDefault())));

        var finishedBefore = before?.Starts.Select(s => s.Finished).LastOrDefault(f => f is not null);
        var builds = starts.Select(s => s.BuildVersion).Distinct(StringComparer.Ordinal).ToList();

        var started = task.Events.OfType<StepStarted>().Where(s => s.StepId == step.Id && s.Attempt == attempt.Attempt).ToList();
        var sentBack = before is not null && task.Events.Any(e =>
            e.Seq > before.Starts[^1].Seq && e.Seq < first.Seq
            && (e is LoopIteration loop && loop.BackTo == step.Id || e is GateSentBack { ForReplies: false } gate && gate.BackTo == step.Id));

        // What followed the attempt, up to the step's next one.
        var after = task.Events.Where(e => e.Seq > first.Seq && (next is null || e.Seq < next.Starts[0].Seq)).ToList();
        var reviewers = task.Workflow.Steps
            .Where(s => s.Kind == StepKind.Verify && (s.Verifies.Count == 0 || s.Verifies.Contains(step.Id)))
            .Select(s => s.Id)
            .ToHashSet(StringComparer.Ordinal);
        var review = after.OfType<StepFinished>().FirstOrDefault(f => reviewers.Contains(f.StepId) && GaveVerdict(task, f));
        var reports = task.Events.OfType<ReportSent>()
            .Where(r => reviewers.Contains(r.StepId))
            .GroupBy(r => (r.StepId, r.Attempt))
            .ToDictionary(g => g.Key, g => g.Last());
        var compared = reports.Values
            .Where(r => after.Contains(r) && reports.ContainsKey((r.StepId, r.Attempt - 1)))
            .SelectMany(r => r.Findings.Select(f => reports[(r.StepId, r.Attempt - 1)].Findings.Any(b => b.Title == f.Title)))
            .ToList();

        return new MeasuredStepAttempt
        {
            TaskId = task.TaskId,
            StepId = step.Id,
            Number = attempt.Attempt,
            Started = first.At,
            Build = CompressionMeasure.BuildOf(starts, out var state),
            BuildState = state,
            Builds = builds,
            Finished = starts.Any(s => s.Finished is not null),
            Usage =
            [
                .. starts.SelectMany(s => s.Events.OfType<UsageReported>().Select(u => new AttemptUsage(
                    new Spent(u.At, s.Provider ?? "", s.Model ?? "", u.InputTokens, u.OutputTokens, u.CachedInputTokens),
                    u.FiveMinuteWriteTokens,
                    u.HourWriteTokens,
                    u.AtLeast))),
            ],
            ToolCalls = starts.Sum(s => s.Calls.Count),
            Time = starts.Aggregate(TimeSpan.Zero, (sum, s) => sum + ((s.Finished?.At ?? s.Events.LastOrDefault()?.At ?? s.At) - s.At)),
            SessionAtEnd = SizeAtEnd(attempt),
            SessionBefore = before is null ? null : SizeAtEnd(before),
            SinceBefore = finishedBefore is null ? null : first.At - finishedBefore.At,
            HasEarlierStep = task.Events.OfType<StepStarted>().Any(s => s.Seq < first.Seq && agents.Contains(s.StepId)),
            ReadFiles = read.Count,
            ReadEarlier = read.Count(earlier.Contains),
            Arm = started.Select(s => s.Arm).FirstOrDefault(a => a is not null),
            SentBack = sentBack,
            WentOn = starts.Zip(started).Any(s => s.Second.Session is { WentOn: true } && !s.First.Events.OfType<StepSessionLost>().Any()),
            CompressionCalls = starts.Sum(s => s.Events.OfType<UsageReported>().Count(u => u.Compression)),
            PassedReview = review?.Succeeded,
            ReachedLimit = after.OfType<Escalated>().Any(e => e.Reason.StartsWith(Planner.LoopLimitReason, StringComparison.Ordinal)
                && task.Workflow.Loops.Any(l => l.From == e.StepId && l.BackTo == step.Id)),
            Findings = compared.Count,
            RepeatedFindings = compared.Count(repeated => repeated),
        };
    }

    /// <summary>Whether a finish of a Verify step is a review, as <see cref="TaskState.ReviewsBy"/> counts one.</summary>
    private static bool GaveVerdict(SavedTask task, StepFinished f) =>
        !(f.Blocked || f.Asking || f.TimedOut || f.StoppedAtTime || f.NoAnswer)
        && !task.Events.OfType<ScopeViolation>().Any(v => v.StepId == f.StepId && v.Attempt == f.Attempt);

    private static HashSet<string> Paths(IEnumerable<ToolCall> calls) =>
        CompressionMeasure.TextReads(calls).Select(r => r.Passage.Path).ToHashSet(StringComparer.Ordinal);

    /// <summary>The last size recorded, unless the session was compressed after it.</summary>
    private static long? SizeAtEnd(AttemptRecord attempt)
    {
        long? size = null;
        foreach (var e in attempt.Starts.SelectMany(s => s.Events))
        {
            size = e switch
            {
                UsageReported { SessionTokens: { } tokens } => tokens,
                SessionCompressed => null,
                _ => size,
            };
        }

        return size;
    }
}
