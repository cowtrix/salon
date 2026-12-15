using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class CheckTimesTests : IDisposable
{
    private const string Build = "echo built";
    private const string Whole = "run every test";

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Whole },
        CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
    };

    private readonly string _data = Directory.CreateTempSubdirectory("salon-times-").FullName;

    private readonly SimulatedTestRepo _repo = new(Config);

    private int _tasks;

    public CheckTimesTests() => _repo.ConfigureUserName("test");

    public void Dispose()
    {
        _repo.Dispose();
        Directory.Delete(_data, recursive: true);
    }

    /// <summary>A machine of four processors on which every run takes a hundred seconds of processor time in all.</summary>
    private sealed class Machine(double? otherShare) : IMachineReadings
    {
        private int _reads;

        public CpuReading? Cpu()
        {
            if (otherShare is not { } share)
            {
                return null;
            }

            var run = _reads++;
            var ended = (run + 1) / 2;
            // Each command takes 1 s of the processors itself.
            return new CpuReading(ended * (long)(share * 100_000 + 1_000), run * 100_000L, 4);
        }

        public MemoryReading? Memory() => null;

        public long? HoldsMb(string claimId) => null;

        public long? CpuMs(string claimId) => null;
    }

    private static string Passed(int seconds) =>
        $"Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: {seconds} s - A.Tests.dll (net10.0)";

    /// <summary>Runs one task whose test check takes so long, and gives what was recorded of that check.</summary>
    private async Task<CheckResult> Checked(int seconds, double? otherShare = 0.1, string command = Whole)
    {
        var checks = new SimulatedChecks();
        var usage = new CommandUsage(PeakMemoryMb: 1, ProcessorMs: 1_000);
        checks.Table.Answers(Build, 0, "built", usage: usage).Answers(command, 0, Passed(seconds), TimeSpan.FromSeconds(seconds), usage);
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks);
        driver.DataFolder = _data;
        driver.Readings = new Machine(otherShare);
        var id = $"t{_tasks++}";
        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = id });
        return _repo.Events(id).OfType<CheckResult>().Single(c => c.Name == "test");
    }

    private async Task Earlier(int runs, int seconds = 100)
    {
        for (var i = 0; i < runs; i++)
        {
            await Checked(seconds);
        }
    }

    [Fact]
    public async Task A_run_slower_by_more_than_the_margin_is_recorded_and_told_to_the_Desk()
    {
        await Earlier(5);

        var check = await Checked(200);

        var slower = Assert.IsType<SlowCheck>(check.Slower);
        Assert.Equal((200_000L, 100_000L), (slower.TakenMs, slower.UsualMs));
        Assert.Equal([new SlowProject("A.Tests.dll", "net10.0", 200_000, 100_000)], slower.Projects);
        var id = $"t{_tasks - 1}";
        var status = Desk.Status(TaskView.Build(id, Templates.Load("reviewed"), _repo.Events(id), Config), Templates.Load("reviewed"));
        Assert.Contains("Check `test` was slower than usual: it took 3m 20s, where it usually takes 1m 40s.", status, StringComparison.Ordinal);
        Assert.Contains("A.Tests.dll (net10.0) 3m 20s, usually 1m 40s", status, StringComparison.Ordinal);
        Assert.DoesNotContain("Check `build` was slower", status, StringComparison.Ordinal);
    }

    [Theory]
    // Half as long again, and no more.
    [InlineData(100, 150)]
    // Twice as long, but 20 seconds.
    [InlineData(20, 40)]
    public async Task A_run_within_either_margin_is_not_slower(int usual, int taken)
    {
        await Earlier(5, usual);

        Assert.Null((await Checked(taken)).Slower);
    }

    [Fact]
    public async Task Four_earlier_runs_are_too_few()
    {
        await Earlier(4);

        Assert.Null((await Checked(200)).Slower);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(null)]
    public async Task A_slow_run_on_a_busy_machine_or_one_that_cannot_be_read_is_not_told(double? otherShare)
    {
        await Earlier(5);

        Assert.Null((await Checked(200, otherShare)).Slower);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(null)]
    public async Task A_run_on_a_busy_machine_or_one_that_cannot_be_read_is_not_counted(double? otherShare)
    {
        await Earlier(4);
        await Checked(200, otherShare);

        // Had that run counted, it would have been the fifth.
        Assert.Null((await Checked(200)).Slower);
    }

    [Fact]
    public async Task A_changed_command_starts_the_history_anew()
    {
        await Earlier(5);
        _repo.Write("docs/salon/salon.json", File.ReadAllText(Path.Combine(_repo.Root, "docs/salon/salon.json")).Replace(Whole, "run them all", StringComparison.Ordinal));
        _repo.CommitPath("docs/salon/salon.json", "Change the check");

        Assert.Null((await Checked(200, command: "run them all")).Slower);
    }
}
