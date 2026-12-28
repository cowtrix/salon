using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class AuthorSessionTests : IDisposable
{
    private static readonly Workflow Writing = new()
    {
        Id = "writing",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Role = "Implement the task.", Model = "strong", WriteScope = ["docs/notes/**"] },
            new Step { Id = "review", Kind = StepKind.Verify, Role = "Review it.", Model = "verifier", Verifies = ["implement"] },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    private readonly TempFolder _sessions = new();
    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with { AuthorSessions = "kept" });

    public void Dispose()
    {
        _repo.Dispose();
        _sessions.Dispose();
    }

    private FakeProvider Provider(params FakeAttempt[] implement) => new(new FakeScript
    {
        Sessions = _sessions.Path,
        Steps =
        {
            ["implement"] = implement.Length > 0 ? [.. implement] : [Wrote("a"), Wrote("b"), Wrote("c")],
            ["review"] = [new FakeAttempt()],
        },
    });

    private static FakeAttempt Wrote(string text) => new() { Files = { [$"docs/notes/{text}.txt"] = text } };

    private static StepRequest[] Authored(FakeProvider provider) => [.. provider.Requests.Where(r => r.StepId == "implement")];

    private int Kept() => Directory.GetFiles(_sessions.Path).Length;

    private IReadOnlyList<AttemptSession?> Starts() => [.. _repo.Events("t").OfType<StepStarted>().Where(e => e.StepId == "implement").Select(e => e.Session)];

    [Fact]
    public async Task An_author_sent_back_goes_on_in_its_session_in_the_same_folder_and_is_told_only_what_is_new()
    {
        var provider = Provider();
        var driver = _repo.Driver(provider);

        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t", Description = "Write the notes." });
        await driver.SendBackAsync("t", "Say more.");

        var runs = Authored(provider);
        Assert.Equal(new StepSession(runs[0].Session!.SessionId, First: false), runs[1].Session);
        Assert.Equal(runs[0].WorkingDirectory, runs[1].WorkingDirectory);
        Assert.Contains("Write the notes.", runs[0].Prompt);
        Assert.DoesNotContain("Write the notes.", runs[1].Prompt);
        Assert.Contains("Say more.", runs[1].Prompt);
        // What it wrote itself is as it left it, so it is not listed as changed.
        Assert.DoesNotContain("docs/notes/a.txt", runs[1].Prompt);
        // Salon commits its records of the task, which are no change to the work.
        Assert.DoesNotContain("docs/salon/tasks/t/", runs[1].Prompt);
        Assert.Equal([false, true], Starts().Select(s => s!.WentOn));
        Assert.All(provider.Requests.Where(r => r.StepId == "review"), r => Assert.Null(r.Session));
    }

    [Fact]
    public async Task An_author_that_goes_on_is_told_the_files_changed_since_it_left_and_not_its_own()
    {
        var polished = Writing with
        {
            Steps = [Writing.Steps[0], Writing.Steps[0] with { Id = "polish" }, Writing.Steps[1] with { Verifies = ["implement", "polish"] }, Writing.Steps[2]],
            Loops = [new Loop("review", "implement", 2)],
        };
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = _sessions.Path,
            Steps =
            {
                ["implement"] = [Wrote("a"), Wrote("b")],
                ["polish"] = [Wrote("p"), Wrote("q")],
                ["review"] = [new FakeAttempt { Succeeded = false }, new FakeAttempt()],
            },
        });

        await _repo.Driver(provider).StartAsync(polished, new TaskOptions { TaskId = "t" });

        var again = Authored(provider)[1];
        Assert.False(again.Session!.First);
        Assert.Contains("docs/notes/p.txt", again.Prompt);
        Assert.DoesNotContain("docs/notes/a.txt", again.Prompt);
    }

    [Fact]
    public async Task A_second_send_back_begins_a_new_session_and_removes_the_one_given_up()
    {
        var provider = Provider();
        var driver = _repo.Driver(provider);

        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });
        await driver.SendBackAsync("t", "again");
        await driver.SendBackAsync("t", "and again");

        var runs = Authored(provider);
        Assert.True(runs[2].Session!.First);
        Assert.NotEqual(runs[0].Session!.SessionId, runs[2].Session!.SessionId);
        Assert.Equal(FreshBecause.SentBackAgain, Starts()[2]!.Fresh);
        Assert.Equal(1, Kept());
    }

    [Fact]
    public async Task A_lost_session_is_recorded_and_the_same_attempt_runs_again_fresh_with_the_whole_prompt()
    {
        var provider = Provider();
        var driver = _repo.Driver(provider);
        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t", Description = "Write the notes." });
        foreach (var held in Directory.GetFiles(_sessions.Path))
        {
            File.Delete(held);
        }

        var result = await driver.SendBackAsync("t", "again");

        var runs = Authored(provider);
        Assert.Equal(3, runs.Length);
        Assert.Equal((2, true), (runs[2].Attempt, runs[2].Session!.First));
        Assert.NotEqual(runs[1].Session!.SessionId, runs[2].Session!.SessionId);
        Assert.Contains("Write the notes.", runs[2].Prompt);
        var lost = Assert.Single(_repo.Events("t").OfType<StepSessionLost>());
        Assert.Equal((runs[1].Session!.SessionId, runs[2].Session!.SessionId), (lost.Lost, lost.SessionId));
        // The lost run is judged by nobody: one finish for the attempt, and it passed.
        Assert.True(Assert.Single(_repo.Events("t").OfType<StepFinished>(), e => e.StepId == "implement" && e.Attempt == 2).Succeeded);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task An_interrupted_attempt_is_run_again_in_a_new_session()
    {
        var provider = Provider(Wrote("a"), Wrote("b"));
        var driver = _repo.Driver(provider);
        driver.Probe = (point, step, _) => point == DriverPoint.AfterProvider && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => driver.StartAsync(Writing, new TaskOptions { TaskId = "t" }));

        driver.Probe = null;
        await driver.ResumeAsync("t");

        var runs = Authored(provider);
        Assert.True(runs[1].Session!.First);
        Assert.NotEqual(runs[0].Session!.SessionId, runs[1].Session!.SessionId);
        Assert.Equal(runs[0].WorkingDirectory, runs[1].WorkingDirectory);
        Assert.Equal(FreshBecause.Unfinished, Starts()[1]!.Fresh);
        Assert.Equal(1, Kept());
    }

    [Fact]
    public async Task A_session_kept_for_less_time_than_has_passed_is_not_gone_on_in()
    {
        var provider = Provider(Wrote("a") with { KeptFor = TimeSpan.FromMinutes(5) }, Wrote("b"));
        var clock = new Clock();
        var driver = _repo.Driver(provider, clock);
        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });

        clock.Now += TimeSpan.FromMinutes(6);
        await driver.SendBackAsync("t", "again");

        Assert.True(Authored(provider)[1].Session!.First);
        Assert.Equal(FreshBecause.Expired, Starts()[1]!.Fresh);
        Assert.Equal(1, Kept());
    }

    [Fact]
    public async Task A_session_whose_attempt_wrote_outside_its_scope_is_not_gone_on_in()
    {
        var provider = Provider(new FakeAttempt { Files = { ["src/outside.txt"] = "no" } }, Wrote("b"));
        var driver = _repo.Driver(provider);

        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });
        await driver.RetryAsync("t");

        Assert.True(Authored(provider)[1].Session!.First);
        Assert.Equal(FreshBecause.Discarded, Starts()[1]!.Fresh);
        Assert.Equal(1, Kept());
    }

    [Fact]
    public async Task Where_the_steps_folder_is_taken_the_attempt_has_another_and_a_new_session()
    {
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = _sessions.Path,
            Steps =
            {
                ["implement"] = [Wrote("a"), Wrote("b")],
                ["review"] = [new FakeAttempt { Succeeded = false }, new FakeAttempt()],
            },
        });
        var driver = _repo.Driver(provider);
        var folder = "";
        // Something comes to stand in the folder between the two attempts.
        driver.Probe = (point, step, attempt) =>
        {
            if ((point, step, attempt) == (DriverPoint.AfterProvider, "review", 1))
            {
                folder = Authored(provider)[0].WorkingDirectory;
                Directory.CreateDirectory(folder);
                File.WriteAllText(Path.Combine(folder, "held.txt"), "held");
            }

            return false;
        };
        var reviewing = Writing with { Loops = [new Loop("review", "implement", 2)] };
        try
        {
            await driver.StartAsync(reviewing, new TaskOptions { TaskId = "t" });

            var run = Authored(provider)[1];
            Assert.NotEqual(folder, run.WorkingDirectory);
            Assert.True(run.Session!.First);
            Assert.Equal((false, FreshBecause.FolderTaken), (Starts()[1]!.WentOn, Starts()[1]!.Fresh));
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_task_keeps_its_session_at_its_gate_and_has_none_once_it_is_over(bool approve)
    {
        var driver = _repo.Driver(Provider());
        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });
        Assert.Equal(1, Kept());

        await driver.DecideAsync("t", approve, reason: "seen");

        Assert.Equal(0, Kept());
    }

    [Fact]
    public async Task With_no_setting_an_author_keeps_no_session()
    {
        _repo.WriteConfig(SimulatedTestRepo.DefaultConfig);
        _repo.Commit("fresh sessions");
        var provider = Provider();
        var driver = _repo.Driver(provider);

        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });
        await driver.SendBackAsync("t", "again");

        Assert.All(provider.Requests, r => Assert.Null(r.Session));
        Assert.All(Starts(), Assert.Null);
        Assert.NotEqual(Authored(provider)[0].WorkingDirectory, Authored(provider)[1].WorkingDirectory);
    }

    [Fact]
    public async Task A_session_is_removed_by_the_provider_that_made_it_after_the_step_has_moved_to_another()
    {
        var first = Provider();
        var second = Provider();
        var driver = _repo.Driver(first);
        driver.RegisterProvider(new PlanWorkflowTests.SecondProvider(second));
        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });
        var made = Authored(first)[0].Session!.SessionId;

        var moved = Writing with { Steps = [Writing.Steps[0] with { Assignment = new ModelChoice("strong", "second", "model-b", 2, null) }, .. Writing.Steps.Skip(1)] };
        File.WriteAllText(Path.Combine(_repo.TasksDirectory, "t", "workflow.json"), SalonJson.Serialize(moved));
        await driver.SendBackAsync("t", "again");

        Assert.Equal(FreshBecause.OtherProvider, Starts()[1]!.Fresh);
        Assert.Equal([Authored(second)[0].Session!.SessionId + ".txt"], Directory.GetFiles(_sessions.Path).Select(Path.GetFileName));
        Assert.NotEqual(made, Authored(second)[0].Session!.SessionId);
    }

    [Fact]
    public async Task A_session_that_cannot_be_removed_fails_nothing()
    {
        var driver = _repo.Driver(new Unremovable(Provider()));
        await driver.StartAsync(Writing, new TaskOptions { TaskId = "t" });

        await driver.DecideAsync("t", true, reason: "seen");

        Assert.Equal(TaskOutcome.Approved, TaskState.Fold(_repo.Events("t")).Outcome);
    }

    private sealed class Unremovable(FakeProvider provider) : IAgentProvider, ISessionRemover
    {
        public string Name => provider.Name;
        public ProviderCapabilities Capabilities => provider.Capabilities;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) =>
            provider.RunStepAsync(request, cancellationToken);

        public Task RemoveSessionAsync(string sessionId, CancellationToken cancellationToken) =>
            throw new IOException("the session is held");
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
