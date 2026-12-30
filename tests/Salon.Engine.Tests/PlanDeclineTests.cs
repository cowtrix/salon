using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class PlanDeclineTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Other = "docs/salon/plans/TST-PL-2-another.md";
    private const string Tag = "salon/declined/tst/pl-1";

    private static SimulatedTestRepo Approved(string text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n")
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static PlanLog Log(SimulatedTestRepo repo, Address? plan = null) => new(repo.Root, plan ?? One);

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static string[] Next(PlanScheduler scheduler) => [.. scheduler.Next(Noon).Select(s => s.Step)];

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step, FakeAttempt? attempt = null) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt ?? Passing))).StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private const string Unapproved = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";
    private const string DeclinedDocument = "docs/salon/plans/declined/TST-PL-1-a-plan.md";

    private static SimulatedTestRepo Written(string other = "# Another\n\n- [ ] [[a]] First.\n- [ ] [[b]] {gate} Land.\n")
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Unapproved);
        repo.Write(Other, other);
        repo.Commit("Plans");
        return repo;
    }

    private static Task<PlanDeclineEnd> Decline(SimulatedTestRepo repo, string? reason = null, Func<string, string, Task<bool>>? end = null) =>
        PlanDeclines.DeclineAndEndAsync(Source(repo), One, reason, end ?? ((_, _) => Task.FromResult(true)), TimeProvider.System, repo.Source);

    private static Task<TaskResult> Rewrite(SimulatedTestRepo repo, string id) =>
        repo.DriverWithChecks(new FakeProvider(new FakeScript { Steps = { ["plan"] = [new FakeAttempt { Files = { [Document] = Unapproved.Replace("Three.", "Three, otherwise.") } }] } }))
            .StartAsync(Templates.Load(Plans.Workflow), new TaskOptions { TaskId = id, Rewrites = "TST-PL-1" });

    private static Task<TaskResult> Build(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = id, Builds = [step] });

    [Fact]
    public async Task A_plan_not_approved_is_declined_by_moving_its_document_in_one_commit_that_names_it_and_holds_the_reason()
    {
        using var repo = Written("# Another\n\n- [ ] [[a]] First.\n- [ ] [[b]] {after TST-PL-1} Second.\n- [ ] [[c]] {gate} Land.\n");
        var before = Source(repo).Head();
        Assert.DoesNotContain(Plans.CheckTogether(PlanFiles.Read(repo.Root)).Problems, p => p.Code == PlanProblemCode.DeclinedPlan);

        var done = await Decline(repo, " not wanted ");

        var head = Source(repo).Head();
        Assert.Equal(head, done.MovedCommit);
        Assert.Equal([before], Source(repo).Describe(head).Parents);
        Assert.True(Source(repo).Carries(head, new Salon.SourceControl.CommitMessage(Salon.SourceControl.CommitKind.Plan, "Declined: moved to plans/declined") { Plan = One, Body = "not wanted" }));
        Assert.False(File.Exists(Path.Combine(repo.Root, Document)));
        Assert.Equal(Unapproved, File.ReadAllText(Path.Combine(repo.Root, DeclinedDocument)));
        Assert.Null(done.SummaryCommit);
        Assert.Empty(done.Left);
        Assert.False(Directory.Exists(Path.Combine(repo.Root, PlanRuns.FolderOf(One))));
        var refused = Assert.Single(Plans.CheckTogether(PlanFiles.Read(repo.Root)).Problems, p => p.Code == PlanProblemCode.DeclinedPlan);
        Assert.Contains("Step b on line", refused.Message);
        Assert.Contains("comes after TST-PL-1, which was declined.", refused.Message);
    }

    /// <summary>What <c>salon plan check</c> says, and what the check of that name says in a task that writes no plan.</summary>
    private static (int Exit, string Said, bool Passed) Checked(SimulatedTestRepo repo)
    {
        var said = new StringWriter();
        var exit = TestEngine.PlanCheck(repo.Root, said, repo.Source).Run();
        var (passed, _) = Plans.Report(CurrentPlans.Marked(repo.Root, PlanFiles.Read(repo.Root)), writes: null);
        return (exit, said.ToString(), passed);
    }

    private static void Draft(SimulatedTestRepo repo, string text)
    {
        repo.Write(Other, text);
        repo.CommitPath(Other, "Another plan");
    }

    [Fact]
    public void A_draft_may_list_a_file_of_an_approved_plan_that_was_declined()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] One.\n  - Files: src/one.cs\n- [ ] [[b]] {gate} Land.\n");
        Draft(repo, "# Another\n\n- [ ] [[a]] First.\n  - Files: src/one.cs\n- [ ] [[b]] {gate} Land.\n");
        Assert.Equal(Program.Invalid, Checked(repo).Exit);

        PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);

        var (exit, said, passed) = Checked(repo);
        Assert.True(exit == Program.Ok, said);
        Assert.True(passed);
    }

    [Fact]
    public async Task A_draft_is_refused_a_wait_on_what_a_declined_plan_had_not_landed_and_not_on_what_it_had()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a");
        // Built and ticked on the branch before gate b lands, which takes the tick with it; no gate that landed carries c.
        await Start(repo, "u", "TST-PL-1c", Writes("src/three.txt", "three"));
        var scheduler = Scheduler(repo);
        Next(scheduler);
        Assert.Null(await scheduler.CheckAsync(One));
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);
        Assert.Contains("- [x] [[c]]", File.ReadAllText(Path.Combine(repo.Root, Document)));
        PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);
        Draft(repo, "# Another\n\n- [ ] [[a]] {after TST-PL-1a} On what landed.\n- [ ] [[b]] {after TST-PL-1c} On what did not.\n- [ ] [[c]] {gate} Land.\n");

        var (exit, said, passed) = Checked(repo);

        Assert.Equal(Program.Invalid, exit);
        Assert.False(passed);
        Assert.Contains("comes after TST-PL-1c, which was declined.", said);
        Assert.DoesNotContain("comes after TST-PL-1a", said);
        var refused = Assert.Throws<SalonSetupException>(() => PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**"], TimeProvider.System));
        Assert.Contains("comes after TST-PL-1c, which was declined.", refused.Message);
    }

    [Fact]
    public void An_approved_plan_that_waits_on_the_declined_one_is_refused_only_a_wait_that_a_change_adds()
    {
        using var repo = Approved();
        Draft(repo, "# Another\n\n- [ ] [[a]] {after TST-PL-1a} Build on it.\n- [ ] [[b]] Alone.\n- [ ] [[c]] {gate} Land.\n");
        PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**", "tests/**"], TimeProvider.System);

        PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);

        var (exit, said, passed) = Checked(repo);
        Assert.True(exit == Program.Ok, said);
        Assert.True(passed);
        var (_, added) = PlanChanges.Propose(Source(repo), Two, "- [ ] [[b]] {after TST-PL-1c} Alone.", null, 0, "More.", TimeProvider.System);
        Assert.Contains("comes after TST-PL-1c, which was declined.", Assert.Single(added));
        var (change, refusals) = PlanChanges.Propose(Source(repo), Two, "- [ ] [[b]] Alone, otherwise.", null, 0, "Reworded.", TimeProvider.System);
        Assert.Empty(refusals);
        Assert.NotNull(change);
    }

    [Fact]
    public async Task Declining_ends_the_tasks_that_rewrite_or_build_the_plan_and_no_task_of_another_plan()
    {
        using var repo = Written();
        await Rewrite(repo, "rewrites");
        await Build(repo, "builds", "TST-PL-1c");
        await Build(repo, "other", "TST-PL-2a");
        var ended = new List<(string Task, string Reason)>();

        await Decline(repo, null, (task, reason) =>
        {
            ended.Add((task, reason));
            return Task.FromResult(true);
        });

        Assert.Equal(["TST-TK-1", "TST-TK-2"], ended.Select(e => e.Task).Order());
        Assert.All(ended, e => Assert.Equal("Plan TST-PL-1 was declined.", e.Reason));
    }

    [Fact]
    public async Task An_approved_plans_unticked_step_that_comes_after_the_declined_plan_is_recorded_stranded()
    {
        using var repo = Written("# Another\n\n- [ ] [[a]] {after TST-PL-1a} Build on it.\n- [ ] [[b]] Alone.\n- [ ] [[c]] {gate} Land.\n");
        PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**", "tests/**"], TimeProvider.System);

        var done = await Decline(repo);

        var (plan, steps) = Assert.Single(done.Declined.Stranded);
        Assert.Equal(Two, plan);
        Assert.Equal(["a"], steps);
        Assert.Equal([new StrandedStep("a", "TST-PL-1")], Log(repo, Two).State().Stranded);
    }

    [Fact]
    public async Task Declining_again_ends_a_task_left_and_makes_no_second_commit()
    {
        using var repo = Written();
        await Build(repo, "builds", "TST-PL-1c");
        var first = await Decline(repo, "not wanted", (_, _) => Task.FromResult(false));
        Assert.Equal(["TST-TK-1"], first.Left);
        var head = Source(repo).Head();
        var ended = new List<string>();

        var again = await Decline(repo, "not wanted", (task, _) =>
        {
            ended.Add(task);
            return Task.FromResult(true);
        });

        Assert.Equal(["TST-TK-1"], ended);
        Assert.Empty(again.Left);
        Assert.Null(again.MovedCommit);
        Assert.Equal(head, Source(repo).Head());
    }

    [Fact]
    public async Task Declining_again_with_no_task_left_is_refused()
    {
        using var repo = Written();
        await Decline(repo);
        var head = Source(repo).Head();

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Decline(repo));

        Assert.Contains("TST-PL-1 is declined already.", refused.Message);
        Assert.Equal(head, Source(repo).Head());
    }

    [Theory]
    [InlineData("uncommitted", "has changes that are not committed")]
    [InlineData("detached", "is on no branch")]
    [InlineData("merging", "under way")]
    public async Task A_plan_is_not_declined_where_its_document_or_the_repository_is_not_ready(string state, string says)
    {
        using var repo = Written();
        await Build(repo, "builds", "TST-PL-1c");
        switch (state)
        {
            case "uncommitted":
                repo.Write(Document, Unapproved + "\nOne more word.\n");
                break;
            case "detached":
                repo.DetachHead();
                break;
            default:
                repo.MarkUnderWay("a merge");
                break;
        }

        var head = Source(repo).Head();
        var ended = new List<string>();

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Decline(repo, "no", (task, _) =>
        {
            ended.Add(task);
            return Task.FromResult(true);
        }));

        Assert.Contains(says, refused.Message);
        Assert.Equal(head, Source(repo).Head());
        Assert.True(File.Exists(Path.Combine(repo.Root, Document)));
        Assert.False(File.Exists(Path.Combine(repo.Root, DeclinedDocument)));
        Assert.Empty(ended);
    }

    [Fact]
    public async Task A_declined_plan_is_tagged_where_its_branch_stood_and_starts_takes_in_and_lands_nothing()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(Log(repo).State().Landing);
        var tip = Source(repo).ResolveBranch("tst/pl-1");

        var declined = PlanDeclines.Decline(Source(repo), One, " not wanted ", TimeProvider.System);

        Assert.Equal(Tag, declined.Tag);
        Assert.Empty(declined.Tasks);
        Assert.Empty(declined.Stranded);
        Assert.Equal([Tag], repo.Tags());
        Assert.Equal($"{Tag}-2", Source(repo).Tag(Tag, repo.Head()));
        var state = Log(repo).State();
        Assert.Equal(new PlanDecline("test", "not wanted", tip, Tag), state.Declined);
        Assert.Null(state.Landing);

        Assert.Contains("was declined", Assert.Throws<SalonSetupException>(() => PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source)).Message);
        Assert.Contains("was declined", (await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-1c"))).Message);
        Assert.Contains("was declined", Assert.Throws<SalonSetupException>(() => PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**"], TimeProvider.System)).Message);

        repo.Write("notes.txt", "moved\n");
        repo.CommitPath("notes.txt", "Change notes");
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        Assert.Null(TestEngine.Branches(Source(repo), repo.Source).TakeIn(Log(repo)));
        Assert.Empty(Log(repo).Read().OfType<BranchTookIn>());
        Assert.Equal(tip, Source(repo).ResolveBranch("tst/pl-1"));
    }

    [Fact]
    public void Declining_twice_records_and_tags_once_and_a_plan_not_approved_is_refused()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(scheduler));
        var start = PlanTasks.ForStart(Source(repo), ["TST-PL-1a"], "TST", repo.Source);
        var open = Log(repo).State();
        var document = Plans.Read(One, repo.Show("tst/pl-1", Document));
        Assert.Equal(2, PlanSchedule.Ready(open, document, _ => true).Count);

        PlanDeclines.Decline(Source(repo), One, "first", TimeProvider.System);
        var again = PlanDeclines.Decline(Source(repo), One, "second", TimeProvider.System);

        Assert.Empty(Next(scheduler));
        var state = Log(repo).State();
        Assert.Empty(PlanSchedule.Ready(state, document, _ => true));
        var atGate = Plans.Read(One, Plans.Tick(One, repo.Show("tst/pl-1", Document), ["a"]));
        Assert.Null(PlanSchedule.Reached(state, atGate, _ => true));
        Assert.NotNull(PlanSchedule.Reached(open, atGate, _ => true));
        Assert.False(state.LandingDue("b", "any"));
        Assert.True(open.LandingDue("b", "any"));
        Assert.Contains("was declined", Assert.Throws<SalonSetupException>(() => PlanTasks.Dispatch(state, start, "x", new Address("TST", "TK", 1))).Message);

        Assert.Equal(Tag, again.Tag);
        Assert.Equal("first", Assert.Single(Log(repo).Read().OfType<PlanDeclined>()).Reason);
        Assert.Equal([Tag], repo.Tags());
        Assert.Contains("not approved", Assert.Throws<SalonSetupException>(() => PlanDeclines.Decline(Source(repo), Two, null, TimeProvider.System)).Message);
    }

    [Fact]
    public async Task The_command_ends_each_task_of_the_plan_still_under_way_and_says_what_was_done()
    {
        using var repo = Approved();
        await Start(repo, "t", "TST-PL-1a");
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        var waiting = await driver.StartAsync(Direct, new TaskOptions { TaskId = "f", Steps = ["TST-PL-1c"] });
        Assert.Equal(TaskOutcome.Escalated, waiting.Outcome);
        var ended = new List<(string, string)>();
        var said = new StringWriter();

        var code = await TestEngine.PlanCheck(repo.Root, said, repo.Source).DeclineAsync("TST-PL-1", "not wanted", async (task, reason) =>
        {
            ended.Add((task, reason));
            return (await driver.GiveUpAsync(task, reason)).Declined;
        }, TestEngine.Counting(repo.Root, repo.Source));

        Assert.Equal(Program.Ok, code);
        Assert.Equal([("f", "Plan TST-PL-1 was declined.")], ended);
        Assert.Contains($"TST-PL-1 declined. Its branch as it stood is tagged {Tag}.", said.ToString());
        Assert.True(Assert.Single(Log(repo).State().Tasks, task => task.TaskId == "f").Dropped);
        Assert.Contains(repo.Events("f"), e => e is GivenUp { Reason: "Plan TST-PL-1 was declined." });
        Assert.Empty(PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System).Tasks);

        var shown = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        Assert.Contains("Declined by test: not wanted", shown.ToString());
        Assert.Contains(Tag, shown.ToString());
    }

    [Fact]
    public async Task A_task_cut_off_or_ended_untold_is_given_up_by_declining_and_not_asked_to_end()
    {
        using var repo = Approved();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "f", Steps = ["TST-PL-1c"] });
        await driver.GiveUpAsync("f");
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "f", Address = "TST-TK-8", Steps = ["c"] });
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "cut", Address = "TST-TK-9", Steps = ["a"] });

        var declined = PlanDeclines.Decline(Source(repo), One, null, TimeProvider.System);

        Assert.Empty(declined.Tasks);
        Assert.All(Log(repo).State().Tasks, task => Assert.True(task.Dropped));
    }

    [Fact]
    public async Task A_task_the_command_could_not_end_is_named_and_the_command_fails()
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "running", Address = "TST-TK-9", Steps = ["a"] });
        Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, "running"));
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "running", "events.jsonl"), "");
        var said = new StringWriter();

        var code = await TestEngine.PlanCheck(repo.Root, said, repo.Source).DeclineAsync("TST-PL-1", null, (_, _) => Task.FromResult(false), TestEngine.Counting(repo.Root, repo.Source));

        Assert.Equal(Program.SetupFailed, code);
        Assert.Contains("Not ended: running.", said.ToString());
        Assert.NotNull(Log(repo).State().Declined);
        Assert.Equal(Program.Invalid, await TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).DeclineAsync("TST-TK-1", null, (_, _) => Task.FromResult(true), TestEngine.Counting(repo.Root, repo.Source)));
    }

    [Theory]
    [InlineData(null, "TST-PL-2 was declined, so these steps cannot be met: a.")]
    [InlineData(StrandReason.Declined, "TST-PL-2 was declined, so these steps cannot be met: a.")]
    [InlineData(StrandReason.LandedWithoutLetter, "TST-PL-2 landed without the step they wait on, so these steps cannot be met: a.")]
    [InlineData(StrandReason.DraftEnded, "TST-PL-2 was drafted by a task that ended without landing it, so these steps cannot be met: a.")]
    public void The_plan_show_words_a_stranded_step_by_the_reason_recorded(StrandReason? reason, string line)
    {
        using var repo = Approved();
        Log(repo).Append(TimeProvider.System, _ => new StepsStranded { Steps = ["a"], After = "TST-PL-2", Reason = reason });

        var shown = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));

        Assert.Contains(line, shown.ToString());
    }

    [Fact]
    public async Task Each_other_plan_has_recorded_the_steps_that_waited_on_what_the_declined_plan_never_landed()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Other, "# Another\n\n- [x] [[z]] Done before.\n- [ ] [[a]] First.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] More.\n- [ ] [[d]] {gate} Land.\n");
        repo.CommitPath(Other, "Another plan");
        repo.Write(Document, "# A plan\n\n- [ ] [[a]] {after TST-PL-2a} Build on it.\n- [ ] [[b]] {after TST-PL-2} After all of it.\n- [ ] [[c]] {after TST-PL-2z} After what was done.\n- [ ] [[e]] {after TST-PL-2c} After more.\n- [ ] [[f]] Alone.\n- [ ] [[d]] {gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, Two, 1000, ["src/**", "tests/**"], TimeProvider.System);
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-2a");
        Next(scheduler);
        Assert.Null(await scheduler.CheckAsync(Two));
        Assert.NotNull(PlanLandings.Approve(Source(repo), Two, TimeProvider.System, repo.Source).Commit);

        var declined = PlanDeclines.Decline(Source(repo), Two, null, TimeProvider.System);

        var (plan, steps) = Assert.Single(declined.Stranded);
        Assert.Equal(One, plan);
        Assert.Equal(["b", "e"], steps);
        Assert.Equal([new StrandedStep("b", "TST-PL-2"), new StrandedStep("e", "TST-PL-2")], Log(repo).State().Stranded);
        Assert.Empty(Log(repo, Two).State().Stranded);

        Assert.Empty(PlanDeclines.Decline(Source(repo), Two, null, TimeProvider.System).Stranded);
        Assert.Single(Log(repo).Read().OfType<StepsStranded>());

        var shown = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        Assert.Contains("TST-PL-2 was declined, so these steps cannot be met: b, e.", shown.ToString());

        // What the declined plan landed is still held, and the rest of the other plan goes on.
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(["TST-PL-1a", "TST-PL-1c", "TST-PL-1f"], Next(scheduler));
    }
}
