using Salon.UI;

namespace Salon.Host;

/// <summary>Reads the list and the run folders again after each command, so the page that sent it finds what it changed.</summary>
internal sealed class FreshCommands(IRunCommands inner, FolderRunFeed feed) : IRunCommands
{
    public IReadOnlyList<string> Workflows(string repository) => inner.Workflows(repository);

    public async Task<CommandOutcome> StartAsync(string repository, string task, string workflow, long? budget) =>
        Refreshed(await inner.StartAsync(repository, task, workflow, budget));

    public async Task<CommandOutcome> DecideAsync(string repository, string runId, bool approve, string reason) =>
        Refreshed(await inner.DecideAsync(repository, runId, approve, reason));

    public async Task<CommandOutcome> AddRepositoryAsync(string path) => Refreshed(await inner.AddRepositoryAsync(path));

    public async Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Refreshed(await inner.RemoveRepositoryAsync(repository));

    private CommandOutcome Refreshed(CommandOutcome outcome)
    {
        feed.Refresh();
        return outcome;
    }
}
