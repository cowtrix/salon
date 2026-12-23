using System.Diagnostics;
using Salon.Core;

namespace Salon.Engine.Tests;

public sealed class StoppedCheckTests : IDisposable
{
    private const string Command = "table-test";
    private const string Summary = "Passed!  - Failed:     0, Passed:    12, Skipped:     0, Total:    12, Duration: 3 s - A.Tests.dll (net10.0)";

    private static readonly SalonConfig Config = new()
    {
        Checks = new Dictionary<string, string> { ["test"] = Command },
        CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
    };

    private readonly string _data = Directory.CreateTempSubdirectory("salon-stopped-").FullName;

    public void Dispose() => Directory.Delete(_data, recursive: true);

    private sealed class Queue(CommandRuns runs) : IResourceQueue
    {
        private sealed class Claim : IResourceClaim
        {
            public string Id => "claim";

            public void Attach(Process command)
            {
            }

            public void Dispose()
            {
            }
        }

        public ResourceBudget Budget { get; } = ResourceBudget.Of(100_000, 64);

        public CommandRuns Runs => runs;

        public Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null) =>
            Task.FromResult<IResourceClaim>(new Claim());
    }

    private async Task<(int ExitCode, string Output)> Stopped(IResourceQueue? queue)
    {
        var table = new TableCommandRunner().TimesOut(Command, $"{Summary}\n{new string('x', 20_000)}\n");
        var (exitCode, output, _) = await CheckRuns.RunAsync(Config, "test", _data, _data, () => null, table, queue, TimeSpan.FromMinutes(60), null, "task", "check", null, null, CancellationToken.None);
        return (exitCode, output);
    }

    [Fact]
    public async Task A_stopped_run_says_its_limit_how_long_recent_runs_took_and_the_projects_that_gave_a_result_even_once_cut()
    {
        var runs = new CommandRuns(_data);
        foreach (var minutes in new[] { 41, 43 })
        {
            runs.Record(_data, CommandKinds.Check("test"), new MeasuredRun(100, 1000, (long)TimeSpan.FromMinutes(minutes).TotalMilliseconds));
        }

        var (exitCode, output) = await Stopped(new Queue(runs));
        var report = ReportText.Of(Config, "test", CheckOutput.Kept(output))!;

        Assert.Equal(-1, exitCode);
        Assert.Equal(ReportEnd.BrokenOff, report.End);
        Assert.Equal("stopped at its limit of 60 minutes; recent completed runs took 41m 0s, 43m 0s; results from A.Tests.dll", report.Reason);
    }

    [Fact]
    public async Task A_stopped_check_names_a_failed_test_that_much_output_followed()
    {
        var printed = $"{new string('x', 5_000)}\n  Failed A.Tests.One [3 ms]\n{Summary}\n{new string('y', 20_000)}\n";
        var table = new TableCommandRunner().TimesOut(Command, printed);

        var (_, output, _) = await CheckRuns.RunAsync(Config, "test", _data, _data, () => null, table, null, TimeSpan.FromMinutes(60), null, "task", "check", null, null, CancellationToken.None);
        var report = ReportText.Of(Config, "test", CheckOutput.Kept(output))!;

        Assert.Equal("A.Tests.One", Assert.Single(report.FailedTests).Name);
        Assert.Equal(12, Assert.Single(report.Projects).Passed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("not json")]
    public async Task A_stopped_run_with_no_runs_to_be_read_says_no_durations(string? kept)
    {
        if (kept is not null)
        {
            File.WriteAllText(Path.Combine(_data, CommandRuns.FileName), kept);
        }

        var (exitCode, output) = await Stopped(new Queue(new CommandRuns(_data)));

        Assert.Equal(-1, exitCode);
        Assert.Equal("stopped at its limit of 60 minutes; results from A.Tests.dll", ReportText.Of(Config, "test", output)!.Reason);
    }

    [Fact]
    public async Task A_stopped_run_with_no_queue_says_no_durations()
    {
        var (_, output) = await Stopped(null);

        Assert.Equal("stopped at its limit of 60 minutes; results from A.Tests.dll", ReportText.Of(Config, "test", output)!.Reason);
    }
}
