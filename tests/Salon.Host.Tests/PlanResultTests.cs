using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The parts of a plan's answer the page lays out, which it never reads out of the message.</summary>
public class PlanResultTests
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";

    private sealed class NotEnding : IPlanTaskEnding
    {
        public Task<bool> EndTaskAsync(string repository, string taskId, string reason) => Task.FromResult(false);
    }

    private static SimulatedTestRepo Committed(string text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        return repo;
    }

    private static async Task<SimulatedTestRepo> Shown(string text = Text)
    {
        var repo = Committed(text);
        TestPlanCalls.ApprovedBeforeFollowUps(repo, One, 100_000);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var scheduler = TestEngine.Of<PlanSchedulerFactory>(repo.Source)
            .For(repo.Root, resources: null, dataFolder: null, root => TestEngine.Counting(root, repo.Source));        Assert.Empty(scheduler.Next(new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)).Select(s => s.Step));
        Assert.Null(await scheduler.CheckAsync(One));
        return repo;
    }

    private static PlanMoves Moves(SimulatedTestRepo repo) =>
        new(new FixedRepositories(new ListedRepository("repo", repo.Root)), new NotEnding(), repo.Source, TestEngine.Of<PlanBranchesFactory>(repo.Source),
            TestEngine.Of<SpendingLimitFactory>(repo.Source), TestEngine.Of<PlanApprovals>(repo.Source), TestEngine.Of<PlanMarksDone>(repo.Source),
            TestEngine.Of<FollowUpMarks>(repo.Source),
            TestEngine.Of<PlanLandings>(repo.Source), TestEngine.Of<PlanChanges>(repo.Source), TestEngine.Of<PlanBudgets>(repo.Source),
            TestEngine.Of<PlanDeclines>(repo.Source), dataFolder: null, resources: null, changed: null);

    private static string Fact(PlanResult result, string name) => Assert.Single(result.Facts, f => f.Name == name).Value;

    [Fact]
    public async Task An_approval_answers_with_a_verdict_alone_and_keeps_its_parts_in_its_message_and_a_refusal_gives_why()
    {
        using var repo = Committed("Territory: src/**, tests/**\n\n" + Text);

        var outcome = await Moves(repo).ApprovePlanAsync("repo", One, 50_000);
        var approved = outcome.Plan!;

        Assert.Equal(("Approved", PlanStanding.Done), (approved.Verdict, approved.Standing));
        Assert.Empty(approved.Facts);
        Assert.Empty(approved.Warnings);
        Assert.Contains("4 steps, 50000 weighted tokens, on branch tst/pl-1.", outcome.Message);
        Assert.Contains("src/**, tests/**", outcome.Message);

        var again = await Moves(repo).ApprovePlanAsync("repo", One, 50_000);
        Assert.Equal(PlanStanding.Failed, again.Plan!.Standing);
        Assert.Equal([again.Message], again.Plan.Warnings);
    }

    [Fact]
    public async Task A_landing_says_landed()
    {
        using var repo = await Shown();

        var result = (await Moves(repo).ApproveLandingAsync("repo", One)).Plan!;

        Assert.Equal(("Landed", PlanStanding.Done), (result.Verdict, result.Standing));
        Assert.Equal("b", Fact(result, "Gate"));
    }

    [Fact]
    public async Task A_landing_that_waits_for_its_merge_is_pending_and_not_landed()
    {
        using var repo = await Shown();
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");

        var result = (await Moves(repo).ApproveLandingAsync("repo", One)).Plan!;

        Assert.Equal(("Approved, merge pending", PlanStanding.Pending), (result.Verdict, result.Standing));
        Assert.NotEmpty(result.Warnings);
    }

    [Fact]
    public async Task A_landing_the_checkout_would_not_take_warns_how_to_recover()
    {
        using var repo = await Shown();
        repo.Write("src/ok.txt", "mine\n");

        var result = (await Moves(repo).ApproveLandingAsync("repo", One)).Plan!;

        Assert.Equal(("Approved, not merged", PlanStanding.Failed), (result.Verdict, result.Standing));
        Assert.Contains("Approve again once that is mended.", result.Warnings);
    }

    private const string OneGate = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    /// <summary>The move was made, and its answer warns why the finished plan was not moved to done/.</summary>
    private static void WarnsNotMoved(CommandOutcome outcome)
    {
        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal(PlanStanding.Done, outcome.Plan!.Standing);
        Assert.StartsWith("TST-PL-1 is finished, and was not moved to plans/done: main is not checked out.", Assert.Single(outcome.Plan.Warnings));
    }

    [Fact]
    public async Task A_last_landing_that_cannot_move_the_plan_warns_why()
    {
        using var repo = await Shown(OneGate);
        repo.StartBranch("other");

        WarnsNotMoved(await Moves(repo).ApproveLandingAsync("repo", One));

        Assert.Equal("b", Assert.Single(new PlanLog(repo.Root, One).State().Landed).Gate);
    }

    [Fact]
    public async Task A_step_marked_done_that_cannot_move_the_plan_warns_why()
    {
        using var repo = await Shown(OneGate + "- [ ] [[c]] {after b; human} Look.\n");
        await Moves(repo).ApproveLandingAsync("repo", One);
        repo.StartBranch("other");

        WarnsNotMoved(await Moves(repo).MarkStepDoneAsync("repo", One, "c", ""));

        Assert.Equal("c", Assert.Single(new PlanLog(repo.Root, One).State().Marked).Letter);
    }

    [Fact]
    public async Task A_step_failed_from_the_page_is_recorded_with_its_note_and_a_refusal_is_answered()
    {
        using var repo = await Shown(OneGate + "- [ ] [[c]] {after b; human} Look.\n");

        var early = await Moves(repo).FailStepAsync("repo", One, "c", "It opens blank.");
        await Moves(repo).ApproveLandingAsync("repo", One);
        var failed = await Moves(repo).FailStepAsync("repo", One, "c", "It opens blank.");

        Assert.False(early.Done, early.Message);
        Assert.True(failed.Done, failed.Message);
        var failure = Assert.Single(new PlanLog(repo.Root, One).State().Failures);
        Assert.Equal(("c", "It opens blank.", PlanMarksDone.ByPage), (failure.Letter, failure.Note, failure.How));
    }

    [Fact]
    public async Task A_step_dropped_from_the_page_is_recorded_with_its_note_and_a_drop_that_cannot_move_the_plan_warns_why()
    {
        using var repo = await Shown(OneGate + "- [ ] [[c]] {after b; human} Look.\n");

        var early = await Moves(repo).DropStepAsync("repo", One, "c", "Not wanted.");
        await Moves(repo).ApproveLandingAsync("repo", One);
        await Moves(repo).FailStepAsync("repo", One, "c", "It opens blank.");
        repo.StartBranch("other");
        var dropped = await Moves(repo).DropStepAsync("repo", One, "c", "Not wanted.");

        Assert.False(early.Done, early.Message);
        WarnsNotMoved(dropped);
        Assert.Equal("Dropped", dropped.Plan!.Verdict);
        var recorded = Assert.Single(new PlanLog(repo.Root, One).Read().OfType<StepDropped>());
        Assert.Equal(("c", "Not wanted.", PlanMarksDone.ByPage), (recorded.Step, recorded.Note, recorded.How));
        Assert.True(Plans.Read(One, repo.Show("main", Document)).Find("c") is { Dropped: true }, repo.Show("main", Document));
    }

    [Fact]
    public async Task An_approved_change_that_cannot_move_the_plan_warns_why()
    {
        using var repo = await Shown();
        await Moves(repo).ApproveLandingAsync("repo", One);
        PlanChanges.Propose(PlanLandings.Open(repo.Root, repo.Source), One, "- [ ] [[c]] {dropped} Three.\n- [ ] [[d]] {after c; dropped; gate} Land.\n", null, 0, "Not wanted.", TimeProvider.System);
        repo.StartBranch("other");

        WarnsNotMoved(await Moves(repo).ApproveChangeAsync("repo", One, 1));

        Assert.Null(new PlanLog(repo.Root, One).State().Change);
        // The document is brought to the repository's branch though that branch is not checked out.
        Assert.True(Plans.Read(One, repo.Show("main", Document)).Find("d") is { Dropped: true }, repo.Show("main", Document));
    }

    private sealed class Ending : IPlanTaskEnding
    {
        public List<string> Ended { get; } = [];

        public Task<bool> EndTaskAsync(string repository, string taskId, string reason)
        {
            Ended.Add(taskId);
            return Task.FromResult(true);
        }
    }

    [Fact]
    public async Task Declining_a_plan_not_approved_says_where_its_document_went_and_ends_its_tasks()
    {
        using var repo = Committed(Text);
        Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "writing"));
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "writing", "workflow.json"), "{}");
        new EventStore(Path.Combine(repo.TasksDirectory, "writing", "events.jsonl")).Append(
            new TaskStarted { TaskId = "writing", WorkflowId = "plan", BaseCommit = "c", TaskBranch = "salon/writing", WritesPlan = "TST-PL-1", Seq = 1 });
        var ending = new Ending();
        var moves = new PlanMoves(new FixedRepositories(new ListedRepository("repo", repo.Root)), ending, repo.Source, TestEngine.Of<PlanBranchesFactory>(repo.Source),
            TestEngine.Of<SpendingLimitFactory>(repo.Source), TestEngine.Of<PlanApprovals>(repo.Source), TestEngine.Of<PlanMarksDone>(repo.Source),
            TestEngine.Of<FollowUpMarks>(repo.Source),
            TestEngine.Of<PlanLandings>(repo.Source), TestEngine.Of<PlanChanges>(repo.Source), TestEngine.Of<PlanBudgets>(repo.Source),
            TestEngine.Of<PlanDeclines>(repo.Source), dataFolder: null, resources: null, changed: null);

        var outcome = await moves.DeclineAsync("repo", One, "not wanted");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Contains("TST-PL-1 declined. Its document is moved to docs/salon/plans/declined/.", outcome.Message);
        Assert.Equal("docs/salon/plans/declined/TST-PL-1-a-plan.md", Fact(outcome.Plan!, "Document"));
        Assert.DoesNotContain(outcome.Plan!.Facts, f => f.Name == "Tag");
        Assert.Equal(["writing"], ending.Ended);
    }

    private sealed class EndingOnly(string taskId) : IPlanTaskEnding
    {
        public Task<bool> EndTaskAsync(string repository, string id, string reason) => Task.FromResult(id == taskId);
    }

    [Fact]
    public async Task Declining_a_plan_not_approved_counts_the_tasks_ended_and_names_those_not()
    {
        using var repo = Committed(Text);
        foreach (var id in new[] { "first", "second" })
        {
            Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, id));
            File.WriteAllText(Path.Combine(repo.TasksDirectory, id, "workflow.json"), "{}");
            new EventStore(Path.Combine(repo.TasksDirectory, id, "events.jsonl")).Append(
                new TaskStarted { TaskId = id, WorkflowId = "plan", BaseCommit = "c", TaskBranch = $"salon/{id}", WritesPlan = "TST-PL-1", Seq = 1 });
        }

        var moves = new PlanMoves(new FixedRepositories(new ListedRepository("repo", repo.Root)), new EndingOnly("first"), repo.Source, TestEngine.Of<PlanBranchesFactory>(repo.Source),
            TestEngine.Of<SpendingLimitFactory>(repo.Source), TestEngine.Of<PlanApprovals>(repo.Source), TestEngine.Of<PlanMarksDone>(repo.Source),
            TestEngine.Of<FollowUpMarks>(repo.Source),
            TestEngine.Of<PlanLandings>(repo.Source), TestEngine.Of<PlanChanges>(repo.Source), TestEngine.Of<PlanBudgets>(repo.Source),
            TestEngine.Of<PlanDeclines>(repo.Source), dataFolder: null, resources: null, changed: null);

        var outcome = await moves.DeclineAsync("repo", One, "not wanted");

        Assert.False(outcome.Done);
        Assert.Contains("1 task ended.", outcome.Message);
        Assert.Contains("Not ended: second.", outcome.Message);
        Assert.Equal("1", Fact(outcome.Plan!, "Ended"));
        Assert.Equal("docs/salon/plans/declined/TST-PL-1-a-plan.md", Fact(outcome.Plan!, "Document"));
    }

    [Fact]
    public async Task A_decline_that_could_not_end_a_task_says_to_decline_again()
    {
        using var repo = await Shown();
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["c"] });

        Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "running"));
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "running", "events.jsonl"), "");

        var outcome = await Moves(repo).DeclineAsync("repo", One, "no");
        var result = outcome.Plan!;

        Assert.Contains("No task ended.", outcome.Message);
        Assert.Equal(PlanStanding.Failed, result.Standing);
        Assert.Contains("Not ended: running.", result.Warnings);
        Assert.Contains("Decline again to end it.", result.Warnings);
    }
}
