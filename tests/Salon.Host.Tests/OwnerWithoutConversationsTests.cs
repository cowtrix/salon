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
public sealed class OwnerWithoutConversationsTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private static readonly Address One = new("TST", "PL", 1);

    [Fact]
    public async Task An_approved_plan_whose_owner_is_on_a_provider_without_conversations_starts_its_ready_step_with_its_line_and_shows_its_gate()
    {
        using var world = new SimulatedDesk();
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
        world.Repo.ConfigureUserName("test");
        world.Repo.Write(Document, "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n");
        world.Repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(world.Repo.Root, world.Repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var commands = new Commands(world);
        var runner = PlanRunners.Answering(
            new FixedRepositories(new ListedRepository(world.Key, world.Repo.Root)),
            commands,
            world.Repo.Source,
            dataFolder: world.Home,
            owners: _ => TestEngine.OwnerNews(world.Home, world.Key, world.Repo.Root, world.Repo.Source));

        Assert.Equal(0, await runner.RunOnceAsync());
        Assert.Equal(1, commands.Turns);
        var conversation = ConversationHost.Read(OwnerRoom.Folder(world.Home, world.Key, One));
        Assert.Contains("cannot hold a conversation", conversation.LastProblem);
        Assert.Contains("fake", conversation.LastProblem);

        Assert.Equal(1, await runner.RunOnceAsync());
        Assert.Equal(["TST-PL-1b"], commands.Started);
        Assert.StartsWith("Two.\n\nThe step's line, as the user approved it: Two.", world.Repo.Events("s1").OfType<TaskStarted>().Single().Description);

        await runner.RunOnceAsync();
        await runner.Checks;
        var log = new PlanLog(world.Repo.Root, One);
        Assert.Equal(new PlanLanding("c", world.Repo.Rev("tst/pl-1")), log.State().Landing);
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
