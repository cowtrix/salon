using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>The route of work a Specialist commissioned, with and without a plan's owner before it.</summary>
public sealed class SpecialistEscalationTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new(DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();

    public SpecialistEscalationTests()
    {
        _repo.ConfigureUserName("test");
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["direct"], "cap": 1000000 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private Driver Driving(FakeAttempt attempt)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(attempt)));
        driver.Limit = new SpendingLimit(
            _repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, Key));
        return driver;
    }

    private OwnerNews News(bool turns = true)
    {
        var news = TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source);
        news.GivesSpecialistTurns = turns;
        return news;
    }

    private SpecialistRoom Room() => TestEngine.SpecialistRoom(
        _data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, new SpecialistLaunching(
            (_, _) => Task.FromResult((false, "no")),
            (_, _) => Task.FromResult((false, "no")),
            async (id, note, _) =>
            {
                await Driving(Failing).RetryAsync(id, note);
                return (true, "");
            }));

    private Task<ToolCallResult> Call(string tool, params string[] given) =>
        Room().Tools(TestEngine.Conversations()).CallAsync(tool, given, CancellationToken.None);

    private FakeProvider Provider(params FakeReply[] replies) => new(new FakeScript { Sessions = _sessions.Path, Replies = [.. replies] });

    private ConversationState Specialist => ConversationHost.Read(SpecialistRoom.Folder(_data.Path, Key, Name));

    private ConversationState Desk => ConversationHost.Read(DeskRoom.Folder(_data.Path, Key));

    private static string[] Salon(ConversationState conversation) => [.. conversation.Lines.Where(l => l.From == ConversationState.Salon).Select(l => l.Text)];

    private async Task Turn(params FakeReply[] replies)
    {
        Assert.True(await Room().RunTurnAsync(TestEngine.Conversations(Provider(replies))));
    }

    private async Task Escalated(bool planned, OwnerNews news)
    {
        if (planned)
        {
            _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
            _repo.CommitPath(Document, "A plan");
            PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000000, ["src/**"], TimeProvider.System);
            Assert.Empty(news.Due());
        }

        await Driving(Failing).StartAsync(
            Templates.Load("direct"),
            new TaskOptions { TaskId = "u", Specialist = Name, Description = "Write it.", Steps = planned ? ["TST-PL-1a"] : [] });
        if (planned)
        {
            Assert.Single(news.Due());
            var (room, host) = (TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, One, "model-a", sourceControl: _repo.Source), TestEngine.Conversations(Provider()));
            await room.RunTurnAsync(host);
        }
    }

    [Fact]
    public async Task A_quiet_pass_opens_no_tasks_log_and_a_task_that_stops_after_one_still_goes_to_its_specialist()
    {
        var news = News();
        await Escalated(planned: false, news);
        var log = Path.Combine(_repo.TasksDirectory, "u", "events.jsonl");
        var lines = File.ReadAllLines(log);
        File.WriteAllText(log, lines[0] + "\n");
        news.Pass();
        var opened = EventStore.LogsOpened(_repo.TasksDirectory);

        news.Pass();

        Assert.Equal(opened, EventStore.LogsOpened(_repo.TasksDirectory));
        Assert.Empty(Salon(Specialist));

        File.AppendAllText(log, string.Join('\n', lines.Skip(1)) + "\n");
        news.Pass();

        Assert.Single(Salon(Specialist));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_stopped_task_goes_to_its_specialist_after_any_owner_and_on_to_the_desk_with_the_evidence(bool planned)
    {
        var news = News();
        await Escalated(planned, news);

        news.Pass();

        Assert.Empty(Salon(Desk));
        Assert.Equal(Name, Assert.Single(news.SpecialistsDue).Name);
        var told = Assert.Single(Salon(Specialist));
        Assert.Equal(planned, told.Contains("The plan's owner"));

        var passed = await Call(Escalations.Tool, "u", "Known: the check fails. The person must decide.");
        var again = await Call(Owner.RetryTask, "u", "Once more.", "");

        Assert.False(passed.Refused, passed.Text);
        Assert.True(again.Refused);
        Assert.NotNull(news.Pass());
        var desk = Assert.Single(Salon(Desk));
        Assert.Contains("\"Known: the check fails. The person must decide.\"", desk);
        Assert.Equal(planned, desk.Contains("The plan's owner"));
        if (planned)
        {
            Assert.Equal([Escalations.Owner, Escalations.Specialist], new PlanLog(_repo.Root, One).State().Passes.Select(p => p.From));
        }
    }

    [Theory]
    [InlineData(true, "unwired")]
    [InlineData(false, "unwired")]
    [InlineData(true, "refused")]
    [InlineData(false, "failed")]
    [InlineData(false, "unanswered")]
    [InlineData(false, "paused")]
    public async Task A_matter_goes_to_the_desk_by_itself_when_the_specialists_turn_does_nothing_or_cannot_run(bool planned, string how)
    {
        if (how == "paused")
        {
            var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
            await Escalated(planned, News());
            File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        }
        else
        {
            await Escalated(planned, News());
        }

        var news = News(turns: how != "unwired");
        if (how is "refused" or "failed" or "unanswered")
        {
            news.Pass();
            Assert.Empty(Salon(Desk));
            if (how == "refused")
            {
                news.SpecialistRefused(Name, "no salon");
            }
            else
            {
                await Turn(how == "failed" ? [new FakeReply { When = "stopped", Succeeded = false }] : []);
            }
        }

        news.Pass();

        Assert.Single(Salon(Desk));
        if (how != "paused")
        {
            Assert.True((await Call(Owner.RetryTask, "u", "Late.", "")).Refused);
        }
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_matter_waiting_for_its_specialists_turn_costs_a_quiet_round_no_load_open_or_lock(bool planned)
    {
        var news = News();
        await Escalated(planned, news);
        news.Pass();
        news.Pass();
        List<SpecialistRead> counted = [];

        SpecialistActivations.Counting.Value = counted.Add;
        try
        {
            news.Pass();
        }
        finally
        {
            SpecialistActivations.Counting.Value = null;
        }

        Assert.Equal(Name, Assert.Single(news.SpecialistsDue).Name);
        Assert.Empty(counted);
    }

    [Fact]
    public async Task A_matter_waits_with_its_specialist_while_the_activations_cannot_be_read()
    {
        await Escalated(planned: false, News());
        File.WriteAllText(Path.Combine(_data.Path, SpecialistActivations.FileName), "not json");

        News().Pass();

        Assert.Empty(Salon(Desk));
        Assert.Single(Salon(Specialist));
    }

    [Fact]
    public async Task A_specialist_raises_a_gap_of_its_own_and_the_desk_is_told_of_it_as_raised_by_that_specialist_and_given_a_turn()
    {
        var news = News();
        Assert.Null(news.Pass());

        var raised = await Call(Escalations.Tool, "", "Is the docs workflow mine?", "Workflow question", "");
        var unfit = await Call(Escalations.Tool, "  ", new string('x', Escalations.LineLimit + 1));

        Assert.False(raised.Refused, raised.Text);
        Assert.True(unfit.Refused);
        Assert.Empty(Salon(Desk));
        var due = news.Pass();
        Assert.NotNull(due);
        var desk = Assert.Single(Salon(Desk));
        Assert.Contains(Name, desk);
        Assert.Contains("\"Is the docs workflow mine?\"", desk);
        Assert.Contains("Workflow question", desk);
        Assert.Equal(due.Value.UpTo, Desk.Pending.Last().Seq);

        news.Pass();
        Assert.Single(Salon(Desk));
    }

    [Fact]
    public async Task A_gap_raised_while_the_desks_turn_runs_is_told_at_once_and_starts_no_turn_until_that_one_has_ended()
    {
        var news = News();
        var store = new EventStore(Path.Combine(DeskRoom.Folder(_data.Path, Key), ConversationHost.LogFile));
        await Call(Escalations.Tool, "", "First gap.");
        var first = news.Pass();
        Assert.NotNull(first);
        Stamped(store, new TurnStarted { Turn = 1, SessionId = "s", UpTo = first.Value.UpTo });

        await Call(Escalations.Tool, "", "Second gap.");
        using (TaskLock.Take(DeskRoom.Folder(_data.Path, Key), "conversation"))
        {
            Assert.Null(news.Pass());
        }

        Assert.Equal(2, Salon(Desk).Length);
        Assert.Contains("\"Second gap.\"", Salon(Desk)[1]);
        Stamped(store, new TurnFinished { Turn = 1, Succeeded = true });

        var next = news.Pass();
        Assert.NotNull(next);
        Assert.Equal(Desk.Pending.Last().Seq, next.Value.UpTo);
        Assert.True(next.Value.UpTo > first.Value.UpTo);
        Assert.Equal(2, Salon(Desk).Length);

        Stamped(store, new TurnStarted { Turn = 2, SessionId = "s", UpTo = next.Value.UpTo });
        Stamped(store, new TurnFinished { Turn = 2, Succeeded = true });
        Assert.Null(news.Pass());
    }

    [Theory]
    [InlineData("failed")]
    [InlineData("refused")]
    [InlineData("cut off")]
    public async Task A_gap_whose_turn_gave_no_answer_is_due_a_turn_once_more_and_no_third_time(string how)
    {
        var news = News();
        var room = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);
        var store = new EventStore(Path.Combine(DeskRoom.Folder(_data.Path, Key), ConversationHost.LogFile));
        var broken = TestEngine.Conversations(new Talk.Scripted(_ => Talk.Events(new AgentFinished("it broke", Succeeded: false))));
        await Call(Escalations.Tool, "", "First gap.");

        for (var tries = 0; tries < Escalations.GapTries; tries++)
        {
            var due = news.Pass();
            Assert.NotNull(due);
            switch (how)
            {
                case "failed":
                    Assert.True(await broken.RunTurnAsync(room.Settings, first: () => { }, wakes: room.EscalationDue));
                    break;
                case "refused":
                    news.DeskRefused("No turn now.");
                    break;
                default:
                    Stamped(store, new TurnStarted { Turn = Desk.Turns + 1, SessionId = "s", UpTo = due.Value.UpTo });
                    Assert.NotNull(news.Pass());
                    // The next run closes it as failed before it asks whether a turn is due.
                    await broken.RunTurnAsync(room.Settings, first: () => { }, wakes: () => false);
                    break;
            }
        }

        Assert.Null(news.Pass());
        Assert.False(room.EscalationDue());

        var host = TestEngine.Conversations(Provider(new FakeReply { Say = "It asked about its first gap." }));
        host.Say(room.Settings, ConversationState.Human, "What did it ask?");
        Assert.True(await host.RunTurnAsync(room.Settings));
        Assert.Equal(MatterState.Answered, Escalations.Standing(Desk, Escalations.GapDeskKey(Name, "gap:1"), held: false).State);
    }

    private static void Stamped(EventStore store, TaskEvent e) =>
        store.Append(e with { Seq = ConversationState.Fold(store.ReadAll()).LastSeq + 1, At = DateTimeOffset.UtcNow });

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_specialist_retries_what_waits_on_it(bool planned)
    {
        var news = News();
        await Escalated(planned, news);
        news.Pass();

        var retried = await Call(Owner.RetryTask, "u", "The decision is in the plan.", "");

        Assert.False(retried.Refused, retried.Text);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_specialist_cannot_act_on_what_the_person_has_since_retried(bool planned)
    {
        var news = News();
        await Escalated(planned, news);
        news.Pass();

        // The person's retry stops again before salon has told anyone of it.
        await Driving(Failing).RetryAsync("u", "Try once more.");
        var stale = await Call(Owner.RetryTask, "u", "Late.", "");

        Assert.True(stale.Refused);
    }
}
