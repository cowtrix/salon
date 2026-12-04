using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanTaskTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] {gate} Land.\n";

    /// <summary>A repository whose plan is approved, and which has moved on by one commit since.</summary>
    private static SimulatedTestRepo Approved(string[]? territory = null)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, territory ?? ["src/**", "tests/**"], TimeProvider.System);
        repo.Write("src/since.txt", "since\n");
        repo.CommitPath("src/since.txt", "Since the plan was approved");
        return repo;
    }

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, FakeAttempt attempt, params string[] steps) =>
        Start(repo, Direct, id, attempt, steps);

    private static Task<TaskResult> Start(SimulatedTestRepo repo, Workflow workflow, string id, FakeAttempt attempt, params string[] steps) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(workflow, new TaskOptions { TaskId = id, Steps = steps });

    private static PlanState Plan(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private static TaskState State(SimulatedTestRepo repo, string id) => TaskState.Fold(repo.Events(id));

    [Fact]
    public async Task A_task_of_a_plan_starts_from_the_plans_branch_and_its_log_names_the_plan_and_the_steps()
    {
        using var repo = Approved();
        var cut = repo.Rev("tst/pl-1");
        Assert.NotEqual(cut, repo.Head());

        await Start(repo, "t", Passing, "tst-pl-1b");

        var started = Assert.IsType<TaskStarted>(repo.Events("t")[0]);
        Assert.Equal(cut, started.BaseCommit);
        Assert.Equal(("TST-PL-1", "TST-TK-1", "tst/tk-1"), (started.Plan, started.Address, started.TaskBranch));
        Assert.Equal(["TST-PL-1b"], started.Steps);
        Assert.Equal(["src/**", "tests/**"], started.Territory);
        Assert.False(repo.BranchHas("tst/tk-1", "src/since.txt"));
        var task = Assert.Single(Plan(repo).Tasks);
        Assert.Equal(("t", "TST-TK-1"), (task.TaskId, task.Address));
        Assert.Equal(["b"], task.Steps);
    }

    [Fact]
    public async Task A_plan_not_approved_starts_nothing()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write(Document, Text);
        repo.Commit("A plan");

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "t", Passing, "TST-PL-1b"));

        Assert.Contains("not approved", refused.Message);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "t")));
        Assert.False(File.Exists(Path.Combine(repo.Root, "docs", "salon", "catalogue.json")));
        Assert.Equal([], repo.SalonBranches());
    }

    [Fact]
    public async Task Its_workflow_runs_without_the_users_gate_and_its_work_is_merged_into_the_plans_branch_with_its_step_ticked()
    {
        using var repo = Approved();
        var head = repo.Head();
        var cut = repo.Rev("tst/pl-1");

        var result = await Start(repo, "t", Passing, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.DoesNotContain(repo.Events("t"), e => e is GateOpened or GateDecided);
        Assert.DoesNotContain(SalonJson.ParseWorkflow(File.ReadAllText(Path.Combine(repo.TasksDirectory, "t", "workflow.json"))).Steps, s => s.Kind == StepKind.HumanGate);
        var merged = Assert.Single(repo.Events("t").OfType<Merged>());
        var tip = repo.Rev("tst/pl-1");
        Assert.Equal(("tst/pl-1", tip), (merged.Into, merged.Commit));
        Assert.True(repo.IsAncestor(cut, tip));
        Assert.True(repo.IsAncestor(repo.Rev("tst/tk-1"), tip));
        Assert.Equal("pass", repo.Show("tst/pl-1", "src/ok.txt"));
        Assert.Equal(Text.Replace("- [ ] [[b]]", "- [x] [[b]] {by TST-TK-1}"), repo.Show("tst/pl-1", Document) + "\n");
        Assert.True(repo.BranchHas("tst/pl-1", "docs/salon/tasks/t/summary.md"));
        Assert.Equal([Document], repo.ChangedIn(tip));
        Assert.Equal(tip, Assert.Single(Plan(repo).Tasks).Merged);

        Assert.Equal([head], repo.Parents(repo.Head()));
        Assert.Equal([Catalogue.RelativePath], repo.ChangedIn(repo.Head()));
        Assert.False(repo.HeadHas("src/ok.txt"));
        Assert.Equal(Text, File.ReadAllText(Path.Combine(repo.Root, Document)));
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task The_checks_are_run_on_the_plans_branch_after_the_merge_and_recorded_once()
    {
        using var repo = Approved();
        var checks = new SimulatedChecks();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)), checks);

        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });
        await driver.MergeAsync("t");

        var plan = Plan(repo);
        Assert.Equal([repo.Rev("tst/pl-1")], plan.Checked);
        Assert.Null(plan.Escalation);
        Assert.Equal(2, repo.Events("t").OfType<CheckResult>().Count());
    }

    private sealed class FailsOnThePlansBranch(SimulatedChecks inner) : ICommandRunner
    {
        public Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken) =>
            Path.GetFileName(request.WorkingDirectory).StartsWith("plan-", StringComparison.Ordinal)
                ? Task.FromResult(new ToolProcessResult(3, "it broke\n", TimeSpan.Zero, ToolProcessEnd.Completed))
                : inner.RunAsync(request, cancellationToken);
    }

    [Fact]
    public async Task A_check_that_fails_on_the_plans_branch_is_an_escalation_about_the_branch()
    {
        using var repo = Approved();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = new FailsOnThePlansBranch(new SimulatedChecks());

        var result = await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.True(result.Merge!.Done);
        var escalation = Plan(repo).Escalation;
        Assert.NotNull(escalation);
        Assert.Equal((repo.Rev("tst/pl-1"), "t", "build"), (escalation.Commit, escalation.TaskId, escalation.Check));
        Assert.Contains("it broke", escalation.Output);
        Assert.Equal(0, repo.WorkingCopyCount());
    }

    [Fact]
    public async Task A_long_output_of_a_check_failed_after_a_tasks_merge_is_recorded_with_its_start_and_end()
    {
        var said = $"the start{new string('x', 20_000)}the end";
        using var repo = Approved();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        driver.Commands = new OnThePlansBranch(() => 3, said);

        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });

        Assert.Equal(CheckOutput.Kept(said), Plan(repo).Escalation!.Output);
    }

    /// <summary>Answers the checks run on the plan's branch as told, and every other as the simulation does.</summary>
    private sealed class OnThePlansBranch(Func<int> exitCode, string said = "said\n") : ICommandRunner
    {
        private readonly SimulatedChecks _inner = new();

        public Task<ToolProcessResult> RunAsync(CommandRequest request, CancellationToken cancellationToken) =>
            Path.GetFileName(request.WorkingDirectory).StartsWith("plan-", StringComparison.Ordinal)
                ? Task.FromResult(new ToolProcessResult(exitCode(), said, TimeSpan.Zero, ToolProcessEnd.Completed))
                : _inner.RunAsync(request, cancellationToken);
    }

    private static Driver With(SimulatedTestRepo repo, FakeAttempt attempt, Func<int> onThePlansBranch)
    {
        var driver = repo.Driver(new FakeProvider(Script(attempt)));
        driver.Commands = new OnThePlansBranch(onThePlansBranch);
        return driver;
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5)]
    public async Task Checks_of_an_earlier_merge_that_end_after_a_later_ones_change_nothing_about_the_escalation(int earlier)
    {
        using var repo = Approved();

        // The first merge's checks cannot be run, so they are still owed when the second's have failed.
        await With(repo, Passing, () => throw new IOException("no room")).StartAsync(Direct, new TaskOptions { TaskId = "one", Steps = ["TST-PL-1b"] });
        var first = repo.Rev("tst/pl-1");
        Assert.Empty(Plan(repo).Checked);
        await With(repo, Writes("src/more.txt", "more"), () => 3).StartAsync(Direct, new TaskOptions { TaskId = "two", Steps = ["TST-PL-1c"] });
        var second = repo.Rev("tst/pl-1");
        Assert.Equal((second, "two"), (Plan(repo).Escalation!.Commit, Plan(repo).Escalation!.TaskId));

        await With(repo, Passing, () => earlier).MergeAsync("one");

        var plan = Plan(repo);
        Assert.Equal([second, first], plan.Checked);
        Assert.Equal((second, "two"), (plan.Escalation!.Commit, plan.Escalation.TaskId));
    }

    [Fact]
    public async Task Checks_of_a_later_merge_end_the_escalation_an_earlier_merge_raised()
    {
        using var repo = Approved();
        await With(repo, Passing, () => 3).StartAsync(Direct, new TaskOptions { TaskId = "one", Steps = ["TST-PL-1b"] });
        Assert.Equal("one", Plan(repo).Escalation!.TaskId);

        await With(repo, Writes("src/more.txt", "more"), () => 0).StartAsync(Direct, new TaskOptions { TaskId = "two", Steps = ["TST-PL-1c"] });

        Assert.Null(Plan(repo).Escalation);
    }

    [Fact]
    public async Task A_task_the_plan_no_longer_has_for_its_steps_is_not_merged()
    {
        using var repo = Approved();
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });
        repo.CheckOutBranch(main);
        var tip = repo.Rev("tst/pl-1");
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDropped { TaskId = "t" });

        var held = await driver.MergeAsync("t");

        Assert.False(held.Merge!.Done);
        Assert.Contains("no longer has this task", held.Merge.Problem);
        Assert.Equal(tip, repo.Rev("tst/pl-1"));
    }

    [Fact]
    public async Task A_second_task_is_merged_beside_the_first_and_both_steps_are_ticked()
    {
        using var repo = Approved();
        await Start(repo, "one", Passing, "TST-PL-1b");
        var first = repo.Rev("tst/pl-1");

        await Start(repo, "two", Writes("src/more.txt", "more"), "TST-PL-1c");

        var started = Assert.IsType<TaskStarted>(repo.Events("two")[0]);
        Assert.Equal(first, started.BaseCommit);
        Assert.Equal("more", repo.Show("tst/pl-1", "src/more.txt"));
        Assert.Contains("- [x] [[b]]", repo.Show("tst/pl-1", Document));
        Assert.Contains("- [x] [[c]]", repo.Show("tst/pl-1", Document));
        Assert.All(Plan(repo).Tasks, t => Assert.NotNull(t.Merged));
    }

    [Fact]
    public async Task A_step_a_task_has_is_given_to_no_other_until_that_task_is_declined()
    {
        using var repo = Approved();
        var waits = await Start(repo, "one", new FakeAttempt(), "TST-PL-1b");
        Assert.Equal(TaskOutcome.Escalated, waits.Outcome);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "two", Passing, "TST-PL-1b"));
        Assert.Contains("TST-PL-1b is being done by TST-TK-1", refused.Message);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "two")));

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).GiveUpAsync("one");
        Assert.True(Assert.Single(Plan(repo).Tasks).Dropped);

        var again = await Start(repo, "two", Passing, "TST-PL-1b");
        Assert.True(again.Merge!.Done);
    }

    [Fact]
    public async Task A_part_is_given_to_no_task_while_a_task_of_its_step_is_under_way()
    {
        using var repo = Approved();
        Assert.Equal(TaskOutcome.Escalated, (await Start(repo, "one", new FakeAttempt(), "TST-PL-1b")).Outcome);
        var split = Text.Replace("- [ ] [[c]]", "  - [x] [[b.1]] Half.\n  - [ ] [[b.2]] The rest.\n- [ ] [[c]]");
        repo.MoveBranch("tst/pl-1", repo.MakeCommit(repo.Rev("tst/pl-1"), new Dictionary<string, string?> { [Document] = split }, "By hand"));

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "two", Passing, "TST-PL-1b.2"));

        Assert.Contains("TST-PL-1b.2 is a part of step b, which is being done by TST-TK-1.", refused.Message);
    }

    [Fact]
    public async Task Of_two_starts_for_one_step_at_the_same_moment_one_is_refused()
    {
        using var repo = Approved();

        var tries = await Task.WhenAll(new[] { "one", "two", "three", "four" }.Select(id => Task.Run(async () =>
        {
            try
            {
                return (await Start(repo, id, new FakeAttempt(), "TST-PL-1b")).TaskId;
            }
            catch (SalonSetupException e) when (e.Message.Contains("is being done by", StringComparison.Ordinal))
            {
                return null;
            }
        })));

        var started = Assert.Single(tries, id => id is not null);
        Assert.Equal(started, Assert.Single(Plan(repo).Tasks).TaskId);
        Assert.Equal([started], Directory.GetDirectories(repo.TasksDirectory).Select(Path.GetFileName));
    }

    [Fact]
    public async Task A_start_cut_off_after_the_plans_log_had_it_does_not_keep_its_step()
    {
        using var repo = Approved();
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "gone", Address = "TST-TK-9", Steps = ["b"] });

        var result = await Start(repo, "t", Passing, "TST-PL-1b");

        Assert.True(result.Merge!.Done);
        Assert.Equal([("gone", true), ("t", false)], Plan(repo).Tasks.Select(t => (t.TaskId, t.Dropped)));
    }

    [Fact]
    public async Task One_task_for_two_steps_ticks_both_and_keeps_the_order_given()
    {
        using var repo = Approved();

        await Start(repo, "t", Passing, "tst-pl-1c", "TST-PL-1b");

        Assert.Equal(["TST-PL-1c", "TST-PL-1b"], State(repo, "t").PlanSteps);
        Assert.Equal(["c", "b"], Assert.Single(Plan(repo).Tasks).Steps);
        Assert.Equal(Text.Replace("- [ ] [[b]]", "- [x] [[b]] {by TST-TK-1}").Replace("- [ ] [[c]] {after b}", "- [x] [[c]] {after b; by TST-TK-1}"), repo.Show("tst/pl-1", Document) + "\n");
    }

    [Fact]
    public async Task A_task_of_a_plan_keeps_a_tick_of_its_own_step_in_the_plans_document_though_its_territory_has_not_the_document()
    {
        using var repo = Approved();
        var ticked = Text.Replace("- [ ] [[b]]", "- [x] [[b]] {by TST-TK-1}");

        var result = await Start(repo, "t", new FakeAttempt { Files = { ["src/ok.txt"] = "pass", [Document] = ticked } }, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Empty(repo.Events("t").OfType<ScopeViolation>());
        Assert.Equal(ticked, repo.Show("tst/pl-1", Document) + "\n");
    }

    private static FakeAttempt Building(params FakeToolCall[] calls) => new() { Files = { ["src/ok.txt"] = "pass" }, ToolCalls = [.. calls] };

    private static FakeToolCall PlanStep(string action, string step, string parts = "") => new() { Tool = PlanStepTool.Tool, Select = [action, step, parts] };

    [Fact]
    public async Task A_task_ticks_its_step_with_the_tool_and_the_tick_names_it_on_the_plans_branch()
    {
        using var repo = Approved();

        var result = await Start(repo, "t", Building(PlanStep("tick", "b")), "TST-PL-1b");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        Assert.Equal(Text.Replace("- [ ] [[b]]", "- [x] [[b]] {by TST-TK-1}"), repo.Show("tst/pl-1", Document) + "\n");
        var finished = Assert.Single(repo.Events("t").OfType<ToolCallFinished>());
        Assert.Equal((0, "Step b is ticked, by TST-TK-1."), (finished.ExitCode, finished.Output));
    }

    [Fact]
    public async Task A_step_the_task_split_is_left_as_its_parts_say_when_its_work_is_merged()
    {
        using var repo = Approved();

        var result = await Start(repo, "t", Building(PlanStep("split", "TST-PL-1b", """[{ "text": "The half built.", "built": true }, { "text": "The half left." }]""")), "TST-PL-1b");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        var plan = Plans.Read(One, repo.Show("tst/pl-1", Document));
        Assert.Empty(Plans.Check(plan));
        Assert.False(plan.Find("b")!.Ticked);
        Assert.Equal([(true, (Address?)new Address("TST", "TK", 1)), (false, null)], plan.PartsOf("b").Select(p => (p.Ticked, p.By)));

        var state = Plan(repo);
        Assert.Equal(["  - [x] [[b.1]] {by TST-TK-1} The half built.", "  - [ ] [[b.2]] The half left."], Assert.Single(state.Tasks).Parts);
        var told = Owner.Events(state, []).Single(e => e.Key == "merged:t").Text;
        Assert.Contains("split it into parts, which the plan's branch now has:\n\n  - [x] [[b.1]] {by TST-TK-1} The half built.\n  - [ ] [[b.2]] The half left.", told);
        Assert.Equal(["b.2"], PlanSchedule.Ready(state with { Owed = null }, plan, _ => true).Select(s => s.Letter));

        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "u", Writes("src/rest.txt", "pass"), "TST-PL-1b.2")).Outcome);
        var done = Plans.Read(One, repo.Show("tst/pl-1", Document));
        Assert.True(done.Find("b")!.Ticked);
        Assert.Equal(new Address("TST", "TK", 2), done.Find("b.2")!.By);
        Assert.Empty(Plan(repo).Tasks[1].Parts);
    }

    [Fact]
    public async Task The_tool_refuses_what_is_not_the_tasks_and_is_offered_to_no_task_of_no_plan()
    {
        using var repo = Approved();

        await Start(repo, "t", Building(PlanStep("tick", "c"), PlanStep("untick", "b")), "TST-PL-1b");
        await repo.DriverWithChecks(new FakeProvider(Script(Building(PlanStep("tick", "TST-PL-1b"))))).StartAsync(Direct, new TaskOptions { TaskId = "free" });

        Assert.Equal(
            ["Step c is not this task's. This task builds TST-PL-1b, and their parts.", "Give the action, tick or split, and the step or part."],
            repo.Events("t").OfType<ToolCallRefused>().Select(r => r.Reason));
        Assert.Equal(["This step builds no step of a plan."], repo.Events("free").OfType<ToolCallRefused>().Select(r => r.Reason));
        Assert.False(Plans.Read(One, repo.Show("tst/pl-1", Document)).Find("c")!.Ticked);
    }

    [Fact]
    public async Task The_tool_writes_nothing_while_the_document_holds_a_change_since_the_task_began_that_it_may_not_keep()
    {
        using var repo = Approved();
        var attempt = Building(PlanStep("tick", "b"), PlanStep("tick", ""));
        attempt.Files[Document] = Text.Replace("Three.", "Three, reworded.");

        await Start(repo, "t", attempt, "TST-PL-1b");

        var refused = repo.Events("t").OfType<ToolCallRefused>().Select(r => r.Reason).ToList();
        Assert.Equal(2, refused.Count);
        Assert.StartsWith($"{Document} holds changes since the task began that it may not keep: The plan's document is changed outside step b.", refused[0]);
        Assert.Equal("Give the action, tick or split, and the step or part.", refused[1]);
        Assert.NotEmpty(repo.Events("t").OfType<ScopeViolation>());
    }

    [Fact]
    public async Task A_task_of_a_plan_keeps_no_other_change_of_the_plans_document_and_is_told_why()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write(Document, Text);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["docs/salon/plans/**"], TimeProvider.System);
        var docs = Templates.Load("docs");

        Task<TaskResult> Write(string id, FakeAttempt attempt, string step) =>
            repo.DriverWithChecks(new FakeProvider(new FakeScript { Steps = { ["write"] = [attempt, attempt, attempt] } })).StartAsync(docs, new TaskOptions { TaskId = id, Steps = [step] });

        var own = await Write("own", Writes(Document, Text.Replace("- [ ] [[c]]", "- [x] [[c]] {by TST-TK-1}")), "TST-PL-1b");
        Assert.Equal(TaskOutcome.Escalated, own.Outcome);
        Assert.Equal([Document], repo.Events("own").OfType<ScopeViolation>().First().Paths);
        Assert.Contains("is changed outside step b", repo.Events("own").OfType<StepFinished>().First().Result);
        Assert.Equal(Text, repo.Show("tst/pl-1", Document) + "\n");

        var other = await Write("other", Writes("docs/salon/plans/TST-PL-2-next.md", "- [ ] [[a]] {gate} Land.\n"), "TST-PL-1c");
        Assert.True(other.Merge!.Done);
        Assert.Empty(Plan(repo).Checked);
    }

    [Fact]
    public async Task A_step_done_is_not_started_again()
    {
        using var repo = Approved();
        await Start(repo, "one", Passing, "TST-PL-1b");

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "two", Passing, "TST-PL-1b"));

        Assert.Contains("done already", refused.Message);
    }

    [Theory]
    [InlineData("TST-PL-1a", "done already")]
    [InlineData("TST-PL-1d", "a gate")]
    [InlineData("TST-PL-1k", "not a step of TST-PL-1")]
    [InlineData("TST-PL-2a", "TST-PL-2 is not approved")]
    [InlineData("nonsense", "not a step of a plan")]
    public async Task A_start_for_steps_that_cannot_be_done_is_refused_and_leaves_no_task(string step, string says)
    {
        using var repo = Approved();

        var e = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "refused", Passing, step));

        Assert.Contains(says, e.Message);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "refused")));
        Assert.False(File.Exists(Path.Combine(repo.Root, "docs", "salon", "catalogue.json")));
        Assert.Empty(Plan(repo).Tasks);
    }

    [Fact]
    public async Task A_step_written_on_the_branch_that_the_plan_was_not_approved_with_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write(Document, Text);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System);
        repo.MoveBranch("tst/pl-1", repo.MakeCommit(repo.Rev("tst/pl-1"), new Dictionary<string, string?> { [Document] = Text.Replace("- [ ] [[d]]", "- [ ] [[e]] More.\n- [ ] [[d]]") }, "By hand"));

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "t", Passing, "TST-PL-1e"));

        Assert.Contains("not a step TST-PL-1 was approved with", refused.Message);
    }

    [Fact]
    public async Task A_task_of_a_plan_may_write_only_within_the_plans_territory()
    {
        using var repo = Approved(territory: ["tests/**"]);

        var result = await Start(repo, "t", Passing, "TST-PL-1b");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal(["src/ok.txt"], repo.Events("t").OfType<FilesPutBack>().First().Paths);
        Assert.Contains(repo.Events("t").OfType<StepFinished>(), f => !f.Succeeded
            && f.Result.StartsWith("The step changed nothing", StringComparison.Ordinal)
            && f.Result.Contains("salon put it back: src/ok.txt.", StringComparison.Ordinal));
        Assert.Equal(repo.Rev("tst/pl-1"), Plan(repo).Base);
    }

    [Fact]
    public async Task Two_tasks_of_a_plan_that_change_the_same_lines_are_both_merged()
    {
        using var repo = Approved();
        var waits = await Start(repo, Templates.Load("reviewed"), "slow", Failing, "TST-PL-1c");
        Assert.Equal(TaskOutcome.Escalated, waits.Outcome);
        await Start(repo, "quick", Passing, "TST-PL-1b");

        var again = await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, another way")))).RetryAsync("slow");

        Assert.Equal(TaskOutcome.Approved, again.Outcome);
        Assert.True(again.Merge!.Done);
        Assert.Single(repo.Events("slow").OfType<ConflictBegun>());
        Assert.Equal("pass, another way", repo.Show("tst/pl-1", "src/ok.txt").Split('\n')[0]);
        Assert.Contains("- [x] [[b]]", repo.Show("tst/pl-1", Document));
        Assert.Contains("- [x] [[c]]", repo.Show("tst/pl-1", Document));
    }

    [Fact]
    public async Task A_task_of_a_plan_is_brought_up_to_date_with_the_plans_branch()
    {
        using var repo = Approved();
        await Start(repo, "slow", new FakeAttempt(), "TST-PL-1c");
        await Start(repo, "quick", Passing, "TST-PL-1b");
        var tip = repo.Rev("tst/pl-1");

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).BringUpToDateAsync("slow");

        var brought = Assert.Single(repo.Events("slow").OfType<BroughtUpToDate>());
        Assert.Equal(("tst/pl-1", tip, tip), (brought.With, brought.Base, brought.Head));
        Assert.Equal(tip, repo.Rev(State(repo, "slow").TaskBranch!));
    }

    [Fact]
    public async Task A_merge_held_because_the_plans_branch_is_checked_out_is_made_when_asked_again()
    {
        using var repo = Approved();
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));

        var held = await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });

        Assert.False(held.Merge!.Done);
        Assert.Contains("checked out", held.Merge.Problem);
        Assert.Null(Assert.Single(Plan(repo).Tasks).Merged);
        Assert.Empty(Plan(repo).Checked);

        repo.CheckOutBranch(main);
        var merged = await driver.MergeAsync("t");

        Assert.True(merged.Merge!.Done);
        Assert.Contains("- [x] [[b]]", repo.Show("tst/pl-1", Document));
        Assert.Equal([repo.Rev("tst/pl-1")], Plan(repo).Checked);
    }

    [Fact]
    public async Task A_merge_cut_off_after_the_branch_moved_is_recorded_the_next_time_and_the_branch_is_not_moved_again()
    {
        using var repo = Approved();
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] });
        repo.CheckOutBranch(main);

        // As a merge leaves the branch when it is cut off before either log is written.
        var before = repo.Rev("tst/pl-1");
        var work = repo.Rev("tst/tk-1");
        repo.MoveBranch("tst/pl-1", work);
        Assert.True(repo.IsAncestor(before, work));

        var merged = await driver.MergeAsync("t");

        var tip = repo.Rev("tst/pl-1");
        Assert.Equal(tip, merged.Merge!.Commit);
        Assert.Equal([work], repo.Parents(tip));
        Assert.Equal(tip, Assert.Single(Plan(repo).Tasks).Merged);
    }

    [Fact]
    public async Task The_outcome_of_a_task_no_person_decided_says_its_review_passed()
    {
        using var repo = Approved();

        await Start(repo, "t", Passing, "TST-PL-1b");

        var outcome = repo.Show("tst/pl-1", "docs/salon/tasks/t/outcome.md");
        Assert.Contains("decision: accepted", outcome);
        Assert.Contains("by: review", outcome);
        Assert.Contains("as a task of TST-PL-1 for TST-PL-1b", outcome);
        Assert.Contains("steps: TST-PL-1b", repo.Show("tst/pl-1", "docs/salon/tasks/t/summary.md"));
    }

    [Fact]
    public async Task A_workflow_with_no_review_of_its_own_starts_no_task_of_a_plan()
    {
        using var repo = Approved();
        var unreviewed = new Workflow { Id = "bare", Steps = [new Step { Id = "note", Kind = StepKind.Author, Model = "strong" }, new Step { Id = "approve", Kind = StepKind.HumanGate }] };

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(unreviewed, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1b"] }));

        Assert.Contains(Validator.NoReviewInPlan, refused.Message);
        Assert.Empty(Plan(repo).Tasks);
    }

    [Fact]
    public async Task A_task_with_no_plan_still_ends_at_the_users_gate()
    {
        using var repo = Approved();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "plain" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal(repo.Head(), State(repo, "plain").BaseCommit);
        Assert.Null(State(repo, "plain").Plan);
        Assert.Null(Assert.IsType<TaskStarted>(repo.Events("plain")[0]).Steps);
    }
}
