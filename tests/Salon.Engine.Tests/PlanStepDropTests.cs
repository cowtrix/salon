using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanStepDropTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[f]] {after a} Work.\n- [ ] [[b]] {after f; gate} Land.\n- [ ] [[c]] {after b; human} Look.\n- [ ] [[d]] {after c; human} Say.\n- [ ] [[h]] {human} Try.\n";

    private static SimulatedTestRepo Approved(string text = Text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        TestPlanCalls.ApprovedBeforeFollowUps(repo, One);
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static IRepository Repository(SimulatedTestRepo repo) => PlanLandings.Open(repo.Root, repo.Source);

    private static string Tip(SimulatedTestRepo repo) => Repository(repo).ResolveBranch("tst/pl-1");

    private static void Mark(SimulatedTestRepo repo, string letter, Address? plan = null) =>
        PlanMarksDone.Mark(Repository(repo), repo.Source, plan ?? One, letter, PlanMarksDone.ByCommand, "seen", TimeProvider.System);

    private static void Fail(SimulatedTestRepo repo, string letter) =>
        PlanMarksDone.Fail(Repository(repo), repo.Source, One, letter, PlanMarksDone.ByCommand, "It broke.", TimeProvider.System);

    private static StepDropped Drop(SimulatedTestRepo repo, string letter, string note = "Not worth it.") =>
        PlanMarksDone.Drop(Repository(repo), repo.Source, One, letter, PlanMarksDone.ByCommand, note, TimeProvider.System);

    private static void FailAndDrop(SimulatedTestRepo repo, string letter)
    {
        Fail(repo, letter);
        Drop(repo, letter);
    }

    private static string Refused(SimulatedTestRepo repo, string letter, string note = "Not worth it.")
    {
        var (events, head, tip) = (Log(repo).Read().Count, repo.Head(), Tip(repo));
        var why = Assert.Throws<SalonSetupException>(() => Drop(repo, letter, note)).Message;
        Assert.Equal((events, head, tip), (Log(repo).Read().Count, repo.Head(), Tip(repo)));
        return why;
    }

    private static PlanDocument OnBranch(SimulatedTestRepo repo) => Plans.Read(One, Repository(repo).ReadFileAt(Tip(repo), Document)!);

    private static PlanDocument Ticked(SimulatedTestRepo repo)
    {
        var state = Log(repo).State();
        return HumanSteps.Ticked(OnBranch(repo), state, PlanMarksDone.OnInto(Repository(repo), One, state));
    }

    private static string[] Ready(SimulatedTestRepo repo) =>
        [.. PlanSchedule.Ready(Log(repo).State(), Ticked(repo), _ => false).Select(step => step.Letter)];

    /// <summary>Runs step f and the gate's checks, which leaves the landing at gate b shown.</summary>
    private static async Task ShowAsync(SimulatedTestRepo repo)
    {
        await repo.DriverWithChecks(new Salon.Providers.Fake.FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1f"] });
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Log(repo).State().Landing);
    }

    private static void Land(SimulatedTestRepo repo) =>
        Assert.NotNull(PlanLandings.Approve(Repository(repo), One, TimeProvider.System, repo.Source).Commit);

    [Fact]
    public void Only_a_step_that_failed_is_dropped_and_only_with_a_note()
    {
        using var repo = Approved();

        Assert.Contains("no failure", Refused(repo, "a"));
        Assert.Equal("TST-PL-1d comes after what is not done: TST-PL-1c.", Refused(repo, "d"));

        Fail(repo, "a");

        Assert.Contains("needs a note", Refused(repo, "a", "  "));
        var said = new StringWriter();
        Assert.NotEqual(0, TestEngine.PlanCheck(repo.Root, said, repo.Source).Drop("TST-PL-1a", ""));
        Assert.Contains("salon plan drop TST-PL-1a --note <text>", said.ToString());
    }

    [Fact]
    public async Task A_step_dropped_before_the_last_gate_is_marked_on_the_plans_branch_and_what_comes_after_it_runs()
    {
        using var repo = Approved();
        var head = repo.Head();
        Fail(repo, "a");

        var dropped = Drop(repo, "a");

        Assert.Equal(("tst/pl-1", Tip(repo), head), (dropped.Branch, dropped.Commit, repo.Head()));
        var written = OnBranch(repo);
        Assert.Equal((true, false), (written.Find("a")!.Dropped, written.Find("a")!.Ticked));
        // An older plan's step of the person's says nothing of how to tell, and the drop leaves no other problem.
        Assert.All(Plans.Check(written), problem => Assert.Equal(PlanProblemCode.NoTell, problem.Code));
        Assert.Contains("f", Ready(repo));
        await ShowAsync(repo);
    }

    [Fact]
    public async Task A_drop_after_the_last_gate_lets_the_next_step_go_and_the_last_one_finishes_the_plan()
    {
        using var repo = Approved();
        Mark(repo, "a");
        await ShowAsync(repo);
        Land(repo);
        var tip = Tip(repo);

        FailAndDrop(repo, "c");

        Assert.Equal(tip, Tip(repo));
        Assert.True(Ticked(repo).Find("c")!.Dropped);
        Mark(repo, "d");
        Fail(repo, "h");
        Assert.True(File.Exists(Path.Combine(repo.Root, Document)));

        Drop(repo, "h");

        Assert.False(File.Exists(Path.Combine(repo.Root, Document)));
        var finished = File.ReadAllText(Path.Combine(repo.Root, PlanFiles.Finished(Document)));
        Assert.All(Plans.Check(Plans.Read(One, finished)), problem => Assert.Equal(PlanProblemCode.NoTell, problem.Code));
    }

    [Fact]
    public void A_dropped_part_holds_neither_its_split_step_nor_what_waits_on_it()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] {human} Decide.\n  - [ ] [[a.1]] One.\n  - [ ] [[a.2]] Two.\n- [ ] [[f]] {after a} Work.\n- [ ] [[b]] {after f; gate} Land.\n");
        Mark(repo, "a.1");
        Fail(repo, "a.2");
        Assert.Contains("has parts", Refused(repo, "a"));

        Drop(repo, "a.2");

        Assert.Empty(Plans.Check(OnBranch(repo)));
        Assert.Contains("f", Ready(repo));
        var view = PlanView.Of(OnBranch(repo), Log(repo).State(), "A plan");
        Assert.Equal(PlanStepState.Done, view.Steps.Single(step => step.Letter == "a").State);
    }

    [Fact]
    public void A_tasks_split_step_whose_human_part_is_dropped_is_met()
    {
        var document = Plans.Read(One, "# A plan\n\n- [ ] [[a]] Work.\n  - [x] [[a.1]] One.\n  - [ ] [[a.2]] {dropped; human} Try.\n- [ ] [[b]] {after a; gate} Land.\n");

        Assert.Empty(Plans.Check(document));
        Assert.True(PlanSchedule.Done(PlanState.Initial, document, document.Find("a")!, _ => false));
    }

    [Fact]
    public async Task A_reverted_landing_takes_back_a_drop_made_since_the_last_landing()
    {
        using var repo = Approved();
        FailAndDrop(repo, "h");
        Mark(repo, "a");
        await ShowAsync(repo);

        PlanLandings.Reject(Repository(repo), One, null, TimeProvider.System);

        Assert.False(Ticked(repo).Find("h")!.Dropped);
    }

    [Fact]
    public async Task A_reverted_landing_takes_back_a_drop_though_a_change_was_approved_after_it()
    {
        using var repo = Approved();
        FailAndDrop(repo, "h");
        var (change, refusals) = PlanChanges.Propose(Repository(repo), One, "- [ ] [[f]] {after a} Work more.", null, 0, "More.", TimeProvider.System);
        Assert.Empty(refusals);
        PlanChanges.Approve(Repository(repo), One, change!.Number, TimeProvider.System);
        Mark(repo, "a");
        await ShowAsync(repo);

        PlanLandings.Reject(Repository(repo), One, null, TimeProvider.System);

        Mark(repo, "h");
        Assert.True(Ticked(repo).Find("h")!.Ticked);
    }

    [Fact]
    public async Task A_drop_on_the_plans_branch_takes_down_the_landing_shown_without_it()
    {
        using var repo = Approved();
        Mark(repo, "a");
        await ShowAsync(repo);

        FailAndDrop(repo, "h");

        Assert.Null(Log(repo).State().Landing);
    }

    [Fact]
    public void A_reverted_landing_keeps_a_drop_made_before_the_last_merged_landing()
    {
        var state = PlanState.Fold(
        [
            new StepDropped { Seq = 1, Step = "c", Branch = "main", From = "m0", Commit = "m1" },
            new LandingMerged { Seq = 2, Gate = "b", From = "m1", Commit = "m2" },
            new StepDropped { Seq = 3, Step = "d", Branch = "main", From = "m2", Commit = "m3" },
            new LandingRejected { Seq = 4, Gate = "f", Commit = "p1", Tag = "t", To = "m2" },
        ]);

        var document = HumanSteps.Ticked(Plans.Read(One, Text), state);

        Assert.Equal((true, false), (document.Find("c")!.Dropped, document.Find("d")!.Dropped));
    }

    [Fact]
    public async Task Another_plan_and_a_proposal_may_wait_on_a_dropped_step()
    {
        using var repo = Approved();
        FailAndDrop(repo, "a");
        await ShowAsync(repo);
        Land(repo);
        const string other = "docs/salon/plans/TST-PL-2-another.md";
        repo.Write(other, "# Another\n\n- [ ] [[a]] {after TST-PL-1a; human} Use.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(other, "Another plan");

        PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**"], TimeProvider.System);
        Mark(repo, "a", Two);

        // No gate waits on h, so the drop alone is what holds it.
        var waits = TestEngine.ProposalWaits(Path.Combine(repo.Root, ".git", "data"), "repo", repo.Root, repo.Source);
        Fail(repo, "h");
        Assert.NotEqual(AwaitedStanding.Done, waits.StateOf("TST-PL-1h").Standing);

        Drop(repo, "h");

        Assert.Equal(AwaitedStanding.Done, waits.StateOf("TST-PL-1h").Standing);
    }

    [Fact]
    public void A_wait_on_a_dropped_step_that_is_not_the_persons_is_still_refused()
    {
        var one = Plans.Read(One, "# A plan\n\n- [ ] [[a]] {dropped} Work.\n- [ ] [[b]] {after a; gate} Land.\n");
        var two = Plans.Read(Two, "# Another\n\n- [ ] [[a]] {after TST-PL-1a; gate} Land.\n");

        Assert.Contains(Plans.Check(one), problem => problem.Code == PlanProblemCode.DroppedStep);
        Assert.Contains(Plans.CheckTogether([one, two]).Problems, problem => problem is { Code: PlanProblemCode.DroppedStep, Plan: var plan } && plan == Two);
    }
}
