using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class CheckSkipTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private const string Note = "src/notes/a.md";

    private static SalonConfig Ignoring(params string[] checks) => DefaultConfig with
    {
        CheckIgnores = checks.ToDictionary(check => check, _ => (IReadOnlyList<string>)["src/notes/**"]),
    };

    // The test check fails wherever it runs without src/ok.txt, so a task with only a note passes only where it is skipped.
    [Fact]
    public async Task A_change_only_to_ignored_paths_skips_the_check_that_ignores_them_and_runs_the_other()
    {
        using var repo = new SimulatedTestRepo(Ignoring("test"));
        var checks = new SimulatedChecks();
        var provider = new FakeProvider(Script(Writes(Note, "words")));

        var result = await repo.DriverWithChecks(provider, checks).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(["test"], result.SkippedChecks);
        var events = repo.Events("t");
        Assert.Equal("build", Assert.Single(events.OfType<CheckResult>()).Name);
        Assert.Equal("test", Assert.Single(events.OfType<CheckSkipped>()).Name);
        Assert.Equal("checks passed; test skipped: nothing it reads changed", events.OfType<StepFinished>().Single(f => f.StepId == "check").Result);
        Assert.Contains("`test` was skipped", provider.Requests.Single(r => r.StepId == "review").Prompt);
    }

    [Fact]
    public async Task A_step_whose_every_check_is_skipped_passes_and_does_not_say_they_passed()
    {
        using var repo = new SimulatedTestRepo(Ignoring("build", "test"));
        var checks = new SimulatedChecks();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Writes(Note, "words"))), checks).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Empty(checks.Table.CommandLines);
        var finished = repo.Events("t").OfType<StepFinished>().Single(f => f.StepId == "check");
        Assert.True(finished.Succeeded);
        Assert.DoesNotContain("passed", finished.Result);
    }

    [Fact]
    public async Task One_changed_path_a_check_does_not_ignore_has_it_run()
    {
        using var repo = new SimulatedTestRepo(Ignoring("test"));
        var attempt = new FakeAttempt { Files = { [Note] = "words", ["src/ok.txt"] = "pass" } };

        var result = await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        Assert.Empty(result.SkippedChecks);
        Assert.Equal(["build", "test"], repo.Events("t").OfType<CheckResult>().Select(c => c.Name));
    }
}
