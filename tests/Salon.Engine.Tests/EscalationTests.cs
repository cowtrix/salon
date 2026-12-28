using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Host;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class EscalationTests : IDisposable
{
    private const string Key = "atlas";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Plan = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public void Dispose()
    {
        _data.Dispose();
        _sessions.Dispose();
    }

    private OwnerNews News(SimulatedTestRepo repo) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source);

    private OwnerRoom Room(SimulatedTestRepo repo) => TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", sourceControl: repo.Source);

    private DeskRoom Desk(SimulatedTestRepo repo) => TestEngine.DeskRoom(_data.Path, Key, repo.Root, ["direct", "reviewed"], "model-a", sourceControl: repo.Source);

    private FakeProvider Provider(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] });

    private ConversationState Conversation => ConversationHost.Read(OwnerRoom.Folder(_data.Path, Key, One));

    private ConversationState DeskConversation => ConversationHost.Read(DeskRoom.Folder(_data.Path, Key));

    private static string[] Salon(ConversationState conversation) => [.. conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private static string Answers(ConversationState conversation) =>
        string.Join(" ", conversation.Lines.Where(l => l.From == ConversationState.Agent).Select(l => l.Text));

    private static IReadOnlyList<EscalationPass> Passes(SimulatedTestRepo repo) => new PlanLog(repo.Root, One).State().Passes;

    private static void Stamped(EventStore store, TaskEvent e) =>
        store.Append(e with { Seq = ConversationState.Fold(store.ReadAll()).LastSeq + 1, At = DateTimeOffset.UtcNow });

    private static FakeReply Calls(string when, params FakeToolCall[] calls) => new() { When = when, ToolCalls = [.. calls] };

    private static FakeToolCall PassUp(string about, string line) => new() { Tool = Escalations.Tool, Select = [about, line] };

    private static FakeToolCall PassUp(string about, string line, string title, string act) => new() { Tool = Escalations.Tool, Select = [about, line, title, act] };

    private Task<bool> OwnerTurn(SimulatedTestRepo repo, params FakeReply[] replies) => Room(repo).RunTurnAsync(TestEngine.Conversations(Provider(replies)));

    private async Task<bool> DeskTurn(SimulatedTestRepo repo, params FakeReply[] replies)
    {
        var (room, host) = (Desk(repo), TestEngine.Conversations(Provider(replies)));
        return await host.RunTurnAsync(room.Settings, room.Tools(host), first: () => room.ReportTasks(host), wakes: room.EscalationDue);
    }

    private static string Show(SimulatedTestRepo repo)
    {
        var output = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, output, repo.Source).Show("TST-PL-1", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null));
        return output.ToString();
    }

    /// <summary>A plan whose step a is merged by task t and whose step b has task u, which waits escalated and of which the owner is told.</summary>
    private async Task<(SimulatedTestRepo Repo, OwnerNews News)> OneEscalated()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        var news = News(repo);
        Assert.Empty(news.Due());
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1b"] });
        Assert.Single(news.Due());
        return (repo, news);
    }

    /// <summary>Retries the task's stop and stops it again with no attempt made, as a cause that still stands does.</summary>
    private static void StopAgain(SimulatedTestRepo repo, string taskId)
    {
        var store = new EventStore(Path.Combine(repo.TasksDirectory, taskId, "events.jsonl"));
        var step = store.ReadAll().OfType<Escalated>().Last().StepId;
        Stamped(store, new Retried { StepId = step, From = step, By = "person", BeforeRun = true });
        Stamped(store, new Escalated { StepId = step, Reason = "Still barred.", BeforeRun = true });
    }

    [Fact]
    public async Task An_escalation_repeated_with_no_new_attempt_is_told_to_the_owner_once_more()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        int Told() => Salon(Conversation).Count(l => l.Contains("escalated"));
        Assert.Equal(1, Told());

        StopAgain(repo, "u");
        news.Due();
        news.Due();

        Assert.Equal(2, Told());
    }

    [Fact]
    public async Task An_escalation_repeated_with_no_new_attempt_is_told_to_the_desk_once_more()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Direct, new TaskOptions { TaskId = "v", DispatchedBy = Core.Desk.Dispatcher });
        var (room, host) = (Desk(repo), TestEngine.Conversations());
        room.ReportTasks(host);
        Assert.False(room.EscalationDue());

        StopAgain(repo, "v");

        Assert.True(room.EscalationDue());
        room.ReportTasks(host);
        room.ReportTasks(host);
        Assert.Equal(2, Salon(DeskConversation).Length);
        Assert.False(room.EscalationDue());
    }

    [Fact]
    public async Task An_owner_stopped_at_the_usage_limit_is_due_again_once_it_resets_with_nothing_else_happening()
    {
        var (repo, _) = await OneEscalated();
        using var disposed = repo;
        var resets = TimeProvider.System.GetUtcNow() + TimeSpan.FromHours(1);
        await OwnerTurn(repo, new FakeReply { When = "escalated", Limit = new FakeLimit { ResetsAt = resets } });
        OwnerNews At(DateTimeOffset now) => TestEngine.OwnerNews(_data.Path, Key, repo.Root, repo.Source, new HardeningTests.FixedTime(now));

        Assert.Empty(At(resets - TimeSpan.FromSeconds(1)).Due());
        Assert.NotEqual(0, Assert.Single(At(resets).Due()).Limited);
    }

    [Fact]
    public async Task An_escalation_the_owner_passes_up_goes_to_the_desk_and_from_the_desk_to_the_user_each_with_its_line()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        var told = Salon(Conversation).Single(l => l.Contains("escalated"));
        Assert.EndsWith(Escalations.OwnerEnding("TST-TK-2"), told);
        Assert.Null(news.Pass());
        Assert.Empty(Passes(repo));
        Assert.Empty(Salon(DeskConversation));

        await OwnerTurn(repo, Calls("escalated", PassUp("TST-TK-2", "  The step asks for a file\n outside the territory.  ")));

        Assert.Contains("pass_up said: Recorded.", Answers(Conversation));
        // Who it went to: the one word that differs between the two answers.
        Assert.Contains("Desk", Answers(Conversation));
        Assert.Empty(Passes(repo));
        var due = news.Pass();
        var pass = Assert.Single(Passes(repo));
        Assert.Equal((Escalations.Owner, "The step asks for a file outside the territory.", Escalations.Said, "TST-TK-2"), (pass.From, pass.Line, pass.How, pass.About));
        Assert.StartsWith("task:u:escalated:", pass.Key);
        var said = Assert.Single(Salon(DeskConversation));
        Assert.Contains("TST-PL-1", said);
        Assert.Contains("`TST-TK-2`", said);
        Assert.Contains("\"The step asks for a file outside the territory.\"", said);
        Assert.Contains("`about` `TST-PL-1/TST-TK-2`", said);
        Assert.Equal((DeskConversation.Pending.Last().Seq, (int?)null, 0L, 0), due);
        Assert.Equal(due, news.Pass());
        Assert.Single(Salon(DeskConversation));
        Assert.Single(Passes(repo));
        Assert.Contains("With the Desk: Task `TST-TK-2`", Show(repo));

        Assert.True(await DeskTurn(repo, Calls("did not settle", PassUp("TST-PL-1/TST-TK-2", "The territory is the user's to widen."))));

        Assert.Contains("pass_up said: Recorded.", Answers(DeskConversation));
        Assert.Contains("the user", Answers(DeskConversation));
        Assert.Null(news.Pass());
        Assert.Null(news.Pass());
        Assert.Equal(2, Passes(repo).Count);
        Assert.Equal((Escalations.Desk, "The territory is the user's to widen.", Escalations.Said), (Passes(repo)[1].From, Passes(repo)[1].Line, Passes(repo)[1].How));
        Assert.Equal(Escalations.User, Escalations.With(Passes(repo), pass.Key));
        var shown = Show(repo);
        Assert.Contains("Waits on you: Task `TST-TK-2`", shown);
        Assert.Contains("  The plan's owner passed it up, saying: \"The step asks for a file outside the territory.\"", shown);
        Assert.Contains("  The Desk passed it up, saying: \"The territory is the user's to widen.\"", shown);
        Assert.Single(Salon(DeskConversation));
    }

    [Fact]
    public async Task An_owner_whose_turn_ends_with_nothing_done_passes_the_escalation_up_by_itself_and_so_does_the_desk()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;

        Assert.Null(news.Pass());
        Assert.Empty(Passes(repo));

        await OwnerTurn(repo);

        Assert.NotNull(news.Pass());
        var pass = Assert.Single(Passes(repo));
        Assert.Equal((Escalations.Owner, "", Escalations.Unanswered), (pass.From, pass.Line, pass.How));
        // Here and below, the words tell an unanswered turn from a failed one, in what the next one up is told.
        Assert.Contains("ended its turn with nothing done about it", Assert.Single(Salon(DeskConversation)));

        Assert.True(await DeskTurn(repo));
        TestEngine.Conversations().Say(Desk(repo).Settings, ConversationState.Human, "Something else, which no turn has answered.");

        Assert.Null(news.Pass());
        Assert.Equal((Escalations.Desk, "", Escalations.Unanswered), (Passes(repo)[1].From, Passes(repo)[1].Line, Passes(repo)[1].How));
        Assert.Contains("  The Desk ended its turn with nothing done about it", Show(repo));
    }

    [Fact]
    public async Task A_turn_that_fails_or_cannot_be_given_passes_the_escalation_up_and_is_recorded_as_that()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;

        await OwnerTurn(repo, new FakeReply { When = "escalated", Succeeded = false });

        Assert.NotNull(news.Pass());
        Assert.Equal((Escalations.Owner, Escalations.Failed), (Passes(repo)[0].From, Passes(repo)[0].How));
        // The failed turn's words, as against the unanswered one's.
        Assert.Contains("had no turn on it that ended well", Assert.Single(Salon(DeskConversation)));
        Assert.NotNull(news.Pass());
        Assert.Single(Passes(repo));

        news.DeskRefused("The Desk could not be given a turn: no salon");

        Assert.Null(news.Pass());
        Assert.Equal((Escalations.Desk, Escalations.Failed), (Passes(repo)[1].From, Passes(repo)[1].How));
        Assert.Contains("  The Desk had no turn on it that ended well", Show(repo));
    }

    [Fact]
    public async Task An_owner_that_could_not_be_given_a_turn_passes_the_escalation_up()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;

        news.Refused(One, "The owner could not be given a turn: no salon");

        Assert.NotNull(news.Pass());
        Assert.Equal((Escalations.Owner, Escalations.Failed), (Passes(repo)[0].From, Passes(repo)[0].How));
    }

    [Fact]
    public async Task What_the_owner_acts_on_is_not_passed_up_unless_what_it_asked_could_not_be_done_and_it_then_does_nothing()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;

        await OwnerTurn(repo, Calls("escalated", new FakeToolCall { Tool = Owner.RetryTask, Select = ["u", "Again.", ""] }, PassUp("TST-TK-2", "No.")));

        Assert.Contains("You have asked salon to do something about that", Answers(Conversation));
        Assert.Empty(Conversation.Passed);
        var ask = Assert.Single(Conversation.Asks);
        Assert.StartsWith("task:u:escalated:", ask.About);
        Assert.Null(news.Pass());
        Assert.Empty(Passes(repo));

        news.Settled(One, ask, false, "the task is gone.");

        Assert.Empty(Conversation.ActedOn);
        Assert.Null(news.Pass());
        Assert.Empty(Passes(repo));

        await OwnerTurn(repo);

        Assert.NotNull(news.Pass());
        Assert.Equal((Escalations.Owner, Escalations.Unanswered), (Passes(repo)[0].From, Passes(repo)[0].How));
    }

    [Fact]
    public void What_is_told_during_a_turn_that_then_fails_waits_for_a_turn_of_its_own()
    {
        var before = ConversationState.Initial
            .Apply(new Said { Seq = 1, From = ConversationState.Salon, Text = "earlier" })
            .Apply(new TurnStarted { Seq = 2, Turn = 1, SessionId = "s", UpTo = 1 })
            .Apply(new Said { Seq = 3, From = ConversationState.Salon, Text = "told during the turn" })
            .Apply(new TurnFinished { Seq = 4, Turn = 1, Succeeded = false, Problem = "no" });

        Assert.Null(Escalations.Ended(before, 3, held: false));
        Assert.True(Owner.Waits(before.Apply(new OwnerTold { Seq = 5, Key = "k", Line = 3 }), "k"));
        Assert.False(Owner.Waits(before.Apply(new OwnerTold { Seq = 5, Key = "k", Line = 1 }), "k"));
        var again = before.Apply(new TurnStarted { Seq = 5, Turn = 2, SessionId = "s", UpTo = 3 }).Apply(new TurnFinished { Seq = 6, Turn = 2, Succeeded = false, Problem = "no" });
        Assert.Equal(Escalations.Failed, Escalations.Ended(again, 3, held: false));
        Assert.Equal(Escalations.Failed, Escalations.Ended(again, 1, held: false));

        var cutOff = before.Apply(new TurnStarted { Seq = 5, Turn = 2, SessionId = "s", UpTo = 3 });
        Assert.Null(Escalations.Ended(cutOff, 3, held: false));
        Assert.Equal(Escalations.Failed, Escalations.Ended(cutOff.Apply(new TurnRefused { Seq = 6, Problem = "could not be given" }), 3, held: false));
    }

    [Fact]
    public async Task An_escalation_told_while_the_owners_turn_is_under_way_is_not_passed_up_when_that_turn_fails()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).GiveUpAsync("u");
        var settings = Room(repo).Settings;
        var store = new EventStore(Path.Combine(settings.Directory, ConversationHost.LogFile));
        Stamped(store, new TurnStarted { Turn = 1, SessionId = "s", UpTo = Conversation.Pending.Last().Seq });
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new BranchChecked { Commit = "1111111111111111", TaskId = "t", Failed = "build", Output = "no" });
        Assert.Single(news.Due());
        Stamped(store, new TurnFinished { Turn = 1, Succeeded = false, Problem = "no" });

        Assert.Null(news.Pass());
        Assert.Empty(Passes(repo));
        Assert.Single(news.Due());

        await OwnerTurn(repo, new FakeReply { When = "failed on the plan's branch", Succeeded = false });

        Assert.NotNull(news.Pass());
        Assert.Equal(("branch", Escalations.Owner, Escalations.Failed), (Passes(repo)[0].About, Passes(repo)[0].From, Passes(repo)[0].How));
    }

    [Fact]
    public async Task A_desk_whose_turn_was_cut_off_is_asked_again_and_the_escalation_then_goes_up_as_failed()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        await OwnerTurn(repo);
        var first = news.Pass();
        Assert.NotNull(first);
        var store = new EventStore(Path.Combine(DeskRoom.Folder(_data.Path, Key), ConversationHost.LogFile));
        Stamped(store, new TurnStarted { Turn = 1, SessionId = "s", UpTo = first!.Value.UpTo });

        var due = news.Pass();

        Assert.Equal((first.Value.UpTo, (int?)1, 0L, 0), due);
        Assert.Single(Passes(repo));

        Assert.False(await DeskTurn(repo));

        Assert.Null(news.Pass());
        Assert.Equal((Escalations.Desk, Escalations.Failed), (Passes(repo)[1].From, Passes(repo)[1].How));
    }

    [Fact]
    public async Task Bringing_a_task_up_to_date_holds_its_escalation_only_until_it_is_done_and_what_went_up_is_no_longer_the_owners()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;

        await OwnerTurn(repo, Calls("escalated", new FakeToolCall { Tool = Owner.UpdateTask, Select = ["u"] }));

        Assert.Single(Conversation.ActedOn);
        Assert.Null(news.Pass());
        news.Settled(One, Assert.Single(Conversation.Asks), true, "");
        Assert.Empty(Conversation.ActedOn);
        Assert.Null(news.Pass());
        Assert.Empty(Passes(repo));

        await OwnerTurn(repo);

        Assert.NotNull(news.Pass());
        Assert.Equal(Escalations.Unanswered, Assert.Single(Passes(repo)).How);

        TestEngine.Conversations().Say(Room(repo).Settings, ConversationState.Human, "Try it again.");
        await OwnerTurn(repo, Calls("Try it again", new FakeToolCall { Tool = Owner.RetryTask, Select = ["u", "", ""] }));

        Assert.Contains("It is no longer yours to act on.", Answers(Conversation));
        Assert.Empty(Conversation.Asks);
    }

    [Fact]
    public async Task A_check_failed_on_the_plans_branch_goes_up_as_a_tasks_escalation_does()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).GiveUpAsync("u");
        await OwnerTurn(repo);
        var log = new PlanLog(repo.Root, One);
        log.Append(TimeProvider.System, _ => new BranchChecked { Commit = "1111111111111111", TaskId = "t", Failed = "build", Output = "no" });
        Assert.Single(news.Due());
        Assert.Contains("`about` `branch`", Salon(Conversation)[^1]);

        await OwnerTurn(repo, Calls("failed on the plan's branch", PassUp("branch", "The build is broken by what was merged.")));

        Assert.NotNull(news.Pass());
        Assert.Equal(("branch:task:1111111111111111", "branch", Escalations.Said), (Passes(repo)[0].Key, Passes(repo)[0].About, Passes(repo)[0].How));
        Assert.Contains("`about` `TST-PL-1/branch`", Assert.Single(Salon(DeskConversation)));

        await DeskTurn(repo, Calls("did not settle", PassUp("TST-PL-1/branch", "Nothing outside the plan caused it.")));

        Assert.Null(news.Pass());
        Assert.Contains("Waits on you: The check `build` failed on the plan's branch", Show(repo));
    }

    [Fact]
    public void A_conflict_whose_mend_ended_is_an_escalation_under_a_key_of_its_own()
    {
        var conflicted = PlanState.Initial with { Plan = "TST-PL-1", Conflict = new BranchConflict("4444", "5555", ["src/a.cs"]) };
        var mending = conflicted with { Tasks = [new PlanTask("m", "TST-TK-3", []) { Mend = "5555" }] };
        var ended = conflicted with { Tasks = [new PlanTask("m", "TST-TK-3", []) { Mend = "5555", Dropped = true }] };

        Assert.Equal(["conflict:5555"], Owner.Escalations(conflicted, null, []).Select(e => e.Key));
        Assert.Empty(Owner.Escalations(mending, null, []));
        Assert.Equal([("conflict:5555:unmended:1", "conflict")], Owner.Escalations(ended, null, []).Select(e => (e.Key, e.About)));
        Assert.Equal(["conflict:5555", "conflict:5555:unmended:1", "ended:m"], Owner.Events(ended, null, [], _ => []).Select(e => e.Key).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task Passing_up_is_refused_for_what_was_not_told_for_a_line_out_of_bounds_and_for_what_has_gone_up()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;

        await OwnerTurn(repo, Calls(
            "escalated",
            PassUp("TST-TK-1", "Why."),
            PassUp("budget", "Why."),
            PassUp("TST-TK-2", "  "),
            PassUp("TST-TK-2", new string('x', Escalations.LineLimit + 1)),
            new FakeToolCall { Tool = Escalations.Tool, Select = ["TST-TK-2"] },
            PassUp("u", "By its id."),
            PassUp("TST-TK-2", "Again.")));

        var answers = Conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.Contains("pass_up said", StringComparison.Ordinal)).Select(l => l.Text).ToList();
        Assert.Equal(7, answers.Count);
        Assert.Contains("'TST-TK-1' names nothing of TST-PL-1", answers[0]);
        Assert.Contains("'budget' names nothing of TST-PL-1", answers[1]);
        Assert.Contains("Say in a line why", answers[2]);
        Assert.Contains($"The line is {Escalations.LineLimit + 1} characters", answers[3]);
        Assert.Contains("not how this tool is called", answers[4]);
        Assert.Contains("Recorded.", answers[5]);
        Assert.Contains("That has already gone up.", answers[6]);
        Assert.Equal("By its id.", Assert.Single(Conversation.Passed).Value);
        Assert.NotNull(news.Pass());

        await DeskTurn(repo, Calls(
            "did not settle",
            PassUp("TST-TK-2", "No plan."),
            PassUp("TST-PL-2/TST-TK-2", "Another plan."),
            PassUp("TST-PL-1/budget", "Not told."),
            PassUp("TST-PL-1/TST-TK-2", ""),
            PassUp("TST-PL-1/u", "By its id."),
            PassUp("TST-PL-1/TST-TK-2", "Again.")));

        answers = [.. DeskConversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.Contains("pass_up said", StringComparison.Ordinal)).Select(l => l.Text)];
        Assert.Equal(6, answers.Count);
        Assert.Contains("Give `about` as salon gave it", answers[0]);
        Assert.Contains("names nothing salon has told you of", answers[1]);
        Assert.Contains("names nothing salon has told you of", answers[2]);
        Assert.Contains("Say in a line", answers[3]);
        Assert.Contains("Recorded.", answers[4]);
        Assert.Contains("names nothing salon has told you of", answers[5]);
        Assert.Null(news.Pass());
        Assert.Equal("By its id.", Passes(repo)[1].Line);
    }

    private static FakeToolCall Drafted(string act, string target, params string[] about) =>
        new() { Tool = DraftActs.Tool, Select = [act, target, "Name the check.", .. about] };

    [Fact]
    public async Task A_message_is_tied_only_to_a_standing_matter_of_its_plan_that_salon_told_the_Desk_of()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        new ConversationHost(provider: null, TimeProvider.System).Say(Desk(repo).Settings, ConversationState.Human, "draft early");
        await DeskTurn(repo, Calls("draft early", Drafted("message", "TST-PL-1", "TST-PL-1/TST-TK-2")));
        await OwnerTurn(repo, Calls("escalated", PassUp("TST-TK-2", "Why.")));
        news.Pass();
        var options = """
            [{"label":"one","leadsTo":"x","costToUndo":"none","draft":{"act":"message","target":"TST-PL-1","text":"Words.","about":"TST-PL-1/TST-TK-2"}},
             {"label":"two","leadsTo":"y","costToUndo":"none"}]
            """;

        await DeskTurn(repo, Calls(
            "did not settle",
            Drafted("message", "TST-PL-1", "TST-PL-1/budget"),
            Drafted("message", "TST-PL-1", "TST-PL-2/TST-TK-2"),
            Drafted("retry_with_note", "TST-TK-2", "TST-PL-1/TST-TK-2"),
            Drafted("message", "TST-PL-1"),
            Drafted("message", "TST-PL-1", "TST-PL-1/TST-TK-2"),
            PassUp("TST-PL-1/TST-TK-2", "Yours."),
            Drafted("message", "TST-PL-1", "TST-PL-1/u"),
            new FakeToolCall { Tool = Questions.Choose, Select = ["Which?", options, "", "", ""] }));

        var answers = Said(DeskConversation, DraftActs.Tool);
        Assert.Equal(7, answers.Length);
        Assert.Contains("has not told you of", answers[0]);
        Assert.Contains("names stands now", answers[1]);
        Assert.Contains("is a matter of TST-PL-2", answers[2]);
        Assert.Contains("ties only a message", answers[3]);
        Assert.Contains("`TST-PL-1/TST-TK-2` waits with you", answers[4]);
        Assert.DoesNotContain("waits with you", answers[5]);
        Assert.Contains("Recorded as draft", answers[6]);
        var key = Passes(repo)[0].Key;
        Assert.Equal([null, key, key], DeskConversation.Drafts.Select(d => DraftActs.TiedProblem(d.Made.Subject)));
        var offered = Assert.Single(DeskConversation.Forks).Put.Options[0].Draft!;
        Assert.Equal(key, DraftActs.TiedProblem(offered.Subject));

        new ConversationHost(provider: null, TimeProvider.System).Say(Desk(repo).Settings, ConversationState.Human, "take it back");
        await DeskTurn(repo, Calls("take it back", new FakeToolCall { Tool = Core.Desk.WithdrawDraft, Select = [offered.Id, "Not needed."] }));

        Assert.Contains("not live", Assert.Single(Said(DeskConversation, Core.Desk.WithdrawDraft)));
    }

    [Fact]
    public async Task Passing_up_is_refused_for_a_title_that_is_too_long_and_for_a_suggested_act_that_is_never_offered()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        var good = "{\"act\":\"retry\",\"reason\":\"The failure was a fault of the machine.\"}";

        await OwnerTurn(repo, Calls(
            "escalated",
            PassUp("TST-TK-2", "Why.", new string('t', AgentReports.LongestTitle + 1), good),
            PassUp("TST-TK-2", "Why.", "Title", "{\"act\":\"decline\",\"reason\":\"No.\"}"),
            PassUp("TST-TK-2", "Why.", "Title", "{\"act\":\"revert\",\"reason\":\"No.\"}"),
            PassUp("TST-TK-2", "Why.", "Title", "{\"act\":\"add budget\",\"amount\":0,\"reason\":\"More.\"}"),
            PassUp("TST-TK-2", "Why.", "Title", "{\"act\":\"add budget\",\"amount\":999999999,\"reason\":\"More.\"}"),
            PassUp("TST-TK-2", "Why.", "Title", $"{{\"act\":\"retry\",\"reason\":\"{new string('r', AgentReports.LongestReason + 1)}\"}}"),
            PassUp("TST-TK-2", "Why.", "Title", good)));

        var answers = Conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.Contains("pass_up said", StringComparison.Ordinal)).Select(l => l.Text).ToList();
        Assert.Equal(7, answers.Count);
        Assert.Contains($"{AgentReports.LongestTitle + 1} characters", answers[0]);
        Assert.Contains("Decline is never suggested", answers[1]);
        Assert.Contains("Revert is never suggested", answers[2]);
        Assert.Contains("more than zero", answers[3]);
        Assert.Contains("more than the budget", answers[4]);
        Assert.Contains($"{AgentReports.LongestReason + 1} characters", answers[5]);
        Assert.Contains("Recorded.", answers[6]);
        Assert.NotNull(news.Pass());
        var pass = Assert.Single(Passes(repo));
        Assert.Equal("Title", pass.Title);
        Assert.Equal("retry", pass.Suggestion?.Act);
    }

    [Fact]
    public async Task An_escalation_passed_up_with_two_arguments_has_no_title_and_no_suggestion()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;

        await OwnerTurn(repo, Calls("escalated", PassUp("TST-TK-2", "Why.")));
        Assert.NotNull(news.Pass());

        var pass = Assert.Single(Passes(repo));
        Assert.Equal("", pass.Title);
        Assert.Null(pass.Suggestion);
    }

    [Fact]
    public async Task What_no_longer_waits_is_not_passed_up_and_is_not_shown()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        await OwnerTurn(repo, Calls("escalated", PassUp("TST-TK-2", "Why.")));
        Assert.NotNull(news.Pass());
        Assert.Contains("With the Desk", Show(repo));

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).GiveUpAsync("u");

        Assert.DoesNotContain("With the Desk", Show(repo));
        await DeskTurn(repo);
        Assert.Null(news.Pass());
        Assert.Single(Passes(repo));
    }

    [Fact]
    public async Task What_had_happened_before_the_owner_began_is_not_passed_up()
    {
        var repo = new SimulatedTestRepo();
        using var _ = repo;
        repo.ConfigureUserName("test");
        repo.Write(Document, Plan);
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Direct, new TaskOptions { TaskId = "u", Steps = ["TST-PL-1b"] });
        var news = News(repo);

        Assert.Empty(news.Due());
        Assert.Null(news.Pass());

        Assert.Empty(Passes(repo));
        Assert.Empty(Salon(DeskConversation));
    }

    [Fact]
    public void What_waits_on_someone_is_named_and_what_is_only_news_or_is_being_mended_is_not()
    {
        var state = PlanState.Initial with
        {
            Plan = "TST-PL-1",
            Tasks = [new PlanTask("t", "TST-TK-1", ["a"]) { Merged = "9999" }, new PlanTask("m", "TST-TK-3", []) { Mend = "5555" }],
            TaskEscalation = new BranchEscalation("1111", "t", "build", "no"),
            Conflict = new BranchConflict("4444", "5555", ["src/a.cs"]),
            Landed = [new PlanLanding("c", "6666")],
            Stranded = [new StrandedStep("d", "TST-PL-2")],
        };

        var escalations = Owner.Escalations(state, null, [], new PlanSpent(900, 200, 1000));

        Assert.Equal(
            [("budget:1000", "budget"), ("branch:task:1111", "branch"), ("stranded:d:TST-PL-2", "TST-PL-1d")],
            escalations.Select(e => (e.Key, e.About)));
        Assert.Equal(
            [("conflict:5555", "conflict")],
            Owner.Escalations(state with { Tasks = [], TaskEscalation = null, Stranded = [] }, null, []).Select(e => (e.Key, e.About)));
        var events = Owner.Events(state, null, [], _ => [], new PlanSpent(900, 200, 1000));
        Assert.Equal(6, events.Count);
        Assert.All(events, e => Assert.Equal(escalations.Any(x => x.Key == e.Key), e.Text.Contains("`pass_up`", StringComparison.Ordinal)));
    }

    [Fact]
    public void Who_has_an_escalation_is_read_from_its_passes_and_a_turn_still_to_come_is_waited_for()
    {
        var owner = new EscalationPass("k", "a", "t", Escalations.Owner, "", Escalations.Said);
        Assert.Equal(Escalations.Owner, Escalations.With([], "k"));
        Assert.Equal(Escalations.Owner, Escalations.With([owner with { Key = "other" }], "k"));
        Assert.Equal(Escalations.Desk, Escalations.With([owner], "k"));
        Assert.Equal(Escalations.User, Escalations.With([owner, owner with { From = Escalations.Desk }], "k"));

        var told = ConversationState.Initial.Apply(new Said { Seq = 1, From = ConversationState.Salon, Text = "x" });
        Assert.Null(Escalations.Ended(told, 1, held: false));
        var started = told.Apply(new TurnStarted { Seq = 2, Turn = 1, SessionId = "s", UpTo = 1 });
        Assert.Null(Escalations.Ended(started, 1, held: false));
        var ended = started.Apply(new TurnFinished { Seq = 3, Turn = 1, Succeeded = true });
        Assert.Equal(Escalations.Unanswered, Escalations.Ended(ended, 1, held: false));
        Assert.Null(Escalations.Ended(ended, 1, held: true));
        Assert.Equal(Escalations.Failed, Escalations.Ended(started.Apply(new TurnFinished { Seq = 3, Turn = 1, Succeeded = false, Problem = "no" }), 1, held: false));
        Assert.Equal(Escalations.Failed, Escalations.Ended(told.Apply(new TurnRefused { Seq = 2, Problem = "limit" }), 1, held: false));
        var more = ended.Apply(new Said { Seq = 4, From = ConversationState.Human, Text = "more" });
        Assert.Null(Escalations.Ended(more, 1, held: false));
        Assert.Equal(Escalations.Unanswered, Escalations.Ended(more, 1, held: false, acts: false));
        Assert.Null(Escalations.Ended(more, 4, held: false, acts: false));
    }

    private static FakeToolCall Retry(string task) => new() { Tool = Owner.RetryTask, Select = [task, "Again.", ""] };

    private static string[] Said(ConversationState conversation, string tool) =>
        [.. conversation.Lines.Where(l => l.From == ConversationState.Agent && l.Text.Contains($"{tool} said", StringComparison.Ordinal)).Select(l => l.Text)];

    [Fact]
    public async Task An_owner_that_has_acted_on_a_task_is_told_when_it_waits_again_and_may_then_only_pass_it_up()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;

        await OwnerTurn(repo, Calls("escalated", Retry("u")));

        Assert.Equal(1, Conversation.Acts["u"]);
        news.Settled(One, Assert.Single(Conversation.Asks), true, "");
        Assert.Equal(1, Conversation.Acts["u"]);
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).RetryAsync("u", "Again.");
        Assert.Single(news.Due());
        var told = Salon(Conversation)[^1];
        Assert.EndsWith(Escalations.OwnerEnding("TST-TK-2") + Owner.ActedOut, told);
        Assert.Equal(1, Conversation.Acts["u"]);

        await OwnerTurn(repo, Calls(
            "as often as you may",
            Retry("u"),
            new FakeToolCall { Tool = Owner.UpdateTask, Select = ["u"] },
            PassUp("TST-TK-2", "Retried once with a note; it failed the same way.")));

        Assert.Contains("task `TST-TK-2` as often as you may", Assert.Single(Said(Conversation, Owner.RetryTask), l => l.Contains("Refused")));
        Assert.Contains("as often as you may", Assert.Single(Said(Conversation, Owner.UpdateTask)));
        Assert.Empty(Conversation.Asks);
        Assert.NotNull(news.Pass());
        Assert.Equal("Retried once with a note; it failed the same way.", Assert.Single(Passes(repo)).Line);
    }

    [Fact]
    public async Task The_user_acting_on_a_task_sets_the_owners_count_back()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        await OwnerTurn(repo, Calls("escalated", Retry("u")));
        news.Settled(One, Assert.Single(Conversation.Asks), true, "");
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).RetryAsync("u", "Again.");
        Assert.Single(news.Due());
        await OwnerTurn(repo);
        Assert.NotNull(news.Pass());

        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).RetryAsync("u", "The user's own.");
        Assert.Single(news.Due());

        Assert.False(Conversation.Acts.ContainsKey("u"));
        Assert.EndsWith(Escalations.OwnerEnding("TST-TK-2"), Salon(Conversation)[^1]);
        await OwnerTurn(repo, Calls("escalated", Retry("u")));
        Assert.Single(Conversation.Asks);
        Assert.Equal(1, Conversation.Acts["u"]);
    }

    [Fact]
    public void A_stop_at_the_plans_budget_between_two_escalations_is_not_the_user_acting()
    {
        Assert.True(Owner.EscalatedKey("task:u:escalated:1", "u"));
        Assert.True(Owner.EscalatedKey("task:u:stopped for budget:1", "u"));
        Assert.False(Owner.EscalatedKey("task:u:stopped at its plan's budget:2", "u"));
        Assert.False(Owner.EscalatedKey("task:u:stopped at the repository's limit for the period:2", "u"));
        Assert.False(Owner.EscalatedKey("task:uu:escalated:1", "u"));
    }

    [Fact]
    public async Task A_task_that_stopped_at_its_plans_budget_and_went_on_leaves_the_owners_count_as_it_was()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        await OwnerTurn(repo, Calls("escalated", Retry("u")));
        news.Settled(One, Assert.Single(Conversation.Asks), true, "");
        var settings = Room(repo).Settings;
        TestEngine.Conversations().Record(settings, new OwnerTold { Key = "task:u:stopped at its plan's budget:2", Line = TestEngine.Conversations().Say(settings, ConversationState.Salon, "Task `TST-TK-2`: stopped at its plan's budget.") });

        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).RetryAsync("u", "Again.");
        Assert.Single(news.Due());

        Assert.Equal(1, Conversation.Acts["u"]);
        Assert.EndsWith(Owner.ActedOut, Salon(Conversation)[^1]);
    }

    [Fact]
    public async Task The_number_of_acts_is_the_repositorys_and_none_may_be_allowed()
    {
        var (repo, news) = await OneEscalated();
        using var _ = repo;
        OwnerRoom With(int acts) => TestEngine.OwnerRoom(_data.Path, Key, repo.Root, One, "model-a", repo.Source, SalonJson.ParseConfig($$"""{ "escalation": { "acts": {{acts}} } }"""));

        await With(0).RunTurnAsync(TestEngine.Conversations(Provider(Calls("escalated", Retry("u")))));

        Assert.Contains("A plan's owner may not act on a task that waits in this repository. Pass what waits on it up", Assert.Single(Said(Conversation, Owner.RetryTask)));
        Assert.Empty(Conversation.Asks);

        TestEngine.Conversations().Say(Room(repo).Settings, ConversationState.Human, "Try it.");
        await With(2).RunTurnAsync(TestEngine.Conversations(Provider(Calls("Try it", Retry("u")))));
        news.Settled(One, Assert.Single(Conversation.Asks), true, "");
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).RetryAsync("u", "Again.");
        Assert.Single(news.Due());
        await With(2).RunTurnAsync(TestEngine.Conversations(Provider(Calls("escalated", Retry("u")))));
        news.Settled(One, Assert.Single(Conversation.Asks), true, "");
        Assert.Equal(2, Conversation.Acts["u"]);
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).RetryAsync("u", "Again.");
        Assert.Single(news.Due());
        await With(2).RunTurnAsync(TestEngine.Conversations(Provider(Calls("escalated", Retry("u")))));

        Assert.Empty(Conversation.Asks);
        Assert.Equal(2, Said(Conversation, Owner.RetryTask).Count(l => l.Contains("as often as you may")) + Said(Conversation, Owner.RetryTask).Count(l => l.Contains("may not act")));
    }

    [Fact]
    public void An_act_is_counted_when_it_is_asked_and_not_where_it_could_not_be_done_or_only_brings_a_task_up_to_date()
    {
        var asked = ConversationState.Initial.Apply(new OwnerAsked { Seq = 1, Kind = Owner.RetryTask, Task = "u", About = "k" });
        Assert.Equal(1, asked.Acts["u"]);
        Assert.Equal(0, asked.Apply(new OwnerAskSettled { Seq = 2, Ask = 1, Done = false }).Acts["u"]);
        var done = asked.Apply(new OwnerAskSettled { Seq = 2, Ask = 1, Done = true });
        Assert.Equal(1, done.Acts["u"]);
        var budget = done.Apply(new OwnerAsked { Seq = 3, Kind = Owner.AddBudget, Task = "u", Tokens = 5 });
        Assert.Equal(2, budget.Acts["u"]);
        var updated = budget.Apply(new OwnerAsked { Seq = 4, Kind = Owner.UpdateTask, Task = "u" }).Apply(new OwnerAskSettled { Seq = 5, Ask = 4, Done = false });
        Assert.Equal(2, updated.Acts["u"]);
        Assert.Empty(updated.Apply(new OwnerActsReset { Seq = 6, Task = "u" }).Acts);
        Assert.Equal(2, updated.Apply(new OwnerActsReset { Seq = 6, Task = "other" }).Acts["u"]);
    }

    private sealed class Commands(Func<Task<bool>>? desk) : IPlanCommands
    {
        public int DeskTurns { get; private set; }

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step) => Task.FromResult(new CommandOutcome(false, "not here"));

        public Task<CommandOutcome> OwnerTurnAsync(string repository, Address plan) => Task.FromResult(new CommandOutcome(false, "no salon"));

        public async Task<CommandOutcome> DeskTurnAsync(string repository)
        {
            DeskTurns++;
            return desk is null ? new CommandOutcome(false, "no salon") : new CommandOutcome(await desk(), "");
        }
    }

    private PlanRunner Runner(SimulatedTestRepo repo, IPlanCommands commands) =>
        TestEngine.Runner(new FixedRepositories(new ListedRepository(Key, repo.Root)), commands, repo.Source, owners: _ => News(repo));

    [Fact]
    public async Task The_server_passes_an_escalation_up_and_gives_the_desk_one_turn_on_it()
    {
        var (repo, _) = await OneEscalated();
        using var __ = repo;
        var commands = new Commands(() => DeskTurn(repo, Calls("did not settle", PassUp("TST-PL-1/TST-TK-2", "For the user."))));
        var runner = Runner(repo, commands);

        await runner.RunOnceAsync();

        Assert.Equal("The owner could not be given a turn: no salon", Conversation.LastProblem);
        Assert.Equal(1, commands.DeskTurns);
        Assert.Equal((Escalations.Owner, Escalations.Failed), (Passes(repo)[0].From, Passes(repo)[0].How));

        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        Assert.Equal(1, commands.DeskTurns);
        Assert.Equal(2, Passes(repo).Count);
        Assert.Equal((Escalations.Desk, "For the user.", Escalations.Said), (Passes(repo)[1].From, Passes(repo)[1].Line, Passes(repo)[1].How));
    }

    [Fact]
    public async Task A_desk_the_server_cannot_give_a_turn_passes_the_escalation_to_the_user()
    {
        var (repo, _) = await OneEscalated();
        using var __ = repo;
        var commands = new Commands(null);
        var runner = Runner(repo, commands);

        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        await runner.RunOnceAsync();

        Assert.Equal(1, commands.DeskTurns);
        Assert.Equal("The Desk could not be given a turn: no salon", DeskConversation.LastProblem);
        Assert.Equal([(Escalations.Owner, Escalations.Failed), (Escalations.Desk, Escalations.Failed)], Passes(repo).Select(p => (p.From, p.How)));
        Assert.Contains("Waits on you: Task `TST-TK-2`", Show(repo));
    }
}
