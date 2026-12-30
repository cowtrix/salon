using Salon.Engine;

namespace Salon.Host;

/// <summary>
/// Has the pictures of looks that are no longer needed removed, in every repository the server lists, as it starts
/// and once a day after. The start does not wait for it.
/// </summary>
internal sealed class LookSweeps(IRepositorySource repositories, LookSweep sweep, TimeProvider time, ILogger<LookSweeps> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken served)
    {
        await Task.Yield();
        using var timer = new PeriodicTimer(TimeSpan.FromDays(1), time);
        try
        {
            do
            {
                try
                {
                    foreach (var repository in repositories.Read())
                    {
                        sweep.Sweep(repository.Path);
                    }
                }
                catch (RepositoryListException e)
                {
                    log.LogWarning("Kept pictures were not swept: {Why}", e.Message);
                }
            }
            while (await timer.WaitForNextTickAsync(served));
        }
        catch (OperationCanceledException)
        {
        }
    }
}
