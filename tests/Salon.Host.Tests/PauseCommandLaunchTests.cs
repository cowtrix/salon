using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>What salon starts for a resume, and that a resume no person asked of a task leaves its pause.</summary>
// Each test here starts the stand-in; what was asked of it is then done on the simulation.
[Trait("Tier", "process")]
public sealed class PauseCommandLaunchTests
{
    private static ListedRepository Listed(SimulatedLaunch launch) => new("repo", launch.Repo.Root);

    private static MachineCommands Commands(SimulatedLaunch launch) =>
        new(new FixedRepositories(Listed(launch)), null, launch.Repo.Source, TestEngine.Of<OwnerRoomFactory>(launch.Repo.Source), TestEngine.Of<DeskRoomFactory>(launch.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(launch.Repo.Source), TestEngine.Of<SpendingLimitFactory>(launch.Repo.Source), launch.StandIn.FileName, launch.StandIn.Leading, null, launch.Home.Path, new PauseFile(launch.Home.Path), TimeProvider.System);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_dispatch_or_the_server_resuming_a_task_leaves_its_own_pause(bool server)
    {
        using var launch = new SimulatedLaunch();
        var taskId = await launch.TaskAsync();
        var log = Path.Combine(launch.Folder(taskId), "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log)[..^2]);
        var pauses = new PauseFile(launch.Home.Path);
        var repository = launch.Repo.Source.Open(launch.Repo.Root, new("test", "test@localhost"));
        pauses.Pause(repository, PauseNode.Task(taskId));

        if (server)
        {
            await Commands(launch).ResumeTaskAsync("repo", taskId);
        }
        else
        {
            await launch.Launcher.Specialists.Resume(taskId, CancellationToken.None);
        }

        var (exit, output) = await launch.RunLastAsync();

        Assert.NotEqual(0, exit);
        Assert.Contains("is paused", output);
        Assert.True(pauses.Look(repository, PauseSubject.Task(taskId, null, null)).Own);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_resumed_Specialist_has_its_tasks_go_on(bool page)
    {
        using var launch = new SimulatedLaunch();
        const string name = "migration";
        launch.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/**"] } },
        });
        launch.Repo.Write($"docs/salon/specialists/{name}.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        launch.Repo.Commit("define");
        var repository = launch.Repo.Source.Open(launch.Repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(launch.Home.Path);
        Assert.Null(activations.Activate(repository, name, activations.Look(repository, name).Difference!).Refusal);

        var folder = Path.Combine(launch.Repo.TasksDirectory, "delegated");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("docs")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        log.Append(new TaskStarted { TaskId = "delegated", WorkflowId = "docs", BaseCommit = "1111111111", TaskBranch = "salon/delegated", Specialist = name, Seq = 1 });
        log.Append(new TaskPaused { Held = [], Seq = 2 });
        Assert.Null(new SpecialistControls(launch.Home.Path, "repo", TestEngine.Of<LandedWork>(launch.Repo.Source)).Pause(repository, name).Refusal);

        if (page)
        {
            var commands = Commands(launch);
            var outcome = await new SpecialistCommands(
                new FixedRepositories(Listed(launch)), launch.Repo.Source, launch.Home.Path, TimeProvider.System,
                TestEngine.Of<SpendingLimitFactory>(launch.Repo.Source), TestEngine.Of<LandedWork>(launch.Repo.Source), tasks: null, turns: () => commands,
                TestEngine.Of<PauseMovesFactory>(launch.Repo.Source)).ResumeAsync("repo", name);
            Assert.True(outcome.Done, outcome.Message);
        }
        else
        {
            var other = new OtherSalon(launch.StandIn.FileName, launch.StandIn.Leading);
            var (exit, output) = await InProcessSalon.RunAsync(
                launch.Repo.Root, launch.Home.Path, launch.Repo.Source, services => services.AddSingleton(other), "resume", name);
            Assert.True(exit == Program.Ok, output);
        }

        Assert.False(activations.Look(repository, name).Paused);
        Assert.Equal([TaskLauncher.Detached, "resume", "delegated", "--keep-pause"], launch.StandIn.Launches[^1].Arguments);
    }
}
