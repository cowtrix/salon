using Salon.Core;

namespace Salon.UI;

/// <summary>A question being written about one quotation, for that repository's Desk. Its subject never changes.</summary>
public sealed class QuestionDraft(QuoteReference about, string source, string? from)
{
    public QuoteReference About { get; } = about;

    /// <summary>What the quotation is from, as the gate shows it.</summary>
    public string Source { get; } = source;

    /// <summary>The node that was selected when the question was asked for.</summary>
    public string? From { get; } = from;

    public string Text { get; set; } = "";

    /// <summary>Set while the words are on their way, when no other draft may take them.</summary>
    public bool Sending { get; set; }

    /// <summary>The words last sent, which the browser does not keep while they are on their way.</summary>
    public string? OnItsWay { get; set; }

    /// <summary>What salon answered the last time this was sent; null where it has said nothing.</summary>
    public CommandOutcome? Said { get; set; }

    /// <summary>Names the control that opens a question about a quotation.</summary>
    public static string Control(QuoteReference about) => $"{about.Repository} {about.Plan} {about.Gate} {about.Seq} {about.Position}";
}

/// <summary>
/// One person's unsent questions, held for the page's session, which the bar also keeps in the browser over a reload. A
/// repository's checkout has at most one, so that a checkout which takes a freed key neither sees nor replaces another's.
/// </summary>
public sealed class QuestionDrafts(WorldSession session)
{
    private readonly List<QuestionDraft> _drafts = [];

    public event Action? Changed;

    /// <summary>Raised when a question is to be written: the bar takes the focus.</summary>
    public event Action? Asked;

    public IReadOnlyList<QuestionDraft> All => _drafts;

    /// <summary>The question the bar's box holds; null where it holds an ordinary line.</summary>
    public QuestionDraft? Composing { get; private set; }

    /// <summary>The repository the person was at when <see cref="Composing"/> was opened.</summary>
    public string? At { get; private set; }

    /// <summary>A question asked for while <see cref="Composing"/> holds unsent words, until the person chooses.</summary>
    public QuestionDraft? Instead { get; private set; }

    public void Ask(QuoteReference about, string source, string? from)
    {
        var asked = new QuestionDraft(about, source, from);
        var held = _drafts.Find(d => d.About.Repository == about.Repository && d.About.Checkout == about.Checkout);
        if (held is not null && held.About != about && (held.Sending || !string.IsNullOrWhiteSpace(held.Text)))
        {
            // The same landing quoted anew leaves the old subject unaskable, so this press takes the words to the new one.
            // Words on their way stay where they are until salon has answered, or they could be sent twice.
            if (!held.Sending && QuotedAnew(held.About, about))
            {
                asked.Text = held.Text;
            }
            else
            {
                Open(held, asked);
                return;
            }
        }
        else if (held?.About == about)
        {
            Open(held);
            return;
        }

        _drafts.Remove(held!);
        _drafts.Add(asked);
        Open(asked);
    }

    /// <summary>Takes back a question the browser kept, without opening it. One asked since stands.</summary>
    public void Restore(QuestionDraft draft)
    {
        if (!_drafts.Exists(d => d.About.Repository == draft.About.Repository && d.About.Checkout == draft.About.Checkout))
        {
            _drafts.Add(draft);
            Changed?.Invoke();
        }
    }

    public void Resume(QuestionDraft draft)
    {
        if (_drafts.Contains(draft))
        {
            Open(draft);
        }
    }

    /// <summary>Closes the composer and keeps what it held.</summary>
    public void PutAside()
    {
        (Composing, Instead) = (null, null);
        Changed?.Invoke();
    }

    /// <summary>Closes the composer, keeping the question only where it has words.</summary>
    public void Cancel(QuestionDraft draft)
    {
        if (string.IsNullOrWhiteSpace(draft.Text))
        {
            _drafts.Remove(draft);
        }

        PutAside();
    }

    public void Discard(QuestionDraft draft)
    {
        _drafts.Remove(draft);
        if (Composing == draft)
        {
            (Composing, Instead) = (null, null);
        }

        Changed?.Invoke();
    }

    /// <summary>Drops a question that was sent, and opens the one asked for while it was on its way.</summary>
    public void Finish(QuestionDraft draft)
    {
        if (Composing == draft && Instead is not null)
        {
            Replace();
        }
        else
        {
            Discard(draft);
        }
    }

    /// <summary>Stays with the unsent question rather than the one asked for.</summary>
    public void Keep()
    {
        Instead = null;
        Changed?.Invoke();
    }

    /// <summary>Discards the unsent question for the one asked for.</summary>
    public void Replace()
    {
        if (Composing is not { } old || Instead is not { } asked)
        {
            return;
        }

        _drafts.Remove(old);
        _drafts.Add(asked);
        Open(asked);
    }

    /// <summary>
    /// A question was refused. Where its landing, quoted anew, was asked about while it was on its way, that press now
    /// takes the words to the new quotation, with what salon said.
    /// </summary>
    public void Refused(QuestionDraft draft)
    {
        var held = _drafts.Find(d => d == draft);
        if (held is null || Composing != held || Instead is not { } asked || !QuotedAnew(held.About, asked.About))
        {
            Changed?.Invoke();
            return;
        }

        (asked.Text, asked.Said) = (held.Text, held.Said);
        Replace();
    }

    public bool Holds(QuestionDraft draft) => _drafts.Contains(draft);

    private static bool QuotedAnew(QuoteReference old, QuoteReference now) =>
        old.Plan == now.Plan && old.Gate == now.Gate && (old.Seq != now.Seq || old.Log != now.Log);

    private void Open(QuestionDraft draft, QuestionDraft? instead = null)
    {
        session.ReleaseHold();
        (Composing, Instead, At) = (draft, instead, session.Repository);
        Changed?.Invoke();
        Asked?.Invoke();
    }
}
