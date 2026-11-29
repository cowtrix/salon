namespace Salon.UI.Tests;

/// <summary>Many bUnit tests block threads in parallel; a larger minimum keeps the renderer's dispatcher from starving.</summary>
internal static class ThreadPoolSetup
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void RaiseMinThreads()
    {
        ThreadPool.GetMinThreads(out var workers, out var io);
        ThreadPool.SetMinThreads(Math.Max(workers, Environment.ProcessorCount * 8), io);
    }
}
