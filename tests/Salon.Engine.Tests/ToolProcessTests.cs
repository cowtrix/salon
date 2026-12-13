using System.Diagnostics;

namespace Salon.Engine.Tests;

[Trait("Tier", "process")]
public class ToolProcessTests : IDisposable
{
    private static readonly TimeSpan Long = TimeSpan.FromMinutes(2);
    private static readonly Salon.SourceControl.Simulated.SimulatedSourceControl Source = new();

    private readonly string _directory = Directory.CreateTempSubdirectory("salon-tool-").FullName;

    public void Dispose()
    {
        try
        {
            Folders.DeleteDirectory(_directory);
        }
        catch (IOException)
        {
            // A process a test left running on purpose still has the directory as its own.
        }
    }

    /// <summary>A command that stays alive for about the given number of seconds on either kind of shell.</summary>
    private static string Wait(int seconds) =>
        OperatingSystem.IsWindows() ? $"ping -n {seconds + 1} 127.0.0.1 > nul" : $"sleep {seconds}";

    private Task<ToolProcessResult> Run(string commandLine, TimeSpan? timeout = null, CancellationToken cancellationToken = default) =>
        ToolProcess.RunShellAsync(commandLine, _directory, timeout ?? Long, cancellationToken, Source);

    [Fact]
    public async Task A_command_is_measured_with_what_a_process_it_started_took_on_windows_and_not_elsewhere()
    {
        var result = await Run(OperatingSystem.IsWindows()
            ? "powershell -NoProfile -Command \"$a = [byte[]]::new(300MB); $a[0] = 1\""
            : "true");

        Assert.Equal(0, result.ExitCode);
        if (!OperatingSystem.IsWindows())
        {
            Assert.Null(result.Usage);
            return;
        }

        var usage = Assert.IsType<CommandUsage>(result.Usage);
        Assert.InRange(usage.PeakMemoryMb, 300, 4_000);
        Assert.True(usage.ProcessorMs > 0);
    }

    [Fact]
    public async Task A_command_in_a_named_job_is_read_by_that_name_while_it_runs_on_windows_and_not_elsewhere()
    {
        var name = CommandMeasure.NameFor(Guid.NewGuid().ToString("N"));
        var release = Path.Combine(_directory, "release");
        var running = ToolProcess.RunShellAsync(
            OperatingSystem.IsWindows()
                ? $"powershell -NoProfile -Command \"$a = [byte[]]::new(300MB); $a[0] = 1; while (-not (Test-Path '{release}')) {{ Start-Sleep -Milliseconds 50 }}\""
                : "true",
            _directory, Long, CancellationToken.None, Source, jobName: name);

        if (!OperatingSystem.IsWindows())
        {
            await running;
            Assert.Null(CommandMeasure.HoldsMb(name));
            return;
        }

        long? holds = null;
        for (var waited = Stopwatch.StartNew(); waited.Elapsed < TimeSpan.FromSeconds(30) && holds is not >= 300; await Task.Delay(100))
        {
            holds = CommandMeasure.HoldsMb(name);
        }

        File.WriteAllText(release, "");
        var result = await running;

        Assert.Equal(0, result.ExitCode);
        Assert.InRange(holds ?? 0, 300, 4_000);
        Assert.Null(CommandMeasure.HoldsMb(name));
    }

    [Fact]
    public async Task A_command_gives_its_exit_code_and_both_streams()
    {
        var passed = await Run("echo to-out&& echo to-err 1>&2");
        var failed = await Run("exit 3");

        Assert.Equal((0, ToolProcessEnd.Completed), (passed.ExitCode, passed.End));
        Assert.Contains("to-out", passed.Output);
        Assert.Contains("to-err", passed.Output);
        Assert.Equal((3, ToolProcessEnd.Completed), (failed.ExitCode, failed.End));
    }

    [Fact]
    public async Task It_runs_in_the_directory_it_is_given()
    {
        File.WriteAllText(Path.Combine(_directory, "marker-file.txt"), "");

        var result = await Run(OperatingSystem.IsWindows() ? "dir /b" : "ls");

        Assert.Contains("marker-file.txt", result.Output);
    }

    [Fact]
    public async Task A_command_past_its_deadline_is_stopped_and_says_so()
    {
        var clock = Stopwatch.StartNew();

        var result = await Run(Wait(180), TimeSpan.FromSeconds(1));

        Assert.Equal(ToolProcessEnd.TimedOut, result.End);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(90), $"took {clock.Elapsed}");
    }

    [Fact]
    public async Task A_cancelled_command_is_stopped_and_says_so()
    {
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(1));
        var clock = Stopwatch.StartNew();

        var result = await Run(Wait(180), cancellationToken: cancel.Token);

        Assert.Equal(ToolProcessEnd.Stopped, result.End);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(90), $"took {clock.Elapsed}");
    }

    [Fact]
    public async Task Stopping_a_command_stops_what_it_started()
    {
        // The shell starts a second shell, which is the one that would write the file.
        var inner = OperatingSystem.IsWindows()
            ? $"cmd /c \"{Wait(4)} & echo late > late.txt\""
            : $"sh -c '{Wait(4)}; echo late > late.txt'";

        var result = await Run(inner, TimeSpan.FromSeconds(1));
        await Task.Delay(TimeSpan.FromSeconds(6));

        Assert.Equal(ToolProcessEnd.TimedOut, result.End);
        Assert.False(File.Exists(Path.Combine(_directory, "late.txt")));
    }

    [Fact]
    public async Task It_returns_when_the_command_exits_though_a_child_holds_the_output_open()
    {
        var detached = OperatingSystem.IsWindows()
            ? $"start /b cmd /c \"{Wait(120)}\" & echo parent-done"
            : $"({Wait(120)}) & echo parent-done";
        var clock = Stopwatch.StartNew();

        var result = await Run(detached);

        Assert.Equal(ToolProcessEnd.Completed, result.End);
        Assert.Contains("parent-done", result.Output);
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(60), $"took {clock.Elapsed}");
    }

    [Fact]
    public async Task Long_output_keeps_its_start_and_its_end_and_says_what_went()
    {
        var loop = OperatingSystem.IsWindows()
            ? "for /L %i in (1,1,4000) do @echo line-%i-padding-padding"
            : "i=1; while [ $i -le 4000 ]; do echo line-$i-padding-padding; i=$((i+1)); done";

        var result = await Run(loop);

        Assert.StartsWith("line-1-", result.Output);
        Assert.Contains("line-4000-", result.Output);
        Assert.Contains("characters removed]", result.Output);
        Assert.DoesNotContain("line-2000-", result.Output);
        Assert.True(result.Output.Length <= ToolProcess.OutputLimit + 100, $"{result.Output.Length}");
    }

    [Fact]
    public async Task Salons_own_switches_are_not_passed_on()
    {
        Environment.SetEnvironmentVariable("SALON_TOOL_PROCESS_TEST", "leaked");
        try
        {
            var result = await Run(OperatingSystem.IsWindows() ? "echo [%SALON_TOOL_PROCESS_TEST%]" : "echo [$SALON_TOOL_PROCESS_TEST]");

            Assert.DoesNotContain("leaked", result.Output);
        }
        finally
        {
            Environment.SetEnvironmentVariable("SALON_TOOL_PROCESS_TEST", null);
        }
    }

    [Fact]
    public void Short_text_is_kept_whole()
    {
        var text = new CutText(3, 3);
        text.Append("abcdef");

        Assert.Equal("abcdef", text.ToString());
    }
}
