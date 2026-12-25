using Salon.Core;
using Salon.Providers;
using Salon.SourceControl;

namespace Salon.Engine;

/// <summary>An edit of a Specialist's listeners: why it was refused, or null, and how they stand after it.</summary>
public sealed record ListenerMove(string? Refusal, ListenerView View);

/// <summary>
/// The listeners of the Specialists as they stand on this machine: the committed defaults and the edits kept with each
/// activation. An edit holds at once and is never committed. The person's moves are <see cref="Inspect"/>,
/// <see cref="Set"/>, <see cref="Remove"/> and <see cref="Promotion"/>; agents reach the same through their tool.
/// </summary>
public sealed class SpecialistListeners(string dataFolder, TimeProvider time)
{
    private readonly SpecialistActivations _activations = new(dataFolder);

    public ListenerView Inspect(IRepository repository, string name) =>
        _activations.Holding(repository, name, (standing, record, committed) => ((SpecialistActivation?)null, View(standing, record, committed)));

    /// <param name="by">Who asks: <see cref="SpecialistListening.Person"/>, <see cref="SpecialistListening.Desk"/> or the Specialist.</param>
    public ListenerMove Set(IRepository repository, string name, string by, SpecialistListener listener) =>
        Edit(
            repository, name, listener.Name,
            (grant, edits) => SpecialistListening.SetRefusal(grant, edits, listener),
            (grant, edits) => SpecialistListening.Set(grant, edits, listener, by, time.GetUtcNow()));

    public ListenerMove Remove(IRepository repository, string name, string by, string listener) =>
        Edit(
            repository, name, listener,
            (grant, edits) => SpecialistListening.RemoveRefusal(grant, edits, listener),
            (grant, edits) => SpecialistListening.Remove(grant, edits, listener, by, time.GetUtcNow()));

    /// <summary>The rules that hear an event. Nothing is heard by a Specialist that nothing may run on.</summary>
    public EventMatches Match(IRepository repository, string name, SpecialistEvent happened)
    {
        var view = Inspect(repository, name);
        return view.Unable is null ? SpecialistListening.Match(view.Rules, happened) : new([], false);
    }

    /// <summary>
    /// What a task of the drafting workflow is to be asked, so that the named edits become shared defaults; or why
    /// there is nothing to ask. The edits stay here until the landed defaults say the same.
    /// </summary>
    public (string? Description, string? Refusal) Promotion(IRepository repository, string name, IReadOnlyList<string> listeners) =>
        Promotion(repository, name, listeners, out _);

    /// <param name="definition">The definition's file as it is committed, which the task changes; null where there is none.</param>
    public (string? Description, string? Refusal) Promotion(IRepository repository, string name, IReadOnlyList<string> listeners, out string? definition)
    {
        var (view, path) = _activations.Holding(
            repository, name, (standing, record, committed) => ((SpecialistActivation?)null, (View(standing, record, committed), committed?.Path)));
        definition = path;
        if (view.Unable is not null || path is null)
        {
            return (null, view.Unable ?? $"{view.Specialist} has no committed definition.");
        }

        if (listeners.Count == 0)
        {
            return (null, "Name the listeners to promote.");
        }

        var unknown = listeners.Where(l => !view.Promotion.Any(c => string.Equals(c.Name, l, StringComparison.OrdinalIgnoreCase))).ToList();
        return unknown.Count > 0
            ? (null, $"Promotion would change nothing for: {string.Join(", ", unknown)}.")
            : (SpecialistListening.PromotionDescription(
                path, [.. view.Promotion.Where(c => listeners.Contains(c.Name, StringComparer.OrdinalIgnoreCase))]), null);
    }

    /// <summary>
    /// The inspecting and editing of one call of an agent's tool: the action, the Specialist, the listener's name, its
    /// assignment events and paths a line each, and its origin.
    /// </summary>
    internal ToolCallResult Call(IRepository repository, string name, string by, IReadOnlyList<string> select)
    {
        static ToolCallResult Refused(string why) => new($"Refused: {why}", null, Refused: true);
        static string[] Lines(string given) => given.Split('\n', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        ListenerMove move;
        switch (select[0])
        {
            case "list":
                return new ToolCallResult(SpecialistListening.Render(Inspect(repository, name)), 0);
            case "set":
                var origin = select[5].Trim();
                move = Set(repository, name, by, new SpecialistListener
                {
                    Name = select[2].Trim(),
                    Assignment = Lines(select[3]),
                    Paths = Lines(select[4]),
                    Origin = origin.Length == 0 ? "any" : origin,
                });
                break;
            case "remove":
                move = Remove(repository, name, by, select[2].Trim());
                break;
            default:
                return Refused("That is not how this tool is called.");
        }

        return move.Refusal is { } why ? Refused(why) : new ToolCallResult($"Done, on this machine.\n{SpecialistListening.Render(move.View)}", 0);
    }

    private ListenerMove Edit(
        IRepository repository, string name, string listener,
        Func<Specialist, IReadOnlyList<ListenerEdit>, string?> refuse,
        Func<Specialist, IReadOnlyList<ListenerEdit>, IReadOnlyList<ListenerEdit>> change) =>
        _activations.Holding(repository, name, (standing, record, committed) =>
        {
            var view = View(standing, record, committed);
            // An intrinsic listener is refused as that, whether or not anything may run.
            var refusal = standing.Effective is { } held ? refuse(held, record!.Edits)
                : listener.Contains(':') ? $"'{listener}' is intrinsic or no listener's name: it cannot be removed or changed."
                : view.Unable;
            if (refusal is not null)
            {
                return ((SpecialistActivation?)null, new ListenerMove(refusal, view));
            }

            var next = record! with { Edits = change(standing.Effective!, record.Edits) };
            return (next, new ListenerMove(null, View(standing, next, committed)));
        });

    private static ListenerView View(SpecialistStanding standing, SpecialistActivation? record, Specialist? committed)
    {
        var edits = record?.Edits ?? [];
        var unable = standing.Effective is not null ? null
            : !standing.Active ? $"{standing.Name} is not active on this machine, so it hears nothing and its listeners cannot be changed."
            : standing.CannotRun();
        return new(
            standing.Name, SpecialistListening.Rules(standing.Effective, edits), edits,
            committed is null ? [] : SpecialistListening.Promotion(committed.Definition.Listeners, edits), unable);
    }
}
