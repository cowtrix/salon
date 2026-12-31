using Salon.Core;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A Desk offering the person a press at a step of a plan with <c>pass_up</c>.</summary>
public sealed class DeskOfferTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Gates = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";
    private const string Mine = "# A plan\n\n- [ ] [[a]] {human} Decide.\n- [ ] [[b]] {after a; human} Look.\n- [ ] [[c]] {after b; gate} Land.\n";

    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private static SimulatedTestRepo Approved(string text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    private static async Task Show(SimulatedTestRepo repo)
    {
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        Assert.Empty(scheduler.Next(Noon).Select(s => s.Step));
        Assert.Null(await scheduler.CheckAsync(One));
    }

    private static PlanState State(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State();

    private ConversationState DeskConversation => ConversationHost.Read(DeskRoom.Folder(_data.Path, Key));

    private Task<ToolCallResult> Offer(SimulatedTestRepo repo, string about, params string[] rest) =>
        TestEngine.DeskRoom(_data.Path, Key, repo.Root, ["direct", "reviewed"], "model-a", sourceControl: repo.Source)
            .Tools(TestEngine.Conversations())
            .CallAsync(Escalations.Tool, [about, "It is ready for you.", .. rest], CancellationToken.None);

    private async Task Offered(SimulatedTestRepo repo, string about)
    {
        var result = await Offer(repo, about);
        Assert.False(result.Refused, result.Text);
    }

    private async Task Refused(string why, SimulatedTestRepo repo, string about, params string[] rest)
    {
        var result = await Offer(repo, about, rest);
        Assert.True(result.Refused, result.Text);
        Assert.Contains(why, result.Text);
    }

    [Fact]
    public async Task A_gate_is_offered_once_and_only_while_its_landing_waits()
    {
        using var repo = Approved(Gates);
        await Refused("No landing of TST-PL-1 waits", repo, "TST-PL-1b");

        await Show(repo);
        await Offered(repo, "TST-PL-1b");

        await Refused("You have offered this at TST-PL-1b already", repo, "TST-PL-1b");
        await Refused("waits at gate b", repo, "TST-PL-1d");
        var (key, note) = Assert.Single(DeskConversation.PassedWith);
        Assert.Equal((new PassedOffer(One, "b", State(repo).Landing!.Commit).Key, "approve"), (key, note.Suggestion!.Act));

        var shown = State(repo).Landing!;
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new LandingApproved { Gate = shown.Gate, Commit = shown.Commit });
        await Refused("approved already", repo, "TST-PL-1b");
    }

    [Fact]
    public async Task A_step_of_the_persons_is_offered_at_its_turn_and_again_once_it_has_failed()
    {
        using var repo = Approved(Mine);
        var marks = TestEngine.Of<PlanMarksDone>(repo.Source);
        var repository = PlanLandings.Open(repo.Root, repo.Source);
        await Refused("comes after what is not done", repo, "TST-PL-1b");

        await Offered(repo, "tst-pl-1a");
        await Refused("already", repo, "TST-PL-1a");

        marks.Fail(repository, One, "a", PlanMarksDone.ByPage, "Blank.");
        await Offered(repo, "TST-PL-1a");
        Assert.Equal(["complete step", "complete step"], DeskConversation.PassedWith.Values.Select(note => note.Suggestion!.Act));

        marks.Mark(repository, One, "a", PlanMarksDone.ByPage, "", out _);
        await Refused("done already", repo, "TST-PL-1a");
    }

    [Fact]
    public async Task A_part_of_a_step_of_the_persons_is_offered_though_it_is_not_marked_itself()
    {
        using var repo = Approved("# A plan\n\n- [ ] [[a]] {human} Decide.\n  - [ ] [[a.1]] First.\n- [ ] [[b]] {after a; gate} Land.\n");

        await Offered(repo, "TST-PL-1a.1");

        var (key, note) = Assert.Single(DeskConversation.PassedWith);
        Assert.Equal((new PassedOffer(One, "a.1", null).Key, "complete step"), (key, note.Suggestion!.Act));
    }

    [Theory]
    [InlineData("TST-PL-1a", "", "is not the person's to do")]
    [InlineData("TST-PL-1z", "", "is no step of the approved plan")]
    [InlineData("TST-PL-2a", "", "is not approved")]
    [InlineData("ZZZ-PL-1b", "", "is not in this repository")]
    [InlineData("TST-PL-1b", """{ "act": "approve", "reason": "Ready." }""", "Give no `suggest`")]
    public async Task An_offer_that_is_not_one_to_make_is_refused_and_records_nothing(string about, string act, string why)
    {
        using var repo = Approved(Gates);

        await Refused(why, repo, about, "", act);

        Assert.Empty(DeskConversation.Passed);
    }

    [Fact]
    public async Task A_plans_owner_and_a_Specialist_are_refused_a_steps_address()
    {
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
        });
        repo.ConfigureUserName("test");
        repo.Write("docs/salon/specialists/docs.json", """
            { "name": "docs", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        repo.Commit("define");
        repo.Write(Document, Mine);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**"], TimeProvider.System);
        var activations = new SpecialistActivations(_data.Path);
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        Assert.Null(activations.Activate(repository, "docs", activations.Look(repository, "docs").Difference!).Refusal);

        var specialist = await TestEngine.SpecialistRoom(_data.Path, Key, repo.Root, "docs", "model-a", repo.Source).Tools(TestEngine.Conversations())
            .CallAsync(Escalations.Tool, ["TST-PL-1a", "It is ready for you."], CancellationToken.None);
        var owner = TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);
        var host = TestEngine.Conversations(new FakeProvider(new FakeScript
        {
            Sessions = _sessions.Path,
            Replies = [new FakeReply { ToolCalls = [new FakeToolCall { Tool = Escalations.Tool, Select = ["TST-PL-1a", "It is ready for you."] }] }],
        }));
        host.Say(owner.Settings, ConversationState.Human, "Offer it.");
        Assert.True(await owner.RunTurnAsync(host));

        Assert.True(specialist.Refused, specialist.Text);
        var conversation = ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));
        Assert.Contains(conversation.Lines, line => line.Text.Contains("pass_up said: Refused", StringComparison.Ordinal));
        Assert.Empty(conversation.Passed);
        Assert.Empty(ConversationHost.Read(SpecialistRoom.Folder(_data.Path, Key, "docs")).Passed);
    }
}
