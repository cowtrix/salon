namespace Salon.SourceControl;

/// <summary>What a commit is. <see cref="CommitKinds"/> says which of these salon makes and which a person makes by hand.</summary>
public enum CommitKind
{
    Implement,
    Write,
    Plan,
    Work,
    Merge,
    TakeIn,
    UpToDate,
    Tick,
    Land,
    Summary,
    Outcome,
    Change,
    BeginMerge,

    /// <summary>Salon wrote a person's reply into the plan a task writes.</summary>
    Record,
    WriteUp,
    Docs,
    Fix,

    /// <summary>Salon gave an address, and commits the catalogue.</summary>
    Address,
}

/// <summary>Whose a commit is: salon's own, or one a person makes by hand. Their messages are held to different rules.</summary>
public enum CommitBy
{
    Salon,
    Hand,
}

/// <summary>The kinds of commit by their written names.</summary>
public static class CommitKinds
{
    private static readonly CommitKind[] Salons =
    [
        CommitKind.Implement, CommitKind.Write, CommitKind.Plan, CommitKind.Work, CommitKind.Merge, CommitKind.TakeIn,
        CommitKind.UpToDate, CommitKind.Tick, CommitKind.Land, CommitKind.Summary, CommitKind.Outcome, CommitKind.Change,
        CommitKind.BeginMerge, CommitKind.Record, CommitKind.Address,
    ];

    private static readonly CommitKind[] ByHand =
        [CommitKind.Plan, CommitKind.WriteUp, CommitKind.Docs, CommitKind.Fix, CommitKind.Change, CommitKind.Merge];

    public static IReadOnlyList<CommitKind> Of(CommitBy by) => by == CommitBy.Salon ? Salons : ByHand;

    public static string Name(this CommitKind kind) => kind switch
    {
        CommitKind.Implement => "implement",
        CommitKind.Write => "write",
        CommitKind.Plan => "plan",
        CommitKind.Work => "work",
        CommitKind.Merge => "merge",
        CommitKind.TakeIn => "take-in",
        CommitKind.UpToDate => "up-to-date",
        CommitKind.Tick => "tick",
        CommitKind.Land => "land",
        CommitKind.Summary => "summary",
        CommitKind.Outcome => "outcome",
        CommitKind.Change => "change",
        CommitKind.BeginMerge => "begin-merge",
        CommitKind.Record => "record",
        CommitKind.WriteUp => "write-up",
        CommitKind.Docs => "docs",
        CommitKind.Fix => "fix",
        CommitKind.Address => "address",
        _ => kind.ToString(),
    };

    /// <summary>The kind a written name names. Throws <see cref="CommitMessageException"/> where it names none of <paramref name="by"/>'s.</summary>
    public static CommitKind Read(string name, CommitBy by)
    {
        foreach (var kind in Of(by))
        {
            if (kind.Name() == name)
            {
                return kind;
            }
        }

        throw Unknown(name, by);
    }

    internal static CommitMessageException Unknown(string name, CommitBy by)
    {
        var (what, example) = by == CommitBy.Salon
            ? ("a kind of salon's commit", "[SAL-TK-136 merge] into sal/pl-9")
            : ("a kind of commit", "salon commit docs --for SAL-PL-13 -m \"Say how commits are written\"");
        return new($"`{name}` is not {what}. Use one of {string.Join(", ", Of(by).Select(Name))}, as in `{example}`.");
    }

    /// <summary>Whether a commit of salon's of this kind is an author's work, which an attempt made.</summary>
    internal static bool IsWork(this CommitKind kind) => kind is CommitKind.Implement or CommitKind.Write or CommitKind.Plan or CommitKind.Work;
}
