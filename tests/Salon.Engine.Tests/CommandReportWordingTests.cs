using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>A failed check is worded from its report in the step's result, the summary and the Desk's line.</summary>
[Trait("Tier", "process")]
public class CommandReportWordingTests
{
    private const string FailedRun = "Failed!  - Failed:     1, Passed:     3, Skipped:     0, Total:     4, Duration: 1 s - X.dll";

    private static readonly string FailingTestRun = OperatingSystem.IsWindows()
        ? $"echo {FailedRun} & exit /b 1"
        : $"echo {FailedRun}; exit 1";

    private static SalonConfig Reading => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = "git --version", ["test"] = FailingTestRun },
        CheckReaders = new Dictionary<string, string?> { ["test"] = "dotnet-test" },
    };

    private static SalonConfig NotReading => DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = "git --version", ["test"] = FailingTestRun },
    };

    [Fact]
    public async Task A_failed_check_with_a_report_gives_the_step_a_result_that_says_what_failed()
    {
        using var repo = new TestRepo(Reading);

        var task = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("reviewed"), new TaskOptions());

        var result = repo.Events(task.TaskId).OfType<StepFinished>().First(f => f.StepId == "check").Result;
        Assert.Equal("check failed: test: 1 test failed", result);
        Assert.DoesNotContain('\n', result);
    }

    [Fact]
    public async Task A_failed_check_without_a_reader_keeps_the_name_alone()
    {
        using var repo = new TestRepo(NotReading);

        var task = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("reviewed"), new TaskOptions());

        Assert.Equal("check failed: test", repo.Events(task.TaskId).OfType<StepFinished>().First(f => f.StepId == "check").Result);
    }

    [Fact]
    public async Task The_retry_is_given_the_report_and_what_was_printed()
    {
        using var repo = new TestRepo(Reading);
        var provider = new FakeProvider(Script(Passing));

        await repo.Driver(provider).StartAsync(Templates.Load("reviewed"), new TaskOptions());

        var retry = provider.Requests.First(r => r.StepId == "implement" && r.Attempt == 2);
        Assert.Contains("Check `test` exited with 1. What its output said:", retry.Prompt);
        Assert.Contains("1 failed", retry.Prompt);
        Assert.Contains("What it printed:", retry.Prompt);
    }

    [Fact]
    public async Task A_crashed_build_is_run_once_more_then_escalates_as_a_fault_with_its_reason_told()
    {
        string[] lines =
        [
            "/sdk/Microsoft.CSharp.Core.targets(97,5): error : Process terminated.",
            "/sdk/Microsoft.CSharp.Core.targets(97,5): error : System.IndexOutOfRangeException: Index was outside the bounds of the array.",
            "Build FAILED.",
        ];
        var crashing = OperatingSystem.IsWindows()
            ? $"{string.Join("& ", lines.Select(l => $"echo {l}"))}& exit /b 1"
            : $"{string.Join("; ", lines.Select(l => $"echo '{l}'"))}; exit 1";
        var config = DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = crashing, ["test"] = "git --version" },
            CheckReaders = new Dictionary<string, string?> { ["build"] = "dotnet-build" },
        };
        using var repo = new TestRepo(config);
        var provider = new FakeProvider(Script(Passing));

        var task = await repo.Driver(provider).StartAsync(Templates.Load("reviewed"), new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        Assert.Single(provider.Requests, r => r.StepId == "implement");
        var events = repo.Events(task.TaskId);
        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.StartsWith("the build crashed: ", check.Rerun?.Fault);
        Assert.StartsWith("the build crashed: ", check.Rerun?.FaultAgain);
        Assert.Contains("Process terminated.", Assert.Single(events.OfType<Escalated>()).Reason);
        Assert.Contains(
            "Reason: the build broke off: Microsoft.CSharp.Core.targets crashed: System.IndexOutOfRangeException: Index was outside the bounds of the array.",
            FailedCheckText.OfStep(config, "build", check.Output));
        Assert.Contains("the build broke off: Microsoft.CSharp.Core.targets crashed: System.IndexOutOfRangeException", SummaryWriter.Write(events, Templates.Load("reviewed"), config, config));
    }

    [Fact]
    public async Task The_summary_lists_each_check_with_what_its_report_said_when_it_is_given_the_configuration()
    {
        using var repo = new TestRepo(Reading);
        var task = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("reviewed"), new TaskOptions());
        var events = repo.Events(task.TaskId);

        var with = SummaryWriter.Write(events, Templates.Load("reviewed"), Reading, Reading);
        var without = SummaryWriter.Write(events, Templates.Load("reviewed"), Reading);

        Assert.Contains("`test` exited 1: 1 test failed", with);
        Assert.Contains("`test` exited 1\n", without);
        Assert.DoesNotContain("1 test failed", without.Split("## Checks")[1]);
    }

    [Fact]
    public async Task The_desk_is_told_what_failed_in_a_task_that_escalated_on_a_check()
    {
        using var repo = new TestRepo(Reading);
        var data = Path.Combine(Path.GetTempPath(), "salon-tests", "desk-" + Guid.NewGuid().ToString("N")[..12]);
        try
        {
            var task = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("reviewed"), new TaskOptions { DispatchedBy = Desk.Dispatcher });
            Assert.Equal(TaskOutcome.Escalated, task.Outcome);

            var reading = new DeskRoom(data, "atlas", repo.Root, ["reviewed"], "m", Reading).Tasks().Single();
            var plain = new DeskRoom(data, "atlas", repo.Root, ["reviewed"], "m").Tasks().Single();

            Assert.Contains("Its check `test` failed: 1 test failed.", Desk.Report(reading));
            Assert.Contains("| check `test` failed: 1 test failed", Desk.Line(reading));
            Assert.DoesNotContain("Its check `test` failed", Desk.Report(plain));
            Assert.DoesNotContain("1 test failed", Desk.Line(plain));
        }
        finally
        {
            if (Directory.Exists(data))
            {
                Directory.Delete(data, recursive: true);
            }
        }
    }
}
