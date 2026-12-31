using Salon.Core;
using Salon.UI;

namespace Salon.Mock;

/// <summary>
/// What a made-up Specialist holds for the person's moves. Its standing and what each move refuses are the real
/// rules of <see cref="SpecialistGrants"/>, <see cref="SpecialistControlState"/> and <see cref="SpecialistListening"/>.
/// </summary>
internal sealed class MockOperated(string node, string name, Specialist committed)
{
    public string Node { get; } = node;

    public string Name { get; } = name;

    /// <summary>What is committed now. A scene may change it, as a landing on another machine would.</summary>
    public Specialist Committed { get; set; } = committed;

    public Specialist? Accepted { get; set; }

    public bool Active { get; set; }

    public bool Paused { get; set; }

    public bool Archived { get; set; }

    /// <summary>The fingerprint of the difference the person declined.</summary>
    public string? Declined { get; set; }

    public SpecialistWork Running { get; set; } = new(false, []);

    public List<ListenerEdit> Edits { get; set; } = [];

    /// <summary>What a preview finds for an active Specialist, one line for each reason.</summary>
    public IReadOnlyList<string> Found { get; init; } = [];

    /// <summary>What is wrong with <see cref="Committed"/>; where anything is, it is as broken as a committed one.</summary>
    public IReadOnlyList<string> Problems { get; init; } = [];

    /// <summary>Done once, just before the next move that asks for confirmation: what happens meanwhile, as a race.</summary>
    public Action<MockOperated>? Meanwhile { get; set; }

    public SpecialistActivation Record => SpecialistGrants.Reduced(
        new SpecialistActivation(Name, Active, Accepted, Declined)
        {
            Paused = Paused,
            Archived = Archived,
            Edits = Edits,
        },
        Sound);

    public SpecialistStanding Standing => SpecialistGrants.Standing(Name, Record, Sound, Problems);

    private Specialist? Sound => Problems.Count == 0 ? Committed : null;

    public SpecialistControlState State => SpecialistControlState.Of(Standing, Running);

    public SpecialistPhase Phase => Archived ? SpecialistPhase.Archived
        : Standing.CannotRun() is not null ? SpecialistPhase.NotHolding
        : !Active ? SpecialistPhase.Inactive : Paused ? SpecialistPhase.Paused : SpecialistPhase.Active;

    /// <summary>Runs what was to happen meanwhile, if it has not.</summary>
    public void Race()
    {
        var meanwhile = Meanwhile;
        Meanwhile = null;
        meanwhile?.Invoke(this);
    }
}

public sealed partial class MockWorld
{
    private readonly Dictionary<(string Repository, string Name), MockOperated> _operated = [];

    internal void Operate(string repository, MockOperated operated) => _operated[(repository, operated.Name)] = operated;

    private MockOperated? Operated(string repository, string name) =>
        _operated.FirstOrDefault(o => o.Key.Repository == repository && string.Equals(o.Key.Name, name, StringComparison.OrdinalIgnoreCase)).Value;

    public Task<(SpecialistControlState? State, string? Problem)> LookAsync(string repository, string specialist)
    {
        lock (_gate)
        {
            return Task.FromResult(Operated(repository, specialist) is { } held
                ? ((SpecialistControlState?)held.State, (string?)null)
                : (null, $"No Specialist '{specialist}' is listed."));
        }
    }

    public Task<(ListenerView? View, string? Problem)> ListenersAsync(string repository, string specialist)
    {
        lock (_gate)
        {
            return Task.FromResult(Operated(repository, specialist) is { } held
                ? ((ListenerView?)Listeners(held), (string?)null)
                : (null, $"No Specialist '{specialist}' is listed."));
        }
    }

    private static ListenerView Listeners(MockOperated held)
    {
        var standing = held.Standing;
        var unable = standing.Effective is not null ? null
            : !standing.Active ? $"{standing.Name} is not active on this machine, so it hears nothing and its listeners cannot be changed."
            : standing.CannotRun();
        var edits = held.Record.Edits;
        return new(standing.Name, SpecialistListening.Rules(standing.Effective, edits), edits, SpecialistListening.Promotion(held.Committed.Definition.Listeners, edits), unable);
    }

    public Task<CommandOutcome> RetryTurnAsync(string repository, string specialist) => Do(() =>
    {
        var node = WorldView.SpecialistNodeId(repository, specialist);
        if (!_specialists.TryGetValue(node, out var picture))
        {
            return new CommandOutcome(false, $"No Specialist '{specialist}' is listed.");
        }

        if (!picture.TurnFailed)
        {
            return new CommandOutcome(false, $"The last turn of {specialist} did not fail, so there is nothing to retry.");
        }

        Redraw(repository, picture with { Problem = null, TurnFailed = false, Turning = true });
        return new CommandOutcome(true, $"{specialist} takes its turn again.");
    });

    public Task<CommandOutcome> PauseAsync(string repository, string specialist) =>
        Move(repository, specialist, state => state.Pause, held => held.Paused = true, "is paused. Its tasks stop at their next safe point.");

    public Task<CommandOutcome> ResumeAsync(string repository, string specialist) =>
        Move(repository, specialist, state => state.Resume, held => held.Paused = false, "is resumed.");

    public Task<CommandOutcome> AbortAsync(string repository, string specialist) =>
        Move(repository, specialist, state => state.Standing.Paused ? null : state.Pause, held => held.Paused = true, "is paused.");

    public Task<CommandOutcome> RescanAsync(string repository, string specialist) =>
        Move(repository, specialist, state => state.Rescan, _ => { }, "is rescanned.");

    public Task<CommandOutcome> ArchiveAsync(string repository, string specialist) =>
        Move(repository, specialist, state => state.Archive, held => (held.Archived, held.Active) = (true, false), "is archived.", races: true);

    private Task<CommandOutcome> Move(
        string repository, string specialist, Func<SpecialistControlState, string?> refuse, Action<MockOperated> change, string done, bool races = false) => Do(() =>
    {
        if (Operated(repository, specialist) is not { } held)
        {
            return new CommandOutcome(false, $"No Specialist '{specialist}' is listed.");
        }

        if (races)
        {
            held.Race();
        }

        if (refuse(held.State) is { } why)
        {
            return new CommandOutcome(false, why);
        }

        // Archived and paused are kept as the record has them, so that what the page draws is what the engine's rules say.
        var accepted = held.Record.Accepted;
        change(held);
        held.Accepted = accepted;
        Draw(repository, held);
        return new CommandOutcome(true, $"{held.Name} {done}");
    });

    public Task<CommandOutcome> ActivateAsync(string repository, string specialist, SpecialistDifference shown) => Decide(repository, specialist, shown, activating: true, accept: true);

    public Task<CommandOutcome> ConfirmAsync(string repository, string specialist, SpecialistDifference shown) => Decide(repository, specialist, shown, activating: false, accept: true);

    public Task<CommandOutcome> DeclineAsync(string repository, string specialist, SpecialistDifference shown) => Decide(repository, specialist, shown, activating: false, accept: false);

    private Task<CommandOutcome> Decide(string repository, string specialist, SpecialistDifference shown, bool activating, bool accept) => Do(() =>
    {
        if (Operated(repository, specialist) is not { } held)
        {
            return new CommandOutcome(false, $"No Specialist '{specialist}' is listed.");
        }

        held.Race();
        var standing = held.Standing;
        var refusal = standing.Archived ? $"{standing.Name} is archived on this machine."
            : standing.Active == activating ? $"{standing.Name} is {(activating ? "already" : "not")} active on this machine."
            : standing.Difference is null ? $"{standing.Name} has nothing to accept or decline."
            : standing.Difference.Fingerprint != shown.Fingerprint ? $"{standing.Name} has changed since it was shown. Look at the new difference."
            : null;
        if (refusal is not null)
        {
            return new CommandOutcome(false, refusal);
        }

        var difference = standing.Difference!;
        held.Active = true;
        held.Accepted = accept ? difference.To : difference.From;
        held.Declined = accept ? null : difference.Fingerprint;
        Draw(repository, held);
        return new CommandOutcome(true, activating ? $"{held.Name} is activated on this machine."
            : accept ? $"{held.Name} definition updated."
            : $"{held.Name} definition update declined. Anything already withdrawn stays withdrawn.");
    });

    public Task<CommandOutcome> SetListenerAsync(string repository, string specialist, SpecialistListener listener) => Do(() =>
    {
        if (Operated(repository, specialist) is not { } held)
        {
            return new CommandOutcome(false, $"No Specialist '{specialist}' is listed.");
        }

        var standing = held.Standing;
        var refusal = standing.Effective is { } grant ? SpecialistListening.SetRefusal(grant, held.Edits, listener) : Listeners(held).Unable;
        if (refusal is not null)
        {
            return new CommandOutcome(false, refusal);
        }

        held.Edits = [.. SpecialistListening.Set(standing.Effective!, held.Edits, listener, SpecialistListening.Person, Now)];
        return new CommandOutcome(true, $"{listener.Name} is set on this machine.");
    });

    public Task<CommandOutcome> RemoveListenerAsync(string repository, string specialist, string listener) => Do(() =>
    {
        if (Operated(repository, specialist) is not { } held)
        {
            return new CommandOutcome(false, $"No Specialist '{specialist}' is listed.");
        }

        var standing = held.Standing;
        var refusal = standing.Effective is { } grant ? SpecialistListening.RemoveRefusal(grant, held.Edits, listener)
            : listener.Contains(':') ? $"'{listener}' is intrinsic or no listener's name: it cannot be removed or changed."
            : Listeners(held).Unable;
        if (refusal is not null)
        {
            return new CommandOutcome(false, refusal);
        }

        held.Edits = [.. SpecialistListening.Remove(standing.Effective!, held.Edits, listener, SpecialistListening.Person, Now)];
        return new CommandOutcome(true, $"{listener} is removed on this machine.");
    });

    public Task<CommandOutcome> PromoteAsync(string repository, string specialist, IReadOnlyList<string> listeners) => Do(() =>
    {
        if (Operated(repository, specialist) is not { } held)
        {
            return new CommandOutcome(false, $"No Specialist '{specialist}' is listed.");
        }

        var changes = SpecialistListening.Promotion(held.Committed.Definition.Listeners, held.Record.Edits);
        var unknown = listeners.Where(l => !changes.Any(c => string.Equals(c.Name, l, StringComparison.OrdinalIgnoreCase))).ToList();
        return listeners.Count == 0 || unknown.Count > 0
            ? new CommandOutcome(false, listeners.Count == 0 ? "Name the listeners to promote." : $"Promotion would change nothing for: {string.Join(", ", unknown)}.")
            : StartAsync(repository, SpecialistListening.PromotionDescription(held.Committed.Path, changes), SpecialistDrafting.Workflow, 0).Result;
    });

    public Task<(IReadOnlyList<string> Lines, string? Problem)> PreviewAsync(string repository, string specialist, string? since)
    {
        lock (_gate)
        {
            if (Operated(repository, specialist) is not { } held)
            {
                return Task.FromResult<(IReadOnlyList<string>, string?)>(([], $"No Specialist '{specialist}' is listed."));
            }

            var standing = held.Standing;
            return Task.FromResult<(IReadOnlyList<string>, string?)>(standing.Effective is null && string.IsNullOrWhiteSpace(since)
                ? ([], standing.Archived ? $"{standing.Name} is archived." : "Name a commit to look from: nothing has been looked at before activation.")
                : (held.Found, null));
        }
    }

    /// <summary>Draws the Specialist as its standing now is, in its column and on the plane.</summary>
    private void Draw(string repository, MockOperated held)
    {
        if (_specialists.TryGetValue(held.Node, out var picture))
        {
            Redraw(repository, picture with
            {
                Phase = held.Phase,
                Why = held.Phase switch
                {
                    SpecialistPhase.Inactive => "Not activated on this machine. It takes no turn, dispatches nothing and spends nothing.",
                    SpecialistPhase.Paused => "Paused. It takes no new turn and dispatches nothing. Its tasks stop at their next safe point.",
                    SpecialistPhase.Archived => "Archived on this machine. It takes no turn and dispatches nothing.",
                    SpecialistPhase.NotHolding => held.Standing.CannotRun()!,
                    _ => "",
                },
            });
        }
    }

    /// <summary>Puts the picture, and the node made from it, in place of those there were.</summary>
    private void Redraw(string repository, SpecialistPicture picture)
    {
        var node = WorldView.SpecialistNode(repository, picture);
        _specialists[node.Id] = picture;
        _extras[_extras.FindIndex(n => n.Id == node.Id)] = node with { ChangedAt = Now };
        if (node.MayBeTalkedTo)
        {
            _talkable.Add(node.Id);
        }
        else
        {
            _talkable.Remove(node.Id);
        }
    }
}
