using Salon.Engine;
using Salon.UI;

namespace Salon.Host;

/// <summary>Allows a listed repository more than its limit, in the machine's record of what was allowed.</summary>
internal sealed class SpendingCommands(ITaskFeed tasks, string dataFolder) : ISpendingCommands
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
                var limit = SpendingLimit.Of(found.Path, dataFolder);
                limit.Allow(ConfigLoader.Load(limit.Root), tokens);
                return null;
            }
            catch (Exception e) when (e is SalonSetupException or IOException or UnauthorizedAccessException)
            {
                return e.Message;
            }
        });
    }
}
