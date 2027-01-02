using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class LimitResetTests
{
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static readonly TimeSpan Hour = TimeSpan.FromHours(1);

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    /// <summary>Keeps what was asked to be resumed, and answers as told without touching any log.</summary>
    private sealed class Asking(Func<string, CommandOutcome>? answer = null) : IPlanCommands
    {
        public List<string> Asked { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> ResumeTaskAsync(string repository, string taskId)
        {
            Asked.Add(taskId);
            return Task.FromResult(answer?.Invoke(taskId) ?? new CommandOutcome(true, ""));
        }
    }

    private static Driver DriverOf(SimulatedTestRepo repo, Clock clock, DateTimeOffset? resets) =>
        repo.Driver(new FakeProvider(Script(Passing with { Limit = new FakeLimit { ResetsAt = resets } })), clock);

    private static Task Stop(SimulatedTestRepo repo, Clock clock, DateTimeOffset? resets, string id = "r") =>
        DriverOf(repo, clock, resets).StartAsync(Reviewed, new TaskOptions { TaskId = id });

    private static Task StopAgain(SimulatedTestRepo repo, Clock clock, DateTimeOffset? resets) =>
        DriverOf(repo, clock, resets).ResumeAsync("r");

    private static PlanRunner Server(SimulatedTestRepo repo, IPlanCommands commands, Clock clock) =>
        TestEngine.Runner(new FixedRepositories(new ListedRepository("repo", repo.Root)), commands, repo.Source, clock);

    private static IReadOnlyList<string> Due(SimulatedTestRepo repo, Clock clock) =>
        [.. TestEngine.LimitResets(repo.Root, repo.Source).Due(clock.Now).Select(d => d.TaskId)];

    private static void Rewrite(SimulatedTestRepo repo, Func<TaskEvent, TaskEvent> change)
    {
        var log = Path.Combine(repo.TasksDirectory, "r", "events.jsonl");
        var lines = File.ReadAllLines(log);
        File.WriteAllText(log, "");
        var store = new EventStore(log);
        foreach (var e in lines.Select(SalonJson.ParseEvent))
        {
            store.Append(change(e));
        }
    }

    [Fact]
    public async Task A_task_is_due_once_its_reset_has_passed_and_not_before()
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now + Hour);
        var commands = new Asking();
        var server = Server(repo, commands, clock);

        clock.Now += Hour - TimeSpan.FromSeconds(1);
        await server.RunOnceAsync();
        Assert.Empty(commands.Asked);

        clock.Now += TimeSpan.FromSeconds(1);
        await server.RunOnceAsync();
        Assert.Equal(["r"], commands.Asked);
    }

    [Fact]
    public async Task A_task_stopped_again_waits_for_the_new_time_and_with_none_a_quarter_of_an_hour()
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now + Hour);
        var commands = new Asking();
        var server = Server(repo, commands, clock);
        clock.Now += Hour;
        await server.RunOnceAsync();

        await StopAgain(repo, clock, clock.Now + Hour);
        await server.RunOnceAsync();
        Assert.Single(commands.Asked);

        clock.Now += Hour;
        await server.RunOnceAsync();
        Assert.Equal(2, commands.Asked.Count);

        await StopAgain(repo, clock, null);
        clock.Now += TimeSpan.FromMinutes(15) - TimeSpan.FromSeconds(1);
        await server.RunOnceAsync();
        Assert.Equal(2, commands.Asked.Count);

        clock.Now += TimeSpan.FromSeconds(1);
        await server.RunOnceAsync();
        Assert.Equal(3, commands.Asked.Count);
    }

    [Fact]
    public async Task A_new_stop_is_asked_for_though_the_one_before_was_asked_for_a_moment_ago()
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now + Hour);
        var commands = new Asking();
        var server = Server(repo, commands, clock);
        clock.Now += Hour;
        await server.RunOnceAsync();

        await StopAgain(repo, clock, clock.Now + TimeSpan.FromSeconds(1));
        clock.Now += TimeSpan.FromSeconds(1);
        await server.RunOnceAsync();

        Assert.Equal(["r", "r"], commands.Asked);
    }

    [Theory]
    [InlineData("done")]
    [InlineData("refused")]
    [InlineData("thrown")]
    public async Task A_stop_asked_for_is_left_for_a_while_and_keeps_no_other_task_from_its_turn(string answer)
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now + Hour, "a");
        await Stop(repo, clock, clock.Now + Hour, "b");
        var commands = new Asking(_ => answer == "thrown" ? throw new InvalidOperationException("held") : new CommandOutcome(answer == "done", "held"));
        var server = Server(repo, commands, clock);
        clock.Now += Hour;

        await server.RunOnceAsync();
        await server.RunOnceAsync();
        Assert.Equal(["a", "b"], commands.Asked.Order());

        clock.Now += PlanScheduler.Patience;
        await server.RunOnceAsync();
        Assert.Equal(4, commands.Asked.Count);
    }

    [Fact]
    public async Task A_resumed_task_is_not_due()
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now + Hour);
        var resets = TestEngine.LimitResets(repo.Root, repo.Source);
        clock.Now += Hour;
        Assert.Single(resets.Due(clock.Now));

        new EventStore(Path.Combine(repo.TasksDirectory, "r", "events.jsonl"))
            .Append(new ProviderLimitResumed { Seq = repo.Events("r")[^1].Seq + 1, At = clock.Now });

        Assert.Empty(resets.Due(clock.Now));
    }

    // The server asks every few seconds of every task there has ever been.
    [Fact]
    public async Task A_log_nothing_was_added_to_is_not_opened_again()
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now + Hour);
        var resets = TestEngine.LimitResets(repo.Root, repo.Source);
        clock.Now += Hour;
        Assert.Single(resets.Due(clock.Now));
        var opened = EventStore.LogsOpened(repo.TasksDirectory);

        Assert.Single(resets.Due(clock.Now));

        Assert.Equal(opened, EventStore.LogsOpened(repo.TasksDirectory));
    }

    [Fact]
    public async Task A_task_given_up_is_not_due()
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now + Hour);

        await repo.Driver(new FakeProvider(Script(Passing)), clock).GiveUpAsync("r", "not wanted");
        clock.Now += Hour;

        Assert.Empty(Due(repo, clock));
    }

    [Fact]
    public async Task A_task_of_a_plan_is_due_too()
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now + Hour);

        Rewrite(repo, e => e is TaskStarted started ? started with { Plan = "TST-PL-1" } : e);
        clock.Now += Hour;

        Assert.Equal(["r"], Due(repo, clock));
    }

    [Fact]
    public async Task A_reset_already_past_when_the_stop_was_recorded_is_waited_on_a_while()
    {
        using var repo = new SimulatedTestRepo();
        var clock = new Clock();
        await Stop(repo, clock, clock.Now - Hour);

        Assert.Empty(Due(repo, clock));

        clock.Now += LimitRetry.PastReset;
        Assert.Equal(["r"], Due(repo, clock));
    }
}
