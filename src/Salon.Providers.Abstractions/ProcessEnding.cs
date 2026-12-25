using System.Diagnostics;

namespace Salon.Providers;

public static class ProcessEnding
{
    /// <summary>
    /// Ends a process and all it started, and returns when the process itself has ended and holds nothing more: none
    /// of the files of the folder it worked in, for one.
    /// </summary>
    public static async Task KillAndWaitAsync(this Process process)
    {
        process.Kill(entireProcessTree: true);
        // WaitForExitAsync is content with an exit code, which a killed process has while it is still closing what
        // it holds. It does most of the wait and holds no thread; WaitForExit waits out the rest.
        await process.WaitForExitAsync(CancellationToken.None);
        process.WaitForExit();
    }
}
