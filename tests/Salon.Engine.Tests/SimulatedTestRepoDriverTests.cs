using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>
/// A Driver over the in-memory source control, its checks answered from a table: no process starts, and no git.
/// </summary>
public class SimulatedTestRepoDriverTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    private static Driver DriverOver(SimulatedTestRepo repo, TableCommandRunner table)
    {
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = table;
        return driver;
    }

    private static TableCommandRunner PassingTable() =>
        new TableCommandRunner().Answers("echo ok", 0, "ok").Answers(SimulatedTestRepo.PassingTest, 0, "pass");

    [Fact]
    public async Task A_passing_task_ends_at_the_gate_with_the_work_on_its_branch()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();

        var result = await DriverOver(repo, PassingTable()).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
        Assert.Equal(result.TaskBranch, repo.Branch(result.TaskId));
        Assert.Contains(result.TaskBranch, repo.SalonBranches());
        Assert.Equal([head], repo.Parents(repo.Head()));
        Assert.Equal([Catalogue.RelativePath], repo.ChangedIn(repo.Head()));
        Assert.All(repo.Status(), line => Assert.StartsWith("?? docs/salon/tasks/", line));
        Assert.True(File.Exists(Path.Combine(repo.TasksDirectory, result.TaskId, "task.json")));
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.Equal(["build", "test"], repo.Events(result.TaskId).OfType<CheckResult>().Select(c => c.Name));
    }

    [Fact]
    public async Task A_failing_check_escalates_and_its_output_is_logged()
    {
        var config = SimulatedTestRepo.DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = FailingCheck, ["test"] = SimulatedTestRepo.PassingTest },
        };
        using var repo = new SimulatedTestRepo(config);
        var table = new TableCommandRunner().Answers(FailingCheck, 7, "boom\n").Answers(SimulatedTestRepo.PassingTest, 0);

        var result = await DriverOver(repo, table).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.Equal(("build", 7), (check.Name, check.ExitCode));
        Assert.Contains("boom", check.Output);
        Assert.False(events.OfType<StepFinished>().Single(f => f.StepId == "check").Succeeded);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task An_approved_task_is_merged_into_main()
    {
        using var repo = new SimulatedTestRepo();
        var driver = DriverOver(repo, PassingTable());
        var started = await driver.StartAsync(Direct, new TaskOptions());

        var decided = await driver.DecideAsync(started.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Approved, decided.Outcome);
        Assert.NotNull(decided.Merge);
        Assert.True(decided.Merge.Done);
        Assert.True(repo.BranchHas("main", "src/ok.txt"));
        Assert.Equal("pass", repo.Show("main", "src/ok.txt"));
        Assert.Equal(repo.Tree("main"), repo.Tree(started.TaskBranch));
        Assert.Equal(0, repo.WorkingCopyCount());
        Assert.Contains(repo.Events(started.TaskId), e => e is GateDecided);
        Assert.Contains(repo.Events(started.TaskId), e => e is TaskFinished);
    }

    [Fact]
    public async Task A_rejected_task_leaves_a_tag()
    {
        using var repo = new SimulatedTestRepo();
        var driver = DriverOver(repo, PassingTable());
        var started = await driver.StartAsync(Direct, new TaskOptions());

        var decided = await driver.DecideAsync(started.TaskId, approve: false);

        Assert.Equal(TaskOutcome.Rejected, decided.Outcome);
        Assert.Equal([$"salon/rejected/{started.TaskBranch}"], repo.Tags());
        Assert.False(repo.BranchHas("main", "src/ok.txt"));
        Assert.Equal(0, repo.WorkingCopyCount());
    }
}
