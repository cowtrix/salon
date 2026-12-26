using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Work that waits on a choice written away from a gate.</summary>
public class PlanChoiceWaitTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    // c waits on the colour itself, d through c, and f on nothing of it. The size is asked after nothing is done.
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n"
        + "- [ ] [[e]] {after a; choice} Which colour?\n  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n"
        + "- [ ] [[g]] {after d; choice} Which size?\n  - a) (recommended) Small | neat | low\n  - b) Large | plain | low\n  - Why: it is neat.\n"
        + "- [ ] [[c]] {after e} Paint.\n- [ ] [[d]] {after c} Dry.\n- [ ] [[f]] Sweep.\n- [ ] [[h]] {after g} Box.\n- [ ] [[b]] {after d, h, f; gate} Land.\n";

    private const string Colour = "Which colour?\n  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n";

    // The gate k lands the sweeping alone, so a landing can be rejected with the colour answered and nothing of it landed.
    private const string TwoGates = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[e]] {after a; choice} " + Colour
        + "- [ ] [[c]] {after e} Paint.\n- [ ] [[f]] Sweep.\n- [ ] [[k]] {after f; gate} Look.\n- [ ] [[b]] {after c; gate} Land.\n";

    // c comes after the gate k and not after the colour asked there; s comes after the colour.
    private const string AtGate = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[n]] {at k; choice} " + Colour
        + "- [ ] [[k]] {after a; gate} Look.\n- [ ] [[s]] {after n} Stain.\n- [ ] [[c]] {after k} Paint.\n- [ ] [[f]] Sweep.\n- [ ] [[b]] {after s, c, f; gate} Land.\n";

    private static SimulatedTestRepo Approved(string text = Text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static void Change(SimulatedTestRepo repo, string lines)
    {
        var (change, _) = PlanChanges.Propose(Source(repo), One, lines, null, 0, "Again.", TimeProvider.System);
        PlanChanges.Approve(Source(repo), One, change!.Number, TimeProvider.System);
    }

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private static string[] Next(PlanScheduler scheduler) => [.. scheduler.Next(Noon).Select(s => s.Step)];

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(id.StartsWith('t') ? Passing : Writes($"src/{id}.txt", "more"))))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static void Answer(SimulatedTestRepo repo, string choice, params string[] said) =>
        PlanLandings.Answer(Source(repo), repo.Source, One, choice, said, TimeProvider.System);

    private static string Refused(Action answer) => Assert.Throws<SalonSetupException>(answer).Message;

    private static string Shown(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        return output.ToString().ReplaceLineEndings("\n");
    }

    [Fact]
    public async Task What_waits_on_a_choice_starts_only_once_it_is_answered_and_is_told_that_answer_and_no_other()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Assert.Contains("not asked", Refused(() => Answer(repo, "e", "a")));
        Assert.Equal(["TST-PL-1a", "TST-PL-1f"], Next(scheduler));
        await Start(repo, "t", "TST-PL-1a");

        Assert.Equal(["TST-PL-1f"], Next(scheduler));
        Assert.Contains("Waits on you, the choice TST-PL-1e: Which colour?", Shown(repo));
        await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-1c"));
        var tip = Source(repo).ResolveBranch("tst/pl-1");

        Answer(repo, "e", "b", "a pale one");

        Assert.Equal(tip, Source(repo).ResolveBranch("tst/pl-1"));
        var started = scheduler.Next(Noon);
        Assert.Equal(["TST-PL-1c", "TST-PL-1f"], started.Select(s => s.Step));
        Assert.Contains("Answer: option b, \"Blue\", in words \"a pale one\"", started[0].Description);
        Assert.Contains("Do not guess", started[0].Description);
        Assert.DoesNotContain("Which size?", started[0].Description);
        Assert.DoesNotContain("Blue", started[1].Description);
        Assert.Contains(Owner.Events(State(repo), null, [], _ => []), told => told.Text.Contains("TST-PL-1e, Which colour?: option b", StringComparison.Ordinal));
    }

    [Fact]
    public async Task An_answer_changes_until_a_task_begins_on_a_step_that_waits_and_the_next_landing_writes_it()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Answer(repo, "e", "a");
        Answer(repo, "e", "b");
        await Start(repo, "u", "TST-PL-1c");

        Assert.Contains("has begun on a step that waits on TST-PL-1e", Refused(() => Answer(repo, "e", "a")));

        await Start(repo, "v", "TST-PL-1d");
        await Start(repo, "w", "TST-PL-1f");
        // The size holds its own step, and the gate with it.
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Answer(repo, "g", "a");
        var last = Assert.Single(scheduler.Next(Noon));
        Assert.Equal("TST-PL-1h", last.Step);
        Assert.Contains("Which size?", last.Description);
        // h comes after the size, and through it after the colour.
        Assert.Contains("Which colour?", last.Description);
        await Start(repo, "x", "TST-PL-1h");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));

        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        var document = repo.Show(repo.CheckedOutBranch()!, PlanFiles.Finished(Document)).ReplaceLineEndings("\n");
        Assert.Contains("- [x] [[e]] {after a; choice} Which colour?", document);
        Assert.Contains("- [x] [[g]] {after d; choice} Which size?", document);
        Assert.Contains("**TST-PL-1e: Which colour?** Option b", document);
        Assert.Contains("landed", Refused(() => Answer(repo, "e", "a")));
    }

    [Fact]
    public async Task The_page_is_given_what_a_choice_holds_and_whether_it_may_still_be_answered()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a");
        PlanChoiceView Colour() => PlanView.Of(Plans.Read(One, repo.Show("tst/pl-1", Document)), State(repo), "A plan").Choices.Single(c => c.Choice.Step == "e");

        Assert.Equal((null, true), (Colour().Answer, Colour().MayAnswer));
        Assert.Contains("c", Colour().Holds);
        Assert.DoesNotContain("f", Colour().Holds);

        Answer(repo, "e", "b");
        Assert.Equal(("b", true), (Colour().Answer?.Option, Colour().MayAnswer));

        await Start(repo, "u", "TST-PL-1c");
        Assert.False(Colour().MayAnswer);
    }

    [Fact]
    public async Task The_page_is_given_a_gates_choice_and_may_change_its_answer_until_the_landing_is_approved()
    {
        using var repo = Approved(AtGate);
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Next(scheduler);
        Assert.Null(await scheduler.CheckAsync(One));
        PlanChoiceView Colour() => Assert.Single(PlanView.Of(
            Plans.Read(One, repo.Show("tst/pl-1", Document)), State(repo), "A plan", tip: Source(repo).ResolveBranch("tst/pl-1")).Landing!.Choices);

        Assert.Equal(("n", null, true), (Colour().Choice.Step, Colour().Answer, Colour().MayAnswer));

        Answer(repo, "n", "b");
        Assert.Equal(("b", true), (Colour().Answer?.Option, Colour().MayAnswer));

        // The checkout's branch has moved, so the approval is recorded and nothing is merged yet.
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);
        Assert.Empty(State(repo).Landed);

        Assert.Equal(("b", false), (Colour().Answer?.Option, Colour().MayAnswer));
    }

    [Fact]
    public async Task A_rejected_landing_drops_the_answers_given_since_the_last_and_the_choice_is_asked_again()
    {
        using var repo = Approved(TwoGates);
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        await Start(repo, "w", "TST-PL-1f");
        Answer(repo, "e", "b");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));

        PlanLandings.Reject(Source(repo), One, null, TimeProvider.System);
        Change(repo, "");

        Assert.Equal(["TST-PL-1a", "TST-PL-1f"], Next(scheduler));
        // The branch was set back, so this task writes what the check looks for, as the first did.
        await Start(repo, "t2", "TST-PL-1a");
        Assert.Equal(["TST-PL-1f"], Next(scheduler));
        Assert.Contains("Waits on you, the choice TST-PL-1e", Shown(repo));
    }

    [Fact]
    public async Task An_answer_holds_nothing_up_to_date_while_its_choice_has_been_put_after_work_not_done()
    {
        using var repo = Approved(TwoGates);
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Answer(repo, "e", "b");

        Change(repo, "- [ ] [[e]] {after a, f; choice} " + Colour);

        Assert.Equal(["TST-PL-1f"], Next(scheduler));
        await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-1c"));
    }

    [Fact]
    public async Task A_step_after_a_gate_is_told_the_answer_to_the_choice_asked_there()
    {
        using var repo = Approved(AtGate);
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Answer(repo, "n", "b");
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        var started = scheduler.Next(Noon);

        Assert.Equal(["TST-PL-1s", "TST-PL-1c", "TST-PL-1f"], started.Select(s => s.Step));
        Assert.Contains("- TST-PL-1n: Which colour?", started[1].Description);
        Assert.Contains("\"Blue\"", started[1].Description);
        Assert.DoesNotContain("Which colour?", started[2].Description);
    }

    [Fact]
    public async Task A_step_after_another_plans_gate_waits_on_the_choice_asked_there()
    {
        using var repo = Approved(AtGate);
        const string Other = "docs/salon/plans/TST-PL-2-another.md";
        repo.Write(Other, "# Another\n\n- [ ] [[z]] {after TST-PL-1k} Frame.\n- [ ] [[y]] {after z; gate} Hang.\n");
        repo.CommitPath(Other, "Another plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 2), 1000, ["src/**", "tests/**"], TimeProvider.System);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-2z"));

        Assert.Contains("TST-PL-1n, a choice that has no answer", refused.Message);
    }

    [Fact]
    public async Task A_step_that_waits_on_another_plans_choice_is_told_its_answer_once_it_has_landed()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] One.\n- [ ] [[e]] {after a; choice} " + Colour
            + "- [ ] [[c]] {after e} Paint.\n- [ ] [[b]] {after c; gate} Land.\n");
        const string Other = "docs/salon/plans/TST-PL-2-another.md";
        repo.Write(Other, "# Another\n\n- [ ] [[z]] {after TST-PL-1c} Frame.\n- [ ] [[y]] {after z; gate} Hang.\n");
        repo.CommitPath(Other, "Another plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 2), 1000, ["src/**", "tests/**"], TimeProvider.System);
        var scheduler = Scheduler(repo);
        Assert.Contains("TST-PL-1e, a choice that has no answer", (await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-2z"))).Message);
        await Start(repo, "t", "TST-PL-1a");
        Answer(repo, "e", "b");
        await Start(repo, "v", "TST-PL-1c");
        // Plan 2's document was committed since, which plan 1's branch takes in before its gate is shown.
        for (var round = 0; round < 2; round++)
        {
            Next(scheduler);
            Assert.Null(await scheduler.CheckAsync(One));
        }

        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        // The other plan's branch takes the landing in, and is checked, before its step starts.
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(new Address("TST", "PL", 2)));
        var started = Assert.Single(scheduler.Next(Noon), s => s.Step == "TST-PL-2z");

        Assert.Contains("- TST-PL-1e: Which colour?", started.Description);
        Assert.Contains("\"Blue\"", started.Description);
        Assert.Contains("Do not guess", started.Description);
    }
}
