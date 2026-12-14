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
