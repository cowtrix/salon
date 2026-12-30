using System.Text;
using System.Text.Json;

namespace Salon.Core;

/// <summary>One adjustment of a Specialist's listeners, kept on this machine and never committed.</summary>
/// <param name="Name">The listener's name. A default of that name is replaced by the edit.</param>
/// <param name="Listener">What is heard under the name here, or null where the default of the name is removed.</param>
/// <param name="By">Who last changed it.</param>
public sealed record ListenerEdit(string Name, SpecialistListener? Listener, string By, DateTimeOffset At)
{
    /// <summary>Paths the grant no longer covers. They stay withdrawn until the listener is set again.</summary>
    public IReadOnlyList<string> Withdrawn { get; init; } = [];
}

/// <summary>A listener in effect, and where it comes from.</summary>
/// <param name="From">One of <see cref="SpecialistListening.Intrinsic"/>, <see cref="SpecialistListening.Shared"/> or <see cref="SpecialistListening.Local"/>.</param>
/// <param name="By">Who last changed it, and <paramref name="At"/> when; both null for a shared default.</param>
public sealed record ListenerRule(SpecialistListener Listener, string From, string? By, DateTimeOffset? At);

/// <summary>What promoting one local edit would change in the committed definition.</summary>
/// <param name="Shared">The committed default of the name, or null where the edit adds one.</param>
/// <param name="Local">What would replace it, or null where the edit removes it.</param>
public sealed record ListenerChange(string Name, SpecialistListener? Shared, SpecialistListener? Local);

/// <param name="Unable">Why nothing is heard and nothing can be changed, or null.</param>
public sealed record ListenerView(
    string Specialist, IReadOnlyList<ListenerRule> Rules, IReadOnlyList<ListenerEdit> Edits, IReadOnlyList<ListenerChange> Promotion, string? Unable);

/// <summary>One thing that happened, as matching takes it.</summary>
/// <param name="Assignment">
/// One of <see cref="SpecialistListener.Events"/>, how a waited task ended, another word that no listener hears, or
/// null for a change that says nothing of the assignment.
/// </param>
/// <param name="Paths">The paths a committed change touched.</param>
/// <param name="Own">It is the Specialist's own task's.</param>
public sealed record SpecialistEvent(string? Assignment, IReadOnlyList<string> Paths, bool Own, string? Task = null, string? Revision = null)
{
    /// <summary>The lines of the accepted definition that changed, each as it was and as it holds now.</summary>
    public IReadOnlyList<GrantRow> Changed { get; init; } = [];

    /// <summary>The numbers of the new pieces of the person's feedback.</summary>
    public IReadOnlyList<long> Pieces { get; init; } = [];

    /// <summary>The sample of landed work that was drawn, or null.</summary>
    public SampleEvidence? Sample { get; init; }

    /// <summary>A gate that only waits for the person's approval.</summary>
    public const string GateWaiting = "task-gate-waiting";
}

/// <summary>A rule that heard an event, and the evidence: the assignment event, or the paths.</summary>
public sealed record ListenerMatch(ListenerRule Rule, string? Assignment, IReadOnlyList<string> Paths, string? Task, string? Revision)
{
    /// <inheritdoc cref="SpecialistEvent.Changed"/>
    public IReadOnlyList<GrantRow> Changed { get; init; } = [];

    /// <inheritdoc cref="SpecialistEvent.Pieces"/>
    public IReadOnlyList<long> Pieces { get; init; } = [];

    /// <inheritdoc cref="SpecialistEvent.Sample"/>
    public SampleEvidence? Sample { get; init; }
}

/// <summary>One landed piece, as a sample's turn names it.</summary>
/// <param name="Title">On one line.</param>
/// <param name="Commit">The full id of its merge commit.</param>
public sealed record SampledPiece(string Address, string Title, string Commit);

/// <summary>What the turn on a sample tells, and no more.</summary>
/// <param name="Paths">The first of what the picked piece changed, with <paramref name="MorePaths"/> the count of the rest.</param>
/// <param name="Others">The first of the other candidates, with <paramref name="MoreOthers"/> the count of the rest.</param>
public sealed record SampleEvidence(
    SampledPiece Picked, IReadOnlyList<string> Summaries, IReadOnlyList<string> Paths, int MorePaths,
    IReadOnlyList<SampledPiece> Others, int MoreOthers);

/// <param name="Turn">The event earns a turn. One that matches and does not is only recorded.</param>
public sealed record EventMatches(IReadOnlyList<ListenerMatch> Matches, bool Turn);

/// <summary>The rules of which listener hears an event, and of local edits over the committed defaults.</summary>
public static class SpecialistListening
{
    /// <summary>The tool by which a Specialist or the Desk inspects and edits listeners.</summary>
    public const string Tool = "listeners";

    public const string Intrinsic = "intrinsic";
    public const string Shared = "shared default";
    public const string Local = "local";

    public const string Person = "the person";
    public const string Desk = "the Desk";

    /// <summary>
    /// How a task a Specialist waits on ended, as assignment words. None is among <see cref="SpecialistListener.Events"/>,
    /// so no definition or edit can name one. None begins "task-", which is heard of the Specialist's own tasks alone.
    /// </summary>
    public const string WaitMerged = "waited-task-merged";

    /// <inheritdoc cref="WaitMerged"/>
    public const string WaitDeclined = "waited-task-declined";

    /// <inheritdoc cref="WaitMerged"/>
    public const string WaitGivenUp = "waited-task-given-up";

    /// <inheritdoc cref="WaitMerged"/>
    public const string WaitUnapproved = "waited-task-finished-unapproved";

    /// <summary>
    /// The assignment word of a drawn sample of landed work. It is not among <see cref="SpecialistListener.Events"/>, so
    /// no definition or edit can name it.
    /// </summary>
    public const string SampleDrawn = "sample";

    /// <summary>A colon is in no name a listener may be given, so these meet no other.</summary>
    private const string Reserved = "salon:";

    private static readonly IReadOnlyList<SpecialistListener> Always =
    [
        new() { Name = Reserved + "activation", Assignment = ["activated"] },
        new() { Name = Reserved + "definition", Assignment = ["definition-changed"] },
        new() { Name = Reserved + "message", Assignment = ["message"] },
        new() { Name = Reserved + "own-tasks", Assignment = ["task-started", "task-landed", "task-declined", "task-needs-help"], Origin = "own" },
        new() { Name = Reserved + "waits", Assignment = [WaitMerged, WaitDeclined, WaitGivenUp, WaitUnapproved] },
    ];

    /// <summary>Intrinsic only where the grant has samples.</summary>
    private static readonly SpecialistListener Samples = new() { Name = Reserved + "sample", Assignment = [SampleDrawn] };

    /// <param name="grant">What the Specialist may do now, or null where nothing may run on it.</param>
    /// <param name="edits">The local edits, as <see cref="Rechecked"/> by the grant.</param>
    public static IReadOnlyList<ListenerRule> Rules(Specialist? grant, IReadOnlyList<ListenerEdit> edits)
    {
        var rules = Always.Select(l => new ListenerRule(l, Intrinsic, "salon", null)).ToList();
        if (grant is null)
        {
            return rules;
        }

        if (grant.Definition.Samples is not null)
        {
            rules.Add(new(Samples, Intrinsic, "salon", null));
        }

        var defaults = grant.Definition.Listeners;
        foreach (var shared in defaults)
        {
            // An edit with all it heard withdrawn is not in effect, and the default is heard again.
            if (Named(edits, shared.Name) is not { } edit || edit.Listener is { } emptied && !Hears(emptied))
            {
                rules.Add(new(shared, Shared, null, null));
            }
            else
            {
                Add(edit);
            }
        }

        foreach (var edit in edits.Where(e => !defaults.Any(d => Same(d.Name, e.Name))))
        {
            Add(edit);
        }

        return rules;

        void Add(ListenerEdit edit)
        {
            if (edit.Listener is { } listener && Hears(listener))
            {
                rules.Add(new(listener, Local, edit.By, edit.At));
            }
        }
    }

    public static EventMatches Match(IReadOnlyList<ListenerRule> rules, SpecialistEvent happened)
    {
        // Its own task's outcome stands for what the task changed: the paths are not heard again.
        var outcomeAlone = happened.Own && happened.Assignment is not null;
        var matches = new List<ListenerMatch>();
        foreach (var rule in rules)
        {
            var listener = rule.Listener;
            var ofTask = happened.Assignment?.StartsWith("task-", StringComparison.Ordinal) == true;
            var fromHeard = listener.Origin == "any" || (listener.Origin == "own") == happened.Own;
            var assignment = happened.Assignment is { } given && listener.Assignment.Contains(given) && (!ofTask || (happened.Own && fromHeard))
                ? given
                : null;
            IReadOnlyList<string> paths = outcomeAlone || !fromHeard
                ? []
                : [.. happened.Paths.Where(p => Globs.MatchesAny(listener.Paths, p))];
            if (assignment is not null || paths.Count > 0)
            {
                matches.Add(new(rule, assignment, paths, happened.Task, happened.Revision)
                {
                    Changed = happened.Changed, Pieces = happened.Pieces, Sample = happened.Sample,
                });
            }
        }

        return new(matches, matches.Count > 0 && happened.Assignment != "task-started");
    }

    /// <summary>Why this listener may not be set on a Specialist with this grant, or null.</summary>
    public static string? SetRefusal(Specialist grant, IReadOnlyList<ListenerEdit> edits, SpecialistListener listener)
    {
        if (IntrinsicRefusal(listener.Name) is { } intrinsic)
        {
            return intrinsic;
        }

        var problems = new List<string>();
        Specialists.CheckListener(listener, grant.Definition.Reads, problems);
        if (problems.Count > 0)
        {
            return string.Join(' ', problems);
        }

        if (listener.Paths.Where(p => !InScope(p, grant)).ToList() is { Count: > 0 } outside)
        {
            return $"{Quoted(outside)} is outside what {grant.Definition.Name} concerns. A watch lies within its write territory, "
                + "its sources or the paths of its default listeners.";
        }

        var defaults = grant.Definition.Listeners;
        return !defaults.Any(d => Same(d.Name, listener.Name))
            && defaults.FirstOrDefault(d => Named(edits, d.Name) is null && SameHearing(d, listener)) is { } twin
                ? $"The default '{twin.Name}' already hears exactly this."
                : null;
    }

    public static IReadOnlyList<ListenerEdit> Set(Specialist grant, IReadOnlyList<ListenerEdit> edits, SpecialistListener listener, string by, DateTimeOffset at)
    {
        var others = edits.Where(e => !Same(e.Name, listener.Name)).ToList();
        // Setting a default to what it is gives the default back.
        if (grant.Definition.Listeners.FirstOrDefault(d => Same(d.Name, listener.Name)) is not { } shared || !SameHearing(shared, listener))
        {
            others.Add(new(listener.Name, listener, by, at));
        }

        return others;
    }

    public static string? RemoveRefusal(Specialist grant, IReadOnlyList<ListenerEdit> edits, string name)
    {
        if (IntrinsicRefusal(name) is { } intrinsic)
        {
            return intrinsic;
        }

        var edit = Named(edits, name);
        var there = edit is null ? grant.Definition.Listeners.Any(d => Same(d.Name, name)) : edit.Listener is not null;
        return there ? null : $"{grant.Definition.Name} has no listener '{name}'.";
    }

    public static IReadOnlyList<ListenerEdit> Remove(Specialist grant, IReadOnlyList<ListenerEdit> edits, string name, string by, DateTimeOffset at)
    {
        var others = edits.Where(e => !Same(e.Name, name)).ToList();
        if (grant.Definition.Listeners.FirstOrDefault(d => Same(d.Name, name)) is { } shared)
        {
            others.Add(new(shared.Name, null, by, at));
        }

        return others;
    }

    /// <summary>
    /// The edits once the grant is <paramref name="grant"/>: a path it no longer covers is withdrawn, and an edit that
    /// the defaults now say themselves is dropped, so that a promoted rule is heard once.
    /// </summary>
    public static IReadOnlyList<ListenerEdit> Rechecked(IReadOnlyList<ListenerEdit> edits, Specialist grant)
    {
        var defaults = grant.Definition.Listeners;
        var kept = new List<ListenerEdit>();
        foreach (var edit in edits)
        {
            if (edit.Listener is not { } listener)
            {
                kept.Add(edit);
                continue;
            }

            var outside = listener.Paths.Where(p => !InScope(p, grant)).ToList();
            if (outside.Count > 0)
            {
                kept.Add(edit with
                {
                    Listener = listener with { Paths = [.. listener.Paths.Except(outside)] },
                    Withdrawn = [.. edit.Withdrawn.Union(outside)],
                });
                continue;
            }

            var twin = defaults.Any(d => Same(d.Name, edit.Name))
                ? defaults.Any(d => Same(d.Name, edit.Name) && SameHearing(d, listener))
                : defaults.Any(d => SameHearing(d, listener) && Named(edits, d.Name) is null);
            if (edit.Withdrawn.Count > 0 || !twin)
            {
                kept.Add(edit);
            }
        }

        return kept;
    }

    /// <param name="committed">The committed defaults, which promotion would change.</param>
    public static IReadOnlyList<ListenerChange> Promotion(IReadOnlyList<SpecialistListener> committed, IReadOnlyList<ListenerEdit> edits) =>
        [.. edits
            // An edit with all it heard withdrawn is no removal of the default.
            .Where(e => e.Listener is null || Hears(e.Listener))
            .Select(e => new ListenerChange(e.Name, committed.FirstOrDefault(d => Same(d.Name, e.Name)), e.Listener))
            .Where(c => c.Local is { } local ? c.Shared is null ? !committed.Any(d => SameHearing(d, local)) : !SameHearing(c.Shared, local) : c.Shared is not null)];

    /// <summary>What the drafting task that promotes these changes is asked to do.</summary>
    /// <param name="path">The definition's file as it is committed: git's paths are case-sensitive, a name's case may differ.</param>
    public static string PromotionDescription(string path, IReadOnlyList<ListenerChange> changes)
    {
        var text = new StringBuilder();
        text.Append($"Promote local listener adjustments to the shared defaults. Change `listeners` in `{path}`, and nothing else.\n");
        foreach (var change in changes)
        {
            text.Append(change switch
            {
                { Local: null } => $"\n- Remove the listener `{change.Name}`.",
                { Shared: null } => $"\n- Add the listener {Json(change.Local)}.",
                _ => $"\n- Replace the listener `{change.Shared.Name}` with {Json(change.Local)}.",
            });
        }

        return text.ToString();
    }

    public static string Render(ListenerView view)
    {
        var lines = new List<string> { $"Listeners of {view.Specialist}:" };
        lines.AddRange(view.Rules.Select(Line));
        foreach (var edit in view.Edits.Where(e => e.Withdrawn.Count > 0))
        {
            lines.Add($"Withdrawn from `{edit.Name}`, being outside what the Specialist now concerns: {Quoted(edit.Withdrawn)}.");
        }

        if (view.Promotion.Count > 0)
        {
            lines.Add("Promotion would change:");
            lines.AddRange(view.Promotion.Select(c => c switch
            {
                { Local: null } => $"- remove `{c.Name}`",
                { Shared: null } => $"- add {Json(c.Local)}",
                _ => $"- replace {Json(c.Shared)} with {Json(c.Local)}",
            }));
        }

        if (view.Unable is not null)
        {
            lines.Add(view.Unable);
        }

        return string.Join('\n', lines);
    }

    public static string Line(ListenerRule rule)
    {
        var by = rule.At is { } at
            ? $", last changed by {rule.By} at {at.ToUniversalTime().ToString("yyyy-MM-dd HH:mm", System.Globalization.CultureInfo.InvariantCulture)}Z"
            : "";
        var heard = rule.Listener.Assignment.Concat(rule.Listener.Paths.Select(p => $"`{p}`"));
        return $"- {rule.Listener.Name} ({string.Join(", ", heard)}; origin {rule.Listener.Origin}): {rule.From}{by}";
    }

    private static string Json(SpecialistListener? listener) =>
        JsonSerializer.Serialize(listener, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

    private static string Quoted(IEnumerable<string> paths) => string.Join(", ", paths.Select(p => $"`{p}`"));

    private static string? IntrinsicRefusal(string name) =>
        name.StartsWith(Reserved, StringComparison.OrdinalIgnoreCase)
            ? $"'{name}' is intrinsic: every Specialist has it, and no one can remove or change it."
            : null;

    private static bool InScope(string path, Specialist grant) =>
        !string.IsNullOrWhiteSpace(path) && !SalonJson.LeavesRepository(path)
        && SpecialistGrants.Covered(path, grant.Writes.Concat(grant.Definition.Sources).Concat(grant.Definition.Listeners.SelectMany(l => l.Paths)));

    private static bool Hears(SpecialistListener listener) => listener.Assignment.Count > 0 || listener.Paths.Count > 0;

    private static bool Same(string one, string other) => string.Equals(one, other, StringComparison.OrdinalIgnoreCase);

    private static bool SameHearing(SpecialistListener one, SpecialistListener other) =>
        one.Origin == other.Origin
        && one.Assignment.ToHashSet().SetEquals(other.Assignment)
        && one.Paths.ToHashSet().SetEquals(other.Paths);

    private static ListenerEdit? Named(IReadOnlyList<ListenerEdit> edits, string name) => edits.FirstOrDefault(e => Same(e.Name, name));
}
