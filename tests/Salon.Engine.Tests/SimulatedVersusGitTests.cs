using System.Diagnostics;
using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// The simulation set beside the git-based repository. Process tier: the git side starts git and shell commands.
/// </summary>
[Trait("Tier", "process")]
public class SimulatedVersusGitTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    [Fact]
    public void The_default_configuration_is_the_git_based_one_but_for_the_build_check_and_the_named_provider()
    {
        var git = DefaultConfig;
        var sim = SimulatedTestRepo.DefaultConfig;

        Assert.Equal("claude-code", sim.Provider);
        Assert.Equal(SalonJson.Serialize(git with { Checks = sim.Checks, Provider = sim.Provider }), SalonJson.Serialize(sim));
        Assert.Equal("echo ok", sim.Checks["build"]);
        Assert.Equal(git.Checks["test"], sim.Checks["test"]);
    }

    [Fact]
    public void The_repository_answers_as_the_git_based_one_does_for_the_same_content()
    {
        using var git = new TestRepo(SimulatedTestRepo.DefaultConfig);
        using var sim = new SimulatedTestRepo();
        foreach (var repo in new Action<string, string>[] { git.Write, sim.Write })
        {
            repo("src/a.txt", "a\n");
            repo("docs/x.md", "x");
        }

        Assert.Equal(git.Status(), sim.Status());
        git.Commit("more");
        sim.Commit("more");

        Assert.Empty(sim.Status());
        Assert.Equal(git.Status(), sim.Status());
        foreach (var path in new[] { "README.md", "src/a.txt", "src/missing.txt", "docs/x.md" })
        {
            Assert.Equal(git.BranchHas("main", path), sim.BranchHas("main", path));
        }

        Assert.Equal(git.Show("main", "src/a.txt"), sim.Show("main", "src/a.txt"));
        Assert.Equal(git.Tags(), sim.Tags());
        Assert.Equal(git.SalonBranches(), sim.SalonBranches());
        Assert.Equal(git.WorktreeCount() - 1, sim.WorkingCopyCount());
    }

    /// <summary>The same passing case over each; the times are printed, and the results must agree. The simulation's checks are answered from a table.</summary>
    [Fact]
    public async Task The_same_case_over_git_and_over_the_simulation_agrees()
    {
        var gitWatch = Stopwatch.StartNew();
        using var git = new TestRepo();
        var gitResult = await git.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());
        gitWatch.Stop();

        var simWatch = Stopwatch.StartNew();
        using var sim = new SimulatedTestRepo();
        var simDriver = sim.Driver(new FakeProvider(Script(Passing)));
        simDriver.Commands = new TableCommandRunner().Answers("echo ok", 0, "ok").Answers(SimulatedTestRepo.PassingTest, 0, "pass");
        var simResult = await simDriver.StartAsync(Direct, new TaskOptions());
        simWatch.Stop();

        Console.WriteLine($"git: {gitWatch.ElapsedMilliseconds} ms, simulation: {simWatch.ElapsedMilliseconds} ms");
        Assert.Equal(gitResult.Outcome, simResult.Outcome);
        Assert.Equal(git.Show(gitResult.TaskBranch, "src/ok.txt"), sim.Show(simResult.TaskBranch, "src/ok.txt"));
        Assert.Equal(git.StatusBesidesCatalogue().Length, sim.StatusBesidesCatalogue().Length);
        Assert.Equal(git.Tags(), sim.Tags());
        Assert.Equal(git.WorktreeCount() - 1, sim.WorkingCopyCount());
    }
}
