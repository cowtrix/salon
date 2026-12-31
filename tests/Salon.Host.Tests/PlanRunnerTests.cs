using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

// A start or a resumption here starts the stand-in, and what was asked of it is then done on the simulation.
[Trait("Tier", "process")]
public class PlanRunnerTests
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n";

    private static void Approve(SimulatedLaunch launch)
    {
        launch.Repo.Write(Document, Text);
        launch.Repo.Commit("A plan");
        PlanApprovals.Approve(launch.Repo.Root, launch.Repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    private static SimulatedLaunch Approved()
    {
        var launch = new SimulatedLaunch();
        Approve(launch);
        return launch;
    }

    [Fact]
    public async Task A_scheduled_start_is_refused_with_advice_where_salon_json_names_no_provider()
    {
        using var launch = Approved();
        launch.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Provider = null });

        var outcome = await Commands(launch).StartStepAsync("repo", new StepToStart(One, "b", "direct", "Two.") { Text = "Two." });

        Assert.False(outcome.Done);
        Assert.Contains("\"provider\"", outcome.Message);
        Assert.Contains("claude-code", outcome.Message);
        Assert.Empty(launch.StandIn.Launches);
    }

    private static FixedRepositories Listed(SimulatedLaunch launch) => new(new ListedRepository("repo", launch.Repo.Root));

    private static MachineCommands Commands(SimulatedLaunch launch) =>
        new(Listed(launch), null, launch.Repo.Source, TestEngine.Of<OwnerRoomFactory>(launch.Repo.Source), TestEngine.Of<DeskRoomFactory>(launch.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(launch.Repo.Source), TestEngine.Of<SpendingLimitFactory>(launch.Repo.Source), launch.StandIn.FileName, launch.StandIn.Leading, null, launch.Home.Path, new PauseFile(launch.Home.Path), TimeProvider.System);

    private static PlanRunner Runner(SimulatedLaunch launch, IPlanCommands commands, TimeProvider? time = null) =>
        PlanRunners.Answering(Listed(launch), commands, launch.Repo.Source, time);

    /// <summary>Does the start of the task that was asked for, under the id the stand-in said was driven.</summary>
    private static async Task DoAsync(SimulatedLaunch launch, string taskId)
    {
        var asked = launch.StandIn.Launches[^1];
        var (_, output) = await launch.StandIn.RunAsync(asked with { Arguments = [.. asked.Arguments, "--task-id", taskId] }, launch.Home.Path, launch.Repo.Source);
        Assert.Equal(taskId, SimulatedLaunch.Driven(output));
    }

    /// <summary>Passes each start on, or refuses it, and keeps what was asked and answered.</summary>
    private sealed class Recording(IPlanCommands? inner) : IPlanCommands
    {
        public List<(string Repository, StepToStart Step, CommandOutcome Outcome)> Asked { get; } = [];

        public async Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            var outcome = inner is null ? new CommandOutcome(false, "refused") : await inner.StartStepAsync(repository, step);
            Asked.Add((repository, step, outcome));
            return outcome;
        }

        public List<(string TaskId, CommandOutcome Outcome)> Resumed { get; } = [];

        public async Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId)
        {
            var outcome = inner is null ? new CommandOutcome(false, "refused") : await inner.ResumeTaskAsync(repository, taskId);
            Resumed.Add((taskId, outcome));
            return outcome;
        }
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task The_server_starts_a_ready_step_once_and_its_task_is_merged_into_the_plans_branch()
    {
        using var launch = Approved();
        var commands = new Recording(Commands(launch));
        var runner = Runner(launch, commands);
        launch.StandIn.Says("driving b\n");

        Assert.Equal(1, await runner.RunOnceAsync());

        var (repository, step, outcome) = Assert.Single(commands.Asked);
        Assert.Equal(("repo", "TST-PL-1b", "reviewed"), (repository, step.Step, step.Workflow));
        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal([TaskLauncher.Detached, "task", "reviewed"], Assert.Single(launch.StandIn.Launches).Arguments[..3]);
        await DoAsync(launch, outcome.TaskId!);
        Assert.Equal(0, await runner.RunOnceAsync());
        var another = Runner(launch, commands);
        Assert.Equal(0, await another.RunOnceAsync());
        Assert.Single(commands.Asked);

        var started = Assert.IsType<TaskStarted>(launch.Repo.Events(outcome.TaskId!)[0]);
        Assert.Equal(("TST-PL-1", "reviewed"), (started.Plan, started.WorkflowId));
        Assert.Equal(["TST-PL-1b"], started.Steps);
        Assert.StartsWith("Two.", started.Description);
        var plan = new PlanLog(launch.Repo.Root, One).State();
        Assert.Equal(launch.Repo.Rev("tst/pl-1"), Assert.Single(plan.Tasks).Merged);
        Assert.Contains($"- [x] [[b]] {{by {started.Address}}} Two.", launch.Repo.Show("tst/pl-1", Document));
        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Single(commands.Asked);

        // Every step the gate waits on is done: the landing's checks are run and the gate is shown. Both runners
        // began them, and whichever took the checks' lock first runs them.
        await Task.WhenAll(runner.Checks, another.Checks);
        var log = new PlanLog(launch.Repo.Root, One);
        Assert.Equal(new PlanLanding("c", launch.Repo.Rev("tst/pl-1")), log.State().Landing);
        Assert.Null(log.State().Escalation);
        Assert.Equal(0, await runner.RunOnceAsync());
        await runner.Checks;
        Assert.Single(log.Read().OfType<LandingChecked>());
        var copies = launch.Repo.WorkingCopyCount();

        // The person sees what the landing holds and approves it: the repository's branch is moved up, the gate ticked.
        var main = launch.Repo.CheckedOutBranch()!;
        var was = launch.Repo.Head();
        var shown = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(launch.Repo.Root, shown, launch.Repo.Source).Show("TST-PL-1", TestEngine.Counting(launch.Repo.Root, launch.Repo.Source), dataFolder: null));
        Assert.Contains("A landing waits at gate c: Land.", shown.ToString());
        Assert.Contains("salon plan decide TST-PL-1 approve", shown.ToString());
        Assert.Contains($"+++ b/{Document}", File.ReadAllText(PlanLandings.DiffOf(log, "c")));

        var said = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(launch.Repo.Root, said, launch.Repo.Source).Decide("TST-PL-1", TestEngine.Counting(launch.Repo.Root, launch.Repo.Source), dataFolder: null));

        var landed = Assert.Single(log.State().Landed).Commit;
        Assert.Contains($"TST-PL-1 landed at gate c: {main} is at {landed[..12]}.", said.ToString());
        Assert.NotEqual(was, landed);
        Assert.Equal(main, launch.Repo.CheckedOutBranch());
        Assert.True(launch.Repo.IsAncestor(landed, "tst/pl-1"));
        // Gate c is the last, so the plan is finished and its move to done/ is committed on top of the landing.
        var finished = File.ReadAllText(Path.Combine(launch.Repo.Root, PlanFiles.Finished(Document)));
        Assert.Contains("- [x] [[c]] {gate} Land.", finished);
        Assert.Contains($"- [x] [[b]] {{by {started.Address}}} Two.", finished);
        Assert.Equal([new PlanLanding("c", landed)], log.State().Landed);
        Assert.Equal(copies, launch.Repo.WorkingCopyCount());
        Assert.Equal(0, await runner.RunOnceAsync());
        await runner.Checks;
        Assert.Single(log.Read().OfType<LandingChecked>());

        var again = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(launch.Repo.Root, again, launch.Repo.Source).Show("TST-PL-1", TestEngine.Counting(launch.Repo.Root, launch.Repo.Source), dataFolder: null));
        Assert.Contains("3 of 3 steps done.", again.ToString());
        Assert.Contains("Landed at gate c", again.ToString());
        Assert.Contains("No landing of TST-PL-1 waits", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(launch.Repo.Root, new StringWriter(), launch.Repo.Source).Decide("TST-PL-1", TestEngine.Counting(launch.Repo.Root, launch.Repo.Source), dataFolder: null)).Message);
    }

    [Fact]
    public async Task The_server_resumes_a_task_stopped_at_the_providers_limit_once_the_reset_has_passed()
    {
        using var launch = new SimulatedLaunch();
        var clock = new Clock(new DateTimeOffset(2100, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var limited = SimulatedTestRepo.Passing with { Limit = new FakeLimit { ResetsAt = clock.Now.AddHours(1) } };
        var driver = TestEngine.Driver(launch.Repo.Root, new FakeProvider(SimulatedTestRepo.Script(limited)), launch.Repo.Source, clock);
        // What salon resume makes its provider from, which passes where the one that started the task stopped.
        var provider = ConfigLoader.Load(launch.Repo.Root);
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "r", ProviderName = provider.Provider!, ProviderOptions = provider.ProviderOptions });
        var commands = new Recording(Commands(launch));
        var runner = Runner(launch, commands, clock);
        launch.StandIn.Says("driving r\n");

        await runner.RunOnceAsync();
        Assert.Empty(commands.Resumed);

        clock.Now = clock.Now.AddHours(1);
        await runner.RunOnceAsync();
        var (taskId, outcome) = Assert.Single(commands.Resumed);
        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal("r", taskId);
        await launch.RunLastAsync();
        await runner.RunOnceAsync();

        Assert.Single(commands.Resumed);
        Assert.Single(launch.Repo.Events("r").OfType<ProviderLimitResumed>());
        Assert.True(Assert.Single(launch.Repo.Events("r").OfType<StepFinished>(), s => s.StepId == "implement").Succeeded);
    }

    [Fact]
    public async Task A_server_that_can_start_tasks_runs_the_plans_and_one_that_only_shows_does_not()
    {
        using var launch = new SimulatedLaunch();
        await using var starts = HostApp.Build(Served.With(Listed(launch), launch.Repo.Source, Commands(launch)), 0);
        await using var shows = HostApp.Build(Served.With(Listed(launch), launch.Repo.Source), 0);

        Assert.Single(starts.Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<PlanRunner>());
        Assert.Empty(shows.Services.GetServices<Microsoft.Extensions.Hosting.IHostedService>().OfType<PlanRunner>());
    }

    [Fact]
    public async Task The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_taken_in()
    {
        var resolving = new FakeAttempt { Files = { ["src/existing.txt"] = "both\n", ["src/ok.txt"] = "pass" } };
        // No interval, so that a plan just approved takes main in as soon as main moves.
        using var launch = new SimulatedLaunch(SimulatedTestRepo.Script(resolving), takeInIntervalMinutes: 0);
        Approve(launch);
        var branch = launch.Repo.CheckedOutBranch()!;
        launch.Repo.CheckOutBranch("tst/pl-1");

        // Only the one file is committed: the plan's log is in the checkout, and is not ignored here.
        launch.Repo.Write("src/existing.txt", "the plan's\n");
        var was = launch.Repo.CommitPath("src/existing.txt", "The plan's change");
        launch.Repo.CheckOutBranch(branch);
        launch.Repo.Write("src/existing.txt", "the repository's\n");
        var main = launch.Repo.CommitPath("src/existing.txt", "The repository's change");
        var commands = new Recording(Commands(launch));
        var runner = Runner(launch, commands);
        launch.StandIn.Says("driving mend\n");

        Assert.Equal(1, await runner.RunOnceAsync());

        var (_, step, outcome) = Assert.Single(commands.Asked);
        Assert.True(step.Mend);
        Assert.True(outcome.Done, outcome.Message);
        var asked = Assert.Single(launch.StandIn.Launches);
        Assert.Equal([TaskLauncher.Detached, "task", "reviewed"], asked.Arguments[..3]);
        Assert.Equal("TST-PL-1", asked.After("--mend"));
        await DoAsync(launch, outcome.TaskId!);
        // The look after the mend takes in the repository's branch, which the mend's own address moved, and starts
        // nothing.
        Assert.Equal(0, await runner.RunOnceAsync());
        var log = new PlanLog(launch.Repo.Root, One);
        Assert.Null(log.State().Conflict);
        Assert.Equal(launch.Repo.Rev("tst/pl-1"), Assert.Single(log.Read().OfType<BranchTookIn>()).Commit);
        var started = Assert.IsType<TaskStarted>(launch.Repo.Events(outcome.TaskId!)[0]);
        Assert.Equal(("TST-PL-1", main, "reviewed"), (started.Plan, started.Mend, started.WorkflowId));
        Assert.Equal([was, main], launch.Repo.Parents(started.BaseCommit!));
        launch.Repo.CreateBranchAt("mend-base", started.BaseCommit!);
        var begun = launch.Repo.Show("mend-base", "src/existing.txt");
        Assert.StartsWith("<<<<<<< ", begun);
        Assert.Contains("the plan's\n=======\nthe repository's\n>>>>>>> ", begun.ReplaceLineEndings("\n"));
        Assert.True(launch.Repo.IsAncestor(main, "tst/pl-1"));
        Assert.Equal("both", launch.Repo.Show("tst/pl-1", "src/existing.txt").Trim());

        // The mend's own address moved the repository's branch, by the catalogue alone.
        Assert.Equal(main, launch.Repo.Before(launch.Repo.Head()));
        Assert.Equal([Catalogue.RelativePath], launch.Repo.ChangedIn(launch.Repo.Head()));

        // The next look starts the step, which does not wait for the checks of that taking in.
        Assert.Equal(1, await runner.RunOnceAsync());
        Assert.Equal("TST-PL-1b", commands.Asked[^1].Step.Step);
        await runner.Checks;
        Assert.Null(log.State().Owed);
        Assert.Null(log.State().Escalation);
    }
}

public class PlanRunnerSimulatedTests
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n";

    private static SimulatedTestRepo Approved()
    {
        // No interval, so that a plan just approved takes main in as soon as main moves.
        var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with { TakeInIntervalMinutes = 0 });
        repo.Write(Document, Text);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static PlanRunner Runner(SimulatedTestRepo repo, IPlanCommands commands, TimeProvider? time = null) =>
        PlanRunners.Answering(new FixedRepositories(new ListedRepository("repo", repo.Root)), commands, repo.Source, time);

    /// <summary>Refuses each start, and keeps what was asked.</summary>
    private sealed class Refusing : IPlanCommands
    {
        public List<StepToStart> Asked { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Asked.Add(step);
            return Task.FromResult(new CommandOutcome(false, "refused"));
        }

        public Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId) => Task.FromResult(new CommandOutcome(false, "refused"));
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Keeps what was asked to be resumed, and starts nothing.</summary>
    private sealed class Resuming : IPlanCommands
    {
        public List<string> Asked { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId)
        {
            Asked.Add(taskId);
            return Task.FromResult(new CommandOutcome(true, ""));
        }
    }

    /// <summary>Drives a task until the step named has started, and leaves it there as a driver that died would.</summary>
    private static async Task DiesAt(SimulatedTestRepo repo, string step, string id, bool start = false, bool ofPlan = true)
    {
        var driver = repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)));
        driver.Probe = (point, at, _) => point == DriverPoint.AfterStepStarted && at == step;
        await Assert.ThrowsAsync<DriverInterruptedException>(() => start
            ? driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = id, Steps = ofPlan ? ["TST-PL-1b"] : [] })
            : driver.ResumeAsync(id));
    }

    /// <summary>What a server that has just started asks to have resumed, over two looks.</summary>
    private static async Task<IReadOnlyList<string>> ResumedByANewServer(SimulatedTestRepo repo, Func<string, bool>? gone = null)
    {
        var commands = new Resuming();
        var runner = PlanRunners.Answering(new FixedRepositories(new ListedRepository("repo", repo.Root)), commands, repo.Source, gone: gone);
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        await runner.Checks;
        return commands.Asked;
    }

    [Fact]
    public async Task A_new_server_resumes_a_stalled_task_of_a_plan_or_of_none_once_until_a_step_of_it_finishes()
    {
        using var repo = Approved();
        await DiesAt(repo, "implement", "planned", start: true);
        await DiesAt(repo, "implement", "planless", start: true, ofPlan: false);

        Assert.Empty(await ResumedByANewServer(repo, gone: _ => false));
        Assert.Equal(["planless", "planned"], (await ResumedByANewServer(repo)).Order());

        // Taken up and dead again with no step finished: it is left to the person, however often the server starts.
        await DiesAt(repo, "implement", "planned");
        await DiesAt(repo, "implement", "planless");
        Assert.Empty(await ResumedByANewServer(repo));

        await DiesAt(repo, "review", "planned");
        await DiesAt(repo, "review", "planless");
        Assert.Equal(["planless", "planned"], (await ResumedByANewServer(repo)).Order());
    }

    [Fact]
    public async Task A_new_server_leaves_the_stalled_task_of_a_declined_plan()
    {
        using var repo = Approved();
        await DiesAt(repo, "implement", "planned", start: true);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new PlanDeclined { By = "test", Commit = "1111111111", Tag = "declined" });

        Assert.Empty(await ResumedByANewServer(repo));
    }

    [Fact]
    public async Task A_stalled_task_is_held_back_at_the_repositorys_limit_and_resumed_once_more_is_allowed()
    {
        using var repo = Approved();
        using var folder = new TempFolder();
        var data = folder.Path;
        await DiesAt(repo, "review", "planned", start: true);
        var config = SimulatedTestRepo.DefaultConfig with { Limit = new LimitConfig { Tokens = 1 } };
        repo.WriteConfig(config);
        var commands = new Resuming();
        var clock = new Clock(DateTimeOffset.UtcNow);
        // What the Desk spent counts too: the task's own log reports no tokens.
        var desk = new EventStore(Path.Combine(DeskRoom.Folder(data, "repo"), ConversationHost.LogFile));
        desk.Append(new TurnStarted { Seq = 1, Turn = 1, SessionId = "s", Provider = "fake", Model = "model-a", At = clock.Now });
        desk.Append(new TurnUsage { Seq = 2, Turn = 1, InputTokens = 100, At = clock.Now });
        var runner = PlanRunners.Answering(new FixedRepositories(new ListedRepository("repo", repo.Root)), commands, repo.Source, clock, data);

        await runner.RunOnceAsync();
        Assert.Empty(commands.Asked);

        TestEngine.Of<SpendingLimitFactory>(repo.Source, clock).Listed(data, "repo", repo.Root).Allow(config, 1000);
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        await runner.Checks;

        Assert.Equal(["planned"], commands.Asked);
    }

    [Fact]
    public async Task A_start_that_is_refused_is_not_made_again_until_a_while_has_passed()
    {
        using var repo = Approved();
        var starts = new Refusing();
        var clock = new Clock(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));
        var runner = Runner(repo, starts, clock);

        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Single(starts.Asked);

        clock.Now += PlanScheduler.Patience;
        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Equal(2, starts.Asked.Count);
        Assert.Empty(new PlanLog(repo.Root, One).State().Tasks);
    }

    [Fact]
    public async Task The_server_takes_the_repositorys_branch_into_the_plans_runs_the_checks_and_starts_the_step()
    {
        using var repo = Approved();
        repo.Write("src/ok.txt", "pass\n");
        repo.Commit("The repository moves");
        var main = repo.Head();
        var starts = new Refusing();
        var runner = Runner(repo, starts);

        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Empty(starts.Asked);
        Assert.Equal(main, repo.Resolve("tst/pl-1"));
        Assert.Equal(main, repo.Head());

        await runner.Checks;

        var plan = new PlanLog(repo.Root, One).State();
        Assert.Null(plan.Owed);
        Assert.Null(plan.Escalation);
        Assert.Equal([main], plan.Checked);
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Equal("TST-PL-1b", Assert.Single(starts.Asked).Step);
    }

    [Fact]
    public async Task A_repositorys_branch_that_fails_the_plans_checks_once_taken_in_starts_nothing()
    {
        using var repo = Approved();
        repo.Write("notes.txt", "moved\n");
        repo.Commit("The repository moves");
        var starts = new Refusing();
        var runner = Runner(repo, starts);

        Assert.Equal(0, await runner.RunOnceAsync());
        await runner.Checks;

        Assert.Equal("test", new PlanLog(repo.Root, One).State().Escalation?.Check);
        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Equal(0, await Runner(repo, starts).RunOnceAsync());
        Assert.Empty(starts.Asked);
    }

    [Fact]
    public async Task A_repository_with_no_plan_is_asked_for_nothing()
    {
        using var repo = new SimulatedTestRepo();
        var starts = new Refusing();

        Assert.Equal(0, await Runner(repo, starts).RunOnceAsync());

        Assert.Empty(starts.Asked);
    }
}
