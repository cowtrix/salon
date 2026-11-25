using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>The two committed records of a run: the summary of its process and the outcome a human gave it.</summary>
public class RecordsTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static string Summary(string runId) => Driver.RecordPath(runId, "summary.md");

    private static string Outcome(string runId) => Driver.RecordPath(runId, "outcome.md");

    private static TestRepo RepoWithIgnoreRules()
    {
        var repo = new TestRepo();
        File.Copy(Path.Combine(AppContext.BaseDirectory, "Fixtures", "salon.gitignore"), Path.Combine(repo.Root, "docs", "salon", ".gitignore"));
        repo.Commit("ignore run state");
        return repo;
    }

    [Fact]
    public async Task At_the_final_gate_the_summary_is_the_last_commit_on_the_run_branch()
    {
        using var repo = RepoWithIgnoreRules();

        var run = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());

        Assert.Equal([Summary(run.RunId)], repo.Git("show", "--name-only", "--format=", run.RunBranch).Split('\n'));
        Assert.Equal("salon <salon@localhost>", repo.Git("log", "-1", "--format=%an <%ae>", run.RunBranch));
        Assert.False(File.Exists(Path.Combine(run.RunDirectory, "summary.md")));
        Assert.Empty(repo.Status());
    }

    [Fact]
    public async Task The_summary_says_how_the_run_stopped_and_nothing_about_the_decision()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(Direct, new RunOptions());
        var before = repo.Git("rev-parse", $"{run.RunBranch}:{Summary(run.RunId)}");

        await driver.DecideAsync(run.RunId, approve: true, reason: "looks right");

        var text = repo.Show(run.RunBranch, Summary(run.RunId));
        Assert.Equal(before, repo.Git("rev-parse", $"{run.RunBranch}:{Summary(run.RunId)}"));
        Assert.Contains("stopped: gate", text);
        Assert.DoesNotContain("outcome", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("approved", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("looks right", text);
    }

    [Fact]
    public async Task Resuming_and_deciding_never_commit_the_summary_again()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(Direct, new RunOptions());

        await repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync(run.RunId);
        await driver.DecideAsync(run.RunId, approve: true);
        await repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync(run.RunId);

        Assert.Equal(
            [$"salon: outcome of run {run.RunId}", $"salon: summary of run {run.RunId}", "salon: implement (attempt 1)"],
            repo.Git("log", "--format=%s", $"main..{run.RunBranch}").Split('\n'));
    }

    [Fact]
    public async Task A_summary_commit_cut_off_before_its_event_is_adopted_on_resume()
    {
        using var repo = new TestRepo();
        var run = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());
        var log = Path.Combine(run.RunDirectory, "events.jsonl");
        var lines = File.ReadAllLines(log);
        Assert.Contains("summaryRecorded", lines[^1]);
        File.WriteAllLines(log, lines[..^1]);

        var resumed = await repo.Driver(new FakeProvider(Script(Passing))).ResumeAsync(run.RunId);

        Assert.Equal(RunOutcome.AwaitingGate, resumed.Outcome);
        Assert.Equal("2", repo.Git("rev-list", "--count", $"main..{run.RunBranch}"));
        Assert.Equal(repo.Git("rev-parse", run.RunBranch), repo.Events(run.RunId).OfType<SummaryRecorded>().Single().Commit);
    }

    [Fact]
    public async Task An_escalated_run_keeps_its_summary_in_the_run_folder_only()
    {
        using var repo = RepoWithIgnoreRules();

        var run = await repo.Driver(new FakeProvider(Script(Failing))).StartAsync(Direct, new RunOptions());

        Assert.Equal(RunOutcome.Escalated, run.Outcome);
        Assert.Contains("stopped: escalated", File.ReadAllText(Path.Combine(run.RunDirectory, "summary.md")));
        Assert.False(repo.BranchHas(run.RunBranch, Summary(run.RunId)));
        Assert.Equal([$"?? {Summary(run.RunId)}"], repo.Status());
        Assert.Empty(repo.Events(run.RunId).OfType<OutcomeRecorded>());
    }

    [Fact]
    public async Task A_run_over_budget_keeps_its_summary_in_the_run_folder_only()
    {
        using var repo = new TestRepo(DefaultConfig with { Budget = 10 });

        var run = await repo.Driver(new FakeProvider(Script(Writes("src/ok.txt", "pass", tokens: 50)))).StartAsync(Direct, new RunOptions());

        Assert.Equal(RunOutcome.BudgetExceeded, run.Outcome);
        Assert.Contains("stopped: budget", File.ReadAllText(Path.Combine(run.RunDirectory, "summary.md")));
        Assert.False(repo.BranchHas(run.RunBranch, Summary(run.RunId)));
    }

    [Fact]
    public async Task An_approved_run_carries_its_outcome_on_the_branch_and_still_merges()
    {
        using var repo = RepoWithIgnoreRules();
        var driver = new Driver(repo.Root, new FakeProvider(Script(Passing)), new HardeningTests.FixedTime(new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero)));
        var run = await driver.StartAsync(Direct, new RunOptions { RunId = "r1" });
        var change = repo.Git("rev-parse", $"{run.RunBranch}~1");

        var decided = await driver.DecideAsync("r1", approve: true);

        Assert.Equal(RunOutcome.Approved, decided.Outcome);
        Assert.Equal([Outcome("r1")], repo.Git("show", "--name-only", "--format=", run.RunBranch).Split('\n'));
        Assert.Equal(
            $"---\nrun: r1\ndecision: accepted\nby: test\nat: 2026-11-25T10:00:00Z\nran: worktree, branch salon/r1\nchange: {change}\n---\n\n# Outcome of run r1\n\nAccepted by test at gate `approve`.",
            repo.Show(run.RunBranch, Outcome("r1")).ReplaceLineEndings("\n"));
        Assert.False(File.Exists(Path.Combine(run.RunDirectory, "outcome.md")));
        Assert.Empty(repo.Status());

        repo.Git("merge", "--quiet", "--no-edit", run.RunBranch);
        Assert.True(File.Exists(Path.Combine(run.RunDirectory, "summary.md")));
        Assert.True(File.Exists(Path.Combine(run.RunDirectory, "outcome.md")));
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
    }

    [Fact]
    public async Task A_rejected_run_leaves_its_records_in_the_run_folder_for_the_human()
    {
        using var repo = RepoWithIgnoreRules();
        var driver = new Driver(repo.Root, new FakeProvider(Script(Passing)), new HardeningTests.FixedTime(new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero)));
        var run = await driver.StartAsync(Direct, new RunOptions { RunId = "r1" });
        var head = repo.Git("rev-parse", run.RunBranch);
        var change = repo.Git("rev-parse", $"{run.RunBranch}~1");

        var decided = await driver.DecideAsync("r1", approve: false, reason: "wrong approach\n");

        Assert.Equal(RunOutcome.Rejected, decided.Outcome);
        Assert.Equal(head, repo.Git("rev-parse", run.RunBranch));
        Assert.Equal(
            $"---\nrun: r1\ndecision: rejected\nby: test\nat: 2026-11-25T10:00:00Z\nran: worktree, branch salon/r1\nchange: {change}\n---\n\n# Outcome of run r1\n\nRejected by test at gate `approve`.\n\n## Reason\n\nwrong approach\n",
            File.ReadAllText(Path.Combine(run.RunDirectory, "outcome.md")));
        Assert.Equal(
            repo.Show(run.RunBranch, Summary("r1")),
            File.ReadAllText(Path.Combine(run.RunDirectory, "summary.md")).Trim());
        Assert.Equal([$"?? {Outcome("r1")}", $"?? {Summary("r1")}"], repo.Status());
    }

    private static Workflow TwoGates(string lateCheck = "build") => Direct with
    {
        Steps =
        [
            .. Direct.Steps.Take(3),
            new Step { Id = "mid", Kind = StepKind.HumanGate },
            new Step { Id = "late", Kind = StepKind.Check, Checks = [lateCheck] },
            Direct.Steps[3],
        ],
    };

    [Fact]
    public async Task The_branch_merges_as_soon_as_the_summary_is_on_it()
    {
        using var repo = RepoWithIgnoreRules();
        var run = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Direct, new RunOptions());

        repo.Git("merge", "--quiet", "--no-edit", run.RunBranch);

        Assert.True(File.Exists(Path.Combine(run.RunDirectory, "summary.md")));
        Assert.Empty(repo.Status());
    }

    [Fact]
    public async Task A_run_paused_at_an_earlier_gate_has_no_summary_yet()
    {
        using var repo = new TestRepo();

        var run = await repo.Driver(new FakeProvider(Script(Passing))).StartAsync(TwoGates(), new RunOptions());

        Assert.Equal(RunOutcome.AwaitingGate, run.Outcome);
        Assert.Null(run.SummaryCommit);
        Assert.False(File.Exists(Path.Combine(run.RunDirectory, "summary.md")));
        Assert.False(repo.BranchHas(run.RunBranch, Summary(run.RunId)));
        Assert.Empty(repo.Events(run.RunId).OfType<SummaryRecorded>());
    }

    [Fact]
    public async Task A_rejection_at_an_earlier_gate_is_in_the_outcome_and_not_in_the_summary()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(TwoGates(), new RunOptions());

        var decided = await driver.DecideAsync(run.RunId, approve: false);

        var summary = File.ReadAllText(Path.Combine(run.RunDirectory, "summary.md"));
        Assert.Equal(RunOutcome.Rejected, decided.Outcome);
        Assert.Contains("stopped: gate", summary);
        Assert.DoesNotContain("rejected", summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Rejected by test at gate `mid`.", File.ReadAllText(Path.Combine(run.RunDirectory, "outcome.md")));
        Assert.False(repo.BranchHas(run.RunBranch, Summary(run.RunId)));
    }

    [Fact]
    public async Task A_run_that_escalates_after_an_approved_gate_has_no_outcome()
    {
        var checks = new Dictionary<string, string>(DefaultConfig.Checks) { ["boom"] = FailingCheck };
        using var repo = new TestRepo(DefaultConfig with { Checks = checks });
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(TwoGates("boom"), new RunOptions());

        var decided = await driver.DecideAsync(run.RunId, approve: true, reason: "mid ok");

        var summary = File.ReadAllText(Path.Combine(run.RunDirectory, "summary.md"));
        Assert.Equal(RunOutcome.Escalated, decided.Outcome);
        Assert.Contains("stopped: escalated", summary);
        Assert.Contains("- mid: approved", summary);
        Assert.False(File.Exists(Path.Combine(run.RunDirectory, "outcome.md")));
        Assert.Empty(repo.Events(run.RunId).OfType<OutcomeRecorded>());
    }

    [Fact]
    public async Task A_decision_on_a_moved_branch_is_refused_and_can_be_retried()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(Direct, new RunOptions());
        var head = repo.Git("rev-parse", run.RunBranch);
        repo.Git("update-ref", $"refs/heads/{run.RunBranch}", "main");

        await Assert.ThrowsAsync<GitException>(() => driver.DecideAsync(run.RunId, approve: true));

        Assert.Empty(repo.Events(run.RunId).OfType<GateDecided>());
        repo.Git("update-ref", $"refs/heads/{run.RunBranch}", head);
        Assert.Equal(RunOutcome.Approved, (await driver.DecideAsync(run.RunId, approve: true)).Outcome);
        Assert.True(repo.BranchHas(run.RunBranch, Outcome(run.RunId)));
    }

    [Fact]
    public async Task A_rejection_straight_after_a_cut_off_summary_commit_keeps_the_committed_summary()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var run = await driver.StartAsync(Direct, new RunOptions());
        var log = Path.Combine(run.RunDirectory, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log)[..^1]);

        await driver.DecideAsync(run.RunId, approve: false);

        Assert.Equal(repo.Git("rev-parse", run.RunBranch), repo.Events(run.RunId).OfType<SummaryRecorded>().Single().Commit);
        Assert.Equal(
            repo.Show(run.RunBranch, Summary(run.RunId)),
            File.ReadAllText(Path.Combine(run.RunDirectory, "summary.md")).Trim());
    }

    [Fact]
    public async Task A_step_that_writes_harness_settings_is_stopped()
    {
        using var repo = new TestRepo();

        var run = await repo.Driver(new FakeProvider(Script(Writes(".claude/settings.json", "{}")))).StartAsync(Direct, new RunOptions());

        Assert.Equal(RunOutcome.Escalated, run.Outcome);
        Assert.Contains(".claude/settings.json", repo.Events(run.RunId).OfType<ScopeViolation>().Single().Paths);
        Assert.False(repo.BranchHas(run.RunBranch, ".claude/settings.json"));
    }

    [Fact]
    public void A_scope_reaching_into_harness_settings_is_refused()
    {
        var workflow = Direct with
        {
            Steps = [.. Direct.Steps.Select(s => s.Id == "implement" ? s with { WriteScope = [".claude/**"] } : s)],
        };

        Assert.Contains(Validator.Validate(workflow), v => v.Code == Validator.ScopeOverlapsProtectedPath);
    }

    [Fact]
    public void Harness_settings_are_outside_every_scope()
    {
        var step = Direct.FindStep("implement")! with { WriteScope = ["**"] };

        var outside = Driver.OutsideScope(step, Policy.ProtectedPaths(null), [".claude/settings.json", "src/a.txt"]);

        Assert.Equal([".claude/settings.json"], outside);
    }
}
