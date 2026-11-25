using Salon.UI;

namespace Salon.Host;

/// <summary>Reads the run folders again after each command, so the page that sent it finds what it changed.</summary>
internal sealed class FreshCommands(IRunCommands inner, FolderRunFeed feed) : IRunCommands
{
    public IReadOnlyList<string> Workflows => inner.Workflows;

    public async Task<CommandOutcome> StartAsync(string task, string workflow, long? budget) => Refreshed(await inner.StartAsync(task, workflow, budget));

    public async Task<CommandOutcome> DecideAsync(string runId, bool approve, string reason) => Refreshed(await inner.DecideAsync(runId, approve, reason));

    private CommandOutcome Refreshed(CommandOutcome outcome)
    {
        feed.Refresh();
        return outcome;
    }
}
