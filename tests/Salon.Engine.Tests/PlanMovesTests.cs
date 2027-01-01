using Salon.Core;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanMovesTests
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    /// <summary>Ends the tasks it is asked to through a driver, or says it could not.</summary>
    private sealed class Ending(Driver? driver = null) : IPlanTaskEnding
    {
        public List<(string Repository, string TaskId, string Reason)> Asked { get; } = [];

        public async Task<bool> EndTaskAsync(string repository, string taskId, string reason)
        {
            Asked.Add((repository, taskId, reason));
            return driver is not null && (await driver.GiveUpAsync(taskId, reason)).Declined;
        }
    }

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    /// <summary>A plan whose first gate is shown.</summary>
    private static async Task<SimulatedTestRepo> Shown()
    {
        var repo = Approved();
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        await Start(repo, "t", "TST-PL-1a", Passing);
        Assert.Empty(scheduler.Next(Noon).Select(s => s.Step));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(State(repo).Landing);
        return repo;
    }

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, FakeAttempt attempt) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static PlanState State(SimulatedTestRepo repo) => Log(repo).State();

    internal static PlanMoves Moves(SimulatedTestRepo repo, IPlanTaskEnding? ending = null, Action? changed = null) =>
        new(new FixedRepositories(new ListedRepository(Key, repo.Root)), ending ?? new Ending(), repo.Source, TestEngine.Of<PlanBranchesFactory>(repo.Source), TestEngine.Of<SpendingLimitFactory>(repo.Source),
            TestEngine.Of<PlanApprovals>(repo.Source), TestEngine.Of<PlanMarksDone>(repo.Source), TestEngine.Of<FollowUpMarks>(repo.Source), TestEngine.Of<PlanLandings>(repo.Source),
            TestEngine.Of<PlanChanges>(repo.Source), TestEngine.Of<PlanBudgets>(repo.Source), TestEngine.Of<PlanDeclines>(repo.Source), dataFolder: null, resources: null, changed: changed);

    private static void Refused(string why, CommandOutcome outcome)
    {
        Assert.False(outcome.Done, outcome.Message);
        Assert.Contains(why, outcome.Message);
    }

    private static void Done(string said, CommandOutcome outcome)
    {
        Assert.True(outcome.Done, outcome.Message);
        Assert.True(outcome.Message.Contains(said, StringComparison.Ordinal), outcome.Message);
    }

    private static SimulatedTestRepo Committed(string text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        return repo;
    }

    [Fact]
    public async Task A_plan_is_approved_from_the_page_as_salon_plan_approve_does_with_the_budget_given_where_its_document_names_none()
    {
        using var repo = Committed("Territory: src/**, tests/**\n\n" + Text);
        var told = 0;

        Refused("has no budget", await Moves(repo).ApprovePlanAsync(Key, One, null));
        var outcome = await Moves(repo, changed: () => told++).ApprovePlanAsync(Key, One, 50_000);

        Done("TST-PL-1 approved: 4 steps, 50000 weighted tokens, on branch tst/pl-1. Its tasks may write: src/**, tests/**", outcome);
        Assert.Equal((true, 50_000L), (State(repo).Approved, State(repo).Budget));
        Assert.Equal(1, told);
        Refused("approved already", await Moves(repo).ApprovePlanAsync(Key, One, 50_000));
    }

    [Fact]
    public async Task A_plan_is_approved_with_its_documents_budget_and_one_the_check_refuses_is_not()
    {
        using var repo = Committed("Territory: src/**\nBudget: 7,000\n\n" + Text);
        Done("7000 weighted tokens", await Moves(repo).ApprovePlanAsync(Key, One, null));

        using var bare = Committed("Budget: 7,000\n\n- [ ] [[a]] One.\n");
        Refused("names no territory", await Moves(bare).ApprovePlanAsync(Key, One, null));
        Assert.False(new PlanLog(bare.Root, One).State().Approved);
    }

    [Fact]
    public async Task A_plan_approved_from_the_page_takes_the_worked_out_budget_where_none_is_given_or_named_and_says_it()
    {
        using var repo = Committed("Territory: src/**\n\n" + Text);
        const string Summary = "docs/salon/tasks/past/summary.md";
        repo.Write(Summary, "---\nworkflow: reviewed\nended: 2026-11-01T10:00:00Z\nby-model: model-b=600\n---\n");
        repo.CommitPath(Summary, "A past task");

        var outcome = await Moves(repo).ApprovePlanAsync(Key, One, null);

        // Two steps of 600, and a sixth more.
        Done("TST-PL-1 approved: 4 steps, 1400 weighted tokens", outcome);
        Done("The budget is the one worked out from the steps:", outcome);
        Done("Budget: 1,400 weighted tokens.", outcome);
        Assert.Equal(1400, State(repo).Budget);
    }

    [Fact]
    public async Task A_landing_approved_lands_and_the_page_is_told()
    {
        using var repo = await Shown();
        var told = 0;

        var outcome = await Moves(repo, changed: () => told++).ApproveLandingAsync(Key, One);

        Done("TST-PL-1 landed at gate b", outcome);
        Assert.Single(State(repo).Landed);
        Assert.Equal(1, told);
        Refused("No landing of TST-PL-1 waits", await Moves(repo).ApproveLandingAsync(Key, One));
    }

    [Fact]
    public async Task A_landing_approved_after_the_branch_moved_is_recorded_and_said_not_to_be_merged_yet()
    {
        using var repo = await Shown();
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");

        var outcome = await Moves(repo).ApproveLandingAsync(Key, One);

        Done("Approved, and not merged yet.", outcome);
        Assert.NotNull(State(repo).Approving);
        Assert.Empty(State(repo).Landed);
    }

    [Fact]
    public async Task A_landing_the_checkout_would_not_take_is_not_done_and_says_it_is_not_merged()
    {
        using var repo = await Shown();
        repo.Write("src/ok.txt", "mine\n");

        var outcome = await Moves(repo).ApproveLandingAsync(Key, One);

        Refused("Approved, and not merged. It was not merged into", outcome);
        Assert.NotNull(State(repo).Approving);
        Assert.Empty(State(repo).Landed);
    }

    [Fact]
    public async Task A_landing_refused_by_an_uncommitted_change_is_recorded_with_the_files_and_not_retried_until_they_are_gone()
    {
        using var repo = await Shown();
        repo.Write("src/ok.txt", "mine\n");
        await Moves(repo).ApproveLandingAsync(Key, One);
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

        var refusals = () => Log(repo).Read().OfType<LandingRefused>().Count();
        Assert.Equal(1, refusals());
        var refusal = State(repo).Refusal!;
        Assert.Equal("b", refusal.Gate);
        Assert.Equal(["src/ok.txt"], refusal.Paths);
        Assert.DoesNotContain('\n', refusal.Reason);
        Assert.Contains("src/ok.txt", refusal.Clears);

        // Another change the landing would also overwrite: a merge tried again would find both and record them.
        repo.Write(Document, Text + "\nMine.\n");
        scheduler.Next(Noon);
        scheduler.Next(Noon);
        Assert.Equal(1, refusals());
        Assert.Empty(State(repo).Landed);

        repo.Write(Document, Text);
        File.Delete(Path.Combine(repo.Root, "src", "ok.txt"));
        scheduler.Next(Noon);

        Assert.Single(State(repo).Landed);
        Assert.Null(State(repo).Refusal);
        Assert.Null(State(repo).Approving);
    }

    [Fact]
    public async Task A_log_written_before_a_landing_could_be_refused_still_reads_and_a_refusal_with_a_gate_alone_reads_too()
    {
        using var repo = await Shown();
        var shown = State(repo).Landing!;
        Log(repo).Append(TimeProvider.System, _ => new LandingApproved { Gate = shown.Gate, Commit = shown.Commit });

        var before = State(repo);
        Assert.Null(before.Refusal);
        Assert.Equal(shown, before.Approving);
        Assert.Empty(before.Landed);

        File.AppendAllText(Log(repo).File, $$"""{"type":"landingRefused","seq":{{before.LastSeq + 1}},"at":"2026-11-30T12:00:00Z","gate":"b"}""" + "\n");

        var after = State(repo);
        Assert.Equal(("b", "", 0), (after.Refusal!.Gate, after.Refusal.Reason, after.Refusal.Paths.Count));
        Assert.Equal(shown, after.Approving);
    }

    [Fact]
    public async Task A_landing_is_sent_back_with_a_note_and_an_empty_one_is_refused()
    {
        using var repo = await Shown();

        Refused("with a note", await Moves(repo).SendBackLandingAsync(Key, One, "  "));
        Refused("may be at most", await Moves(repo).SendBackLandingAsync(Key, One, new string('x', PlanLandings.NoteLimit + 1)));
        Done("the landing at gate b is sent back", await Moves(repo).SendBackLandingAsync(Key, One, "Name it better."));

        Assert.Equal("Name it better.", State(repo).Revising!.Note);
        Refused("No landing of TST-PL-1 waits", await Moves(repo).SendBackLandingAsync(Key, One, "Again."));
    }

    [Fact]
    public async Task A_landing_is_rejected_once_no_task_is_under_way()
    {
        using var repo = await Shown();
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["c"] });

        Refused("TST-TK-9 of TST-PL-1 is still under way", await Moves(repo).RejectLandingAsync(Key, One, "no"));
        Log(repo).Append(TimeProvider.System, _ => new TaskDropped { TaskId = "running", Reason = "Gone." });
        Done("is reverted. tst/pl-1 as it stood is tagged salon/rejected/tst/pl-1", await Moves(repo).RejectLandingAsync(Key, One, "Not this."));

        Assert.Equal("Not this.", State(repo).Rejected!.Reason);
        Refused("was reverted", await Moves(repo).ApproveLandingAsync(Key, One));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_decision_naming_a_landing_from_before_a_send_back_is_refused_and_one_naming_the_landing_that_waits_is_taken(bool revert)
    {
        using var repo = await Shown();
        var moves = Moves(repo);
        var first = State(repo).Landing!.Commit;
        Done("is sent back", await moves.SendBackLandingAsync(Key, One, "Name it better.", first));
        var mend = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/m.txt", "mended"))));
        await mend.StartAsync(Direct, new TaskOptions { TaskId = "m", Mend = "TST-PL-1", Description = "Mend it." });
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        var second = State(repo).Landing!.Commit;
        Assert.NotEqual(first, second);
        var before = Log(repo).Read().Count;

        Refused(SalonSetupException.WorkChanged, await moves.ApproveLandingAsync(Key, One, first));
        Refused(SalonSetupException.WorkChanged, await moves.SendBackLandingAsync(Key, One, "Again.", first));
        Refused(SalonSetupException.WorkChanged, await moves.RejectLandingAsync(Key, One, "Not this.", first));

        Assert.Equal(before, Log(repo).Read().Count);
        Assert.Empty(repo.Tags());
        Assert.Equal(second, repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1"));
        if (revert)
        {
            Done("is reverted", await moves.RejectLandingAsync(Key, One, "Not this.", second));
        }
        else
        {
            Done("TST-PL-1 landed at gate b", await moves.ApproveLandingAsync(Key, One, second));
        }
    }

    [Fact]
    public async Task A_revert_cut_off_after_the_branch_was_set_back_is_finished_by_one_naming_its_landing()
    {
        using var repo = await Shown();
        var shown = State(repo).Landing!.Commit;
        repo.Source.Open(repo.Root, new("test", "test@localhost")).AdvanceBranch("tst/pl-1", repo.Head(), shown);

        Done("is reverted", await Moves(repo).RejectLandingAsync(Key, One, "Not this.", shown));

        Assert.Equal(shown, State(repo).Rejected!.Commit);
    }

    [Fact]
    public async Task A_refusal_of_another_landing_does_not_say_that_an_approval_is_recorded_where_one_already_is()
    {
        using var repo = await Shown();
        repo.Write("src/ok.txt", "mine\n");
        await Moves(repo).ApproveLandingAsync(Key, One, State(repo).Landing!.Commit);
        Assert.NotNull(State(repo).Approving);

        var outcome = await Moves(repo).ApproveLandingAsync(Key, One, "0000000");

        Assert.False(outcome.Done, outcome.Message);
        Assert.Equal(SalonSetupException.WorkChanged, outcome.Message);
    }

    [Fact]
    public async Task With_no_landing_waiting_or_no_plan_approved_a_landings_moves_are_refused()
    {
        using var repo = Approved();
        var moves = Moves(repo);

        Refused("No landing of TST-PL-1 waits", await moves.ApproveLandingAsync(Key, One));
        Refused("No landing of TST-PL-1 waits", await moves.SendBackLandingAsync(Key, One, "note"));
        Refused("No landing of TST-PL-1 waits", await moves.RejectLandingAsync(Key, One, ""));
        Refused("TST-PL-2 is not approved", await moves.ApproveLandingAsync(Key, Two));
        Refused("TST-PL-2 is not approved", await moves.SendBackLandingAsync(Key, Two, "note"));
        Refused("TST-PL-2 is not approved", await moves.RejectLandingAsync(Key, Two, ""));
    }

    [Fact]
    public async Task A_choice_is_answered_from_the_page_by_option_and_answered_again_in_words()
    {
        using var repo = Committed("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[e]] {after a; choice} Which colour?\n"
            + "  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n- [ ] [[c]] {after e} Paint.\n- [ ] [[b]] {after c; gate} Land.\n");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**"], TimeProvider.System);
        var moves = Moves(repo);

        Refused("not asked", await moves.AnswerChoiceAsync(Key, One, "e", "a", null));
        await Start(repo, "t", "TST-PL-1a", Passing);

        Done("TST-PL-1e is answered:", await moves.AnswerChoiceAsync(Key, One, "e", "b", null));
        var answer = Assert.Single(State(repo).Answers);
        Assert.Equal(("b", ""), (answer.Option, answer.Words));

        Done("a pale green", await moves.AnswerChoiceAsync(Key, One, "e", null, "a pale green"));
        answer = Assert.Single(State(repo).Answers);
        Assert.Equal((null, "a pale green"), (answer.Option, answer.Words));
    }

    [Fact]
    public async Task Ticks_picked_on_the_page_are_kept_and_the_note_with_them_is_not_read_as_picks()
    {
        using var repo = Committed("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[e]] {after a; choice} Which are done?\n"
            + "  - Does: R1, R2 of `docs/hand.md`\n- [ ] [[c]] {after e} Paint.\n- [ ] [[b]] {after c; gate} Land.\n");
        repo.Write("docs/hand.md", "- [ ] R1. Sweep.\n- [ ] R2. Mop.\n");
        repo.CommitPath("docs/hand.md", "By hand");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**"], TimeProvider.System);
        var moves = Moves(repo);
        await Start(repo, "t", "TST-PL-1a", Passing);

        Done("TST-PL-1e is answered:", await moves.AnswerChoiceAsync(Key, One, "e", "b", "a"));
        var answer = Assert.Single(State(repo).Answers);
        Assert.Equal("b", string.Join(',', answer.Picked!));
        Assert.Equal("a", answer.Words);
        Refused("choice of ticks", await moves.AnswerChoiceAsync(Key, One, "e", null, "a"));
    }

    [Fact]
    public async Task A_change_that_waits_is_approved_or_rejected_by_its_number()
    {
        using var repo = Approved();
        var moves = Moves(repo);
        var source = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        Refused("No change to TST-PL-1 waits", await moves.ApproveChangeAsync(Key, One, 1));
        Refused("No change to TST-PL-1 waits", await moves.RejectChangeAsync(Key, One, 1, ""));
        Assert.NotNull(PlanChanges.Propose(source, One, "- [ ] [[c]] Three again.", null, 0, "Needed.", TimeProvider.System).Change);

        Refused("is change 1, not 7", await moves.ApproveChangeAsync(Key, One, 7));
        Refused("is change 1, not 7", await moves.RejectChangeAsync(Key, One, 7, ""));
        Done("change 1 is approved", await moves.ApproveChangeAsync(Key, One, 1));
        Assert.Contains("Three again.", repo.Show("tst/pl-1", Document));

        Assert.NotNull(PlanChanges.Propose(source, One, "- [ ] [[c]] Three once more.", null, 0, "Needed.", TimeProvider.System).Change);
        Done("change 2 is declined", await moves.RejectChangeAsync(Key, One, 2, "No."));
        Assert.Null(State(repo).Change);
        Assert.DoesNotContain("once more", repo.Show("tst/pl-1", Document));
        Refused("TST-PL-2 is not approved", await moves.ApproveChangeAsync(Key, Two, 1));
        Refused("TST-PL-2 is not approved", await moves.RejectChangeAsync(Key, Two, 1, ""));
    }

    [Fact]
    public async Task Tokens_added_while_salon_json_cannot_be_read_are_said_to_be_added_with_the_files_error()
    {
        using var repo = Approved();
        repo.Write(SalonConfig.RelativePath, "{ not json");

        var outcome = await Moves(repo).AddPlanBudgetAsync(Key, One, 500);

        Done("500 weighted tokens added. What the plan has used could not be read: docs/salon/salon.json is not valid", outcome);
        Assert.Equal(100_500, State(repo).Budget);
    }

    [Fact]
    public async Task Tokens_are_added_to_a_plans_budget_when_more_than_none()
    {
        using var repo = Approved();
        var moves = Moves(repo);

        Done("500 weighted tokens added. Budget: 0 of 100500 weighted tokens used.", await moves.AddPlanBudgetAsync(Key, One, 500));
        Refused("more than none", await moves.AddPlanBudgetAsync(Key, One, 0));
        Refused("more than none", await moves.AddPlanBudgetAsync(Key, One, -1));
        Refused("cannot be added", await moves.AddPlanBudgetAsync(Key, One, long.MaxValue));
        Refused("TST-PL-2 is not approved", await moves.AddPlanBudgetAsync(Key, Two, 5));
        Assert.Equal(100_500, State(repo).Budget);

        PlanDeclines.Decline(repo.Source.Open(repo.Root, new("test", "test@localhost")), One, null, TimeProvider.System);
        Refused("was declined", await moves.AddPlanBudgetAsync(Key, One, 5));
    }

    [Fact]
    public async Task A_declined_plan_has_its_tasks_ended_and_its_summary_written()
    {
        using var repo = Approved();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "f", Steps = ["TST-PL-1c"] });
        var ending = new Ending(driver);

        var outcome = await Moves(repo, ending).DeclineAsync(Key, One, "not wanted");

        Done("TST-PL-1 declined. Its branch as it stood is tagged salon/declined/tst/pl-1.", outcome);
        Assert.Contains("Its summary is committed on tst/pl-1", outcome.Message);
        Assert.Equal([(Key, "f", "Plan TST-PL-1 was declined.")], ending.Asked);
        Assert.Equal("not wanted", State(repo).Declined!.Reason);
        Assert.True(Assert.Single(State(repo).Tasks).Dropped);
        Assert.True(repo.Source.Open(repo.Root, new("test", "test@localhost")).FileExistsAt(
            repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1"), PlanSummary.PathOf(One)));
        Refused("was declined", await Moves(repo).ApproveLandingAsync(Key, One));
    }

    [Fact]
    public async Task A_decline_that_leaves_a_task_not_ended_says_so_and_is_not_done()
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["a"] });
        Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "running"));
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "running", "events.jsonl"), "");

        var outcome = await Moves(repo).DeclineAsync(Key, One, "");

        Refused("Not ended: running. Decline again to end it.", outcome);
        Assert.Contains("TST-PL-1 declined.", outcome.Message);
        Assert.NotNull(State(repo).Declined);
        Refused("TST-PL-2 is not approved", await Moves(repo).DeclineAsync(Key, Two, ""));
    }

    [Fact]
    public async Task Every_move_is_refused_for_a_repository_not_listed_and_for_what_is_no_plan()
    {
        using var repo = Approved();
        IPlanMoves moves = Moves(repo);

        foreach (var outcome in await Task.WhenAll(Every(moves, "other", One)))
        {
            Refused("No repository 'other' is listed.", outcome);
        }

        foreach (var outcome in await Task.WhenAll(Every(moves, Key, new Address("TST", "TK", 1))))
        {
            Refused("is not the address of a plan", outcome);
        }

        Assert.Equal(100_000, State(repo).Budget);
        Assert.Null(State(repo).Declined);
    }

    private static Task<CommandOutcome>[] Every(IPlanMoves moves, string repository, Address plan) =>
    [
        moves.ApproveLandingAsync(repository, plan),
        moves.SendBackLandingAsync(repository, plan, "note"),
        moves.RejectLandingAsync(repository, plan, ""),
        moves.ApproveChangeAsync(repository, plan, 1),
        moves.RejectChangeAsync(repository, plan, 1, ""),
        moves.AddPlanBudgetAsync(repository, plan, 5),
        moves.DeclineAsync(repository, plan, ""),
        moves.AnswerChoiceAsync(repository, plan, "e", "a", null),
    ];
}
