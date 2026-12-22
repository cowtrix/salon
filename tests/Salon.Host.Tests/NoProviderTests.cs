using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;

namespace Salon.Host.Tests;

/// <summary>A repository whose salon.json names no provider: nothing runs on one by default. Each test here starts the stand-in, through the launcher.</summary>
[Trait("Tier", "process")]
public class NoProviderTests
{
    internal static void NameNone(SimulatedTestRepo repo, params (string, string)[] options) =>
        repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Provider = null, ProviderOptions = options.ToDictionary(o => o.Item1, o => o.Item2) });

    internal static void AssertAdvice(string text)
    {
        Assert.Contains("\"provider\"", text);
        Assert.Contains("claude-code", text);
        Assert.Contains("fake", text);
    }

    [Fact]
    public async Task A_start_from_the_page_is_refused_with_advice_and_nothing_is_launched_or_written()
    {
        using var launch = new SimulatedLaunch();
        NameNone(launch.Repo);

        var outcome = await launch.Launcher.StartAsync("Do it", "direct", null);

        Assert.False(outcome.Done);
        AssertAdvice(outcome.Message);
        Assert.Empty(launch.StandIn.Launches);
        Assert.False(Directory.Exists(launch.Repo.TasksDirectory) && Directory.GetFileSystemEntries(launch.Repo.TasksDirectory).Length > 0);
    }

    [Fact]
    public async Task An_owners_turn_is_refused_with_advice_and_what_the_person_said_is_kept()
    {
        using var launch = new SimulatedLaunch();
        NameNone(launch.Repo, ("script", launch.Script));
        launch.Repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n");
        launch.Repo.Commit("A plan");
        PlanApprovals.Approve(launch.Repo.Root, launch.Repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        var listed = new RepositoryList(launch.Home.Path, launch.Repo.Source).Add(launch.Repo.Root);

        var (exit, output) = await InProcessSalon.RunAsync(launch.Repo.Root, launch.Home.Path, launch.Repo.Source, "plan", "owner", "TST-PL-1", "hello owner");

        Assert.Equal(Program.SetupFailed, exit);
        AssertAdvice(output);
        var folder = OwnerRoom.Folder(launch.Home.Path, listed.Key, new Address("TST", "PL", 1));
        Assert.Equal([(ConversationState.Human, "hello owner")], ConversationHost.Read(folder).Lines.Select(l => (l.From, l.Text)));
        AssertAdvice(ConversationHost.Read(folder).LastProblem!);
    }

}

/// <summary>What still runs where salon.json names no provider and what is refused, in the first tier: no process starts.</summary>
public class NoProviderCommandTests
{
    [Fact]
    public async Task A_Desk_turn_is_refused_with_advice_and_what_the_person_said_is_kept()
    {
        using var world = new SimulatedDesk();
        NoProviderTests.NameNone(world.Repo, ("script", world.Script));

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "hello there");

        Assert.Equal(Program.SetupFailed, exit);
        NoProviderTests.AssertAdvice(output);
        Assert.Equal([(ConversationState.Human, "hello there")], world.State.Lines.Select(l => (l.From, l.Text)));
        NoProviderTests.AssertAdvice(Assert.Single(world.Log.OfType<TurnRefused>()).Problem);
        Assert.DoesNotContain(world.Log, e => e is TurnStarted);
    }

    private static void MapDesk(SimulatedDesk world, string provider, string model, string id) =>
        world.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "claude-code",
            ProviderOptions = new Dictionary<string, string> { ["script"] = world.Script },
            Providers = new Dictionary<string, ProviderModels>
            {
                [provider] = new(new Dictionary<string, string> { [model] = id }, new Dictionary<string, double>()),
            },
            RoleModels = new Dictionary<string, string> { ["desk"] = $"{provider}/{model}" },
        });

    [Fact]
    public async Task A_Desk_whose_role_names_a_model_of_another_configured_provider_runs_its_turn_on_that_provider()
    {
        using var world = new SimulatedDesk(new FakeReply { When = "hello", Say = "Hi" });
        MapDesk(world, "fake", "small", "fake-small");

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "hello there");

        Assert.True(exit == Program.Ok, output);
        Assert.Equal("fake", Assert.Single(world.Log.OfType<TurnStarted>()).Provider);
    }

    [Fact]
    public async Task A_Desk_whose_role_names_a_provider_without_conversations_is_refused_naming_those_that_can_and_the_person_is_kept()
    {
        using var world = new SimulatedDesk();
        MapDesk(world, "codex", "small", "gpt-small");

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "hello there");

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains("'codex' cannot hold a conversation", output);
        Assert.Contains("claude-code", output);
        Assert.Contains("fake", output);
        Assert.Equal([(ConversationState.Human, "hello there")], world.State.Lines.Select(l => (l.From, l.Text)));
        Assert.DoesNotContain(world.Log, e => e is TurnStarted or TurnFinished);
    }

    [Fact]
    public async Task A_task_started_with_its_own_provider_runs_where_salon_json_names_none()
    {
        using var world = new SimulatedDesk();
        NoProviderTests.NameNone(world.Repo);

        var (exit, output) = await world.RunAsync("task", "direct", "--provider", "fake", "--script", world.Script, "--task-id", "mine", "--wait");

        Assert.True(exit == Program.Ok, output);
        Assert.Equal("fake", Assert.IsType<TaskStarted>(world.Repo.Events("mine")[0]).Provider);
    }

    [Fact]
    public async Task An_earlier_task_resumes_where_salon_json_now_names_no_provider()
    {
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with { Provider = "fake" });
        var clock = new Clock(new DateTimeOffset(2100, 1, 1, 12, 0, 0, TimeSpan.Zero));
        var limited = SimulatedTestRepo.Passing with { Limit = new FakeLimit { ResetsAt = clock.Now.AddHours(1) } };
        var stopped = await repo.Driver(new FakeProvider(SimulatedTestRepo.Script(limited)), clock)
            .StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "old", ProviderName = "fake" });
        Assert.Equal(TaskOutcome.ProviderLimit, stopped.Outcome);
        NoProviderTests.NameNone(repo);
        clock.Now = clock.Now.AddHours(2);

        var resumed = await repo.Driver(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)), clock).ResumeAsync("old");

        Assert.NotEqual(TaskOutcome.ProviderLimit, resumed.Outcome);
    }

    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
