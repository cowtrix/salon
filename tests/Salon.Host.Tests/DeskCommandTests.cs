using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;

namespace Salon.Host.Tests;

/// <summary>
/// A simulated repository whose salon.json names the fake provider with a script for a Desk as well as for tasks,
/// listed in a data folder of its own, where `salon` is run inside the test.
/// </summary>
internal sealed class SimulatedDesk : IDisposable
{
    private readonly DataFolder _home = new();
    private readonly string _outside = Path.Combine(Path.GetTempPath(), "salon-tests", "desk-" + Guid.NewGuid().ToString("N")[..12]);

    public SimulatedDesk(params FakeReply[] replies)
    {
        Directory.CreateDirectory(_outside);
        Script = Path.Combine(_outside, "fake-script.json");
        File.WriteAllText(Script, (SimulatedTestRepo.Script(SimulatedTestRepo.Passing) with { Sessions = Sessions, Replies = [.. replies] }).ToJson());
        Repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with
        {
            Provider = "fake",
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

    public IReadOnlyList<TaskEvent> Log => File.Exists(Path.Combine(Folder, ConversationHost.LogFile)) ? new EventStore(Path.Combine(Folder, ConversationHost.LogFile)).ReadAll() : [];

    private string Sessions => Path.Combine(_outside, "sessions");

    /// <summary>What each turn's agent session was told, a line each.</summary>
    public string[] Sessioned => Directory.Exists(Sessions) ? Directory.GetFiles(Sessions).SelectMany(File.ReadAllLines).ToArray() : [];

    public static FakeReply Proposes(string when = "propose", string name = "Fix it", string workflow = "direct", string description = "Do the thing\nin full") => new()
    {
        When = when,
        Say = "I have proposed it",
        ToolCalls = [new FakeToolCall { Tool = Desk.ProposeTask, Select = [name, description, workflow, "0", "nothing else is near"] }],
    };

    public Task<(int ExitCode, string Output)> RunAsync(params string[] arguments) =>
        InProcessSalon.RunAsync(Repo.Root, Home, Repo.Source, arguments);

    public void Say(string text) => new ConversationHost(provider: null, TimeProvider.System).Say(new ConversationSettings(Folder, Repo.Root, "model-a", ""), ConversationState.Human, text);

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
        Assert.Contains("proposed TST-PR-1: Fix it (direct); approve or turn it down on the page", lines);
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
