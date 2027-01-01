using System.Diagnostics;
using Microsoft.Diagnostics.Tracing;
using Microsoft.Diagnostics.Tracing.Parsers;
using Microsoft.Diagnostics.Tracing.Session;

namespace TestCost;

internal sealed class CommandFailedException(string message) : Exception(message);

/// <summary>One run of the engine tests under an ETW session, and what its samples show. Needs an elevated process.</summary>
internal static class Profile
{
    public const int IntervalMs = 1;

    public static string Summary(string tree, string filter, string etl, string symbols)
    {
        var root = Trace(tree, filter, etl);
        return Samples.Summary(etl, root, symbols, tree);
    }

    /// <summary>Runs the tests with the session started before them, and gives the process id of the run.</summary>
    private static int Trace(string tree, string filter, string etl)
    {
        string[] arguments = ["test", "tests/Salon.Engine.Tests", "--no-build", "--filter", filter];
        int root, exit;
        using (var session = new TraceEventSession("salon-test-cost", etl))
        {
            // A session outlives the process that started it unless it is stopped.
            ConsoleCancelEventHandler stop = (_, _) => session.Dispose();
            Console.CancelKeyPress += stop;
            session.BufferSizeMB = 512;
            session.CpuSampleIntervalMSec = IntervalMs;
            session.EnableKernelProvider(
                KernelTraceEventParser.Keywords.Process | KernelTraceEventParser.Keywords.Thread
                    | KernelTraceEventParser.Keywords.ImageLoad | KernelTraceEventParser.Keywords.Profile,
                stackCapture: KernelTraceEventParser.Keywords.Profile);

            // NGen is for the precompiled methods, which the JIT's events do not name.
            session.EnableProvider(
                ClrTraceEventParser.ProviderGuid,
                TraceEventLevel.Verbose,
                (ulong)(ClrTraceEventParser.Keywords.Jit | ClrTraceEventParser.Keywords.NGen | ClrTraceEventParser.Keywords.Loader));

            var start = new ProcessStartInfo("dotnet") { WorkingDirectory = tree, UseShellExecute = false };
            foreach (var argument in arguments)
            {
                start.ArgumentList.Add(argument);
            }

            using var run = Process.Start(start)!;
            root = run.Id;
            run.WaitForExit();
            exit = run.ExitCode;
            Console.CancelKeyPress -= stop;
        }

        if (exit != 0)
        {
            throw new CommandFailedException($"Exit {exit} from, under the ETW session: dotnet test tests/Salon.Engine.Tests --no-build --filter \"{filter}\"");
        }

        // Adds what names each image's symbols, which the session's own events leave out.
        TraceEventSession.MergeInPlace(etl, TextWriter.Null);
        return root;
    }
}
