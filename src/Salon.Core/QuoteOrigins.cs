namespace Salon.Core;

/// <summary>A task's log as it was read, with the identity of the same reading.</summary>
/// <param name="Task">The task's address, or its id where it has none.</param>
/// <param name="TaskId">Its dated id.</param>
/// <param name="Identity">Empty where there is no log.</param>
/// <param name="Authors">The ids of its workflow's author steps; null where the workflow cannot be read.</param>
/// <param name="Unreadable">The log could not be read whole.</param>
public sealed record OriginLog(string Task, string TaskId, string Identity, IReadOnlyList<TaskEvent> Events, IReadOnlySet<string>? Authors, bool Unreadable = false);

/// <summary>A finish of an attempt that a quoted account was taken from.</summary>
/// <param name="Finished">The reference to its <see cref="StepFinished"/>.</param>
/// <param name="ByWords">Salon recorded no reference: the finish was matched by its words.</param>
public sealed record QuoteOrigin(RecordReference Finished, string Task, string Step, int Attempt, bool ByWords)
{
    public string Citation => Finished.Citation(Task);
}

/// <summary>A recorded reference that does not resolve.</summary>
public sealed record LostOrigin(string Citation, ReferenceReport Why);

/// <summary>Why a quotation has no origin and no recorded reference to report.</summary>
public enum NoOrigin
{
    NotAnAccount,
    NoMatch,
    SeveralMatches,

    /// <summary>No reference was recorded, and a log it would be looked for in cannot be read.</summary>
    Unreadable,

    /// <summary>No reference was recorded, and a task it would be looked for in has no log.</summary>
    Missing,
}

/// <summary>Where a quotation came from: what resolved, what was recorded and does not, or why there is nothing.</summary>
public sealed record QuoteOrigins(IReadOnlyList<QuoteOrigin> Found, IReadOnlyList<LostOrigin> Lost, NoOrigin? Why = null)
{
    private const string Account = "account of ";

    private static QuoteOrigins None(NoOrigin why) => new([], [], why);

    /// <summary>The step whose account a quotation is; null where it is of another kind.</summary>
    public static StepAddress? StepOf(GateQuote quote) =>
        quote.Found && quote.Source.StartsWith(Account, StringComparison.Ordinal) ? Addresses.ParseStep(quote.Source[Account.Length..]) : null;

    /// <summary>
    /// The origins of a quotation. <paramref name="logs"/> holds the log of each task a recorded reference names, or,
    /// where none was recorded, of each task of the quoted step; the references given back are not yet of a
    /// repository.
    /// </summary>
    public static QuoteOrigins Of(GateQuote quote, IReadOnlyList<OriginLog> logs, string repository, string checkout)
    {
        if (StepOf(quote) is null)
        {
            return None(NoOrigin.NotAnAccount);
        }

        return quote.TakenFrom is { Count: > 0 } recorded
            ? Recorded(recorded, logs, repository, checkout)
            : Matched(quote, logs, repository, checkout);
    }

    private static QuoteOrigins Recorded(IReadOnlyList<RecordReference> recorded, IReadOnlyList<OriginLog> logs, string repository, string checkout)
    {
        List<QuoteOrigin> found = [];
        List<LostOrigin> lost = [];
        foreach (var taken in recorded)
        {
            var reference = taken with { Repository = repository, Checkout = checkout };
            var log = logs.FirstOrDefault(l => l.TaskId == reference.Holder);
            var read = log is null ? RecordResolution<StepFinished>.Refused(ReferenceReport.Missing)
                : log.Unreadable ? RecordResolution<StepFinished>.Refused(ReferenceReport.Unreadable)
                : reference.In<StepFinished>(log.Identity, log.Events);
            if (read.Record is { } finish)
            {
                found.Add(new(reference, log!.Task, finish.StepId, finish.Attempt, ByWords: false));
            }
            else
            {
                lost.Add(new(reference.Citation(log?.Task), read.Report!.Value));
            }
        }

        return new(found, lost);
    }

    private static QuoteOrigins Matched(GateQuote quote, IReadOnlyList<OriginLog> logs, string repository, string checkout)
    {
        // A log that cannot be read, or that is gone, may hold a second finish with these words.
        if (logs.Any(l => l.Unreadable || (l.Identity.Length > 0 && l.Authors is null)))
        {
            return None(NoOrigin.Unreadable);
        }

        if (logs.Any(l => l.Identity.Length == 0))
        {
            return None(NoOrigin.Missing);
        }

        var matches = logs
            .SelectMany(log => log.Events.OfType<StepFinished>()
                .Where(e => e.Succeeded && log.Authors!.Contains(e.StepId) && Holds(e.Result, quote))
                .Select(e => new QuoteOrigin(new(repository, checkout, log.TaskId, log.Identity, e.Seq), log.Task, e.StepId, e.Attempt, ByWords: true)))
            .Take(2)
            .ToList();
        return matches switch
        {
            [var only] => new([only], []),
            [] => None(NoOrigin.NoMatch),
            _ => None(NoOrigin.SeveralMatches),
        };
    }

    private static bool Holds(string? result, GateQuote quote) =>
        result?.Trim() is { Length: > 0 } words
        && (quote.Left > 0 ? words.StartsWith(quote.Text, StringComparison.Ordinal) : words == quote.Text);
}
