using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanStepFailTests
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[f]] {after a} Work.\n- [ ] [[b]] {after f; gate} Land.\n- [ ] [[c]] {after b; human} Look.\n- [ ] [[d]] {after c; human} Say.\n- [ ] [[e]] {dropped; human} Gone.\n- [ ] [[h]] {human} Try.\n";

    private static SimulatedTestRepo Approved(string text = Text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Repository(SimulatedTestRepo repo) => PlanLandings.Open(repo.Root, repo.Source);

    private static string Tip(SimulatedTestRepo repo) => Repository(repo).ResolveBranch("tst/pl-1");

    private static void Mark(SimulatedTestRepo repo, string letter) =>
        PlanMarksDone.Mark(Repository(repo), repo.Source, One, letter, PlanMarksDone.ByCommand, "seen", TimeProvider.System);

    private static StepFailed Fail(SimulatedTestRepo repo, string letter, string note = "It broke.") =>
        PlanMarksDone.Fail(Repository(repo), repo.Source, One, letter, PlanMarksDone.ByCommand, note, TimeProvider.System);

    private static string Refused(SimulatedTestRepo repo, string letter, string note = "It broke.")
    {
        var events = Log(repo).Read().Count;
        var why = Assert.Throws<SalonSetupException>(() => Fail(repo, letter, note)).Message;
        Assert.Equal(events, Log(repo).Read().Count);
        return why;
    }

    private static PlanDocument Ticked(SimulatedTestRepo repo)
    {
        var repository = Repository(repo);
        var state = Log(repo).State();
        var text = repository.ReadFileAt(Tip(repo), Document)!;
        return HumanSteps.Ticked(Plans.Read(One, text), state, PlanMarksDone.OnInto(repository, One, state));
    }

    private static string[] Standing(SimulatedTestRepo repo) =>
        [.. HumanSteps.Standing(Ticked(repo), Log(repo).State()).Select(failure => $"{failure.Letter}: {failure.Note}")];

    private static string Show(SimulatedTestRepo repo)
    {
        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        return shown.ToString().ReplaceLineEndings("\n");
    }

    private static string Summary(SimulatedTestRepo repo) =>
        PlanSummary.Write(One, Log(repo).Read(), Ticked(repo), null, new Dictionary<string, long>(), new Dictionary<string, IReadOnlyList<FrictionItem>>());

    /// <summary>Runs step f and the gate's checks, which leaves the landing at gate b shown. Step a is marked first.</summary>
    private static async Task ShowAsync(SimulatedTestRepo repo)
    {
        Mark(repo, "a");
        await repo.DriverWithChecks(new Salon.Providers.Fake.FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1f"] });
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Log(repo).State().Landing);
    }

    private static async Task LandAsync(SimulatedTestRepo repo)
    {
        await ShowAsync(repo);
        Assert.NotNull(PlanLandings.Approve(Repository(repo), One, TimeProvider.System, repo.Source).Commit);
    }

    [Fact]
    public void A_failed_step_is_recorded_and_nothing_after_it_starts()
    {
        using var repo = Approved();
        var (head, tip) = (repo.Head(), Tip(repo));

        Fail(repo, "a", "  The list is empty.\n");

        Assert.Equal((head, tip), (repo.Head(), Tip(repo)));
        var read = Assert.Single(Log(repo).Read().OfType<StepFailed>());
        Assert.Equal(("a", "The list is empty.", "test", "command"), (read.Step, read.Note, read.By, read.How));
        Assert.Empty(TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks()).Next(DateTimeOffset.UtcNow));
        Assert.Contains("These failed.\n  TST-PL-1a Decide\n    failed by test: The list is empty.\n  salon plan done TST-PL-1a\n", Show(repo));
    }

    [Fact]
    public async Task A_gate_after_a_failed_step_is_not_checked_until_the_step_is_marked_done()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[b]] {after a; gate} Land.\n");
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        async Task<int> CheckedAsync()
        {
            scheduler.Next(DateTimeOffset.UtcNow);
            Assert.Null(await scheduler.CheckAsync(One));
            return Log(repo).Read().OfType<LandingChecked>().Count();
        }

        Fail(repo, "a");
        Assert.Equal(0, await CheckedAsync());

        Mark(repo, "a");
        Assert.Equal(1, await CheckedAsync());
    }

    [Fact]
    public async Task A_failure_leaves_a_shown_landing_shown()
    {
        using var repo = Approved();
        await ShowAsync(repo);
        var (head, tip, shown) = (repo.Head(), Tip(repo), Log(repo).State().Landing);

        Fail(repo, "h");

        Assert.Equal((head, tip, shown), (repo.Head(), Tip(repo), Log(repo).State().Landing));
    }

    [Fact]
    public void A_step_is_failed_only_where_it_could_be_marked_done_and_with_a_note()
    {
        using var repo = Approved();

        Assert.Equal("TST-PL-1b is not the person's to do.", Refused(repo, "b"));
        Assert.Equal("TST-PL-1e is dropped.", Refused(repo, "e"));
        Assert.Equal("TST-PL-1c comes after what is not done: TST-PL-1b.", Refused(repo, "c"));
        Assert.Equal("TST-PL-1z is no step of the approved plan.", Refused(repo, "z"));
        Assert.Equal("A failed step needs a note that says what did not work.", Refused(repo, "a", " \n "));
        Mark(repo, "a");
        Assert.Equal("TST-PL-1a is done already.", Refused(repo, "a"));
    }

    [Fact]
    public void Salon_plan_fail_without_a_note_says_how_to_write_it()
    {
        using var repo = Approved();
        var said = new StringWriter();

        var code = TestEngine.PlanCheck(repo.Root, said, repo.Source).Fail("TST-PL-1a", "");

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("salon plan fail TST-PL-1a --note <text>", said.ToString());
        Assert.Empty(Log(repo).Read().OfType<StepFailed>());
    }

    [Fact]
    public void A_step_failed_again_keeps_the_earlier_note_and_only_the_latest_stands()
    {
        using var repo = Approved();

        Fail(repo, "a", "First.");
        Fail(repo, "a", "Second.");

        Assert.Equal(["a: Second."], Standing(repo));
        Assert.Contains("    failed by test: First.\n    failed by test: Second.\n", Show(repo));
        var summary = Summary(repo);
        Assert.Contains("failed by test: First.", summary);
        Assert.True(summary.IndexOf("First.", StringComparison.Ordinal) < summary.IndexOf("Second.", StringComparison.Ordinal));

        Mark(repo, "a");

        Assert.Empty(Standing(repo));
        Assert.Contains("TST-PL-1a failed by test: Second.", Show(repo));
    }

    [Fact]
    public async Task A_landed_plan_with_a_failed_step_is_not_finished_and_lists_it_apart_from_what_waits()
    {
        using var repo = Approved();
        await LandAsync(repo);
        Mark(repo, "h");
        Fail(repo, "c");

        var shown = Show(repo);

        Assert.Contains("these wait on you.\n  TST-PL-1d Say\n  salon plan done TST-PL-1d\nThese failed.\n  TST-PL-1c Look\n    failed by test: It broke.\n  salon plan done TST-PL-1c\n", shown);
        Assert.Equal("TST-PL-1d comes after what is not done: TST-PL-1c.", Refused(repo, "d"));

        Assert.Equal(0, TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Done("TST-PL-1c", ""));
        Fail(repo, "d");

        Assert.Contains("The plan has landed, and is not finished: these failed.\n  TST-PL-1d Say\n", Show(repo));
        Assert.DoesNotContain("wait on you", Show(repo));
        Assert.True(File.Exists(Path.Combine(repo.Root, Document)));
    }

    [Fact]
    public async Task A_failed_step_ticked_by_hand_on_the_repositorys_branch_no_longer_stands()
    {
        using var repo = Approved();
        await LandAsync(repo);
        Fail(repo, "c");
        repo.Write(Document, Plans.Tick(One, File.ReadAllText(Path.Combine(repo.Root, Document)), ["c"]));
        repo.CommitPath(Document, "Ticked by hand");

        Assert.Empty(Standing(repo));
    }

    [Fact]
    public async Task A_reverted_landing_takes_back_a_failure_recorded_before_it_and_not_one_recorded_after()
    {
        using var repo = Approved();
        await ShowAsync(repo);
        Fail(repo, "h", "Before.");

        PlanLandings.Reject(Repository(repo), One, null, TimeProvider.System);

        Assert.Empty(Standing(repo));
        Assert.Contains("TST-PL-1h failed by test: Before. (taken back by a reverted landing)", Show(repo));

        Fail(repo, "h", "After.");

        Assert.Equal(["h: After."], Standing(repo));
    }

    [Fact]
    public void A_failed_step_dropped_by_an_approved_change_no_longer_stands()
    {
        var document = Plans.Read(One, Text);
        var approved = new ApprovedStep { Letter = "a" };
        var state = PlanState.Fold([new StepFailed { Seq = 1, Step = "a", Note = "It broke." }]) with { Steps = [approved] };
        var dropped = state with { Steps = [approved with { Dropped = true }] };

        Assert.Equal((1, 0), (HumanSteps.Standing(document, state).Count, HumanSteps.Standing(document, dropped).Count));
    }

    [Theory]
    [InlineData("- [ ] [[a]] {human} Try.\n", "- [ ] [[a]] {dropped; human} Try.\n", "a")]
    [InlineData("- [ ] [[a]] {human} Try.\n  - [ ] [[a.1]] One.\n  - [ ] [[a.2]] Two.\n", "- [ ] [[a]] {human} Try.\n  - [ ] [[a.1]] {dropped} One.\n  - [ ] [[a.2]] Two.\n", "a.1")]
    public void A_failed_step_dropped_in_the_document_alone_no_longer_stands(string written, string since, string letter)
    {
        var state = PlanState.Fold([new StepFailed { Seq = 1, Step = letter, Note = "It broke." }]) with { Steps = [new ApprovedStep { Letter = "a" }] };

        Assert.Equal((1, 0), (HumanSteps.Standing(Plans.Read(One, written), state).Count, HumanSteps.Standing(Plans.Read(One, since), state).Count));
    }

    [Fact]
    public void A_reverted_landing_leaves_a_failure_recorded_before_the_last_merged_landing()
    {
        var state = PlanState.Fold(
        [
            new StepFailed { Seq = 1, Step = "c", Note = "Kept." },
            new LandingMerged { Seq = 2, Gate = "b", From = "m0", Commit = "m1" },
            new StepFailed { Seq = 3, Step = "d", Note = "Taken back." },
            new LandingRejected { Seq = 4, Gate = "f", Commit = "p1", Tag = "t", To = "m1" },
        ]);

        Assert.Equal([("c", false), ("d", true)], state.Failures.Select(failure => (failure.Letter, failure.Reverted)));
    }
}
