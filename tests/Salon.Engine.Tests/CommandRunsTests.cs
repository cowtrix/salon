using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public class CommandRunsTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "runs-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly string _repository = Path.Combine(Path.GetTempPath(), "salon-tests", "a-repository");

    public void Dispose()
    {
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    [Fact]
    public void A_kind_never_recorded_has_no_runs_and_nothing_is_written_to_read_it()
    {
        Assert.Empty(new CommandRuns(_data).Of(_repository, CommandKinds.Tool(ToolCommands.Build)));
        Assert.False(Directory.Exists(_data));
    }

    [Fact]
    public void Only_the_runs_the_estimate_weighs_are_kept_the_oldest_going_first()
    {
        var runs = new CommandRuns(_data);
        for (var i = 1; i <= ClaimEstimate.RunsWeighed + 3; i++)
        {
            runs.Record(_repository, CommandKinds.Check("test"), new MeasuredRun(i, 0, 1));
        }

        Assert.Equal([4L, 5, 6, 7, 8], runs.Of(_repository, CommandKinds.Check("test")).Select(r => r.PeakMemoryMb));
    }

    [Fact]
    public void A_run_is_read_back_as_it_was_with_kinds_and_repositories_kept_apart()
    {
        var runs = new CommandRuns(_data);
        var other = Path.Combine(Path.GetTempPath(), "salon-tests", "another-repository");
        runs.Record(_repository, CommandKinds.Tool(ToolCommands.Build), new MeasuredRun(1200, 30_000, 10_000));
        Assert.Equal([new MeasuredRun(1200, 30_000, 10_000)], new CommandRuns(_data).Of(_repository, CommandKinds.Tool(ToolCommands.Build)));
        runs.Record(_repository, CommandKinds.Tool(ToolCommands.Test), new MeasuredRun(1, 0, 1));
        runs.Record(_repository, CommandKinds.Tool(ToolCommands.Test, selected: true), new MeasuredRun(2, 0, 1));
        runs.Record(_repository, CommandKinds.Check(ToolCommands.Test), new MeasuredRun(3, 0, 1));
        runs.Record(other, CommandKinds.Tool(ToolCommands.Test), new MeasuredRun(4, 0, 1));

        Assert.Equal(1, Assert.Single(runs.Of(_repository, CommandKinds.Tool(ToolCommands.Test))).PeakMemoryMb);
        Assert.Equal(2, Assert.Single(runs.Of(_repository, CommandKinds.Tool(ToolCommands.Test, selected: true))).PeakMemoryMb);
        Assert.Equal(3, Assert.Single(runs.Of(_repository, CommandKinds.Check(ToolCommands.Test))).PeakMemoryMb);
        Assert.Equal(4, Assert.Single(runs.Of(other, CommandKinds.Tool(ToolCommands.Test))).PeakMemoryMb);
    }

    [Fact]
    public void The_selections_run_longest_ago_are_dropped_and_no_other_kind()
    {
        var runs = new CommandRuns(_data);
        var all = CommandKinds.Tool(ToolCommands.Test, selected: true);
        string Named(int i) => CommandKinds.Selection([$"Test{i}"]);
        void Run(string kind) => runs.Record(_repository, kind, new MeasuredRun(1, 0, 1));
        Run(all);
        for (var i = 0; i < CommandRuns.SelectionsKept; i++)
        {
            Run(Named(i));
        }

        Run(Named(0));
        Run(Named(CommandRuns.SelectionsKept));

        Assert.NotEmpty(runs.Of(_repository, all));
        Assert.Equal(2, runs.Of(_repository, Named(0)).Count);
        Assert.Empty(runs.Of(_repository, Named(1)));
        Assert.NotEmpty(runs.Of(_repository, Named(2)));
        Assert.NotEmpty(runs.Of(_repository, Named(CommandRuns.SelectionsKept)));
    }

    [Fact]
    public void A_file_that_cannot_be_understood_is_refused_naming_it()
    {
        Directory.CreateDirectory(_data);
        File.WriteAllText(Path.Combine(_data, CommandRuns.FileName), "{ \"x\": [1] }");
        var runs = new CommandRuns(_data);

        var read = Assert.Throws<ResourceQueueException>(() => runs.Of(_repository, "build"));
        var written = Assert.Throws<ResourceQueueException>(() => runs.Record(_repository, "build", new MeasuredRun(1, 0, 1)));

        Assert.Contains(runs.FilePath, read.Message);
        Assert.Contains(runs.FilePath, written.Message);
    }

    [Fact]
    [Trait("Tier", "process")]
    public void Two_processes_recording_at_once_lose_neither_ones_runs()
    {
        using var probes = new QueueProbes();
        var recorders = new[] { "build", "check test" }
            .Select(kind => probes.Recorder(_repository, kind, 40, "go"))
            .ToList();
        probes.LetGo("go");

        foreach (var recorder in recorders)
        {
            Assert.True(recorder.WaitForExit(60_000));
            Assert.Equal(0, recorder.ExitCode);
        }

        var runs = new CommandRuns(probes.Data);
        Assert.Equal([36L, 37, 38, 39, 40], runs.Of(_repository, "build").Select(r => r.PeakMemoryMb));
        Assert.Equal([36L, 37, 38, 39, 40], runs.Of(_repository, "check test").Select(r => r.PeakMemoryMb));
    }
}
