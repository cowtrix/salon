using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class DriverTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    [Fact]
    public async Task Direct_task_ends_at_the_gate_with_the_work_on_the_task_branch()
    {
        using var repo = new SimulatedTestRepo();
        var head = repo.Head();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
        Assert.NotEqual(head, repo.Rev(result.TaskBranch));
        Assert.Equal([head], repo.Parents(repo.Head()));
        Assert.Equal([Catalogue.RelativePath], repo.ChangedIn(repo.Head()));
        Assert.Equal("main", repo.CheckedOutBranch());
        Assert.All(repo.StatusBesidesCatalogue(), line => Assert.StartsWith("?? docs/salon/tasks/", line));
        Assert.True(File.Exists(Path.Combine(repo.Root, "docs", "salon", "tasks", result.TaskId, "task.json")));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("notes.txt")]
    [InlineData("other/deep/a.txt")]
    [InlineData("my docs/a b.txt")]
    [InlineData("src/../outside.txt")]
    public async Task A_write_outside_the_scope_is_put_back_and_the_rest_is_kept(string path)
    {
        using var repo = new SimulatedTestRepo();
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", [path] = "intruder" } };

        var result = await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions());

        var reported = Globs.Normalize(Path.GetRelativePath(repo.Root, Path.GetFullPath(Path.Combine(repo.Root, path))));
        var events = repo.Events(result.TaskId);
        Assert.Equal([reported], Assert.Single(events.OfType<FilesPutBack>()).Paths);
        Assert.Empty(events.OfType<ScopeViolation>());
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
        Assert.Equal("readme", repo.Show(result.TaskBranch, "README.md"));
        Assert.Equal(reported == "README.md", repo.BranchHas(result.TaskBranch, reported));
        Assert.Equal(["src/ok.txt"], events.OfType<StepFinished>().Single(f => f.StepId == "implement").Files);
    }

    [Fact]
    public async Task The_author_and_the_reviewer_are_told_what_was_put_back_and_the_checks_run_on_what_is_kept()
    {
        using var repo = new SimulatedTestRepo();
        var slip = new FakeAttempt { Files = { ["src/ok.txt"] = "nope", ["README.md"] = "intruder" } };
        var provider = new FakeProvider(Script(slip, Passing));

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var events = repo.Events(result.TaskId);
        Assert.Equal(1, Assert.Single(events.OfType<FilesPutBack>()).Attempt);
        Assert.Equal("readme", repo.Show(result.TaskBranch, "README.md"));
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
        Assert.Contains(events.OfType<LoopIteration>(), l => l.From == "check");

        var authors = provider.Requests.Where(r => r.StepId == "implement").ToList();
        Assert.DoesNotContain("## Files salon put back", authors[0].Prompt, StringComparison.Ordinal);
        Assert.Contains("is put back as it was, and the rest of your work is kept", authors[0].Prompt, StringComparison.Ordinal);
        Assert.Contains("## Files salon put back", authors[1].Prompt, StringComparison.Ordinal);
        Assert.Contains("step implement, attempt 1: README.md", authors[1].Prompt, StringComparison.Ordinal);
        var reviewer = provider.Requests.First(r => r.StepId == "review").Prompt;
        Assert.Contains("step implement, attempt 1: README.md", reviewer, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("docs/salon/salon.json", null)]
    [InlineData(".claude/settings.json", "README.md")]
    public async Task A_write_to_a_protected_path_fails_the_whole_attempt_and_keeps_nothing(string guarded, string? besides)
    {
        using var repo = new SimulatedTestRepo();
        string[] paths = besides is null ? [guarded] : [guarded, besides];
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass" } };
        foreach (var path in paths)
        {
            attempt.Files[path] = "intruder";
        }

        var result = await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        Assert.Equal(paths.Order(StringComparer.Ordinal), Assert.Single(events.OfType<ScopeViolation>()).Paths.Order(StringComparer.Ordinal));
        Assert.Empty(events.OfType<FilesPutBack>());
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(repo.Head(), repo.Rev(result.TaskBranch));
    }

    [Theory]
    [InlineData("docs/salon/salon.json")]
    [InlineData("Docs/Salon/tasks/r/events.jsonl")]
    [InlineData("docs/salon/workflows/mine.json")]
    public void A_protected_path_is_outside_every_scope(string path)
    {
        var step = new Step { Id = "a", Kind = StepKind.Author, WriteScope = ["**"] };

        Assert.Equal([path], Driver.OutsideScope(step, Policy.BuiltInProtectedPaths, [path, "src/fine.cs"]));
    }

    [Fact]
    public void A_plans_document_is_kept_changed_only_by_an_author_and_only_as_its_tasks_steps_allow()
    {
        const string path = "docs/salon/plans/SAL-PL-1-a.md";
        const string before = "- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {gate} Land.\n";
        var after = before;
        var document = new PlanDocumentChange(new("SAL", "PL", 1), ["a"], new Address("SAL", "TK", 7), p => p == path ? before : null, p => p == path ? after : null);
        var author = new Step { Id = "a", Kind = StepKind.Author, WriteScope = ["src/**"] };
        var reviewer = new Step { Id = "r", Kind = StepKind.Verify };
        IReadOnlyList<string> Outside(Step step) => Driver.OutsideScope(step, Policy.BuiltInProtectedPaths, [path, "src/fine.cs"], ["src/**"], document);

        after = before.Replace("- [ ] [[a]]", "- [x] [[a]] {by SAL-TK-7}");
        Assert.Empty(Outside(author));
        Assert.Equal([path, "src/fine.cs"], Outside(reviewer));

        after = before.Replace("- [ ] [[b]]", "- [x] [[b]] {by SAL-TK-7}");
        Assert.Equal([path], Outside(author));
        Assert.StartsWith($"{path} (The plan's document is changed outside step a.", PlanDocumentChange.Explain([path], document));
        Assert.Equal([path], Driver.OutsideScope(author, Policy.BuiltInProtectedPaths, [path], ["src/**"]));
    }

    [Fact]
    public void A_plans_document_new_where_the_task_began_or_taken_away_is_not_kept()
    {
        const string path = "docs/salon/plans/SAL-PL-1-a.md";
        const string text = "- [ ] [[a]] One.\n- [ ] [[c]] {gate} Land.\n";
        PlanDocumentChange Change(string? before, string? after) => new(new("SAL", "PL", 1), ["a"], new Address("SAL", "TK", 7), _ => before, _ => after);

        Assert.Contains("is not SAL-PL-1's document where the task began", Assert.Single(Change(null, text).Refusals(path)));
        Assert.Contains("is taken away", Assert.Single(Change(text, null).Refusals(path)));
    }

    [Fact]
    public async Task A_verifier_that_writes_fails()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [Writes("src/sneaky.txt", "x")];

        var result = await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal("review", Assert.Single(repo.Events(result.TaskId).OfType<ScopeViolation>()).StepId);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/sneaky.txt"));
    }

    [Fact]
    public async Task A_failing_check_fails_the_step_and_its_output_is_logged()
    {
        var config = DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = FailingCheck, ["test"] = PassingTest },
        };
        using var repo = new SimulatedTestRepo(config);
        var checks = new SimulatedChecks(new TableCommandRunner().Answers(FailingCheck, 7, "boom\n"));

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks).StartAsync(Direct, new TaskOptions());

        var events = repo.Events(result.TaskId);
        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.Equal(("build", 7), (check.Name, check.ExitCode));
        Assert.Contains("boom", check.Output);
        Assert.False(events.OfType<StepFinished>().Single(f => f.StepId == "check").Succeeded);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task Checks_run_against_the_task_branch()
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        var checks = repo.Events(result.TaskId).OfType<CheckResult>().ToList();
        Assert.Equal(["build", "test"], checks.Select(c => c.Name));
        Assert.All(checks, c => Assert.Equal(0, c.ExitCode));
    }

    [Fact]
    public async Task Check_failures_loop_back_until_the_work_passes()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Failing, Failing, Passing));

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([1, 2], repo.Events(result.TaskId).OfType<LoopIteration>().Where(l => l.From == "check").Select(l => l.Count));
        Assert.Equal([1, 2, 3], provider.Requests.Where(r => r.StepId == "implement").Select(r => r.Attempt));
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task Check_failures_past_the_loop_limit_escalate()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Failing));

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(3, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.DoesNotContain(provider.Requests, r => r.StepId == "review");
        Assert.Single(repo.Events(result.TaskId).OfType<Escalated>());
    }

    [Fact]
    public async Task The_verify_loop_has_its_own_counter()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Failing, Failing, Passing);
        script.Steps["review"] =
        [
            new FakeAttempt { Succeeded = false, Result = "not yet" },
            new FakeAttempt { Succeeded = false, Result = "still not" },
            new FakeAttempt { Succeeded = true, Result = "good" },
        ];
        var provider = new FakeProvider(script);

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions());

        var loops = repo.Events(result.TaskId).OfType<LoopIteration>().ToList();
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(2, loops.Count(l => l.From == "check"));
        Assert.Equal(2, loops.Count(l => l.From == "review"));
        Assert.Equal(5, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.Equal(3, provider.Requests.Count(r => r.StepId == "review"));
    }

    [Fact]
    public async Task A_step_that_lists_an_input_receives_that_steps_result()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing with { Result = "implemented it" }));
        var workflow = Direct with
        {
            Steps = [.. Direct.Steps.Select(s => s.Id == "review" ? s with { Inputs = ["implement"] } : s)],
        };

        await repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions());

        var review = provider.Requests.Single(r => r.StepId == "review");
        Assert.Equal("implemented it", review.Inputs["implement"]);
        Assert.EndsWith("\n## Result of step `implement`\n\n~~~\nimplemented it\n~~~\n", review.Prompt);
    }

    [Fact]
    public async Task A_spent_budget_stops_the_task_before_the_next_provider_call()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing with { InputTokens = 60, OutputTokens = 40 }));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions { Budget = 50 });

        Assert.Equal(TaskOutcome.BudgetExceeded, result.Outcome);
        Assert.Equal(["implement"], provider.Requests.Select(r => r.StepId));
        var stop = Assert.Single(repo.Events(result.TaskId).OfType<BudgetExceeded>());
        Assert.Equal((100, 50), (stop.Used, stop.Budget));
    }

    [Fact]
    public async Task A_provider_that_throws_fails_the_step()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing with { Throw = "connection lost" }));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Contains("connection lost", repo.Events(result.TaskId).OfType<StepFinished>().Single().Result);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task Approving_the_gate_ends_the_task_and_merges_its_branch_into_the_checked_out_one()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));

        var result = await driver.DecideAsync(task.TaskId, approve: true);

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal(TaskOutcome.Approved, repo.Events(task.TaskId).OfType<TaskFinished>().Single().Outcome);
        Assert.Equal(repo.Rev(task.TaskBranch), repo.Rev("main"));
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync(task.TaskId, approve: true));
    }

    [Fact]
    public async Task Rejecting_the_gate_ends_the_task_and_merges_nothing()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());
        var started = repo.Head();

        var result = await driver.DecideAsync(task.TaskId, approve: false);

        Assert.Equal(TaskOutcome.Rejected, result.Outcome);
        Assert.Equal(TaskOutcome.Rejected, repo.Events(task.TaskId).OfType<TaskFinished>().Single().Outcome);
        Assert.Equal(started, repo.Rev("main"));
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync(task.TaskId, approve: false));
    }

    [Fact]
    public async Task A_verifier_on_the_same_model_as_its_author_is_refused()
    {
        var models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-b" };
        using var repo = new SimulatedTestRepo(DefaultConfig with { Models = models });

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions()));

        Assert.Equal(SetupError.VerifierSharesModel, e.Error);
        AssertNothingStarted(repo);
    }

    [Fact]
    public async Task Unrelated_levels_may_share_a_model()
    {
        var models = new Dictionary<string, string> { ["cheap"] = "model-b", ["strong"] = "model-b", ["verifier"] = "model-c" };
        using var repo = new SimulatedTestRepo(DefaultConfig with { Models = models });

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_missing_configuration_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        File.Delete(Path.Combine(repo.Root, SalonConfig.RelativePath));

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions()));

        Assert.Equal(SetupError.ConfigMissing, e.Error);
        AssertNothingStarted(repo);
    }

    [Fact]
    public async Task An_unmapped_model_level_is_refused()
    {
        var models = new Dictionary<string, string> { ["strong"] = "model-b" };
        using var repo = new SimulatedTestRepo(DefaultConfig with { Models = models });

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions()));

        Assert.Equal(SetupError.UnmappedModel, e.Error);
        AssertNothingStarted(repo);
    }

    [Fact]
    public async Task An_undefined_check_is_refused()
    {
        var checks = new Dictionary<string, string> { ["build"] = "echo ok" };
        using var repo = new SimulatedTestRepo(DefaultConfig with { Checks = checks });

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions()));

        Assert.Equal(SetupError.UndefinedCheck, e.Error);
        AssertNothingStarted(repo);
    }

    [Fact]
    public async Task An_invalid_workflow_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var noGate = Direct with { Steps = [.. Direct.Steps.Take(3)] };

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(noGate, new TaskOptions()));

        Assert.Equal(SetupError.WorkflowInvalid, e.Error);
        Assert.Equal(Validator.NoFinalHumanGate, Assert.Single(e.Violations).Code);
        AssertNothingStarted(repo);
    }

    [Fact]
    public void A_valid_configuration_loads()
    {
        using var repo = new SimulatedTestRepo();

        var config = ConfigLoader.Load(repo.Root);

        Assert.Equal("model-c", config.Models["verifier"]);
        Assert.Equal("echo ok", config.Checks["build"]);
    }

    private static void AssertNothingStarted(SimulatedTestRepo repo)
    {
        Assert.False(Directory.Exists(repo.TasksDirectory));
        Assert.Empty(repo.SalonBranches());
    }
}
