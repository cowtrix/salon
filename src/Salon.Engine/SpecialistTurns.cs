using Salon.Core;

namespace Salon.Engine;

/// <summary>What tells whether a Specialist's conversation has a turn to be given.</summary>
internal static class SpecialistTurns
{
    /// <summary>The key under which the conversation records that a batch of reasons was said.</summary>
    public static string BatchKey(long batch) => $"reasons:{batch}";

    /// <summary>
    /// Whether a turn failed or was refused and what it was to answer still waits: then no turn is given until the
    /// person asks for one. A turn cut off, or ended by the provider's limit, is not one that failed.
    /// </summary>
    public static bool Stopped(ConversationState conversation) =>
        conversation.Pending.Any(line => line.Seq <= conversation.FailedUpTo);

    /// <summary>
    /// Whether something waits for a turn: a word or a request for a hand-over of the person's, a matter salon told of,
    /// or a reason that earns one.
    /// News of advice is none: it goes along with the next turn.
    /// </summary>
    public static bool Waiting(ConversationState conversation, IReadOnlyList<SpecialistReason> reasons) =>
        conversation.Asked
        || conversation.HandoverRequest is not null
        || reasons.Any(r => r.Turn || r.Batch is not null)
        || conversation.Told.Keys.Any(key => !key.StartsWith(Escalations.AdviceKeys, StringComparison.Ordinal)
            && !conversation.Passed.ContainsKey(key) && Owner.Waits(conversation, key));

    /// <summary>What a turn is told of the reasons it answers.</summary>
    /// <param name="forks">The tasks its open forks are about: where one's end is told here, the fork is named with it.</param>
    public static string Say(SpecialistBatch batch, IReadOnlyList<(string Fork, string Address, string Task)> forks)
    {
        var matches = batch.Reasons.SelectMany(r => r.Matches).ToList();
        var ended = matches.Where(m => SpecialistInbox.EndOf(m) is not null).Select(m => m.Task!).ToHashSet(StringComparer.Ordinal);
        var about = string.Concat(forks.Where(f => ended.Contains(f.Task)).Select(f => $"\nYour open fork {f.Fork} is about {f.Address}. Withdraw it with a reason, or keep it."));
        var lines = matches.Select(Line).Distinct(StringComparer.Ordinal).ToList();
        var weigh = matches.Any(m => m.Changed.Count > 0)
            ? "\nYour accepted definition changed. Weigh whether your plans and holds still stand."
            : "";
        // The page folds a long message to its start, so the first line says what was heard.
        var heard = string.Join("; ", matches.Select(Heard).Distinct(StringComparer.Ordinal));
        return $"Heard in batch {batch.Number}: {heard}.\n{string.Join('\n', lines)}{about}{weigh}";
    }

    /// <summary>A match in a few words.</summary>
    private static string Heard(ListenerMatch match)
    {
        if (Ended(match.Assignment) is { } ended)
        {
            return $"task {match.Task} {ended}";
        }

        if (match.Pieces.Count > 0)
        {
            return $"new feedback {string.Join(", ", match.Pieces)}";
        }

        // A sample's Task is the picked piece's address, which may be a plan's.
        if (match.Sample is { Picked: var picked })
        {
            return $"sample of landed work {picked.Address} \"{picked.Title}\"";
        }

        return $"{match.Assignment ?? "a committed change"}{(match.Task is { } task ? $" of task {task}" : "")}";
    }

    private static string? Ended(string? assignment) => assignment switch
    {
        SpecialistListening.WaitMerged => "merged",
        SpecialistListening.WaitDeclined => "was declined",
        SpecialistListening.WaitGivenUp => "was given up",
        SpecialistListening.WaitUnapproved => "finished with nothing approved",
        _ => null,
    };

    private static string Line(ListenerMatch match)
    {
        var at = match.Revision is { } revision ? $" at {revision}" : "";
        if (Ended(match.Assignment) is { } ended)
        {
            return $"- task {match.Task}, which you waited on, {ended}{at}";
        }

        // By number alone: the person's words reach an agent only as the quotation the tool gives.
        if (match.Pieces.Count > 0)
        {
            return $"- new feedback: {string.Join(", ", match.Pieces)}. `{Desk.ReadFeedback}` reads each one by its number";
        }

        if (match.Sample is { } sample)
        {
            return Sample(sample);
        }

        var what = match.Assignment ?? "a committed change";
        var task = match.Task is { } t ? $" of task {t}" : "";
        var paths = match.Paths.Count == 0 ? "" : $": {Listed(match.Paths.Take(20), match.Paths.Count - 20)}";
        var changed = string.Concat(match.Changed.Select(r => $"\n  - {r.Field}: was {r.Accepted}; now {r.Committed}"));
        return $"- {what}{task}{at}{paths}{changed}";
    }

    private static string Sample(SampleEvidence sample)
    {
        var picked = sample.Picked;
        var summaries = sample.Summaries.Count == 0 ? "none" : string.Join(", ", sample.Summaries);
        var others = string.Concat(sample.Others.Select(o => $"\n    - {o.Address} \"{o.Title}\", merged as {o.Commit}"));
        var rest = sample.MoreOthers > 0 ? $"\n    - and {sample.MoreOthers} more" : "";
        var another = sample.Others.Count == 0
            ? "\n  Nothing else was a candidate."
            : $"\n  The other candidates:{others}{rest}\n  You may examine another of them where you have grounds.";
        return $"- a sample of landed work: {picked.Address} \"{picked.Title}\", merged as {picked.Commit}"
            + $"\n  Summary files: {summaries}\n  Changed: {Listed(sample.Paths, sample.MorePaths)}{another}";
    }

    private static string Listed(IEnumerable<string> paths, int more) => $"{string.Join(", ", paths)}{(more > 0 ? $" and {more} more" : "")}";
}
