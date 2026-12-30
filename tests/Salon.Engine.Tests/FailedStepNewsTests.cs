using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class FailedStepNewsTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[f]] {after a} Work.\n- [ ] [[b]] {after f; gate} Land.\n- [ ] [[c]] {after b; human} Look.\n";
    private const string About = "TST-PL-1/failed-";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private static SimulatedTestRepo Approved()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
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

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source);

    private FakeProvider Provider(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] });

    private ConversationState Conversation => ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));

    private ConversationState DeskConversation => ConversationHost.Read(DeskRoom.Folder(_data.Path, Key));

    private static string[] Salon(ConversationState conversation) => [.. conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private static string Answers(ConversationState conversation) =>
        string.Join(" ", conversation.Lines.Where(l => l.From == ConversationState.Agent).Select(l => l.Text));

    private static IReadOnlyList<EscalationPass> Passes(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State().Passes;

    private static FakeReply PassUp(string about, string line) =>
        new() { When = "failed", ToolCalls = [new() { Tool = Escalations.Tool, Select = [about, line] }] };

    private async Task<bool> DeskTurn(SimulatedTestRepo repo, params FakeReply[] replies)
    {
        var room = TestEngine.DeskRoom(_data.Path, Key, repo.Root, ["direct", "reviewed"], "model-a", sourceControl: repo.Source);
        var host = TestEngine.Conversations(Provider(replies));
        return await host.RunTurnAsync(room.Settings, room.Tools(host), first: () => room.ReportTasks(host), wakes: room.EscalationDue);
    }

    private static string Show(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        return output.ToString().ReplaceLineEndings("\n");
    }

    [Fact]
    public async Task The_desk_is_told_of_a_failed_step_of_a_landed_plan_and_passes_it_to_the_person()
    {
        using var repo = Approved();
        await LandAsync(repo);
        var news = News(repo);
        Assert.Null(news.Pass());

        Fail(repo, "c", "The list\nis \"empty\".");

        Assert.NotNull(news.Pass());
        var told = Assert.Single(Salon(DeskConversation));
        Assert.Contains("TST-PL-1c", told);
        Assert.Contains("Look.", told);
        Assert.Contains("The list is", told);
        Assert.Contains($"`about` `{About}c`", told);
        Assert.True(await DeskTurn(repo, PassUp($"{About}c", "A mend is proposed.")));
        Assert.Contains("pass_up said: Recorded.", Answers(DeskConversation));
        Assert.Null(news.Pass());
        var pass = Assert.Single(Passes(repo));
        Assert.Equal((Escalations.Desk, "A mend is proposed.", Escalations.Said), (pass.From, pass.Line, pass.How));
        Assert.Contains("Waits on you: TST-PL-1c failed.\n  The Desk passed it up, saying: \"A mend is proposed.\"", Show(repo));
    }

    [Fact]
    public void A_failed_step_is_told_to_the_owner_once_and_asks_nothing_of_it()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.Empty(news.Due());

        Fail(repo, "a", "It broke.");
        news.Due();
        news.Due();
        news.Pass();

        var told = Assert.Single(Salon(Conversation));
        Assert.Contains("TST-PL-1a", told);
        Assert.Contains("\"It broke.\"", told);
        Assert.Contains("Nothing is asked of you", told);
        Assert.DoesNotContain("`pass_up`", told);
        Assert.Single(Salon(DeskConversation));
        Assert.Empty(Passes(repo));
    }

    [Fact]
    public async Task A_step_failed_again_gives_the_desk_a_new_turn_and_marked_done_it_is_escalated_no_more()
    {
        using var repo = Approved();
        var news = News(repo);
        Fail(repo, "a", "First.");
        Assert.NotNull(news.Pass());
        // A turn that ends with nothing passed up leaves the failure to the person all the same.
        Assert.True(await DeskTurn(repo, new FakeReply { When = "failed" }));
        Assert.Null(news.Pass());
        Assert.Equal(Escalations.Desk, Assert.Single(Passes(repo)).From);
        Assert.Contains("Waits on you: TST-PL-1a failed.", Show(repo));

        Fail(repo, "a", "Second.");

        Assert.NotNull(news.Pass());
        var told = Salon(DeskConversation);
        Assert.Equal(2, told.Length);
        Assert.Contains("\"Second.\"", told[1]);
        Assert.Contains("\"First.\"", told[1]);
        Assert.DoesNotContain("Waits on you: TST-PL-1a failed.", Show(repo));

        Mark(repo, "a");

        Assert.True(await DeskTurn(repo, PassUp($"{About}a", "Too late.")));
        Assert.Contains("names nothing salon has told you of that still waits on you", Answers(DeskConversation));
        Assert.DoesNotContain("With the Desk", Show(repo));
    }

    [Fact]
    public async Task The_page_shows_a_failed_step_of_a_landed_plan_until_it_is_ticked_by_hand()
    {
        using var repo = Approved();
        await LandAsync(repo);
        var feed = new FolderTaskFeed(
            new FixedRepositories(new ListedRepository(Key, repo.Root)), NullLogger<FolderTaskFeed>.Instance, repo.Source,
            TestEngine.Of<OutsideMet>(repo.Source), TestEngine.Of<PlanActivityReading>(repo.Source), TimeProvider.System, _data.Path,
            TestEngine.Of<SpendingLimitFactory>(repo.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(repo.Source), TestEngine.Of<TaskRecordsFactory>(repo.Source), isRepository: Directory.Exists);
        void Shows(Func<IReadOnlyList<PlanEscalationView>, bool> seen) => Assert.True(SpinWait.SpinUntil(
            () => { feed.Refresh(); return feed.Plans.Any(p => p.Plan.EscalationsRead && seen(p.Plan.Escalations)); }, TimeSpan.FromSeconds(30)));

        Fail(repo, "c", "It broke.");

        Shows(escalations => escalations is [{ Step: "c", With: Escalations.Desk, Open: true }]);

        repo.Write(Document, Plans.Tick(One, File.ReadAllText(Path.Combine(repo.Root, Document)), ["c"]));
        repo.CommitPath(Document, "Ticked by hand");

        Shows(escalations => escalations.Count == 0);
        Assert.Null(News(repo).Pass());
        Assert.Empty(Salon(DeskConversation));
    }
}
