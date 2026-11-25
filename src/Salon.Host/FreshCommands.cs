using Salon.UI;

namespace Salon.Host;

/// <summary>Reads the list and the task folders again after each command, so the page that sent it finds what it changed.</summary>
internal sealed class FreshCommands(ITaskCommands inner, FolderTaskFeed feed) : ITaskCommands
{
    public IReadOnlyList<string> Workflows(string repository) => inner.Workflows(repository);

    public async Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) =>
        Refreshed(await inner.StartAsync(repository, description, workflow, budget));

    public async Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason) =>
        Refreshed(await inner.DecideAsync(repository, taskId, approve, reason));

    public async Task<CommandOutcome> AddRepositoryAsync(string path) => Refreshed(await inner.AddRepositoryAsync(path));

    public async Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Refreshed(await inner.RemoveRepositoryAsync(repository));

    public Task<CommandOutcome> SendAsync(string nodeId, string text) => inner.SendAsync(nodeId, text);

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => inner.AnswerAsync(nodeId, itemId, option, text);

    private CommandOutcome Refreshed(CommandOutcome outcome)
    {
        feed.Refresh();
        return outcome;
    }
}
