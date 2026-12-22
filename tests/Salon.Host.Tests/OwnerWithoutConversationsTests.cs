using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>
/// SAL-CN-12: where an owner's turn cannot be given, the server starts the ready step with its line and shows the gate.
/// The owner's turn is the real command, in the test, on a provider that holds no conversations.
/// </summary>
// Nothing here starts a process: the repository is simulated and the owner command runs in the test. TestTierTests marks a class
// as one that does where what its tests share (Approved, Commands) uses a helper type that makes a Driver: TestEngine, and
// DriverWithChecks through TestRepo.Driver. Marked for the class, not for each test, because it is the shared code it finds.
[Trait("Tier", "process")]
public sealed class OwnerWithoutConversationsTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private static readonly Address One = new("TST", "PL", 1);

    [Fact]
    public async Task An_approved_plan_whose_owner_is_on_a_provider_without_conversations_starts_its_ready_step_with_its_line()
    {
        using var world = new SimulatedDesk();
        var (commands, runner) = Approved(world, "- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n");

        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Equal(1, commands.Turns);
        // The server's own note of the failed turn follows the command's refusal as the last problem.
        var refused = new EventStore(Path.Combine(OwnerRoom.Folder(world.Home, world.Key, One), ConversationHost.LogFile)).ReadAll()
            .OfType<TurnRefused>().Select(r => r.Problem).First();
        Assert.Contains("cannot hold a conversation", refused);
        Assert.Contains("fake", refused);

        Assert.Equal(1, await runner.RunOnceAsync());
        Assert.Equal(["TST-PL-1b"], commands.Started);
        Assert.StartsWith("Two.\n\nThis is step TST-PL-1b", world.Repo.Events("s1").OfType<TaskStarted>().Single().Description);
    }

    [Fact]
    public async Task An_approved_plan_whose_owner_is_on_a_provider_without_conversations_shows_its_gate()
    {
        using var world = new SimulatedDesk();
        var (_, runner) = Approved(world, "- [ ] [[a]] One.\n- [ ] [[c]] {after a; gate} Land.\n");

        for (var pass = 0; pass < 8; pass++)
        {
            await runner.RunOnceAsync();
            await runner.Checks;
        }

        Assert.Equal(new PlanLanding("c", world.Repo.Rev("tst/pl-1")), new PlanLog(world.Repo.Root, One).State().Landing);
    }

    private static (Commands Commands, PlanRunner Runner) Approved(SimulatedDesk world, string steps)
    {
        world.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "fake",
            ProviderOptions = new Dictionary<string, string> { ["script"] = world.Script },
            Providers = new Dictionary<string, ProviderModels>
            {
                ["codex"] = new(new Dictionary<string, string> { ["small"] = "gpt-small" }, new Dictionary<string, double>()),
            },
            RoleModels = new Dictionary<string, string> { ["owner"] = "codex/small" },
        });
        world.Repo.CommitPath(SalonConfig.RelativePath, "A second provider");
        world.Repo.ConfigureUserName("test");
        world.Repo.Write(Document, "# A plan\n\n" + steps);
        world.Repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(world.Repo.Root, world.Repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var commands = new Commands(world);
        var runner = PlanRunners.Answering(
            new FixedRepositories(new ListedRepository(world.Key, world.Repo.Root)),
            commands,
            world.Repo.Source,
            dataFolder: world.Home,
            owners: _ => TestEngine.OwnerNews(world.Home, world.Key, world.Repo.Root, world.Repo.Source));
        return (commands, runner);
    }

    /// <summary>Gives the owner its turn as the command does, and starts each step's task to its end.</summary>
    private sealed class Commands(SimulatedDesk world) : IPlanCommands
    {
        public List<string> Started { get; } = [];

        public int Turns { get; private set; }

        public async Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step.Step);
            await world.Repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)))
                .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = $"s{Started.Count}", Steps = [step.Step], Description = step.Description });
            return new CommandOutcome(true, "");
        }

        public async Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan)
        {
            Turns++;
            var (exit, output) = await world.RunAsync(TaskLauncher.Detached, "plan", "owner", plan.ToString());
            return new CommandOutcome(exit == Program.Ok, output.Trim());
        }
    }
}
