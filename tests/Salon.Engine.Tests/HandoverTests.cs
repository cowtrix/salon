using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>A hand-over the person asks for, of each of the three kinds of agent.</summary>
public sealed class HandoverTests : IDisposable
{
    private const string Key = "atlas";
    private const string Note = "keep the tests small";
    private const string Kept = "the names of the tests";
    private const string Asked = "Your session ends when this turn ends.";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();
    private readonly Clock _clock = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    /// <summary>The fake provider under a name a test can change, as a role's provider is, and with something done as a turn begins.</summary>
    private sealed class Meddled(FakeProvider inner) : IAgentProvider, IConversationProvider
    {
        public string Name { get; set; } = inner.Name;

        public Action? During { get; set; }

        public ProviderCapabilities Capabilities => inner.Capabilities;

        public IAsyncEnumerable<AgentEvent> RunStepAsync(StepRequest request, CancellationToken cancellationToken) =>
            inner.RunStepAsync(request, cancellationToken);

        public IAsyncEnumerable<AgentEvent> RunTurnAsync(TurnRequest request, CancellationToken cancellationToken)
        {
            During?.Invoke();
            return inner.RunTurnAsync(request, cancellationToken);
        }
    }

    private Meddled? _meddled;

    private sealed record Agent(ConversationHost Host, ConversationSettings Settings, Func<string, string?> Ask, Func<Task<bool>> Turn)
    {
        public ConversationState State => ConversationHost.Read(Settings.Directory);

        public IReadOnlyList<TaskEvent> Log => new EventStore(Path.Combine(Settings.Directory, ConversationHost.LogFile)).ReadAll();

        /// <summary>Writes events of a turn into the log, as a process that gave the turn would have left them.</summary>
        public void Left(TaskEvent e, DateTimeOffset at) =>
            new EventStore(Path.Combine(Settings.Directory, ConversationHost.LogFile)).Append(e with { Seq = State.LastSeq + 1, At = at });

        public async Task Say(string text)
        {
            Host.Say(Settings, ConversationState.Human, text);
            await Turn();
        }
    }

    /// <param name="replies">What the provider answers, before the reply that only answers.</param>
    private (Agent Agent, FakeProvider Provider) Start(ConversationRole role, params FakeReply[] replies)
    {
        var provider = new FakeProvider(new FakeScript
        {
            Sessions = _sessions.Path,
            Replies = [.. replies, new FakeReply { SessionTokens = 50_000, KeptFor = TimeSpan.FromHours(1) }],
        });
        _meddled = new Meddled(provider);
        var host = TestEngine.Conversations(_meddled, _clock);
        if (role == ConversationRole.Owner)
        {
            Approve();
            var owner = TestEngine.OwnerRoom(_data.Path, Key, _repo.Root, Plan, "model-a", _repo.Source);
            return (new(host, owner.Settings, keep => owner.AskHandover(host, keep), () => owner.RunTurnAsync(host)), provider);
        }

        if (role == ConversationRole.Desk)
        {
            var desk = TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["direct"], "model-a", _repo.Source);
            return (new(host, desk.Settings, keep => desk.AskHandover(host, keep), () => host.RunTurnAsync(desk.Settings, desk.Tools(host))), provider);
        }

        _repo.Write("docs/salon/specialists/migration.json", """
            { "name": "migration", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Repository, "migration", activations.Look(Repository, "migration").Difference!).Refusal);
        var specialist = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, "migration", "model-a", _repo.Source);
        return (new(host, specialist.Settings, keep => specialist.AskHandover(host, keep), () => specialist.RunTurnAsync(host)), provider);
    }

    private static Address Plan => new("TST", "PL", 1);

    private Salon.SourceControl.IRepository Repository => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private void Approve()
    {
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.ConfigureUserName("test");
        _repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, Plan, 1000, ["src/**"], TimeProvider.System);
    }

    private static FakeReply HandsOver(string when, bool succeeded = true) =>
        new() { When = when, Succeeded = succeeded, ToolCalls = [new FakeToolCall { Tool = Desk.HandOver, Select = [Note] }] };

    [Theory]
    [InlineData(ConversationRole.Desk)]
    [InlineData(ConversationRole.Owner)]
    [InlineData(ConversationRole.Specialist)]
    public async Task A_request_gives_a_turn_in_the_large_old_session_and_the_next_session_is_told_the_note(ConversationRole role)
    {
        var (agent, provider) = Start(role, HandsOver(Asked));
        Assert.Equal("There is nothing to hand over: the agent has no session.", agent.Ask(Kept));
        await agent.Say("Keep the old scheduler.");
        _clock.Now += TimeSpan.FromHours(10);

        Assert.Null(agent.Ask(Kept));
        Assert.True(await agent.Turn());
        await agent.Say("Where are we?");

        Assert.False(provider.Turns[1].First);
        Assert.Contains(Kept, provider.Turns[1].Message);
        Assert.True(provider.Turns[2].First);
        Assert.Contains(Note, provider.Turns[2].Message);
        var record = Assert.Single(agent.State.Handovers);
        Assert.Equal((true, true, Note), (record.Asked, record.Ended, record.Note));
        Assert.Null(agent.State.HandoverRequest);
        Assert.Single(agent.Log.OfType<HandoverAsked>());
    }

    [Theory]
    [InlineData(ConversationRole.Desk, true, 3, "The agent wrote no note.")]
    [InlineData(ConversationRole.Owner, false, 2, null)]
    [InlineData(ConversationRole.Specialist, true, 3, "The agent wrote no note.")]
    public async Task A_turn_of_a_request_that_fails_or_writes_no_note_keeps_the_session(ConversationRole role, bool succeeded, int turns, string? reason)
    {
        var (agent, provider) = Start(role, new FakeReply { When = Asked, Succeeded = succeeded });
        await agent.Say("Keep the old scheduler.");
        var session = agent.State.SessionId;

        Assert.Null(agent.Ask(""));
        await agent.Turn();
        Assert.False(await agent.Turn());

        Assert.Equal(turns, provider.Turns.Count);
        Assert.Equal(session, agent.State.SessionId);
        var record = Assert.Single(agent.State.Handovers);
        Assert.False(record.Ended);
        if (reason is not null)
        {
            Assert.Equal(reason, record.Reason);
            Assert.Contains("No note was written.", provider.Turns[2].Message);
            Assert.False(provider.Turns[2].First);
        }
    }

    [Theory]
    [InlineData(ConversationRole.Desk)]
    [InlineData(ConversationRole.Owner)]
    [InlineData(ConversationRole.Specialist)]
    public async Task No_new_session_is_asked_for_a_note_after_a_lost_one(ConversationRole role)
    {
        var (agent, provider) = Start(role, HandsOver(Asked));
        await agent.Say("Keep the old scheduler.");
        foreach (var file in Directory.GetFiles(_sessions.Path))
        {
            File.Delete(file);
        }

        Assert.Null(agent.Ask(""));
        await agent.Turn();

        Assert.DoesNotContain(provider.Turns, t => t.First && t.Message.Contains(Asked, StringComparison.Ordinal));
        var record = Assert.Single(agent.State.Handovers);
        Assert.Equal((false, "The session was lost, so it could not be resumed."), (record.Ended, record.Reason));
        Assert.Empty(agent.Log.OfType<HandedOver>());
    }

    [Fact]
    public async Task No_new_session_is_asked_for_a_note_where_the_roles_provider_has_changed()
    {
        var (agent, provider) = Start(ConversationRole.Desk, HandsOver(Asked));
        await agent.Say("Keep the old scheduler.");

        Assert.Null(agent.Ask(""));
        _meddled!.Name = "another";
        await agent.Turn();

        Assert.Single(provider.Turns);
        var record = Assert.Single(agent.State.Handovers);
        Assert.Equal((false, "The role's provider changed, so the session could not be resumed."), (record.Ended, record.Reason));
        Assert.Null(agent.State.HandoverRequest);
    }

    [Theory]
    [InlineData(ConversationRole.Desk)]
    [InlineData(ConversationRole.Owner)]
    [InlineData(ConversationRole.Specialist)]
    public async Task A_hand_over_asked_while_the_agent_answers_is_refused_and_not_recorded(ConversationRole role)
    {
        var (agent, _) = Start(role);
        string? refused = null;
        _meddled!.During = () => refused = agent.Ask("");

        await agent.Say("Keep the old scheduler.");

        Assert.Equal("The agent is answering. Ask when it has finished.", refused);
        Assert.Empty(agent.Log.OfType<HandoverAsked>());
    }

    [Fact]
    public async Task A_request_ends_where_its_turn_reaches_the_providers_limit_and_the_session_stays()
    {
        var (agent, _) = Start(ConversationRole.Desk, new FakeReply { When = Asked, Limit = new FakeLimit { ResetsAt = _clock.Now.AddHours(1) } });
        await agent.Say("Keep the old scheduler.");
        var session = agent.State.SessionId;

        Assert.Null(agent.Ask(""));
        await agent.Turn();

        Assert.Null(agent.State.HandoverRequest);
        Assert.False(Assert.Single(agent.State.Handovers).Ended);
        Assert.Equal(session, agent.State.SessionId);
    }

    [Fact]
    public async Task A_request_that_finds_the_agent_held_at_the_limit_ends_with_that_reason()
    {
        var (agent, provider) = Start(ConversationRole.Desk);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        agent.Left(new TurnStarted { Turn = 2, SessionId = agent.State.SessionId!, Provider = "fake" }, _clock.Now);
        agent.Left(new TurnFinished { Turn = 2, Succeeded = false, AtLimit = true, Until = _clock.Now.AddHours(1) }, _clock.Now);

        Assert.False(await agent.Turn());

        Assert.Single(provider.Turns);
        Assert.Null(agent.State.HandoverRequest);
        Assert.Equal("The provider's usage limit is reached.", Assert.Single(agent.State.Handovers).Reason);
    }

    [Fact]
    public async Task A_request_ends_where_its_turn_is_cut_by_an_abort()
    {
        var (agent, _) = Start(ConversationRole.Desk);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        agent.Left(new TurnStarted { Turn = 2, SessionId = agent.State.SessionId!, Provider = "fake", Handover = agent.State.HandoverRequest!.Seq }, _clock.Now);

        Assert.True(agent.Host.Cut(agent.Settings.Directory));

        Assert.Null(agent.State.HandoverRequest);
        var record = Assert.Single(agent.State.Handovers);
        Assert.Equal((false, "The turn was stopped."), (record.Ended, record.Reason));
    }

    [Theory]
    [InlineData(ConversationRole.Desk)]
    [InlineData(ConversationRole.Owner)]
    [InlineData(ConversationRole.Specialist)]
    public async Task The_server_gives_a_turn_for_a_request_alone_and_no_second_one(ConversationRole role)
    {
        var (agent, _) = Start(role, HandsOver(Asked));
        await agent.Say("Keep the old scheduler.");
        var news = TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source, _clock);
        bool Due() => role switch
        {
            ConversationRole.Owner => news.Due().Count > 0,
            ConversationRole.Specialist => news.SpecialistTurnsDue().Count > 0,
            _ => news.Pass() is not null,
        };

        // What its listeners have already heard is answered first, so that the request alone is what is due.
        if (role == ConversationRole.Specialist)
        {
            await TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, "migration", "model-a", _repo.Source).TakeTurnAsync(agent.Host);
        }

        Assert.False(Due());

        Assert.Null(agent.Ask(""));
        Assert.True(Due());

        await agent.Turn();
        Assert.False(Due());
    }

    [Theory]
    [InlineData(ConversationRole.Owner)]
    [InlineData(ConversationRole.Specialist)]
    public async Task An_owner_or_a_Specialist_does_not_hand_over_unasked(ConversationRole role)
    {
        var (agent, _) = Start(role, HandsOver("zyzzyva"));

        await agent.Say("zyzzyva");

        Assert.Empty(agent.Log.OfType<HandedOver>());
        Assert.NotNull(agent.State.SessionId);
        Assert.Contains(agent.State.Lines, l => l.Text.Contains("Only the user's `/handover` opens this tool", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_desks_own_hand_over_in_a_turn_that_fails_is_not_recorded_as_having_ended_the_session()
    {
        var (agent, _) = Start(ConversationRole.Desk, HandsOver("zyzzyva", succeeded: false));

        await agent.Say("zyzzyva");

        var record = Assert.Single(agent.State.Handovers);
        Assert.Equal((false, false), (record.Asked, record.Ended));
        Assert.NotNull(agent.State.SessionId);
    }

    [Fact]
    public async Task An_owners_next_session_is_told_the_change_it_proposed_and_the_request_it_has_not_answered()
    {
        var (agent, provider) = Start(ConversationRole.Owner, HandsOver(Asked));
        await agent.Say("Keep the old scheduler.");
        agent.Host.Record(agent.Settings, new OwnerAsked { Kind = Owner.ProposeChange, Task = Owner.ChangeSubject, Note = "Add a step for the logs.", Requests = [2] });
        var log = new PlanLog(_repo.Root, Plan);
        log.Append(TimeProvider.System, _ => new ChangeAsked { Request = 1, Specialist = "migration", Words = "Widen the territory." });
        log.Append(TimeProvider.System, _ => new ChangeAsked { Request = 2, Specialist = "migration", Words = "Log what is dropped." });

        Assert.Null(agent.Ask(""));
        await agent.Turn();
        await agent.Say("Where are we?");

        Assert.True(provider.Turns[^1].First);
        Assert.Contains("Add a step for the logs.", provider.Turns[^1].Message);
        Assert.Contains("Widen the territory.", provider.Turns[^1].Message);
        // Answered by the proposed change.
        Assert.DoesNotContain("Log what is dropped.", provider.Turns[^1].Message);
    }

    [Fact]
    public async Task An_owners_next_session_is_told_the_change_that_waits_for_the_persons_decision()
    {
        var (agent, provider) = Start(ConversationRole.Owner, HandsOver(Asked));
        await agent.Say("Keep the old scheduler.");
        new PlanLog(_repo.Root, Plan).Append(TimeProvider.System, _ => new ChangeProposed { Change = 1, Lines = "- [ ] [[c]] Log what is dropped.", Why = "Drops are unseen." });

        Assert.Null(agent.Ask(""));
        await agent.Turn();
        await agent.Say("Where are we?");

        Assert.True(provider.Turns[^1].First);
        Assert.Contains("Log what is dropped.", provider.Turns[^1].Message);
    }

    [Fact]
    public async Task A_Specialists_next_session_is_told_its_question_its_wait_and_the_change_it_asked()
    {
        var (agent, provider) = Start(ConversationRole.Specialist, HandsOver(Asked));
        Approve();
        await _repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        var task = TaskState.Fold(_repo.Events("t")).Address!;
        Assert.True(new SpecialistEvents(_data.Path, TestEngine.Of<LandedWork>(_repo.Source, null)).Wait(Repository, "migration", task, drop: false).Done);
        await agent.Say("Keep the old scheduler.");
        agent.Host.Record(agent.Settings, new ForkPut { Id = "TST-FK-1", Fork = "Should the old format stay?", Options = [] });
        new PlanLog(_repo.Root, Plan).Append(TimeProvider.System, _ => new ChangeAsked { Request = 1, Specialist = "migration", Words = "Widen the territory." });

        Assert.Null(agent.Ask(""));
        await agent.Turn();
        await agent.Say("Where are we?");

        var next = provider.Turns[^1];
        Assert.True(next.First);
        Assert.Contains("Should the old format stay?", next.Message);
        Assert.Contains($"You wait on task {task}", next.Message);
        Assert.Contains("Widen the territory.", next.Message);
    }

    private void PauseSpecialist() => Assert.Null(
        new SpecialistControls(_data.Path, Key, TestEngine.Of<LandedWork>(_repo.Source, null)).Pause(Repository, "migration").Refusal);

    /// <summary>A second process's room for the fixture's Specialist, which has no provider and so holds its turn back.</summary>
    private SpecialistRoom HeldBack() => TestEngine.SpecialistRoom(
        _data.Path, Key, _repo.Root, "migration", "model-a", _repo.Source, config: SimulatedTestRepo.DefaultConfig with { Provider = null });

    [Fact]
    public async Task A_held_back_Specialist_leaves_the_request_of_a_running_turn_to_that_turn()
    {
        var (agent, _) = Start(ConversationRole.Specialist, HandsOver(Asked));
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        string? held = null;
        HandoverRequest? after = null;
        _meddled!.During = () =>
        {
            held = HeldBack().TakeTurnAsync(agent.Host).GetAwaiter().GetResult();
            after = agent.State.HandoverRequest;
        };

        await agent.Turn();

        Assert.NotNull(held);
        Assert.NotNull(after);
        Assert.True(Assert.Single(agent.State.Handovers).Ended);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_held_back_Specialist_closes_a_request_no_turn_has_with_its_reason(bool cutOff)
    {
        var (agent, _) = Start(ConversationRole.Specialist);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        if (cutOff)
        {
            agent.Left(new TurnStarted { Turn = 2, SessionId = agent.State.SessionId!, Provider = "fake", Handover = agent.State.HandoverRequest!.Seq }, _clock.Now);
        }

        var held = await HeldBack().TakeTurnAsync(agent.Host);

        Assert.Null(agent.State.HandoverRequest);
        Assert.Equal(held, Assert.Single(agent.State.Handovers).Reason);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_pause_keeps_a_Specialists_request_waiting(bool ofTheRepository)
    {
        var (agent, _) = Start(ConversationRole.Specialist);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        if (ofTheRepository)
        {
            new PauseFile(_data.Path).Pause(Repository, PauseNode.Repository);
        }
        else
        {
            PauseSpecialist();
        }

        Assert.NotNull(await HeldBack().TakeTurnAsync(agent.Host));

        Assert.NotNull(agent.State.HandoverRequest);
        Assert.Empty(agent.State.Handovers);
    }

    /// <param name="taken">Refused after the turn that brought no note, and otherwise before the request's first turn is opened.</param>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_second_process_refused_while_the_turn_is_held_and_none_is_open_leaves_the_request(bool taken)
    {
        var (agent, provider) = Start(ConversationRole.Desk, new FakeReply { When = Asked });
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        var refused = false;
        var checkout = agent.Settings.Checkout;
        // The checkout is asked for by the holder of the turn, before each turn it opens.
        var settings = agent.Settings with
        {
            Checkout = () =>
            {
                if (agent.State is { OpenTurn: null, HandoverRequest: { } request } && (request.Turn is not null) == taken)
                {
                    agent.Host.Refuse(agent.Settings, "Refused meanwhile.");
                    refused = true;
                }

                return checkout?.Invoke();
            },
        };

        await agent.Host.RunTurnAsync(settings);

        Assert.True(refused);
        Assert.Equal(3, provider.Turns.Count);
        Assert.Equal("The agent wrote no note.", Assert.Single(agent.State.Handovers).Reason);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_refusal_with_no_turn_under_way_closes_the_request_with_its_words(bool cutOff)
    {
        var (agent, _) = Start(ConversationRole.Desk);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        if (cutOff)
        {
            agent.Left(new TurnStarted { Turn = 2, SessionId = agent.State.SessionId!, Provider = "fake", Handover = agent.State.HandoverRequest!.Seq }, _clock.Now);
        }

        agent.Host.Refuse(agent.Settings, "The Desk's turn could not be given.");

        Assert.Null(agent.State.HandoverRequest);
        Assert.Equal("The Desk's turn could not be given.", Assert.Single(agent.State.Handovers).Reason);
    }

    public enum Closer
    {
        HeldBack,
        Refusal,
        SessionLost,
    }

    /// <summary>The note is written and the process dies before the turn's end is logged, so the request is closed with the turn still open.</summary>
    [Theory]
    [InlineData(Closer.HeldBack)]
    [InlineData(Closer.Refusal)]
    [InlineData(Closer.SessionLost)]
    public async Task A_request_closed_after_its_cut_off_turn_wrote_the_note_leaves_one_record(Closer closer)
    {
        var (agent, _) = Start(closer == Closer.HeldBack ? ConversationRole.Specialist : ConversationRole.Desk);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        var session = agent.State.SessionId!;
        agent.Left(new TurnStarted { Turn = 2, SessionId = session, Provider = "fake", Handover = agent.State.HandoverRequest!.Seq }, _clock.Now);
        agent.Left(new HandedOver { Turn = 2, Note = Note }, _clock.Now);

        string reason;
        switch (closer)
        {
            case Closer.HeldBack:
                reason = (await HeldBack().TakeTurnAsync(agent.Host))!;
                break;
            case Closer.Refusal:
                reason = "The Desk's turn could not be given.";
                agent.Host.Refuse(agent.Settings, reason);
                break;
            default:
                reason = "The session was lost, so it could not be resumed.";
                agent.Left(new SessionLost { SessionId = session }, _clock.Now);
                break;
        }

        // The next process to look at the conversation closes the turn that was cut off.
        await agent.Turn();

        Assert.Null(agent.State.OpenTurn);
        var record = Assert.Single(agent.State.Handovers);
        Assert.Equal((true, false, reason), (record.Asked, record.Ended, record.Reason));
    }

    private void Decline() =>
        new PlanLog(_repo.Root, Plan).Append(TimeProvider.System, _ => new PlanDeclined { Commit = _repo.Head(), Tag = "declined" });

    [Theory]
    [InlineData(false, "Plan TST-PL-1 was declined, which ended its owner.")]
    [InlineData(true, "Plan TST-PL-1 has landed its last gate, which ended its owner.")]
    public async Task An_owners_request_that_waits_when_its_plan_ends_is_closed_once_with_that_reason(bool landed, string reason)
    {
        var (agent, _) = Start(ConversationRole.Owner);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        new PauseFile(_data.Path).Pause(Repository, PauseNode.Owner(Plan.ToString()));
        if (landed)
        {
            new PlanLog(_repo.Root, Plan).Append(TimeProvider.System, _ => new LandingMerged { Gate = "b", Commit = _repo.Head(), From = _repo.Head() });
        }
        else
        {
            Decline();
        }

        var news = TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source, _clock);

        Assert.Empty(news.Due());
        var log = agent.Log.Count;
        Assert.Empty(news.Due());

        Assert.Null(agent.State.HandoverRequest);
        Assert.Equal(reason, Assert.Single(agent.State.Handovers).Reason);
        Assert.Equal(log, agent.Log.Count);
    }

    [Fact]
    public async Task A_turn_that_runs_as_its_plan_ends_closes_the_owners_request_itself()
    {
        var (agent, _) = Start(ConversationRole.Owner, HandsOver(Asked));
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        var news = TestEngine.OwnerNews(_data.Path, Key, _repo.Root, _repo.Source, _clock);
        HandoverRequest? after = null;
        _meddled!.During = () =>
        {
            Decline();
            news.Due();
            after = agent.State.HandoverRequest;
        };

        await agent.Turn();

        Assert.NotNull(after);
        Assert.True(Assert.Single(agent.State.Handovers).Ended);
    }

    [Fact]
    public async Task No_note_is_asked_of_a_session_that_was_told_another_checkouts_quotation()
    {
        var (agent, provider) = Start(ConversationRole.Desk);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));
        agent.Left(new TurnStarted { Turn = 2, SessionId = agent.State.SessionId!, Provider = "fake", Quoting = "there" }, _clock.Now);
        agent.Left(new TurnFinished { Turn = 2, Succeeded = true }, _clock.Now);

        await agent.Host.RunTurnAsync(agent.Settings with { Checkout = () => "here" });

        Assert.Single(provider.Turns);
        Assert.Null(agent.State.HandoverRequest);
        Assert.Equal("The session was told of another checkout's quotation, so it could not be resumed.", Assert.Single(agent.State.Handovers).Reason);
    }

    private static void RefusesToAsk(Agent agent, string reason)
    {
        var log = agent.Log.Count;
        Assert.Contains(reason, agent.Ask(""));
        Assert.Equal(log, agent.Log.Count);
    }

    [Theory]
    [InlineData(ConversationRole.Desk)]
    [InlineData(ConversationRole.Owner)]
    [InlineData(ConversationRole.Specialist)]
    public async Task A_hand_over_is_not_asked_of_a_paused_agent(ConversationRole role)
    {
        var (agent, _) = Start(role);
        await agent.Say("Keep the old scheduler.");
        if (role == ConversationRole.Specialist)
        {
            PauseSpecialist();
        }
        else
        {
            new PauseFile(_data.Path).Pause(Repository, role == ConversationRole.Desk ? PauseNode.Desk : PauseNode.Owner(Plan.ToString()));
        }

        RefusesToAsk(agent, "paused");
    }

    [Theory]
    [InlineData(ConversationRole.Desk)]
    [InlineData(ConversationRole.Owner)]
    [InlineData(ConversationRole.Specialist)]
    public async Task A_hand_over_is_not_asked_of_an_agent_at_the_usage_limit(ConversationRole role)
    {
        var (agent, _) = Start(role);
        await agent.Say("Keep the old scheduler.");
        agent.Left(new TurnStarted { Turn = 2, SessionId = agent.State.SessionId!, Provider = "fake" }, _clock.Now);
        // The rooms tell the time by the machine's clock.
        agent.Left(new TurnFinished { Turn = 2, Succeeded = false, AtLimit = true, Until = DateTimeOffset.UtcNow.AddDays(1) }, _clock.Now);

        RefusesToAsk(agent, "usage limit");
    }

    [Fact]
    public async Task A_hand_over_is_not_asked_of_the_owner_of_an_ended_plan()
    {
        var (agent, _) = Start(ConversationRole.Owner);
        await agent.Say("Keep the old scheduler.");
        Decline();

        RefusesToAsk(agent, "Plan TST-PL-1 was declined");
    }

    [Fact]
    public async Task A_hand_over_is_not_asked_of_a_Specialist_at_its_cap()
    {
        var (agent, _) = Start(ConversationRole.Specialist);
        await agent.Say("Keep the old scheduler.");
        agent.Left(new TurnUsage { Turn = 1, InputTokens = 1000, OutputTokens = 0 }, DateTimeOffset.UtcNow);

        RefusesToAsk(agent, "of its cap of 800");
    }

    [Fact]
    public async Task A_hand_over_is_not_asked_of_a_Specialist_whose_turn_failed()
    {
        var (agent, _) = Start(ConversationRole.Specialist, new FakeReply { When = "zyzzyva", Succeeded = false });
        await agent.Say("Keep the old scheduler.");
        await agent.Say("zyzzyva");

        RefusesToAsk(agent, "failed or was refused");
    }

    [Fact]
    public async Task A_second_hand_over_is_not_asked_while_one_waits()
    {
        var (agent, _) = Start(ConversationRole.Desk);
        await agent.Say("Keep the old scheduler.");
        Assert.Null(agent.Ask(""));

        RefusesToAsk(agent, "A hand-over is already asked for");
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
