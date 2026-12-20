namespace Salon.Core;

/// <summary>Names one quotation as one record of a plan's log holds it.</summary>
/// <param name="Repository">The repository's key.</param>
/// <param name="Checkout">Which checkout held the key when the quotation was shown: a freed key may name another.</param>
/// <param name="Commit">The commit the record quotes, which a landing approved and carried on has left.</param>
/// <param name="Seq">The number of the <see cref="GateQuoted"/> in the plan's log.</param>
/// <param name="Position">The quotation's place in that record, from nought.</param>
/// <param name="Log">The identity of the plan's log; null in an older reference.</param>
public sealed record QuoteReference(
    string Repository, string Checkout, Address Plan, string Gate, string Commit, long Seq, int Position,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] string? Log = null);

/// <summary>The record a landing's quotations are from.</summary>
public sealed record QuoteRecord(long Seq, string Commit);

/// <summary>A recorded passage.</summary>
/// <param name="Left">As <see cref="GateQuote.Left"/>.</param>
/// <param name="Current">
/// The landing shown, or approved and not merged, still quotes it from this record; false for an earlier source;
/// null where the branch's tip cannot be read, so that which it is is unknown.
/// </param>
public sealed record QuotedPassage(string Source, string Text, string Commit, int Left, bool? Current);

/// <summary>Why a reference gives no passage.</summary>
public enum QuoteRefusal
{
    UnknownRepository,

    /// <summary>The key names another checkout than the reference was made for.</summary>
    OtherCheckout,

    /// <summary>The list of repositories, the plan's log or its branch cannot be read.</summary>
    Unreadable,

    /// <summary>No landing of that gate waits at the branch's tip.</summary>
    NotShown,

    Approved,

    /// <summary>The landing now shows another record.</summary>
    Replaced,

    /// <summary>The plan's log has no such record.</summary>
    NoRecord,

    /// <summary>The record's gate, commit or quotations do not agree with the reference.</summary>
    Mismatch,

    /// <summary>What the gate named was not there to quote.</summary>
    NotFound,

    /// <summary>Another log stands where the one the reference names stood.</summary>
    LogReplaced,
}

/// <summary>A passage, or why there is none; never both.</summary>
public sealed record QuoteResolution(QuotedPassage? Passage, QuoteRefusal? Refusal)
{
    public static QuoteResolution Refused(QuoteRefusal why) => new(null, why);
}

/// <summary>
/// Resolves a reference against a plan's log. Neither call looks at <see cref="QuoteReference.Repository"/> or
/// <see cref="QuoteReference.Checkout"/>: whoever reads the log answers for it being theirs.
/// </summary>
public static class QuoteSources
{
    /// <summary>
    /// The passage a question about a waiting landing may be sent with: that of the record the landing shows at
    /// <paramref name="tip"/>, while it is not approved.
    /// </summary>
    /// <param name="identity">The identity of the log <paramref name="state"/> is folded from; empty where there is none.</param>
    public static QuoteResolution ForSending(PlanState state, string identity, string? tip, QuoteReference reference)
    {
        if (Replaced(identity, reference))
        {
            return QuoteResolution.Refused(QuoteRefusal.LogReplaced);
        }

        if (state.Plan != reference.Plan.ToString())
        {
            return QuoteResolution.Refused(QuoteRefusal.NoRecord);
        }

        if (state.Approving?.Gate == reference.Gate)
        {
            return QuoteResolution.Refused(QuoteRefusal.Approved);
        }

        // A landing that waits on a branch that cannot be read may wait still, so it is not said to be gone.
        if (tip is null && state.Landing?.Gate == reference.Gate)
        {
            return QuoteResolution.Refused(QuoteRefusal.Unreadable);
        }

        if (state.Landing is not { } shown || shown.Gate != reference.Gate || shown.Commit != tip)
        {
            return QuoteResolution.Refused(QuoteRefusal.NotShown);
        }

        return state.ShownAt(shown) is { } record && record.Seq == reference.Seq
            ? Passage(record, reference, current: true)
            : QuoteResolution.Refused(QuoteRefusal.Replaced);
    }

    /// <summary>The passage a reference was made of, however the landing has changed since.</summary>
    public static QuoteResolution ForReading(IReadOnlyList<PlanEvent> log, string identity, string? tip, QuoteReference reference)
    {
        if (Replaced(identity, reference))
        {
            return QuoteResolution.Refused(QuoteRefusal.LogReplaced);
        }

        var state = PlanState.Fold(log);
        if (state.Plan != reference.Plan.ToString() || log.OfType<GateQuoted>().FirstOrDefault(q => q.Seq == reference.Seq) is not { } record)
        {
            return QuoteResolution.Refused(QuoteRefusal.NoRecord);
        }

        return Passage(record, reference, current: tip is null ? null : state.DisplayedAt(tip) is { } landing && state.ShownAt(landing)?.Seq == record.Seq);
    }

    /// <summary>A log that is not there is not another one: it lacks the record.</summary>
    private static bool Replaced(string identity, QuoteReference reference) =>
        reference.Log is { } named && identity.Length > 0 && named != identity;

    /// <summary>What a Desk is told of the recorded passage a question is about.</summary>
    /// <param name="origins">Where the passage came from; null where the passage was not read.</param>
    public static string Evidence(QuoteReference reference, QuoteResolution read, QuoteOrigins? origins)
    {
        if (read.Passage is not { } passage)
        {
            return Texts.Template("quoted-unread");
        }

        return Texts.Fill("quoted-evidence", new Dictionary<string, string>
        {
            ["source"] = passage.Source.ReplaceLineEndings(" "),
            ["plan"] = reference.Plan.ToString(),
            ["gate"] = reference.Gate,
            ["commit"] = passage.Commit,
            ["standing"] = passage.Current switch
            {
                true => "The landing still quotes this passage.",
                false => "This is an earlier source. The landing has changed since the person asked.",
                null => "Unknown. The plan's branch cannot be read.",
            },
            ["cut"] = passage.Left == 0
                ? "Nothing was cut."
                : string.Create(System.Globalization.CultureInfo.InvariantCulture, $"Salon cut {passage.Left} characters from the end of this passage."),
            ["origins"] = string.Join('\n', Told(origins ?? new([], [], NoOrigin.Unreadable))),
            ["passage"] = ConversationState.Fenced(passage.Text),
        });
    }

    private static IEnumerable<string> Told(QuoteOrigins origins)
    {
        foreach (var origin in origins.Found)
        {
            var how = origin.ByWords ? "Matched by its words: salon did not record this origin." : "Recorded by salon.";
            yield return string.Create(System.Globalization.CultureInfo.InvariantCulture,
                $"- Origin: task {origin.Task}, step `{origin.Step}`, attempt {origin.Attempt}, record {origin.Citation}. {how}");
        }

        foreach (var lost in origins.Lost)
        {
            yield return "- Origin unknown: " + LostWhy(lost);
        }

        if (origins.Why is { } why)
        {
            yield return "- Origin: none. " + NoneWhy(why);
        }
    }

    /// <summary>Why a recorded origin does not resolve, in words the page and a Desk are given.</summary>
    public static string LostWhy(LostOrigin lost) => $"salon recorded {lost.Citation}, but " + lost.Why switch
    {
        ReferenceReport.Unreadable => "that task's log cannot be read.",
        ReferenceReport.Replaced => "that task's log was replaced since.",
        _ => "that record is not there.",
    };

    /// <summary>Why a quotation has no origin, in words the page and a Desk are given.</summary>
    public static string NoneWhy(NoOrigin why) => why switch
    {
        NoOrigin.NotAnAccount => "This passage is not an account, so it has no attempt.",
        NoOrigin.NoMatch => "Salon did not record it, and no attempt's closing words match this passage.",
        NoOrigin.SeveralMatches => "Salon did not record it, and more than one attempt's closing words match this passage.",
        NoOrigin.Missing => "Salon did not record it, and a task's log that it would be found in is missing.",
        _ => "Salon did not record it, and a task's log that it would be found in cannot be read.",
    };

    /// <summary>Why a question is not sent, in words the page shows.</summary>
    public static string NotSent(QuoteRefusal why) => "Not sent. " + why switch
    {
        QuoteRefusal.UnknownRepository => "The repository is no longer listed.",
        QuoteRefusal.OtherCheckout => "Another checkout now has this repository's key.",
        QuoteRefusal.Unreadable => "The plan's record or branch cannot be read.",
        QuoteRefusal.NotShown => "This landing no longer waits.",
        QuoteRefusal.Approved => "This landing is already approved.",
        QuoteRefusal.Replaced => "The landing was quoted again. Ask from the current quotation.",
        QuoteRefusal.NoRecord => "The plan's log has no record of this quotation.",
        QuoteRefusal.Mismatch => "This quotation does not match the plan's record.",
        QuoteRefusal.NotFound => "There was nothing to quote there.",
        QuoteRefusal.LogReplaced => "The plan's record was replaced since this was quoted. Ask from the current quotation.",
        _ => "The quotation cannot be checked.",
    };

    /// <summary>Why a recorded passage cannot be shown, in words the page shows.</summary>
    public static string NotRead(QuoteRefusal why) => why switch
    {
        QuoteRefusal.UnknownRepository => "The repository is no longer listed.",
        QuoteRefusal.OtherCheckout => "Another checkout now has this repository's key.",
        QuoteRefusal.Unreadable => "The plan's record cannot be read.",
        QuoteRefusal.NoRecord => "The plan's log has no record of this quotation.",
        QuoteRefusal.Mismatch => "This quotation does not match the plan's record.",
        QuoteRefusal.NotFound => "There was nothing to quote there.",
        QuoteRefusal.LogReplaced => "The plan's record was replaced, and the new one is not what was quoted.",
        _ => "The quotation cannot be read.",
    };

    private static QuoteResolution Passage(GateQuoted record, QuoteReference reference, bool? current)
    {
        if (record.Gate != reference.Gate || record.Commit != reference.Commit || reference.Position < 0 || reference.Position >= record.Quotes.Count)
        {
            return QuoteResolution.Refused(QuoteRefusal.Mismatch);
        }

        var quote = record.Quotes[reference.Position];
        return quote.Found
            ? new(new QuotedPassage(quote.Source, quote.Text, record.Commit, quote.Left, current), null)
            : QuoteResolution.Refused(QuoteRefusal.NotFound);
    }
}
