using System.Diagnostics;
using System.Text;
using Salon.SourceControl;

namespace Salon.Engine;

internal enum ToolProcessEnd
{
    Completed,
    TimedOut,
    Stopped,
}

/// <param name="Usage">What the command and everything it started took; null where it was not measured.</param>
internal sealed record ToolProcessResult(int ExitCode, string Output, TimeSpan Duration, ToolProcessEnd End, CommandUsage? Usage = null);

/// <summary>Runs a command line for a tool call: bounded in time and output, and stoppable with everything it started.</summary>
internal static class ToolProcess
{
    public const int OutputLimit = 20_000;
    public const int OutputHead = 2_000;

    /// <summary>How long output is still read after the process has exited, in case a child it left behind holds the pipe open.</summary>
    internal static readonly TimeSpan Drain = TimeSpan.FromSeconds(2);

    public static async Task<ToolProcessResult> RunShellAsync(string commandLine, string workingDirectory, TimeSpan timeout, CancellationToken cancellationToken, Action<Process>? started = null, int? outputLimit = null, string? jobName = null, ISourceControl? sourceControl = null)
    {
        var info = Shell.StartInfo(commandLine, workingDirectory, sourceControl);
        var clock = Stopwatch.StartNew();
        using var process = Process.Start(info) ?? throw new InvalidOperationException($"Could not start '{info.FileName}'.");
        using var measure = CommandMeasure.Of(process, jobName);
        try
        {
            started?.Invoke(process);
        }
        catch (Exception)
        {
            // Telling the queue is a courtesy to other processes; the command runs either way.
        }

        process.StandardInput.Close();
        var limit = outputLimit ?? OutputLimit;
        var output = limit == int.MaxValue ? new CutText(int.MaxValue, 0) : new CutText(Math.Min(OutputHead, limit), Math.Max(0, limit - OutputHead));
        var reading = Task.WhenAll(ReadOnOwnThread(process.StandardOutput, output), ReadOnOwnThread(process.StandardError, output));

        var end = ToolProcessEnd.Completed;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(timeout);
        try
        {
            await process.WaitForExitAsync(deadline.Token);
        }
        catch (OperationCanceledException)
        {
            end = cancellationToken.IsCancellationRequested ? ToolProcessEnd.Stopped : ToolProcessEnd.TimedOut;
            Kill(process);
            await process.WaitForExitAsync(CancellationToken.None);
        }

        await Task.WhenAny(reading, Task.Delay(Drain, CancellationToken.None));
        return new ToolProcessResult(process.ExitCode, output.ToString(), clock.Elapsed, end, measure?.Read());
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception or AggregateException or NotSupportedException)
        {
            // It exited between the deadline and the kill, or part of what it started could not be stopped.
        }
    }

    /// <summary>Reads on a thread of its own: a read that waits its turn on a busy thread pool can miss the whole drain, and the output is lost.</summary>
    private static Task ReadOnOwnThread(StreamReader reader, CutText output) =>
        Task.Factory.StartNew(() => Read(reader, output), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);

    private static void Read(StreamReader reader, CutText output)
    {
        var buffer = new char[4096];
        try
        {
            int read;
            while ((read = reader.Read(buffer)) > 0)
            {
                output.Append(buffer.AsSpan(0, read));
            }
        }
        catch (Exception e) when (e is IOException or ObjectDisposedException)
        {
            // The process was disposed while a child still held the pipe.
        }
    }
}

/// <summary>Keeps the start and the end of text that may be far longer than is wanted, and says how much went between.</summary>
internal sealed class CutText(int head, int tail)
{
    private readonly StringBuilder _head = new();
    private readonly Queue<char> _tail = new();
    private long _removed;

    public void Append(ReadOnlySpan<char> text)
    {
        lock (_head)
        {
            foreach (var c in text)
            {
                if (_head.Length < head)
                {
                    _head.Append(c);
                    continue;
                }

                _tail.Enqueue(c);
                if (_tail.Count > tail)
                {
                    _tail.Dequeue();
                    _removed++;
                }
            }
        }
    }

    public override string ToString()
    {
        lock (_head)
        {
            var end = new string(_tail.ToArray());
            return _removed == 0 ? $"{_head}{end}" : $"{_head}\n[{_removed} characters removed]\n{end}";
        }
    }
}
