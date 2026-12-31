using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;

namespace Salon.Host.Tests;

public class PlanMovesHostTests
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static async Task RefusesEach(IPlanMoves moves)
    {
        CommandOutcome[] outcomes =
        [
            await moves.ApproveLandingAsync("repo", One),
            await moves.SendBackLandingAsync("repo", One, "note"),
            await moves.RejectLandingAsync("repo", One, ""),
            await moves.ApproveChangeAsync("repo", One, 1),
            await moves.RejectChangeAsync("repo", One, 1, ""),
            await moves.AddPlanBudgetAsync("repo", One, 5),
            await moves.DeclineAsync("repo", One, ""),
        ];
        Assert.All(outcomes, outcome => Assert.Equal(new CommandOutcome(false, "This server cannot do that."), outcome));
    }

    [Fact]
    public async Task The_mock_refuses_each_move()
    {
        var world = Salon.Mock.Scenes.Load("three-repositories")!;
        await using var app = Program.MockApp(world, port: 0, TimeProvider.System);

        var moves = app.Services.GetRequiredService<IPlanMoves>();

        Assert.Same(world, moves);
        await RefusesEach(moves);
    }

    [Trait("Tier", "process")]
    [Fact]
    public async Task A_host_whose_commands_make_no_plan_moves_refuses_each()
    {
        using var repo = new SimulatedTestRepo();
        await using var app = HostApp.Build(Served.With(FixedRepositories.Of(repo.Root, repo.Source), repo.Source, new InnerCommands()), port: 0);

        await RefusesEach(app.Services.GetRequiredService<IPlanMoves>());
    }

    // Starts the stand-in for the task of the plan, which is then driven inside the test.
    [Trait("Tier", "process")]
    [Fact]
    public async Task The_server_offers_the_moves_and_declining_there_ends_a_task_of_the_plan()
    {
        using var launch = new SimulatedLaunch(SimulatedTestRepo.Script(SimulatedTestRepo.Failing));
        launch.Repo.Write(Document, Text);
        launch.Repo.Commit("A plan");
        PlanApprovals.Approve(launch.Repo.Root, launch.Repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var listed = new FixedRepositories(new ListedRepository("repo", launch.Repo.Root));
        var commands = new MachineCommands(listed, null, launch.Repo.Source, TestEngine.Of<OwnerRoomFactory>(launch.Repo.Source), TestEngine.Of<DeskRoomFactory>(launch.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(launch.Repo.Source), TestEngine.Of<SpendingLimitFactory>(launch.Repo.Source), launch.StandIn.FileName, launch.StandIn.Leading, null, launch.Home.Path, new PauseFile(launch.Home.Path), TimeProvider.System);
        var started = await launch.Launcher.StartAsync("Do it.", "direct", null, steps: ["TST-PL-1a"]);
        Assert.True(started.Done, started.Message);
        var taskId = SimulatedLaunch.Driven((await launch.RunLastAsync()).Output);

        await using var app = HostApp.Build(Served.With(listed, launch.Repo.Source, commands), port: 0);
        var moves = app.Services.GetRequiredService<IPlanMoves>();
        Assert.IsType<PlanMoves>(moves);
        // The command says nothing of driving and ends as escalated, which the server has to count as ended.
        launch.StandIn.Says("", exitCode: Program.Escalated);
        var outcome = await moves.DeclineAsync("repo", One, "not wanted");

        Assert.True(outcome.Done, outcome.Message);
        var decline = Assert.Single(launch.StandIn.Launches, l => l.Arguments.Contains("decline"));
        Assert.Equal(["decline", taskId, "--reason", "Plan TST-PL-1 was declined.", "--yes"], decline.Arguments);
        var (exitCode, output) = await launch.StandIn.RunAsync(decline, launch.Home.Path, launch.Repo.Source);
        Assert.True(exitCode == Program.Escalated, output);
        Assert.Contains(launch.Repo.Events(taskId), e => e is GivenUp { Reason: "Plan TST-PL-1 was declined." });
        Assert.True(Assert.Single(new PlanLog(launch.Repo.Root, One).State().Tasks).Dropped);
        launch.StandIn.Says("", exitCode: Program.SetupFailed, complains: "The task has ended.\n");
        Assert.False(await commands.EndTaskAsync("repo", taskId, "again"));
        var again = await launch.RunLastAsync();
        Assert.Equal(Program.SetupFailed, again.ExitCode);
        StandIn.NeverDriving(again.Output);
        Assert.False(await commands.EndTaskAsync("other", taskId, "unlisted"));
    }
}
