using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A failed step whose mend merged: the person's to try again, and to pass or fail anew.</summary>
public sealed class StepRetryTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[f]] {after a} Work.\n- [ ] [[b]] {after f; gate} Land.\n- [ ] [[c]] {after b; human} Look.\n";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();
    private string _key = "";

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        _key = new RepositoryList(_data.Path, repo.Source).Add(repo.Root).Key;
        return repo;
    }

    private static IRepository Repository(SimulatedTestRepo repo) => PlanLandings.Open(repo.Root, repo.Source);

    private static void Mark(SimulatedTestRepo repo, string letter) =>
        PlanMarksDone.Mark(Repository(repo), repo.Source, One, letter, PlanMarksDone.ByCommand, "seen", TimeProvider.System);

    private static void Fail(SimulatedTestRepo repo, string letter, string note) =>
        PlanMarksDone.Fail(Repository(repo), repo.Source, One, letter, PlanMarksDone.ByCommand, note, TimeProvider.System);

    private static async Task LandAsync(SimulatedTestRepo repo)
    {
        Mark(repo, "a");
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1f"] });
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(PlanLandings.Approve(Repository(repo), One, TimeProvider.System, repo.Source).Commit);
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, _key, repo.Root, repo.Source);

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private DeskRoom Room(SimulatedTestRepo repo) =>
        TestEngine.DeskRoom(_data.Path, _key, repo.Root, ["direct"], "model-a", sourceControl: repo.Source);

    private ConversationHost Host() => TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [] }));

    private static string[] Salon(string folder) =>
        [.. ConversationHost.Read(folder).Lines.Where(line => line.From == ConversationState.Salon).Select(line => line.Text)];

    /// <summary>A mend of the step's failure, proposed, approved and merged, and seen to be.</summary>
    private async Task Mend(SimulatedTestRepo repo, string letter)
    {
        var news = News(repo);
        news.Pass();
        string[] select = ["Mend it", "Mend the fault", "direct", "0", "No task shares a file.", "src/**", "", "", "", "", "", "", "", $"TST-PL-1{letter}"];
        await Room(repo).Tools(Host()).CallAsync(Desk.ProposeTask, select, CancellationToken.None);
        // The landed work already passes the check, so the mend writes something else.
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, mended"))));
        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "m" })).Outcome);
        Host().Record(Room(repo).Settings, new ProposalDecided { Id = "TST-PR-1", Approved = true, TaskId = "m" });
        await driver.DecideAsync("m", approve: true);
        await driver.MergeAsync("m");
        news.Pass();
        Assert.Single(State(repo).StepMends);
    }

    private string Show(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), _data.Path));
        return output.ToString().ReplaceLineEndings("\n");
    }

    /// <summary>The step as the page's feed gives it, once it has one that is as <paramref name="seen"/> says.</summary>
    private void Shows(SimulatedTestRepo repo, string letter, Func<PlanStepView, bool> seen)
    {
        var feed = new FolderTaskFeed(
            new FixedRepositories(new ListedRepository(_key, repo.Root)), NullLogger<FolderTaskFeed>.Instance, repo.Source,
            TestEngine.Of<OutsideMet>(repo.Source), TestEngine.Of<PlanActivityReading>(repo.Source), TimeProvider.System, _data.Path,
            TestEngine.Of<SpendingLimitFactory>(repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(repo.Source), TestEngine.Of<TaskRecordsFactory>(repo.Source), isRepository: Directory.Exists);
        Assert.True(SpinWait.SpinUntil(
            () => { feed.Refresh(); return feed.Plans.Any(plan => plan.Plan.Steps.Any(step => step.Letter == letter && seen(step))); }, TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public async Task A_mended_step_is_the_persons_to_try_and_says_what_mended_it()
    {
        using var repo = Approved();
        await LandAsync(repo);
        Fail(repo, "c", "It broke.");

        await Mend(repo, "c");

        var commit = Assert.Single(State(repo).StepMends).Commit;
        var shown = Show(repo);
        Assert.Contains(
            "these wait on you.\n  TST-PL-1c Look\n    failed by test: It broke.\n"
            + $"    Mended by task m, commit {commit[..Math.Min(12, commit.Length)]}. Try it again.\n  salon plan done TST-PL-1c\n", shown);
        Assert.DoesNotContain("These failed.", shown);
        Assert.DoesNotContain("Failed before.", shown);
        Shows(repo, "c", step => step is { YourTurn: true, State: PlanStepState.Waiting, Mend.Task: "m" });
    }

    [Fact]
    public async Task A_mended_step_failed_again_is_failed_and_the_desk_is_told_of_the_earlier_note()
    {
        using var repo = Approved();
        await LandAsync(repo);
        Fail(repo, "c", "It broke.");
        await Mend(repo, "c");
        var news = News(repo);
        var before = Salon(DeskRoom.Folder(_data.Path, _key)).Length;

        Fail(repo, "c", "Still broken.");

        Assert.NotNull(news.Pass());
        var all = Salon(DeskRoom.Folder(_data.Path, _key));
        Assert.Equal(before + 1, all.Length);
        var told = all[^1];
        Assert.Contains("\"Still broken.\"", told);
        Assert.Contains("\"It broke.\"", told);
        var shown = Show(repo);
        Assert.Contains("these failed.", shown);
        Assert.DoesNotContain("Mended", shown);
        Shows(repo, "c", step => step is { YourTurn: false, State: PlanStepState.Failed, Mend: null });
    }

    [Fact]
    public async Task A_mended_step_marked_done_passes()
    {
        using var repo = Approved();
        await LandAsync(repo);
        Fail(repo, "c", "It broke.");
        await Mend(repo, "c");

        Mark(repo, "c");

        var shown = Show(repo);
        Assert.DoesNotContain("wait on you", shown);
        Assert.Contains("Failed before.\n  TST-PL-1c failed by test: It broke.", shown);
        Shows(repo, "c", step => step is { State: PlanStepState.Done, Standing: null });
    }

    [Fact]
    public async Task A_plans_owner_is_told_of_a_mend_once_and_asked_nothing()
    {
        using var repo = Approved();
        Fail(repo, "a", "It broke.");
        await Mend(repo, "a");

        News(repo).Due();
        News(repo).Due();
        News(repo).Due();

        var told = Assert.Single(Salon(OwnerRoom.Folder(_data.Path, _key, One)));
        Assert.Contains("TST-PL-1a", told);
        Assert.Contains("\"It broke.\"", told);
        Assert.Contains("`m`", told);
        Assert.Contains(Assert.Single(State(repo).StepMends).Commit, told);
        Assert.DoesNotContain("`pass_up`", told);
        Assert.Contains("These are mended, and wait on you.\n  TST-PL-1a", Show(repo));
    }
}
