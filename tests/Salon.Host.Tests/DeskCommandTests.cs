using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>An answer to a fork from the page, where the turn it asks for is taken inside the test or not at all.</summary>
public class DeskForkTurnTests
{
    private static void PutFork(SimulatedDesk world, params string[] holds)
    {
        Directory.CreateDirectory(world.Folder);
        new ConversationHost(provider: null, TimeProvider.System).Record(new ConversationSettings(world.Folder, world.Repo.Root, "model-a", ""), new ForkPut
        {
            Id = "TST-PR-1",
            Fork = "Which way?",
            Options = [new ForkOption("a", "Split it", "Two tasks", "Low"), new ForkOption("b", "Keep it whole", "One task", "Medium")],
            Holds = holds,
        });
    }

    // The program named is not there, so no process is started: a turn asked for is reported as not taken.
    private static Task<CommandOutcome> AnswerAsync(SimulatedDesk world, string option = "b") =>
        new MachineCommands(new RepositoryList(world.Home, world.Repo.Source), null, world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(world.Repo.Source), TestEngine.Of<DeskRoomFactory>(world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(world.Repo.Source), "never-started", [], null, world.Home, new PauseFile(world.Home), TimeProvider.System)
            .AnswerAsync(WorldView.DeskNodeId(world.Key), "TST-PR-1", option, null);

    private static Task<CommandOutcome> HandOverAsync(SimulatedDesk world) =>
        new MachineCommands(new RepositoryList(world.Home, world.Repo.Source), null, world.Repo.Source, TestEngine.Of<OwnerRoomFactory>(world.Repo.Source), TestEngine.Of<DeskRoomFactory>(world.Repo.Source), TestEngine.Of<SpecialistRoomFactory>(world.Repo.Source),
            TestEngine.Of<SpendingLimitFactory>(world.Repo.Source), "never-started", [], null, world.Home, new PauseFile(world.Home), TimeProvider.System)
            .HandOverAsync(WorldView.DeskNodeId(world.Key), "the plan");

    [Fact]
    public async Task A_hand_over_whose_Desk_turn_could_not_start_is_closed_and_one_refused_records_nothing()
    {
        using var world = new SimulatedDesk();
        Directory.CreateDirectory(world.Folder);

        var refused = await HandOverAsync(world);

        Assert.False(refused.Done, refused.Message);
        Assert.Empty(world.Log);

        SimulatedDesk.LeftASession(world.Folder);

        var unstarted = await HandOverAsync(world);

        Assert.False(unstarted.Done, unstarted.Message);
        Assert.Contains("never-started", unstarted.Message);
        Assert.Null(world.State.HandoverRequest);
        Assert.Single(world.Log, e => e is HandoverUnmade);
    }

    // The launch has answered well by then, so the move cannot close the request: the turn must.
    [Fact]
    public async Task A_pause_set_before_the_Desks_turn_closes_the_hand_over_that_waited()
    {
        using var world = new SimulatedDesk();
        SimulatedDesk.LeftASession(world.Folder);
        new ConversationHost(provider: null, TimeProvider.System).Record(world.Settings, new HandoverAsked { Keep = "" });
        Assert.True(new PauseFile(world.Home).Pause(world.Repo.Source.Open(world.Repo.Root, new("test", "test@localhost")), PauseNode.Repository));

        await world.RunAsync("desk", "turn", world.Key);

        Assert.Null(world.State.HandoverRequest);
        Assert.StartsWith("The Desk is held by the repository", Assert.Single(world.State.Handovers).Reason);
    }

    [Fact]
    public async Task Dismissing_a_fork_from_the_page_asks_for_no_turn()
    {
        using var world = new SimulatedDesk();
        PutFork(world);

        var outcome = await AnswerAsync(world, Widgets.Dismiss);

        Assert.True(outcome.Done, outcome.Message);
        Assert.DoesNotContain("never-started", outcome.Message);
        Assert.True(world.State.Forks.Single().Withdrawn);
        Assert.DoesNotContain(world.Log, e => e is TurnStarted);
    }

    [Fact]
    public async Task Releasing_held_work_from_the_page_asks_for_no_turn()
    {
        using var world = new SimulatedDesk();
        PutFork(world, "TST-PL-1");
        await AnswerAsync(world);

        var outcome = await AnswerAsync(world, Widgets.Release);

        Assert.True(outcome.Done, outcome.Message);
        Assert.DoesNotContain("never-started", outcome.Message);
        Assert.True(world.State.Forks.Single().Released);
    }

    [Fact]
    public async Task An_answer_given_during_a_turn_is_told_to_the_next_one_after_that_turn_ends()
    {
        using var world = new SimulatedDesk();
        PutFork(world);
        world.Say("hello");
        CommandOutcome? answered = null;

        var (exit, output) = await InProcessSalon.RunAsync(world.Repo.Root, world.Home, world.Repo.Source,
            salon => salon.AddSingleton<ProviderMaker>((_, _) => new AskDeskTests.DuringTurn(
                new FakeProvider(FakeScript.Load(world.Script)), () => answered ??= AnswerAsync(world).GetAwaiter().GetResult())),
            "desk", "turn", world.Key);

        Assert.True(exit == Program.Ok, output);
        Assert.True(answered!.Done, answered.Message);
        Assert.Equal(
            [typeof(TurnStarted), typeof(ForkAnswered), typeof(TurnFinished), typeof(TurnStarted), typeof(TurnFinished)],
            world.Log.Where(e => e is TurnStarted or ForkAnswered or TurnFinished).Select(e => e.GetType()));
        Assert.Contains("option b (Keep it whole)", Assert.Single(world.Sessioned, told => told.Contains("TST-PR-1", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task A_paused_Desk_keeps_the_answer_and_the_person_is_told()
    {
        using var world = new SimulatedDesk();
        PutFork(world);
        Assert.True(new PauseFile(world.Home).Pause(world.Repo.Source.Open(world.Repo.Root, new("test", "test@localhost")), PauseNode.Repository));

        var outcome = await AnswerAsync(world);

        Assert.True(outcome.Done, outcome.Message);
        Assert.StartsWith("Answered. The Desk has not taken its turn: ", outcome.Message);
        Assert.Contains("after Resume", outcome.Message);
        var said = Assert.Single(world.State.Pending);
        Assert.False(world.State.Forks.Single().Open);
        // The server gives the turn after Resume to a word it finds recorded as held.
        Assert.Contains($"{Escalations.HeldKeys}{said.Seq}", world.State.Told.Keys);
    }

    [Fact]
    public async Task A_Desk_at_the_spending_limit_keeps_the_answer_and_the_person_is_told()
    {
        using var world = new SimulatedDesk(new LimitConfig { Tokens = 1, Hours = 24 }, new FakeReply { When = "hello", Say = "Hi", InputTokens = 100 });
        PutFork(world);
        world.Say("hello");
        await world.RunAsync("desk", "turn", world.Key);

        var outcome = await AnswerAsync(world);

        Assert.True(outcome.Done, outcome.Message);
        Assert.StartsWith("Answered. The Desk has not taken its turn: ", outcome.Message);
        Assert.Contains("salon allow", outcome.Message);
        Assert.False(world.State.Forks.Single().Open);
    }

    [Fact]
    public async Task A_Desk_held_at_the_providers_limit_keeps_the_answer_and_the_person_is_told()
    {
        using var world = new SimulatedDesk(new FakeReply { When = "hello", Limit = new FakeLimit { ResetsAt = DateTimeOffset.UtcNow.AddDays(1) } });
        PutFork(world);
        world.Say("hello");
        await world.RunAsync("desk", "turn", world.Key);

        var outcome = await AnswerAsync(world);

        Assert.True(outcome.Done, outcome.Message);
        Assert.StartsWith("Answered. The Desk has not taken its turn: It is held at the provider's usage limit ", outcome.Message);
        Assert.False(world.State.Forks.Single().Open);
    }

    [Fact]
    public async Task A_Desk_with_a_failed_turn_waiting_keeps_the_answer_and_the_person_is_told()
    {
        using var world = new SimulatedDesk();
        PutFork(world);
        world.Say("hello");
        new ConversationHost(provider: null, TimeProvider.System).Refuse(new ConversationSettings(world.Folder, world.Repo.Root, "model-a", ""), "No.");

        var outcome = await AnswerAsync(world);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal("Answered. The Desk has not taken its turn: Its last turn failed or was refused. Send it a message to try again.", outcome.Message);
        Assert.False(world.State.Forks.Single().Open);
    }

    [Fact]
    public async Task An_answer_to_a_fork_that_holds_work_is_owed_a_turn_after_a_failed_one()
    {
        using var world = new SimulatedDesk();
        PutFork(world, "TST-PL-1");
        world.Say("hello");
        new ConversationHost(provider: null, TimeProvider.System).Refuse(new ConversationSettings(world.Folder, world.Repo.Root, "model-a", ""), "No.");

        var outcome = await AnswerAsync(world);

        Assert.True(outcome.Done, outcome.Message);
        // A turn is asked for, and the person is not told to send a message first.
        Assert.Contains("never-started", outcome.Message);
        Assert.DoesNotContain("Send it a message", outcome.Message);
        // The server gives the turn to an answer it finds recorded as held.
        Assert.Contains($"{Escalations.HeldKeys}{world.State.Pending.Last().Seq}", world.State.Told.Keys);
    }
}

/// <summary>
/// A simulated repository whose salon.json names the fake provider with a script for a Desk as well as for tasks,
/// listed in a data folder of its own, where `salon` is run inside the test.
/// </summary>
internal sealed class SimulatedDesk : IDisposable
{
    private readonly DataFolder _home = new();
    private readonly string _outside = Path.Combine(Path.GetTempPath(), "salon-tests", "desk-" + Guid.NewGuid().ToString("N")[..12]);

    public SimulatedDesk(params FakeReply[] replies)
        : this((LimitConfig?)null, replies)
    {
    }

    public SimulatedDesk(LimitConfig? limit, params FakeReply[] replies)
    {
        Directory.CreateDirectory(_outside);
        Script = Path.Combine(_outside, "fake-script.json");
        File.WriteAllText(Script, (SimulatedTestRepo.Script(SimulatedTestRepo.Passing) with { Sessions = Sessions, Replies = [.. replies] }).ToJson());
        Repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "fake",
            Limit = limit,
            ProviderOptions = new Dictionary<string, string> { ["script"] = Script },
        });
        Key = new RepositoryList(Home, Repo.Source).Add(Repo.Root).Key;
    }

    public SimulatedTestRepo Repo { get; }

    public string Key { get; }

    public string Script { get; }

    public string Home => _home.Path;

    public string Folder => DeskRoom.Folder(Home, Key);

    public ConversationState State => ConversationHost.Read(Folder);

    public ConversationSettings Settings => new(Folder, Repo.Root, "model-a", "");

    /// <summary>Writes into a conversation's log a turn that ended well, which leaves its agent a session.</summary>
    public static void LeftASession(string folder)
    {
        Directory.CreateDirectory(folder);
        var store = new EventStore(Path.Combine(folder, ConversationHost.LogFile));
        var last = ConversationHost.Read(folder).LastSeq;
        store.Append(new TurnStarted { Turn = 1, SessionId = "11111111-1111-4111-8111-111111111111", Fresh = true, Seq = last + 1, At = DateTimeOffset.UnixEpoch });
        store.Append(new TurnFinished { Turn = 1, Succeeded = true, Seq = last + 2, At = DateTimeOffset.UnixEpoch });
    }

    public IReadOnlyList<TaskEvent> Log => File.Exists(Path.Combine(Folder, ConversationHost.LogFile)) ? new EventStore(Path.Combine(Folder, ConversationHost.LogFile)).ReadAll() : [];

    private string Sessions => Path.Combine(_outside, "sessions");

    /// <summary>What each turn's agent session was told, a line each.</summary>
    public string[] Sessioned => Directory.Exists(Sessions) ? Directory.GetFiles(Sessions).SelectMany(File.ReadAllLines).ToArray() : [];

    public static FakeReply Proposes(string when = "propose", string name = "Fix it", string workflow = "direct", string description = "Do the thing\nin full") => new()
    {
        When = when,
        Say = "I have proposed it",
        ToolCalls = [new FakeToolCall { Tool = Desk.ProposeTask, Select = [new ProposalArguments { Name = name, Description = description, Workflow = workflow, Budget = "0", Why = "nothing else is near", Writes = WritableBy(workflow) }.ToJson()] }],
    };

    private static string WritableBy(string workflow) => workflow switch
    {
        Plans.Workflow => "docs/salon/plans/**",
        SpecialistDrafting.Workflow => "docs/salon/specialists/writer.json",
        _ => "src/**",
    };

    public Task<(int ExitCode, string Output)> RunAsync(params string[] arguments) =>
        InProcessSalon.RunAsync(Repo.Root, Home, Repo.Source, arguments);

    public void Say(string text) => new ConversationHost(provider: null, TimeProvider.System).Say(Settings, ConversationState.Human, text);

    /// <summary>A file kept outside the repository.</summary>
    public string Outside(string name, string content)
    {
        var path = Path.Combine(_outside, name);
        File.WriteAllText(path, content);
        return path;
    }

    public void Dispose()
    {
        Repo.Dispose();
        _home.Dispose();
        try
        {
            Directory.Delete(_outside, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}

public class DeskCommandTests
{
    [Fact]
    public async Task Say_writes_the_persons_line_runs_a_turn_and_prints_what_the_agent_answered()
    {
        using var world = new SimulatedDesk(new FakeReply { When = "hello", Say = "Hello yourself" });

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "  hello there  ");

        Assert.Equal(Program.Ok, exit);
        Assert.Equal("fake turn 1: Hello yourself", output.Trim());
        Assert.Equal(Path.Combine(world.Home, "desks", world.Key, "conversation.jsonl"), Path.Combine(world.Folder, ConversationHost.LogFile));
        var lines = world.State.Lines;
        Assert.Equal([(ConversationState.Human, "hello there"), (ConversationState.Agent, "fake turn 1: Hello yourself")], lines.Select(l => (l.From, l.Text)));
        Assert.Empty(world.State.Pending);
        Assert.Null(world.State.OpenTurn);
    }

    [Fact]
    public async Task The_first_turn_is_told_the_repository_and_the_next_is_the_session_continued()
    {
        using var world = new SimulatedDesk();

        await world.RunAsync("desk", "say", world.Key, "one");
        await world.RunAsync("desk", "say", world.Key, "two");

        var told = world.Sessioned;
        Assert.Equal(2, told.Length);
        Assert.Contains($"`{world.Key}`", told[0]);
        Assert.EndsWith("one", told[0].TrimEnd());
        Assert.Equal("two", told[1].TrimEnd());
        var answers = world.State.Lines.Where(l => l.From == ConversationState.Agent).Select(l => l.Text).ToList();
        Assert.StartsWith("fake turn 1: heard ", answers[0]);
        Assert.Equal("fake turn 2: heard two", answers[1].TrimEnd());
    }

    [Fact]
    public async Task A_repository_that_is_not_listed_is_refused_and_nothing_is_written()
    {
        using var world = new SimulatedDesk();

        var (exit, output) = await world.RunAsync("desk", "say", "no-such-key", "hello");
        var turn = await world.RunAsync("desk", "turn", "no-such-key");

        Assert.Equal((Program.SetupFailed, Program.SetupFailed), (exit, turn.ExitCode));
        Assert.Contains("No repository 'no-such-key' is listed.", output);
        Assert.Contains("No repository 'no-such-key' is listed.", turn.Output);
        Assert.False(Directory.Exists(DeskRoom.Folder(world.Home, "no-such-key")));
        Assert.Empty(world.Log);
    }

    [Fact]
    public async Task An_empty_say_is_refused_with_nothing_written()
    {
        using var world = new SimulatedDesk();

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "   ");

        Assert.Equal(Program.Invalid, exit);
        Assert.Contains("Say something.", output);
        Assert.Empty(world.Log);
    }

    [Fact]
    public async Task A_scripted_proposal_leaves_a_proposal_and_a_line_saying_so_and_starts_no_task()
    {
        using var world = new SimulatedDesk(SimulatedDesk.Proposes());

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "please propose something");

        Assert.Equal(Program.Ok, exit);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Contains("proposed TST-PR-1: Fix it (direct); approve or turn it down on the page, or with salon decide TST-PR-1 approve|decline", lines);
        Assert.Contains(lines, l => l.StartsWith("fake: propose_task said: Put to the user as proposal TST-PR-1. Nothing has started."));
        var proposal = Assert.Single(world.State.Proposals);
        Assert.True(proposal.Open);
        Assert.Equal(("Fix it", "Do the thing\nin full", "direct", "alongside", "nothing else is near"), (proposal.Asked.Name, proposal.Asked.Description, proposal.Asked.Workflow, proposal.Asked.Where, proposal.Asked.Why));
        Assert.Equal(["propose_task"], world.Log.OfType<TurnToolCall>().Select(c => c.Name));
        Assert.False(Directory.Exists(world.Repo.TasksDirectory));
        Assert.Empty(world.Repo.SalonBranches());
    }

    [Fact]
    public async Task A_proposal_from_an_earlier_turn_is_not_printed_again_by_a_later_one()
    {
        using var world = new SimulatedDesk(SimulatedDesk.Proposes());
        await world.RunAsync("desk", "say", world.Key, "please propose something");

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "and now?");

        Assert.Equal(Program.Ok, exit);
        Assert.DoesNotContain("proposed TST-PR-1", output);
        Assert.Single(world.State.Proposals);
    }

    [Fact]
    public async Task A_turn_with_nothing_pending_writes_nothing_and_prints_nothing()
    {
        using var world = new SimulatedDesk();
        await world.RunAsync("desk", "say", world.Key, "hello");
        var before = world.Log.Count;

        var (exit, output) = await world.RunAsync("desk", "turn", world.Key);

        Assert.Equal((Program.Ok, ""), (exit, output));
        Assert.Equal(before, world.Log.Count);
    }

    [Fact]
    public async Task A_turn_on_a_line_said_by_other_means_answers_it()
    {
        using var world = new SimulatedDesk(new FakeReply { When = "pending", Say = "answered" });
        world.Say("something pending");

        var (exit, output) = await world.RunAsync("desk", "turn", world.Key);

        Assert.Equal(Program.Ok, exit);
        Assert.Equal("fake turn 1: answered", output.Trim());
        Assert.Empty(world.State.Pending);
    }

    [Fact]
    public async Task A_detached_turn_says_it_is_driving_and_writes_the_rest_to_a_driver_file_of_its_own()
    {
        using var world = new SimulatedDesk(new FakeReply { When = "pending", Say = "answered" });
        world.Say("something pending");

        var (exit, output) = await world.RunAsync("--detached", "desk", "turn", world.Key);

        Assert.Equal(Program.Ok, exit);
        Assert.Equal($"driving desk:{world.Key}", output.Trim());
        string text;
        using (var stream = new FileStream(Path.Combine(world.Folder, "driver.out"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var reader = new StreamReader(stream))
        {
            text = reader.ReadToEnd();
        }

        Assert.Matches($@"^--- \d{{4}}-\d\d-\d\d \d\d:\d\d:\d\d salon dev: desk turn {world.Key}", text);
        Assert.Contains("fake turn 1: answered", text);
        Assert.Equal("fake turn 1: answered", world.State.Lines.Single(l => l.From == ConversationState.Agent).Text);
    }

    [Fact]
    public async Task A_turn_asked_for_with_nothing_from_the_person_writes_no_report()
    {
        using var world = new SimulatedDesk();
        // A task of documents needs no check, and so starts nothing.
        var direct = Templates.Load("direct");
        var workflow = world.Outside("documents.json", SalonJson.Serialize(direct with
        {
            Steps = [.. direct.Steps.Where(s => s.Kind != StepKind.Check).Select(s => s.Id == "implement" ? s with { WriteScope = ["docs/notes/**"] } : s)],
        }));
        var script = world.Outside("task-script.json", SimulatedTestRepo.Script(SimulatedTestRepo.Writes("docs/notes/ok.txt", "pass")).ToJson());
        await world.RunAsync("desk", "say", world.Key, "hello");
        var started = await world.RunAsync("task", workflow, "--provider", "fake", "--script", script, "--task-id", "by-desk", "--dispatched-by", "desk", "--wait");
        var approved = await world.RunAsync("decide", "by-desk", "approve", "--wait");
        Assert.True((started.ExitCode, approved.ExitCode) == (Program.Ok, Program.Ok), started.Output + approved.Output);
        var before = world.Log.Count;

        var (exit, output) = await world.RunAsync("desk", "turn", world.Key);

        Assert.Equal((Program.Ok, ""), (exit, output));
        Assert.Equal(before, world.Log.Count);
        Assert.Empty(world.State.Reported);
        // The task is one the Desk does report, at a turn that has something from the person.
        await world.RunAsync("desk", "say", world.Key, "and now?");
        Assert.Single(world.State.Reported);
    }
}
