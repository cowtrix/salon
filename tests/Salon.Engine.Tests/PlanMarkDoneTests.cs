using Salon.Core;
using Salon.Engine;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanMarkDoneTests
{
    private static readonly Address One = new("TST", "PL", 1);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[f]] Work.\n- [ ] [[a]] {human} Decide.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b; human} Look.\n- [ ] [[d]] {after c; human} Say.\n- [ ] [[e]] {dropped; human} Gone.\n";

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static StepMarkedDone Mark(SimulatedTestRepo repo, string letter) =>
        PlanMarksDone.Mark(PlanLandings.Open(repo.Root, repo.Source), repo.Source, One, letter, PlanMarksDone.ByCommand, "seen", TimeProvider.System);

    private static string Refused(SimulatedTestRepo repo, string letter)
    {
        var events = Log(repo).Read().Count;
        var why = Assert.Throws<SalonSetupException>(() => Mark(repo, letter)).Message;
        Assert.Equal(events, Log(repo).Read().Count);
        return why;
    }

    private static PlanView View(SimulatedTestRepo repo)
    {
        var repository = PlanLandings.Open(repo.Root, repo.Source);
        var state = Log(repo).State();
        var text = repository.ReadFileAt(repository.ResolveBranch("tst/pl-1"), Document)!;
        return PlanView.Of(Plans.Read(One, text), state, "A plan", onInto: PlanMarksDone.OnInto(repository, One, state));
    }

    private static async Task LandAsync(SimulatedTestRepo repo)
    {
        await repo.DriverWithChecks(new Salon.Providers.Fake.FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1f"] });
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(PlanLandings.Approve(PlanLandings.Open(repo.Root, repo.Source), One, TimeProvider.System, repo.Source).Commit);
    }

    [Fact]
    public async Task Plan_show_says_a_landed_plan_waits_on_the_person_and_plan_done_marks_the_step()
    {
        using var repo = Approved();
        Mark(repo, "a");
        await LandAsync(repo);
        var shown = new StringWriter();

        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        var code = TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Done("TST-PL-1c", "");

        Assert.Contains("The plan has landed, and is not finished: these wait on you.", shown.ToString());
        Assert.Contains("salon plan done TST-PL-1d", shown.ToString());
        Assert.Equal(0, code);
    }

    [Fact]
    public void Before_the_last_gate_a_mark_is_ticked_on_the_plans_branch_and_recorded()
    {
        using var repo = Approved();
        var head = repo.Head();

        var marked = Mark(repo, "a");

        Assert.Equal(("tst/pl-1", "test", "command", "seen"), (marked.Branch, marked.By, marked.How, marked.Note));
        Assert.Equal(head, repo.Head());
        var repository = PlanLandings.Open(repo.Root, repo.Source);
        Assert.Contains("- [x] [[a]]", repository.ReadFileAt(repository.ResolveBranch("tst/pl-1"), Document));
        Assert.Equal("a", Assert.Single(Log(repo).State().Marked).Letter);
        Assert.Equal("TST-PL-1a is done already.", Refused(repo, "a"));
    }

    [Fact]
    public void A_mark_is_refused_for_a_step_that_is_not_the_persons_is_dropped_or_comes_after_what_is_not_done()
    {
        using var repo = Approved();

        Assert.Equal("TST-PL-1b is not the person's to do.", Refused(repo, "b"));
        Assert.Equal("TST-PL-1e is dropped.", Refused(repo, "e"));
        Assert.Equal("TST-PL-1c comes after what is not done: TST-PL-1b.", Refused(repo, "c"));
        Assert.Equal("TST-PL-1z is no step of the approved plan.", Refused(repo, "z"));
    }

    [Fact]
    public async Task A_landed_plan_is_not_finished_until_its_last_human_step_is_marked_on_the_repositorys_branch()
    {
        using var repo = Approved();
        Mark(repo, "a");
        await LandAsync(repo);

        var view = View(repo);
        Assert.True(view is { Landed: true, Finished: false, Runs: false });
        Assert.Equal(["c", "d"], view.LeftToYou);
        Assert.True(view.Steps.Single(s => s.Letter == "c").YourTurn);
        Assert.False(view.Steps.Single(s => s.Letter == "d").YourTurn);

        var marked = Mark(repo, "c");

        Assert.NotEqual("tst/pl-1", marked.Branch);
        Assert.Equal(marked.Commit, repo.Head());
        Assert.Contains("- [x] [[c]]", File.ReadAllText(Path.Combine(repo.Root, Document)));
        Assert.True(View(repo).Steps.Single(s => s.Letter == "c").State == PlanStepState.Done);
        Mark(repo, "d");
        Assert.True(View(repo) is { Landed: true, Finished: true });
    }

    [Fact]
    public async Task After_the_landing_a_mark_is_refused_where_the_document_has_changes_not_committed()
    {
        using var repo = Approved();
        Mark(repo, "a");
        await LandAsync(repo);
        repo.Write(Document, File.ReadAllText(Path.Combine(repo.Root, Document)) + "\nBy hand.\n");

        Assert.StartsWith($"{Document} could not be ticked", Refused(repo, "c"));
        Assert.EndsWith("By hand.\n", File.ReadAllText(Path.Combine(repo.Root, Document)));
    }

    [Fact]
    public async Task A_landed_plan_whose_human_step_is_ticked_by_hand_on_the_repositorys_branch_is_finished()
    {
        using var repo = Approved();
        Mark(repo, "a");
        await LandAsync(repo);
        repo.Write(Document, Plans.Tick(One, File.ReadAllText(Path.Combine(repo.Root, Document)), ["c", "d"]));
        repo.CommitPath(Document, "Ticked by hand");

        Assert.True(View(repo).Finished);
    }
}
