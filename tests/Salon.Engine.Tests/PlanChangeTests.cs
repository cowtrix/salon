using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class PlanChangeTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly IReadOnlyDictionary<string, string> NoneHeld = new Dictionary<string, string>();

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source);

    private OwnerRoom Room(SimulatedTestRepo repo) => TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);

    private ConversationState Conversation => ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));

    private string[] SaidBySalon => [.. Conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private string[] Said(string tool) =>
        [.. Conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.Contains($"{tool} said", StringComparison.Ordinal)).Select(l => l.Text)];

    private Task<bool> OwnerTurn(SimulatedTestRepo repo, string when = "", params FakeToolCall[] calls) =>
        Room(repo).RunTurnAsync(TestEngine.Conversations(new FakeProvider(new FakeScript { Sessions = _sessions.Path, Replies = [new FakeReply { When = when, ToolCalls = [.. calls] }] })));

    private static FakeToolCall Proposes(string lines, string why = "It is needed.", string territory = "", string tokens = "") =>
        new() { Tool = Owner.ProposeChange, Select = [lines, why, territory, tokens] };

    private static PlanLog Log(SimulatedTestRepo repo) => new(repo.Root, One);

    private static PlanState State(SimulatedTestRepo repo) => Log(repo).State();

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => repo.Source.Open(repo.Root, new("test", "test@localhost"));

    private static string Tip(SimulatedTestRepo repo) => Source(repo).ResolveBranch("tst/pl-1");

    private static string[] Next(PlanScheduler scheduler) => [.. scheduler.Next(Noon).Select(s => s.Step)];

    private static PlanScheduler Scheduler(SimulatedTestRepo repo) => TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, string step) =>
        repo.DriverWithChecks(new FakeProvider(Script(id is "t" or "v" ? Passing : Writes($"src/{id}.txt", "more"))))
            .StartAsync(Direct, new TaskOptions { TaskId = id, Steps = [step] });

    private static (PlanChange? Change, IReadOnlyList<string> Refusals) Propose(SimulatedTestRepo repo, string lines, IReadOnlyList<string>? territory = null, long budget = 0, string why = "It is needed.") =>
        PlanChanges.Propose(Source(repo), One, lines, territory, budget, why, TimeProvider.System);

    private static SimulatedTestRepo Approved(string text = Text)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        return repo;
    }

    [Fact]
    public void Proposed_lines_take_a_steps_place_or_are_written_after_the_step_given_before_them()
    {
        var text = "# A plan\r\n\r\n- [x] [[a]] One.\r\n- [ ] [[b]] {after a} Two,\r\n  on two lines.\r\n  More of it.\r\n\r\nProse.\r\n\r\n- [ ] [[c]] {dropped} Three.\r\n- [ ] [[d]] {after b; gate} Land.\r\n";

        var changed = Plans.Change(One, text, "- [ ] [[b]] {after a; spends} Two again.\n- [ ] [[e]] {after b}\n  Five.\n- [ ] [[d]] {after b, e; gate} Land.\n- [ ] [[f]] {after TST-PL-2a; human, plan} Six.\n", NoneHeld);

        Assert.Empty(changed.Refusals);
        Assert.Equal(["b", "d"], changed.Touched);
        Assert.Equal(["e", "f"], changed.Added);
        Assert.Equal(
            "# A plan\r\n\r\n- [x] [[a]] One.\r\n- [ ] [[b]] {after a; spends} Two again.\r\n- [ ] [[e]] {after b} Five.\r\n\r\nProse.\r\n\r\n- [ ] [[c]] {dropped} Three.\r\n- [ ] [[d]] {after b, e; gate} Land.\r\n- [ ] [[f]] {after TST-PL-2a; human, plan} Six.\r\n",
            changed.Text);

        var first = Plans.Change(One, text, "- [ ] [[g]] New.\n- [ ] [[b]] {after a} Two, on two lines. More of it.", NoneHeld);
        Assert.Equal(["g"], first.Added);
        Assert.Empty(first.Touched);
        Assert.Contains("- [ ] [[c]] {dropped} Three.\r\n- [ ] [[g]] New.\r\n- [ ] [[d]] {after b; gate} Land.", first.Text);

        var anchored = Plans.Change(One, text + "- [ ] [[h]] {human} Mine.\r\n", "- [ ] [[a]] One.\n- [ ] [[j]] {after a} Next.\n", NoneHeld);
        Assert.Equal(["j"], anchored.Added);
        Assert.Empty(anchored.Touched);
        Assert.Contains("- [x] [[a]] One.\r\n- [ ] [[j]] {after a} Next.\r\n- [ ] [[b]] {after a} Two,", anchored.Text);
        Assert.Contains("- [ ] [[k]] K.\r\n- [ ] [[d]] {after b; gate} Land.\r\n- [ ] [[h]] {human} Mine.", Plans.Change(One, text + "- [ ] [[h]] {human} Mine.\r\n", "- [ ] [[k]] K.", NoneHeld).Text);

        var spans = Plans.Change(One, "- [ ] [[a]] One\n  ```x``` and\n  more.\n- [ ] [[b]] {gate} Land.\n", "- [ ] [[a]] One again.", NoneHeld);
        Assert.Equal("- [ ] [[a]] One again.\n- [ ] [[b]] {gate} Land.\n", spans.Text);

        var dropped = Plans.Change(One, text, "- [ ] [[b]] {after a; dropped} Two.", NoneHeld);
        Assert.Equal(
            ["Dropped: - [ ] [[b]] {after a} Two, on two lines. More of it."],
            Plans.Difference(Plans.Read(One, text), Plans.Read(One, dropped.Text!)));
        Assert.Equal(
            ["Changed b, which was: - [ ] [[b]] {after a} Two, on two lines. More of it.", "  and would be: - [ ] [[b]] {after a; spends} Two again.", "Added: - [ ] [[e]] {after b} Five.", "Changed d, which was: - [ ] [[d]] {after b; gate} Land.", "  and would be: - [ ] [[d]] {after b, e; gate} Land.", "Added: - [ ] [[f]] {after TST-PL-2a; human, plan} Six."],
            Plans.Difference(Plans.Read(One, text), Plans.Read(One, changed.Text!)));
    }

    [Fact]
    public void Proposed_lines_are_refused_for_a_step_that_is_done_dropped_or_held_and_for_what_is_no_step()
    {
        var text = "- [x] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {dropped} Three.\n- [ ] [[d]] {gate} Land.\n";

        var refused = Plans.Change(One, text, "- [ ] [[a]] One more.\n- [ ] [[c]] Three.\n- [x] [[e]] Five.\n- [ ] [[b]] Two again.\n- [ ] [[b]] Twice.\n- [ ] not a step\n- [ ] [[f]] {sometimes} Six.\n", new Dictionary<string, string> { ["b"] = "task TST-TK-2 is doing it." });

        Assert.Null(refused.Text);
        // One refusal for each rule. The words beside the supplied letters tell the rules apart.
        Assert.Contains(refused.Refusals, r => r.StartsWith("Step a is done", StringComparison.Ordinal));
        Assert.Contains(refused.Refusals, r => r.StartsWith("Step c was dropped", StringComparison.Ordinal));
        Assert.Contains(refused.Refusals, r => r.StartsWith("Step e is written with its box ticked", StringComparison.Ordinal));
        Assert.Contains(refused.Refusals, r => r.Contains("task TST-TK-2 is doing it.", StringComparison.Ordinal));
        Assert.Contains(refused.Refusals, r => r.StartsWith("The letter b", StringComparison.Ordinal));
        Assert.Contains(refused.Refusals, r => r.Contains("is a checkbox that is not a step", StringComparison.Ordinal));
        Assert.Contains(refused.Refusals, r => r.Contains("is marked 'sometimes'", StringComparison.Ordinal));

        var same = Plans.Change(One, text, "- [ ] [[b]] Two.\n- [x] [[a]] One.", new Dictionary<string, string> { ["b"] = "held" });
        Assert.StartsWith("Step a is written with its box ticked", Assert.Single(same.Refusals));
        Assert.Equal(text, Plans.Change(One, text, "- [ ] [[b]] Two.\n\nSome prose.\n", NoneHeld).Text);
    }

    [Fact]
    public async Task A_change_that_waits_holds_the_steps_it_alters_and_the_rest_run()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(scheduler));

        var (change, refusals) = Propose(repo, "- [ ] [[c]] Three, and more.\n- [ ] [[e]] {after c} Five.\n- [ ] [[d]] {after c, e; gate} Land.\nFor: c", ["src/**", "tests/**", "docs/guide/**"], 5_000);

        Assert.Empty(refusals);
        Assert.Equal((1, "It is needed."), (change!.Number, change.Why));
        Assert.Equal(["c", "d"], change.Touches);
        Assert.Equal(
            ["Changed c, which was: - [ ] [[c]] Three.", "  and would be: - [ ] [[c]] Three, and more.", "Added: - [ ] [[e]] {after c} Five.", "Changed d, which was: - [ ] [[d]] {after c; gate} Land.", "  and would be: - [ ] [[d]] {after c, e; gate} Land.", "Territory for step c: src/**, tests/**, docs/guide/**, which was: src/**, tests/**", "Budget: 5000 weighted tokens more, 105000 in all."],
            change.Difference);
        Assert.Equal(["TST-PL-1a"], Next(scheduler));
        Assert.Contains("TST-PL-1c is altered by change 1 to the plan, which waits on the user.", (await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", "TST-PL-1c"))).Message);
        Assert.Contains("- [ ] [[c]] Three.", repo.Show("tst/pl-1", Document));
        Assert.Equal(100_000, State(repo).Budget);

        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        Assert.Contains("Change 1 waits on you: It is needed.", output.ToString());
        Assert.Contains("  Added: - [ ] [[e]] {after c} Five.", output.ToString());
        Assert.Contains("  salon plan change TST-PL-1 approve 1", output.ToString());

        var (second, _) = Propose(repo, "- [ ] [[a]] One, reworded.");
        Assert.Equal(2, second!.Number);
        Assert.Equal(["a"], second.Touches);
        Assert.Equal(["TST-PL-1c"], Next(scheduler));

        Assert.Contains("is change 2, not 1", Assert.Throws<SalonSetupException>(() => PlanChanges.Approve(Source(repo), One, 1, TimeProvider.System)).Message);
        output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Change("TST-PL-1", false, "2", "Not now."));
        Assert.Contains("change 2 is declined", output.ToString());
        Assert.Null(State(repo).Change);
        Assert.Equal([new ChangeDecision(2, false, "Not now.")], State(repo).Decided);
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(scheduler));
        Assert.Contains("No change to TST-PL-1 waits.", Assert.Throws<SalonSetupException>(() => PlanChanges.Approve(Source(repo), One, 2, TimeProvider.System)).Message);
        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Change("TST-PL-1", true, "two", null));
    }

    [Fact]
    public void A_change_to_a_full_plan_with_a_dropped_step_adds_a_step_that_starts_once_approved()
    {
        // Every single letter is used, y by a dropped step.
        var done = string.Concat(Enumerable.Range(1, Plans.MostSteps - 2).Select(i => $"- [x] [[{StepLetters.At(i)}]] Done.\n"));
        using var repo = Approved($"# A plan\n\n{done}- [ ] [[y]] {{dropped}} Gone.\n- [ ] [[z]] {{gate}} Land.\n");

        var (change, refusals) = Propose(repo, "- [ ] [[aa]] Try it.\n- [ ] [[z]] {after aa; gate} Land.");
        Assert.Empty(refusals);
        PlanChanges.Approve(Source(repo), One, change!.Number, TimeProvider.System);

        Assert.Contains("- [ ] [[aa]] Try it.", repo.Show("tst/pl-1", Document));
        Assert.Equal(["TST-PL-1aa"], Next(Scheduler(repo)));
    }

    [Fact]
    public async Task An_approved_change_is_written_into_the_plans_document_on_its_branch_and_its_steps_start()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        var main = repo.Head();
        var was = Tip(repo);
        Propose(repo, "- [ ] [[b]] {after a, e; gate} Land.\n- [ ] [[e]] Five.\n- [ ] [[c]] {dropped} Three.\n- [ ] [[d]] {gate} Land.", ["src/**"], 5_000);
        Assert.Empty(Next(scheduler));

        repo.CheckOutBranch("tst/pl-1");
        Assert.Contains("is checked out", Assert.Throws<SalonSetupException>(() => PlanChanges.Approve(Source(repo), One, 1, TimeProvider.System)).Message);
        Assert.Equal(was, Tip(repo));
        repo.CheckOutBranch("main");

        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Change("TST-PL-1", true, "1", null));

        Assert.Contains("change 1 is approved, and written into the plan's document on tst/pl-1", output.ToString());
        Assert.Equal(
            "# A plan\n\n- [x] [[a]] {by TST-TK-1} One.\n- [ ] [[b]] {after a, e; gate} Land.\n- [ ] [[e]] Five.\n- [ ] [[c]] {dropped} Three.\n- [ ] [[d]] {gate} Land.",
            repo.Show("tst/pl-1", Document).ReplaceLineEndings("\n").TrimEnd());
        Assert.Equal([was], Source(repo).Describe(Tip(repo)).Parents);
        Assert.Equal(main, repo.Head());
        Assert.Contains("- [ ] [[a]] One.", repo.Show("main", Document));
        var state = State(repo);
        Assert.Null(state.Change);
        Assert.Equal([new ChangeDecision(1, true, "")], state.Decided);
        Assert.Equal(105_000, state.Budget);
        Assert.Equal(["src/**"], state.Territory);
        Assert.Equal(["a", "b", "e", "c", "d"], state.Steps.Select(s => s.Letter));
        Assert.True(state.Steps.Single(s => s.Letter == "c").Dropped);
        Assert.All(state.Steps, step => Assert.False(step.Ticked));
        Assert.Equal(Tip(repo), Log(repo).Read().OfType<ChangeApproved>().Single().Commit);
        Assert.Equal(0, repo.WorkingCopyCount());

        Assert.Equal(["TST-PL-1e"], Next(scheduler));
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "e", "TST-PL-1e")).Outcome);
        Assert.Contains("- [x] [[e]] {by TST-TK-2} Five.", repo.Show("tst/pl-1", Document));
    }

    [Fact]
    public async Task A_change_cut_off_after_it_was_written_is_recorded_when_approved_again_and_none_is_made_to_a_plan_that_has_ended()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Propose(repo, "- [ ] [[c]] Three, and more.");
        var was = Tip(repo);
        var text = PlanChanges.Read(Source(repo), One, State(repo), "- [ ] [[c]] Three, and more.", null, 0).Text!;
        var held = PlanLandings.Written(Source(repo), One, was, Document, text, TestMessages.Said("change by hand"));
        Source(repo).AdvanceBranch("tst/pl-1", held, was);

        var approved = PlanChanges.Approve(Source(repo), One, 1, TimeProvider.System);

        Assert.Equal((held, held), (approved.Commit, Tip(repo)));
        Assert.Equal("Three, and more.", State(repo).Steps.Single(s => s.Letter == "c").Text);

        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        var shown = State(repo).Landing!;
        Assert.NotNull(Propose(repo, "- [ ] [[b]] {after a; gate} Land it.").Change);
        Assert.Null(State(repo).Landing);
        Assert.Empty(Next(scheduler));
        Assert.Empty(scheduler.Owed(Noon));
        PlanChanges.Reject(Source(repo), One, 2, null, TimeProvider.System);
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(shown, State(repo).Landing);

        Assert.NotNull(Propose(repo, "", budget: 10).Change);
        PlanChanges.Approve(Source(repo), One, 3, TimeProvider.System);
        Assert.Equal(shown, State(repo).Landing);
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);
        Log(repo).Append(TimeProvider.System, _ => new LandingMerged { Gate = "d", Commit = Tip(repo), From = Tip(repo) });

        Assert.Contains(Propose(repo, "- [ ] [[e]] Five.").Refusals, r => r.Contains("has landed its last gate", StringComparison.Ordinal));
    }

    [Fact]
    public void A_change_is_refused_where_the_plans_check_does_not_pass_on_it_or_it_alters_nothing()
    {
        using var repo = Approved();

        Assert.Contains(Propose(repo, "- [ ] [[d]] {after c; human} Land.").Refusals, r => r.Contains("must be a gate", StringComparison.Ordinal));
        Assert.Contains(Propose(repo, "- [ ] [[c]] {after z} Three.").Refusals, r => r.Contains("comes after z, which is not a step of this plan", StringComparison.Ordinal));
        Assert.Contains("alters nothing", Assert.Single(Propose(repo, "- [ ] [[c]] Three.", ["src/**", "tests/**"]).Refusals));
        Assert.Contains(Propose(repo, "", ["docs/salon/tasks/**"]).Refusals, r => r.Contains("overlaps the protected path", StringComparison.Ordinal));
        Assert.Contains(Propose(repo, "", budget: -1).Refusals, r => r.Contains("takes nothing from it", StringComparison.Ordinal));
        Assert.Null(State(repo).Change);
        Assert.Empty(Log(repo).Read().OfType<ChangeProposed>());

        Log(repo).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "u", Address = "TST-TK-9", Steps = ["c"] });
        Assert.Contains("task TST-TK-9 is doing it.", Assert.Single(Propose(repo, "- [ ] [[c]] Three, and more.").Refusals));
        Assert.NotNull(Propose(repo, "", budget: 10).Change);
    }

    // Beside the Core test of the rule: the change's refusals are gathered here.
    [Fact]
    public void A_change_that_adds_a_Does_line_for_a_step_that_is_not_there_is_refused()
    {
        using var repo = Approved();

        var refusals = Propose(repo, "- [ ] [[m]] {after a; choice} Do it?\n  - Does: TST-PL-9a\n- [ ] [[d]] {after c, m; gate} Land.").Refusals;

        Assert.Contains(refusals, r => r.Contains("TST-PL-9a in a `Does:` line, which does not exist", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_owner_proposes_a_change_and_is_told_what_the_user_decides()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.Empty(news.Due());
        TestEngine.Conversations().Say(Room(repo).Settings, ConversationState.Human, "Add a step for the guide.");

        await OwnerTurn(repo, "Add a step",
            Proposes("- [ ] [[e]] Five.", why: " "),
            Proposes("- [ ] [[e]] Five.", tokens: "many"),
            Proposes("- [ ] [[d]] {human} Land."),
            Proposes("- [ ] [[f]] Six."),
            Proposes("- [ ] [[e]] Five.\n- [ ] [[d]] {after c, e; gate} Land.\nFor: e", "The guide needs a step.", "src/**, docs/guide/**", "500"),
            Proposes("- [ ] [[d]] {human} Land."),
            new FakeToolCall { Tool = Owner.ProposeChange, Select = ["- [ ] [[f]] Six."] });

        var answers = Said(Owner.ProposeChange);
        Assert.Equal(7, answers.Length);
        // One answer for each way in. The fragments tell them apart.
        Assert.Contains("Say in a line", answers[0]);
        Assert.Contains("as a whole number", answers[1]);
        Assert.Contains("must be a gate", answers[2]);
        Assert.Contains("Recorded.", answers[3]);
        // The second takes the first's place, and the refused one after it leaves the second.
        Assert.Contains("takes the place of the one salon had not yet put", answers[4]);
        Assert.Contains("must be a gate", answers[5]);
        Assert.Contains("how this tool is called", answers[6]);
        Assert.Null(State(repo).Change);

        var runner = TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), new Starting(), repo.Source, owners: _ => news);
        await runner.RunOnceAsync();

        var change = State(repo).Change!;
        Assert.Equal((1, "The guide needs a step.", 500L), (change.Number, change.Why, change.Budget));
        Assert.Equal(["src/**", "docs/guide/**"], change.Territory);
        Assert.Empty(Conversation.Asks);
        Assert.Equal("Your change to the plan is put to the user. It is change 1.", SaidBySalon[^1]);

        PlanChanges.Approve(Source(repo), One, 1, TimeProvider.System);
        news.Due();
        Assert.StartsWith("The user approved change 1 to the plan.", SaidBySalon[^1]);

        TestEngine.Conversations().Record(Room(repo).Settings, new OwnerAsked { Kind = Owner.ProposeChange, Task = Owner.ChangeSubject, Note = "- [ ] [[d]] {human} Land.", Why = "x" });
        await runner.RunOnceAsync();
        Assert.StartsWith("Your change to the plan was not put to the user: ", SaidBySalon[^1]);
        Assert.Contains("must be a gate", SaidBySalon[^1]);

        Propose(repo, "- [ ] [[g]] Seven.\n- [ ] [[d]] {after c, e, g; gate} Land.");
        PlanChanges.Reject(Source(repo), One, 2, "Too \"much\".", TimeProvider.System);
        news.Due();
        Assert.Equal("The user declined change 2 to the plan: \"Too 'much'.\" The plan stays as it was approved.", SaidBySalon[^1]);
    }

    private static FakeToolCall TakesBack(string why = "A mistake.") => new() { Tool = Owner.WithdrawChange, Select = [why] };

    /// <summary>A turn that the person's words give the owner.</summary>
    private Task<bool> ToldTurn(SimulatedTestRepo repo, FakeToolCall call)
    {
        TestEngine.Conversations().Say(Room(repo).Settings, ConversationState.Human, "Go on.");
        return OwnerTurn(repo, "", call);
    }

    [Fact]
    public async Task A_change_its_owner_takes_back_frees_what_it_held_and_is_not_approved_after()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Propose(repo, "- [ ] [[c]] Three, and more.");
        Assert.Equal(["TST-PL-1a"], Next(scheduler));

        await ToldTurn(repo, TakesBack());

        Assert.Contains("change 1, which waited", Assert.Single(Said(Owner.WithdrawChange)));
        Assert.Null(State(repo).Change);
        Assert.Empty(State(repo).Decided);
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(scheduler));
        Assert.Contains("took change 1 of TST-PL-1 back: A mistake.", Assert.Throws<SalonSetupException>(() => PlanChanges.Approve(Source(repo), One, 1, TimeProvider.System)).Message);
        Assert.Contains("took change 1 of TST-PL-1 back: A mistake.", Assert.Throws<SalonSetupException>(() => PlanChanges.Reject(Source(repo), One, 1, null, TimeProvider.System)).Message);

        var output = new StringWriter();
        TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("Change 1 was taken back by the plan's owner: A mistake.", output.ToString());

        Propose(repo, "- [ ] [[c]] Three, and more.");
        Assert.Null(State(repo).TakenBack);
        PlanChanges.Approve(Source(repo), One, 2, TimeProvider.System);
        await ToldTurn(repo, TakesBack());
        Assert.Contains("Change 2 of TST-PL-1 was decided: the user approved it.", Said(Owner.WithdrawChange)[^1]);
    }

    [Fact]
    public async Task A_gate_that_a_change_held_is_shown_again_once_its_owner_takes_the_change_back()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        Assert.Null(await scheduler.CheckAsync(One));
        var shown = State(repo).Landing!;
        Propose(repo, "- [ ] [[b]] {after a; gate} Land it.");
        Assert.Null(State(repo).Landing);

        await ToldTurn(repo, TakesBack());

        Assert.Null(await scheduler.CheckAsync(One));
        Assert.Equal(shown, State(repo).Landing);
    }

    [Fact]
    public async Task A_change_taken_back_before_it_is_put_is_never_put_though_the_ask_was_read_already()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.Empty(news.Due());
        await ToldTurn(repo, Proposes("- [ ] [[c]] Three, and more."));
        var (plan, ask) = Assert.Single(news.Asks());
        await ToldTurn(repo, TakesBack());

        var put = news.Propose(plan, ask);
        news.Settled(plan, ask, put.Done, put.Message);

        Assert.Contains("not yet put", Assert.Single(Said(Owner.WithdrawChange)));
        Assert.Empty(Log(repo).Read().OfType<ChangeProposed>());
        Assert.Empty(Conversation.Asks);
        Assert.DoesNotContain(SaidBySalon, line => line.Contains("was not put", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_change_taken_back_between_the_put_and_the_settling_is_taken_back_from_the_plans_log()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.Empty(news.Due());
        await ToldTurn(repo, Proposes("- [ ] [[c]] Three, and more."));
        var (plan, ask) = Assert.Single(news.Asks());
        var put = news.Propose(plan, ask);

        await ToldTurn(repo, TakesBack());
        news.Settled(plan, ask, put.Done, put.Message);

        Assert.Null(State(repo).Change);
        Assert.Equal(1, State(repo).TakenBack?.Number);
        Assert.Empty(Conversation.Asks);
        Assert.DoesNotContain(SaidBySalon, line => line.Contains("is put to the user", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task An_ask_put_and_not_settled_is_not_put_again_though_the_same_lines_asked_anew_are(bool declined)
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.Empty(news.Due());
        await ToldTurn(repo, Proposes("- [ ] [[c]] Three, and more."));
        var (plan, ask) = Assert.Single(news.Asks());
        news.Propose(plan, ask);
        if (declined)
        {
            PlanChanges.Reject(Source(repo), One, 1, null, TimeProvider.System);
        }

        var again = news.Propose(plan, ask);
        news.Settled(plan, ask, again.Done, again.Message);

        Assert.Equal((true, "It is change 1."), again);
        Assert.Single(Log(repo).Read().OfType<ChangeProposed>());
        Assert.Equal(declined ? null : 1, State(repo).Change?.Number);
        Assert.Empty(Conversation.Asks);
        Assert.Contains("Your change to the plan is put to the user. It is change 1.", SaidBySalon);

        await ToldTurn(repo, Proposes("- [ ] [[c]] Three, and more."));
        var (_, anew) = Assert.Single(news.Asks());

        Assert.Equal((true, "It is change 2."), news.Propose(plan, anew));
        Assert.Equal(2, State(repo).Change?.Number);
    }

    private sealed class Starting : Salon.Host.IPlanCommands
    {
        public Task<Salon.UI.CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new Salon.UI.CommandOutcome(true, ""));
    }

    [Fact]
    public async Task After_a_rejected_landing_an_approved_proposal_of_the_same_steps_has_them_start_again()
    {
        using var repo = Approved();
        var news = News(repo);
        Assert.Empty(news.Due());
        var scheduler = Scheduler(repo);
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "t", "TST-PL-1a")).Outcome);
        Assert.Empty(Next(scheduler));
        Assert.Null(await scheduler.CheckAsync(One));
        PlanLandings.Reject(Source(repo), One, "Not this way.", TimeProvider.System);
        Assert.True(State(repo).Tasks.Single().Discarded);
        Assert.Empty(Next(scheduler));

        news.Due();
        Assert.Contains($"Make one proposal with `{Owner.ProposeChange}`", SaidBySalon[^1]);
        await OwnerTurn(repo, "reverted the landing", Proposes("", "The same steps, done another way."));
        var (plan, ask) = Assert.Single(news.Asks());
        Assert.Equal((true, "It is change 1."), news.Propose(plan, ask));
        Assert.Equal(["The same steps again."], State(repo).Change!.Difference);
        Assert.Empty(Next(scheduler));
        var output = new StringWriter();
        TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("until a change its owner proposes is approved, or it is declined", output.ToString());
        Assert.Contains("Change 1 waits on you: The same steps, done another way.", output.ToString());

        var tip = Tip(repo);
        PlanChanges.Approve(Source(repo), One, 1, TimeProvider.System);

        Assert.Equal(tip, Tip(repo));
        var state = State(repo);
        Assert.Null(state.Rejected);
        Assert.Null(state.TaskOf("a"));
        Assert.Equal(["TST-PL-1a", "TST-PL-1c"], Next(scheduler));
        Assert.Equal(TaskOutcome.Approved, (await Start(repo, "v", "TST-PL-1a")).Outcome);
        Assert.Contains("- [x] [[a]] {by TST-TK-2} One.", repo.Show("tst/pl-1", Document));
        Assert.Equal("v", State(repo).TaskOf("a")!.TaskId);
    }

    [Fact]
    public async Task A_step_merged_after_a_gate_landed_starts_again_once_a_later_landing_is_rejected_and_a_change_approved()
    {
        using var repo = Approved();
        var scheduler = Scheduler(repo);
        await Start(repo, "t", "TST-PL-1a");
        Next(scheduler);
        Assert.Null(await scheduler.CheckAsync(One));
        // Its check fails, so it is not merged until it is retried.
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1c"] });
        PlanLandings.Approve(Source(repo), One, TimeProvider.System, repo.Source);
        await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass, and more")))).RetryAsync("u");
        Next(scheduler);
        Assert.Null(await scheduler.CheckAsync(One));
        PlanLandings.Reject(Source(repo), One, "Not this way.", TimeProvider.System);

        Assert.Empty(Propose(repo, "", why: "The same steps, done another way.").Refusals);
        PlanChanges.Approve(Source(repo), One, 1, TimeProvider.System);

        Assert.Equal(["TST-PL-1c"], Next(scheduler));
    }

    [Fact]
    public void A_gate_that_a_waiting_change_alters_is_not_shown_and_tasks_landed_are_not_discarded_by_a_later_rejection()
    {
        var state = (PlanState.Initial with { ApprovedAt = Noon })
            .Apply(new TaskDispatched { Seq = 1, TaskId = "t", Address = "TST-TK-1", Steps = ["a"] })
            .Apply(new TaskMerged { Seq = 2, TaskId = "t", Commit = "1111" });
        Assert.True(state.LandingDue("b", "1111"));

        var waiting = state.Apply(new ChangeProposed { Seq = 3, Change = 1, Lines = "x", Touches = ["b"] });
        Assert.False(waiting.LandingDue("b", "1111"));
        Assert.True(waiting.LandingDue("d", "1111"));
        Assert.Null(waiting.Apply(new PlanDeclined { Seq = 4, Commit = "1111", Tag = "x" }).Change);

        var later = state
            .Apply(new LandingMerged { Seq = 3, Gate = "b", Commit = "2222", From = "0000" })
            .Apply(new TaskDispatched { Seq = 4, TaskId = "u", Address = "TST-TK-2", Steps = ["c"] })
            .Apply(new TaskMerged { Seq = 5, TaskId = "u", Commit = "3333" })
            .Apply(new LandingRejected { Seq = 6, Gate = "d", Commit = "3333", Tag = "x", To = "2222" });
        Assert.Equal([false, true], later.Tasks.Select(task => task.Discarded));
        Assert.Equal("t", later.TaskOf("a")?.TaskId);
        Assert.Null(later.TaskOf("c"));
        var approved = later.Apply(new ChangeProposed { Seq = 7, Change = 1, Lines = "" }).Apply(new ChangeApproved { Seq = 8, Change = 1, Steps = [], Commit = "2222", Budget = 5 });
        Assert.True(approved is { Rejected: null, Change: null, Changes: 1, Budget: 5 });
    }

    [Fact]
    public void A_rejected_landing_sets_back_work_started_before_the_last_landing_and_merged_after_it()
    {
        var state = (PlanState.Initial with { ApprovedAt = Noon })
            .Apply(new TaskDispatched { Seq = 1, TaskId = "t", Address = "TST-TK-1", Steps = ["a"] })
            .Apply(new TaskDispatched { Seq = 2, TaskId = "u", Address = "TST-TK-2", Steps = ["c"] })
            .Apply(new TaskDispatched { Seq = 3, TaskId = "v", Address = "TST-TK-3", Steps = ["e"] })
            .Apply(new TaskDropped { Seq = 4, TaskId = "v" })
            .Apply(new TaskMerged { Seq = 5, TaskId = "t", Commit = "1111" })
            .Apply(new LandingMerged { Seq = 6, Gate = "b", Commit = "2222", From = "0000" })
            .Apply(new TaskMerged { Seq = 7, TaskId = "u", Commit = "3333" })
            .Apply(new TaskSentBack { Seq = 8, TaskId = "t", Note = "Again.", By = "test" })
            .Apply(new TaskSentBack { Seq = 9, TaskId = "u", Note = "Again.", By = "test" })
            .Apply(new LandingRejected { Seq = 10, Gate = "d", Commit = "3333", Tag = "x", To = "2222" });

        Assert.Equal([false, true, false], state.Tasks.Select(task => task.Discarded));
        Assert.Equal("t", state.TaskOf("a")?.TaskId);
        Assert.Null(state.TaskOf("c"));
        Assert.Equal(["t"], state.SentBack.Select(note => note.TaskId));
    }
}
