using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A Desk's proposal to mend a step the person failed, and what the person is asked meanwhile.</summary>
public sealed class StepMendTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[f]] {after a} Work.\n- [ ] [[b]] {after f; gate} Land.\n- [ ] [[c]] {after b; human} Look.\n";
    private const string Waits = "Waits on you: TST-PL-1";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    /// <summary>The repository's key on the machine's list, which <c>salon plan show</c> finds the Desk by.</summary>
    private string _key = "";

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private SimulatedTestRepo Approved(string plan = Plan)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        _key = new RepositoryList(_data.Path, repo.Source).Add(repo.Root).Key;
        return repo;
    }

    private static IRepository Repository(SimulatedTestRepo repo) => PlanLandings.Open(repo.Root, repo.Source);

    private static void Fail(SimulatedTestRepo repo, string letter, string note) =>
        PlanMarksDone.Fail(Repository(repo), repo.Source, One, letter, PlanMarksDone.ByCommand, note, TimeProvider.System);

    private static async Task LandAsync(SimulatedTestRepo repo, long tokens = 0)
    {
        PlanMarksDone.Mark(Repository(repo), repo.Source, One, "a", PlanMarksDone.ByCommand, "seen", TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing with { InputTokens = tokens })))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1f"] });
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(PlanLandings.Approve(Repository(repo), One, TimeProvider.System, repo.Source).Commit);
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, _key, repo.Root, repo.Source);

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private DeskRoom Room(SimulatedTestRepo repo) =>
        TestEngine.DeskRoom(_data.Path, _key, repo.Root, ["direct", "reviewed", "empty.json"], "model-a", sourceControl: repo.Source);

    private ConversationHost Host(params FakeReply[] replies) =>
        TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] }));

    private async Task<string> Propose(SimulatedTestRepo repo, string mends, string builds = "", string workflow = "direct")
    {
        var tools = Room(repo).Tools(Host());
        string[] select = ["Mend it", "Mend the fault", workflow, "0", "No task shares a file.", "src/**", "", builds, "", "", "", "", "", mends];
        return (await tools.CallAsync(Desk.ProposeTask, select, CancellationToken.None)).Text;
    }

    private async Task DeskTurn(SimulatedTestRepo repo, params FakeReply[] replies)
    {
        var room = Room(repo);
        var host = Host(replies);
        Assert.True(await host.RunTurnAsync(room.Settings, room.Tools(host), first: () => room.ReportTasks(host), wakes: room.EscalationDue));
    }

    private static FakeReply PassUp(string letter, string line) =>
        new() { When = "failed", ToolCalls = [new() { Tool = Escalations.Tool, Select = [$"TST-PL-1/failed-{letter}", line] }] };

    private void Decide(SimulatedTestRepo repo, string proposal, bool approved, string? task = null) =>
        Host().Record(Room(repo).Settings, new ProposalDecided { Id = proposal, Approved = approved, TaskId = task });

    private static Driver Driver(SimulatedTestRepo repo, FakeAttempt work) => repo.DriverWithChecks(new FakeProvider(Script(work)));

    private string Show(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), _data.Path));
        return output.ToString().ReplaceLineEndings("\n");
    }

    private FolderTaskFeed Feed(SimulatedTestRepo repo) => new(
        new FixedRepositories(new ListedRepository(_key, repo.Root)), NullLogger<FolderTaskFeed>.Instance, repo.Source,
        TestEngine.Of<OutsideMet>(repo.Source), TestEngine.Of<PlanActivityReading>(repo.Source), TimeProvider.System, _data.Path,
        TestEngine.Of<SpendingLimitFactory>(repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(repo.Source), TestEngine.Of<TaskRecordsFactory>(repo.Source), isRepository: Directory.Exists);

    private static void Shows(FolderTaskFeed feed, Func<IReadOnlyList<PlanEscalationView>, bool> seen) => Assert.True(SpinWait.SpinUntil(
        () => { feed.Refresh(); return feed.Plans.Any(p => p.Plan.EscalationsRead && seen(p.Plan.Escalations)); }, TimeSpan.FromSeconds(30)));

    [Fact]
    public async Task A_mend_is_refused_for_a_step_that_has_not_failed_with_builds_and_while_one_is_open()
    {
        using var repo = Approved();

        Assert.Contains("no standing failure", await Propose(repo, "TST-PL-1a"));

        Fail(repo, "a", "It broke.");

        Assert.Contains("is no step of a plan", await Propose(repo, "TST-PL-1"));
        Assert.Contains("without `builds`", await Propose(repo, "TST-PL-1a", builds: "TST-PL-1f"));
        repo.Write("docs/salon/workflows/empty.json", "{\"id\":\"w\"}");
        Assert.Contains("writes nothing, so its task can mend nothing", await Propose(repo, "TST-PL-1a", workflow: "empty.json"));
        Assert.Contains("TST-PR-1", await Propose(repo, "TST-PL-1a"));
        Assert.Contains("Proposal TST-PR-1 mends TST-PL-1a and is still open", await Propose(repo, "TST-PL-1a"));

        var proposed = Assert.Single(ConversationHost.Read(Room(repo).Settings.Directory).Proposals).Asked;
        Assert.Equal(new MendedFailure("TST-PL-1a", Assert.Single(State(repo).Failures).Seq), proposed.Mends);
    }

    [Fact]
    public async Task An_open_mend_holds_the_failure_from_the_person_and_declined_it_is_theirs_with_the_desks_line()
    {
        using var repo = Approved();
        var news = News(repo);
        Fail(repo, "a", "It broke.");
        Assert.NotNull(news.Pass());
        await Propose(repo, "TST-PL-1a");
        await DeskTurn(repo, PassUp("a", "A mend is proposed."));

        news.Pass();

        Assert.Empty(State(repo).Passes);
        Assert.DoesNotContain(Waits, Show(repo));

        Decide(repo, "TST-PR-1", approved: false);
        news.Pass();

        Assert.Equal("A mend is proposed.", Assert.Single(State(repo).Passes).Line);
        Assert.Contains($"{Waits}a failed.", Show(repo));
    }

    [Fact]
    public async Task A_mend_proposed_after_the_failure_reached_the_person_takes_its_place_until_declined()
    {
        using var repo = Approved();
        var news = News(repo);
        Fail(repo, "a", "It broke.");
        news.Pass();
        await DeskTurn(repo, PassUp("a", "I will look."));
        news.Pass();
        var feed = Feed(repo);
        Shows(feed, escalations => escalations is [{ Step: "a", With: Escalations.User }]);
        Assert.Contains($"{Waits}a failed.", Show(repo));

        await Propose(repo, "TST-PL-1a");

        Shows(feed, escalations => escalations.Count == 0);
        Assert.DoesNotContain(Waits, Show(repo));

        Decide(repo, "TST-PR-1", approved: false);

        Shows(feed, escalations => escalations is [{ Step: "a", With: Escalations.User }]);
        Assert.Contains($"{Waits}a failed.", Show(repo));
    }

    [Fact]
    public async Task A_task_that_is_not_merged_holds_the_failure_and_given_up_leaves_it_to_the_person()
    {
        using var repo = Approved();
        var news = News(repo);
        Fail(repo, "a", "It broke.");
        news.Pass();
        await Propose(repo, "TST-PL-1a");
        var driver = Driver(repo, Failing);
        Assert.Equal(TaskOutcome.Escalated, (await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "m" })).Outcome);
        Decide(repo, "TST-PR-1", approved: true, task: "m");
        await DeskTurn(repo, new FakeReply { When = "failed" });

        news.Pass();

        Assert.Empty(State(repo).Passes);
        Assert.Contains("still open", await Propose(repo, "TST-PL-1a"));

        await driver.GiveUpAsync("m");
        news.Pass();

        Assert.Single(State(repo).Passes);
        Assert.Empty(State(repo).StepMends);
    }

    [Fact]
    public async Task A_merged_mend_is_recorded_once_on_a_plan_with_no_owner_and_ends_the_escalation()
    {
        using var repo = Approved();
        await LandAsync(repo);
        var news = News(repo);
        Fail(repo, "c", "It broke.");
        news.Pass();
        await Propose(repo, "TST-PL-1c");
        // The landed work already passes the check, so the mend writes something else.
        var driver = Driver(repo, Writes("src/ok.txt", "pass, mended"));
        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "m" })).Outcome);
        Decide(repo, "TST-PR-1", approved: true, task: "m");
        await DeskTurn(repo, PassUp("c", "A mend is proposed."));

        news.Pass();

        // Waiting at its gate, the task is open: nothing is recorded and the person is not asked.
        Assert.Empty(State(repo).StepMends);
        Assert.Empty(State(repo).Passes);

        await driver.DecideAsync("m", approve: true);
        await driver.MergeAsync("m");

        news.Pass();
        News(repo).Pass();

        var mended = Assert.Single(State(repo).StepMends);
        Assert.Equal(("c", Assert.Single(State(repo).Failures).Seq, "m"), (mended.Step, mended.Failure, mended.Task));
        Assert.NotEmpty(mended.Commit);
        Assert.Empty(State(repo).Passes);
        Assert.DoesNotContain(Waits, Show(repo));
        Shows(Feed(repo), escalations => escalations.Count == 0);
        Assert.Contains("no standing failure", await Propose(repo, "TST-PL-1c"));
    }

    [Fact]
    public async Task A_mend_merged_into_another_branch_than_the_plans_leaves_the_failure_to_the_person()
    {
        using var repo = Approved();
        var news = News(repo);
        Fail(repo, "a", "It broke.");
        news.Pass();
        await Propose(repo, "TST-PL-1a");
        var driver = Driver(repo, Passing);
        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "m" })).Outcome);
        Decide(repo, "TST-PR-1", approved: true, task: "m");
        repo.CreateBranch("elsewhere");
        repo.CheckOutBranch("elsewhere");
        await driver.DecideAsync("m", approve: true);
        await driver.MergeAsync("m");
        await DeskTurn(repo, new FakeReply { When = "failed" });

        news.Pass();

        Assert.Empty(State(repo).StepMends);
        Assert.Single(State(repo).Passes);
    }

    [Fact]
    public async Task A_part_of_a_step_is_mended_by_its_own_address()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] Decide.\n  - [ ] [[a.1]] {human} Half.\n- [ ] [[b]] {after a; gate} Land.\n");
        var news = News(repo);
        Fail(repo, "a.1", "It broke.");
        news.Pass();

        Assert.Contains("TST-PR-1", await Propose(repo, "TST-PL-1a.1"));
        await DeskTurn(repo, new FakeReply { When = "failed" });
        news.Pass();

        Assert.Empty(State(repo).Passes);
    }

    [Fact]
    public async Task A_step_failed_again_is_not_held_by_the_mend_of_the_earlier_failure()
    {
        using var repo = Approved();
        var news = News(repo);
        Fail(repo, "a", "First.");
        news.Pass();
        await Propose(repo, "TST-PL-1a");

        Fail(repo, "a", "Second.");
        news.Pass();
        await DeskTurn(repo, new FakeReply { When = "failed" });
        news.Pass();

        var pass = Assert.Single(State(repo).Passes);
        Assert.Equal(Escalations.FailureKey(State(repo).Failures[1]), pass.Key);
        Assert.Contains($"{Waits}a failed.", Show(repo));
    }

    [Fact]
    public async Task Of_a_landed_plans_escalations_only_a_failed_step_reaches_the_desk()
    {
        using var repo = Approved();
        await LandAsync(repo, tokens: 500);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new PlanBudgetRaised { Tokens = -999, By = "test" });
        Fail(repo, "c", "It broke.");
        Assert.Contains("The budget is used up", Show(repo));

        News(repo).Pass();

        var told = ConversationHost.Read(Room(repo).Settings.Directory).Lines.Where(line => line.From == ConversationState.Salon);
        Assert.Contains("A step of plan TST-PL-1 failed.", Assert.Single(told).Text);
    }
}
