using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>What the server shows of a repository's Specialists: each under the Desk, and nothing of one under another.</summary>
public sealed class SpecialistFeedTests : IDisposable
{
    private const string Key = "one";
    private const string Migration = "migration";
    private const string Docs = "docs";

    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _repo;
    private readonly DeskFeed _feed;
    private readonly FolderTaskFeed _tasks;
    private readonly HandClock _clock = new();

    /// <summary>The Specialists are read again once their look has run out, as the server does every few seconds.</summary>
    private void Look()
    {
        _clock.Advance(DeskFeed.SpecialistLook);
        _feed.Refresh();
    }

    public SpecialistFeedTests()
    {
        _repo = new SimulatedTestRepo(DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
        });
        _repo.ConfigureUserName("test");
        foreach (var (name, goal) in new[] { (Migration, "Move the data."), (Docs, "Write the pages.") })
        {
            _repo.Write($"docs/salon/specialists/{name}.json", $$"""
                { "name": "{{name}}", "parent": "desk", "goal": "{{goal}}", "progress": "Started.", "territory": "given",
                  "workflows": ["direct"], "cap": 1000000 }
                """);
        }

        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        foreach (var name in new[] { Migration, Docs })
        {
            Assert.Null(activations.Activate(repository, name, activations.Look(repository, name).Difference!).Refusal);
        }

        var list = new ChangingList();
        list.Add(_repo, Key);
        var tasks = _tasks = _repo.Source.FeedOf(list, new ArchivedTasks(_data.Path));
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        _feed = new DeskFeed(tasks, _data.Path, NullLogger<DeskFeed>.Instance, _clock, TestEngine.Of<CommitHistoryReader>(_repo.Source), specialists: TestEngine.Of<SpecialistPictures>(_repo.Source));
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private ConversationSettings Settings(string name) => new(SpecialistRoom.Folder(_data.Path, Key, name), _repo.Root, "m", "s");

    private static string IdOf(string name) => WorldView.SpecialistNodeId(Key, name);

    [Fact]
    public void Each_specialist_stands_directly_under_the_desk_and_shows_only_its_own_goal_notes_and_conversation()
    {
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Say(Settings(Migration), ConversationState.Human, "The tables are moved.");
        host.Say(Settings(Docs), ConversationState.Human, "The pages are written.");
        Look();

        var children = _feed.World.Children(WorldView.DeskNodeId(Key)).Where(n => n.Kind == NodeKind.Specialist).Select(n => n.Id);
        Assert.Equal([IdOf(Docs), IdOf(Migration)], children.Order(StringComparer.Ordinal));
        Assert.Equal("Move the data.", _feed.Specialist(IdOf(Migration))!.Goal);
        Assert.Equal("Write the pages.", _feed.Specialist(IdOf(Docs))!.Goal);
        Assert.Contains(_feed.Conversation(IdOf(Migration))!.Messages, m => m.Text == "The tables are moved.");
        Assert.DoesNotContain(_feed.Conversation(IdOf(Docs))!.Messages, m => m.Text.Contains("tables", StringComparison.Ordinal));
        Assert.Null(_feed.Specialist(WorldView.DeskNodeId(Key)));
        Assert.Null(_feed.Specialist(IdOf("nobody")));
    }

    [Fact]
    public void A_specialists_proposal_with_a_workflow_assembled_for_it_shows_that_workflow()
    {
        var assembled = Templates.Load("reviewed") with { Id = Assembly.Id };
        new ConversationHost(provider: null, TimeProvider.System).Record(Settings(Migration), new TaskProposed { Id = "TST-PR-1", Name = "Fix it", Description = "d", Workflow = Assembly.Id, Assembled = assembled });
        Look();

        var widget = Assert.Single(_feed.Conversation(IdOf(Migration))!.Items.Select(i => i.Widget).OfType<ProposalWidget>());

        Assert.Equal(SalonJson.Serialize(assembled), SalonJson.Serialize(widget.Assembled!));
    }

    [Fact]
    public async Task An_icon_set_during_a_turn_is_shown_while_the_turn_runs_and_after_a_restart()
    {
        Log(Settings(Migration), (0, Turn(1)));
        using var held = TaskLock.Take(Settings(Migration).Directory, "conversation");
        Look();
        Assert.Null(_feed.World.Find(IdOf(Migration))!.Icon);

        var room = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Migration, "m", _repo.Source);
        var set = await room.Tools(TestEngine.Conversations()).CallAsync(SpecialistAgent.SetIcon, ["📦"], CancellationToken.None);
        Assert.False(set.Refused);
        Look();

        var node = _feed.World.Find(IdOf(Migration))!;
        Assert.Equal(("📦", NodeState.Running), (node.Icon, node.State));

        var restarted = new DeskFeed(_tasks, _data.Path, NullLogger<DeskFeed>.Instance, _clock, TestEngine.Of<CommitHistoryReader>(_repo.Source), specialists: TestEngine.Of<SpecialistPictures>(_repo.Source));
        restarted.Refresh();

        Assert.Equal("📦", restarted.World.Find(IdOf(Migration))!.Icon);
    }

    [Fact]
    public void A_specialists_conversation_is_in_rows_and_an_act_it_made_with_no_message_says_who_asked()
    {
        Directory.CreateDirectory(Settings(Migration).Directory);
        var store = new EventStore(Path.Combine(Settings(Migration).Directory, ConversationHost.LogFile));
        var at = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Seq = 1, At = at });
        store.Append(new ForkPut { Id = "TST-PR-1", Fork = "Which database?", Options = [], Seq = 2, At = at });
        Look();

        var conversation = _feed.Conversation(IdOf(Migration))!;

        Assert.Equal((null, "Asked by migration"), (conversation.Items.Single().Row, conversation.Items.Single().Belongs));
    }

    [Fact]
    public void The_desk_and_a_specialist_are_shown_the_model_salon_json_gives_them_as_it_is_now()
    {
        void Configure(string roleModels) => _repo.Write(SalonConfig.RelativePath, $$"""
            {
              "provider": "claude-code",
              "models": { "small": { "id": "m-small", "weight": 0.1 }, "big": { "id": "m-big", "weight": 3 } },
              "roleModels": {{roleModels}}
            }
            """);

        Configure("""{ "specialist": "small" }""");
        Look();

        Assert.Equal(new AgentModel("m-big", ByDefault: true), _feed.Model(WorldView.DeskNodeId(Key)));
        Assert.Equal(new AgentModel("m-small", ByDefault: false), _feed.Model(IdOf(Migration)));

        Configure("""{ "desk": "small", "specialist": "big" }""");
        Look();

        Assert.Equal(new AgentModel("m-small", ByDefault: false), _feed.Model(WorldView.DeskNodeId(Key)));
        Assert.Equal(new AgentModel("m-big", ByDefault: false), _feed.Model(IdOf(Migration)));
    }

    private void Put(string name, params ForkPut[] puts)
    {
        var host = new ConversationHost(provider: null, TimeProvider.System);
        foreach (var put in puts)
        {
            host.Record(Settings(name), put);
        }
    }

    [Fact]
    public void A_specialists_conversation_gives_the_short_reason_of_a_failed_turn_and_not_the_usage_text_it_recorded()
    {
        new ConversationHost(provider: null, TimeProvider.System).Refuse(Settings(Migration), "salon refused the command.\nsalon validate <workflow>\nsalon task <workflow>");
        Look();

        Assert.Equal("salon refused the command.", _feed.Conversation(IdOf(Migration))!.Problem);
    }

    [Fact]
    public void A_specialists_open_question_and_fork_are_in_its_conversation_with_their_sources_and_the_column_only_counts_them()
    {
        Put(
            Migration,
            new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [], Background = "Two are possible.", Blocks = "The move", Sources = ["docs/db.md"] },
            new ForkPut
            {
                Id = "SAL-PR-2", Fork = "How to cut over?", Options = [new("a", "At once", "Fast", "A restore"), new("b", "By table", "Slow", "Nothing")],
                Elevated = "b", Sources = ["docs/cutover.md", "src/Cut.cs:3"],
            });
        Look();

        var items = _feed.Conversation(IdOf(Migration))!.Items;
        var question = Assert.IsType<AskWidget>(items.Single(i => i.Id == "SAL-PR-1").Widget);
        Assert.Equal("Migration", question.From, ignoreCase: true);
        Assert.Equal((AskState.Open, "Which database?", "Two are possible.", "The move"), (question.State, question.Question, question.Background, question.Blocks));
        Assert.Equal(["docs/db.md"], question.Sources);
        var fork = Assert.IsType<ChooseWidget>(items.Single(i => i.Id == "SAL-PR-2").Widget);
        Assert.Equal((ChooseState.Open, 2), (fork.State, fork.Options.Count));
        Assert.Equal(["docs/cutover.md", "src/Cut.cs:3"], fork.Sources);
        Assert.Equal(2, _feed.Specialist(IdOf(Migration))!.Waiting);
        Assert.Equal(0, _feed.Specialist(IdOf(Docs))!.Waiting);
        Assert.DoesNotContain(_feed.Conversation(IdOf(Docs))!.Items, i => i.Widget is not null);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public void A_desk_or_a_specialist_with_something_open_waits_on_the_person_and_no_other_does(bool desk, bool proposal)
    {
        var settings = desk ? new ConversationSettings(DeskRoom.Folder(_data.Path, Key), _repo.Root, "m", "s") : Settings(Migration);
        var id = desk ? WorldView.DeskNodeId(Key) : IdOf(Migration);
        var host = new ConversationHost(provider: null, TimeProvider.System);
        if (proposal)
        {
            host.Record(settings, new TaskProposed { Id = "P1", Name = "n", Description = "d", Workflow = "direct" });
        }
        else
        {
            host.Record(settings, new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [] });
        }

        Look();

        Assert.Equal([id], _feed.World.Nodes.Where(WaitRule.Counted).Select(n => n.Id));
    }

    [Fact]
    public void An_answered_or_withdrawn_question_no_longer_waits_in_the_bar_or_the_column()
    {
        Put(
            Migration,
            new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [] },
            new ForkPut { Id = "SAL-PR-2", Fork = "How to cut over?", Options = [new("a", "At once", "Fast", "A restore"), new("b", "By table", "Slow", "Nothing")] },
            new ForkPut { Id = "SAL-PR-3", Fork = "Rename it?", Options = [] });
        var host = new ConversationHost(provider: null, TimeProvider.System);
        Assert.True(ForkAnswers.Record(host, Settings(Migration), "SAL-PR-1", null, "Postgres.", ConversationState.Human).Done);
        Assert.True(ForkAnswers.Record(host, Settings(Migration), "SAL-PR-2", "b", null, ConversationState.Human).Done);
        Assert.True(ForkAnswers.Withdraw(host, Settings(Migration), new ForkWithdrawn { Id = "SAL-PR-3", By = ForkWithdrawn.Specialist, Reason = "The name was settled." }).Done);
        Look();

        var items = _feed.Conversation(IdOf(Migration))!.Items;
        var question = Assert.IsType<AskWidget>(items.Single(i => i.Id == "SAL-PR-1").Widget);
        Assert.Equal(AskState.Answered, question.State);
        Assert.Equal("Postgres.", Assert.Single(question.Replies).Text);
        var fork = Assert.IsType<ChooseWidget>(items.Single(i => i.Id == "SAL-PR-2").Widget);
        Assert.Equal(("b", ChooseState.Chosen), (fork.Taken, fork.State));
        var ended = Assert.IsType<AskWidget>(items.Single(i => i.Id == "SAL-PR-3").Widget);
        Assert.Equal(AskState.Withdrawn, ended.State);
        Assert.Equal("Withdrawn by Migration: The name was settled.", ended.Withdrawal, ignoreCase: true);
        Assert.Equal(0, _feed.Specialist(IdOf(Migration))!.Waiting);
        // Salon words the line that tells of an answer, though it is recorded as the person's.
        Assert.Equal(
            [(MessageVoice.Salon, false), (MessageVoice.Salon, false)],
            items.Where(i => i.Message is not null).Select(i => (i.Message!.Voice, i.Message.Mine)));
    }

    [Fact]
    public void A_specialists_proposal_of_any_workflow_waits_on_the_person_with_the_rights_it_grants()
    {
        var flow = Templates.Load("direct");
        var named = flow with { Steps = [.. flow.Steps.Select(s => s.Id == "implement" ? s with { Rights = [new StepRight { Name = Rights.Search }] } : s)] };
        new ConversationHost(provider: null, TimeProvider.System).Record(Settings(Migration),
            new TaskProposed { Id = "SAL-PR-1", Name = "Mend", Description = "Mend it.", Workflow = "direct", Named = named });
        Look();

        var proposal = Assert.Single(_feed.Conversation(IdOf(Migration))!.Items.Select(i => i.Widget).OfType<ProposalWidget>());

        Assert.Equal((ProposalState.Open, "direct"), (proposal.State, proposal.Workflow));
        Assert.Equal(Rights.Search, Assert.Single(proposal.Named!.FindStep("implement")!.Rights!).Name);
    }

    /// <summary>Puts a question that holds a plan's step and answers it, so that it holds until a turn takes the answer.</summary>
    private void AnswerAHoldingQuestion(ConversationSettings settings, bool desk)
    {
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(settings, new ForkPut { Id = "SAL-PR-1", Fork = "Which database?", Options = [], Holds = ["TST-PL-1a"] });
        Assert.True(ForkAnswers.Record(host, settings, "SAL-PR-1", null, "Postgres.", ConversationState.Human, desk: desk).Done);
    }

    /// <summary>Of the question above: how many wait, as the plane's node and a Specialist's column count them, and its hold as drawn.</summary>
    private (bool Asks, int? Column, ForkHolding? Holding) Held(string id) => (
        _feed.World.Nodes.Where(WaitRule.Counted).Any(n => n.Id == id),
        _feed.Specialist(id)?.Waiting,
        Assert.IsType<AskWidget>(_feed.Conversation(id)!.Items.Single(i => i.Id == "SAL-PR-1").Widget).Holding);

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void An_answered_question_that_holds_work_and_whose_turn_failed_waits_on_the_person_until_released(bool desk)
    {
        var settings = desk ? Desk() : Settings(Migration);
        var id = desk ? WorldView.DeskNodeId(Key) : IdOf(Migration);
        AnswerAHoldingQuestion(settings, desk);
        Look();

        var before = Held(id);
        Assert.Equal((false, desk ? (int?)null : 0), (before.Asks, before.Column));
        Assert.False(Assert.IsType<ForkHolding>(before.Holding).Stuck);

        Log(settings, (0, Turn(1, upTo: ConversationHost.Read(settings.Directory).LastSeq)), (1, Done(1, well: false)));
        Look();

        var failed = Held(id);
        Assert.Equal((true, desk ? (int?)null : 1), (failed.Asks, failed.Column));
        Assert.True(Assert.IsType<ForkHolding>(failed.Holding).Stuck);

        var released = ForkAnswers.Release(new ConversationHost(provider: null, TimeProvider.System), settings, "SAL-PR-1");
        Assert.True(released.Done, released.Message);
        Look();

        Assert.Equal((false, desk ? (int?)null : 0, (ForkHolding?)null), Held(id));
    }

    [Fact]
    public void Held_work_of_a_specialist_that_is_not_active_waits_on_the_person_until_it_is_activated()
    {
        const string Billing = "billing";
        _repo.Write($"docs/salon/specialists/{Billing}.json", $$"""
            { "name": "{{Billing}}", "parent": "desk", "goal": "Bill.", "progress": "Started.", "territory": "given",
              "workflows": ["direct"], "cap": 1000000 }
            """);
        _repo.Commit("define billing");
        AnswerAHoldingQuestion(Settings(Billing), desk: false);
        Look();

        var inactive = Held(IdOf(Billing));
        Assert.Equal((true, (int?)1), (inactive.Asks, inactive.Column));

        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, Billing, activations.Look(repository, Billing).Difference!).Refusal);
        // Nothing is written to a conversation, so only looking again after a while finds it.
        Look();

        var active = Held(IdOf(Billing));
        Assert.Equal((false, (int?)0), (active.Asks, active.Column));
    }

    [Fact]
    public void A_question_one_specialist_passed_to_the_desk_is_on_the_desks_conversation_and_in_its_own_picture_only()
    {
        new ConversationHost(provider: null, TimeProvider.System).Record(Settings(Migration), new PassedUp { Key = "k1", Title = "Which database", Line = "Two are possible. Ask the person." });
        Look();

        var asked = Assert.Single(_feed.Specialist(IdOf(Migration))!.Questions);
        Assert.Equal("Which database", asked.Title);
        Assert.Empty(_feed.Specialist(IdOf(Docs))!.Questions);
        var widget = OnDesk();
        Assert.Equal("Migration", widget.From, ignoreCase: true);
        Assert.Equal("Which database", widget.Title);
        Assert.DoesNotContain(_feed.Conversation(IdOf(Docs))!.Items, i => i.Widget is not null);
    }

    private static readonly DateTimeOffset PassedAt = new(2026, 12, 26, 18, 20, 1, TimeSpan.Zero);

    /// <summary>Adds events to a conversation's log, each so many seconds from the pass-up.</summary>
    private static void Log(ConversationSettings settings, params (int After, TaskEvent Event)[] events)
    {
        Directory.CreateDirectory(settings.Directory);
        var store = new EventStore(Path.Combine(settings.Directory, ConversationHost.LogFile));
        var number = store.ReadAll().Count;
        foreach (var (after, e) in events)
        {
            store.Append(e with { Seq = ++number, At = PassedAt.AddSeconds(after) });
        }
    }

    private ConversationSettings Desk() => new(DeskRoom.Folder(_data.Path, Key), _repo.Root, "m", "s");

    private static TurnStarted Turn(int turn, long upTo = 0) => new() { Turn = turn, SessionId = "s", Fresh = turn == 1, UpTo = upTo };

    private static TurnFinished Done(int turn, bool well = true) => new() { Turn = turn, Succeeded = well, Problem = well ? "" : "The agent exited." };

    private PassedWidget OnDesk() =>
        Assert.Single(_feed.Conversation(WorldView.DeskNodeId(Key))!.Items.Select(i => i.Widget).OfType<PassedWidget>());

    /// <summary>A gap passed up and told to the Desk as its second line, with the Desk's first turn begun on it.</summary>
    private void PassAGap()
    {
        Log(Settings(Migration), (-60, Turn(1)), (0, new PassedUp { Key = "gap:1", Title = "Which database", Line = "Two are possible." }), (1, Done(1)));
        Log(
            Desk(),
            (-300, new Said { From = ConversationState.Human, Text = "Watch the data." }),
            (5, new Said { From = ConversationState.Salon, Text = "Migration raised a matter." }),
            (5, new OwnerTold { Key = Escalations.GapDeskKey(Migration, "gap:1"), Line = 2 }),
            (12, Turn(1, upTo: 2)));
    }

    [Fact]
    public void A_passed_matter_keeps_its_time_and_place_through_later_turns_and_leads_to_the_reply_that_answered_it()
    {
        PassAGap();
        Log(Desk(), (25, new Said { From = ConversationState.Agent, Text = "Keep the one database." }), (26, Done(1)));
        Look();

        (PassedWidget Matter, string[] Order) Read()
        {
            var items = _feed.Conversation(WorldView.DeskNodeId(Key))!.Items;
            return (OnDesk(), [.. items.Where(i => i.Widget is PassedWidget || i.Message?.From != ConversationState.Salon)
                .Select(i => i.Widget is null ? i.Message!.Text : "the matter")]);
        }

        var first = Read();
        Log(Settings(Migration), (3600, Turn(2)), (3601, Done(2)));
        Log(Desk(), (3700, Turn(2, upTo: 2)), (3701, new Said { From = ConversationState.Agent, Text = "All is quiet." }), (3702, Done(2)));
        Look();
        var later = Read();

        Assert.Equal((PassedAt, PassedState.Answered), (first.Matter.At, first.Matter.State));
        Assert.Equal(first.Matter, later.Matter);
        Assert.Equal(["Watch the data.", "the matter", "Keep the one database."], first.Order);
        Assert.Equal([.. first.Order, "All is quiet."], later.Order);
        var reply = Assert.Single(_feed.Conversation(WorldView.DeskNodeId(Key))!.Items, i => i.Id == later.Matter.Reply);
        Assert.Equal("Keep the one database.", reply.Message!.Text);
    }

    [Fact]
    public void A_passed_gap_is_not_answered_while_the_turn_runs_and_after_it_failed_makes_the_desk_wait_until_a_later_one_ends_well()
    {
        var desk = WorldView.DeskNodeId(Key);
        IEnumerable<string> Waiting() => _feed.World.Nodes.Where(WaitRule.Counted).Select(n => n.Id);

        PassAGap();
        using (TaskLock.Take(Desk().Directory, "conversation"))
        {
            Look();
            Assert.Equal(PassedState.BeingAnswered, OnDesk().State);
            Assert.Empty(Waiting());
        }

        Log(Desk(), (20, Done(1, well: false)), (30, Turn(2, upTo: 2)), (40, Done(2, well: false)));
        Look();
        Assert.Equal((PassedState.NotAnswered, "The agent exited."), (OnDesk().State, OnDesk().Reason));
        Assert.Equal([desk], Waiting());
        Assert.Single(_feed.Conversation(desk)!.OpenWidgets);

        // The person's line is the eighth of the log, so the next turn is given up to it.
        Log(Desk(), (50, new Said { From = ConversationState.Human, Text = "Try again." }), (60, Turn(3, upTo: 8)), (70, Done(3)));
        Look();
        Assert.Equal(PassedState.Answered, OnDesk().State);
        Assert.Empty(Waiting());
        Assert.Empty(_feed.Conversation(desk)!.OpenWidgets);
    }

    [Theory]
    [InlineData("TST-PL-1", true, PassedState.Answered, PassedState.Answered)]
    [InlineData("TST-PL-1", false, PassedState.NotAnswered, PassedState.Ended)]
    [InlineData(null, false, PassedState.NotAnswered, PassedState.Ended)]
    public void A_tasks_matter_stands_as_the_desks_turn_left_it_and_waits_on_nobody_once_the_task_is_archived(
        string? plan, bool answered, PassedState standing, PassedState archived)
    {
        var folder = Path.Combine(_repo.TasksDirectory, "stuck");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("direct")));
        var events = new EventStore(Path.Combine(folder, "events.jsonl"));
        events.Append(new TaskStarted { TaskId = "stuck", WorkflowId = "direct", BaseCommit = "c", TaskBranch = "salon/stuck", Plan = plan, Seq = 1 });
        events.Append(new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c", Model = "m", Seq = 2 });
        events.Append(new Escalated { StepId = "implement", Reason = "The checks failed.", Seq = 3 });
        Until.True(() => { _tasks.Refresh(); return _tasks.Find(Key, "stuck") is { Outcome: TaskOutcome.Escalated }; }, "the task to be read");
        // A task of no plan is passed up under the key the Desk is told of it under.
        var bare = Owner.TaskKey(_tasks.Find(Key, "stuck")!);
        var passed = plan is null ? Escalations.SpecialistKeys + bare : bare;
        Log(Settings(Migration), (0, new PassedUp { Key = passed, Line = "It is escalated." }));
        Log(
            Desk(),
            (5, new Said { From = ConversationState.Salon, Text = "Migration passed a matter up." }),
            (5, new OwnerTold { Key = plan is null ? passed : Escalations.DeskKey(new Address("TST", "PL", 1), bare), Line = 1 }),
            (12, Turn(1, upTo: 1)),
            (20, new Said { From = ConversationState.Agent, Text = "Give it more budget." }),
            (21, Done(1, well: answered)));
        Look();
        var before = OnDesk();

        new ArchivedTasks(_data.Path).Set(_repo.Root, "stuck", true);
        Until.True(() => { _tasks.Refresh(); return _tasks.Archived.Any(t => t.TaskId == "stuck"); }, "the task to be archived");
        Look();
        var after = OnDesk();

        Assert.Equal((standing, plan is null ? PassedMatter.Task : PassedMatter.Plan), (before.State, before.Matter));
        Assert.Equal(archived, after.State);
        Assert.Equal(answered, after.Reply is not null);
    }

    [Fact]
    public void A_tasks_matter_the_desk_was_never_told_of_and_that_no_longer_waits_is_ended()
    {
        Log(Settings(Migration), (0, new PassedUp { Key = "specialist:task:gone:budget", Line = "It is out of budget." }));
        Look();

        Assert.Equal(PassedState.Ended, OnDesk().State);
    }
}
