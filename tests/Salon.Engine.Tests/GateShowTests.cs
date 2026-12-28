using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class GateShowTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b} Three.\n- [ ] [[d]] {after c; gate} End.\n";

    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    /// <summary>A plan whose gate has passed its checks and is held for its owner, who has been told.</summary>
    private async Task<SimulatedTestRepo> Held(string plan = Plan)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks(), holdsGates: true);
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        News(repo).ShowGates();
        Assert.NotNull(Log(repo).State().HeldGate);
        return repo;
    }

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source);

    private async Task Turn(SimulatedTestRepo repo, params FakeReply[] replies)
    {
        var room = TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);
        await room.RunTurnAsync(TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] })));
        News(repo).ShowGates();
    }

    private static FakeReply Adds(string findings, string choices) =>
        new() { ToolCalls = [new FakeToolCall { Tool = Owner.ShowAtGate, Select = ["", findings, choices] }] };

    private static string Choice(string waits) =>
        $$"""[{"question":"Keep it?","options":[{"label":"Yes","leadsTo":"kept","costToUndo":"small"},{"label":"No","leadsTo":"gone","costToUndo":"small"}],"waits":["{{waits}}"]}]""";

    private static string Show(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        return output.ToString();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_held_gate_is_shown_only_once_the_owners_turn_has_ended_well_or_not(bool succeeds)
    {
        using var repo = await Held();
        Assert.DoesNotContain("A landing waits at gate b", Show(repo));

        await Turn(repo, new FakeReply { Succeeded = succeeds });

        Assert.Contains("A landing waits at gate b", Show(repo));
    }

    private static string? Add(SimulatedTestRepo repo, string choices) =>
        TestEngine.Of<GateShowing>(repo.Source).Add(PlanLandings.Open(repo.Root, repo.Source), Log(repo), "", "", choices);

    private static string Added(SimulatedTestRepo repo) => Assert.Single(Assert.Single(Log(repo).State().Added).Choices).Letter;

    [Theory]
    [InlineData("""[{"question":"Keep it?","options":[{"label":"Yes"},{"label":"No"}],"waits":["a"]}]""", "is done")]
    [InlineData("""[{"question":"Tick?","does":["TST-PL-1a"],"unawaited":true}]""", "which is ticked")]
    [InlineData("""[{"question":"Keep it?","options":[{"label":"Yes"},{"label":"No"}],"recommended":"Yes","unawaited":true}]""", "letter of no option")]
    public async Task A_refused_choice_says_why_and_adds_nothing(string choices, string why)
    {
        using var repo = await Held();

        Assert.Contains(why, Add(repo, choices));
        Assert.Empty(Log(repo).State().Added);
    }

    [Fact]
    public async Task A_step_that_waits_on_an_added_choice_is_not_started()
    {
        using var repo = await Held(Plan.Replace("- [ ] [[d]]", "- [ ] [[e]] {after a} Side.\n- [ ] [[d]]", StringComparison.Ordinal));
        var repository = PlanLandings.Open(repo.Root, repo.Source);
        Assert.Null(Add(repo, Choice("e")));

        // Nothing starts while a gate is reached, so a change gives gate b a step to wait on again.
        var (change, refusals) = PlanChanges.Propose(repository, One, "- [ ] [[g]] {after a} New.\n- [ ] [[b]] {after a, g; gate} Land.", null, 0, "More.", TimeProvider.System);
        Assert.Empty(refusals);
        PlanChanges.Approve(repository, One, change!.Number, TimeProvider.System);
        var started = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks(), holdsGates: true).Next(Noon);

        Assert.Equal(["TST-PL-1g"], started.Select(step => step.Step));
    }

    [Fact]
    public async Task A_choice_added_at_a_gate_of_a_full_plan_takes_aa()
    {
        var rest = string.Concat(Enumerable.Range(5, Plans.MostSteps - 4).Select(i => $"- [ ] [[{StepLetters.At(i)}]] {{after b}} Side.\n"));
        using var repo = await Held(Plan.Replace("- [ ] [[d]]", rest + "- [ ] [[d]]", StringComparison.Ordinal));

        Assert.Null(Add(repo, Choice("c")));

        Assert.Equal("aa", Added(repo));
    }

    [Fact]
    public async Task A_later_change_may_not_take_an_added_choices_letter()
    {
        using var repo = await Held();
        Assert.Null(Add(repo, Choice("c")));

        var (change, refusals) = PlanChanges.Propose(PlanLandings.Open(repo.Root, repo.Source), One, $"- [ ] [[{Added(repo)}]] {{after c}} Another.", null, 0, "More.", TimeProvider.System);

        Assert.Null(change);
        Assert.Contains(refusals, refusal => refusal.Contains("held by a choice", StringComparison.Ordinal));
    }

    [Fact]
    public async Task What_was_added_is_dropped_by_a_rejected_landing()
    {
        using var repo = await Held();
        await Turn(repo, Adds("The log is noisy.", Choice("c")));

        PlanLandings.Reject(PlanLandings.Open(repo.Root, repo.Source), One, "no", TimeProvider.System);

        Assert.Empty(Log(repo).State().Added);
    }

    [Fact]
    public async Task What_was_added_is_still_there_when_the_gate_is_shown_again()
    {
        using var repo = await Held();
        await Turn(repo, Adds("The log is noisy.", ""));
        var first = Log(repo).State().Landing!.Commit;
        var repository = PlanLandings.Open(repo.Root, repo.Source);
        // An approved change moves the plan's branch, so the gate's checks run again.
        var (change, _) = PlanChanges.Propose(repository, One, "- [ ] [[c]] {after b} Three again.", null, 0, "More.", TimeProvider.System);
        PlanChanges.Approve(repository, One, change!.Number, TimeProvider.System);
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks(), holdsGates: true);

        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        News(repo).ShowGates();
        await Turn(repo, new FakeReply());

        Assert.NotEqual(first, Log(repo).State().Landing!.Commit);
        Assert.Contains("The owner found: The log is noisy.", Show(repo));
    }

    [Fact]
    public async Task A_gate_is_shown_where_the_owners_conversation_cannot_be_written()
    {
        using var repo = await Held();
        var unusable = Path.Combine(_data.Path, "a-file");
        File.WriteAllText(unusable, "");

        TestEngine.OwnerNews(unusable, Key, repo.Root, repo.Source).ShowGates();

        Assert.NotNull(Log(repo).State().Landing);
    }

    [Fact]
    public async Task A_gate_is_shown_where_the_owners_turn_was_cut_off()
    {
        using var repo = await Held();
        var log = Path.Combine(OwnerRoom.Folder(_data.Path, Key, One), ConversationHost.LogFile);
        var store = new EventStore(log);
        var told = ConversationState.Fold(store.ReadAll());
        // A turn that began and never ended, with no process holding the conversation.
        store.Append(new TurnStarted { Seq = told.LastSeq + 1, At = Noon, Turn = 1, SessionId = "s", Fresh = true, UpTo = told.Pending.Last().Seq });

        News(repo).ShowGates();

        Assert.NotNull(Log(repo).State().Landing);
    }

    [Fact]
    public async Task A_held_gate_is_let_go_by_what_leaves_its_commit_behind()
    {
        using var repo = await Held();
        var state = Log(repo).State();
        PlanEvent[] left =
        [
            new TaskMerged { TaskId = "t", Commit = "c1" },
            new StepMarkedDone { Step = "c", Branch = state.Branch!, From = "c0", Commit = "c1" },
            new BranchConflicted { Tip = "c0", From = "c1", Paths = [] },
            new PlanDeclined { Commit = "c0", Tag = "tag" },
        ];

        Assert.All(left, e => Assert.Null(state.Apply(e).HeldGate));
    }

    [Fact]
    public async Task An_added_choice_holds_its_step_and_is_in_the_plans_document_once_the_landing_is_merged()
    {
        using var repo = await Held();

        await Turn(repo, Adds("The log is noisy.", Choice("c")));

        var shown = Show(repo);
        Assert.Contains("The owner found: The log is noisy.", shown);
        Assert.Contains("Keep it?", shown);
        Assert.Contains("Holds: TST-PL-1c", shown);
        var choice = Assert.Single(Assert.Single(Log(repo).State().Added).Choices).Letter;

        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Answer($"TST-PL-1{choice}", ["a"]));
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Decide("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));

        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var document = Plans.Read(One, repository.ReadFileAt(repository.ResolveBranch(Log(repo).State().Into!), Document)!);
        Assert.Equal("Keep it?", document.Find(choice)!.Text);
        Assert.Contains(document.Find("c")!.After, after => after.ToString()!.Contains(choice, StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_gate_held_while_the_repositorys_branch_moves_is_shown_for_the_commit_that_passed()
    {
        using var repo = await Held();
        var passed = Log(repo).State().HeldGate!.Commit;
        repo.Write("more.txt", "more");
        repo.CommitPath("more.txt", "More");

        TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks(), holdsGates: true).Next(Noon);
        await Turn(repo, new FakeReply());

        Assert.Equal(passed, Log(repo).State().Landing?.Commit);
    }
}
