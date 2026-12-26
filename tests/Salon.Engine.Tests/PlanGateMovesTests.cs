using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class PlanGateMovesTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n";
    private const string Tag = "salon/rejected/tst/pl-1";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source);

    private OwnerRoom Room(SimulatedTestRepo repo) => TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);

    private ConversationState Conversation => ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));

    private string[] SaidBySalon => [.. Conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private string[] Said(string tool) =>
        [.. Conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.Contains($"{tool} said", StringComparison.Ordinal)).Select(l => l.Text)];

    private Task<bool> OwnerTurn(SimulatedTestRepo repo, string when = "", params FakeToolCall[] calls) =>
        Room(repo).RunTurnAsync(TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [new FakeReply { When = when, ToolCalls = [.. calls] }] })));

    private static FakeToolCall Mend(string text) => new() { Tool = Owner.Mend, Select = [text] };

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static PlanState State(SimulatedTestRepo repo) => Log(repo).State();

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static string Tip(SimulatedTestRepo repo) => Source(repo).ResolveBranch("tst/pl-1");

    private static string[] Next(PlanScheduler scheduler) => [.. scheduler.Next(Noon).Select(s => s.Step)];

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(id == "t" ? Passing : Writes($"src/{id}.txt", "more"))))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static Task<TaskResult> StartMend(SimulatedTestRepo repo, string id, string description = "Mend it.") =>
        repo.DriverWithChecks(new FakeProvider(Script(Writes($"src/{id}.txt", "mended"))))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Mend = "TST-PL-1", Description = description });

    private static void MoveMain(SimulatedTestRepo repo)
    {
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");
    }

    /// <summary>A plan whose first gate is shown, its owner told of what came before and answered.</summary>
    private async Task<(SimulatedTestRepo Repo, PlanScheduler Scheduler, OwnerNews News, PlanLanding Shown)> Shown()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var news = News(repo);
        Assert.Empty(news.Due());
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Single(news.Due());
        await OwnerTurn(repo);
        return (repo, scheduler, news, State(repo).Landing!);
    }

    [Fact]
    public async Task A_landing_sent_back_keeps_the_work_and_its_gate_is_shown_again_once_a_mend_is_merged()
    {
        var (repo, scheduler, _, shown) = await Shown();
        using var _1 = repo;

        var revised = PlanLandings.Revise(Source(repo), One, "  Name the file better.  ", TimeProvider.System);

        Assert.Equal(new LandingRevision("b", shown.Commit, "Name the file better.", "test"), revised);
        var state = State(repo);
        Assert.Equal(revised, state.Revising);
        Assert.Null(state.Landing);
        Assert.Equal(shown.Commit, Tip(repo));
        Assert.Empty(repo.Tags());
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));

        MoveMain(repo);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Contains("No landing of TST-PL-1 waits", Assert.Throws<SalonSetupException>(() => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source)).Message);
        Assert.Contains("No landing of TST-PL-1 waits", Assert.Throws<SalonSetupException>(() => PlanLandings.Revise(Source(repo), One, "Again.", TimeProvider.System)).Message);
        Assert.Contains("No landing of TST-PL-1 waits", Assert.Throws<SalonSetupException>(() => PlanLandings.Reject(Source(repo), One, null, TimeProvider.System)).Message);

        Assert.Equal(TaskOutcome.Approved, (await StartMend(repo, "m")).Outcome);

        state = State(repo);
        Assert.True(state.Tasks.Single(t => t.TaskId == "m") is { Merged: not null, Steps.Count: 0, Mend: null });
        Assert.Null(state.Revising);
        Assert.True(repo.BranchHas("tst/pl-1", "src/m.txt"));
        Assert.Contains("- [x] [[a]] {by TST-TK-1} One.", repo.Show("tst/pl-1", Document));
        var output = new StringWriter();
        TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.DoesNotContain("was sent back", output.ToString());

        // The repository's branch moved meanwhile: it is taken in and checked before the landing's checks.
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", Tip(repo)), State(repo).Landing);
        Assert.NotEqual(shown.Commit, Tip(repo));
    }

    [Fact]
    public async Task A_landing_sent_from_a_draft_records_its_id_and_edit_and_a_draft_for_another_commit_or_gate_is_refused_with_the_log_unchanged()
    {
        var (repo, _, _, shown) = await Shown();
        using var _1 = repo;
        const string Several = "First line.\nSecond line.\n\nFourth line.";

        foreach (var subject in new[] { DraftActs.LandingSubject(shown.Gate, "0000000"), DraftActs.LandingSubject("d", shown.Commit) })
        {
            var refused = Assert.Throws<SalonSetupException>(() => PlanLandings.Revise(Source(repo), One, Several, TimeProvider.System, new DraftActs.Send(subject, "TST-DR-1", false)));
            Assert.Contains("not the one the draft was written for", refused.Message);
        }

        Assert.Empty(Log(repo).Read().OfType<LandingRevised>());

        PlanLandings.Revise(Source(repo), One, Several, TimeProvider.System, new DraftActs.Send(DraftActs.LandingSubject(shown.Gate, shown.Commit), "TST-DR-1", true));

        var revised = Assert.Single(Log(repo).Read().OfType<LandingRevised>());
        Assert.Equal((Several, "TST-DR-1", true), (revised.Note, revised.Draft, revised.Edited));
        Assert.Equal(Several, State(repo).Revising!.Note);
    }

    [Fact]
    public async Task A_landing_is_sent_back_only_with_a_note_and_only_where_a_gate_is_shown()
    {
        var (repo, _, _, _) = await Shown();
        using var _1 = repo;

        Assert.Contains("with a note", Assert.Throws<SalonSetupException>(() => PlanLandings.Revise(Source(repo), One, "  ", TimeProvider.System)).Message);
        Assert.Contains($"may be at most {PlanLandings.NoteLimit}", Assert.Throws<SalonSetupException>(() => PlanLandings.Revise(Source(repo), One, new string('x', PlanLandings.NoteLimit + 1), TimeProvider.System)).Message);
        Assert.Contains("not approved", Assert.Throws<SalonSetupException>(() => PlanLandings.Revise(Source(repo), new Address("TST", "PL", 2), "x", TimeProvider.System)).Message);
        Assert.Empty(Log(repo).Read().OfType<LandingRevised>());

        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        Assert.Contains("salon plan decide TST-PL-1 revise --reason <text>", output.ToString());
        Assert.Contains("salon plan decide TST-PL-1 revert [--reason <text>]", output.ToString());

        output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Revise("TST-PL-1", "Name the file better."));
        Assert.Contains("the landing at gate b is sent back", output.ToString());
        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Revise("TST-TK-1", "x"));

        output = new StringWriter();
        TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("The landing at gate b was sent back by test: Name the file better.", output.ToString());
        Assert.Contains("salon task reviewed --mend TST-PL-1", output.ToString());
        Assert.DoesNotContain("A landing waits", output.ToString());
    }

    [Fact]
    public async Task The_owner_is_given_the_note_of_a_landing_sent_back_and_dispatches_its_mend()
    {
        var (repo, _, news, shown) = await Shown();
        using var _1 = repo;
        TestEngine.Conversations().Record(Room(repo).Settings, new OwnerAsked { Kind = Owner.Mend, Task = Owner.MendSubject, Note = "Before." });
        TestEngine.Conversations().Record(Room(repo).Settings, new OwnerAskSettled { Ask = Conversation.Asks[0].Seq, Done = true });
        Assert.Equal(1, Conversation.Acts[Owner.MendSubject]);

        PlanLandings.Revise(Source(repo), One, "Name the file \"better\".", TimeProvider.System);
        Assert.Single(news.Due());

        Assert.Contains("sent it back with this note: \"Name the file 'better'.\"", SaidBySalon[^1]);
        Assert.EndsWith(Escalations.OwnerEnding("branch"), SaidBySalon[^1]);
        Assert.True(Conversation.Told.ContainsKey($"branch:revise:b:{shown.Commit}"));
        Assert.False(Conversation.Acts.ContainsKey(Owner.MendSubject));

        await OwnerTurn(repo, "sent it back", Mend("Rename src/ok.txt's content."), Mend("And again."));

        Assert.Contains("Recorded.", Said(Owner.Mend)[0]);
        Assert.Contains("still to start the mend", Said(Owner.Mend)[1]);
        Assert.Null(news.Pass());
        Assert.Empty(State(repo).Passes);
        var (plan, ask) = Assert.Single(news.Asks());
        var step = news.MendStep(plan, ask)!;
        Assert.True(step.Mend);
        Assert.Contains("\n\nName the file \"better\".", step.Description.ReplaceLineEndings("\n"));
        Assert.EndsWith("From the plan's owner:\n\nRename src/ok.txt's content.", step.Description);

        Assert.Equal(TaskOutcome.Approved, (await StartMend(repo, "m", step.Description)).Outcome);
        news.Settled(plan, ask, true, "");

        Assert.Null(State(repo).Revising);
        Assert.Single(news.Due());
        Assert.False(Conversation.Acts.ContainsKey(Owner.MendSubject));
        Assert.Null(news.Pass());
        Assert.Empty(State(repo).Passes);
    }

    [Fact]
    public async Task A_landing_sent_back_that_the_owner_dispatches_no_mend_for_goes_up()
    {
        var (repo, scheduler, news, _) = await Shown();
        using var _1 = repo;
        PlanLandings.Revise(Source(repo), One, "Name the file better.", TimeProvider.System);
        Assert.Single(news.Due());

        await OwnerTurn(repo, "sent it back");

        Assert.NotNull(news.Pass());
        var pass = Assert.Single(State(repo).Passes);
        Assert.Equal((Escalations.Branch, Escalations.Owner, Escalations.Unanswered), (pass.About, pass.From, pass.How));
        Assert.NotNull(State(repo).Revising);
        Assert.Empty(Next(scheduler));

        await OwnerTurn(repo, "", Mend("Late."));
        Assert.Empty(Conversation.Asks);
    }

    [Fact]
    public async Task Rejecting_a_landing_tags_the_plans_branch_sets_it_back_and_holds_the_plan()
    {
        var (repo, scheduler, _, shown) = await Shown();
        using var _1 = repo;
        var main = repo.Head();
        var status = repo.Status();

        var rejected = PlanLandings.Reject(Source(repo), One, " Not this way. ", TimeProvider.System);

        Assert.Equal(new LandingRejection("b", shown.Commit, Tag, main, "Not this way.", "test"), rejected);
        Assert.Equal([Tag], repo.Tags());
        Assert.Equal(shown.Commit, Source(repo).ResolveCommit(Tag));
        Assert.Equal(main, Tip(repo));
        Assert.Equal(main, repo.Head());
        Assert.Equal(status, repo.Status());
        Assert.Contains("- [ ] [[a]] One.", repo.Show("tst/pl-1", Document));
        Assert.False(repo.BranchHas("tst/pl-1", "src/ok.txt"));
        var state = State(repo);
        Assert.Equal(rejected, state.Rejected);
        Assert.Null(state.Landing);
        Assert.Null(state.Declined);
        Assert.Equal(main, state.Holds);
        Assert.Empty(state.Checked);

        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        MoveMain(repo);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal(main, Tip(repo));

        Assert.Contains("was reverted, and the plan starts nothing", (await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-1c"))).Message);
        Assert.Contains("was reverted, and the plan starts nothing", (await Assert.ThrowsAsync<SalonSetupException>(() => StartMend(repo, "m"))).Message);
        Assert.Contains("was reverted", Assert.Throws<SalonSetupException>(() => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source)).Message);
        Assert.Contains("was reverted", Assert.Throws<SalonSetupException>(() => PlanLandings.Revise(Source(repo), One, "x", TimeProvider.System)).Message);

        Assert.Equal(rejected, PlanLandings.Reject(Source(repo), One, "Again.", TimeProvider.System));
        Assert.Single(Log(repo).Read().OfType<LandingRejected>());

        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        Assert.Contains("TST-PL-1 on tst/pl-1, landing in main: 0 of 4 steps done.", output.ToString());
        Assert.Contains("The landing at gate b was reverted by test: Not this way.", output.ToString());
        Assert.Contains($"tst/pl-1 as it stood is tagged {Tag}", output.ToString());

        var declined = PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);
        Assert.Equal("salon/declined/tst/pl-1", declined.Tag);
        Assert.NotNull(State(repo).Declined);
    }

    [Fact]
    public async Task A_mend_of_a_landing_sent_back_that_ends_unmerged_leaves_it_to_go_up_and_is_told_a_check_that_then_failed()
    {
        var (repo, _, news, shown) = await Shown();
        using var _1 = repo;
        PlanLandings.Revise(Source(repo), One, "Name the file better.", TimeProvider.System);
        Assert.Single(news.Due());
        await OwnerTurn(repo, "sent it back", Mend("Rename it."));
        var (plan, ask) = Assert.Single(news.Asks());

        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = shown.Commit, TaskId = "t", Failed = "build", Output = "error CS1002" });
        var step = news.MendStep(plan, ask)!;
        Assert.Contains("Name the file better.", step.Description);
        Assert.Contains("`build`", step.Description);
        Assert.EndsWith("From the plan's owner:\n\nRename it.", step.Description);
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = shown.Commit, TaskId = "t" });

        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "m", Address = "TST-TK-9", Steps = [] });
        news.Settled(plan, ask, true, "");
        var output = new StringWriter();
        TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("TST-TK-9 mends it.", output.ToString());
        Assert.Contains("Task TST-TK-9 of TST-PL-1 is still under way", Assert.Throws<SalonSetupException>(() => Log(repo).Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = shown.Commit }) is null ? null : PlanLandings.Reject(Source(repo), One, null, TimeProvider.System)).Message);
        Assert.Null(news.Pass());

        Log(repo).Append(TimeProvider.System, _ => new TaskDropped { TaskId = "m" });
        Assert.Single(news.Due());
        await OwnerTurn(repo, "ended and was not merged", Mend("Another way."));

        Assert.Contains("You have dispatched as many mends as you may", Said(Owner.Mend)[^1]);
        Assert.NotNull(news.Pass());
        Assert.Equal(Escalations.Branch, Assert.Single(State(repo).Passes).About);
    }

    [Fact]
    public async Task A_landing_approved_and_merged_but_not_recorded_is_neither_sent_back_nor_rejected()
    {
        var (repo, _, _, shown) = await Shown();
        using var _1 = repo;
        var main = repo.CheckedOutBranch()!;
        Log(repo).Append(TimeProvider.System, _ => new LandingApproved { Gate = "b", Commit = shown.Commit });

        PlanLandings.Revise(Source(repo), One, "Name the file better.", TimeProvider.System);
        Assert.Null(State(repo).Approving);

        Log(repo).Append(TimeProvider.System, _ => new TaskMerged { TaskId = "t", Commit = shown.Commit });
        Log(repo).Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = shown.Commit });
        Log(repo).Append(TimeProvider.System, _ => new LandingApproved { Gate = "b", Commit = shown.Commit });
        Source(repo).AdvanceBranch(main, shown.Commit, repo.Head());

        Assert.Contains("was approved, and main holds it already", Assert.Throws<SalonSetupException>(() => PlanLandings.Revise(Source(repo), One, "x", TimeProvider.System)).Message);
        Assert.Contains("was approved, and main holds it already", Assert.Throws<SalonSetupException>(() => PlanLandings.Reject(Source(repo), One, null, TimeProvider.System)).Message);
        Assert.Empty(repo.Tags());
        Assert.NotNull(State(repo).Approving);
    }

    [Fact]
    public async Task A_landing_is_rejected_only_where_a_gate_is_shown_and_the_plans_branch_is_not_checked_out()
    {
        var (repo, _, _, shown) = await Shown();
        using var _1 = repo;
        var main = repo.CheckedOutBranch()!;

        Assert.Contains("not approved", Assert.Throws<SalonSetupException>(() => PlanLandings.Reject(Source(repo), new Address("TST", "PL", 2), null, TimeProvider.System)).Message);
        Assert.Contains($"may be at most {PlanLandings.NoteLimit}", Assert.Throws<SalonSetupException>(() => PlanLandings.Reject(Source(repo), One, new string('x', PlanLandings.NoteLimit + 1), TimeProvider.System)).Message);

        repo.CheckOutBranch("tst/pl-1");
        Assert.Contains("is checked out", Assert.Throws<SalonSetupException>(() => PlanLandings.Reject(Source(repo), One, null, TimeProvider.System)).Message);
        Assert.Empty(repo.Tags());
        Assert.Equal(shown.Commit, Tip(repo));
        Assert.Null(State(repo).Rejected);
        repo.CheckOutBranch(main);

        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "u", "TST-PL-1c")).Outcome);
        Assert.Contains("No landing of TST-PL-1 waits", Assert.Throws<SalonSetupException>(() => PlanLandings.Reject(Source(repo), One, null, TimeProvider.System)).Message);
        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Revert("TST-TK-1", null));
    }

    [Fact]
    public async Task A_rejection_cut_off_after_the_branch_was_set_back_is_recorded_when_asked_again()
    {
        var (repo, scheduler, _, shown) = await Shown();
        using var _1 = repo;
        var main = repo.Head();
        Source(repo).AdvanceBranch("tst/pl-1", main, shown.Commit);
        Assert.Empty(Next(scheduler));
        MoveMain(repo);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));

        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Revert("TST-PL-1", null));

        Assert.Contains($"the landing at gate b is reverted. tst/pl-1 as it stood is tagged {Tag}, and is set back to main.", output.ToString());
        Assert.Equal(new LandingRejection("b", shown.Commit, Tag, main, "", "test"), State(repo).Rejected);
        Assert.Equal(shown.Commit, Source(repo).ResolveCommit(Tag));
        Assert.Equal(main, Tip(repo));
    }

    [Fact]
    public async Task The_owner_is_told_why_a_landing_was_rejected_and_nothing_of_it_goes_up()
    {
        var (repo, _, news, _) = await Shown();
        using var _1 = repo;

        PlanLandings.Reject(Source(repo), One, "Not this way.", TimeProvider.System);

        Assert.Single(news.Due());
        Assert.Contains("The user reverted the landing at gate TST-PL-1b: \"Not this way.\"", SaidBySalon[^1]);
        Assert.Contains($"what it held is tagged `{Tag}`", SaidBySalon[^1]);
        Assert.DoesNotContain(Escalations.Tool, SaidBySalon[^1]);

        await OwnerTurn(repo, "reverted the landing", Mend("Try it another way."));

        Assert.Contains("Nothing of the plan's branch waits to be mended", Said(Owner.Mend)[^1]);
        Assert.Null(news.Pass());
        Assert.Empty(State(repo).Passes);
        Assert.Empty(news.Due());
    }

    [Fact]
    public void A_rejected_landing_leaves_nothing_of_the_branch_waiting_and_a_revised_one_ends_with_a_merge()
    {
        var shown = (PlanState.Initial with { ApprovedAt = Noon })
            .Apply(new TaskDispatched { Seq = 1, TaskId = "t", Address = "TST-TK-1", Steps = ["a"] })
            .Apply(new TaskMerged { Seq = 2, TaskId = "t", Commit = "1111" })
            .Apply(new BranchChecked { Seq = 3, Commit = "1111", TaskId = "t" })
            .Apply(new LandingChecked { Seq = 4, Gate = "b", Commit = "1111" });

        var revised = shown.Apply(new LandingApproved { Seq = 5, Gate = "b", Commit = "1111" }).Apply(new LandingRevised { Seq = 6, Gate = "b", Commit = "1111", Note = "x" });
        Assert.True(revised is { Landing: null, Approving: null, Revising: not null });
        Assert.False(revised.LandingDue("b", "1111"));
        var mended = revised.Apply(new TaskDispatched { Seq = 7, TaskId = "m", Address = "TST-TK-2", Steps = [] });
        Assert.Equal("m", mended.Fixing?.TaskId);
        mended = mended.Apply(new TaskMerged { Seq = 8, TaskId = "m", Commit = "2222" });
        Assert.Null(mended.Revising);
        Assert.True(mended.LandingDue("b", "2222"));
        Assert.Null(revised.Apply(new PlanDeclined { Seq = 7, Commit = "1111", Tag = "x" }).Revising);

        var rejected = shown
            .Apply(new LandingChecked { Seq = 5, Gate = "b", Commit = "1111", Failed = "build" })
            .Apply(new BranchConflicted { Seq = 6, Tip = "1111", From = "3333", Paths = ["a"] })
            .Apply(new LandingRejected { Seq = 7, Gate = "b", Commit = "1111", Tag = Tag, To = "0000" });
        Assert.True(rejected is { Landing: null, Approving: null, Revising: null, Conflict: null, Escalation: null, Owed: null, Holds: "0000", Checked.Count: 0 });
        Assert.False(rejected.LandingDue("b", "0000"));
        Assert.Null(rejected.Apply(new BranchChecked { Seq = 8, Commit = "1111", TaskId = "t", Failed = "build" }).Escalation);
        var document = Plans.Read(One, Text);
        Assert.Empty(PlanSchedule.Ready(rejected with { ApprovedAt = Noon, Steps = [.. document.Steps.Select(ApprovedStep.Of)] }, document, _ => true));
        Assert.Null(PlanSchedule.Reached(rejected with { ApprovedAt = Noon, Steps = [.. document.Steps.Select(ApprovedStep.Of)] }, Plans.Read(One, Text.Replace("[ ] [[a]]", "[x] [[a]]")), _ => true));
    }

    [Fact]
    public async Task A_merged_task_sent_back_is_not_unmerged_holds_nothing_and_its_note_stands_until_a_mend_is_merged()
    {
        var (repo, scheduler, _, shown) = await Shown();
        using var _1 = repo;
        var said = new StringWriter();

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).SendBack("t", "  Name the file better.  "));

        Assert.Contains("t is sent back. Its work stays merged into tst/pl-1", said.ToString());
        var state = State(repo);
        var note = Assert.Single(state.SentBack);
        Assert.Equal(("t", "Name the file better.", "test"), (note.TaskId, note.Note, note.By));
        Assert.Equal(shown, state.Landing);
        Assert.Equal(shown.Commit, Tip(repo));
        Assert.NotNull(state.Tasks.Single().Merged);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        var output = new StringWriter();
        TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("TST-TK-1 was sent back by test: Name the file better.", output.ToString());
        Assert.Contains("salon task reviewed --mend TST-PL-1", output.ToString());
        Assert.Contains("A landing waits at gate b", output.ToString());

        Assert.Equal(TaskOutcome.Approved, (await StartMend(repo, "m")).Outcome);

        state = State(repo);
        Assert.Empty(state.SentBack);
        Assert.Null(state.Landing);
        Assert.True(repo.BranchHas("tst/pl-1", "src/m.txt"));
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", Tip(repo)), State(repo).Landing);
    }

    [Fact]
    public async Task The_owner_is_given_the_note_of_a_merged_task_sent_back_and_dispatches_its_mend()
    {
        var (repo, _, news, _) = await Shown();
        using var _1 = repo;
        TestEngine.Conversations().Record(Room(repo).Settings, new OwnerAsked { Kind = Owner.Mend, Task = Owner.MendSubject, Note = "Before." });
        TestEngine.Conversations().Record(Room(repo).Settings, new OwnerAskSettled { Ask = Conversation.Asks[0].Seq, Done = true });
        Assert.Equal(1, Conversation.Acts[Owner.MendSubject]);

        var sent = PlanTasks.SendBack(Source(repo), "t", "Name the file \"better\".", TimeProvider.System, repo.Source)!.Value;
        Assert.Equal(One, sent.Plan);
        Assert.Single(news.Due());

        Assert.Contains("The user sent back task `TST-TK-1`, for step TST-PL-1a, with this note: \"Name the file 'better'.\"", SaidBySalon[^1]);
        Assert.EndsWith(Escalations.OwnerEnding("branch"), SaidBySalon[^1]);
        Assert.True(Conversation.Told.ContainsKey($"branch:sent-back:t:{sent.Note.Seq}"));
        Assert.False(Conversation.Acts.ContainsKey(Owner.MendSubject));

        await OwnerTurn(repo, "sent back task", Mend("Rename src/ok.txt's content."));

        Assert.Contains("Recorded.", Said(Owner.Mend)[0]);
        Assert.Null(news.Pass());
        var (plan, ask) = Assert.Single(news.Asks());
        var step = news.MendStep(plan, ask)!;
        Assert.True(step.Mend);
        Assert.Contains("TST-TK-1", step.Description);
        Assert.Contains("Name the file \"better\".", step.Description);
        Assert.EndsWith("From the plan's owner:\n\nRename src/ok.txt's content.", step.Description);

        Assert.Equal(TaskOutcome.Approved, (await StartMend(repo, "m", step.Description)).Outcome);
        news.Settled(plan, ask, true, "");

        Assert.Empty(State(repo).SentBack);
        Assert.Single(news.Due());
        Assert.Null(news.Pass());
        Assert.Empty(State(repo).Passes);
    }

    [Fact]
    public async Task A_merged_task_sent_back_that_the_owner_dispatches_no_mend_for_goes_up_and_the_plan_goes_on()
    {
        var (repo, _, news, shown) = await Shown();
        using var _1 = repo;
        PlanTasks.SendBack(Source(repo), "t", "Name the file better.", TimeProvider.System, repo.Source);
        Assert.Single(news.Due());

        await OwnerTurn(repo, "sent back task");

        Assert.NotNull(news.Pass());
        var pass = Assert.Single(State(repo).Passes);
        Assert.Equal((Escalations.Branch, Escalations.Owner, Escalations.Unanswered), (pass.About, pass.From, pass.How));
        Assert.Equal(shown, State(repo).Landing);
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Commit);
        Assert.Single(State(repo).SentBack);
    }

    [Fact]
    public async Task A_task_is_sent_back_through_its_plan_only_where_it_is_merged_into_a_plan_that_runs()
    {
        var (repo, _, _, _) = await Shown();
        using var _1 = repo;
        var said = new StringWriter();

        Assert.Null(TestEngine.PlanCheck(repo.Root, said, repo.Source).SendBack("no-such-task", "A note."));
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        Assert.Equal(TaskOutcome.Escalated, (await driver.StartAsync(Direct, new TaskOptions { TaskId = "f", Steps = ["TST-PL-1c"] })).Outcome);
        Assert.Null(TestEngine.PlanCheck(repo.Root, said, repo.Source).SendBack("f", "A note."));
        await driver.GiveUpAsync("f");
        Assert.Contains("with a note", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(repo.Root, said, repo.Source).SendBack("t", "  ")).Message);
        Assert.Contains($"may be at most {PlanLandings.NoteLimit}", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(repo.Root, said, repo.Source).SendBack("t", new string('x', PlanLandings.NoteLimit + 1))).Message);
        Assert.Empty(State(repo).SentBack);
        Assert.Empty(said.ToString());

        PlanLandings.Reject(Source(repo), One, null, TimeProvider.System);
        Assert.Contains("was discarded when the landing of TST-PL-1 at gate b was reverted", Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(repo.Root, said, repo.Source).SendBack("t", "A note.")).Message);

        PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);
        Assert.Empty(State(repo).SentBack);
    }

    [Fact]
    public async Task A_note_holds_no_step_and_no_taking_in_and_one_that_went_up_does_not_take_a_later_one_from_the_owner()
    {
        var repo = new SimulatedTestRepo();
        using var _1 = repo;
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[c]] Three.\n- [ ] [[e]] Five.\n- [ ] [[d]] {gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var news = News(repo);
        Assert.Empty(news.Due());
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "u", "TST-PL-1c")).Outcome);

        PlanTasks.SendBack(Source(repo), "t", "First.", TimeProvider.System, repo.Source);

        Assert.Equal(["TST-PL-1e"], Next(scheduler));
        MoveMain(repo);
        Assert.Empty(Next(scheduler));
        Assert.Single(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-1e"], Next(scheduler));

        Assert.NotEmpty(news.Due());
        await OwnerTurn(repo, "sent back task");
        Assert.NotNull(news.Pass());
        Assert.Single(State(repo).Passes);

        PlanTasks.SendBack(Source(repo), "u", "Second.", TimeProvider.System, repo.Source);
        Assert.Single(news.Due());
        await OwnerTurn(repo, "Second.", Mend("Do the second."));

        Assert.Contains("Recorded.", Said(Owner.Mend)[0]);
        var (plan, ask) = Assert.Single(news.Asks());
        Assert.Contains($"branch:sent-back:u:", ask.About);
        var step = news.MendStep(plan, ask)!;
        Assert.Contains("First.", step.Description);
        Assert.Contains("Second.", step.Description);
    }

    [Fact]
    public async Task A_landed_task_is_not_sent_back_while_a_rejected_landing_holds_its_plan()
    {
        var (repo, scheduler, _, _) = await Shown();
        using var _1 = repo;
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Commit);
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "u", "TST-PL-1c")).Outcome);
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        PlanTasks.SendBack(Source(repo), "t", "Kept.", TimeProvider.System, repo.Source);
        PlanTasks.SendBack(Source(repo), "u", "Dropped.", TimeProvider.System, repo.Source);
        var output = new StringWriter();
        TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("The plan's owner may start a mend", output.ToString());

        PlanLandings.Reject(Source(repo), One, null, TimeProvider.System);

        Assert.Equal(["t"], State(repo).SentBack.Select(note => note.TaskId));
        Assert.Contains("the plan starts nothing while that stands", Assert.Throws<SalonSetupException>(() => PlanTasks.SendBack(Source(repo), "t", "A note.", TimeProvider.System, repo.Source)).Message);
        Assert.Contains("was discarded when the landing", Assert.Throws<SalonSetupException>(() => PlanTasks.SendBack(Source(repo), "u", "A note.", TimeProvider.System, repo.Source)).Message);
        Assert.Null(PlanTasks.SendBack(Source(repo), "not a task id!", "A note.", TimeProvider.System, repo.Source));
    }

    [Fact]
    public async Task A_task_of_a_plan_that_has_ended_is_not_sent_back()
    {
        var repo = new SimulatedTestRepo();
        using var _1 = repo;
        repo.ConfigureUserName("test");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Commit);

        Assert.Contains("which no longer runs", Assert.Throws<SalonSetupException>(() => PlanTasks.SendBack(Source(repo), "t", "A note.", TimeProvider.System, repo.Source)).Message);

        PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);
        Assert.Contains("which no longer runs", Assert.Throws<SalonSetupException>(() => PlanTasks.SendBack(Source(repo), "t", "A note.", TimeProvider.System, repo.Source)).Message);
    }

    [Fact]
    public void A_note_on_a_merged_task_is_ended_only_by_a_mend_started_after_it()
    {
        PlanEvent[] events =
        [
            new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = Document, Base = "base", Into = "main", Steps = [], Budget = 1000, Territory = ["src/**"] },
            new TaskDispatched { TaskId = "one", Address = "TST-TK-1", Steps = ["a"] },
            new TaskMerged { TaskId = "one", Commit = "m1" },
            new LandingMerged { Gate = "b", Commit = "l1", From = "base" },
            new TaskDispatched { TaskId = "early", Address = "TST-TK-2", Steps = [] },
            new TaskDispatched { TaskId = "three", Address = "TST-TK-3", Steps = ["c"] },
            new TaskDispatched { TaskId = "conflict", Address = "TST-TK-4", Steps = [], Mend = "x" },
            new TaskSentBack { TaskId = "one", Note = "First.", By = "ann" },
            new TaskMerged { TaskId = "early", Commit = "m2" },
            new TaskMerged { TaskId = "three", Commit = "m3" },
            new TaskMerged { TaskId = "conflict", Commit = "m4" },
            new TaskSentBack { TaskId = "three", Note = "Second.", By = "ann" },
        ];
        events = [.. events.Select((e, index) => e with { Seq = index + 1 })];
        var state = PlanState.Fold(events);

        Assert.Equal(["one", "three"], state.SentBack.Select(note => note.TaskId));
        Assert.True(Owner.Escalations(state, null, []).All(e => e.About == Escalations.Branch && Owner.RevisedKey(e.Key)));
        Assert.Equal(["branch:sent-back:one:8", "branch:sent-back:three:12"], Owner.Escalations(state, null, []).Select(e => e.Key));

        var rejected = state.Apply(new LandingRejected { Gate = "d", Commit = "m4", Tag = Tag, To = "l1", Seq = 13 });
        Assert.Equal(["one"], rejected.SentBack.Select(note => note.TaskId));

        var mended = state.Apply(new TaskDispatched { TaskId = "late", Address = "TST-TK-5", Steps = [], Seq = 13 }).Apply(new TaskMerged { TaskId = "late", Commit = "m5", Seq = 14 });
        Assert.Empty(mended.SentBack);
        Assert.Contains("- Task TST-TK-1 was sent back after it was merged by ann: First.", PlanSummary.Write(One, events, null, new PlanSpent(0, 0, 1000), new Dictionary<string, long>(), new Dictionary<string, IReadOnlyList<FrictionItem>>()));
    }
}
