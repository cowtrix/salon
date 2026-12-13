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
        await using var app = Program.MockApp(world, port: 0);

        var moves = app.Services.GetRequiredService<IPlanMoves>();

        Assert.Same(world, moves);
        await RefusesEach(moves);
    }

    // On git: the server is built, which can be given no other source control.
    [Trait("Tier", "process")]
    [Fact]
    public async Task A_host_whose_commands_make_no_plan_moves_refuses_each()
    {
        using var repo = new TestRepo();
        await using var app = HostApp.Build(FixedRepositories.Of(repo.Root, RealGit.Source), port: 0, RealGit.Source, new InnerCommands());

        await RefusesEach(app.Services.GetRequiredService<IPlanMoves>());
    }

    // On git: a task of the plan is driven by a started `salon`, and the server is built, which takes no other source control.
    [Trait("Tier", "process")]
    [Fact]
    public async Task The_server_offers_the_moves_and_declining_there_ends_a_task_of_the_plan()
    {
        using var launch = new LaunchRepo(fake: TestRepo.Script(TestRepo.Failing));
        launch.Repo.Write(Document, Text);
        launch.Repo.Commit("A plan");
        PlanApprovals.Approve(launch.Repo.Root, RealGit.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var listed = new FixedRepositories(new ListedRepository("repo", launch.Repo.Root));
        var commands = new MachineCommands(listed, null, "dotnet", [HeldTask.Cli]);
        var started = await launch.Launcher.StartAsync("Do it.", "direct", null, steps: ["TST-PL-1a"]);
        Assert.True(started.Done, started.Message);
        launch.WaitUntilAtRest(started.TaskId!);

        await using var app = HostApp.Build(listed, port: 0, RealGit.Source, commands);
        var moves = app.Services.GetRequiredService<IPlanMoves>();
        Assert.IsType<PlanMoves>(moves);
        var outcome = await moves.DeclineAsync("repo", One, "not wanted");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Contains(launch.Repo.Events(started.TaskId!), e => e is GivenUp { Reason: "Plan TST-PL-1 was declined." });
        Assert.True(Assert.Single(new PlanLog(launch.Repo.Root, One).State().Tasks).Dropped);
        Assert.False(await commands.EndTaskAsync("repo", started.TaskId!, "again"));
        Assert.False(await commands.EndTaskAsync("other", started.TaskId!, "unlisted"));
    }
}
