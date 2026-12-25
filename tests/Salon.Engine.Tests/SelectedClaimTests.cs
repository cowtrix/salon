using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using static Salon.Engine.Tests.SimulatedTestRepo;
using static Salon.Engine.Tests.ToolQueueTests;

namespace Salon.Engine.Tests;

/// <summary>What an agent's <c>test</c> call with a selection claims, from the runs kept.</summary>
public sealed class SelectedClaimTests : IDisposable
{
    private static readonly SalonConfig Config = DefaultConfig with
    {
        Tools = new ToolsConfig { Test = new ToolCommand { Command = "table-test", Selected = "table-test {selection}" } },
    };

    // On time moved by hand, a call is answered that it still waits only where a test says so.
    private static readonly TimeSpan CallWait = TimeSpan.FromMinutes(1);

    // Only ends a hung test.
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(5);

    private readonly string _data = Directory.CreateTempSubdirectory("salon-runs-").FullName;
    private readonly SimulatedTestRepo _repo = new();
    private readonly TableCommandRunner _table = new();
    private readonly HandTime _time = new();
    private readonly FakeQueue _queue;
    private readonly StepTools _tools;
    private readonly List<TaskEvent> _log;

    public SelectedClaimTests()
    {
        _queue = new FakeQueue(ResourceBudget.Of(24_000, 21)) { Runs = new CommandRuns(_data) };
        var (repository, copy) = _repo.AddCopy();
        (_tools, _log) = ToolQueueTests.Tools(repository, copy, Config, _queue, _table, callWait: CallWait, keptGrace: Hung, time: _time);
    }

    public void Dispose()
    {
        _tools.DisposeAsync().AsTask().GetAwaiter().GetResult();
        _repo.Dispose();
        Directory.Delete(_data, recursive: true);
    }

    private void Takes(string name, long memoryMb, int processorSeconds, int seconds, int exitCode = 0) =>
        _table.Answers(
            ToolCommands.Plan(Config, ToolCommands.Test, [name], OperatingSystem.IsWindows()).CommandLine!,
            exitCode,
            duration: TimeSpan.FromSeconds(seconds),
            usage: new CommandUsage(memoryMb, processorSeconds * 1000L));

    private async Task<(int MemoryMb, int Processors, TimeSpan? Takes)> Claimed(params string[] select)
    {
        await _tools.CallAsync(ToolCommands.Test, select, CancellationToken.None);
        var request = _queue.Requests[^1];
        return (request.Claim[ResourceNames.Memory], request.Claim[ResourceNames.Processors], request.Takes);
    }

    /// <summary>The runs of selected tests seen on 25 December 2026, in the file as the version then installed writes it.</summary>
    private void WriteRunsSeen() =>
        File.WriteAllText(Path.Combine(_data, CommandRuns.FileName), $$"""
            {
              {{JsonSerializer.Serialize(Driver.RepositoryKey(_repo.Root))}}: {
                "test selected": [
                  { "peakMemoryMb": 2456, "processorMs": 2242000, "durationMs": 118000 },
                  { "peakMemoryMb": 617, "processorMs": 56000, "durationMs": 9000 },
                  { "peakMemoryMb": 657, "processorMs": 56000, "durationMs": 10000 },
                  { "peakMemoryMb": 2367, "processorMs": 2393000, "durationMs": 120000 },
                  { "peakMemoryMb": 632, "processorMs": 52000, "durationMs": 8000 }
                ]
              }
            }
            """);

    [Fact]
    public async Task One_heavy_selection_weighs_on_itself_and_not_on_the_processors_of_others()
    {
        WriteRunsSeen();
        Takes("Small", 617, 56, 9);
        Takes("Heavy", 2456, 2242, 118);

        // Never run: the memory of the largest recent run, the processors and time of the usual one.
        Assert.Equal((3070, 9, TimeSpan.FromSeconds(10)), await Claimed("Small"));
        Assert.Equal((772, 8, TimeSpan.FromSeconds(9)), await Claimed("Small"));
        await Claimed("Heavy");
        Assert.Equal((772, 8, TimeSpan.FromSeconds(9)), await Claimed("Small"));
        // Small runs push the heavy one out of the recent runs of all selections, and not out of its own.
        for (var i = 0; i < ClaimEstimate.RunsWeighed; i++)
        {
            await Claimed("Small");
        }

        Assert.Equal((3070, 21, TimeSpan.FromSeconds(118)), await Claimed("Heavy"));
    }

    [Theory]
    // A build that failed says little of what the selection takes once it builds: it claims as a new one does.
    [InlineData(false, 600, 772)]
    // A failed run as heavy as any is a measure of its selection.
    [InlineData(false, 2800, 3500)]
    // So is any failed run of a selection that has passed.
    [InlineData(true, 1000, 1250)]
    public async Task A_failed_run_measures_its_selection_only_where_it_cannot_be_mistaken_for_a_light_one(bool passedBefore, int failedMemoryMb, int claimedAfter)
    {
        WriteRunsSeen();
        if (passedBefore)
        {
            Takes("Broken", 617, 30, 10);
            await Claimed("Broken");
        }

        Takes("Broken", failedMemoryMb, 30, 10, exitCode: 1);
        Takes("Small", 617, 56, 9);
        await Claimed("Broken");
        // Then no run but Small's is left among the recent runs of all selections.
        for (var i = 0; i < ClaimEstimate.RunsWeighed; i++)
        {
            await Claimed("Small");
        }

        var (memory, _, _) = await Claimed("Broken");

        Assert.Equal(claimedAfter, memory);
    }

    [Theory]
    [InlineData("Small", "Heavy", 2)]
    [InlineData("Heavy", "Small", 1)]
    public async Task A_kept_place_is_waited_on_only_by_a_call_it_claimed_enough_for(string first, string second, int asked)
    {
        Takes("Small", 617, 56, 9);
        Takes("Heavy", 2456, 2242, 118);
        await Claimed("Small");
        await Claimed("Heavy");
        _queue.Requests.Clear();
        _queue.HoldUntilReleased = true;
        await _queue.Free.WaitAsync();

        var waiting = _tools.CallAsync(ToolCommands.Test, [first], CancellationToken.None);
        await _time.ArmedAsync(CallWait, waiting);
        _time.Advance(CallWait);
        await waiting.WaitAsync(Hung);
        Assert.True(await _queue.Waiting.WaitAsync(Hung));
        var again = _tools.CallAsync(ToolCommands.Test, [second], CancellationToken.None);
        if (asked == 2)
        {
            // The place let go has left the line, so what is freed goes to the new one.
            Assert.True(await _queue.Left.WaitAsync(Hung));
            Assert.True(await _queue.Waiting.WaitAsync(Hung));
        }

        _queue.Free.Release();
        await again.WaitAsync(Hung);

        Assert.Equal(asked, _queue.Requests.Count);
        // The grant says what is held, which is what the place asked for.
        Assert.Equal(_queue.Requests[^1].Claim, _log.OfType<ResourceGranted>().Last().Claim);
    }
}
