using Salon.Engine;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host;

/// <summary>Allows a listed repository more than its limit, in the machine's record of what was allowed.</summary>
/// <param name="allowed">Asks for the record to be read again; it must not wait for that.</param>
internal sealed class SpendingCommands(ITaskFeed tasks, string dataFolder, ISourceControl sourceControl, TimeProvider time, Action? allowed = null) : ISpendingCommands
{
    public Task<string?> AllowAsync(string repository, long tokens)
    {
        if (tasks.Repositories.FirstOrDefault(r => r.Key == repository) is not { Missing: false } found)
        {
            return Task.FromResult<string?>($"No repository '{repository}' is listed.");
        }

        return Task.Run(() =>
        {
            try
            {
                var limit = SpendingLimit.Of(found.Path, dataFolder, sourceControl, time);
                limit.Allow(ConfigLoader.Load(limit.Root), tokens);
                allowed?.Invoke();
                return null;
            }
            catch (Exception e)
            {
                return e.Message;
            }
        });
    }
}
