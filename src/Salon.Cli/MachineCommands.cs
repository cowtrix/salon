using Salon.Engine;
using Salon.UI;

namespace Salon.Cli;

/// <summary>
/// Carries out a page's commands for whichever listed repository it names. A task is started and decided by a
/// <see cref="TaskLauncher"/> for that repository. Without a <paramref name="list"/> the repositories cannot be
/// changed, and without an <paramref name="archive"/> no task can be archived.
/// </summary>
internal sealed class MachineCommands(IRepositorySource source, RepositoryList? list, string fileName, IReadOnlyList<string> leading, ArchivedTasks? archive = null) : ITaskCommands
{
    public IReadOnlyList<string> Workflows(string repository) =>
        Launcher(repository, out _) is { } launcher ? launcher.Workflows : [];

    public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.StartAsync(description, workflow, budget)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.DecideAsync(taskId, approve, reason)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> InterveneAsync(string repository, string taskId, Intervention what, string note = "", long tokens = 0) =>
        Launcher(repository, out var why) is { } launcher
            ? launcher.InterveneAsync(taskId, what, note, tokens)
            : Task.FromResult(new CommandOutcome(false, why));

    public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(Change(repositories =>
    {
        path = path.Trim();
        if (!Path.IsPathFullyQualified(path))
        {
            return new CommandOutcome(false, "Give the whole path of a folder in the repository.");
        }

        repositories.Add(path);
        return new CommandOutcome(true, "");
    }));

    public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(Change(repositories =>
        repositories.Read().Any(r => r.Key == repository) && repositories.Remove(repository) is not null
            ? new CommandOutcome(true, "")
            : new CommandOutcome(false, $"No repository '{repository}' is listed.")));

    public Task<CommandOutcome> SendAsync(string nodeId, string text) =>
        Task.FromResult(new CommandOutcome(false, "Nothing here can be talked to yet."));

    public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) =>
        Task.FromResult(new CommandOutcome(false, "Nothing here can be talked to yet."));

    public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archived)
    {
        if (archive is null)
        {
            return Task.FromResult(new CommandOutcome(false, "This server keeps no archive."));
        }

        try
        {
            if (source.Read().FirstOrDefault(r => r.Key == repository) is not { } listed)
            {
                return Task.FromResult(new CommandOutcome(false, $"No repository '{repository}' is listed."));
            }

            archive.Set(listed.Path, taskId, archived);
            return Task.FromResult(new CommandOutcome(true, ""));
        }
        catch (Exception e) when (e is RepositoryListException or ArchivedTasksException)
        {
            return Task.FromResult(new CommandOutcome(false, e.Message));
        }
    }

    private CommandOutcome Change(Func<RepositoryList, CommandOutcome> change)
    {
        if (list is null)
        {
            return new CommandOutcome(false, "This server was given its repositories when it started, and they cannot be changed.");
        }

        try
        {
            return change(list);
        }
        catch (RepositoryListException e)
        {
            return new CommandOutcome(false, e.Message);
        }
    }

    private TaskLauncher? Launcher(string repository, out string why)
    {
        try
        {
            if (source.Read().FirstOrDefault(r => r.Key == repository) is { } listed)
            {
                why = "";
                return new TaskLauncher(listed.Path, fileName, leading);
            }

            why = $"No repository '{repository}' is listed.";
        }
        catch (RepositoryListException e)
        {
            why = e.Message;
        }

        return null;
    }
}
