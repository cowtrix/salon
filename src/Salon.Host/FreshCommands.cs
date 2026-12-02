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

    public async Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0) =>
        Refreshed(await inner.InterveneAsync(repository, taskId, what, note, tokens));

    public async Task<CommandOutcome> RetryAfterAsync(string repository, string taskId, string after, string note = "") =>
        Refreshed(await inner.RetryAfterAsync(repository, taskId, after, note));

    public async Task<CommandOutcome> AnswerQuestionAsync(string repository, string taskId, long question, string text, string? option = null, bool withdraw = false) =>
        Refreshed(await inner.AnswerQuestionAsync(repository, taskId, question, text, option, withdraw));

    public async Task<CommandOutcome> AddRepositoryAsync(string path) => Refreshed(await inner.AddRepositoryAsync(path));

    public async Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Refreshed(await inner.RemoveRepositoryAsync(repository));

    public Task<CommandOutcome> SendAsync(string nodeId, string text) => inner.SendAsync(nodeId, text);

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => inner.AnswerAsync(nodeId, itemId, option, text);

    public async Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archive)
    {
        if (feed.Find(repository, taskId) is not { } task)
        {
            return new CommandOutcome(false, $"There is no task '{taskId}' in a repository '{repository}'.");
        }

        return archive && !ITaskCommands.MayArchive(task)
            ? new CommandOutcome(false, "A task that is running cannot be archived.")
            : Refreshed(await inner.ArchiveAsync(repository, taskId, archive));
    }

    private CommandOutcome Refreshed(CommandOutcome outcome)
    {
        feed.Refresh();
        return outcome;
    }
}
