using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Dispatches are made by the test as a turn's tool calls would: no part of salon gives a Specialist a turn yet.</summary>
public sealed class SpecialistDispatchTests : IDisposable
{
    private const string Key = "atlas";

    private const string Name = "migration";

    private readonly SimulatedTestRepo _repo = new(DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
    });

    private readonly TempFolder _data = new();

    /// <summary>Where the next start is cut off, as a crash would cut it; null for one that runs through.</summary>
    private DriverPoint? _cutAt;

    private string _writes = "one\n";

    public SpecialistDispatchTests()
    {
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["direct"], "cap": 100 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        _shown = activations.Look(repository, Name).Difference!;
        Assert.Null(activations.Activate(repository, Name, _shown).Refusal);
    }

    /// <summary>What the person was shown as they activated.</summary>
    private readonly SpecialistDifference _shown;

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private Driver Driving(long tokens = 1)
    {
        var driver = _repo.Driver(new FakeProvider(Script(Passing with { InputTokens = tokens, Files = new() { ["src/ok.txt"] = "pass\n", ["src/shared.txt"] = _writes } })));
        driver.Commands = new SimulatedChecks();
        driver.Limit = new SpendingLimit(
            _repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, Key));
        return driver;
    }

    private static async Task<(bool, string)> Run(Func<Task> start)
    {
        try
        {
            await start();
            return (true, "");
        }
        catch (DriverInterruptedException)
        {
            return (false, "The start was cut off.");
        }
        catch (SalonSetupException e)
        {
            return (false, e.Message);
        }
    }

    private SpecialistLaunching Launching(long tokens) => new(
        (start, _) => Run(() =>
        {
            var driver = Driving(tokens);
            var cut = _cutAt;
            _cutAt = null;
            driver.Probe = (point, _, _) => point == cut;
            return driver.StartAsync(
                Templates.Load(start.Workflow),
                new TaskOptions { TaskId = start.TaskId, Specialist = start.Specialist, Description = start.Description });
        }),
        (taskId, _) => Run(() => Driving(tokens).ResumeAsync(taskId)),
        (taskId, note, _) => Run(() => Driving(tokens).RetryAsync(taskId, note)));

    private SpecialistRoom Room(long tokens = 1) =>
        TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, Launching(tokens));

    private static Task<ToolCallResult> Call(SpecialistRoom room, string tool, params string[] given) =>
        room.Tools(TestEngine.Conversations()).CallAsync(tool, given, CancellationToken.None);

    private static Task<ToolCallResult> Start(SpecialistRoom room, string key = "first", string workflow = "direct") =>
        Call(room, SpecialistAgent.StartTask, key, "Write the page.", workflow, "");

    private string[] Tasks() =>
        Directory.Exists(_repo.TasksDirectory) ? [.. Directory.GetDirectories(_repo.TasksDirectory).Select(d => Path.GetFileName(d)!)] : [];

    [Fact]
    public async Task A_repeated_dispatch_yields_one_task_that_is_the_specialists()
    {
        var first = await Start(Room());
        var again = await Start(Room());

        var task = Assert.Single(Tasks());
        Assert.False(first.Refused, first.Text);
        Assert.Contains("Already dispatched", again.Text);
        Assert.Equal(Name, _repo.Events(task).OfType<TaskStarted>().Single().Specialist);
        Assert.Contains(task, (await Call(Room(), SpecialistAgent.OwnTasks)).Text);
    }

    [Theory]
    [InlineData(nameof(DriverPoint.BeforeStartRecorded))]
    [InlineData(nameof(DriverPoint.AfterStepStarted))]
    public async Task A_dispatch_repeated_after_an_interrupted_start_carries_on_the_one_task(string point)
    {
        _cutAt = Enum.Parse<DriverPoint>(point);
        await Start(Room());

        var again = await Start(Room());

        Assert.False(again.Refused, again.Text);
        var task = Assert.Single(Tasks());
        Assert.Empty(_repo.Events(task).OfType<Escalated>().Select(e => e.Reason));
        Assert.Single(_repo.Events(task).OfType<TaskStarted>());
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events(task)).Outcome);
    }

    [Fact]
    public async Task A_delegated_task_waits_for_a_person_and_the_specialist_has_no_tool_that_decides_it()
    {
        await Start(Room());
        var task = Assert.Single(Tasks());

        foreach (var tool in new[] { "approve", "decide", "answer" })
        {
            Assert.True((await Call(Room(), tool, task)).Refused);
        }

        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events(task)).Outcome);
        Assert.False(_repo.BranchHas("main", "src/shared.txt"));
    }

    [Fact]
    public async Task Overlapping_siblings_both_run_and_their_conflict_is_met_at_the_merge()
    {
        await Start(Room(), "first");
        var first = Assert.Single(Tasks());
        _writes = "two\n";
        var overlapping = await Start(Room(), "second");
        var second = Assert.Single(Tasks(), t => t != first);
        Assert.False(overlapping.Refused, overlapping.Text);

        var landed = await Driving().DecideAsync(first, approve: true);
        await Driving().DecideAsync(second, approve: true);

        Assert.True(landed.Merge!.Done);
        // `direct` loops back to no author, so the task has nobody to resolve the conflict.
        Assert.Contains("src/shared.txt", Assert.Single(_repo.Events(second).OfType<Escalated>()).Reason);
    }

    private SpecialistControls Controls() => new(_data.Path, Key, TestEngine.Of<LandedWork>(_repo.Source));

    private IRepository Opened() => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private string Kept() => File.ReadAllText(Path.Combine(_data.Path, "specialists.json"));

    [Fact]
    public async Task Pausing_leaves_a_running_task_to_go_on_and_archiving_is_refused_while_it_runs()
    {
        SpecialistMove? paused = null, archived = null;
        var driver = Driving();
        driver.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && paused is null)
            {
                paused = Controls().Pause(Opened(), Name);
                archived = Controls().Archive(Opened(), Name);
            }

            return false;
        };
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "running", Specialist = Name, Description = "Write the page." });

        Assert.Null(paused!.Refusal);
        Assert.Contains("has running work: task TST-TK-1", archived!.Refusal);
        Assert.False(archived.Standing.Archived);
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events("running")).Outcome);
        Assert.True((await Start(Room(), "next")).Refused);
    }

    [Fact]
    public void A_turn_that_began_after_the_person_was_asked_refuses_the_archive()
    {
        Assert.Null(Controls().Look(Opened(), Name).Archive);
        var asked = Kept();

        var folder = SpecialistRoom.Folder(_data.Path, Key, Name);
        Directory.CreateDirectory(folder);
        using var turn = TaskLock.Take(folder, "conversation");
        var confirmed = Controls().Archive(Opened(), Name);

        Assert.Contains("has running work: a turn", confirmed.Refusal);
        Assert.Equal(asked, Kept());
    }

    [Fact]
    public async Task An_archived_specialists_gate_is_still_the_persons_and_nothing_new_is_done_for_it()
    {
        var room = Room();
        await Start(room);
        var task = Assert.Single(Tasks());

        Assert.Null(Controls().Archive(Opened(), Name).Refusal);

        var refused = await Start(room, "next");
        Assert.True(refused.Refused);
        Assert.Contains("archived", refused.Text);
        Assert.Equal([task], Tasks());
        Assert.Contains("archived", Assert.Throws<SalonSetupException>(() => Room()).Message);
        var sentBack = await Assert.ThrowsAsync<SalonSetupException>(() => Driving().SendBackAsync(task, "Again.", null));
        Assert.Contains("approve or decline", sentBack.Message);
        var activations = new SpecialistActivations(_data.Path);
        Assert.Contains("archived", activations.Activate(Opened(), Name, _shown).Refusal);
        Assert.True((await Driving().DecideAsync(task, approve: true)).Merge!.Done);
    }

    [Fact]
    public async Task A_task_interrupted_before_the_archive_takes_no_further_agent_step()
    {
        var room = Room();
        _cutAt = DriverPoint.AfterStepStarted;
        await Start(room);
        var task = Assert.Single(Tasks());

        Assert.Null(Controls().Archive(Opened(), Name).Refusal);
        var repeated = await Start(room);
        await Driving().ResumeAsync(task);

        Assert.True(repeated.Refused);
        Assert.Contains("archived", Assert.Single(_repo.Events(task).OfType<Escalated>()).Reason);
        Assert.Single(_repo.Events(task).OfType<StepStarted>());
    }

    [Fact]
    public async Task A_review_an_archive_stopped_runs_on_a_retry_once_the_archive_is_gone_and_no_author_runs_again()
    {
        var driver = Driving();
        driver.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "review";
        // With the loops that send a failed review back to the author.
        var looping = Templates.Load("direct") with { Loops = Templates.Load("reviewed").Loops };
        await Assert.ThrowsAsync<DriverInterruptedException>(() => driver.StartAsync(looping, new TaskOptions { TaskId = "t", Specialist = Name }));
        Assert.Null(Controls().Archive(Opened(), Name).Refusal);
        await Driving().ResumeAsync("t");

        await Driving().RetryAsync("t");

        var stops = _repo.Events("t").OfType<Escalated>().ToList();
        Assert.Equal(["review", "review"], stops.Select(s => s.StepId));
        Assert.Equal(stops[0].Reason, stops[1].Reason);

        // Salon offers no move that undoes an archive: the person removes the activation by hand and activates anew.
        File.Delete(Path.Combine(_data.Path, SpecialistActivations.FileName));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(Opened(), Name, activations.Look(Opened(), Name).Difference!).Refusal);

        var run = await Driving().RetryAsync("t");

        Assert.Equal(TaskOutcome.AwaitingGate, run.Outcome);
        Assert.Single(_repo.Events("t").OfType<StepStarted>(), s => s.StepId == "implement");
    }

    private ProjectBoard Board => new(_data.Path, Key, new BoardConfig(), TimeProvider.System);

    private void Warn(string text) => Board.Post(new BoardDraft(BoardAgent.Person, text));

    /// <summary>A turn of the Specialist in which it does what is given, and the message it was begun with.</summary>
    private static async Task<string> Turn(SpecialistRoom room, Func<Task> during, bool succeeds = true)
    {
        var said = "";
        var host = TestEngine.Conversations(new Talk.Scripted(request =>
        {
            said = request.Message;
            during().GetAwaiter().GetResult();
            return Talk.Events(new AgentFinished("", Succeeded: succeeds));
        }));
        host.Say(room.Settings, ConversationState.Human, "hello");
        await host.RunTurnAsync(room.Settings);
        return said;
    }

    [Fact]
    public async Task A_post_the_specialist_was_not_told_of_stops_a_start_once()
    {
        var room = Room();
        ToolCallResult? stopped = null, started = null;
        string[] between = [];
        await Turn(room, async () =>
        {
            Warn("the warning");
            stopped = await Start(room);
            between = Tasks();
            started = await Start(room);
        });

        Assert.True(stopped!.Refused);
        Assert.Contains("No task was started", stopped.Text);
        Assert.Contains("> the warning", stopped.Text);
        Assert.Empty(between);
        Assert.False(started!.Refused, started.Text);
        Assert.Single(Tasks());
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Fact]
    public async Task A_post_a_refused_start_shows_gets_a_receipt_timed_when_it_was_shown()
    {
        var clock = new Clock();
        var room = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, Launching(1), time: clock);
        var board = new ProjectBoard(_data.Path, Key, new BoardConfig(), clock);
        var host = TestEngine.Conversations(new Talk.Scripted(_ =>
        {
            clock.Now += TimeSpan.FromMinutes(1);
            board.Post(new BoardDraft(BoardAgent.Person, "the warning"));
            clock.Now += TimeSpan.FromMinutes(1);
            Assert.True(Start(room).GetAwaiter().GetResult().Refused);
            clock.Now += TimeSpan.FromMinutes(1);
            return Talk.Events(new AgentFinished("", Succeeded: true));
        }), clock);
        host.Say(room.Settings, ConversationState.Human, "hello");
        var begun = clock.Now;

        await host.RunTurnAsync(room.Settings);

        var turn = Assert.Single(board.ReadingSince().Receipts.Turns);
        Assert.Equal(begun + TimeSpan.FromMinutes(2), Assert.Single(turn.Posts).At);
    }

    [Fact]
    public async Task Untagged_posts_by_salon_stop_no_start_and_are_told_at_a_later_turn()
    {
        var room = Room();
        ToolCallResult? started = null;
        await Turn(room, async () =>
        {
            foreach (var i in Enumerable.Range(1, BoardTelling.MostPosts + 1))
            {
                Board.Post(new BoardDraft(BoardAgent.Salon, $"plain salon words {i:00}."));
            }

            started = await Start(room);
        });
        var later = await Turn(room, () => Task.CompletedTask);

        Assert.False(started!.Refused, started.Text);
        Assert.Single(Tasks());
        Assert.Contains("> plain salon words 11.", later);
    }

    [Fact]
    public async Task A_refusal_shows_only_the_posts_that_hold_the_start()
    {
        var room = Room();
        ToolCallResult? stopped = null, started = null;
        await Turn(room, async () =>
        {
            foreach (var i in Enumerable.Range(1, BoardTelling.MostPosts + 2))
            {
                Board.Post(new BoardDraft(BoardAgent.Salon, $"plain salon words {i:00}."));
            }

            Board.Post(new BoardDraft(BoardAgent.Salon, "tagged salon words.") { Tags = [BoardAgent.Specialist(Name)] });
            Board.Post(new BoardDraft(BoardAgent.Desk, "desk words."));
            stopped = await Start(room);
            started = await Start(room);
        });

        Assert.True(stopped!.Refused);
        Assert.Contains("> tagged salon words.", stopped.Text);
        Assert.Contains("> desk words.", stopped.Text);
        Assert.DoesNotContain("plain salon words", stopped.Text);
        Assert.False(started!.Refused, started.Text);
        Assert.Single(Tasks());
    }

    [Fact]
    public async Task A_post_the_turn_was_told_of_stops_no_start_and_one_it_was_cut_from_does()
    {
        var room = Room();
        foreach (var i in Enumerable.Range(1, BoardTelling.MostPosts))
        {
            Warn($"plain words {i:00}.");
        }

        ToolCallResult? told = null, cut = null;
        await Turn(room, async () => told = await Start(room, "first"));
        foreach (var i in Enumerable.Range(11, BoardTelling.MostPosts + 1))
        {
            Warn($"later words {i:00}.");
        }

        await Turn(room, async () => cut = await Start(room, "second"));

        Assert.False(told!.Refused, told.Text);
        Assert.True(cut!.Refused);
        Assert.Contains("later words 11.", cut.Text);
        Assert.DoesNotContain("later words 21.", cut.Text);
        Assert.Single(Tasks());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Posts_a_refused_start_answered_with_are_given_only_where_the_turn_succeeds(bool succeeds)
    {
        var room = Room();
        await Turn(
            room,
            async () =>
            {
                Warn("the warning");
                await Start(room);
            },
            succeeds);

        Assert.Equal(succeeds ? [] : ["the warning"], Board.Unread(BoardAgent.Specialist(Name)).Select(p => p.Text));
    }

    private static async Task<string> Read(SpecialistRoom room, string before = "", bool expired = false) =>
        (await Call(room, BoardTools.Read, expired ? "yes" : "", before)).Text;

    /// <summary>Posts warnings numbered from 01, which on an empty board are their posts' numbers.</summary>
    private void Warnings(int count)
    {
        foreach (var i in Enumerable.Range(1, count))
        {
            Warn($"words {i:00}.");
        }
    }

    [Fact]
    public async Task A_post_read_in_the_turn_stops_no_start_of_it()
    {
        var room = Room();
        ToolCallResult? started = null;
        await Turn(room, async () =>
        {
            Warn("the warning");
            await Read(room);
            started = await Start(room);
        });

        Assert.False(started!.Refused, started.Text);
        Assert.Single(Tasks());
    }

    [Fact]
    public async Task A_post_the_page_left_out_still_stops_a_start()
    {
        var room = Room();
        ToolCallResult? stopped = null;
        await Turn(room, async () =>
        {
            Warnings(BoardTelling.MostPosts + 1);
            await Read(room);
            stopped = await Start(room);
        });

        Assert.True(stopped!.Refused);
        Assert.Contains("words 01.", stopped.Text);
        Assert.DoesNotContain("words 02.", stopped.Text);
        Assert.Empty(Tasks());
    }

    [Fact]
    public async Task Paging_through_more_posts_than_a_refusal_shows_lets_one_call_start_the_task()
    {
        var room = Room();
        ToolCallResult? started = null;
        await Turn(room, async () =>
        {
            Warnings(23);
            await Read(room);
            await Read(room, before: "14");
            await Read(room, before: "4");
            started = await Start(room);
        });

        Assert.False(started!.Refused, started.Text);
        Assert.Single(Tasks());
    }

    [Fact]
    public async Task An_active_post_read_in_a_turn_that_succeeds_is_given_with_a_receipt_timed_when_it_was_read()
    {
        var clock = new Clock();
        var room = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, Launching(1), time: clock);
        var board = new ProjectBoard(_data.Path, Key, new BoardConfig(), clock);
        var said = "";
        long warning = 0;
        var host = TestEngine.Conversations(new Talk.Scripted(request =>
        {
            said = request.Message;
            if (warning == 0)
            {
                clock.Now += TimeSpan.FromMinutes(1);
                warning = board.Post(new BoardDraft(BoardAgent.Person, "the warning")).Id;
                board.Withdraw(board.Post(new BoardDraft(BoardAgent.Person, "taken back")).Id, BoardAgent.Person);
                clock.Now += TimeSpan.FromMinutes(1);
                Assert.Contains("> taken back", Read(room, expired: true).GetAwaiter().GetResult());
                clock.Now += TimeSpan.FromMinutes(1);
            }

            return Talk.Events(new AgentFinished("", Succeeded: true));
        }), clock);
        host.Say(room.Settings, ConversationState.Human, "hello");
        var begun = clock.Now;
        await host.RunTurnAsync(room.Settings);

        host.Say(room.Settings, ConversationState.Human, "again");
        await host.RunTurnAsync(room.Settings);

        var given = Assert.Single(board.ReadingSince().Receipts.Turns.SelectMany(t => t.Posts));
        Assert.Equal((warning, begun + TimeSpan.FromMinutes(2)), (given.Id, given.At));
        Assert.DoesNotContain("the warning", said);
    }

    [Fact]
    public async Task A_post_read_in_a_turn_that_failed_is_told_again_and_stops_a_start_again()
    {
        var room = Room();
        await Turn(
            room,
            async () =>
            {
                Warnings(BoardTelling.MostPosts + 1);
                await Read(room);
                await Read(room, before: "2");
            },
            succeeds: false);

        ToolCallResult? stopped = null;
        var next = await Turn(room, async () => stopped = await Start(room));

        Assert.Contains("words 11.", next);
        Assert.True(stopped!.Refused);
        Assert.Contains("words 01.", stopped.Text);
    }

    [Fact]
    public async Task A_post_told_or_refused_with_and_then_read_stands_once_in_the_receipt()
    {
        var room = Room();
        Warn("told words");
        await Turn(room, async () =>
        {
            Warn("refused words");
            Assert.True((await Start(room)).Refused);
            await Read(room);
            await Read(room);
        });

        var turn = Assert.Single(Board.ReadingSince().Receipts.Turns);
        Assert.Equal([1L, 2L], turn.Posts.Select(p => p.Id));
    }

    [Fact]
    public async Task A_page_is_answered_where_it_cannot_be_recorded_and_its_posts_stay_unread()
    {
        var room = Room();
        var read = "";
        await Turn(room, async () =>
        {
            Warn("the warning");
            // A folder where the record is written first.
            Directory.CreateDirectory(Path.Combine(room.Settings.Directory, "board.json.pending"));
            read = await Read(room);
        });

        Assert.Contains("> the warning", read);
        Assert.Single(Board.Unread(BoardAgent.Specialist(Name)));
    }

    [Fact]
    public async Task A_post_stops_neither_a_repeated_key_nor_the_resume_of_its_task()
    {
        _cutAt = DriverPoint.AfterStepStarted;
        await Start(Room());
        Warn("the warning");

        var resumed = await Start(Room());
        var again = await Start(Room());

        Assert.False(resumed.Refused, resumed.Text);
        Assert.Contains("Already dispatched", again.Text);
        var task = Assert.Single(Tasks());
        Assert.Equal(TaskOutcome.AwaitingGate, TaskState.Fold(_repo.Events(task)).Outcome);
    }

    [Fact]
    public async Task A_board_that_cannot_be_read_stops_no_start()
    {
        Directory.CreateDirectory(Path.Combine(ProjectBoard.Folder(_data.Path, Key), ProjectBoard.LogFileName));

        var started = await Start(Room());

        Assert.False(started.Refused, started.Text);
        Assert.Single(Tasks());
    }

    [Fact]
    public async Task A_forbidden_workflow_starts_nothing()
    {
        var refused = await Start(Room(), workflow: "reviewed");

        Assert.True(refused.Refused);
        Assert.Contains("may not run the workflow", refused.Text);
        Assert.Empty(Tasks());
        Assert.False(File.Exists(Path.Combine(_repo.Root, "docs", "salon", "catalogue.json")));
    }

    [Theory]
    [InlineData("paused", "is paused")]
    [InlineData("revoked", "migration cannot run")]
    [InlineData("spent", "of its cap of 100")]
    public async Task A_specialist_that_may_not_start_work_is_told_why_and_starts_nothing(string state, string why)
    {
        var room = Room(tokens: 100);
        if (state == "spent")
        {
            await Start(room, "first");
        }
        else if (state == "paused")
        {
            var file = Path.Combine(_data.Path, "specialists.json");
            File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        }
        else
        {
            File.Delete(Path.Combine(_repo.Root, "docs", "salon", "specialists", $"{Name}.json"));
            _repo.Commit("revoke");
        }

        var before = Tasks();
        var refused = await Start(room, "next");

        Assert.True(refused.Refused);
        Assert.Contains(why, refused.Text);
        Assert.Equal(before, Tasks());
    }
}
