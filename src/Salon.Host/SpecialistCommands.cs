using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

/// <summary>Makes a page's moves on Specialists with the engine's <see cref="SpecialistControls"/>.</summary>
/// <param name="tasks">Starts the drafting task of a promotion; null where the server starts none.</param>
/// <param name="turns">Gives a Specialist its turn again; null where the server gives none.</param>
public sealed class SpecialistCommands(
<<<<<<< 74543a512f9430820ec5918dbb01057affc07f8d
    IRepositorySource repositories, ISourceControl sourceControl, string dataFolder, TimeProvider time, SpendingLimitFactory spending, Func<ITaskCommands?>? tasks, Func<IPlanCommands?>? turns, PauseMovesFactory moves) : ISpecialistCommands
=======
    IRepositorySource repositories, ISourceControl sourceControl, string dataFolder, TimeProvider time, SpendingLimitFactory spending, LandedWork landedWork,
    Func<ITaskCommands?>? tasks, Func<IPlanCommands?>? turns) : ISpecialistCommands
>>>>>>> 14b74929cef18dc3d437c1f899664db62ad99be4
{
    public async Task<CommandOutcome> RetryTurnAsync(string repository, string specialist)
    {
        if (repositories.Read().All(r => r.Key != repository))
        {
            return new CommandOutcome(false, $"No repository '{repository}' is listed.");
        }

        ConversationState state;
        try
        {
            state = await Task.Run(() => ConversationHost.Read(SpecialistRoom.Folder(dataFolder, repository, specialist)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
            return new CommandOutcome(false, $"The conversation of {specialist} could not be read: {e.Message}");
        }

        if (state.OpenTurn is not null || state.LastProblem is null)
        {
            return new CommandOutcome(false, $"The last turn of {specialist} did not fail, so there is nothing to retry.");
        }

        if (SpecialistTurnLine.HeldUntil(state, time.GetUtcNow()) is { } until)
        {
            return new CommandOutcome(false, $"{specialist} is held at the provider's usage limit {until}.");
        }

        // The detached command answers before the turn starts, so a turn the engine would hold back is refused here, as the engine words it.
        var held = await Task.Run(() =>
        {
            try
            {
                var (_, opened) = Open(repository);
                var root = repositories.Read().First(r => r.Key == repository).Path;
                return spending.Listed(dataFolder, repository, root).NewWorkRefusal(ConfigLoader.Load(opened.MainRootFolder), specialist);
            }
            catch (Exception e)
            {
                return e.Message;
            }
        });
        if (held is not null)
        {
            return new CommandOutcome(false, SpecialistTurnLine.Reason(held));
        }

        if (turns?.Invoke() is not { } giving)
        {
            return new CommandOutcome(false, "This server cannot give a Specialist a turn.");
        }

        var given = await giving.SpecialistRetryAsync(repository, specialist);
        return given.Done ? new CommandOutcome(true, $"{specialist} takes its turn again.") : new CommandOutcome(false, SpecialistTurnLine.Reason(given.Message));
    }

    public Task<(ListenerView? View, string? Problem)> ListenersAsync(string repository, string specialist) => Task.Run(() =>
    {
        try
        {
            var (_, opened) = Open(repository);
            return ((ListenerView?)new SpecialistListeners(dataFolder, time).Inspect(opened, specialist), (string?)null);
        }
        catch (Exception e)
        {
            return (null, e.Message);
        }
    });

    public Task<CommandOutcome> ActivateAsync(string repository, string specialist, SpecialistDifference shown) => Moved(
        repository, (opened) => new SpecialistActivations(dataFolder).Activate(opened, specialist, shown), moved => $"{moved} is activated on this machine.");

    public Task<CommandOutcome> ConfirmAsync(string repository, string specialist, SpecialistDifference shown) => Moved(
        repository, (opened) => new SpecialistActivations(dataFolder).Confirm(opened, specialist, shown), moved => $"{moved} now holds what was shown.");

    public Task<CommandOutcome> DeclineAsync(string repository, string specialist, SpecialistDifference shown) => Moved(
        repository, (opened) => new SpecialistActivations(dataFolder).Decline(opened, specialist, shown), moved => $"What was shown for {moved} is declined. What was withdrawn stays withdrawn.");

    public Task<CommandOutcome> SetListenerAsync(string repository, string specialist, SpecialistListener listener) => MoveAsync(repository, (_, opened) =>
        Listened(new SpecialistListeners(dataFolder, time).Set(opened, specialist, SpecialistListening.Person, listener), $"{listener.Name} is set on this machine."));

    public Task<CommandOutcome> RemoveListenerAsync(string repository, string specialist, string listener) => MoveAsync(repository, (_, opened) =>
        Listened(new SpecialistListeners(dataFolder, time).Remove(opened, specialist, SpecialistListening.Person, listener), $"{listener} is removed on this machine."));

    public async Task<CommandOutcome> PromoteAsync(string repository, string specialist, IReadOnlyList<string> listeners)
    {
        var (description, refusal) = await Task.Run(() =>
        {
            try
            {
                var (_, opened) = Open(repository);
                return new SpecialistListeners(dataFolder, time).Promotion(opened, specialist, listeners);
            }
            catch (Exception e)
            {
                return ((string?)null, (string?)e.Message);
            }
        });
        if (description is null)
        {
            return new CommandOutcome(false, refusal!);
        }

        return tasks?.Invoke() is { } starting
            ? await starting.StartAsync(repository, description, SpecialistDrafting.Workflow, 0)
            : new CommandOutcome(false, "This server cannot start the definition workflow.");
    }

    public Task<(IReadOnlyList<string> Lines, string? Problem)> PreviewAsync(string repository, string specialist, string? since) => Task.Run(() =>
    {
        try
        {
            var (_, opened) = Open(repository);
            var scan = new SpecialistEvents(dataFolder, landedWork).Preview(opened, specialist, string.IsNullOrWhiteSpace(since) ? null : since.Trim());
            IReadOnlyList<string> lines = [.. scan.Reasons.Select(Describe)];
            return (lines, scan.Unable ?? scan.NeedsBaseline);
        }
        catch (Exception e)
        {
            return ((IReadOnlyList<string>)[], e.Message);
        }
    });

    private static string Describe(SpecialistReason reason) => string.Join("; ", reason.Matches.Select(m =>
        $"{m.Rule.Listener.Name}: {string.Join(", ", m.Paths.Prepend(m.Assignment ?? "").Where(h => h.Length > 0))}"
        + (m.Task is { } task ? $" (task {task})" : "") + (m.Revision is { Length: > 0 } revision ? $" at {revision[..Math.Min(8, revision.Length)]}" : "")));

    private static CommandOutcome Listened(ListenerMove move, string done) => move.Refusal is { } why ? new(false, why) : new(true, done);

    private Task<CommandOutcome> Moved(string repository, Func<IRepository, SpecialistMove> move, Func<string, string> done) =>
        MoveAsync(repository, (_, opened) => Said(move(opened), done));

    public Task<(SpecialistControlState? State, string? Problem)> LookAsync(string repository, string specialist) => Task.Run(() =>
    {
        try
        {
            var (controls, opened) = Open(repository);
            return ((SpecialistControlState?)controls.Look(opened, specialist), (string?)null);
        }
        catch (Exception e)
        {
            return (null, e.Message);
        }
    });

    public Task<CommandOutcome> PauseAsync(string repository, string specialist) => PausingAsync(repository, specialist,
        (pausing, node) => Task.FromResult(pausing.Pause(node)));

    public Task<CommandOutcome> ResumeAsync(string repository, string specialist) => PausingAsync(repository, specialist,
        (pausing, node) => pausing.ResumeAsync(node, async task =>
        {
            if (turns?.Invoke() is not { } resuming)
            {
                return (false, "this server cannot resume a task.");
            }

            var outcome = await resuming.ResumeTaskAsync(repository, task);
            return (outcome.Done, outcome.Message);
        }));

    private Task<CommandOutcome> PausingAsync(string repository, string specialist, Func<PauseMoves, PauseNode, Task<PauseMove>> move) => Task.Run(async () =>
    {
        try
        {
            var (_, opened) = Open(repository);
            var made = await move(moves.For(dataFolder, opened, repository), PauseNode.Specialist(specialist));
            return made.Refusal is { } why
                ? new CommandOutcome(false, why)
                : new CommandOutcome(!made.Failed, string.Join(' ', made.Lines));
        }
        catch (Exception e)
        {
            return new CommandOutcome(false, e.Message);
        }
    });

    public Task<CommandOutcome> ArchiveAsync(string repository, string specialist) => MoveAsync(repository, (controls, opened) =>
        Said(controls.Archive(opened, specialist), moved => $"{moved} is archived."));

    public Task<CommandOutcome> RescanAsync(string repository, string specialist) => MoveAsync(repository, (controls, opened) =>
    {
        var (refusal, scan) = controls.Rescan(opened, specialist);
        return (refusal ?? scan!.Unable) is { } why
            ? new CommandOutcome(false, why)
            : new CommandOutcome(true, $"{specialist} is rescanned.");
    });

    private static CommandOutcome Said(SpecialistMove move, Func<string, string> done) =>
        move.Refusal is { } why ? new(false, why) : new(true, done(move.Standing.Name));

    private (SpecialistControls Controls, IRepository Repository) Open(string repository)
    {
        var listed = repositories.Read().FirstOrDefault(r => r.Key == repository)
            ?? throw new InvalidOperationException($"No repository '{repository}' is listed.");
        return (new SpecialistControls(dataFolder, listed.Key, landedWork), PlanLandings.Open(listed.Path, sourceControl));
    }

    /// <summary>Makes the move off the caller's thread. What goes wrong is answered, not thrown.</summary>
    private Task<CommandOutcome> MoveAsync(string repository, Func<SpecialistControls, IRepository, CommandOutcome> move) => Task.Run(() =>
    {
        try
        {
            var (controls, opened) = Open(repository);
            return move(controls, opened);
        }
        catch (Exception e)
        {
            return new CommandOutcome(false, e.Message);
        }
    });
}
