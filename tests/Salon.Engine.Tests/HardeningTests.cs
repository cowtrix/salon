using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Cases found by independent review of the first implementation.</summary>
public class HardeningTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    [Theory]
    [InlineData("x/../../../../src/evil")]
    [InlineData("a:b")]
    [InlineData("has space")]
    [InlineData("")]
    public async Task A_workflow_id_that_is_not_a_safe_name_is_refused(string id)
    {
        using var repo = new SimulatedTestRepo();

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct with { Id = id }, new TaskOptions()));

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
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));

        var start = await Assert.ThrowsAsync<SalonSetupException>(() => driver.StartAsync(Direct, new TaskOptions { TaskId = taskId }));
        var resume = await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync(taskId));

        Assert.Equal(SetupError.InvalidTaskId, start.Error);
        Assert.Equal(SetupError.TaskNotFound, resume.Error);
        Assert.Empty(repo.SalonBranches());
    }

    [Fact]
    public async Task A_task_folder_with_no_start_event_cannot_be_resumed()
    {
        using var repo = new SimulatedTestRepo();
        var directory = Path.Combine(repo.TasksDirectory, "half");
        Directory.CreateDirectory(directory);
        File.WriteAllText(Path.Combine(directory, "workflow.json"), SalonJson.Serialize(Direct));

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("half"));

        Assert.Equal(SetupError.TaskNotFound, e.Error);
        Assert.False(File.Exists(Path.Combine(directory, "events.jsonl")));
    }

    [Fact]
    public async Task A_role_default_replaces_a_built_in_choice_and_a_task_can_choose_another_reviewer()
    {
        var config = SalonJson.ParseConfig("""
            {
              "provider": "claude-code",
              "models": { "fast": "author", "deep": "reviewer", "usual": "ordinary" },
              "roleModels": { "implement": "fast", "review": "usual" }
            }
            """);
        using var repo = new SimulatedTestRepo(config with { Checks = DefaultConfig.Checks });
        var provider = new FakeProvider(Script(Passing));
        var workflow = Direct with { StepModels = new Dictionary<string, string> { ["review"] = "deep" } };

        await repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "task" });

        Assert.Equal(["author", "reviewer"], provider.Requests.Select(r => r.Model));
    }

    [Fact]
    public async Task A_second_name_for_the_authors_model_cannot_be_used_for_its_reviewer()
    {
        var config = DefaultConfig with { Provider = "fake", RoleModels = new Dictionary<string, string> { ["review"] = "fake/strong" } };
        using var repo = new SimulatedTestRepo(config);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));

        var error = await Assert.ThrowsAsync<SalonSetupException>(() => driver.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        Assert.Equal(SetupError.VerifierSharesModel, error.Error);
    }

    [Fact]
    public async Task A_provider_with_its_own_models_cannot_borrow_a_missing_verifier_from_the_default_map()
    {
        var config = SalonJson.ParseConfig("""{ "providers": { "fake": { "models": { "strong": "author" } } } }""");
        using var repo = new SimulatedTestRepo(DefaultConfig with { Providers = config.Providers });
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));

        var error = await Assert.ThrowsAsync<SalonSetupException>(() => driver.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        Assert.Equal(SetupError.UnmappedModel, error.Error);
    }

    [Fact]
    public async Task A_resumed_task_keeps_the_models_it_started_with()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        first.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "review";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        var remapped = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-b" };
        repo.WriteConfig(DefaultConfig with
        {
            Provider = "fake",
            Providers = new Dictionary<string, ProviderModels> { ["fake"] = new(remapped, DefaultConfig.Weights) },
        });
        var provider = new FakeProvider(Script(Passing));
        var result = await repo.DriverWithChecks(provider).ResumeAsync("task");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("model-c", provider.Requests.Single(r => r.StepId == "review").Model);
    }

    [Fact]
    public async Task Resuming_after_a_check_was_removed_from_the_configuration_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        first.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "check";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        repo.WriteConfig(DefaultConfig with { Checks = new Dictionary<string, string> { ["build"] = "echo ok" } });
        var e = await Assert.ThrowsAsync<SalonSetupException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("task"));

        Assert.Equal(SetupError.UndefinedCheck, e.Error);
    }

    [Fact]
    public async Task One_commit_by_someone_else_on_the_task_branch_is_not_discarded()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        first.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(() => first.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        repo.StartBranch("elsewhere");
        repo.Write("a.txt", "1");
        repo.Commit("mine");
        var foreign = repo.Head();
        repo.MoveBranch(repo.Branch("task"), foreign);

        await Assert.ThrowsAsync<GitException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync("task"));

        Assert.Equal(foreign, repo.Rev(repo.Branch("task")));
    }

    [Fact]
    public async Task A_task_branch_moved_during_a_step_is_not_overwritten()
    {
        using var repo = new SimulatedTestRepo();
        repo.StartBranch("other");
        repo.Write("a.txt", "1");
        repo.Commit("mine");
        var foreign = repo.Head();
        repo.CheckOutBranch("main");

        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterProvider && step == "implement")
            {
                repo.MoveBranch(repo.Branch("task"), foreign);
            }

            return false;
        };

        await Assert.ThrowsAsync<GitException>(() => driver.StartAsync(Direct, new TaskOptions { TaskId = "task" }));

        Assert.Equal(foreign, repo.Rev(repo.Branch("task")));
    }

    [Fact]
    public async Task A_leftover_task_branch_is_not_reused_for_a_new_task()
    {
        using var repo = new SimulatedTestRepo();
        var time = new FixedTime(new DateTimeOffset(2026, 11, 24, 9, 0, 0, TimeSpan.Zero));
        var expected = $"{time.GetLocalNow():yyyyMMdd-HHmm}-direct";
        repo.CreateBranch($"salon/{expected}");

        var driver = TestEngine.SimulatedDriver(repo.Root, new FakeProvider(Script(Passing)), repo.Source, time);
        driver.Commands = new SimulatedChecks();
        var result = await driver.StartAsync(Direct, new TaskOptions());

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
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "task" });
        repo.CheckOutBranch(task.TaskBranch);

        var resume = await Assert.ThrowsAsync<SalonSetupException>(() => driver.ResumeAsync("task"));
        var decide = await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync("task", approve: true));

        Assert.Equal(SetupError.TaskBranchCheckedOut, resume.Error);
        Assert.Equal(SetupError.TaskBranchCheckedOut, decide.Error);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(repo.Events("task")).Outcome);
    }

    [Fact]
    public async Task An_interrupted_attempt_is_not_run_again_once_the_budget_is_spent()
    {
        using var repo = new SimulatedTestRepo();
        var first = repo.DriverWithChecks(new FakeProvider(Script(Passing with { InputTokens = 500 })));
        first.Probe = (point, step, _) => point == DriverPoint.AfterProvider && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => first.StartAsync(Direct, new TaskOptions { TaskId = "task", Budget = 100 }));

        var provider = new FakeProvider(Script(Passing));
        var result = await repo.DriverWithChecks(provider).ResumeAsync("task");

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

/// <summary>What stays on real git: git's own worktree pointer file and the person's gpg configuration.</summary>
[Trait("Tier", "process")]
public class HardeningGitTests
{
    private static readonly Workflow Direct = Templates.Load("direct");

    [Fact]
    public async Task Rewriting_the_worktrees_git_file_cannot_redirect_the_commit()
    {
        using var repo = new TestRepo();
        var head = repo.Git("rev-parse", "main");
        var driver = repo.Driver(new FakeProvider(TestRepo.Script(TestRepo.Passing)));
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

        Assert.Equal(head, repo.Git("log", "-1", "--format=%P", "main"));
        Assert.Equal(Catalogue.RelativePath, repo.Git("diff", "--name-only", head, "main"));
        Assert.DoesNotContain("src/ok.txt", repo.Git("ls-tree", "-r", "--name-only", "main").Split('\n'));
        Assert.All(repo.StatusBesidesCatalogue(), line => Assert.StartsWith("?? docs/salon/tasks/", line));
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task Commits_carry_the_salon_identity_whatever_the_environment_says()
    {
        using var repo = new TestRepo();
        repo.Git("config", "commit.gpgsign", "true");
        repo.Git("config", "gpg.program", "no-such-gpg-program");

        var result = await repo.Driver(new FakeProvider(TestRepo.Script(TestRepo.Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(
            [$"salon <salon@localhost> salon: [TST-TK-1 summary] task {result.TaskId}", $"salon <salon@localhost> salon: [TST-TK-1 implement·1] task {result.TaskId}"],
            repo.Git("log", "--format=%an <%ae> %s", $"main..{result.TaskBranch}").Split('\n'));
    }
}
