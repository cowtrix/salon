using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>The two committed records of a task: the summary of its process and the outcome a human gave it.</summary>
public class RecordsTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static string Summary(string taskId) => Driver.RecordPath(taskId, "summary.md");

    private static string Outcome(string taskId) => Driver.RecordPath(taskId, "outcome.md");

    private static SimulatedTestRepo NewRepo(SalonConfig? config = null)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        return repo;
    }

    private static SimulatedTestRepo RepoWithIgnoreRules()
    {
        var repo = NewRepo();
        // The simulation reads only the top .gitignore and has no negation: the run state docs/salon/.gitignore ignores,
        // named file by file, with the summary and the outcome left out as that file leaves them.
        repo.Write(".gitignore", "docs/salon/tasks/*/events.jsonl\ndocs/salon/tasks/*/task.json\ndocs/salon/tasks/*/task.lock\ndocs/salon/tasks/*/replies.lock\ndocs/salon/tasks/*/workflow.json\ndocs/salon/boards/\n");
        repo.Commit("ignore run state");
        return repo;
    }

    private static Driver FixedClockDriver(SimulatedTestRepo repo)
    {
        Driver driver = new(repo.Root, new FakeProvider(Script(Passing)), new HardeningTests.FixedTime(new DateTimeOffset(2026, 11, 25, 10, 0, 0, TimeSpan.Zero)), sourceControl: repo.Source);
        driver.Commands = new SimulatedChecks();
        return driver;
    }

    [Fact]
    public async Task At_the_final_gate_the_summary_is_the_last_commit_on_the_task_branch()
    {
        using var repo = RepoWithIgnoreRules();

        var task = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        Assert.Equal([Summary(task.TaskId)], repo.ChangedIn(task.TaskBranch));
        Assert.Equal("salon <salon@localhost>", repo.AuthorOf(task.TaskBranch));
        Assert.False(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.Empty(repo.StatusBesidesCatalogue());
    }

    [Fact]
    public async Task The_summary_says_how_the_task_stopped_and_nothing_about_the_decision()
    {
        using var repo = NewRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());
        var before = repo.FileId(task.TaskBranch, Summary(task.TaskId));

        await driver.DecideAsync(task.TaskId, approve: true, reason: "looks right");

        var text = repo.Show(task.TaskBranch, Summary(task.TaskId));
        Assert.Equal(before, repo.FileId(task.TaskBranch, Summary(task.TaskId)));
        Assert.Contains("stopped: gate", text);
        Assert.DoesNotContain("outcome", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("approved", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("looks right", text);
    }

    [Fact]
    public async Task Resuming_and_deciding_never_commit_the_summary_again()
    {
        using var repo = NewRepo();
        var initial = repo.Head();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);
        await driver.DecideAsync(task.TaskId, approve: true);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.Equal(
            [$"salon: [TST-TK-1 outcome] task {task.TaskId}", $"salon: [TST-TK-1 summary] task {task.TaskId}", $"salon: [TST-TK-1 implement·1] task {task.TaskId}", "salon: [TST-TK-1 address] Record the address in the catalogue"],
            repo.SubjectsBetween(initial, task.TaskBranch));
    }

    [Fact]
    public async Task A_summary_commit_cut_off_before_its_event_is_adopted_on_resume()
    {
        using var repo = NewRepo();
        var task = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());
        var log = Path.Combine(task.TaskDirectory, "events.jsonl");
        var lines = File.ReadAllLines(log);
        Assert.Contains("summaryRecorded", lines[^1]);
        File.WriteAllLines(log, lines[..^1]);

        var resumed = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Equal(2, repo.CommitCount(task.TaskBranch, notIn: "main"));
        Assert.Equal(repo.Rev(task.TaskBranch), repo.Events(task.TaskId).OfType<SummaryRecorded>().Single().Commit);
    }

    [Fact]
    public async Task An_escalated_task_keeps_its_summary_in_the_task_folder_only()
    {
        using var repo = RepoWithIgnoreRules();

        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        var waiting = await driver.StartAsync(Direct, new TaskOptions());
        Assert.False(File.Exists(Path.Combine(waiting.TaskDirectory, "summary.md")));

        var task = await driver.GiveUpAsync(waiting.TaskId);

        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        Assert.Contains("stopped: escalated", File.ReadAllText(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.False(repo.BranchHas(task.TaskBranch, Summary(task.TaskId)));
        Assert.Equal([$"?? {Summary(task.TaskId)}"], repo.StatusBesidesCatalogue());
        Assert.Empty(repo.Events(task.TaskId).OfType<OutcomeRecorded>());
    }

    [Fact]
    public async Task A_task_over_budget_keeps_its_summary_in_the_task_folder_only()
    {
        using var repo = NewRepo(DefaultConfig with { Budget = 10 });

        var driver = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass", tokens: 50))));
        var waiting = await driver.StartAsync(Direct, new TaskOptions());
        Assert.False(File.Exists(Path.Combine(waiting.TaskDirectory, "summary.md")));

        var task = await driver.GiveUpAsync(waiting.TaskId);

        Assert.Equal(TaskOutcome.BudgetExceeded, task.Outcome);
        Assert.Contains("stopped: budget", File.ReadAllText(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.False(repo.BranchHas(task.TaskBranch, Summary(task.TaskId)));
    }

    [Fact]
    public async Task An_approved_task_carries_its_outcome_on_the_branch_and_is_merged_with_it()
    {
        using var repo = RepoWithIgnoreRules();
        var driver = FixedClockDriver(repo);
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r1" });
        var change = repo.Before(task.TaskBranch);

        var decided = await driver.DecideAsync("r1", approve: true);

        Assert.Equal(TaskOutcome.Approved, decided.Outcome);
        Assert.Equal([Outcome("r1")], repo.ChangedIn(task.TaskBranch));
        var outcome = repo.Show(task.TaskBranch, Outcome("r1")).ReplaceLineEndings("\n");
        Assert.StartsWith($"---\ntask: r1\ndecision: accepted\nby: test\nat: 2026-11-25T10:00:00Z\nran: worktree, branch {task.TaskBranch}\nchange: {change}\n---\n\n# Outcome of task r1\n\n", outcome);
        Assert.Contains("`approve`", outcome);
        Assert.Equal(repo.Rev(task.TaskBranch), repo.Rev("main"));
        Assert.Empty(repo.StatusBesidesCatalogue());
        Assert.True(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.True(File.Exists(Path.Combine(task.TaskDirectory, "outcome.md")));
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")));
    }

    [Fact]
    public async Task A_rejected_task_leaves_its_records_in_the_task_folder_for_the_human()
    {
        using var repo = RepoWithIgnoreRules();
        var driver = FixedClockDriver(repo);
        var task = await driver.StartAsync(Direct, new TaskOptions { TaskId = "r1" });
        var head = repo.Rev(task.TaskBranch);
        var change = repo.Before(task.TaskBranch);

        var decided = await driver.DecideAsync("r1", approve: false, reason: "wrong approach\n");

        Assert.Equal(TaskOutcome.Rejected, decided.Outcome);
        Assert.Equal(head, repo.Rev(task.TaskBranch));
        var outcome = File.ReadAllText(Path.Combine(task.TaskDirectory, "outcome.md"));
        Assert.StartsWith($"---\ntask: r1\ndecision: rejected\nby: test\nat: 2026-11-25T10:00:00Z\nran: worktree, branch {task.TaskBranch}\nchange: {change}\n---\n\n# Outcome of task r1\n\n", outcome);
        Assert.Contains("`approve`", outcome);
        Assert.EndsWith("\n\n## Reason\n\nwrong approach\n", outcome);
        Assert.Equal(
            repo.Show(task.TaskBranch, Summary("r1")),
            File.ReadAllText(Path.Combine(task.TaskDirectory, "summary.md")).Trim());
        Assert.Equal([$"?? {Outcome("r1")}", $"?? {Summary("r1")}"], repo.StatusBesidesCatalogue());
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
        var task = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());

        repo.MergeByHand(task.TaskBranch);

        Assert.True(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.Empty(repo.StatusBesidesCatalogue());
    }

    [Fact]
    public async Task A_task_paused_at_an_earlier_gate_has_no_summary_yet()
    {
        using var repo = NewRepo();

        var task = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(TwoGates(), new TaskOptions());

        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
        Assert.Null(task.SummaryCommit);
        Assert.False(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.False(repo.BranchHas(task.TaskBranch, Summary(task.TaskId)));
        Assert.Empty(repo.Events(task.TaskId).OfType<SummaryRecorded>());
    }

    [Fact]
    public async Task A_rejection_at_an_earlier_gate_is_in_the_outcome_and_not_in_the_summary()
    {
        using var repo = NewRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(TwoGates(), new TaskOptions());

        var decided = await driver.DecideAsync(task.TaskId, approve: false);

        var summary = File.ReadAllText(Path.Combine(task.TaskDirectory, "summary.md"));
        Assert.Equal(TaskOutcome.Rejected, decided.Outcome);
        Assert.Contains("stopped: gate", summary);
        Assert.DoesNotContain("rejected", summary, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Rejected by test at gate `mid`.", File.ReadAllText(Path.Combine(task.TaskDirectory, "outcome.md")));
        Assert.False(repo.BranchHas(task.TaskBranch, Summary(task.TaskId)));
    }

    [Fact]
    public async Task A_task_that_escalates_after_an_approved_gate_has_no_outcome()
    {
        var checks = new Dictionary<string, string>(DefaultConfig.Checks) { ["boom"] = FailingCheck };
        using var repo = NewRepo(DefaultConfig with { Checks = checks });
        var answers = new SimulatedChecks();
        answers.Table.Answers(FailingCheck, 7, "boom");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)), answers);
        var task = await driver.StartAsync(TwoGates("boom"), new TaskOptions());

        var decided = await driver.DecideAsync(task.TaskId, approve: true, reason: "mid ok");

        Assert.False(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
        decided = await driver.GiveUpAsync(task.TaskId);

        var summary = File.ReadAllText(Path.Combine(task.TaskDirectory, "summary.md"));
        Assert.Equal(TaskOutcome.Escalated, decided.Outcome);
        Assert.Contains("stopped: escalated", summary);
        Assert.Contains("- mid: approved", summary);
        Assert.False(File.Exists(Path.Combine(task.TaskDirectory, "outcome.md")));
        Assert.Empty(repo.Events(task.TaskId).OfType<OutcomeRecorded>());
    }

    [Fact]
    public async Task A_decision_on_a_moved_branch_is_refused_and_can_be_retried()
    {
        using var repo = NewRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());
        var head = repo.Rev(task.TaskBranch);
        repo.MoveBranch(task.TaskBranch, repo.Rev("main"));

        await Assert.ThrowsAsync<GitException>(() => driver.DecideAsync(task.TaskId, approve: true));

        Assert.Empty(repo.Events(task.TaskId).OfType<GateDecided>());
        repo.MoveBranch(task.TaskBranch, head);
        Assert.Equal(TaskOutcome.Approved, (await driver.DecideAsync(task.TaskId, approve: true)).Outcome);
        Assert.True(repo.BranchHas(task.TaskBranch, Outcome(task.TaskId)));
    }

    [Fact]
    public async Task A_rejection_straight_after_a_cut_off_summary_commit_keeps_the_committed_summary()
    {
        using var repo = NewRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Direct, new TaskOptions());
        var log = Path.Combine(task.TaskDirectory, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log)[..^1]);

        await driver.DecideAsync(task.TaskId, approve: false);

        Assert.Equal(repo.Rev(task.TaskBranch), repo.Events(task.TaskId).OfType<SummaryRecorded>().Single().Commit);
        Assert.Equal(
            repo.Show(task.TaskBranch, Summary(task.TaskId)),
            File.ReadAllText(Path.Combine(task.TaskDirectory, "summary.md")).Trim());
    }

    [Fact]
    public async Task A_step_that_writes_harness_settings_is_stopped()
    {
        using var repo = NewRepo();

        var task = await repo.DriverWithChecks(new FakeProvider(Script(Writes(".claude/settings.json", "{}")))).StartAsync(Direct, new TaskOptions());

        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        Assert.Contains(".claude/settings.json", repo.Events(task.TaskId).OfType<ScopeViolation>().Single().Paths);
        Assert.False(repo.BranchHas(task.TaskBranch, ".claude/settings.json"));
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
