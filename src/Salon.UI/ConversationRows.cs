namespace Salon.UI;

/// <summary>One thing that waits on the person: a widget item or a draft, never both.</summary>
public sealed record RowAction(ConversationItem? Item, DraftItem? Draft)
{
    /// <summary>It waits on the person now.</summary>
    public bool Open => Item?.Widget?.Open ?? Draft?.Live ?? false;

    /// <summary>When it was made. Null where not known.</summary>
    public DateTimeOffset? At => ConversationRows.Known(Item?.Widget?.At ?? Draft?.At ?? default);
}

/// <summary>
/// A message with the actions that stand beside it, or, where <see cref="Message"/> is null, actions no message prompted,
/// headed by <see cref="Belongs"/>, which is null where none was given.
/// </summary>
public sealed record ConversationRow(ConversationItem? Message, string? Belongs, IReadOnlyList<RowAction> Actions)
{
    /// <summary>The actions that are open, in order.</summary>
    public IReadOnlyList<RowAction> OpenActions => [.. Actions.Where(a => a.Open)];

    /// <summary>The message's time, or, with no message, the oldest known time among the actions. Null where not known.</summary>
    public DateTimeOffset? At => Message is { } item ? ConversationRows.Known(item.Message!.At) : Actions.Min(a => a.At);
}

public static class ConversationRows
{
    /// <summary>
    /// Groups the items, in the order given, and then the drafts, into rows. A message heads a row of the actions whose
    /// <c>Row</c> is its id. An action with no <c>Row</c>, or one that names no message, has a row of its own where it falls.
    /// <para>
    /// Where <paramref name="inline"/> is true, neighbouring rows with no message and the same <c>Belongs</c> are then one
    /// row, unless that is null. The actions of each row stand oldest first; at one time, items stand before drafts, each
    /// in the reverse of the order given. The rows with no known time stand first, then the others, newest first; otherwise
    /// they keep their order.
    /// </para>
    /// </summary>
    public static IReadOnlyList<ConversationRow> Of(
        IReadOnlyList<ConversationItem> items, IReadOnlyList<DraftItem> drafts, bool inline = false)
    {
        var messages = items.Where(i => i.Message is not null).Select(i => i.Id).ToHashSet();
        var beside = new Dictionary<string, List<RowAction>>();
        void Place(string? row, RowAction action)
        {
            if (row is not null && messages.Contains(row))
            {
                if (!beside.TryGetValue(row, out var list))
                {
                    beside[row] = list = [];
                }

                list.Add(action);
            }
        }

        foreach (var item in items.Where(i => i.Message is null))
        {
            Place(item.Row, new RowAction(item, null));
        }

        foreach (var draft in drafts)
        {
            Place(draft.Row, new RowAction(null, draft));
        }

        var rows = new List<ConversationRow>();
        foreach (var item in items)
        {
            if (item.Message is not null)
            {
                rows.Add(new ConversationRow(item, null, beside.GetValueOrDefault(item.Id) ?? []));
            }
            else if (item.Row is null || !messages.Contains(item.Row))
            {
                rows.Add(new ConversationRow(null, item.Belongs, [new RowAction(item, null)]));
            }
        }

        foreach (var draft in drafts.Where(d => d.Row is null || !messages.Contains(d.Row)))
        {
            rows.Add(new ConversationRow(null, draft.Belongs, [new RowAction(null, draft)]));
        }

        return inline ? Inline(rows) : rows;
    }

    internal static DateTimeOffset? Known(DateTimeOffset at) => at == default ? null : at;

    private static IReadOnlyList<ConversationRow> Inline(List<ConversationRow> rows)
    {
        var joined = new List<(ConversationRow Head, List<RowAction> Actions)>();
        foreach (var row in rows)
        {
            if (row is { Message: null, Belongs: not null } && joined is [.., var last]
                && last.Head.Message is null && last.Head.Belongs == row.Belongs)
            {
                last.Actions.AddRange(row.Actions);
            }
            else
            {
                joined.Add((row, [.. row.Actions]));
            }
        }

        return
        [
            .. joined
                .Select(j => j.Head with
                {
                    Actions = [.. Enumerable.Reverse(j.Actions).OrderBy(a => a.At).ThenBy(a => a.Draft is not null)],
                })
                .OrderBy(r => r.At is not null)
                .ThenByDescending(r => r.At),
        ];
    }
}
