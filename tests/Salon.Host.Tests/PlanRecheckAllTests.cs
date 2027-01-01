using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>A plan whose first step merged and whose checks passed, so that none failed: what a full run does there.</summary>
public sealed class PlanRecheckAllTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private readonly SimulatedTestRepo _repo = new();
    private readonly DataFolder _data = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private async Task Merged()
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, Text);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await _repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
    }

    private Task<(int ExitCode, string Output)> Recheck(SimulatedChecks checks, params string[] more) =>
        InProcessSalon.RunAsync(_repo.Root, _data.Path, _repo.Source, services => services.AddSingleton<ICommandRunner>(checks), ["plan", "recheck", One.ToString(), .. more]);

    private PlanMoves Moves(SimulatedChecks checks)
    {
        var branches = new ServiceCollection().AddSalonEngine().AddSingleton(_repo.Source).AddSingleton(TimeProvider.System)
            .AddSingleton<ICommandRunner>(checks).BuildServiceProvider().GetRequiredService<PlanBranchesFactory>();
        return new PlanMoves(new FixedRepositories(new ListedRepository("repo", _repo.Root)), new NoEnding(), _repo.Source, branches,
            TestEngine.Of<SpendingLimitFactory>(_repo.Source), TestEngine.Of<PlanApprovals>(_repo.Source), TestEngine.Of<PlanMarksDone>(_repo.Source), TestEngine.Of<FollowUpMarks>(_repo.Source),
            TestEngine.Of<PlanLandings>(_repo.Source), TestEngine.Of<PlanChanges>(_repo.Source), TestEngine.Of<PlanBudgets>(_repo.Source),
            TestEngine.Of<PlanDeclines>(_repo.Source), dataFolder: null, resources: null, changed: null);
    }

    private sealed class NoEnding : IPlanTaskEnding
    {
        public Task<bool> EndTaskAsync(string repository, string taskId, string reason) => Task.FromResult(false);
    }

    [Fact]
    public async Task The_command_with_all_runs_every_check_where_none_failed_and_without_it_refuses()
    {
        await Merged();
        var plain = new SimulatedChecks();

        var (refused, why) = await Recheck(plain);

        Assert.Equal(Program.SetupFailed, refused);
        Assert.Empty(plain.Table.CommandLines);
        Assert.NotEmpty(why);

        var all = new SimulatedChecks();
        var (code, said) = await Recheck(all, "--all");

        Assert.True(code == Program.Ok, said);
        Assert.Contains("every check", said);
        Assert.Equal(["echo ok"], all.Table.CommandLines);
        Assert.Contains("The checks passed at", said);
    }

    [Fact]
    public async Task The_move_runs_every_check_where_none_failed_and_is_refused_for_a_declined_plan()
    {
        await Merged();
        var checks = new SimulatedChecks();
        var moves = Moves(checks);

        var outcome = await moves.RecheckAllAsync("repo", One);
        await moves.Rechecks;

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal(["echo ok"], checks.Table.CommandLines);
        Assert.True(Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<BranchRechecked>()).All);

        new PlanLog(_repo.Root, One).Append(TimeProvider.System, _ => new PlanDeclined { Commit = "c", Tag = "t" });
        var declined = await Moves(new SimulatedChecks()).RecheckAllAsync("repo", One);

        Assert.False(declined.Done);
        Assert.Contains("declined", declined.Message);
    }
}
