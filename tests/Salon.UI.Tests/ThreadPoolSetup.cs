namespace Salon.UI.Tests;

/// <summary>Many bUnit tests block threads in parallel; a larger minimum keeps the renderer's dispatcher from starving.</summary>
internal static class ThreadPoolSetup
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void RaiseMinThreads()
    {
        ThreadPool.GetMinThreads(out var workers, out var io);
        ThreadPool.SetMinThreads(Math.Max(workers, Environment.ProcessorCount * 8), io);

        // bUnit's one second runs out on a loaded machine. A wait that holds returns at once, so only a failing one is slower.
        Bunit.BunitContext.DefaultWaitTimeout = TimeSpan.FromSeconds(10);
    }
}
