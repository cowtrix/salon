using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

public class DriverTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    [Fact]
    public async Task Direct_run_ends_at_the_gate_with_the_work_on_the_run_branch()
    {
        using var repo = new TestRepo();
        var head = repo.Git("rev-parse", "HEAD");

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());

        Assert.Equal(RunOutcome.AwaitingGate, result.Outcome);
        Assert.Equal("pass", repo.Show(result.RunBranch, "src/ok.txt"));
        Assert.NotEqual(head, repo.Git("rev-parse", result.RunBranch));
        Assert.Equal(head, repo.Git("rev-parse", "HEAD"));
        Assert.Equal("main", repo.Git("rev-parse", "--abbrev-ref", "HEAD"));
        Assert.All(repo.Status(), line => Assert.StartsWith("?? docs/salon/runs/", line));
        Assert.Equal(1, repo.WorktreeCount());
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("notes.txt")]
    [InlineData("other/deep/a.txt")]
    [InlineData("my docs/a b.txt")]
    [InlineData("src/../outside.txt")]
    public async Task A_write_outside_the_scope_fails_the_step_and_keeps_nothing(string path)
    {
        using var repo = new TestRepo();
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", [path] = "intruder" } };

        var result = await repo.Driver(new FakeProvider(Script(attempt))).StartAsync(Direct, new RunOptions());

        var reported = Globs.Normalize(Path.GetRelativePath(repo.Root, Path.GetFullPath(Path.Combine(repo.Root, path))));
        var violation = Assert.Single(repo.Events(result.RunId).OfType<ScopeViolation>());
        Assert.Equal([reported], violation.Paths);
        Assert.Equal(RunOutcome.Escalated, result.Outcome);
        Assert.False(repo.BranchHas(result.RunBranch, "src/ok.txt"));
        Assert.Equal("readme", repo.Show(result.RunBranch, "README.md"));
        Assert.Equal(repo.Git("rev-parse", "HEAD"), repo.Git("rev-parse", result.RunBranch));
    }

    [Theory]
    [InlineData("docs/salon/salon.json")]
    [InlineData("Docs/Salon/runs/r/events.jsonl")]
    [InlineData("docs/salon/workflows/mine.json")]
    public void A_protected_path_is_outside_every_scope(string path)
    {
        var step = new Step { Id = "a", Kind = StepKind.Author, WriteScope = ["**"] };

        Assert.Equal([path], Driver.OutsideScope(step, Policy.BuiltInProtectedPaths, [path, "src/fine.cs"]));
    }

    [Fact]
    public async Task A_verifier_that_writes_fails()
    {
        using var repo = new TestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [Writes("src/sneaky.txt", "x")];

        var result = await repo.Driver(new FakeProvider(script)).StartAsync(Direct, new RunOptions());

        Assert.Equal(RunOutcome.Escalated, result.Outcome);
        Assert.Equal("review", Assert.Single(repo.Events(result.RunId).OfType<ScopeViolation>()).StepId);
        Assert.False(repo.BranchHas(result.RunBranch, "src/sneaky.txt"));
    }

    [Fact]
    public async Task A_failing_check_fails_the_step_and_its_output_is_logged()
    {
        var config = DefaultConfig with
        {
            Checks = new Dictionary<string, string> { ["build"] = FailingCheck, ["test"] = PassingTest },
        };
        using var repo = new TestRepo(config);

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());

        var events = repo.Events(result.RunId);
        var check = Assert.Single(events.OfType<CheckResult>());
        Assert.Equal(("build", 7), (check.Name, check.ExitCode));
        Assert.Contains("boom", check.Output);
        Assert.False(events.OfType<StepFinished>().Single(f => f.StepId == "check").Succeeded);
        Assert.Equal(RunOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task Checks_run_against_the_run_branch()
    {
        using var repo = new TestRepo();

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());

        var checks = repo.Events(result.RunId).OfType<CheckResult>().ToList();
        Assert.Equal(["build", "test"], checks.Select(c => c.Name));
        Assert.All(checks, c => Assert.Equal(0, c.ExitCode));
    }

    [Fact]
    public async Task Check_failures_loop_back_until_the_work_passes()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(Script(Failing, Failing, Passing));

        var result = await repo.Driver(provider).StartAsync(Reviewed, new RunOptions());

        Assert.Equal(RunOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([1, 2], repo.Events(result.RunId).OfType<LoopIteration>().Where(l => l.From == "check").Select(l => l.Count));
        Assert.Equal([1, 2, 3], provider.Requests.Where(r => r.StepId == "implement").Select(r => r.Attempt));
        Assert.Equal("pass", repo.Show(result.RunBranch, "src/ok.txt"));
    }

    [Fact]
    public async Task Check_failures_past_the_loop_limit_escalate()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(Script(Failing));

        var result = await repo.Driver(provider).StartAsync(Reviewed, new RunOptions());

        Assert.Equal(RunOutcome.Escalated, result.Outcome);
        Assert.Equal(3, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.DoesNotContain(provider.Requests, r => r.StepId == "review");
        Assert.Single(repo.Events(result.RunId).OfType<Escalated>());
    }

    [Fact]
    public async Task The_verify_loop_has_its_own_counter()
    {
        using var repo = new TestRepo();
        var script = Script(Failing, Failing, Passing);
        script.Steps["review"] =
        [
            new FakeAttempt { Succeeded = false, Result = "not yet" },
            new FakeAttempt { Succeeded = false, Result = "still not" },
            new FakeAttempt { Succeeded = true, Result = "good" },
        ];
        var provider = new FakeProvider(script);

        var result = await repo.Driver(provider).StartAsync(Reviewed, new RunOptions());

        var loops = repo.Events(result.RunId).OfType<LoopIteration>().ToList();
        Assert.Equal(RunOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(2, loops.Count(l => l.From == "check"));
        Assert.Equal(2, loops.Count(l => l.From == "review"));
        Assert.Equal(5, provider.Requests.Count(r => r.StepId == "implement"));
        Assert.Equal(3, provider.Requests.Count(r => r.StepId == "review"));
    }

    [Fact]
    public async Task A_step_that_lists_an_input_receives_that_steps_result()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(Script(Passing with { Result = "implemented it" }));
        var workflow = Direct with
        {
            Steps = [.. Direct.Steps.Select(s => s.Id == "review" ? s with { Inputs = ["implement"] } : s)],
        };

        await repo.Driver(provider).StartAsync(workflow, new RunOptions());

        var review = provider.Requests.Single(r => r.StepId == "review");
        Assert.Equal("implemented it", review.Inputs["implement"]);
        Assert.EndsWith("\n## Result of step `implement`\n\n~~~\nimplemented it\n~~~\n", review.Prompt);
    }

    [Fact]
    public async Task A_spent_budget_stops_the_run_before_the_next_provider_call()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(Script(Passing with { InputTokens = 60, OutputTokens = 40 }));

        var result = await repo.Driver(provider).StartAsync(Direct, new RunOptions { Budget = 50 });

        Assert.Equal(RunOutcome.BudgetExceeded, result.Outcome);
        Assert.Equal(["implement"], provider.Requests.Select(r => r.StepId));
        var stop = Assert.Single(repo.Events(result.RunId).OfType<BudgetExceeded>());
        Assert.Equal((100, 50), (stop.Used, stop.Budget));
    }

    [Fact]
    public async Task A_provider_that_throws_fails_the_step()
    {
        using var repo = new TestRepo();
        var provider = new FakeProvider(Script(Passing with { Throw = "connection lost" }));

        var result = await repo.Driver(provider).StartAsync(Direct, new RunOptions());

        Assert.Equal(RunOutcome.Escalated, result.Outcome);
        Assert.Contains("connection lost", repo.Events(result.RunId).OfType<StepFinished>().Single().Result);
        Assert.False(repo.BranchHas(result.RunBranch, "src/ok.txt"));
        Assert.Equal(1, repo.WorktreeCount());
    }

    [Theory]
    [InlineData(true, RunOutcome.Approved)]
    [InlineData(false, RunOutcome.Rejected)]
    public async Task Deciding_the_gate_ends_the_run_and_merges_nothing(bool approve, RunOutcome expected)
    {
        using var repo = new TestRepo();
        var head = repo.Git("rev-parse", "HEAD");
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(Direct, new RunOptions());

        var result = await driver.DecideAsync(run.RunId, approve);

        Assert.Equal(expected, result.Outcome);
        Assert.Equal(expected, repo.Events(run.RunId).OfType<RunFinished>().Single().Outcome);
        Assert.Equal(head, repo.Git("rev-parse", "main"));
        Assert.False(File.Exists(Path.Combine(repo.Root, "src", "ok.txt")));
        await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync(run.RunId, approve));
    }

    [Fact]
    public async Task A_verifier_on_the_same_model_as_its_author_is_refused()
    {
        var models = new Dictionary<string, string> { ["cheap"] = "model-a", ["strong"] = "model-b", ["verifier"] = "model-b" };
        using var repo = new TestRepo(DefaultConfig with { Models = models });

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions()));

        Assert.Equal(SetupError.VerifierSharesModel, e.Error);
        AssertNothingStarted(repo);
    }

    [Fact]
    public async Task Unrelated_levels_may_share_a_model()
    {
        var models = new Dictionary<string, string> { ["cheap"] = "model-b", ["strong"] = "model-b", ["verifier"] = "model-c" };
        using var repo = new TestRepo(DefaultConfig with { Models = models });

        var result = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());

        Assert.Equal(RunOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_missing_configuration_is_refused()
    {
        using var repo = new TestRepo();
        File.Delete(Path.Combine(repo.Root, SalonConfig.RelativePath));

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions()));

        Assert.Equal(SetupError.ConfigMissing, e.Error);
        AssertNothingStarted(repo);
    }

    [Fact]
    public async Task An_unmapped_model_level_is_refused()
    {
        var models = new Dictionary<string, string> { ["strong"] = "model-b" };
        using var repo = new TestRepo(DefaultConfig with { Models = models });

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions()));

        Assert.Equal(SetupError.UnmappedModel, e.Error);
        AssertNothingStarted(repo);
    }

    [Fact]
    public async Task An_undefined_check_is_refused()
    {
        var checks = new Dictionary<string, string> { ["build"] = "git --version" };
        using var repo = new TestRepo(DefaultConfig with { Checks = checks });

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions()));

        Assert.Equal(SetupError.UndefinedCheck, e.Error);
        AssertNothingStarted(repo);
    }

    [Fact]
    public async Task An_invalid_workflow_is_refused()
    {
        using var repo = new TestRepo();
        var noGate = Direct with { Steps = [.. Direct.Steps.Take(3)] };

        var e = await Assert.ThrowsAsync<SalonSetupException>(
            () => repo.Driver(new FakeProvider(Script(Passing))).StartAsync(noGate, new RunOptions()));

        Assert.Equal(SetupError.WorkflowInvalid, e.Error);
        Assert.Equal(Validator.NoFinalHumanGate, Assert.Single(e.Violations).Code);
        AssertNothingStarted(repo);
    }

    [Fact]
    public void A_valid_configuration_loads()
    {
        using var repo = new TestRepo();

        var config = ConfigLoader.Load(repo.Root);

        Assert.Equal("model-c", config.Models["verifier"]);
        Assert.Equal("git --version", config.Checks["build"]);
    }

    private static void AssertNothingStarted(TestRepo repo)
    {
        Assert.False(Directory.Exists(repo.RunsDirectory));
        Assert.Empty(repo.SalonBranches());
    }
}
