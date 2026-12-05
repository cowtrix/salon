using Salon.UI;

namespace Salon.Host;

/// <summary>Holds the workflows a task in each listed repository may be started with, as the commands last gave them.</summary>
internal sealed class WorkflowFeed(ITaskFeed tasks, ITaskCommands commands, ILogger<WorkflowFeed>? logger = null) : HeldFeed(tasks, logger)
{
    private volatile IReadOnlyDictionary<(string Key, string Path), IReadOnlyList<string>> _held = new Dictionary<(string, string), IReadOnlyList<string>>();

    /// <summary>None for a repository that has not been read yet.</summary>
    public IReadOnlyList<string> Of(string repository) =>
        Tasks.Repositories.FirstOrDefault(r => r.Key == repository) is { } found ? _held.GetValueOrDefault((found.Key, found.Path)) ?? [] : [];

    protected override bool Read(IReadOnlyList<RepositoryView> listed)
    {
        var before = _held;
        var next = new Dictionary<(string, string), IReadOnlyList<string>>();
        var changed = false;
        foreach (var repository in listed)
        {
            var place = (repository.Key, repository.Path);
            var last = before.GetValueOrDefault(place);
            try
            {
                var read = commands.Workflows(repository.Key);
                var same = last is not null && last.SequenceEqual(read);
                next[place] = same ? last! : [.. read];
                changed |= !same;
            }
            // A folder that cannot be listed leaves the last reading of it standing, and the others are read.
            catch (Exception e) when (e is not OperationCanceledException)
            {
                Logger?.LogWarning(e, "The workflows of {Path} could not be listed.", repository.Path);
                if (last is not null)
                {
                    next[place] = last;
                }
            }
        }

        changed |= before.Keys.Any(place => !next.ContainsKey(place));
        _held = next;
        return changed;
    }
}
