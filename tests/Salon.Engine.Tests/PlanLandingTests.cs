using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanLandingTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n";
    private const string Process = "run the process tier";

    /// <summary>A check for landings only beside the two a task runs, and a landing that leaves <c>test</c> out.</summary>
    private static readonly SalonConfig WithProcess = DefaultConfig with
    {
        Checks = new Dictionary<string, string> { ["build"] = "echo ok", ["test"] = PassingTest, ["process"] = Process },
        LandingOnly = new HashSet<string> { "process" },
        Landing = ["build", "process"],
    };

    private static readonly SalonConfig Merging = DefaultConfig with { LandAs = SalonConfig.Merge };

    /// <param name="beside">A file committed before the plan is approved.</param>
    private static SimulatedTestRepo Approved(SalonConfig? config = null, string text = Text, (string Path, string Text)? beside = null)
    {
        var repo = new SimulatedTestRepo(config);
        repo.ConfigureUserName("test");
        if (beside is { } file)
        {
            repo.Write(file.Path, file.Text);
            repo.Commit($"Add {file.Path}");
        }

        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static (PlanScheduler Scheduler, TableCommandRunner Asked) Scheduler(SimulatedTestRepo repo, int process = 0)
    {
        var checks = new SimulatedChecks();
        checks.Table.Answers(Process, process, process == 0 ? "ok" : "2 tests failed");
        return (TestEngine.PlanScheduler(repo.Root, repo.Source, checks), checks.Table);
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static string Tip(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");

    private static string[] Next(PlanScheduler scheduler) => [.. scheduler.Next(Noon).Select(s => s.Step)];

    /// <summary>A task of the plan that passes and is merged. The first writes what the simulated <c>test</c> looks for.</summary>
    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(id == "t" ? Passing : Writes($"src/{id}.txt", "more"))))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    [Fact]
    public async Task At_a_gate_nothing_starts_and_the_landings_checks_are_run_once_and_the_gate_shown()
    {
        using var repo = Approved(WithProcess);
        var (scheduler, asked) = Scheduler(repo);
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        await Start(repo, "t", "TST-PL-1a");

        Assert.Empty(Next(scheduler));
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(Log(repo).State().Landing);

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Log(repo).State();
        Assert.Equal(new PlanLanding("b", Tip(repo)), state.Landing);
        Assert.Null(state.Escalation);
        Assert.Equal(["echo ok", Process], asked.CommandLines);
        Assert.Equal(0, repo.WorkingCopyCount());

        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Single(Log(repo).Read().OfType<LandingChecked>());
        Assert.Equal(2, asked.CommandLines.Count);
    }

    [Fact]
    public async Task A_plan_whose_last_gate_has_landed_is_not_compared_with_the_repositorys_branch_as_it_moves()
    {
        using var repo = Approved(text: "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        var (shower, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(shower));
        Assert.Null(await shower.CheckAsync(One));
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);
        Assert.Single(Log(repo).State().Landed);

        // A scheduler that has asked for nothing so far, as a server just started.
        var (scheduler, _) = Scheduler(repo);
        for (var i = 0; i < 3; i++)
        {
            MoveMain(repo, "notes.txt", $"moved {i}\n");
            Assert.Empty(Next(scheduler));
        }

        Assert.Equal(0, scheduler.Kept);
    }

    [Fact]
    public async Task A_landing_whose_checks_fail_shows_no_gate_and_is_an_escalation_about_the_branch_run_once_for_a_commit()
    {
        using var repo = Approved(WithProcess);
        var (scheduler, asked) = Scheduler(repo, process: 1);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));

        Assert.Null(await scheduler.CheckAsync(One));

        var state = Log(repo).State();
        Assert.Null(state.Landing);
        Assert.Equal(new BranchEscalation(Tip(repo), "", "process", "2 tests failed"), state.Escalation);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Single(Log(repo).Read().OfType<LandingChecked>());
        Assert.Equal(2, asked.CommandLines.Count);
    }

    [Fact]
    public async Task A_long_output_of_a_check_failed_for_a_landing_or_after_taking_in_is_recorded_with_its_start_and_end()
    {
        var said = $"the start{new string('x', 20_000)}the end";
        using var repo = Approved(WithProcess);
        var (scheduler, asked) = Scheduler(repo);
        asked.Answers(Process, 1, said);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));

        Assert.Null(await scheduler.CheckAsync(One));
        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");
        asked.Answers("echo ok", 1, said);
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));

        var landing = Assert.Single(Log(repo).Read().OfType<LandingChecked>());
        var tookIn = Log(repo).Read().OfType<BranchChecked>().Last();
        Assert.Equal(("process", CheckOutput.Kept(said)), (landing.Failed, landing.Output));
        Assert.Equal(("build", CheckOutput.Kept(said)), (tookIn.Failed, tookIn.Output));
        Assert.StartsWith("the start", landing.Output);
        Assert.EndsWith("the end", tookIn.Output);
    }

    [Fact]
    public async Task Before_a_gate_is_shown_the_repositorys_branch_is_taken_in_and_its_checks_leave_out_one_for_landings_only()
    {
        using var repo = Approved(WithProcess);
        var (scheduler, asked) = Scheduler(repo, process: 1);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var failed = Tip(repo);
        var (later, askedLater) = Scheduler(repo);

        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");
        Assert.Empty(Next(later));

        var took = Assert.Single(Log(repo).Read().OfType<BranchTookIn>());
        Assert.NotEqual(failed, took.Commit);
        Assert.Equal(took.Commit, Log(repo).State().Owed);
        Assert.Null(await later.CheckAsync(One));
        Assert.Equal(["echo ok"], askedLater.CommandLines);
        Assert.Null(Log(repo).State().Owed);
        Assert.Null(Log(repo).State().Landing);
        Assert.NotNull(Log(repo).State().LandingEscalation);

        Assert.Empty(Next(later));
        Assert.Equal([One], later.Owed(Noon));
        Assert.Null(await later.CheckAsync(One));

        var state = Log(repo).State();
        Assert.Equal(new PlanLanding("b", took.Commit), state.Landing);
        Assert.Null(state.Escalation);
        Assert.Equal(["echo ok", "echo ok", Process], askedLater.CommandLines);
        Assert.Equal(2, asked.CommandLines.Count);
    }

    [Fact]
    public async Task A_gate_waits_for_every_task_of_the_plan_to_end_before_its_checks_are_run()
    {
        using var repo = Approved();
        var (scheduler, _) = Scheduler(repo);
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["c"] });
        repo.Write("docs/salon/tasks/running/events.jsonl", "");
        await Start(repo, "t", "TST-PL-1a");

        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());

        Log(repo).Append(TimeProvider.System, _ => new TaskDropped { TaskId = "running", Reason = "declined" });

        Assert.Empty(Next(scheduler));
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", Tip(repo)), Log(repo).State().Landing);
    }

    [Fact]
    public async Task A_gate_shown_is_withdrawn_when_a_task_is_merged_and_shown_again_once_the_checks_pass_on_what_that_left()
    {
        using var repo = Approved();
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var shown = Log(repo).State().Landing!;

        await Start(repo, "u", "TST-PL-1c");

        Assert.Null(Log(repo).State().Landing);
        Assert.Empty(Next(scheduler));
        Assert.Equal([One], scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        var again = Log(repo).State().Landing!;
        Assert.Equal(("b", Tip(repo)), (again.Gate, again.Commit));
        Assert.NotEqual(shown.Commit, again.Commit);
    }

    [Fact]
    public async Task Checks_of_a_landing_are_not_run_for_a_commit_the_branch_has_left()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a");
        var was = Tip(repo);
        await Start(repo, "u", "TST-PL-1c");
        var branches = TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source);
        branches.Commands = new SimulatedChecks();

        await branches.CheckLandingAsync(Log(repo), "b", was);

        Assert.Empty(Log(repo).Read().OfType<LandingChecked>());

        await branches.CheckLandingAsync(Log(repo), "b", Tip(repo));

        Assert.Equal(new PlanLanding("b", Tip(repo)), Log(repo).State().Landing);
    }

    [Fact]
    public async Task A_gate_shown_stands_when_the_repositorys_branch_moves_and_nothing_is_taken_in_or_run()
    {
        using var repo = Approved();
        var (scheduler, asked) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var shown = Log(repo).State().Landing!;
        // With no landing named, the checks before a gate are those a task runs.
        Assert.Equal(["echo ok"], asked.CommandLines);
        Assert.Equal(["build", "test"], DefaultConfig.LandingChecks);
        var ran = asked.CommandLines.Count;

        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");

        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(shown, Log(repo).State().Landing);
        Assert.Equal(shown.Commit, Tip(repo));
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal(ran, asked.CommandLines.Count);
    }

    [Fact]
    public async Task A_gate_shown_is_withdrawn_when_the_checks_of_the_last_tasks_merge_then_fail()
    {
        using var repo = Approved();
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var shown = Log(repo).State().Landing!;

        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = shown.Commit, TaskId = "t", Failed = "test", Output = "late" });

        var state = Log(repo).State();
        Assert.Null(state.Landing);
        Assert.Equal("test", state.Escalation?.Check);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
    }

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    /// <summary>A plan whose first gate is shown, and the scheduler that showed it.</summary>
    private static async Task<(SimulatedTestRepo Repo, PlanScheduler Scheduler, PlanLanding Shown)> Shown(
        SalonConfig? config = null, string text = Text, (string Path, string Text)? beside = null)
    {
        var repo = Approved(config, text, beside);
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        return (repo, scheduler, Log(repo).State().Landing!);
    }

    private static void MoveMain(SimulatedTestRepo repo, string path = "notes.txt", string content = "moved\n")
    {
        repo.Write(path, content);
        repo.CommitPath(path, $"Change {path}");
    }

    private const string Choosing = "# A plan\n\n- [ ] [[a]] One.\n"
        + "- [ ] [[e]] {at b; choice} Which colour?\n  - a) (recommended) Red | warm | low\n  - b) Blue | cool | low\n  - Why: it is warm.\n"
        + "- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after e} Three.\n- [ ] [[d]] {after c; gate} Land.\n";

    /// <summary>A plan whose gate asks a colour, shown.</summary>
    private static async Task<(SimulatedTestRepo Repo, PlanScheduler Scheduler)> Asking(string plan = Choosing)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        return (repo, scheduler);
    }

    private static void Answer(SimulatedTestRepo repo, params string[] said) => PlanLandings.Answer(Source(repo), repo.Source, One, "e", said, TimeProvider.System);

    [Fact]
    public async Task A_gate_is_approved_only_once_its_choices_are_answered_and_the_answers_are_written_and_told()
    {
        var (repo, scheduler) = await Asking();
        using var _ = repo;

        var refused = Assert.Throws<SalonSetupException>(() => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source));
        Assert.Contains("TST-PL-1e (Which colour?)", refused.Message);
        Assert.Contains("no option c", Assert.Throws<SalonSetupException>(() => Answer(repo, "c")).Message);
        Answer(repo, "a");
        Answer(repo, "b", "a pale one");
        Assert.Empty(Next(scheduler));

        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        var document = repo.Show(repo.CheckedOutBranch()!, Document).ReplaceLineEndings("\n");
        Assert.Contains("- [x] [[e]] {at b; choice} Which colour?", document);
        var decided = document[document.IndexOf("\n## Decided\n\n", StringComparison.Ordinal)..].Replace("\n  ", " ");
        Assert.StartsWith("\n## Decided\n\n- **TST-PL-1e: Which colour?** Option b (test, ", decided);
        Assert.Contains("): \"Blue\". Leads to: cool. In words: \"a pale one\"", decided);
        Assert.Equal(["TST-PL-1c"], Next(scheduler));
        Assert.Contains("TST-PL-1e, Which colour?: option b, \"Blue\", in words \"a pale one\"", Owner.Events(Log(repo).State(), null, [], _ => []).Single(e => e.Key == "landed:b").Text);
    }

    [Fact]
    public async Task A_gate_sent_back_needs_no_answers_and_the_owner_is_told_those_given()
    {
        var (repo, _) = await Asking();
        using var _1 = repo;
        Answer(repo, "Neither, green.");

        PlanLandings.Revise(Source(repo), One, "Paint it.", TimeProvider.System);

        Assert.Contains("TST-PL-1e, Which colour?: \"Neither, green.\"", Owner.Events(Log(repo).State(), null, [], _ => []).Single(e => e.Key.StartsWith("branch:revise:", StringComparison.Ordinal)).Text);
    }

    [Fact]
    public async Task A_rejected_landings_answers_are_dropped_and_those_of_a_gate_landed_before_stay()
    {
        var (repo, scheduler) = await Asking(Choosing.Replace(
            "- [ ] [[d]]", "- [ ] [[f]] {at d; choice, unawaited} Which size?\n  - a) Small | neat | low\n  - b) Large | plain | low\n- [ ] [[d]]", StringComparison.Ordinal));
        using var _ = repo;
        Answer(repo, "a");
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);
        Assert.Equal(["TST-PL-1c"], Next(scheduler));
        await Start(repo, "u", "TST-PL-1c");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        PlanLandings.Answer(Source(repo), repo.Source, One, "f", ["b"], TimeProvider.System);

        PlanLandings.Reject(Source(repo), One, null, TimeProvider.System);

        Assert.Equal("e", Assert.Single(Log(repo).State().Answers).Choice.Step);
    }

    [Fact]
    public async Task An_approval_does_not_land_a_choice_changed_since_it_was_answered_and_the_gate_waits_again()
    {
        var (repo, scheduler) = await Asking();
        using var _ = repo;
        Answer(repo, "b");
        MoveMain(repo);
        var moved = repo.Head();
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);
        for (var round = 0; round < 2; round++)
        {
            Next(scheduler);
            Assert.Null(await scheduler.CheckAsync(One));
        }

        // What was taken in asks otherwise: the record of the gate as shown again is what says so.
        var shown = Log(repo).Read().OfType<GateQuoted>().Last();
        var asked = shown.Choices.Single();
        Log(repo).Append(TimeProvider.System, _ => shown with { Choices = [asked with { Options = [.. asked.Options.Select(o => o with { Label = $"{o.Label} now" })] }] });
        Next(scheduler);

        var state = Log(repo).State();
        Assert.Equal(new PlanLanding("b", Tip(repo)), state.Landing);
        Assert.Null(state.Approving);
        Assert.Equal("A choice at the gate had no answer.", Assert.Single(Log(repo).Read().OfType<LandingWithdrawn>()).Why);
        Assert.Empty(state.Landed);
        Assert.Equal(moved, repo.Head());
    }

    [Fact]
    public async Task Approving_a_landing_ticks_the_gate_and_merges_the_plans_branch_into_the_repositorys()
    {
        var (repo, scheduler, shown) = await Shown(Merging);
        using var _ = repo;
        var main = repo.CheckedOutBranch()!;
        Assert.Contains("src/ok.txt", File.ReadAllText(PlanLandings.DiffOf(Log(repo), "b")));
        var status = repo.Status();
        var before = repo.Head();

        var landed = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        var state = Log(repo).State();
        Assert.Equal((repo.Head(), null, false), (landed.Commit, landed.Held, landed.Waits));
        Assert.Equal(repo.Head(), Tip(repo));
        // The repository's branch is ahead by the task's address, so the landing is a merge, with nothing taken in first.
        var parents = Source(repo).Describe(repo.Head()).Parents;
        Assert.Equal(before, parents[0]);
        Assert.Equal([shown.Commit], Source(repo).Describe(parents[1]).Parents);
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal(main, repo.CheckedOutBranch());
        Assert.Contains("- [x] [[a]] {by TST-TK-1} One.", repo.Show(main, Document));
        Assert.Contains("- [x] [[b]] {after a; gate} Land.", repo.Show(main, Document));
        Assert.Contains("- [ ] [[c]] Three.", repo.Show(main, Document));
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")).Trim());
        Assert.Equal(status, repo.Status());
        Assert.Equal([new PlanLanding("b", repo.Head())], state.Landed);
        Assert.Null(state.Landing);
        Assert.Null(state.Approving);
        Assert.Equal(repo.Head(), state.Holds);
        var merged = Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal(("b", repo.Head()), (merged.Gate, merged.Commit));
        Assert.Equal(0, repo.WorkingCopyCount());

        Assert.Equal(["TST-PL-1c"], Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
    }

    [Fact]
    public async Task A_landing_is_approved_only_where_a_gate_is_shown_for_the_branch_as_it_stands()
    {
        using var repo = Approved();
        var (scheduler, _) = Scheduler(repo);

        Assert.Contains("No landing of TST-PL-1 waits", Assert.Throws<SalonSetupException>(() => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source)).Message);
        Assert.Contains("not approved", Assert.Throws<SalonSetupException>(() => PlanLandings.Approve(Source(repo), new Address("TST", "PL", 2), TimeProvider.System, repo.Source)).Message);

        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        await Start(repo, "u", "TST-PL-1c");

        Assert.Throws<SalonSetupException>(() => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source));
        Assert.Empty(Log(repo).Read().OfType<LandingApproved>());
    }

    [Fact]
    public async Task Approving_after_the_repositorys_branch_moved_takes_it_in_runs_the_checks_and_lands_without_asking_again()
    {
        var (repo, scheduler, shown) = await Shown(WithProcess);
        using var _ = repo;
        MoveMain(repo);
        var moved = repo.Head();

        var landed = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Equal((null, null, true), (landed.Commit, landed.Held, landed.Waits));
        Assert.Equal(shown, Log(repo).State().Approving);
        Assert.Equal(moved, repo.Head());
        Assert.Equal(shown.Commit, Tip(repo));

        Assert.Empty(Next(scheduler));
        var took = Assert.Single(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal(moved, repo.Head());
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", took.Commit), Log(repo).State().Landing);
        Assert.Equal(moved, repo.Head());

        Assert.Empty(Next(scheduler));

        var state = Log(repo).State();
        Assert.Equal([new PlanLanding("b", repo.Head())], state.Landed);
        Assert.Null(state.Approving);
        // One commit on the repository's branch, of the ticked gate on what was taken in and checked.
        var landing = Assert.Single(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal([moved], Source(repo).Describe(repo.Head()).Parents);
        Assert.Equal([took.Commit], Source(repo).Describe(landing.Stretch!).Parents);
        Assert.Equal(landing.Join, Tip(repo));
        Assert.Equal("moved", File.ReadAllText(Path.Combine(repo.Root, "notes.txt")).Trim());
        Assert.Equal("pass", File.ReadAllText(Path.Combine(repo.Root, "src", "ok.txt")).Trim());
        Assert.Contains("- [x] [[b]]", repo.Show(repo.CheckedOutBranch()!, Document));
        Assert.Single(Log(repo).Read().OfType<LandingApproved>());
        Assert.Equal(["TST-PL-1c"], Next(scheduler));
    }

    [Fact]
    public async Task An_approved_landing_whose_checks_fail_once_the_repositorys_branch_is_taken_in_is_withdrawn_and_an_escalation()
    {
        var (repo, _, _) = await Shown(WithProcess);
        using var _1 = repo;
        MoveMain(repo);
        var moved = repo.Head();
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);
        var (failing, _) = Scheduler(repo, process: 1);

        Assert.Empty(Next(failing));
        Assert.Null(await failing.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", Tip(repo)), Log(repo).State().Approving);
        Assert.Empty(Next(failing));
        Assert.Null(await failing.CheckAsync(One));

        var state = Log(repo).State();
        Assert.Null(state.Approving);
        Assert.Null(state.Landing);
        Assert.Equal("process", state.Escalation?.Check);
        Assert.Empty(Next(failing));
        Assert.Equal(moved, repo.Head());
        Assert.Empty(state.Landed);
        Assert.Contains("- [ ] [[b]]", repo.Show("tst/pl-1", Document));
        Assert.Throws<SalonSetupException>(() => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source));
    }

    [Fact]
    public async Task An_approved_landing_whose_branch_then_conflicts_with_the_repositorys_keeps_the_approval_and_a_mend_is_started()
    {
        var (repo, scheduler, _) = await Shown();
        using var _1 = repo;
        MoveMain(repo, "src/ok.txt", "the repository's\n");
        var moved = repo.Head();

        Assert.True(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Waits);
        var next = scheduler.Next(Noon);

        Assert.True(Assert.Single(next).Mend);
        var state = Log(repo).State();
        Assert.Equal(["src/ok.txt"], state.Conflict?.Paths);
        Assert.NotNull(state.Approving);
        Assert.Null(state.Landing);
        Assert.Equal(moved, repo.Head());
        Assert.Empty(state.Landed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task A_landing_that_would_overwrite_changes_in_the_checkout_is_approved_and_held_until_approved_again(string? landAs)
    {
        var (repo, scheduler, shown) = await Shown(DefaultConfig with { LandAs = landAs });
        using var _1 = repo;
        var was = repo.Head();
        repo.Write("src/ok.txt", "mine\n");

        var held = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Null(held.Commit);
        Assert.Contains("not merged", held.Held);
        Assert.False(held.Waits);
        Assert.Equal(shown, Log(repo).State().Approving);
        Assert.Equal((was, shown.Commit), (repo.Head(), Tip(repo)));
        Assert.Empty(Next(scheduler));
        Assert.Empty(Next(scheduler));
        Assert.Equal((was, shown.Commit), (repo.Head(), Tip(repo)));
        Assert.Empty(Log(repo).Read().OfType<LandingMerged>());
        Assert.Equal(0, repo.WorkingCopyCount());

        File.Delete(Path.Combine(repo.Root, "src", "ok.txt"));
        var landed = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Equal(repo.Head(), landed.Commit);
        Assert.Single(Log(repo).Read().OfType<LandingApproved>());
        Assert.Equal([new PlanLanding("b", repo.Head())], Log(repo).State().Landed);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task A_landing_is_merged_into_the_repositorys_branch_though_the_checkout_is_on_another(string? landAs)
    {
        var (repo, _, _) = await Shown(DefaultConfig with { LandAs = landAs });
        using var _1 = repo;
        var main = repo.CheckedOutBranch()!;
        repo.CreateBranch("elsewhere");
        repo.CheckOutBranch("elsewhere");
        var here = repo.Head();

        var landed = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Equal(Source(repo).ResolveBranch(main), landed.Commit);
        Assert.Equal(landAs == SalonConfig.Merge, Tip(repo) == landed.Commit);
        Assert.Equal(here, repo.Head());
        Assert.Contains("- [x] [[b]]", repo.Show(main, Document));
    }

    [Fact]
    public async Task A_landing_is_held_while_the_plans_branch_is_checked_out()
    {
        var (repo, _, shown) = await Shown();
        using var _1 = repo;
        var main = repo.CheckedOutBranch()!;
        var was = repo.Head();
        repo.CheckOutBranch("tst/pl-1");

        var held = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Contains("is checked out", held.Held);
        Assert.Equal((was, shown.Commit), (Source(repo).ResolveBranch(main), Tip(repo)));
    }

    [Fact]
    public async Task A_landing_merged_and_cut_off_before_it_was_recorded_is_found_and_recorded()
    {
        var (repo, scheduler, shown) = await Shown();
        using var _1 = repo;
        var source = Source(repo);
        Log(repo).Append(TimeProvider.System, _ => new LandingApproved { Gate = "b", Commit = shown.Commit });
        using var temp = new TempFolder();
        var copy = source.AddWorkingCopy(Path.Combine(temp.Path, "copy"), shown.Commit);
        File.WriteAllText(Path.Combine(copy.Folder, Document), Plans.Tick(One, repo.Show("tst/pl-1", Document), ["b"]));
        var ticked = source.CommitFile(copy, Document, TestMessages.Said("tick"));
        source.RemoveWorkingCopy(copy.Folder);
        Assert.Null(source.Merge(ticked, TestMessages.Said("land")));
        // A merge commit, the repository's branch being ahead by the task's address.
        var stands = repo.Head();

        Assert.Empty(Next(scheduler));
        Assert.Equal(stands, Tip(repo));
        Assert.Empty(Next(scheduler));

        var state = Log(repo).State();
        Assert.Equal([new PlanLanding("b", stands)], state.Landed);
        Assert.Null(state.Approving);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-1c"], Next(scheduler));
    }

    private const string Following = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n"
        + "- [ ] [[c]] {after b; human} Install it.\n- [ ] [[d]] {after c; human} Try the import.\n  - Tell: It ends before six.\n  - Due: 3\n";

    private static FollowUpRecord Record(SimulatedTestRepo repo, string at)
    {
        var address = new Address("TST", "FU", 1);
        return FollowUpRecord.Read(address, repo.Show(at, FollowUpRecord.PathOf(address)))!;
    }

    private static bool Recorded(SimulatedTestRepo repo, string branch, long number) =>
        Source(repo).ReadFileAt(Source(repo).ResolveBranch(branch), FollowUpRecord.PathOf(new Address("TST", "FU", number))) is not null;

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task A_landing_writes_one_record_of_a_follow_up_and_ticks_it_though_held_the_first_time(string? landAs)
    {
        var repo = Approved(DefaultConfig with { LandAs = landAs }, Following);
        using var _1 = repo;
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var main = repo.CheckedOutBranch()!;
        var approved = Log(repo).State().Landing!.Commit;
        repo.Write("src/ok.txt", "mine\n");

        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Held);
        Assert.False(Recorded(repo, main, 1));

        File.Delete(Path.Combine(repo.Root, "src", "ok.txt"));
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Commit);

        var record = Record(repo, main);
        Assert.Equal(("Try the import", One, "It ends before six.", 3), (record.Title, record.Follows, record.Judge, record.Days));
        Assert.Equal([approved], record.Commits);
        // It comes after c, which is not done.
        Assert.Contains("TST-PL-1c", record.Try);
        Assert.False(Recorded(repo, main, 2));
        var document = repo.Show(main, Document);
        Assert.Contains("- [x] [[d]]", document);
        Assert.Contains("- [ ] [[c]]", document);
        var source = Source(repo);
        var landed = TestEngine.Of<LandedWork>(repo.Source).In(source)(approved, source.ResolveBranch(main));
        Assert.True(landed);
    }

    [Fact]
    public async Task A_record_names_the_open_parts_and_waits_its_follow_up_still_comes_after()
    {
        const string Splitting = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n"
            + "- [ ] [[c]] {after b; human} Install it.\n  - [x] [[c.1]] {human} Here.\n  - [ ] [[c.2]] {human} There.\n"
            + "- [ ] [[e]] {after b, TST-PL-2a; human, dropped} Tell them.\n"
            + "- [ ] [[d]] {after c, e, TST-PL-2b; human} Try the import.\n  - Tell: It ends before six.\n";
        var (repo, _, _) = await Shown(text: Splitting,
            beside: ("docs/salon/plans/TST-PL-2-another.md", "# Another\n\n- [ ] [[a]] Elsewhere.\n- [ ] [[b]] {after a; gate} Land.\n"));
        using var _1 = repo;

        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Commit);

        var said = Record(repo, repo.CheckedOutBranch()!).Try;
        Assert.Contains("TST-PL-1c.2", said);
        Assert.DoesNotContain("TST-PL-1c.1", said);
        Assert.Contains("TST-PL-2b", said);
        // Only the dropped step waits on it, and that one is given up.
        Assert.DoesNotContain("TST-PL-2a", said);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task A_landing_with_a_follow_up_cut_off_before_it_was_recorded_is_recorded_with_one_record(string? landAs)
    {
        var (repo, scheduler, shown) = await Shown(DefaultConfig with { LandAs = landAs }, Following);
        using var _1 = repo;
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Commit);
        var main = repo.CheckedOutBranch()!;
        var head = repo.Head();
        File.WriteAllLines(Log(repo).File, File.ReadAllLines(Log(repo).File).Where(line => !line.Contains("\"landingMerged\"", StringComparison.Ordinal)).ToArray());
        repo.MoveBranch("tst/pl-1", shown.Commit);

        Assert.Empty(Next(scheduler));
        Assert.Empty(Next(scheduler));

        Assert.Single(Log(repo).State().Landed);
        Assert.Equal(head, repo.Head());
        Assert.True(Recorded(repo, main, 1));
        Assert.False(Recorded(repo, main, 2));
        Assert.Contains("- [x] [[d]]", repo.Show(main, Document));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task A_follow_ups_record_reaches_the_repositorys_branch_though_the_checkout_is_on_another(string? landAs)
    {
        var (repo, _, _) = await Shown(DefaultConfig with { LandAs = landAs }, Following);
        using var _1 = repo;
        var main = repo.CheckedOutBranch()!;
        repo.CreateBranch("elsewhere");
        repo.CheckOutBranch("elsewhere");

        var landed = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Equal(Source(repo).ResolveBranch(main), landed.Commit);
        Assert.True(Recorded(repo, main, 1));
        Assert.Contains("- [x] [[d]]", repo.Show(main, Document));
        Assert.False(Recorded(repo, "elsewhere", 1));
    }

    [Fact]
    public async Task A_landing_whose_catalogue_could_not_be_committed_keeps_its_record_and_says_so()
    {
        var (repo, _, _) = await Shown(text: Following, beside: (".gitignore", "docs/salon/catalogue.json\n"));
        using var _1 = repo;

        var landed = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Contains(landed.NotTicked, said => said.Contains("was not committed", StringComparison.Ordinal));
        Assert.True(Recorded(repo, repo.CheckedOutBranch()!, 1));
    }

    [Fact]
    public async Task A_landing_over_a_catalogue_that_cannot_be_understood_is_held_until_it_is_mended()
    {
        var (repo, _, shown) = await Shown(text: Following);
        using var _1 = repo;
        var main = repo.CheckedOutBranch()!;
        var head = repo.Head();
        var catalogue = Path.Combine(repo.Root, Catalogue.RelativePath);
        var mended = File.ReadAllText(catalogue);
        File.WriteAllText(catalogue, "<<<<<<< HEAD\n");

        var held = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Contains("cannot be understood", held.Held);
        Assert.Equal(head, repo.Head());
        Assert.Equal(shown, Log(repo).State().Approving);

        File.WriteAllText(catalogue, mended);
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Commit);
        Assert.True(Recorded(repo, main, 1));
        Assert.False(Recorded(repo, main, 2));
    }

    [Fact]
    public async Task A_landing_the_catalogue_holds_up_does_not_stop_the_other_plans()
    {
        const string Other = "docs/salon/plans/TST-PL-2-another.md";
        var (repo, scheduler, _) = await Shown(text: Following, beside: (Other, "# Another\n\n- [ ] [[a]] Elsewhere.\n- [ ] [[b]] {after a; gate} Land.\n"));
        using var _1 = repo;
        // As an approval on the page leaves it where the place in the queue is not yet the plan's: the look merges it.
        Log(repo).Append(TimeProvider.System, state => new LandingApproved { Gate = state.Landing!.Gate, Commit = state.Landing.Commit });
        PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**", "tests/**"], TimeProvider.System);
        File.WriteAllText(Path.Combine(repo.Root, Catalogue.RelativePath), "<<<<<<< HEAD\n");

        Assert.Equal(["TST-PL-2a"], Next(scheduler));
        Assert.NotNull(Log(repo).State().Approving);
    }

    [Fact]
    public async Task A_reverted_landing_leaves_no_record_and_its_follow_up_unticked()
    {
        var repo = Approved(text: Following);
        using var _1 = repo;
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var main = repo.CheckedOutBranch()!;
        repo.Write("src/ok.txt", "mine\n");
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Held);
        File.Delete(Path.Combine(repo.Root, "src", "ok.txt"));

        PlanLandings.Reject(Source(repo), One, null, TimeProvider.System);
        Assert.Empty(Next(scheduler));

        Assert.False(Recorded(repo, main, 1));
        Assert.False(Recorded(repo, "tst/pl-1", 1));
        Assert.Contains("- [ ] [[d]]", repo.Show(main, Document));
        Assert.Contains("- [ ] [[d]]", repo.Show("tst/pl-1", Document));
    }

    [Fact]
    public async Task A_plan_whose_only_open_step_is_a_follow_up_is_moved_to_done_by_the_landing()
    {
        var repo = Approved(text: "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b; human} Try it.\n  - Tell: It starts.\n");
        using var _1 = repo;
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));

        var landed = PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);

        Assert.Empty(landed.NotFinished);
        var main = repo.CheckedOutBranch()!;
        Assert.True(Recorded(repo, main, 1));
        Assert.Contains("- [x] [[c]]", repo.Show(main, Document.Replace("plans/", "plans/done/")));
    }

    [Fact]
    public async Task A_plan_approved_before_follow_ups_lands_with_its_human_step_open_and_no_record()
    {
        const string Old = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b; human} Try it.\n";
        var repo = new SimulatedTestRepo();
        using var _1 = repo;
        repo.ConfigureUserName("test");
        repo.Write(Document, Old);
        repo.CommitPath(Document, "A plan");
        TestPlanCalls.ApprovedBeforeFollowUps(repo, One, 100_000);
        var (scheduler, _) = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));

        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Commit);

        var main = repo.CheckedOutBranch()!;
        Assert.False(Recorded(repo, main, 1));
        Assert.Contains("- [ ] [[c]]", repo.Show(main, Document));
    }

    private static string CommitOnPlan(SimulatedTestRepo repo)
    {
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("src/by-hand.txt", "unseen\n");
        repo.CommitPath("src/by-hand.txt", "By hand");
        var commit = repo.Head();
        repo.CheckOutBranch(main);
        return commit;
    }

    [Fact]
    public async Task An_approval_does_not_outlive_a_commit_made_by_hand_on_the_plans_branch()
    {
        var (repo, scheduler, shown) = await Shown();
        using var _1 = repo;
        var was = repo.Head();
        repo.Write("src/ok.txt", "mine\n");
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Held);
        File.Delete(Path.Combine(repo.Root, "src", "ok.txt"));
        var byHand = CommitOnPlan(repo);

        Assert.Empty(Next(scheduler));

        var state = Log(repo).State();
        Assert.Null(state.Approving);
        Assert.Null(state.Landing);
        var withdrawn = Assert.Single(Log(repo).Read().OfType<LandingWithdrawn>());
        Assert.Equal(("b", "The plan's branch was changed by hand after the approval."), (withdrawn.Gate, withdrawn.Why));
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("b", byHand), Log(repo).State().Landing);
        Assert.Empty(Next(scheduler));
        Assert.Equal((was, byHand), (repo.Head(), Tip(repo)));
        Assert.Empty(Log(repo).State().Landed);
    }

    [Fact]
    public async Task An_approval_that_waits_on_a_taking_in_is_withdrawn_when_the_plans_branch_was_moved_by_hand()
    {
        var (repo, scheduler, _) = await Shown();
        using var _1 = repo;
        MoveMain(repo);
        var moved = repo.Head();
        Assert.True(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Waits);
        var byHand = CommitOnPlan(repo);

        Assert.Empty(Next(scheduler));

        Assert.Null(Log(repo).State().Approving);
        Assert.Equal("The plan's branch was changed by hand after the approval.", Assert.Single(Log(repo).Read().OfType<LandingWithdrawn>()).Why);
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal((moved, byHand), (repo.Head(), Tip(repo)));

        var held = PlanLandings.Land(Source(repo), Log(repo), TimeProvider.System, repo.Source);
        Assert.Equal((null, null, true), (held.Commit, held.Held, held.Waits));
        Assert.Equal(moved, repo.Head());
    }

    [Fact]
    public async Task An_approved_landing_is_withdrawn_when_the_checks_of_the_taking_in_fail()
    {
        var (repo, scheduler, _) = await Shown();
        using var _1 = repo;
        MoveMain(repo);
        var moved = repo.Head();
        Assert.True(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Waits);
        Assert.Empty(Next(scheduler));
        var took = Assert.Single(Log(repo).Read().OfType<BranchTookIn>());
        Log(repo).Append(TimeProvider.System, _ => new BranchChecked { Commit = took.Commit, Failed = "test", Output = "boom" });

        Assert.Empty(Next(scheduler));

        var state = Log(repo).State();
        Assert.Null(state.Approving);
        Assert.Null(state.Landing);
        Assert.Equal("test", state.Escalation?.Check);
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Equal(moved, repo.Head());
    }

    [Fact]
    public async Task Taking_in_withdraws_an_approval_for_a_commit_the_plans_branch_has_left()
    {
        var (repo, _, _) = await Shown();
        using var _1 = repo;
        MoveMain(repo);
        Assert.True(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Waits);
        var byHand = CommitOnPlan(repo);

        Assert.Null(TestEngine.Branches(Source(repo), repo.Source).TakeIn(Log(repo)));

        Assert.Null(Log(repo).State().Approving);
        Assert.Equal("The plan's branch was changed by hand after the approval.", Assert.Single(Log(repo).Read().OfType<LandingWithdrawn>()).Why);
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal(byHand, Tip(repo));
    }

    [Fact]
    public async Task An_approval_is_withdrawn_when_its_gate_was_ticked_by_hand_and_not_landed()
    {
        var (repo, scheduler, shown) = await Shown();
        using var _1 = repo;
        var was = repo.Head();
        repo.Write("src/ok.txt", "mine\n");
        Assert.NotNull(PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source).Held);
        File.Delete(Path.Combine(repo.Root, "src", "ok.txt"));
        var main = repo.CheckedOutBranch()!;
        repo.CheckOutBranch("tst/pl-1");
        repo.Write(Document, Plans.Tick(One, repo.Show("tst/pl-1", Document), ["b"]));
        repo.CommitPath(Document, "Ticked by hand");
        var ticked = repo.Head();
        repo.CheckOutBranch(main);

        Assert.Empty(Next(scheduler));

        Assert.Null(Log(repo).State().Approving);
        Assert.Equal("The gate was ticked on the plan's branch, and not by its landing.", Assert.Single(Log(repo).Read().OfType<LandingWithdrawn>()).Why);
        Assert.Empty(Log(repo).State().Landed);
        Assert.Equal(was, repo.Head());
        Assert.Equal(ticked, Tip(repo));
        Assert.NotEqual(shown.Commit, ticked);
    }

    private static readonly Address Two = new("TST", "PL", 2);

    [Fact]
    public async Task A_step_after_another_plans_step_starts_once_that_landing_is_merged_and_its_own_branch_has_taken_it_in()
    {
        const string other = "docs/salon/plans/TST-PL-2-another.md";
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(other, "# Another\n\n- [x] [[z]] Done before.\n- [ ] [[a]] First.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] More.\n- [ ] [[d]] {gate} Land.\n");
        repo.CommitPath(other, "Another plan");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] {after TST-PL-2a} Build on it.\n- [ ] [[b]] {after TST-PL-2} After all of it.\n- [ ] [[c]] {after TST-PL-2z} After what was done.\n- [ ] [[d]] {gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**", "tests/**"], TimeProvider.System);
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var (scheduler, _) = Scheduler(repo);

        Assert.Equal(["TST-PL-2a", "TST-PL-2c", "TST-PL-1c"], Next(scheduler));

        await Start(repo, "t", "TST-PL-2a");
        Assert.Equal(["TST-PL-1c"], Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(Two));
        Assert.NotNull(new PlanLog(repo.Root, Two).State().Landing);
        Assert.Equal(["TST-PL-1c"], Next(scheduler));
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());

        Assert.NotNull(PlanLandings.Approve(Source(repo), Two, TimeProvider.System, repo.Source).Commit);

        Assert.Equal(["TST-PL-2c"], Next(scheduler));
        var took = Assert.Single(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal(repo.Head(), took.From);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-2c", "TST-PL-1a", "TST-PL-1c"], Next(scheduler));
        Assert.Equal("pass", repo.Show("tst/pl-1", "src/ok.txt").Trim());

        await Start(repo, "u", "TST-PL-2c");
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(Two));
        Assert.NotNull(PlanLandings.Approve(Source(repo), Two, TimeProvider.System, repo.Source).Commit);

        Assert.Empty(Next(scheduler));
        Assert.Equal(2, Log(repo).Read().OfType<BranchTookIn>().Count());
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-1a", "TST-PL-1b", "TST-PL-1c"], Next(scheduler));
    }

    [Fact]
    public void A_plan_with_a_step_after_a_drafted_plan_is_approved_and_that_step_is_not_started()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Catalogue.RelativePath, "{\"prefix\":\"TST\",\"next\":{\"PL\":3}}\n");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] {after TST-PL-2a} Build on the draft.\n- [ ] [[b]] {after TST-PL-2} After all of it.\n- [ ] [[c]] Free.\n- [ ] [[d]] {gate} Land.\n");
        repo.CommitPath(Document, "A plan");

        Assert.Equal([new Address("TST", "PL", 2)], DraftedPlans.Read(repo.Root, () => null));
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var (scheduler, _) = Scheduler(repo);

        Assert.True(Log(repo).State().Approved);
        Assert.Equal(["TST-PL-1c"], Next(scheduler));
    }

    [Fact]
    public void A_minted_plan_address_is_still_a_draft_after_the_catalogue_file_is_put_back_to_a_lower_number()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var catalogue = new Catalogue(repo.Root, "TST", repo.Source);
        Address[] minted = [catalogue.Mint(Addresses.Plan), catalogue.Mint(Addresses.Plan), catalogue.Mint(Addresses.Plan)];

        repo.Write(Catalogue.RelativePath, "{\"prefix\":\"TST\",\"next\":{\"PL\":2}}\n");

        Assert.Equal(minted, DraftedPlans.Read(PlanLandings.Open(repo.Root, repo.Source)).OrderBy(a => a.Number));
    }

    [Fact]
    public async Task A_gate_after_another_plans_step_is_reached_once_that_landing_is_merged_and_taken_in()
    {
        const string other = "docs/salon/plans/TST-PL-2-another.md";
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(other, "# Another\n\n- [ ] [[a]] First.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(other, "Another plan");
        repo.Write(Document, "# A plan\n\n- [x] [[z]] Done before.\n- [ ] [[a]] {after z, TST-PL-2a; gate} Land.\n- [ ] [[b]] More.\n- [ ] [[c]] {gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**", "tests/**"], TimeProvider.System);
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var (scheduler, _) = Scheduler(repo);

        Assert.Equal(["TST-PL-2a", "TST-PL-1b"], Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));

        await Start(repo, "t", "TST-PL-2a");
        Assert.Equal(["TST-PL-1b"], Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(Two));
        Assert.Equal(["TST-PL-1b"], Next(scheduler));
        Assert.NotNull(PlanLandings.Approve(Source(repo), Two, TimeProvider.System, repo.Source).Commit);

        Assert.Empty(Next(scheduler));
        Assert.Single(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(new PlanLanding("a", Tip(repo)), Log(repo).State().Landing);
    }
}
