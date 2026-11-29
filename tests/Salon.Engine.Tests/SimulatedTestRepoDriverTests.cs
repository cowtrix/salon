using System.Diagnostics;
using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// A Driver over the in-memory source control. Process tier because the checks still start real shell commands
/// (<c>echo</c>, <c>findstr</c>) until the command runner is a seam.
/// </summary>
[Trait("Tier", "process")]
public class SimulatedTestRepoDriverTests
{
    /// <summary>
    /// Driver.StartAsync reaches git before the first step: src/Salon.Engine/Driver.cs:195 builds
    /// <c>new TaskArchive(_repo.RootFolder)</c> and <c>new Catalogue(_repo.RootFolder, prefix)</c> without the source
    /// control the Driver was given, so each opens the folder through GitSourceControl and throws GitException
    /// "is not inside a git repository" for a repository that exists only in the simulation.
    /// Remove the Skip when those two take the Driver's source control.
    /// </summary>
    private const string Gap = "Gap: Driver.cs:195 makes TaskArchive and Catalogue without the Driver's ISourceControl (they default to git); see also Driver.cs:96 (SpendingLimit), Driver.cs:761 (Git.Discard), DeskRoom.cs:26.";

    private static readonly Workflow Direct = Templates.Load("direct");

    [Fact]
    public void The_default_configuration_is_the_git_based_one_but_for_the_build_check()
    {
        var git = DefaultConfig;
        var sim = SimulatedTestRepo.DefaultConfig;

        Assert.Equal(SalonJson.Serialize(git with { Checks = sim.Checks }), SalonJson.Serialize(sim));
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

    [Fact(Skip = Gap)]
    public async Task A_passing_task_ends_at_the_gate_with_the_work_on_its_branch()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
        Assert.Equal(result.TaskBranch, repo.Branch(result.TaskId));
        Assert.Contains(result.TaskBranch, repo.SalonBranches());
        Assert.Equal(head, repo.Head());
        Assert.All(repo.StatusBesidesCatalogue(), line => Assert.StartsWith("?? docs/salon/tasks/", line));
        Assert.True(File.Exists(Path.Combine(repo.TasksDirectory, result.TaskId, "task.json")));
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.Equal(["build", "test"], repo.Events(result.TaskId).OfType<CheckResult>().Select(c => c.Name));
    }

    [Fact(Skip = Gap)]
    public async Task A_failing_check_escalates_and_its_output_is_logged()
    {
        var config = SimulatedTestRepo.DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = FailingCheck, ["test"] = PassingTest },
        };
        using var repo = new SimulatedTestRepo(config);

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.Equal(("build", 7), (check.Name, check.ExitCode));
        Assert.Contains("boom", check.Output);
        Assert.False(events.OfType<StepFinished>().Single(f => f.StepId == "check").Succeeded);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact(Skip = Gap)]
    public async Task An_approved_task_is_merged_into_main()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var started = await driver.StartAsync(Direct, new TaskOptions());

        var decided = await driver.DecideAsync(started.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Approved, decided.Outcome);
        Assert.NotNull(decided.Merge);
        Assert.True(repo.BranchHas("main", "src/ok.txt"));
        Assert.Equal("pass", repo.Show("main", "src/ok.txt"));
        Assert.Equal(repo.Tree("main"), repo.Tree(started.TaskBranch));
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.Contains(repo.Events(started.TaskId), e => e is GateDecided);
        Assert.Contains(repo.Events(started.TaskId), e => e is TaskFinished);
    }

    [Fact(Skip = Gap)]
    public async Task A_rejected_task_leaves_a_tag()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var started = await driver.StartAsync(Direct, new TaskOptions());

        var decided = await driver.DecideAsync(started.TaskId, approve: false);

        Assert.Equal(TaskOutcome.Rejected, decided.Outcome);
        Assert.Equal([$"salon/rejected/{started.TaskBranch}"], repo.Tags());
        Assert.False(repo.BranchHas("main", "src/ok.txt"));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    /// <summary>The same passing case over each; the times are printed, and the results must agree.</summary>
    [Fact(Skip = Gap)]
    public async Task The_same_case_over_git_and_over_the_simulation_agrees()
    {
        var gitWatch = Stopwatch.StartNew();
        using var git = new TestRepo();
        var gitResult = await git.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());
        gitWatch.Stop();

        var simWatch = Stopwatch.StartNew();
        using var sim = new SimulatedTestRepo();
        var simResult = await sim.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());
        simWatch.Stop();

        Console.WriteLine($"git: {gitWatch.ElapsedMilliseconds} ms, simulation: {simWatch.ElapsedMilliseconds} ms");
        Assert.Equal(gitResult.Outcome, simResult.Outcome);
        Assert.Equal(git.Show(gitResult.TaskBranch, "src/ok.txt"), sim.Show(simResult.TaskBranch, "src/ok.txt"));
        Assert.Equal(git.StatusBesidesCatalogue().Length, sim.StatusBesidesCatalogue().Length);
        Assert.Equal(git.Tags(), sim.Tags());
        Assert.Equal(git.WorktreeCount() - 1, sim.WorkingCopyCount());
    }
}
