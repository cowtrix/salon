using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class CheckStepPauseTests : IDisposable
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly PauseNode Own = PauseNode.Task("t");
    private static readonly TimeSpan Hung = TimeSpan.FromMinutes(1);

    private const string Build = "run the build";
    private const string Test = "run every test";
    // How the selection is quoted differs by shell.
    private const string Selected = "^run only .*A\\.FooTests\\.One";

    private const string Failure =
        "  Failed A.FooTests.One [3 ms]\n  Error Message:\n   no\n\nFailed!  - Failed: 1, Passed: 3, Skipped: 0, Total: 4, Duration: 1 s - A.Tests.dll (net10.0)";

    private const string Passed = "Passed!  - Failed: 0, Passed: 1, Skipped: 0, Total: 1, Duration: 1 s - A.Tests.dll (net10.0)";

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = Build, ["test"] = Test },
        CheckReaders = new Dictionary<string, string?> { ["build"] = DotnetBuildReader.ReaderName, ["test"] = DotnetTestReader.ReaderName },
        Tools = new ToolsConfig { Test = new ToolCommand { Selected = "run only {selection}", Each = "{name}", Join = "|" } },
    };

    private readonly SimulatedTestRepo _repo = new(Config);
    private readonly InMemoryPauses _pauses = new();
    private readonly SimulatedChecks _checks = new();
    private readonly CheckQueueTests.FakeQueue _queue = new();

    private TableCommandRunner Table => _checks.Table;

    public void Dispose() => _repo.Dispose();

    private SourceControl.IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private Driver Driver(ICommandRunner? runner = null)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)), _checks);
        driver.Commands = runner ?? _checks;
        driver.Resources = _queue;
        driver.Pauses = _pauses;
        driver.RunningPoll = TimeSpan.FromMilliseconds(20);
        return driver;
    }

    private static Task<TaskResult> Start(Driver driver) => driver.StartAsync(Direct, new TaskOptions { TaskId = "t" });

    private Task<TaskResult> Resume(ICommandRunner? runner = null) => Driver(runner).ResumeAsync("t", liftPause: true);

    private void Pause() => _pauses.Pause(Repository, Own);

    private IReadOnlyList<TaskEvent> Events => _repo.Events("t");

    private IReadOnlyList<AttemptView> CheckAttempts => TaskView.Build("t", Direct, Events).Steps.Single(s => s.Step.Id == "check").Attempts;

    private IEnumerable<string> Runs(string command) => Table.CommandLines.Where(line => line == command);

    private IEnumerable<(string, bool)> Results => Events.OfType<CheckResult>().Select(c => (c.Name, c.Kept));

    /// <summary>Starts the task and pauses it while the named command runs, which is then let end.</summary>
    private async Task<TaskResult> PausedWhileRunning(string command, int exitCode = 0, string output = "", ICommandRunner? runner = null)
    {
        var held = Table.Holds(command, exitCode, output);
        var run = Start(Driver(runner));
        while (!Table.CommandLines.Contains(command))
        {
            await Table.ArrivedAsync(Hung);
        }

        Pause();
        // Several looks at the pause, none of which is to touch the command.
        await Task.Delay(200);
        held.Release();
        return await run.WaitAsync(Hung);
    }

    [Fact]
    public async Task A_running_check_finishes_under_a_pause_and_the_resumed_attempt_runs_only_the_rest()
    {
        Table.Answers(Test, 0, Passed);

        var paused = await PausedWhileRunning(Build);

        Assert.Equal(TaskOutcome.Paused, paused.Outcome);
        Assert.Equal(0, Assert.Single(Events.OfType<CheckResult>()).ExitCode);
        Assert.Single(Events.OfType<StepHeld>());
        Assert.DoesNotContain(Events.OfType<StepFinished>(), f => f.StepId == "check");
        Assert.Empty(Runs(Test));

        var resumed = await Resume();

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Single(Runs(Build));
        Assert.Single(Runs(Test));
        // The step's tab reads one attempt, which has to show both checks.
        var attempts = CheckAttempts;
        Assert.Equal([1, 1], attempts.Select(a => a.Number));
        Assert.Equal(["build", "test"], attempts[^1].Checks.Select(c => c.Name));
        // The record repeats the kept result, and the summary lists the one run there was.
        Assert.Equal([("build", false), ("build", true), ("test", false)], Results);
        var listed = SummaryWriter.Write(Events, Direct, new SalonConfig()).Split("## Checks")[1].Split("\n## ")[0];
        Assert.Single(listed.Split('\n'), line => line.Contains("build", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_check_waiting_for_its_place_leaves_the_queue_without_starting_under_a_pause()
    {
        var held = Table.Holds(Build);
        Table.Answers(Test, 0, Passed);
        var run = Start(Driver());
        await Table.ArrivedAsync(Hung);
        _queue.Hold = true;
        held.Release();
        Assert.True(await _queue.Waiting.WaitAsync(Hung));

        Pause();

        Assert.Equal(TaskOutcome.Paused, (await run.WaitAsync(Hung)).Outcome);
        Assert.Single(_queue.Claims);
        Assert.Empty(Runs(Test));
        Assert.Single(Events.OfType<StepHeld>());
        // Neither the step's tab nor the queue is left showing a check in line.
        Assert.Null(CheckAttempts[^1].QueuedCheck);

        _queue.Hold = false;
        Assert.Equal(TaskOutcome.AwaitingGate, (await Resume()).Outcome);
        Assert.Single(Runs(Build));
    }

    [Fact]
    public async Task A_check_waiting_for_its_turn_is_given_up_under_a_pause()
    {
        _repo.WriteConfig(Config with { Alone = new HashSet<string> { "build" } });
        Table.Answers(Build).Answers(Test, 0, Passed);
        using var data = new TempFolder();
        using var other = new CheckTurn(data.Path);
        await other.TakeAsync(_repo.Root, "build", () => false, CancellationToken.None);
        var driver = Driver();
        driver.DataFolder = data.Path;
        var run = Start(driver);
        var turns = Path.Combine(data.Path, CheckTurn.FileName);
        Assert.True(SpinWait.SpinUntil(() => QueueFiles.Read(turns)!.Split("\"check\"").Length > 2, Hung), "the check step never asked for the turn");

        Pause();

        Assert.Equal(TaskOutcome.Paused, (await run.WaitAsync(Hung)).Outcome);
        Assert.Empty(Table.CommandLines);
        Assert.Single(Events.OfType<StepHeld>());
    }

    [Fact]
    public async Task A_pause_that_comes_as_a_claim_is_granted_does_not_stop_the_command()
    {
        Table.Answers(Build).Answers(Test, 0, Passed);
        _queue.Granting = async wait =>
        {
            _queue.Granting = null;
            Pause();
            // The claim is handed over only once the wait it ends has been cancelled by the pause.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Task.Delay(Hung, wait));
        };

        var paused = await Start(Driver()).WaitAsync(Hung);

        Assert.Equal(TaskOutcome.Paused, paused.Outcome);
        var check = Assert.Single(Events.OfType<CheckResult>());
        Assert.Equal(("build", 0), (check.Name, check.ExitCode));
        Assert.Empty(Runs(Test));
    }

    [Fact]
    public async Task The_second_run_of_failed_tests_waits_for_its_place_under_a_pause()
    {
        Table.Answers(Build).AnswersMatching(Selected, 0, Passed);
        var held = Table.Holds(Test, 1, Failure);
        var run = Start(Driver());
        while (!Table.CommandLines.Contains(Test))
        {
            await Table.ArrivedAsync(Hung);
        }

        Pause();
        _queue.Hold = true;
        held.Release();
        Assert.True(await _queue.Waiting.WaitAsync(Hung));
        await Task.Delay(200);
        Assert.False(run.IsCompleted);
        _queue.Free.Release();

        Assert.Equal(TaskOutcome.Paused, (await run.WaitAsync(Hung)).Outcome);
        Assert.True(Events.OfType<CheckResult>().Single(c => c.Name == "test").PassedUnchanged);
        Assert.Empty(Events.OfType<StepHeld>());
        Assert.Contains(Events.OfType<StepFinished>(), f => f is { StepId: "check", Succeeded: true });
    }

    [Fact]
    public async Task A_pause_before_the_run_on_the_base_leaves_the_failure_to_be_compared_after_the_resume()
    {
        // Names the folder it ran in, as a build does, which differs between the run and the one on the base.
        var runner = new NamesItsFolder(_checks);
        const string error = "{folder}/src/A.cs(1,1): error CS0001: broken [{folder}/A.csproj]\n\nBuild FAILED.";

        var paused = await PausedWhileRunning(Build, 1, error, runner);

        Assert.Equal(TaskOutcome.Paused, paused.Outcome);
        Assert.Single(Runs(Build));
        Assert.Single(Events.OfType<StepHeld>());

        Table.Answers(Build, 1, error);
        var resumed = await Resume(runner);

        Assert.Equal(TaskOutcome.Escalated, resumed.Outcome);
        Assert.Equal(2, Runs(Build).Count());
        var finished = Events.OfType<StepFinished>().Single(f => f.StepId == "check");
        Assert.True(finished.BaseFailed);
        Assert.Equal([("build", false), ("build", true)], Results);
    }

    [Fact]
    public async Task A_check_whose_command_changed_under_the_pause_is_run_again()
    {
        Table.Answers(Test, 0, Passed).Answers("run the new build");
        await PausedWhileRunning(Build);
        _repo.WriteConfig(Config with { Checks = new Dictionary<string, string> { ["build"] = "run the new build", ["test"] = Test } });

        var resumed = await Resume();

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Single(Runs("run the new build"));
        Assert.DoesNotContain(Events.OfType<CheckResult>(), c => c.Kept);
    }

    [Fact]
    public async Task A_second_pause_keeps_what_the_first_kept_and_an_abort_after_it_keeps_nothing()
    {
        Table.Answers(Build);
        var held = Table.Holds(Test, 0, Passed);
        _queue.Hold = true;
        var run = Start(Driver());
        Assert.True(await _queue.Waiting.WaitAsync(Hung));
        _queue.Free.Release();
        Assert.True(await _queue.Waiting.WaitAsync(Hung));
        Pause();
        await run.WaitAsync(Hung);

        // Held a second time, again before the second check.
        var again = Resume();
        Assert.True(await _queue.Waiting.WaitAsync(Hung));
        Pause();
        await again.WaitAsync(Hung);

        _queue.Hold = false;
        using var stop = new CancellationTokenSource();
        var third = Driver().ResumeAsync("t", liftPause: true, cancellationToken: stop.Token);
        while (!Table.CommandLines.Contains(Test))
        {
            await Table.ArrivedAsync(Hung);
        }

        Assert.Single(Runs(Build));
        await stop.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => third.WaitAsync(Hung));

        held.Release();
        await Driver().ResumeAsync("t").WaitAsync(Hung);

        Assert.Equal(2, Runs(Build).Count());
    }

    private sealed class NamesItsFolder(ICommandRunner inner) : ICommandRunner
    {
        public async Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken)
        {
            var result = await inner.RunAsync(request, cancellationToken);
            return result with { Output = result.Output.Replace("{folder}", request.WorkingDirectory, StringComparison.Ordinal) };
        }
    }
}
