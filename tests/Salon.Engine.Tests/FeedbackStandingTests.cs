using Salon.Core;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A piece of feedback taken up reads as done once the work it names has landed.</summary>
public sealed class FeedbackStandingTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Unticked = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new();
    private readonly TempFolder _data = new();

    // One for the whole test, so that each reading has to see what was merged since the last.
    private readonly FeedbackStanding _standing;

    public FeedbackStandingTests()
    {
        _repo.ConfigureUserName("test");
        Store.NameReadingRepository(new ListedRepository("atlas", _repo.Root));
        _standing = Standing(_repo.Source);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private FeedbackStore Store => new(_data.Path, TimeProvider.System);

    private FeedbackStanding Standing(ISourceControl source) =>
        new(Store, new ReadingRepositoryFactory(source).Reader(), new LandedWork());

    private IRepository Repository() => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private long Give() => Store.Add(new FeedbackDraft(FeedbackKind.Friction, "words", "1.0")).Number;

    private long Take(string work)
    {
        var number = Give();
        Store.SetState(number, FeedbackState.TakenUp(work));
        return number;
    }

    /// <summary>The state each piece reads as now, oldest first.</summary>
    private FeedbackStatus[] Reads() =>
        [.. _standing.Of(Store.ReadAll()).Pieces.OrderBy(piece => piece.Number).Select(piece => piece.State.Status)];

    private void Approve()
    {
        _repo.Write(Document, Unticked);
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
    }

    /// <summary>A task with the id "t", of the steps given or of no plan, merged.</summary>
    private async Task Run(params string[] steps)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var started = await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = steps });
        if (started.Outcome == TaskOutcome.AwaitingGate)
        {
            await driver.DecideAsync("t", approve: true);
        }

        Assert.NotNull(TaskState.Fold(_repo.Events("t")).Merge?.Commit);
    }

    /// <summary>A plan's document with one step open, or none.</summary>
    private static string Plan(string step, bool done = false) =>
        $"# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [{(done ? "x" : " ")}] [[a]] {step}\n- [{(done ? "x" : " ")}] [[b]] {{after a; gate}} Land.\n";

    /// <summary>A task with the id "t" of the plan workflow, which writes or rewrites these documents, merged.</summary>
    private async Task Planned(string? rewrites = null, params string[] documents)
    {
        var attempt = new FakeAttempt();
        foreach (var document in documents)
        {
            attempt.Files[document] = Plan("One, as planned.");
        }

        var driver = _repo.DriverWithChecks(new FakeProvider(new FakeScript { Steps = { ["plan"] = [attempt] } }));
        await driver.StartAsync(Templates.Load(Plans.Workflow), new TaskOptions { TaskId = "t", Rewrites = rewrites });
        await driver.DecideAsync("t", approve: true);

        Assert.NotNull(TaskState.Fold(_repo.Events("t")).Merge?.Commit);
    }

    /// <summary>The one piece reads as taken up by the task, and names these plans beside it.</summary>
    private void Waits(params string[] plans)
    {
        var state = Assert.Single(_standing.Of(Store.ReadAll()).Pieces).State;
        Assert.Equal((FeedbackStatus.TakenUp, "TST-TK-1"), (state.Status, state.Work));
        Assert.Equal(plans, state.Plans);
    }

    private static void Unreadable(string log)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(log)!);
        // A line that names no kind of event.
        File.WriteAllText(log, "{}\n");
    }

    [Theory]
    [InlineData(true, FeedbackStatus.Done)]
    [InlineData(false, FeedbackStatus.TakenUp)]
    public async Task A_piece_reads_as_done_once_its_task_is_merged_and_never_where_the_task_was_declined(bool approved, FeedbackStatus reads)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "other" });
        Take("TST-TK-1");
        var byId = Take("other");
        Assert.Equal([FeedbackStatus.TakenUp, FeedbackStatus.TakenUp], Reads());

        await driver.DecideAsync("other", approve: approved);

        Assert.Equal([reads, reads], Reads());
        Assert.Equal(["TST-TK-1", "other"], _standing.Of(Store.ReadAll()).Pieces.OrderBy(piece => piece.Number).Select(piece => piece.State.Work));
        Assert.All(Store.List(), piece => Assert.Equal(FeedbackStatus.TakenUp, piece.State.Status));

        Store.SetState(byId, FeedbackState.Open);
        Assert.Equal([reads, FeedbackStatus.Open], Reads());
    }

    [Fact]
    public async Task A_plans_task_reads_as_done_on_the_plans_branch_and_still_once_a_squash_landed_it_and_the_branch_is_gone()
    {
        Approve();
        Take("TST-TK-1");
        Assert.Equal([FeedbackStatus.TakenUp], Reads());

        await Run("TST-PL-1a");
        Assert.Equal([FeedbackStatus.Done], Reads());

        SquashedLanding.Of(_repo, One, "b");
        _repo.DeleteBranch("tst/pl-1");
        // Logs that cannot be read, among those a squash is looked for in, beside the piece whose work is done.
        Unreadable(new PlanLog(_repo.Root, new Address("TST", "PL", 3)).File);
        // The merged task once more, its log damaged after the merge it records.
        var broken = Directory.CreateDirectory(Path.Combine(_repo.TasksDirectory, "broken")).FullName;
        File.Copy(Path.Combine(_repo.TasksDirectory, "t", "workflow.json"), Path.Combine(broken, "workflow.json"));
        File.Copy(Path.Combine(_repo.TasksDirectory, "t", "events.jsonl"), Path.Combine(broken, "events.jsonl"));
        // A line that names no kind of event.
        File.AppendAllText(Path.Combine(broken, "events.jsonl"), "{}\n");
        Take("TST-PL-3");
        Take("broken");

        Assert.Equal([FeedbackStatus.Done, FeedbackStatus.TakenUp, FeedbackStatus.TakenUp], Reads());
    }

    [Theory]
    [InlineData("TST-PL-1a")]
    // A task of no plan, merged into the plan's branch as that was checked out.
    [InlineData(null)]
    public async Task A_task_merged_only_into_a_plans_branch_reads_as_taken_up_once_the_plan_is_declined(string? step)
    {
        Approve();
        if (step is null)
        {
            _repo.CheckOutBranch("tst/pl-1");
        }

        await Run(step is null ? [] : [step]);
        _repo.CheckOutBranch("main");
        Take("t");
        Assert.Equal([FeedbackStatus.Done], Reads());

        PlanDeclines.Decline(Repository(), One, null, TimeProvider.System);

        Assert.Equal([FeedbackStatus.TakenUp], Reads());
    }

    [Fact]
    public async Task A_reverted_landing_reads_as_taken_up_again()
    {
        Approve();
        await Run("TST-PL-1a");
        Take("TST-TK-1");
        var scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks());
        Assert.Empty(scheduler.Next(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal([FeedbackStatus.Done], Reads());

        PlanLandings.Reject(Repository(), One, "Not this way.", TimeProvider.System);

        Assert.Equal([FeedbackStatus.TakenUp], Reads());
    }

    [Fact]
    public void A_plan_reads_as_done_once_no_step_of_it_is_open_on_its_branch_and_never_once_declined()
    {
        Approve();
        Take("TST-PL-1");
        Take("TST-PL-1a");
        Take("the thing we spoke of");
        Assert.Equal([FeedbackStatus.TakenUp, FeedbackStatus.TakenUp, FeedbackStatus.TakenUp], Reads());

        _repo.Write(Document, Unticked.Replace("[ ]", "[x]", StringComparison.Ordinal));
        _repo.CommitPath(Document, "Tick it");
        Assert.Equal([FeedbackStatus.Done, FeedbackStatus.TakenUp, FeedbackStatus.TakenUp], Reads());

        PlanDeclines.Decline(Repository(), One, null, TimeProvider.System);
        Assert.Equal([FeedbackStatus.TakenUp, FeedbackStatus.TakenUp, FeedbackStatus.TakenUp], Reads());
    }

    [Fact]
    public async Task A_piece_of_a_merged_planning_task_reads_as_done_only_while_its_plan_is_done()
    {
        await Planned(documents: Document);
        Take("TST-TK-1");
        Waits("TST-PL-1");

        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 100_000, ["src/**"], TimeProvider.System);
        Waits("TST-PL-1");

        _repo.Write(Document, Plan("One, as planned.", done: true));
        _repo.CommitPath(Document, "Tick it");
        Assert.Equal([FeedbackStatus.Done], Reads());

        PlanDeclines.Decline(Repository(), One, null, TimeProvider.System);
        Waits("TST-PL-1");
        Assert.Equal(FeedbackState.TakenUp("TST-TK-1"), Assert.Single(Store.List()).State);
    }

    [Fact]
    public async Task A_piece_of_a_task_that_rewrote_two_plans_reads_as_done_once_both_are()
    {
        const string Three = "docs/salon/plans/TST-PL-3-a-plan.md";
        const string Four = "docs/salon/plans/TST-PL-4-another.md";
        foreach (var document in new[] { Three, Four })
        {
            _repo.Write(document, Plan("One."));
            _repo.CommitPath(document, "A plan");
        }

        await Planned("TST-PL-3, TST-PL-4", Three, Four);
        Take("TST-TK-1");

        // A plan never approved has landed where its document is in done/.
        void Finish(string document)
        {
            _repo.Write(PlanFiles.Finished(document), Plan("One, as planned.", done: true));
            _repo.CommitPath(PlanFiles.Finished(document), "Finish it");
        }

        Finish(Three);
        Waits("TST-PL-3", "TST-PL-4");

        Finish(Four);
        Assert.Equal([FeedbackStatus.Done], Reads());
    }

    [Fact]
    public async Task A_piece_of_a_task_that_wrote_no_plan_reads_as_done_once_merged_whatever_the_checkout_holds()
    {
        // Given a plan's address as a task of the plan workflow is, and writing no document.
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Templates.Load("direct") with { Id = Plans.Workflow }, new TaskOptions { TaskId = "t" });
        await driver.DecideAsync("t", approve: true);
        Assert.Equal("TST-PL-1", TaskState.Fold(_repo.Events("t")).WritesPlan);
        Take("TST-TK-1");

        _repo.Write(Document, Unticked);

        Assert.Equal([FeedbackStatus.Done], Reads());
    }

    [Fact]
    public async Task The_desk_is_told_the_plan_beside_the_task_and_may_move_the_piece_to_it()
    {
        await Planned(documents: Document);
        Take("TST-TK-1");
        var tools = TestEngine.DeskRoom(_data.Path, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source)
            .Tools(TestEngine.Conversations());
        async Task<ToolCallResult> Call(string tool, params string[] select) => await tools.CallAsync(tool, select, CancellationToken.None);

        Assert.Contains("  > TST-PL-1", (await Call(Desk.ListFeedback, "", "taken up", "")).Text);
        Assert.Contains("  > TST-PL-1", (await Call(Desk.ReadFeedback, "1")).Text);
        var marked = await Call(Desk.MarkFeedback, "1", "taken up", "TST-PL-1", "");

        Assert.False(marked.Refused, marked.Text);
        Assert.Equal("TST-PL-1", Assert.Single(Store.List()).State.Work);
    }

    [Fact]
    public void Where_no_piece_is_taken_up_no_repository_is_opened()
    {
        Give();
        var recording = new RecordingSourceControl(_repo.Source);

        Standing(recording).Of(Store.ReadAll());

        Assert.Empty(recording.Calls);
    }

    [Fact]
    public async Task The_desk_is_told_such_a_piece_is_done_filters_it_so_and_may_not_move_it()
    {
        await Run();
        Take("TST-TK-1");
        var tools = TestEngine.DeskRoom(_data.Path, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source)
            .Tools(TestEngine.Conversations());
        async Task<ToolCallResult> Call(string tool, params string[] select) => await tools.CallAsync(tool, select, CancellationToken.None);

        Assert.Contains("Feedback 1: friction, done", (await Call(Desk.ListFeedback, "", "done", "")).Text);
        Assert.DoesNotContain("Feedback 1:", (await Call(Desk.ListFeedback, "", "taken up", "")).Text);
        Assert.Contains("done", (await Call(Desk.ReadFeedback, "1")).Text);
        var marked = await Call(Desk.MarkFeedback, "1", "set aside", "", "no longer wanted");

        Assert.True(marked.Refused);
        Assert.Contains("Feedback 1 is done.", marked.Text);
        Assert.Equal(FeedbackState.TakenUp("TST-TK-1"), Assert.Single(Store.List()).State);
    }
}
