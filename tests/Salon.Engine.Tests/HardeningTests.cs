using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>Cases found by independent review of the first implementation.</summary>
[Trait("Tier", "process")]
public class HardeningTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    [Fact]
    public async Task Rewriting_the_worktrees_git_file_cannot_redirect_the_commit()
    {
        using var repo = new TestRepo();
        var head = repo.Git("rev-parse", "main");
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterProvider && step == "implement")
            {
                var worktree = repo.Git("worktree", "list", "--porcelain").Split('\n')
                    .Where(l => l.StartsWith("worktree ", StringComparison.Ordinal))
                    .Select(l => l["worktree ".Length..])
                    .Last();
                var pointer = Path.Combine(worktree, ".git");
                File.SetAttributes(pointer, FileAttributes.Normal);
                File.Delete(pointer);
                File.WriteAllText(pointer, $"gitdir: {Path.Combine(repo.Root, ".git").Replace('\\', '/')}\n");
            }

            return false;
        };

        var result = await driver.StartAsync(Direct, new TaskOptions());

        Assert.Equal(head, repo.Git("rev-parse", "main"));
        Assert.All(repo.StatusBesidesCatalogue(), line => Assert.StartsWith("?? docs/salon/tasks/", line));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
    }

    [Theory]
    [InlineData("x/../../../../src/evil")]
    [InlineData("a:b")]
    [InlineData("has space")]
    [InlineData("")]
    public async Task A_workflow_id_that_is_not_a_safe_name_is_refused(string id)
    {
        using var repo = new TestRepo();

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct with { Id = id }, new TaskOptions()));

        Assert.Equal(SetupError.WorkflowInvalid, e.Error);
        Assert.False(Directory.Exists(repo.TasksDirectory));
        Assert.False(Directory.Exists(Path.Combine(repo.Root, "src", "evil")));
        Assert.Empty(repo.SalonBranches());
    }

    [Theory]
    [InlineData("../escape")]
    [InlineData("a/b")]
    public async Task A_task_id_that_is_not_a_safe_name_is_refused(string taskId)
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));

        var start = await Assert.ThrowsAsync<SalonSetupException>(() => driver.StartAsync(Direct, new TaskOptions { TaskId = taskId }));
        var resume = await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync(taskId));

        Assert.Equal(SetupError.InvalidTaskId, start.Error);
        Assert.Equal(SetupError.TaskNotFound, resume.Error);
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public async Task Starting_a_task_id_that_exists_is_refused_and_leaves_it_alone()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "task" });
        var events = repo.Events("task").Count;
        var branch = repo.Git("rev-parse", repo.Branch("task"));

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => driver.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        Assert.Equal(SetupError.TaskExists, e.Error);
        Assert.Equal(events, repo.Events("task").Count);
        Assert.Equal(branch, repo.Git("rev-parse", repo.Branch("task")));
    }

    [Fact]
    public async Task A_task_folder_with_no_start_event_cannot_be_resumed()
    {
        using var repo = new TestRepo();
        var directory = Path.Combine(repo.TasksDirectory, "half");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "workflow.json"), SalonJson.Serialize(Direct));

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync("half"));

        Assert.Equal(SetupError.TaskNotFound, e.Error);
        Assert.False(File.Exists(Path.Combine(directory, "events.jsonl")));
    }

    [Fact]
    public async Task A_resumed_task_keeps_the_models_it_started_with()
    {
        using var repo = new TestRepo();
        var first = repo.Driver(new FakeProvider(Script(Passing)));
        first.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "review";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        var remapped = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-b" };
        repo.WriteConfig(DefaultConfig with { Models = remapped });
        var provider = new FakeProvider(Script(Passing));
        var result = await repo.Driver(provider).ResumeAsync("task");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("model-c", provider.Requests.Single(r => r.StepId == "review").Model);
    }

    [Fact]
    public async Task Resuming_after_a_check_was_removed_from_the_configuration_is_refused()
    {
        using var repo = new TestRepo();
        var first = repo.Driver(new FakeProvider(Script(Passing)));
        first.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "check";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        repo.WriteConfig(DefaultConfig with { Checks = new Dictionary<string, string> { ["build"] = "git --version" } });
        var e = await Assert.ThrowsAsync<SalonSetupException>(() => repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync("task"));

        Assert.Equal(SetupError.UndefinedCheck, e.Error);
    }

    [Fact]
    public async Task A_task_branch_moved_by_someone_else_stops_the_resume()
    {
        using var repo = new TestRepo();
        var first = repo.Driver(new FakeProvider(Script(Passing)));
        first.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        repo.Git("checkout", "--quiet", "-b", "elsewhere");
        repo.Write("a.txt", "1");
        repo.Commit("one");
        repo.Write("a.txt", "2");
        repo.Commit("two");
        var foreign = repo.Git("rev-parse", "HEAD");
        repo.Git("update-ref", $"refs/heads/{repo.Branch("task")}", foreign);

        await Assert.ThrowsAsync<GitException>(() => repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync("task"));

        Assert.Equal(foreign, repo.Git("rev-parse", repo.Branch("task")));
    }

    [Fact]
    public async Task One_commit_by_someone_else_on_the_task_branch_is_not_discarded()
    {
        using var repo = new TestRepo();
        var first = repo.Driver(new FakeProvider(Script(Passing)));
        first.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        repo.Git("checkout", "--quiet", "-b", "elsewhere");
        repo.Write("a.txt", "1");
        repo.Commit("mine");
        var foreign = repo.Git("rev-parse", "HEAD");
        repo.Git("update-ref", $"refs/heads/{repo.Branch("task")}", foreign);

        await Assert.ThrowsAsync<GitException>(() => repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync("task"));

        Assert.Equal(foreign, repo.Git("rev-parse", repo.Branch("task")));
    }

    [Fact]
    public async Task A_task_branch_moved_during_a_step_is_not_overwritten()
    {
        using var repo = new TestRepo();
        repo.Git("branch", "other");
        repo.Git("checkout", "--quiet", "other");
        repo.Write("a.txt", "1");
        repo.Commit("mine");
        var foreign = repo.Git("rev-parse", "HEAD");
        repo.Git("checkout", "--quiet", "main");

        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterProvider && step == "implement")
            {
                repo.Git("update-ref", $"refs/heads/{repo.Branch("task")}", foreign);
            }

            return false;
        };

        await Assert.ThrowsAsync<GitException>(() => driver.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        Assert.Equal(foreign, repo.Git("rev-parse", repo.Branch("task")));
    }

    [Fact]
    public async Task Commits_carry_the_salon_identity_whatever_the_environment_says()
    {
        using var repo = new TestRepo();
        repo.Git("config", "commit.gpgsign", "true");
        repo.Git("config", "gpg.program", "no-such-gpg-program");

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(
            [$"salon <salon@localhost> salon: summary of task {result.TaskId}", "salon <salon@localhost> salon: implement (attempt 1)"],
            repo.Git("log", "--format=%an <%ae> %s", $"main..{result.TaskBranch}").Split('\n'));
    }

    [Fact]
    public async Task A_leftover_task_branch_is_not_reused_for_a_new_task()
    {
        using var repo = new TestRepo();
        var time = new FixedTime(new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero));
        var expected = $"{time.GetLocalNow():yyyyMMdd-HHmm}-direct";
        repo.Git("branch", $"salon/{expected}");

        var result = await new Driver(repo.Root, new FakeProvider(Script(Passing)), time).StartAsync(Direct, new TaskOptions());

        Assert.Equal($"{expected}-2", result.TaskId);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    internal sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }

    [Fact]
    public async Task A_task_whose_branch_is_checked_out_is_not_continued()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "task" });
        repo.Git("checkout", "--quiet", task.TaskBranch);

        var resume = await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync("task"));
        var decide = await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync("task", approve: true));

        Assert.Equal(SetupError.TaskBranchCheckedOut, resume.Error);
        Assert.Equal(SetupError.TaskBranchCheckedOut, decide.Error);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(repo.Events("task")).Outcome);
    }

    [Fact]
    public async Task An_interrupted_attempt_is_not_run_again_once_the_budget_is_spent()
    {
        using var repo = new TestRepo();
        var first = repo.Driver(new FakeProvider(Script(Passing with { InputTokens = 500 })));
        first.Probe = (point, step, _) => point == DriverPoint.AfterProvider && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => first.StartAsync(Direct, new TaskOptions { TaskId = "task", Budget = 100 }));

        var provider = new FakeProvider(Script(Passing));
        var result = await repo.Driver(provider).ResumeAsync("task");

        Assert.Equal(TaskOutcome.BudgetExceeded, result.Outcome);
        Assert.Empty(provider.Requests);
    }

    [Fact]
    public void A_complete_last_line_without_its_newline_is_kept()
    {
        var path = Path.Combine(Path.GetTempPath(), "salon-tests", $"{Guid.NewGuid():N}.jsonl");
        try
        {
            var store = new EventStore(path);
            store.Append(new GateOpened { Seq = 1, StepId = "g" });
            File.AppendAllText(path, SalonJson.SerializeEvent(new GateDecided { Seq = 2, StepId = "g", Approved = true }));
            Assert.Equal(2, store.ReadAll().Count);

            store.Append(new TaskFinished { Seq = 3, Outcome = TaskOutcome.Approved });

            Assert.Equal([1L, 2L, 3L], store.ReadAll().Select(e => e.Seq));
            Assert.Equal(3, File.ReadAllLines(path).Length);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void The_written_workflow_holds_only_declared_fields()
    {
        var json = SalonJson.Serialize(Direct);

        Assert.DoesNotContain("runsOnProvider", json);
        Assert.Equal(json, SalonJson.Serialize(SalonJson.ParseWorkflow(json)));
    }
}
