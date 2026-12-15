using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class CheckBaseFailureTests : IDisposable
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");
    private const string Build = "echo built";
    private const string Whole = "run every test";

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Whole },
        CheckReaders = new Dictionary<string, string?> { ["test"] = DotnetTestReader.ReaderName },
    };

    private const string Passed = "Passed!  - Failed: 0, Passed: 4, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)";

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests-base", Guid.NewGuid().ToString("N")[..12]);
    private readonly SimulatedTestRepo _repo = new(Config);
    private readonly SimulatedChecks _checks = new();
    private readonly Clock _clock = new();

    public CheckBaseFailureTests()
    {
        _repo.ConfigureUserName("test");
        _checks.Table.Answers(Build, 0, "built");
    }

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private static string Failing(params string[] tests) =>
        string.Concat(tests.Select(test => $"  Failed {test} [3 ms]\n  Error Message:\n   no\n\n"))
        + $"Failed!  - Failed: {tests.Length}, Passed: 3, Skipped: 0, Total: {tests.Length + 3}, Duration: 1 s - A.Tests.dll (net10.0)";

    private Driver Driver()
    {
        var driver = _repo.Driver(new FakeProvider(Script(Passing)), _clock);
        driver.Commands = _checks;
        driver.DataFolder = _data;
        return driver;
    }

    private Task<TaskResult> Start(string id = "t") => Driver().StartAsync(Reviewed, new TaskOptions { TaskId = id });

    private int Runs => _checks.Table.CommandLines.Count(line => line == Whole);

    private StepFinished FirstFailure(string id = "t") => _repo.Events(id).OfType<StepFinished>().First(step => !step.Succeeded);

    [Fact]
    public async Task Failures_that_are_all_the_bases_escalate_without_a_loop_and_a_retry_runs_the_check_again()
    {
        _checks.Table.Answers(Whole, 1, Failing("A.FooTests.One", "A.FooTests.Two"));

        var result = await Start();

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Null(result.Fault);
        Assert.Empty(_repo.Events("t").OfType<LoopIteration>());
        var basis = _repo.Events("t").OfType<TaskStarted>().Single().BaseCommit;
        var escalated = Assert.Single(_repo.Events("t").OfType<Escalated>());
        Assert.Contains(basis[..12], escalated.Reason);
        Assert.Contains("A.FooTests.Two", escalated.Reason);
        // The base's run is no result of the task's, and its folder is gone.
        Assert.Single(_repo.Events("t").OfType<CheckResult>(), check => check.Name == "test");
        Assert.Equal(0, _repo.WorkingCopyCount());
        Assert.Equal(2, Runs);

        _checks.Table.Answers(Whole, 0, Passed);
        var retried = await Driver().RetryAsync("t");

        Assert.Equal(TaskOutcome.AwaitingGate, retried.Outcome);
        Assert.Equal(escalated.StepId, Assert.Single(_repo.Events("t").OfType<Retried>()).StepId);
        Assert.Equal(3, Runs);
    }

    [Fact]
    public async Task Where_only_some_failures_are_the_bases_the_work_goes_back_and_they_are_named_as_the_bases()
    {
        _checks.Table
            .AnswersOnce(Whole, 1, Failing("A.FooTests.One", "A.BarTests.Own"))
            .AnswersOnce(Whole, 1, Failing("A.FooTests.One"))
            .Answers(Whole, 0, Passed);

        await Start();

        Assert.Single(_repo.Events("t").OfType<LoopIteration>());
        var said = FirstFailure().Result;
        var bases = said[said.IndexOf("base's", StringComparison.Ordinal)..];
        Assert.Contains("A.FooTests.One", bases);
        Assert.DoesNotContain("A.BarTests.Own", bases);
    }

    // The base passes, fails in another test or in another row of a theory, or says nothing of the code.
    [Theory]
    [InlineData(0, Passed, false)]
    [InlineData(1, "other", false)]
    [InlineData(1, "row", false)]
    [InlineData(-1, "", true)]
    public async Task A_tasks_own_failure_is_not_excused(int exit, string said, bool timesOut)
    {
        _checks.Table.AnswersOnce(Whole, 1, Failing("A.FooTests.One(x: 1)"));
        if (timesOut)
        {
            _checks.Table.TimesOutOnce(Whole, "slow");
        }
        else
        {
            _checks.Table.AnswersOnce(Whole, exit, said == "other" ? Failing("A.FooTests.Two") : said == "row" ? Failing("A.FooTests.One(x: 2)") : said);
        }

        _checks.Table.Answers(Whole, 0, Passed);

        await Start();

        Assert.Single(_repo.Events("t").OfType<LoopIteration>());
        Assert.DoesNotContain("base", FirstFailure().Result);
        Assert.Equal(0, _repo.WorkingCopyCount());
    }

    [Fact]
    public async Task A_check_that_names_no_failure_is_not_run_on_the_base()
    {
        _checks.Table.AnswersOnce(Whole, 1, "something went wrong").Answers(Whole, 0, Passed);

        await Start();

        Assert.Single(_repo.Events("t").OfType<LoopIteration>());
        // The task's failed run, and its run after the work went back.
        Assert.Equal(2, Runs);
    }

    [Fact]
    public async Task A_bases_result_is_used_for_an_hour_and_the_base_is_then_run_again()
    {
        _checks.Table.Answers(Whole, 1, Failing("A.FooTests.One"));
        await Start();
        Assert.Equal(2, Runs);

        _clock.Now += TimeSpan.FromMinutes(59);
        await Driver().RetryAsync("t");

        Assert.Equal(3, Runs);

        _clock.Now += TimeSpan.FromMinutes(2);
        await Driver().RetryAsync("t");

        Assert.Equal(5, Runs);
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
