namespace Salon.Core;

public enum FeedbackKind
{
    Friction,
    DesignIdea,
}

public enum FeedbackStatus
{
    Open,
    TakenUp,
    Done,
    SetAside,
}

/// <summary>Where a piece of feedback stands.</summary>
public sealed record FeedbackState
{
    public static FeedbackState Open { get; } = new() { Status = FeedbackStatus.Open };

    public static FeedbackState Done { get; } = new() { Status = FeedbackStatus.Done };

    public static FeedbackState TakenUp(string work) => new() { Status = FeedbackStatus.TakenUp, Work = work };

    public static FeedbackState SetAside(string reason) => new() { Status = FeedbackStatus.SetAside, Reason = reason };

    public required FeedbackStatus Status { get; init; }

    /// <summary>The task or plan that took the feedback up. Null in any other state.</summary>
    public string? Work { get; init; }

    /// <summary>Why the feedback is set aside. Null in any other state.</summary>
    public string? Reason { get; init; }
}

/// <summary>
/// Where the person was in salon when they asked to give the feedback. A null property was not there to record, or
/// the person removed it. No property here or in a record inside is <c>required</c>, so a build that meets a piece
/// stored without one still reads it.
/// </summary>
public sealed record FeedbackPlace
{
    /// <summary>The page's path and query.</summary>
    public string? Address { get; init; }

    /// <summary>The node or link that was selected.</summary>
    public string? Node { get; init; }

    /// <summary>The text the person had selected.</summary>
    public string? Selection { get; init; }

    public FeedbackElement? Focus { get; init; }

    /// <summary>The element under the pointer.</summary>
    public FeedbackElement? Pointer { get; init; }

    /// <summary>What the tip that was shown said.</summary>
    public string? Tip { get; init; }

    /// <summary>True where the button was pressed, so that <see cref="Pointer"/> and <see cref="Tip"/> were not taken.</summary>
    public bool? ByButton { get; init; }

    /// <summary>True where the bar's panel was open.</summary>
    public bool? BarPanel { get; init; }

    public bool? MachinePanel { get; init; }

    public bool? Drawer { get; init; }

    /// <summary>The dialog that was open.</summary>
    public FeedbackElement? Dialog { get; init; }

    public FeedbackPlaneView? Plane { get; init; }

    /// <summary>How far the column was scrolled, in pixels.</summary>
    public int? ColumnScroll { get; init; }

    public FeedbackWindow? Window { get; init; }

    /// <summary><c>light</c> or <c>dark</c>.</summary>
    public string? Scheme { get; init; }
}

/// <summary>An element of the page, as the page itself tells it apart.</summary>
public sealed record FeedbackElement
{
    public string? Tag { get; init; }

    public string? Id { get; init; }

    public string? Role { get; init; }

    public string? Label { get; init; }

    public string? Classes { get; init; }
}

/// <summary>The plane's view. A null scene is the top.</summary>
public sealed record FeedbackPlaneView
{
    public string? Scene { get; init; }

    public double? X { get; init; }

    public double? Y { get; init; }

    public double? Scale { get; init; }
}

public sealed record FeedbackWindow
{
    public int? Width { get; init; }

    public int? Height { get; init; }
}

/// <summary>What a new piece of feedback is to hold.</summary>
/// <param name="Version">The version of salon it is given in.</param>
public sealed record FeedbackDraft(FeedbackKind Kind, string Words, string Version)
{
    /// <summary>The repository open when it was given, or null.</summary>
    public string? Repository { get; init; }

    public FeedbackPlace? Place { get; init; }
}

/// <summary>
/// A piece of feedback as the store holds it. A property added later is not <c>required</c>, so that pieces
/// written before it can still be read.
/// </summary>
public sealed record Feedback
{
    /// <summary>Counts up from 1 on this machine, and is never given to a second piece.</summary>
    public required long Number { get; init; }

    public required FeedbackKind Kind { get; init; }

    public required string Words { get; init; }

    /// <summary>When it was given, with the offset of the machine's zone.</summary>
    public required DateTimeOffset At { get; init; }

    public required string Version { get; init; }

    public string? Repository { get; init; }

    public FeedbackPlace? Place { get; init; }

    public required FeedbackState State { get; init; }
}

/// <summary>Every piece that can be read, in the order given, and the numbers of those that cannot be.</summary>
public sealed record FeedbackListing(IReadOnlyList<Feedback> Pieces, IReadOnlyList<long> Unread)
{
    /// <summary>Why nothing could be listed; null where the list was read.</summary>
    public string? Problem { get; init; }
}

/// <summary>What is refused of a piece of feedback, and the form it is kept in.</summary>
public static class FeedbackRules
{
    /// <summary>The most characters of the address and of the selected text in a place. <c>feedback.js</c> cuts to the same.</summary>
    public const int LongPlaceText = 2000;

    /// <summary>The most of the selected node, a tip and the plane's scene.</summary>
    public const int PlaceText = 500;

    /// <summary>The most of each thing said of an element, and of the scheme.</summary>
    public const int ShortPlaceText = 200;

    /// <summary>Words, a name or a reason as a piece keeps it.</summary>
    public static string Clean(string? text) => (text ?? "").ReplaceLineEndings("\n").Trim();

    /// <summary>
    /// A place with each text within its bound, and no number that cannot be written: the page that read it is not
    /// trusted to have seen to either.
    /// </summary>
    public static FeedbackPlace? Clean(FeedbackPlace? place) => place is null ? null : place with
    {
        Address = Bounded(place.Address, LongPlaceText),
        Node = Bounded(place.Node, PlaceText),
        Selection = Bounded(place.Selection, LongPlaceText),
        Focus = Clean(place.Focus),
        Pointer = Clean(place.Pointer),
        Tip = Bounded(place.Tip, PlaceText),
        Dialog = Clean(place.Dialog),
        Plane = place.Plane is not { } plane ? null : plane with
        {
            Scene = Bounded(plane.Scene, PlaceText),
            X = Finite(plane.X),
            Y = Finite(plane.Y),
            Scale = Finite(plane.Scale),
        },
        Scheme = Bounded(place.Scheme, ShortPlaceText),
    };

    private static FeedbackElement? Clean(FeedbackElement? element) => element is null ? null : element with
    {
        Tag = Bounded(element.Tag, ShortPlaceText),
        Id = Bounded(element.Id, ShortPlaceText),
        Role = Bounded(element.Role, ShortPlaceText),
        Label = Bounded(element.Label, ShortPlaceText),
        Classes = Bounded(element.Classes, ShortPlaceText),
    };

    private static double? Finite(double? number) => number is { } given && double.IsFinite(given) ? given : null;

    private static string? Bounded(string? text, int most)
    {
        if (text is null || text.Length <= most)
        {
            return text;
        }

        // Not between the two halves of a character.
        var end = char.IsHighSurrogate(text[most - 2]) ? most - 2 : most - 1;
        return text[..end] + "…";
    }

    /// <summary>The state with only what its status keeps.</summary>
    public static FeedbackState Clean(FeedbackState state) => state with
    {
        Work = state.Status == FeedbackStatus.TakenUp ? Clean(state.Work) : null,
        Reason = state.Status == FeedbackStatus.SetAside ? Clean(state.Reason) : null,
    };

    /// <summary>Why a piece may not hold these words, or null.</summary>
    public static string? Refusal(string words) => Clean(words).Length == 0 ? "Feedback may not be empty." : null;

    /// <summary>Why a piece may not be put in this state, or null.</summary>
    public static string? Refusal(FeedbackState state) => state.Status switch
    {
        FeedbackStatus.TakenUp when Clean(state.Work).Length == 0 => "Name the task or plan that takes the feedback up.",
        FeedbackStatus.SetAside when Clean(state.Reason).Length == 0 => "Say why the feedback is set aside.",
        _ => null,
    };
}
