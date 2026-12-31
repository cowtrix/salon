using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl.Simulated;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanSummaryTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Summary = "docs/salon/plan-runs/TST-PL-1/summary.md";
    private const string Main = SimulatedSourceControl.FirstBranch;

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private static readonly Dictionary<string, IReadOnlyList<FrictionItem>> NoFriction = [];

    private static FrictionItem Item(FrictionKind kind) => new() { Kind = kind, TaskId = "t", At = Noon, What = "something" };

    private static string FrictionOf(string summary) => summary[summary.IndexOf("## Friction", StringComparison.Ordinal)..];

    private static PlanEvent[] Dispatched(params PlanEvent[] events) => [.. events.Select((e, index) => e with { Seq = index + 1, At = Noon })];

    [Fact]
    public void A_summary_counts_each_tasks_friction_by_kind_and_says_which_is_unknown()
    {
        var events = Dispatched(
            new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] },
            new TaskDispatched { TaskId = "two", Address = "TST-TK-2", Steps = ["b"] },
            new TaskDispatched { TaskId = "three", Address = "TST-TK-3", Steps = ["c"] },
            new TaskDispatched { TaskId = "four", Address = "TST-TK-4", Steps = ["d"] },
            new TaskDropped { TaskId = "four", NeverBegan = true });
        var friction = new Dictionary<string, IReadOnlyList<FrictionItem>>
        {
            ["one"] = [Item(FrictionKind.Waited), Item(FrictionKind.Refused), Item(FrictionKind.Waited)],
            ["two"] = [],
        };

        var summary = PlanSummary.Write(One, events, null, null, new Dictionary<string, long>(), friction);

        Assert.Equal(
            "## Friction\n\n- Task four never began.\n\n"
            + "By task, as each task's log shows it:\n\n"
            + "- TST-TK-1: refused 1, waited 2.\n"
            + "- TST-TK-2: none.\n"
            + "- TST-TK-3: unknown: its log is not on this machine or could not be read.\n",
            FrictionOf(summary));
    }

    private static FrictionItem Said(string step, int attempt, string text) => Item(FrictionKind.Said) with { StepId = step, Attempt = attempt, Quote = text };

    [Fact]
    public void A_summary_quotes_what_each_tasks_agents_said_after_the_counts_in_the_order_of_the_tasks()
    {
        var events = Dispatched(
            new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] },
            new TaskDispatched { TaskId = "two", Address = "TST-TK-2", Steps = ["b"] },
            new TaskDispatched { TaskId = "three", Address = "TST-TK-3", Steps = ["c"] });
        var friction = new Dictionary<string, IReadOnlyList<FrictionItem>>
        {
            ["three"] = [Said("implement", 2, "Third.")],
            ["one"] = [Said("implement", 1, "First."), Item(FrictionKind.Refused), Said("review", 1, "Second.")],
            ["two"] = [Item(FrictionKind.Waited)],
        };

        var summary = PlanSummary.Write(One, events, null, null, new Dictionary<string, long>(), friction);

        Assert.Equal(
            "## Friction\n\nBy task, as each task's log shows it:\n\n"
            + "- TST-TK-1: refused 1, said 2.\n"
            + "- TST-TK-2: waited 1.\n"
            + "- TST-TK-3: said 1.\n"
            + "\nSaid by agents, in their own words:\n\n"
            + "- TST-TK-1 implement attempt 1:\n  > First.\n"
            + "- TST-TK-1 review attempt 1:\n  > Second.\n"
            + "- TST-TK-3 implement attempt 2:\n  > Third.\n",
            FrictionOf(summary));
    }

    [Fact]
    public void No_line_of_what_an_agent_said_leaves_its_quotation()
    {
        var events = Dispatched(new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] });
        var friction = new Dictionary<string, IReadOnlyList<FrictionItem>>
        {
            ["one"] = [Said("implement", 1, "It said \"no\".\r\n\r\n## Budget\n- TST-TK-9: none.\r```\x2028> deeper")],
        };

        var summary = PlanSummary.Write(One, events, null, null, new Dictionary<string, long>(), friction);

        Assert.EndsWith(
            "- TST-TK-1 implement attempt 1:\n  > It said \"no\".\n  >\n  > ## Budget\n  > - TST-TK-9: none.\n  > ```\n  > > deeper\n",
            summary);
    }

    [Theory]
    [InlineData(true, false, "## Friction\n\nNone the plan's log has.\n")]
    [InlineData(true, true, "## Friction\n\nBy task, as each task's log shows it:\n\n- TST-TK-1: stopped 1.\n")]
    [InlineData(false, false, "## Friction\n\nBy task, as each task's log shows it:\n\n- TST-TK-1: unknown: its log is not on this machine or could not be read.\n")]
    public void A_summary_says_there_is_none_only_where_neither_the_plan_nor_its_tasks_have_any(bool read, bool stopped, string said)
    {
        var events = Dispatched(new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] });
        var friction = new Dictionary<string, IReadOnlyList<FrictionItem>>();
        if (read)
        {
            friction["one"] = stopped ? [Item(FrictionKind.Stopped)] : [];
        }

        Assert.Equal(said, FrictionOf(PlanSummary.Write(One, events, null, null, new Dictionary<string, long>(), friction)));
    }

    [Theory]
    [InlineData(null, "- TST-TK-1: refused 1, review finding 1.")]
    [InlineData("not a line of a log\n", "- TST-TK-1: unknown: its log is not on this machine or could not be read.")]
    [InlineData("", "- TST-TK-1: unknown: its log is not on this machine or could not be read.")]
    public async Task A_declined_plans_summary_reads_its_tasks_logs_and_one_it_cannot_read_does_not_stop_it(string? log, string said)
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[d]] {gate} Land.\n");
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        var events = Path.Combine(repo.TasksDirectory, "t", "events.jsonl");
        if (log is null)
        {
            new EventStore(events).Append(new ToolCallRefused { StepId = "implement", Attempt = 1, Tool = "test", Reason = "no", Seq = 10_000, At = Noon });
        }
        else
        {
            File.WriteAllText(events, log);
        }

        var code = await TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).DeclineAsync("TST-PL-1", null, (_, _) => Task.FromResult(true), TestEngine.Counting(repo.Root, repo.Source));

        Assert.Equal(Program.Ok, code);
        Assert.EndsWith(said, FrictionOf(repo.Show("tst/pl-1", Summary)).TrimEnd());
    }

    private static SimulatedTestRepo Approved(string text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, FakeAttempt? attempt = null) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt ?? (id == "t" ? Passing : Writes($"src/{id}.txt", "more"))))).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static async Task Show(SimulatedTestRepo repo)
    {
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        Assert.Empty(scheduler.Next(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Log(repo).State().Landing);
    }

    [Fact]
    public async Task The_last_landing_carries_the_plans_summary_and_an_earlier_one_carries_none()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n");
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        await Show(repo);
        var said = new StringWriter();

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).Decide("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));

        Assert.DoesNotContain("last gate", said.ToString());
        Assert.False(repo.BranchHas(Main, Summary));

        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "u", "TST-PL-1c")).Outcome);
        await Show(repo);
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).Decide("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));

        Assert.Contains($"That was its last gate. Its summary: {Summary}", said.ToString());
        Assert.Equal(["b", "d"], Log(repo).State().Landed.Select(landed => landed.Gate));
        Assert.Equal([false, true], Log(repo).State().Landed.Select(landed => Source(repo).FileExistsAt(landed.Commit, Summary)));
        var summary = repo.Show(Main, Summary);
        Assert.Contains("plan: TST-PL-1\noutcome: finished\n", summary);
        Assert.Contains($"Finished: its last gate, d, landed in {Main}.", summary);
        var each = TestEngine.Counting(repo.Root, repo.Source).EachTask(Log(repo).State());
        Assert.Contains($"- **a** One.\n  Size: unmarked. TST-TK-1 ({each["t"]:N0} weighted tokens): merged.", summary);
        Assert.Contains($"- **c** Three.\n  Size: unmarked. TST-TK-2 ({each["u"]:N0} weighted tokens): merged.", summary);
        Assert.Contains($"{each["t"] + each["u"]:N0} by its tasks", summary);
        Assert.Equal(2, summary.Split("\n  Landed 2").Length - 1);
        Assert.Contains("gate b: approved by test.", summary);
        Assert.Contains("gate d: landed.", summary);
        // The branch for a plan with nothing passed up.
        Assert.Contains("Nothing went above", summary);
        Assert.Contains("of 100,000 weighted tokens used", summary);
        Assert.Contains("- Approved with 100,000 weighted tokens by test.", summary);
        Assert.Equal(
            "## Friction\n\nBy task, as each task's log shows it:\n\n- TST-TK-1: review finding 1.\n- TST-TK-2: review finding 1.",
            FrictionOf(summary).TrimEnd());
        Assert.Contains("- [x] [[d]] {gate} Land.", repo.Show(Main, PlanFiles.Finished(Document)));
        Assert.True(File.Exists(Path.Combine(repo.Root, Summary)));

        var tip = Source(repo).ResolveBranch("tst/pl-1");
        Assert.Equal(Program.Ok, await TestEngine.PlanCheck(repo.Root, said, repo.Source).DeclineAsync("TST-PL-1", null, (_, _) => Task.FromResult(true), TestEngine.Counting(repo.Root, repo.Source)));
        Assert.Equal(tip, Source(repo).ResolveBranch("tst/pl-1"));
        Assert.Contains("outcome: finished", repo.Show("tst/pl-1", Summary));
        Assert.DoesNotContain("Its summary is", said.ToString());
    }

    [Fact]
    public async Task A_declined_plans_summary_is_committed_on_its_branch_once_and_its_tag_stays_where_the_branch_stood()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n");
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        Assert.Equal(TaskOutcome.Escalated, (await driver.StartAsync(Direct, new TaskOptions { TaskId = "f", Steps = ["TST-PL-1c"] })).Outcome);
        var stood = Source(repo).ResolveBranch("tst/pl-1");
        var said = new StringWriter();

        var code = await TestEngine.PlanCheck(repo.Root, said, repo.Source).DeclineAsync("TST-PL-1", "not wanted", async (task, reason) => (await driver.GiveUpAsync(task, reason)).Declined, TestEngine.Counting(repo.Root, repo.Source));

        Assert.Equal(Program.Ok, code);
        Assert.Contains($"Its summary is committed on tst/pl-1: {Summary}", said.ToString());
        var tip = Source(repo).ResolveBranch("tst/pl-1");
        Assert.NotEqual(stood, tip);
        Assert.Equal(stood, Log(repo).State().Declined!.Commit);
        Assert.False(repo.BranchHas(Main, Summary));
        var summary = repo.Show("tst/pl-1", Summary);
        Assert.False(File.Exists(Path.Combine(repo.Root, Summary)));
        Assert.Contains("outcome: declined\n", summary);
        Assert.Contains("Declined by test: not wanted. Its branch as it stood is tagged salon/declined/tst/pl-1.", summary);
        Assert.Matches(@"- \*\*a\*\* One\.\n  Size: unmarked\. TST-TK-1 \([\d,]+ weighted tokens\): merged\.", summary);
        Assert.Matches(@"- \*\*c\*\* Three\.\n  Size: unmarked\. TST-TK-2 \([\d,]+ weighted tokens\): ended unmerged\.", summary);
        Assert.Contains("- **d** Land.\n  Not landed.", summary);
        Assert.Contains("- Task TST-TK-2 ended unmerged.", summary);

        Assert.Equal(Program.Ok, await TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).DeclineAsync("TST-PL-1", null, (_, _) => Task.FromResult(true), TestEngine.Counting(repo.Root, repo.Source)));
        Assert.Equal(tip, Source(repo).ResolveBranch("tst/pl-1"));
        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains($"Its summary: git show tst/pl-1:{Summary}", shown.ToString());
    }

    [Fact]
    public async Task No_summary_is_written_while_a_task_of_a_declined_plan_could_not_be_ended()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[d]] {gate} Land.\n");
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["a"] });
        Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "running"));
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "running", "events.jsonl"), "");
        var stood = Source(repo).ResolveBranch("tst/pl-1");

        Assert.Equal(Program.SetupFailed, await TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).DeclineAsync("TST-PL-1", null, (_, _) => Task.FromResult(false), TestEngine.Counting(repo.Root, repo.Source)));

        Assert.Equal(stood, Source(repo).ResolveBranch("tst/pl-1"));
        Assert.False(File.Exists(Path.Combine(repo.Root, Summary)));
        Assert.Equal((null, false), PlanSummaries.Declined(Source(repo), new Address("TST", "PL", 2), null, TimeProvider.System, repo.Source));
    }

    [Fact]
    public void A_summary_gives_each_steps_size_beside_what_each_of_its_tasks_used()
    {
        var document = Plans.Read(One,
            "# A plan\n\n## Steps\n\n- [x] [[a]] {small} A.\n- [x] [[b]] {large} B.\n- [ ] [[c]] C.\n"
            + "- [ ] [[d]] {large} D.\n  - [x] [[d.1]] Half.\n  - [ ] [[d.2]] Rest.\n"
            + "- [ ] [[e]] {human} E.\n- [ ] [[f]] {plan} F.\n- [ ] [[g]] {dropped} G.\n- [ ] [[h]] {gate} Land.\n");
        Assert.Empty(document.Problems);
        PlanEvent[] events =
        [
            new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] },
            new TaskDispatched { TaskId = "two", Address = "TST-TK-2", Steps = ["b"] },
            new TaskDropped { TaskId = "two" },
            new TaskDispatched { TaskId = "three", Address = "TST-TK-3", Steps = ["b"] },
            new TaskMerged { TaskId = "three", Commit = "m3" },
            new TaskDispatched { TaskId = "four", Address = "TST-TK-4", Steps = ["d"] },
            new TaskMerged { TaskId = "four", Commit = "m4" },
            new TaskDispatched { TaskId = "five", Address = "TST-TK-5", Steps = ["d.2"] },
            new TaskDispatched { TaskId = "six", Address = "TST-TK-6", Steps = ["f"] },
        ];
        events = [.. events.Select((e, index) => e with { Seq = index + 1, At = Noon })];
        var used = new Dictionary<string, long> { ["one"] = 1200, ["three"] = 30_000, ["four"] = 500, ["five"] = 0, ["six"] = 9 };

        var summary = PlanSummary.Write(One, events, document, new PlanSpent(31_709, 0, 100_000), used, NoFriction);

        Assert.Contains(
            "## Steps\n\n"
            + "- **a** A.\n  Size: small. TST-TK-1 (1,200 weighted tokens): not ended.\n"
            + "- **b** B.\n  Size: large. TST-TK-2 (weighted tokens unknown): ended unmerged. TST-TK-3 (30,000 weighted tokens): merged.\n"
            + "- **c** C.\n  Size: unmarked. Not done.\n"
            + "- **d** D.\n  Size: large. TST-TK-4 (500 weighted tokens): merged. TST-TK-5 (0 weighted tokens): not ended.\n"
            + "- **d.1** Half.\n  Done, and by no task of the plan.\n"
            + "- **d.2** Rest.\n  TST-TK-5: not ended.\n"
            + "- **e** E.\n  Not done.\n"
            + "- **f** F.\n  TST-TK-6: not ended.\n"
            + "- **g** G.\n  Dropped.\n"
            + "- **h** Land.\n  Not landed.\n\n",
            summary);
    }

    [Fact]
    public void A_summary_with_no_document_takes_the_sizes_the_steps_were_approved_with()
    {
        PlanEvent[] events =
        [
            new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = Document, Base = "base", Into = "main", Steps = [new() { Letter = "a", Text = "A.", Small = true }], Budget = 1000, Territory = ["src/**"], Seq = 1, At = Noon },
        ];

        var summary = PlanSummary.Write(One, events, null, new PlanSpent(0, 0, 1000), new Dictionary<string, long>(), NoFriction);

        Assert.Contains("- **a** A.\n  Size: small. Not done.\n", summary);
    }

    [Theory]
    [InlineData(null, "was declined")]
    [InlineData(StrandReason.Declined, "was declined")]
    [InlineData(StrandReason.LandedWithoutLetter, "landed without the step they wait on")]
    [InlineData(StrandReason.DraftEnded, "was drafted by a task that ended without landing it")]
    public void A_stranded_step_is_worded_in_the_summary_and_the_cited_log_by_the_reason_recorded(StrandReason? reason, string because)
    {
        PlanEvent[] events =
        [
            new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = Document, Base = "base", Into = "main", Steps = [new() { Letter = "a", Text = "A." }], Budget = 1000, Territory = ["src/**"] },
            new StepsStranded { Steps = ["a"], After = "TST-PL-2", Reason = reason },
        ];

        var summary = PlanSummary.Write(One, events, null, new PlanSpent(0, 0, 1000), new Dictionary<string, long>(), NoFriction);

        Assert.Contains($"- Step a could no longer be met: TST-PL-2 {because}.", summary);
        Assert.Contains($"steps a can no longer be met: TST-PL-2 {because}", CitedLogs.Of(events, null));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_cited_log_names_the_checks_kept_from_before_a_restart_only_where_some_were(bool restarted)
    {
        string[]? kept = restarted ? ["build", "lint"] : null;
        PlanEvent[] events =
        [
            new BranchChecked { Commit = "m1", Passed = ["build", "lint", "test"], Kept = kept },
            new LandingChecked { Gate = "b", Commit = "m2", Passed = ["build", "lint", "test"], Kept = kept },
        ];

        var said = CitedLogs.Of(events, null);

        Assert.Equal(restarted ? 2 : 0, said.Split("kept from before the restart, not run again: build, lint").Length - 1);
        Assert.Equal(restarted, said.Contains("kept from before", StringComparison.Ordinal));
    }

    [Fact]
    public void A_summary_and_the_cited_log_name_a_skipped_check_as_skipped_and_say_where_no_check_ran()
    {
        var events = Dispatched(
            new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = Document, Base = "base", Into = "main", Steps = [new() { Letter = "a", Text = "A." }], Budget = 1000, Territory = ["src/**"] },
            new BranchChecked { Commit = "m1", TaskId = "one", Skipped = ["build", "test"] },
            new LandingChecked { Gate = "b", Commit = "m2", Passed = ["build"], Skipped = ["test"] });

        var summary = PlanSummary.Write(One, events, null, new PlanSpent(0, 0, 1000), new Dictionary<string, long>(), NoFriction);
        var said = CitedLogs.Of(events, null);

        Assert.Contains("## Carried or skipped after a task's merge", summary);
        Assert.Contains("No check was run there. Skipped: 'build' (nothing it reads changed); 'test' (nothing it reads changed).", summary);
        Assert.Contains("Skipped, not run there: 'test' (nothing it reads changed).", summary);
        Assert.Contains("no check was run; skipped, not run there: 'build' (nothing it reads changed)", said);
        // The landing ran one check and skipped the other, so it neither passed both nor ran none.
        Assert.Contains("passed: build; skipped, not run there: 'test' (nothing it reads changed)", said);
        Assert.DoesNotContain("none failed", said);
    }

    [Theory]
    [InlineData(true, false, "carried, not run there: 'build'")]
    [InlineData(false, true, "skipped, not run there: 'test'")]
    public void The_cited_log_of_a_landing_that_left_an_advisory_check_out_says_no_check_ran_and_names_it_apart(bool carried, bool skipped, string named)
    {
        var events = Dispatched(
            new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = Document, Base = "base", Into = "main", Steps = [new() { Letter = "a", Text = "A." }], Budget = 1000, Territory = ["src/**"] },
            new LandingChecked
            {
                Gate = "b",
                Commit = "m2",
                Carried = carried ? [new CarriedCheck("build", "m1", 1)] : [],
                Skipped = skipped ? ["test"] : null,
                LeftOut = ["lint"],
            });

        var said = CitedLogs.Of(events, null);

        Assert.Contains($"commit m2: no check was run; {named}", said);
        Assert.Contains("; advisory, not run there: 'lint'", said);
        Assert.DoesNotContain("none failed", said);
    }

    [Fact]
    public void A_summary_says_what_was_decided_what_went_up_and_what_got_in_the_way()
    {
        ApprovedStep Step(string letter, bool gate = false, bool ticked = false) => new() { Letter = letter, Text = $"Step {letter}.", Gate = gate, Ticked = ticked };
        var at = Noon;
        PlanEvent[] events =
        [
            new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = Document, Base = "base", Into = "main", Steps = [Step("z", ticked: true), Step("a"), Step("b", gate: true)], Budget = 1000, Territory = ["src/**"], By = "ann" },
            new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] },
            new TaskDropped { TaskId = "one", Reason = "It ended Escalated." },
            new EscalationPassed { Key = "task:one:1", About = "TST-TK-1", Text = "Task TST-TK-1 waits escalated.", From = Escalations.Owner, Line = "It needs a \"key\"." },
            new EscalationPassed { Key = "task:one:1", About = "TST-TK-1", Text = "Task TST-TK-1 waits escalated.", From = Escalations.Desk, How = Escalations.Unanswered },
            new TaskDispatched { TaskId = "two", Address = "TST-TK-2", Steps = ["a"] },
            new TaskMerged { TaskId = "two", Commit = "m1" },
            new BranchChecked { Commit = "m1", TaskId = "two", Failed = "test", Output = "red" },
            new TaskDispatched { TaskId = "fix", Address = "TST-TK-3", Steps = [] },
            new TaskMerged { TaskId = "fix", Commit = "m2" },
            new BranchConflicted { Tip = "m2", From = "x", Paths = ["src/a.cs"] },
            new LandingChecked { Gate = "b", Commit = "m2", Failed = "build" },
            new LandingChecked { Gate = "b", Commit = "m3" },
            new LandingRevised { Gate = "b", Commit = "m3", Note = "Name it\nbetter", By = "ann" },
            new LandingRejected { Gate = "b", Commit = "m3", Tag = "salon/rejected/tst/pl-1", To = "base", Reason = "No", By = "ann" },
            new ChangeProposed { Change = 1, Lines = "", Why = "Try again.", Budget = 500, Difference = ["The same steps again.", "Budget: 500 weighted tokens more, 1500 in all."] },
            new ChangeRejected { Change = 1, Reason = "Not yet", By = "ann" },
            new ChangeProposed { Change = 2, Lines = "", Why = "Again.", Budget = 500 },
            new ChangeApproved { Change = 2, Steps = [Step("z", ticked: true), Step("a"), Step("b", gate: true)], Budget = 500, Commit = "c2", By = "ann" },
            new ChangeProposed { Change = 3, Lines = "", Why = "Once more.", Budget = 0 },
            new ChangeWithdrawn { Change = 3, Why = "Done elsewhere" },
            new PlanBudgetRaised { Tokens = 250, Desk = true },
            new StepsStranded { Steps = ["a"], After = "TST-PL-2" },
            new PlanDeclined { By = "ann", Reason = "Enough", Commit = "c2", Tag = "salon/declined/tst/pl-1" },
        ];
        events = [.. events.Select((e, index) => e with { Seq = index + 1, At = at.AddMinutes(index) })];

        var used = new Dictionary<string, long> { ["one"] = 200, ["two"] = 400, ["fix"] = 100 };

        var summary = PlanSummary.Write(One, events, null, new PlanSpent(700, 50, 1750), used, NoFriction);

        Assert.Equal(summary, PlanSummary.Write(One, events, null, new PlanSpent(700, 50, 1750), used, NoFriction));
        Assert.Contains("outcome: declined\napproved: 2026-11-30T12:00:00Z\nended: 2026-11-30T12:23:00Z\nbranch: tst/pl-1\ninto: main\nbase: base\ntokens: 750\nbudget: 1750\n", summary);
        // Below, each line is a branch of the writer. Beside the supplied values, the words kept are those that tell one branch from another.
        Assert.Contains("- **z** Step z.\n  Size: unmarked. Done before", summary);
        Assert.Contains("TST-TK-1 (200 weighted tokens): ended unmerged. It ended Escalated. TST-TK-2 (400 weighted tokens): merged, and discarded", summary);
        Assert.Contains("## Mends\n\n- TST-TK-3: merged, and discarded", summary);
        Assert.Contains("- 2026-11-30T12:13:00Z gate b: sent back by ann: Name it better", summary);
        Assert.Contains("gate b: reverted by ann: No.", summary);
        Assert.Contains("salon/rejected/tst/pl-1", summary);
        Assert.Contains("change 1 proposed: Try again.\n  - The same steps again.\n  - Budget: 500 weighted tokens more, 1500 in all.", summary);
        Assert.Contains("change 1: declined by ann: Not yet.", summary);
        Assert.Contains("change 2: approved by ann.", summary);
        Assert.Contains("change 3: taken back by the plan's owner: Done elsewhere.", summary);
        Assert.Contains("- Change 3 was taken back by the plan's owner.", summary);
        Assert.Contains("- Task TST-TK-1 waits escalated.\n  It went as far as the user.\n  The plan's owner passed it up, saying: \"It needs a 'key'.\"\n  The Desk ended its turn", summary);
        Assert.Contains("750 of 1,750 weighted tokens used: 700 by its tasks, 50 by its owner's turns.\n- Approved with 1,000 weighted tokens by ann.\n- 500 weighted tokens added with change 2.\n- 250 weighted tokens added by the Desk.", summary);
        Assert.Contains("- Task TST-TK-1 ended unmerged.", summary);
        Assert.Contains("- The check 'test' failed on the plan's branch after the merge of TST-TK-2.", summary);
        Assert.Contains("- main conflicted with the plan's branch in src/a.cs.", summary);
        Assert.Contains("- The check 'build' failed for the landing at gate b.", summary);
        Assert.Contains("- The landing at gate b was sent back.", summary);
        Assert.Contains("- The landing at gate b was reverted.", summary);
        Assert.Contains("- Change 1 was declined.", summary);
        Assert.Contains("- Step a could no longer be met: TST-PL-2 was declined.", summary);
        Assert.Contains("- The budget was added to by the Desk.", summary);
    }
}
