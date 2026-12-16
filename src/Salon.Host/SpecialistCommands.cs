using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

/// <summary>Makes a page's moves on Specialists with the engine's <see cref="SpecialistControls"/>.</summary>
public sealed class SpecialistCommands(IRepositorySource repositories, ISourceControl sourceControl, string dataFolder) : ISpecialistCommands
{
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

    public Task<CommandOutcome> PauseAsync(string repository, string specialist) => MoveAsync(repository, (controls, opened) =>
        Said(controls.Pause(opened, specialist), moved => $"{moved} is paused. Running tasks go on."));

    public Task<CommandOutcome> ResumeAsync(string repository, string specialist) => MoveAsync(repository, (controls, opened) =>
        Said(controls.Resume(opened, specialist), moved => $"{moved} is resumed."));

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
        return (new SpecialistControls(dataFolder, listed.Key), PlanLandings.Open(listed.Path, sourceControl));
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
