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
        var scheduler = new PlanScheduler(repo.Root, repo.Source) { Commands = new SimulatedChecks() };
        Assert.Empty(scheduler.Next(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Log(repo).State().Landing);
    }

    [Fact]
    public async Task The_last_landing_carries_the_plans_summary_and_an_earlier_one_carries_none()
    {
        using var repo = Approved("# A plan\n\n- [ ] **a** One.\n- [ ] **b** (after a; gate) Land.\n- [ ] **c** Three.\n- [ ] **d** (gate) Land.\n");
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        await Show(repo);
        var said = new StringWriter();

        Assert.Equal(Program.Ok, PlanCheck.Decide(repo.Root, "TST-PL-1", said, repo.Source));

        Assert.DoesNotContain("last gate", said.ToString());
        Assert.False(repo.BranchHas(Main, Summary));

        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "u", "TST-PL-1c")).Outcome);
        await Show(repo);
        Assert.Equal(Program.Ok, PlanCheck.Decide(repo.Root, "TST-PL-1", said, repo.Source));

        Assert.Contains($"That was its last gate. Its summary: {Summary}", said.ToString());
        Assert.Equal(Source(repo).ResolveBranch(Main), Source(repo).ResolveBranch("tst/pl-1"));
        Assert.Equal(["b", "d"], Log(repo).State().Landed.Select(landed => landed.Gate));
        var summary = repo.Show(Main, Summary);
        Assert.Contains("plan: TST-PL-1\noutcome: finished\n", summary);
        Assert.Contains($"Finished: its last gate, d, landed in {Main}.", summary);
        Assert.Contains("- **a** One.\n  TST-TK-1: merged.", summary);
        Assert.Contains("- **c** Three.\n  TST-TK-2: merged.", summary);
        Assert.Equal(2, summary.Split("\n  Landed 2").Length - 1);
        Assert.Contains("gate b: approved by test.", summary);
        Assert.Contains("gate d: landed.", summary);
        Assert.Contains("Nothing went above the plan's owner.", summary);
        Assert.Contains("of 100,000 tokens used", summary);
        Assert.Contains("- Approved with 100,000 by test.", summary);
        Assert.Contains("## Friction\n\nNone the plan's log has.", summary);
        Assert.Contains("- [x] **d** (gate) Land.", repo.Show(Main, Document));
        Assert.True(File.Exists(Path.Combine(repo.Root, Summary)));

        var tip = Source(repo).ResolveBranch("tst/pl-1");
        Assert.Equal(Program.Ok, await PlanCheck.DeclineAsync(repo.Root, "TST-PL-1", null, said, (_, _) => Task.FromResult(true), repo.Source));
        Assert.Equal(tip, Source(repo).ResolveBranch("tst/pl-1"));
        Assert.Contains("outcome: finished", repo.Show("tst/pl-1", Summary));
        Assert.DoesNotContain("Its summary is", said.ToString());
    }

    [Fact]
    public async Task A_declined_plans_summary_is_committed_on_its_branch_once_and_its_tag_stays_where_the_branch_stood()
    {
        using var repo = Approved("# A plan\n\n- [ ] **a** One.\n- [ ] **c** Three.\n- [ ] **d** (gate) Land.\n");
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        Assert.Equal(TaskOutcome.Escalated, (await driver.StartAsync(Direct, new TaskOptions { TaskId = "f", Steps = ["TST-PL-1c"] })).Outcome);
        var stood = Source(repo).ResolveBranch("tst/pl-1");
        var said = new StringWriter();

        var code = await PlanCheck.DeclineAsync(repo.Root, "TST-PL-1", "not wanted", said, async (task, reason) => (await driver.GiveUpAsync(task, reason)).Declined, repo.Source);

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
        Assert.Contains("- **a** One.\n  TST-TK-1: merged.", summary);
        Assert.Contains("- **c** Three.\n  TST-TK-2: ended unmerged.", summary);
        Assert.Contains("- **d** Land.\n  Not landed.", summary);
        Assert.Contains("- Task TST-TK-2 ended unmerged.", summary);

        Assert.Equal(Program.Ok, await PlanCheck.DeclineAsync(repo.Root, "TST-PL-1", null, new StringWriter(), (_, _) => Task.FromResult(true), repo.Source));
        Assert.Equal(tip, Source(repo).ResolveBranch("tst/pl-1"));
        var shown = new StringWriter();
        PlanCheck.Show(repo.Root, "TST-PL-1", shown, repo.Source);
        Assert.Contains($"Its summary: git show tst/pl-1:{Summary}", shown.ToString());
    }

    [Fact]
    public async Task No_summary_is_written_while_a_task_of_a_declined_plan_could_not_be_ended()
    {
        using var repo = Approved("# A plan\n\n- [ ] **a** One.\n- [ ] **d** (gate) Land.\n");
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["a"] });
        Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "running"));
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "running", "events.jsonl"), "");
        var stood = Source(repo).ResolveBranch("tst/pl-1");

        Assert.Equal(Program.SetupFailed, await PlanCheck.DeclineAsync(repo.Root, "TST-PL-1", null, new StringWriter(), (_, _) => Task.FromResult(false), repo.Source));

        Assert.Equal(stood, Source(repo).ResolveBranch("tst/pl-1"));
        Assert.False(File.Exists(Path.Combine(repo.Root, Summary)));
        Assert.Equal((null, false), PlanSummaries.Declined(Source(repo), new Address("TST", "PL", 2), null, TimeProvider.System));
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
            new ChangeProposed { Change = 1, Lines = "", Why = "Try again.", Budget = 500, Difference = ["The same steps again.", "Budget: 500 tokens more, 1500 in all."] },
            new ChangeRejected { Change = 1, Reason = "Not yet", By = "ann" },
            new ChangeProposed { Change = 2, Lines = "", Why = "Again.", Budget = 500 },
            new ChangeApproved { Change = 2, Steps = [Step("z", ticked: true), Step("a"), Step("b", gate: true)], Budget = 500, Commit = "c2", By = "ann" },
            new PlanBudgetRaised { Tokens = 250, Desk = true },
            new StepsStranded { Steps = ["a"], After = "TST-PL-2" },
            new PlanDeclined { By = "ann", Reason = "Enough", Commit = "c2", Tag = "salon/declined/tst/pl-1" },
        ];
        events = [.. events.Select((e, index) => e with { Seq = index + 1, At = at.AddMinutes(index) })];

        var summary = PlanSummary.Write(One, events, null, new PlanSpent(700, 50, 1750));

        Assert.Equal(summary, PlanSummary.Write(One, events, null, new PlanSpent(700, 50, 1750)));
        Assert.Contains("outcome: declined\napproved: 2026-11-30T12:00:00Z\nended: 2026-11-30T12:21:00Z\nbranch: tst/pl-1\ninto: main\nbase: base\ntokens: 750\nbudget: 1750\n", summary);
        Assert.Contains("- **z** Step z.\n  Done before the plan was approved.", summary);
        Assert.Contains("- **a** Step a.\n  TST-TK-1: ended unmerged. It ended Escalated. TST-TK-2: merged, and discarded with a rejected landing.", summary);
        Assert.Contains("## Mends\n\n- TST-TK-3: merged, and discarded with a rejected landing.", summary);
        Assert.Contains("- 2026-11-30T12:13:00Z gate b: sent back by ann: Name it better", summary);
        Assert.Contains("gate b: rejected by ann: No. The plan's branch as it stood is tagged salon/rejected/tst/pl-1.", summary);
        Assert.Contains("change 1 proposed: Try again.\n  - The same steps again.\n  - Budget: 500 tokens more, 1500 in all.", summary);
        Assert.Contains("change 1: rejected by ann: Not yet.", summary);
        Assert.Contains("change 2: approved by ann.", summary);
        Assert.Contains("- Task TST-TK-1 waits escalated.\n  It went as far as the user.\n  The plan's owner passed it up, saying: \"It needs a 'key'.\"\n  The Desk ended its turn", summary);
        Assert.Contains("750 of 1,750 tokens used: 700 by its tasks, 50 by its owner's turns.\n- Approved with 1,000 by ann.\n- 500 added with change 2.\n- 250 added by the Desk.", summary);
        Assert.Contains("- Task TST-TK-1 ended unmerged.", summary);
        Assert.Contains("- The check 'test' failed on the plan's branch after the merge of TST-TK-2.", summary);
        Assert.Contains("- main conflicted with the plan's branch in src/a.cs.", summary);
        Assert.Contains("- The check 'build' failed for the landing at gate b.", summary);
        Assert.Contains("- The landing at gate b was sent back.", summary);
        Assert.Contains("- The landing at gate b was rejected.", summary);
        Assert.Contains("- Change 1 was rejected.", summary);
        Assert.Contains("- Step a could no longer be met: TST-PL-2 was declined.", summary);
        Assert.Contains("- The budget was added to by the Desk.", summary);
    }
}
