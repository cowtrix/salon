using System.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>
/// A simulated repository with a Desk, whose commands start the stand-in: what they asked to be started is done inside
/// the test.
/// </summary>
internal sealed class DeskWorld : IDisposable
{
    private readonly SimulatedDesk _world;

    public DeskWorld(params FakeReply[] replies)
    {
        _world = new SimulatedDesk(replies);
        List = new RepositoryList(Home, Repo.Source);
        StandIn.Says("driving asked\n");
    }

    public StandIn StandIn { get; } = new();

    public SimulatedTestRepo Repo => _world.Repo;

    public string Home => _world.Home;

    public string Script => _world.Script;

    public RepositoryList List { get; }

    public string Key => _world.Key;

    public string NodeId => WorldView.DeskNodeId(Key);

    public string Folder => _world.Folder;

    public ConversationState State => _world.State;

    public ConversationSettings Settings => new(Folder, Repo.Root, "model-a", "");

    public MachineCommands Machine => MachineAt(TimeProvider.System);

    public MachineCommands MachineAt(TimeProvider time) => new(List, null, Repo.Source, TestEngine.Of<OwnerRoomFactory>(Repo.Source), TestEngine.Of<DeskRoomFactory>(Repo.Source), TestEngine.Of<SpecialistRoomFactory>(Repo.Source), TestEngine.Of<SpendingLimitFactory>(Repo.Source), StandIn.FileName, StandIn.Leading, null, Home, new PauseFile(Home), time);

    public IReadOnlyList<TaskEvent> Log => _world.Log;

    public string[] Sessioned => _world.Sessioned;

    public Task<(int ExitCode, string Output)> RunAsync(params string[] arguments) => _world.RunAsync(arguments);

    public Task<(int ExitCode, string Output)> RunLastAsync() => StandIn.RunAsync(StandIn.Launches[^1], Home, Repo.Source);

    /// <summary>Does the start of a task that was asked for, giving the task this id. The id.</summary>
    public async Task<string> DoAsAskedAsync(string taskId = "asked")
    {
        var asked = StandIn.Launches[^1];
        Assert.Equal([TaskLauncher.Detached, "task"], asked.Arguments[..2]);
        var (_, output) = await StandIn.RunAsync(asked with { Arguments = [.. asked.Arguments, "--task-id", taskId] }, Home, Repo.Source);
        Assert.Equal(taskId, SimulatedLaunch.Driven(output));
        return taskId;
    }

    public void Say(string text) => _world.Say(text);

    public void Dispose()
    {
        StandIn.Dispose();
        _world.Dispose();
    }
}

/// <summary>
/// A repository whose salon.json names the fake provider with a script for a Desk as well as for tasks, listed
/// in this test process's own data folder, which is never the machine's.
/// </summary>
internal sealed class GitDeskWorld : IDisposable
{
    private readonly string _sessions = Path.Combine(Path.GetTempPath(), "salon-tests", "sessions-" + Guid.NewGuid().ToString("N")[..12]);

    public GitDeskWorld(params FakeReply[] replies)
    {
        Home = Environment.GetEnvironmentVariable(TestHome.Variable)!;
        var script = Script(Passing) with { Sessions = _sessions, Replies = [.. replies] };
        Launch = new LaunchRepo(fake: script);
        List = new RepositoryList(Home, RealGit.Source);
        Listed = List.Add(Launch.Repo.Root);
    }

    public string Home { get; }

    public LaunchRepo Launch { get; }

    public RepositoryList List { get; }

    public ListedRepository Listed { get; }

    public string Key => Listed.Key;

    public string Folder => DeskRoom.Folder(Home, Key);

    public ConversationState State => ConversationHost.Read(Folder);

    public ConversationSettings Settings => new(Folder, Launch.Repo.Root, "model-a", "");

    public (int ExitCode, string Output) Salon(params string[] arguments) =>
        Commands.Run("dotnet", Launch.Repo.Root, [], [HeldTask.Cli, .. arguments]);

    public void Say(string text) => new ConversationHost(provider: null, TimeProvider.System).Say(Settings, ConversationState.Human, text);

    public void Dispose()
    {
        HeldTask.WaitFor(() => TaskLock.Driver(Folder) is null && !File.Exists(Path.Combine(Folder, TaskLock.OwnerFile)), "the Desk's turn to end");
        List.Remove(Key);
        Launch.Dispose();
        foreach (var folder in new[] { Folder, _sessions })
        {
            try
            {
                Directory.Delete(folder, recursive: true);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or DirectoryNotFoundException)
            {
            }
        }
    }
}

// On git: a turn here meets one held by another process, and the started `salon` is given git and no simulation.
[Trait("Tier", "process")]
public class DeskCliTests
{
    [Fact]
    public void A_turn_refused_as_busy_is_tried_again_for_a_few_seconds_and_then_runs()
    {
        using var world = new GitDeskWorld(new FakeReply { When = "pending", Say = "answered" });
        world.Say("something pending");
        Directory.CreateDirectory(world.Folder);
        var held = TaskLock.Take(world.Folder, "conversation");
        Process turn;
        try
        {
            turn = StartTurn(world);
            Thread.Sleep(1_000);
        }
        finally
        {
            held.Dispose();
        }

        var output = turn.StandardOutput.ReadToEnd();
        turn.WaitForExit();

        Assert.Equal(Program.Ok, turn.ExitCode);
        Assert.Equal("fake turn 1: answered", output.Trim());
        Assert.Empty(world.State.Pending);
        turn.Dispose();
    }

    [Fact]
    public void A_turn_that_stays_busy_gives_up_after_the_wait_and_leaves_what_was_said_to_be_answered()
    {
        using var world = new GitDeskWorld();
        world.Say("something pending");
        Directory.CreateDirectory(world.Folder);
        using var held = TaskLock.Take(world.Folder, "conversation");

        var (exit, output) = world.Salon("desk", "turn", world.Key);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Contains("already taking a turn", output);
        Assert.Single(world.State.Pending);
    }

    [Fact]
    public void A_turn_that_finds_the_conversation_taken_after_its_own_turn_ends_quietly_with_its_answer_printed()
    {
        using var world = new GitDeskWorld(new FakeReply { When = "first", Say = "answered" });
        world.Say("first");
        Directory.CreateDirectory(world.Folder);
        var path = Path.Combine(world.Folder, TaskLock.LockFile);
        var patience = Stopwatch.StartNew();
        FileStream? Grab()
        {
            try
            {
                return new FileStream(path, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            }
            catch (IOException)
            {
                return null;
            }
        }

        var turn = StartTurn(world);
        FileStream? taken = null;
        string output;
        try
        {
            // Wait for the other process to hold the conversation, then for its turn to open, and say something more.
            while (patience.Elapsed < TimeSpan.FromSeconds(30))
            {
                if (Grab() is { } free)
                {
                    free.Dispose();
                }
                else
                {
                    break;
                }
            }

            while (world.State.OpenTurn is null && !turn.HasExited && patience.Elapsed < TimeSpan.FromSeconds(30))
            {
            }

            world.Say("second");
            while (taken is null && !turn.HasExited && patience.Elapsed < TimeSpan.FromSeconds(30))
            {
                taken = Grab();
            }

            output = turn.StandardOutput.ReadToEnd();
            Assert.True(turn.WaitForExit(60_000));
        }
        finally
        {
            taken?.Dispose();
        }

        Assert.Equal(Program.Ok, turn.ExitCode);
        Assert.Contains("fake turn 1: answered", output);
        // The turn may have taken the conversation back first and answered the second line itself.
        if (taken is not null && !output.Contains("fake turn 2"))
        {
            Assert.Equal("second", Assert.Single(world.State.Pending).Text);
        }

        turn.Dispose();
    }

    private static Process StartTurn(GitDeskWorld world)
    {
        var info = new ProcessStartInfo("dotnet")
        {
            WorkingDirectory = world.Launch.Repo.Root,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var argument in (string[])[HeldTask.Cli, "desk", "turn", world.Key])
        {
            info.ArgumentList.Add(argument);
        }

        return Process.Start(info)!;
    }
}

public class DispatchedByCommandTests
{
    [Fact]
    public async Task A_provider_option_flag_dispatched_by_is_not_passed_on_to_the_provider()
    {
        using var commanded = new CommandedRepo();

        var (exit, output, taskId) = await commanded.Start(SimulatedTestRepo.Script(CommandedRepo.Passing), "--dispatched-by", "desk");

        var folder = Path.Combine(Driver.TasksDirectory(commanded.Repo.Root), taskId);
        Assert.DoesNotContain("dispatched", File.ReadAllText(Path.Combine(folder, "task.json")));
        var started = Assert.IsType<TaskStarted>(commanded.Repo.Events(taskId)[0]);
        Assert.Equal("desk", started.DispatchedBy);
        Assert.True(exit != Program.Invalid, output);
    }

    [Fact]
    public async Task A_task_started_without_the_flag_has_no_dispatcher()
    {
        using var commanded = new CommandedRepo();

        var (_, _, taskId) = await commanded.Start(SimulatedTestRepo.Script(CommandedRepo.Passing));

        Assert.Equal("", Assert.IsType<TaskStarted>(commanded.Repo.Events(taskId)[0]).DispatchedBy);
    }
}

// Each test here starts the stand-in.
[Trait("Tier", "process")]
public class DeskLauncherTests
{
    [Fact]
    public async Task The_launcher_starts_a_task_with_the_dispatcher_given_and_without_one_leaves_the_flag_off()
    {
        using var launch = new SimulatedLaunch();

        var byDesk = await launch.TaskStartedByAsync(Desk.Dispatcher);
        var byHuman = await launch.TaskStartedByAsync("");

        Assert.Equal("desk", Assert.IsType<TaskStarted>(launch.Repo.Events(byDesk)[0]).DispatchedBy);
        Assert.Equal("", Assert.IsType<TaskStarted>(launch.Repo.Events(byHuman)[0]).DispatchedBy);
        var asked = launch.StandIn.Launches;
        Assert.Equal("desk", asked[0].After("--dispatched-by"));
        Assert.Single(asked[0].Arguments, "--dispatched-by");
        Assert.DoesNotContain("--dispatched-by", asked[1].Arguments);
    }

    [Fact]
    public async Task The_desk_turn_is_launched_detached_and_the_launcher_says_it_is_being_driven()
    {
        using var world = new DeskWorld(new FakeReply { When = "pending", Say = "answered" });
        world.Say("something pending");
        world.StandIn.Says($"driving desk:{world.Key}\n");

        var outcome = await world.StandIn.Launcher(world.Repo.Root).DeskTurnAsync(world.Key);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal($"desk:{world.Key}", outcome.TaskId);
        Assert.Equal([TaskLauncher.Detached, "desk", "turn", world.Key], Assert.Single(world.StandIn.Launches).Arguments);
        var (_, output) = await world.RunLastAsync();
        Assert.Contains($"driving desk:{world.Key}", output);
        Assert.Contains(world.State.Lines, l => l.From == ConversationState.Agent);
    }

    [Fact]
    public async Task A_desk_turn_that_cannot_start_is_reported_with_what_it_said()
    {
        using var world = new DeskWorld();

        world.StandIn.Says("", exitCode: Program.SetupFailed, complains: "No repository 'no-such-key' is listed.\n");

        var outcome = await world.StandIn.Launcher(world.Repo.Root).DeskTurnAsync("no-such-key");

        Assert.False(outcome.Done);
        Assert.Contains("No repository 'no-such-key' is listed.", outcome.Message);
        var (_, output) = await world.RunLastAsync();
        Assert.Contains("No repository 'no-such-key' is listed.", output);
        StandIn.NeverDriving(output);
    }
}

// The machine's commands are built over the stand-in, which a test of them starts.
[Trait("Tier", "process")]
public class DeskForkAnswerTests
{
    private static DeskWorld WithOpenFork()
    {
        var world = new DeskWorld();
        new ConversationHost(provider: null, TimeProvider.System).Record(world.Settings, new ForkPut
        {
            Id = "TST-PR-1",
            Fork = "Which way?",
            Options = [new ForkOption("a", "Split it", "Two tasks", "Low"), new ForkOption("b", "Keep it whole", "One task", "Medium")],
        });
        return world;
    }

    [Fact]
    public async Task An_answer_to_a_fork_is_recorded_once_and_a_second_answer_is_refused_saying_it_is_answered()
    {
        using var world = WithOpenFork();

        var first = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", "b", "smaller");
        var after = world.Log.Count;
        var second = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", "a", null);

        Assert.True(first.Done, first.Message);
        var answer = Assert.Single(world.Log.OfType<ForkAnswered>());
        Assert.Equal(("TST-PR-1", "b", "smaller"), (answer.Id, answer.Option, answer.Words));
        Assert.False(world.State.Forks.Single().Open);
        Assert.Equal((false, "Fork TST-PR-1 is already answered."), (second.Done, second.Message));
        Assert.Equal(after, world.Log.Count);
        Assert.Single(world.StandIn.Launches);
    }

    [Fact]
    public async Task An_answer_to_a_fork_with_no_such_option_or_nothing_in_it_is_refused_and_leaves_it_open()
    {
        using var world = WithOpenFork();

        var wrong = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", "c", null);
        var withdrawn = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", "withdraw", null);
        var empty = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", null, "  ");

        Assert.Equal((false, "Fork TST-PR-1 has no option c."), (wrong.Done, wrong.Message));
        Assert.False(withdrawn.Done);
        Assert.False(empty.Done);
        Assert.True(world.State.Forks.Single().Open);
    }

    [Fact]
    public async Task An_answer_to_a_fork_starts_one_turn_of_the_desk_that_is_told_it()
    {
        using var world = WithOpenFork();

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", "b", null);

        Assert.Equal((true, ""), (outcome.Done, outcome.Message));
        Assert.Equal([TaskLauncher.Detached, "desk", "turn", world.Key], Assert.Single(world.StandIn.Launches).Arguments);
        var (exitCode, output) = await world.RunLastAsync();
        Assert.True(exitCode == Program.Ok, output);
        Assert.Single(world.Log.OfType<TurnStarted>());
        Assert.Contains("option b (Keep it whole)", Assert.Single(world.Sessioned, told => told.Contains("TST-PR-1", StringComparison.Ordinal)));
        Assert.Empty(world.State.Pending);
    }

    [Fact]
    public async Task An_answer_to_a_fork_in_words_only_is_told_as_words()
    {
        using var world = WithOpenFork();

        await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", null, "Neither: do it later");

        Assert.Contains("answered in words, taking none of the options: Neither: do it later", world.State.Message(first: false, "standing"));
        Assert.Null(world.Log.OfType<ForkAnswered>().Single().Option);
    }
}

// Each test here starts the stand-in.
[Trait("Tier", "process")]
public class DeskMachineCommandsTests
{
    private static async Task<CommandOutcome> SendAndWait(DeskWorld world, string text)
    {
        var outcome = await world.Machine.SendAsync(world.NodeId, text);
        if (outcome.Done)
        {
            Assert.Equal([TaskLauncher.Detached, "desk", "turn", world.Key], world.StandIn.Launches[^1].Arguments);
            var (exitCode, output) = await world.RunLastAsync();
            Assert.True(exitCode == Program.Ok, output);
        }

        return outcome;
    }

    [Fact]
    public async Task Send_to_a_desk_appends_the_persons_line_and_the_turn_that_follows_leaves_the_answer_in_the_log()
    {
        using var world = new DeskWorld(new FakeReply { When = "hello", Say = "Hi" });

        var outcome = await SendAndWait(world, "  hello  ");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal([(ConversationState.Human, "hello"), (ConversationState.Agent, "fake turn 1: Hi")], world.State.Lines.Select(l => (l.From, l.Text)));
    }

    [Fact]
    public async Task Send_to_anything_that_is_not_a_listed_repositorys_desk_is_refused_and_nothing_is_written()
    {
        using var world = new DeskWorld();

        foreach (var node in new[] { $"{world.Key}", $"{world.Key}/some-task", "nowhere/@desk", $"{world.Key}/@board/x", "@desk", "", "/@desk", $"{world.Key}/@desk/extra" })
        {
            var outcome = await world.Machine.SendAsync(node, "hello");

            Assert.Equal((false, "That cannot be talked to."), (outcome.Done, outcome.Message));
        }

        Assert.Empty(world.Log);
        Assert.False(Directory.Exists(world.Folder));
    }

    [Fact]
    public async Task An_empty_message_is_refused_and_nothing_is_written()
    {
        using var world = new DeskWorld();

        foreach (var text in new[] { "", "   ", "\n\t" })
        {
            var outcome = await world.Machine.SendAsync(world.NodeId, text);

            Assert.Equal((false, "Say something first."), (outcome.Done, outcome.Message));
        }

        Assert.Empty(world.Log);
    }

    [Fact]
    public async Task What_is_said_to_a_busy_desk_is_kept_for_its_next_turn()
    {
        using var world = new DeskWorld();
        Directory.CreateDirectory(world.Folder);
        using var held = TaskLock.Take(world.Folder, "conversation");
        // `salon` says it drives before it finds the conversation taken.
        world.StandIn.Says($"{TaskLauncher.DrivingPrefix}desk:{world.Key}\n");

        var outcome = await world.Machine.SendAsync(world.NodeId, "while you are busy");
        var (exitCode, output) = await world.RunLastAsync();

        Assert.Equal((true, ""), (outcome.Done, outcome.Message));
        Assert.True(exitCode == Program.SetupFailed, output);
        Assert.Equal("while you are busy", Assert.Single(world.State.Pending).Text);
    }

    [Fact]
    public async Task What_is_said_is_kept_when_a_turn_cannot_be_taken_and_the_page_is_told()
    {
        using var world = new DeskWorld();
        world.Repo.Write(SalonConfig.RelativePath, SalonJson.Serialize(SimulatedTestRepo.DefaultConfig with { Models = new Dictionary<string, string>() }));
        var why = $"The repository '{world.Key}' names no model in its salon.json for its Desk to use.";
        world.StandIn.Says("", exitCode: Program.SetupFailed, complains: why + "\n");

        var outcome = await world.Machine.SendAsync(world.NodeId, "to no model");
        var (exitCode, output) = await world.RunLastAsync();

        Assert.True(outcome.Done, outcome.Message);
        Assert.Contains($"The Desk has not taken its turn: {why}", outcome.Message);
        Assert.True(exitCode == Program.SetupFailed, output);
        Assert.Contains(why, output);
        StandIn.NeverDriving(output);
        Assert.Equal("to no model", Assert.Single(world.State.Pending).Text);
    }

    private static async Task<(DeskWorld World, string Id)> WithOpenProposal(string workflow = "direct")
    {
        var world = new DeskWorld(SimulatedDesk.Proposes(workflow: workflow));
        var outcome = await SendAndWait(world, "please propose something");
        Assert.True(outcome.Done, outcome.Message);
        Assert.Single(world.State.Proposals);
        return (world, "TST-PR-1");
    }

    [Fact]
    public async Task Approving_a_proposal_with_an_old_task_id_starts_a_task_under_a_new_number_and_keeps_the_old_id()
    {
        using var world = new DeskWorld();
        const string old = "TST-TK-77";
        new ConversationHost(provider: null, TimeProvider.System).Record(world.Settings, new TaskProposed { Id = old, Name = "Fix it", Description = "Do the thing", Workflow = "direct" });
        await Underway(world);

        var outcome = await world.Machine.AnswerAsync(world.NodeId, old, "approve", null);

        Assert.True(outcome.Done, outcome.Message);
        var done = await world.DoAsAskedAsync("done");
        var decided = Assert.Single(world.State.Proposals).Decided!;
        Assert.Equal((old, outcome.TaskId), (decided.Id, decided.TaskId));
        var started = Driver.ReadTaskInfo(world.Repo.Root, done, world.Repo.Source).Address;
        Assert.Matches(@"^TST-TK-\d+$", started);
        Assert.NotEqual(old, started);
        var told = world.State.Lines.Last().Text;
        Assert.Contains($"approved proposal {old}", told);
    }

    [Fact]
    public async Task An_approved_plan_reaches_both_adapters_with_the_models_the_Desk_chose()
    {
        // The launcher hands the proposal to another process. The two adapters must receive the executable
        // paths and the planner must be able to write through the real MCP server in its isolated directory.
        using var world = new DeskWorld();
        var stub = Path.Combine(Commands.BuildOutput("tests", "StubClaude"), OperatingSystem.IsWindows() ? "stub-claude.exe" : "stub-claude");
        var path = Path.GetRelativePath(world.Repo.Root, stub);
        var config = SalonJson.ParseConfig("""
            {
              "provider": "claude-code", "prefix": "TST",
              "models": { "strong": "ordinary", "verifier": "usual", "fable": { "id": "reviewer-id", "weight": 4 } },
              "providers": { "codex": { "models": { "astra": { "id": "planner-id", "weight": 4 } } } }
            }
            """) with
        {
            ProviderOptions = new Dictionary<string, string> { ["claude-path"] = path, ["codex-path"] = path },
            Registered = Salon.Cli.ProviderRegistrations.Shipped.ForCore,
        };
        world.Repo.WriteConfig(config);
        var desk = TestEngine.DeskRoom(world.Home, world.Key, world.Repo.Root, ["plan"], "ordinary", world.Repo.Source, config);
        var proposal = await desk.Tools(TestEngine.Conversations()).CallAsync(Desk.ProposeTask,
            [new ProposalArguments { Name = "A plan", Description = "Plan the change [stub:mixed-plan]", Workflow = "plan", Budget = "0", Writes = "docs/salon/plans/**", StepModels = """{"plan":"codex/astra","review":"claude-code/fable"}""" }.ToJson()],
            CancellationToken.None);
        Assert.False(proposal.Refused, proposal.Text);
        var id = Assert.Single(world.State.Proposals).Asked.Id;
        var approval = await world.Machine.AnswerAsync(world.NodeId, id, "approve", null);
        Assert.True(approval.Done, approval.Message);

        var task = await world.DoAsAskedAsync();
        var log = world.Repo.Events(task);
        var state = TaskState.Fold(log);
        Assert.Equal(TaskOutcome.AwaitingGate, state.Outcome);
        var spent = Spending.Of(log);
        Assert.Equal(["codex", "claude-code"], spent.Select(s => s.Provider));
        Assert.Equal(200, Spending.Weighted(spent, config));
    }

    [Fact]
    public async Task Approving_an_open_proposal_starts_the_task_as_dispatched_by_the_desk_records_it_and_says_so_in_the_conversation()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        await Underway(world);

        var outcome = await world.Machine.AnswerAsync(world.NodeId, id, "approve", null);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal("asked", outcome.TaskId);
        var done = await world.DoAsAskedAsync("done");
        var started = Assert.IsType<TaskStarted>(world.Repo.Events(done)[0]);
        Assert.Equal(("desk", "Do the thing\nin full"), (started.DispatchedBy, started.Description));
        var decided = Assert.Single(world.State.Proposals).Decided!;
        Assert.Equal((id, true, outcome.TaskId, null, ""), (decided.Id, decided.Approved, decided.TaskId, decided.Description, decided.Note));
        var told = world.State.Lines.Last();
        Assert.Equal(ConversationState.Salon, told.From);
        var address = Driver.ReadTaskInfo(world.Repo.Root, outcome.TaskId!, world.Repo.Source).Address;
        Assert.Matches(@"^TST-PR-\d+$", id);
        Assert.Matches(@"^TST-TK-\d+$", Driver.ReadTaskInfo(world.Repo.Root, done, world.Repo.Source).Address);
        Assert.Contains($"approved proposal {id}", told.Text);
        Assert.Contains($"`{address}`", told.Text);
    }

    [Fact]
    public async Task A_specialist_proposal_starts_nothing_until_the_person_approves_it()
    {
        var (world, id) = await WithOpenProposal(SpecialistDrafting.Workflow);
        using var _ = world;

        Assert.True(Assert.Single(world.State.Proposals).Open);
        Assert.Equal([[TaskLauncher.Detached, "desk", "turn", world.Key]], world.StandIn.Launches.Select(l => l.Arguments));
        Assert.False(Directory.Exists(world.Repo.TasksDirectory) && Directory.GetDirectories(world.Repo.TasksDirectory).Length > 0);

        var outcome = await world.Machine.AnswerAsync(world.NodeId, id, "approve", null);

        Assert.True(outcome.Done, outcome.Message);
        var asked = world.StandIn.Launches[^1];
        Assert.Equal([TaskLauncher.Detached, "task"], asked.Arguments[..2]);
        Assert.Equal(outcome.TaskId, Assert.Single(world.State.Proposals).Decided!.TaskId);
    }

    /// <summary>A task there already is under the id the stand-in says is driven, as it has one by the time `salon` says so.</summary>
    private static async Task Underway(DeskWorld world)
    {
        var (_, output) = await world.RunAsync("task", "direct", "--provider", "fake", "--script", world.Script, "--task-id", "asked", "--wait");
        Assert.True(File.Exists(Path.Combine(world.Repo.TasksDirectory, "asked", "events.jsonl")), output);
    }

    [Fact]
    public async Task Approving_a_proposal_to_rewrite_a_plan_starts_a_task_that_rewrites_it()
    {
        using var world = new DeskWorld(new FakeReply
        {
            When = "propose",
            Say = "I have proposed it",
            ToolCalls = [new FakeToolCall { Tool = Desk.ProposeTask, Select = [new ProposalArguments { Name = "Plan again", Description = "Rewrite it", Workflow = Plans.Workflow, Budget = "0", Writes = "docs/salon/plans/**", Rewrites = "TST-PL-3" }.ToJson()] }],
        });
        world.Repo.Write("docs/salon/plans/TST-PL-3-a-plan.md", "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        world.Repo.Commit("A plan");
        Assert.True((await SendAndWait(world, "please propose something")).Done);
        Assert.Single(world.State.Proposals);

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", "approve", null);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal("TST-PL-3", world.StandIn.Launches[^1].After("--rewrites"));
        await world.DoAsAskedAsync();
        var started = Assert.IsType<TaskStarted>(world.Repo.Events(outcome.TaskId!)[0]);
        Assert.Equal(("TST-PL-3", "docs/salon/plans/TST-PL-3-a-plan.md"), (started.WritesPlan, started.RewrittenDocument));
    }

    [Fact]
    public async Task Approving_a_proposal_to_rewrite_two_plans_starts_a_task_that_rewrites_both()
    {
        using var world = new DeskWorld(new FakeReply
        {
            When = "propose",
            Say = "I have proposed it",
            ToolCalls = [new FakeToolCall { Tool = Desk.ProposeTask, Select = [new ProposalArguments { Name = "Plan again", Description = "Rewrite them", Workflow = Plans.Workflow, Budget = "0", Writes = "docs/salon/plans/**", Rewrites = "TST-PL-3, TST-PL-4" }.ToJson()] }],
        });
        const string Plan = "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n";
        world.Repo.Write("docs/salon/plans/TST-PL-3-a-plan.md", Plan);
        world.Repo.Write("docs/salon/plans/TST-PL-4-another.md", Plan);
        world.Repo.Commit("Two plans");
        Assert.True((await SendAndWait(world, "please propose something")).Done);
        Assert.Single(world.State.Proposals);

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", "approve", null);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal("TST-PL-3, TST-PL-4", world.StandIn.Launches[^1].After("--rewrites"));
        await world.DoAsAskedAsync();
        var started = Assert.IsType<TaskStarted>(world.Repo.Events(outcome.TaskId!)[0]);
        Assert.Equal([("TST-PL-3", "docs/salon/plans/TST-PL-3-a-plan.md"), ("TST-PL-4", "docs/salon/plans/TST-PL-4-another.md")], TaskState.Fold(world.Repo.Events(outcome.TaskId!)).RewrittenPlans.Select(p => (p.Plan, p.Document)));
    }

    /// <summary>
    /// Makes the log read-only once it holds <paramref name="entry"/>. A conversation asks for the time of a line between reading the log
    /// and writing the line, on the thread that writes, so the first line after <paramref name="entry"/> cannot be written.
    /// </summary>
    private sealed class ReadOnlyAfter(string log, string entry) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            if (File.ReadAllText(log).Contains(entry, StringComparison.Ordinal))
            {
                File.SetAttributes(log, FileAttributes.ReadOnly);
            }

            return base.GetUtcNow();
        }
    }

    /// <summary>Approves the proposal while the conversation's log stops taking lines after <paramref name="entry"/>.</summary>
    private static async Task<CommandOutcome> ApproveWithLogClosedAfter(DeskWorld world, string id, string entry)
    {
        var log = Path.Combine(world.Folder, ConversationHost.LogFile);
        try
        {
            return await world.MachineAt(new ReadOnlyAfter(log, entry)).AnswerAsync(world.NodeId, id, "approve", null);
        }
        finally
        {
            File.SetAttributes(log, FileAttributes.Normal);
        }
    }

    [Fact]
    public async Task When_the_decision_is_recorded_but_the_desk_cannot_be_told_the_message_says_so_and_not_that_the_proposal_still_waits()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        var outcome = await ApproveWithLogClosedAfter(world, id, "proposalDecided");

        Assert.True(outcome.Done);
        Assert.NotNull(outcome.TaskId);
        Assert.Contains($"Task {outcome.TaskId} was started.", outcome.Message);
        Assert.Contains("could not be told", outcome.Message);
        Assert.DoesNotContain("still shows as waiting", outcome.Message);
        var decided = Assert.Single(world.State.Proposals).Decided!;
        Assert.Equal((id, true, outcome.TaskId), (decided.Id, decided.Approved, decided.TaskId));
        Assert.DoesNotContain(world.State.Lines, l => l.Text.Contains("The user approved proposal"));
    }

    [Fact]
    public async Task When_the_decision_itself_cannot_be_recorded_the_message_says_the_proposal_still_waits_and_not_to_approve_it_again()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        // The claim comes before the task starts, and the decision is the line that matters after it.
        var outcome = await ApproveWithLogClosedAfter(world, id, "proposalClaimed");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Contains("still shows as waiting", outcome.Message);
        Assert.Contains($"Task {outcome.TaskId} was started", outcome.Message);
        Assert.DoesNotContain("could not be told", outcome.Message);
        Assert.True(Assert.Single(world.State.Proposals).Open);
    }

    [Theory]
    [InlineData(null, "Do the thing")]
    [InlineData("Do a smaller thing", "Do a smaller thing")]
    public async Task Approving_a_proposal_with_a_workflow_assembled_for_it_runs_that_workflow(string? text, string asked)
    {
        using var world = new DeskWorld();
        var config = ConfigLoader.Load(world.Repo.Root) with { Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**", "tests/**"] } } };
        world.Repo.WriteConfig(config);
        var built = Assembly.Build("""
            { "steps": [
              { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
              { "id": "check", "step": "check" },
              { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
              { "id": "approve", "step": "approve" } ],
              "loops": [ { "from": "check", "backTo": "implement", "limit": 4 } ] }
            """, config, Assembly.Id);
        var assembled = built.Workflow ?? throw new Xunit.Sdk.XunitException(string.Join(" ", built.Problems));
        new ConversationHost(provider: null, TimeProvider.System).Record(world.Settings, new TaskProposed { Id = "P1", Name = "Fix it", Description = "Do the thing", Workflow = Assembly.Id, Assembled = assembled });

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "P1", "approve", text);

        Assert.True(outcome.Done, outcome.Message);
        await world.DoAsAskedAsync();
        var started = Assert.IsType<TaskStarted>(world.Repo.Events(outcome.TaskId!)[0]);
        Assert.Equal(("assembled", "desk", asked), (started.WorkflowId, started.DispatchedBy, started.Description));
        Assert.Equal(SalonJson.Serialize(assembled), SalonJson.Serialize(new TaskArchive(world.Repo.Root, world.Repo.Source).Workflow(outcome.TaskId!)));
        Assert.Equal(outcome.TaskId, Assert.Single(world.State.Proposals).Decided!.TaskId);
    }

    [Fact]
    public async Task Approving_with_changed_text_asks_the_task_the_changed_text_and_the_decision_holds_it()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        await Underway(world);

        var outcome = await world.Machine.AnswerAsync(world.NodeId, id, "approve", "  Do a smaller thing  ");

        Assert.True(outcome.Done, outcome.Message);
        var done = await world.DoAsAskedAsync("done");
        Assert.Equal("Do a smaller thing", Assert.IsType<TaskStarted>(world.Repo.Events(done)[0]).Description);
        var decided = Assert.Single(world.State.Proposals).Decided!;
        Assert.Equal("Do a smaller thing", decided.Description);
        var address = Driver.ReadTaskInfo(world.Repo.Root, outcome.TaskId!, world.Repo.Source).Address;
        Assert.NotNull(address);
        Assert.Contains($"approved proposal {id}, after changing", world.State.Lines.Last().Text);
        Assert.Contains($"`{address}`", world.State.Lines.Last().Text);
    }

    [Fact]
    public async Task Approving_with_the_text_unchanged_does_not_say_it_was_changed()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        var outcome = await world.Machine.AnswerAsync(world.NodeId, id, "approve", "Do the thing\nin full");

        Assert.True(outcome.Done, outcome.Message);
        Assert.Null(Assert.Single(world.State.Proposals).Decided!.Description);
        Assert.DoesNotContain("changing", world.State.Lines.Last().Text);
    }

    [Fact]
    public async Task Turning_a_proposal_down_records_the_note_says_so_and_starts_nothing()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        var outcome = await world.Machine.AnswerAsync(world.NodeId, id, "decline", "  not now\nthanks  ");

        Assert.True(outcome.Done, outcome.Message);
        var decided = Assert.Single(world.State.Proposals).Decided!;
        Assert.Equal((false, null, "not now\nthanks"), (decided.Approved, decided.TaskId, decided.Note));
        Assert.Contains($"turned down proposal {id}", world.State.Lines.Last().Text);
        Assert.Contains("not now thanks", world.State.Lines.Last().Text);
        Assert.Single(world.StandIn.Launches);
    }

    [Fact]
    public async Task Turning_one_down_with_no_note_says_so_plainly()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        await world.Machine.AnswerAsync(world.NodeId, id, "decline", null);

        Assert.Contains($"turned down proposal {id}", world.State.Lines.Last().Text);
        Assert.DoesNotContain("saying", world.State.Lines.Last().Text);
    }

    [Fact]
    public async Task An_unknown_item_an_already_decided_proposal_and_an_unknown_option_are_refused_and_nothing_is_written()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;
        var before = world.Log.Count;

        var unknown = await world.Machine.AnswerAsync(world.NodeId, "P9", "approve", null);
        var wrongOption = await world.Machine.AnswerAsync(world.NodeId, id, "maybe", null);
        var noOption = await world.Machine.AnswerAsync(world.NodeId, id, null, "text");
        var message = await world.Machine.AnswerAsync(world.NodeId, "m1", "approve", null);

        Assert.Equal((false, "That is not a proposal that waits on you."), (unknown.Done, unknown.Message));
        Assert.Equal((false, "A proposal is approved or turned down."), (wrongOption.Done, wrongOption.Message));
        Assert.False(noOption.Done);
        Assert.False(message.Done);
        Assert.Equal(before, world.Log.Count);

        await world.Machine.AnswerAsync(world.NodeId, id, "decline", null);
        var after = world.Log.Count;
        var again = await world.Machine.AnswerAsync(world.NodeId, id, "approve", null);

        Assert.Equal((false, $"Proposal {id} was turned down already."), (again.Done, again.Message));
        Assert.Equal(after, world.Log.Count);
        Assert.Single(world.StandIn.Launches);
    }

    [Fact]
    public async Task A_withdrawn_proposal_cannot_be_approved_or_turned_down_and_starts_nothing()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;
        new ConversationHost(provider: null, TimeProvider.System).Record(world.Settings, new ProposalWithdrawn { Id = id });
        var before = world.Log.Count;

        var approved = await world.Machine.AnswerAsync(world.NodeId, id, "approve", null);
        var declined = await world.Machine.AnswerAsync(world.NodeId, id, "decline", null);

        Assert.Equal((false, $"Proposal {id} was withdrawn by the Desk."), (approved.Done, approved.Message));
        Assert.False(declined.Done);
        Assert.Equal(before, world.Log.Count);
        Assert.Null(Assert.Single(world.State.Proposals).Decided);
        Assert.Single(world.StandIn.Launches);
    }

    [Fact]
    public async Task An_answer_to_something_that_is_not_a_desk_is_refused()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        var outcome = await world.Machine.AnswerAsync($"{world.Key}/some-task", id, "approve", null);

        Assert.Equal((false, "That cannot be answered here."), (outcome.Done, outcome.Message));
        Assert.True(Assert.Single(world.State.Proposals).Open);
    }

    [Fact]
    public async Task A_proposal_naming_a_workflow_the_repository_has_lost_cannot_be_started_and_stays_open()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(world.Settings, new TaskProposed { Id = "P2", Name = "Ghost", Description = "d", Workflow = "no-such-workflow" });
        var before = world.Log.Count(e => e is not ProposalClaimed);

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "P2", "approve", null);

        Assert.Equal((false, "'no-such-workflow' is not a workflow of this repository."), (outcome.Done, outcome.Message));
        var ghost = world.State.Proposals.Single(p => p.Asked.Id == "P2");
        Assert.True(ghost.Open);
        Assert.False(ghost.Claimed);
        Assert.Equal(before, world.Log.Count(e => e is not ProposalClaimed));
        Assert.True(world.State.Proposals.Single(p => p.Asked.Id == id).Open);
    }

    [Fact]
    public async Task A_proposal_with_no_text_left_to_ask_is_refused_by_the_launcher_and_stays_open()
    {
        var (world, _) = await WithOpenProposal();
        using var _w = world;
        new ConversationHost(provider: null, TimeProvider.System).Record(world.Settings, new TaskProposed { Id = "P2", Name = "Blank", Description = "  ", Workflow = "direct" });

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "P2", "approve", null);

        Assert.Equal((false, "Say what the task is to do."), (outcome.Done, outcome.Message));
        Assert.True(world.State.Proposals.Single(p => p.Asked.Id == "P2").Open);
    }
}

// The approval here starts the stand-in; every command is run inside the test.
[Trait("Tier", "process")]
public class DeskWholeRunTests
{
    [Fact]
    public async Task Say_then_propose_then_approve_then_the_task_to_its_gate_then_a_report_only_once_it_completes()
    {
        using var world = new DeskWorld(SimulatedDesk.Proposes());

        var said = await world.RunAsync("desk", "say", world.Key, "please propose something");
        Assert.Equal(Program.Ok, said.ExitCode);
        Assert.Contains("proposed TST-PR-1", said.Output);

        world.StandIn.Says("driving whole\n");
        var approved = await world.Machine.AnswerAsync(world.NodeId, "TST-PR-1", "approve", null);
        Assert.True(approved.Done, approved.Message);
        var taskId = await world.DoAsAskedAsync(approved.TaskId!);
        Assert.Contains(world.Repo.Events(taskId), e => e is GateOpened);

        var atGate = await world.RunAsync("desk", "say", world.Key, "how is it going?");
        Assert.Equal(Program.Ok, atGate.ExitCode);
        Assert.Empty(world.State.Reported);
        Assert.DoesNotContain(world.State.Lines, l => l.Text.StartsWith("Task `", StringComparison.Ordinal));
        var gateTurn = world.Sessioned.Last();
        Assert.DoesNotContain("Task `", gateTurn);
        Assert.Contains("The user approved proposal TST-PR-1", gateTurn);

        var decide = await world.RunAsync("decide", taskId, "approve", "--wait");
        Assert.Equal(Program.Ok, decide.ExitCode);
        Assert.Empty(world.State.Reported);

        var done = await world.RunAsync("desk", "say", world.Key, "and now?");

        Assert.Equal(Program.Ok, done.ExitCode);
        Assert.Equal([(taskId, "approved, and merged into `main`")], world.State.Reported.Select(r => (r.TaskId, r.Standing)));
        var report = world.State.Lines.Single(l => l.Text.StartsWith("Task `", StringComparison.Ordinal));
        Assert.Equal(ConversationState.Salon, report.From);
        var address = Assert.IsType<TaskStarted>(world.Repo.Events(taskId)[0]).Address;
        Assert.StartsWith($"Task `{address}`: approved, and merged into `main`.", report.Text);
        var message = world.Sessioned.Last();
        Assert.Contains($"[Salon] Task `{address}`: approved, and merged into `main`.", System.Text.RegularExpressions.Regex.Replace(message, @"\s+", " "));
        Assert.Contains("[The user] and now?", System.Text.RegularExpressions.Regex.Replace(message, @"\s+", " "));
        Assert.StartsWith("[Salon]", message);

        var again = await world.RunAsync("desk", "say", world.Key, "anything else?");
        Assert.Equal(Program.Ok, again.ExitCode);
        Assert.Single(world.State.Reported);
        Assert.Single(world.State.Lines, l => l.Text.StartsWith("Task `", StringComparison.Ordinal));
        Assert.DoesNotContain("Task `", world.Sessioned.Last());
    }

    [Fact]
    public async Task A_task_the_human_started_themselves_is_never_reported_to_the_desk()
    {
        using var world = new DeskWorld();
        var (_, output) = await world.RunAsync("task", "direct", "--provider", "fake", "--script", world.Script, "--task-id", "mine", "--wait");
        var decided = await world.RunAsync("decide", "mine", "approve", "--wait");
        Assert.True(decided.ExitCode == Program.Ok, output + decided.Output);

        var said = await world.RunAsync("desk", "say", world.Key, "hello");

        Assert.Equal(Program.Ok, said.ExitCode);
        Assert.Empty(world.State.Reported);
        Assert.Equal(2, world.State.Lines.Count);
    }
}

public class DeskFeedTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "feed-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly List<SimulatedTestRepo> _repos = [];
    private readonly ChangingList _list = new();

    public void Dispose()
    {
        foreach (var repo in _repos)
        {
            repo.Dispose();
        }

        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private (FolderTaskFeed Tasks, DeskFeed Desks, string Key) Feed(string key = "one", ArchivedTasks? archive = null)
    {
        var repo = new SimulatedTestRepo();
        _repos.Add(repo);
        _list.Add(repo, key);
        var tasks = repo.Source.FeedOf(_list, archive);
        // The repository must have been opened before a test reads: until then its look is one more change.
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        return (tasks, new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(repo.Source)), key);
    }

    private ConversationSettings Settings(string key) => new(DeskRoom.Folder(_data, key), _repos[0].Root, "m", "s");

    [Fact]
    public void A_message_is_drawn_by_who_worded_it_and_an_older_line_by_who_it_is_from()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Say(Settings(key), ConversationState.Human, "typed");
        host.Say(Settings(key), ConversationState.Salon, "salon's news");
        host.Say(Settings(key), ConversationState.Human, "The user approved proposal P1.", wordedBy: ConversationState.Salon);
        host.Say(Settings(key), ConversationState.Salon, "Request 1", wordedBy: "Exports");
        desks.Refresh();

        var drawn = desks.Conversation(WorldView.DeskNodeId(key))!.Items.Select(i => i.Message!).ToDictionary(m => m.Text, m => (m.From, m.Voice, m.Mine));

        Assert.Equal(("you", MessageVoice.Chat, true), drawn["typed"]);
        Assert.Equal(("salon", MessageVoice.Salon, false), drawn["salon's news"]);
        Assert.Equal(("salon", MessageVoice.Salon, false), drawn["The user approved proposal P1."]);
        Assert.Equal(("Exports", MessageVoice.OtherAgent, false), drawn["Request 1"]);
    }

    private void Agent(string key, string text)
    {
        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        store.Append(new Said { From = ConversationState.Agent, Text = text, Seq = ConversationHost.Read(Path.Combine(_data, "desks", key)).LastSeq + 1, At = DateTimeOffset.UnixEpoch });
    }

    private static WorldNode DeskNode(DeskFeed feed, string key) => feed.World.Find(WorldView.DeskNodeId(key))!;

    [Fact]
    public void A_Desk_offers_the_hand_over_once_it_has_a_session_and_not_while_it_answers_or_one_is_asked()
    {
        var (tasks, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        Directory.CreateDirectory(DeskRoom.Folder(_data, key));
        string? Refused()
        {
            tasks.Refresh();
            desks.Refresh();
            return desks.Conversation(WorldView.DeskNodeId(key))!.HandoverRefused;
        }

        Assert.Contains("no session", Refused());

        SimulatedDesk.LeftASession(DeskRoom.Folder(_data, key));
        Assert.Null(Refused());

        host.Record(Settings(key), new HandoverAsked { Keep = "" });
        Assert.NotNull(Refused());
    }

    [Fact]
    public void With_a_data_folder_each_present_repositorys_desk_may_be_talked_to_and_is_waiting_when_nothing_is_said()
    {
        var (_, desks, key) = Feed();

        var node = DeskNode(desks, key);

        Assert.True(node.MayBeTalkedTo);
        Assert.Equal(NodeState.Waiting, node.State);
        Assert.False(node.WaitsOnHuman);
        Assert.Null(desks.Desk(node.Id));
        var conversation = desks.Conversation(node.Id)!;
        Assert.Empty(conversation.Items);
        Assert.False(conversation.Answering);
        Assert.Null(conversation.Problem);
    }

    [Fact]
    public void A_desk_runs_while_a_turn_is_open_and_says_it_has_not_answered_while_something_waits()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();
        Assert.Null(desks.Desk(WorldView.DeskNodeId(key)));
        Assert.Equal((false, null), (desks.Conversation(WorldView.DeskNodeId(key))!.Answering, desks.Conversation(WorldView.DeskNodeId(key))!.Problem));

        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 1, Seq = 2, At = DateTimeOffset.UnixEpoch });
        desks.Refresh();

        Assert.Equal(NodeState.Running, DeskNode(desks, key).State);
        Assert.Null(desks.Desk(WorldView.DeskNodeId(key)));
        Assert.True(desks.Conversation(WorldView.DeskNodeId(key))!.Answering);

        store.Append(new TurnFinished { Turn = 1, Succeeded = true, Seq = 3, At = DateTimeOffset.UnixEpoch });
        desks.Refresh();

        Assert.Equal(NodeState.Waiting, DeskNode(desks, key).State);
        Assert.False(desks.Conversation(WorldView.DeskNodeId(key))!.Answering);
    }

    [Fact]
    public void A_desks_conversation_carries_its_last_turns_context_and_when_the_turn_under_way_began()
    {
        var (_, desks, key) = Feed();
        var id = WorldView.DeskNodeId(key);
        new ConversationHost(provider: null, TimeProvider.System).Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();
        var none = desks.Conversation(id)!;
        Assert.Equal((null, null), (none.ContextTokens, none.TurnSince));

        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        var began = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 1, Seq = 2, At = began });
        desks.Refresh();
        var open = desks.Conversation(id)!;
        Assert.Equal((null, (DateTimeOffset?)began), (open.ContextTokens, open.TurnSince));

        store.Append(new TurnUsage { Turn = 1, InputTokens = 90, SessionTokens = 40, Seq = 3, At = began });
        store.Append(new TurnFinished { Turn = 1, Succeeded = true, Seq = 4, At = began });
        desks.Refresh();
        var done = desks.Conversation(id)!;
        Assert.Equal(((long?)40, null), (done.ContextTokens, done.TurnSince));
    }

    [Fact]
    public void A_desk_awaits_the_human_and_waits_on_them_while_a_proposal_is_open_and_not_after_it_is_decided()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(Settings(key), new TaskProposed { Id = "P1", Name = "n", Description = "d", Workflow = "direct" });
        desks.Refresh();

        var open = DeskNode(desks, key);
        Assert.Equal((NodeState.AwaitingHuman, true), (open.State, open.WaitsOnHuman));

        host.Record(Settings(key), new ProposalDecided { Id = "P1", Approved = false, Note = "no" });
        desks.Refresh();

        var decided = DeskNode(desks, key);
        Assert.Equal((NodeState.Waiting, false), (decided.State, decided.WaitsOnHuman));
    }

    private void Turn(string key, bool succeeded, string problem = "")
    {
        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        var state = ConversationHost.Read(Path.Combine(_data, "desks", key));
        var turn = state.Turns + 1;
        store.Append(new TurnStarted { Turn = turn, SessionId = "s", Fresh = state.Turns == 0, UpTo = state.LastSeq, Seq = state.LastSeq + 1, At = DateTimeOffset.UnixEpoch });
        if (succeeded)
        {
            store.Append(new Said { From = ConversationState.Agent, Text = "ok", Seq = state.LastSeq + 2, At = DateTimeOffset.UnixEpoch });
        }

        store.Append(new TurnFinished { Turn = turn, Succeeded = succeeded, Problem = problem, Seq = state.LastSeq + 3, At = DateTimeOffset.UnixEpoch });
    }

    [Fact]
    public void A_conversation_carries_the_last_turns_problem_until_a_turn_succeeds_and_the_node_carries_none()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var id = WorldView.DeskNodeId(key);
        host.Say(Settings(key), ConversationState.Human, "hello");
        Turn(key, succeeded: false, "the provider fell over");
        desks.Refresh();

        Assert.Null(desks.Desk(id));
        var failed = desks.Conversation(id)!;
        Assert.Equal("the provider fell over", failed.Problem);
        Assert.False(failed.Answering);
        Assert.Null(DeskNode(desks, key).Problem);
        Assert.Equal(NodeState.Waiting, DeskNode(desks, key).State);

        Turn(key, succeeded: true);
        desks.Refresh();

        Assert.Null(desks.Conversation(id)!.Problem);
        Assert.Null(DeskNode(desks, key).Problem);
    }

    [Fact]
    public void A_conversation_taking_a_turn_after_a_failed_one_is_answering_and_carries_no_problem()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Say(Settings(key), ConversationState.Human, "hello");
        Turn(key, succeeded: false, "boom");
        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        var last = ConversationHost.Read(Path.Combine(_data, "desks", key));
        store.Append(new TurnStarted { Turn = 2, SessionId = "s", Fresh = false, UpTo = 1, Seq = last.LastSeq + 1, At = DateTimeOffset.UnixEpoch });
        desks.Refresh();

        var open = desks.Conversation(WorldView.DeskNodeId(key))!;
        Assert.Equal((true, null), (open.Answering, open.Problem));
        Assert.Null(DeskNode(desks, key).Problem);
        Assert.Equal(NodeState.Running, DeskNode(desks, key).State);
    }

    private sealed class Ago(TimeSpan by) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => base.GetUtcNow() - by;
    }

    [Fact]
    public void A_line_the_person_has_just_said_is_not_unanswered_until_the_grace_has_passed()
    {
        var (_, desks, key) = Feed();
        var id = WorldView.DeskNodeId(key);
        new ConversationHost(provider: null, TimeProvider.System).Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();
        Assert.False(desks.Conversation(id)!.Unanswered);

        new ConversationHost(provider: null, time:new Ago(DeskFeed.Grace - TimeSpan.FromSeconds(5))).Say(Settings(key), ConversationState.Human, "again");
        desks.Refresh();
        Assert.False(desks.Conversation(id)!.Unanswered);
    }

    [Fact]
    public void The_newest_line_the_person_said_decides_not_the_oldest()
    {
        var (_, desks, key) = Feed();
        var id = WorldView.DeskNodeId(key);
        new ConversationHost(provider: null, time:new Ago(DeskFeed.Grace + TimeSpan.FromSeconds(30))).Say(Settings(key), ConversationState.Human, "hello");
        new ConversationHost(provider: null, TimeProvider.System).Say(Settings(key), ConversationState.Human, "again");
        desks.Refresh();

        Assert.False(desks.Conversation(id)!.Unanswered);
    }

    // In the process tier because the grace runs out on the real clock while it waits.
    [Trait("Tier", "process")]
    [Fact]
    public void Refresh_reports_the_going_stale_once_and_the_answer_that_ends_it()
    {
        var (_, desks, key) = Feed();
        var id = WorldView.DeskNodeId(key);
        new ConversationHost(provider: null, time:new Ago(DeskFeed.Grace - TimeSpan.FromSeconds(1))).Say(Settings(key), ConversationState.Human, "hello");

        Assert.True(desks.Refresh());
        Assert.False(desks.Conversation(id)!.Unanswered);
        Assert.False(desks.Refresh());

        Thread.Sleep(1500);
        Assert.True(desks.Conversation(id)!.Unanswered);
        Assert.True(desks.Refresh());
        Assert.False(desks.Refresh());

        Turn(key, succeeded: true);
        Assert.True(desks.Refresh());
        Assert.False(desks.Conversation(id)!.Unanswered);
        Assert.False(desks.Refresh());
    }

    [Fact]
    public void A_conversation_is_unanswered_only_when_the_person_has_said_something_and_no_turn_is_open_and_the_last_did_not_fail()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, time:new Ago(DeskFeed.Grace + TimeSpan.FromSeconds(30)));
        var id = WorldView.DeskNodeId(key);
        desks.Refresh();
        Assert.False(desks.Conversation(id)!.Unanswered);

        host.Say(Settings(key), ConversationState.Salon, "salon alone says something");
        desks.Refresh();
        Assert.False(desks.Conversation(id)!.Unanswered);

        host.Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();
        var waiting = desks.Conversation(id)!;
        Assert.Equal((true, false, null), (waiting.Unanswered, waiting.Answering, waiting.Problem));

        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        var last = ConversationHost.Read(Path.Combine(_data, "desks", key)).LastSeq;
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = last, Seq = last + 1, At = DateTimeOffset.UnixEpoch });
        desks.Refresh();
        var open = desks.Conversation(id)!;
        Assert.Equal((false, true), (open.Unanswered, open.Answering));

        store.Append(new TurnFinished { Turn = 1, Succeeded = true, Seq = last + 2, At = DateTimeOffset.UnixEpoch });
        desks.Refresh();
        Assert.False(desks.Conversation(id)!.Unanswered);
    }

    [Fact]
    public void A_conversation_whose_last_turn_failed_is_not_unanswered_and_is_again_once_a_turn_has_gone_well_and_the_person_speaks()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, time:new Ago(DeskFeed.Grace + TimeSpan.FromSeconds(30)));
        var id = WorldView.DeskNodeId(key);
        host.Say(Settings(key), ConversationState.Human, "hello");
        Turn(key, succeeded: false, "boom");
        desks.Refresh();

        var failed = desks.Conversation(id)!;
        Assert.Equal((false, "boom"), (failed.Unanswered, failed.Problem));

        host.Say(Settings(key), ConversationState.Human, "again");
        desks.Refresh();
        Assert.Equal((false, "boom"), (desks.Conversation(id)!.Unanswered, desks.Conversation(id)!.Problem));

        Turn(key, succeeded: true);
        desks.Refresh();
        Assert.False(desks.Conversation(id)!.Unanswered);

        host.Say(Settings(key), ConversationState.Human, "and once more");
        desks.Refresh();
        Assert.True(desks.Conversation(id)!.Unanswered);
    }

    [Fact]
    public void A_missing_repositorys_desk_is_untouched_failed_and_not_talkable_and_has_no_conversation()
    {
        var (tasks, desks, key) = Feed();
        _list.Items.Add(new ListedRepository("gone", Path.Combine(Path.GetTempPath(), "salon-tests", "no-such-" + Guid.NewGuid().ToString("N"))));
        // One refresh waits only SeekPatience for the look, which a loaded machine can outlast.
        var waited = System.Diagnostics.Stopwatch.StartNew();
        do
        {
            tasks.Refresh();
        }
        while (!tasks.Repositories.Single(r => r.Key == "gone").Missing && waited.Elapsed < TimeSpan.FromSeconds(60));
        desks.Refresh();

        var gone = DeskNode(desks, "gone");

        Assert.Equal(NodeState.Failed, gone.State);
        Assert.False(gone.MayBeTalkedTo);
        Assert.False(gone.WaitsOnHuman);
        Assert.Null(desks.Conversation(gone.Id));
        Assert.Null(desks.Desk(gone.Id));
        Assert.True(DeskNode(desks, key).MayBeTalkedTo);
    }

    [Fact]
    public void A_conversation_gives_lines_and_proposals_in_log_order_with_their_ids_and_who_said_them()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var s = Settings(key);
        host.Say(s, ConversationState.Human, "hello");
        host.Record(s, new TaskProposed { Id = "P1", Name = "Fix it", Description = "original", Workflow = "direct", Budget = 100, Where = "main", Why = "short", Mends = new MendedFailure("TST-PL-1a", 3) });
        host.Say(s, ConversationState.Salon, "a note from salon");
        Agent(key, "an answer");
        desks.Refresh();

        var items = desks.Conversation(WorldView.DeskNodeId(key))!.Items;

        Assert.Equal(["m1", "P1", "m3", "m4"], items.Select(i => i.Id));
        Assert.Equal([("you", "hello", true), ("salon", "a note from salon", false), ("Desk", "an answer", false)], items.Where(i => i.Message is not null).Select(i => (i.Message!.From, i.Message.Text, i.Message.Mine)));
        var widget = Assert.IsType<ProposalWidget>(items[1].Widget);
        Assert.Equal(("Desk", "Fix it", "original", "direct", 100L, "main", "short", ProposalState.Open, null, ""), (widget.From, widget.Name, widget.Description, widget.Workflow, widget.Budget, widget.Where, widget.Why, widget.State, widget.TaskId, widget.Note));
        Assert.Equal(["P1"], desks.Conversation(WorldView.DeskNodeId(key))!.OpenWidgets.Select(i => i.Id));
        Assert.Null(widget.Assembled);
        Assert.Equal("TST-PL-1a", widget.Mends);
    }

    [Fact]
    public async Task An_escalation_the_Desk_passed_to_the_person_is_open_in_the_Desks_chat_and_ended_once_the_plans_budget_is_raised()
    {
        var (tasks, desks, key) = Feed();
        var repo = _repos[0];
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1, ["src/**"], TimeProvider.System);
        var log = new PlanLog(repo.Root, plan);
        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "of-plan", Address = "TST-PL-1-1", Steps = ["a"] });
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Writes("src/ok.txt", "nope", tokens: 10)))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "of-plan" });
        tasks.Refresh();
        var budget = Assert.Single(Assert.Single(tasks.Plans).Plan.Escalations, e => e.About == Escalations.Budget);
        desks.Refresh();
        Assert.DoesNotContain(desks.Conversation(WorldView.DeskNodeId(key))!.Items, i => i.Widget is EscalationWidget);

        log.Append(TimeProvider.System, _ => new EscalationPassed { Key = budget.Key, About = budget.About, Text = budget.Text, From = Escalations.Owner, Line = "Not mine." });
        log.Append(TimeProvider.System, _ => new EscalationPassed { Key = budget.Key, About = budget.About, Text = budget.Text, From = Escalations.Desk, Line = "Nor mine." });
        tasks.Refresh();
        desks.Refresh();

        var conversation = desks.Conversation(WorldView.DeskNodeId(key))!;
        var item = Assert.Single(conversation.Items, i => i.Widget is EscalationWidget);
        var widget = (EscalationWidget)item.Widget!;
        Assert.True(widget.Open);
        Assert.Equal(("Desk", plan), (widget.From, widget.Plan));
        Assert.Contains("Nor mine.", widget.Passing);
        Assert.Contains(item, conversation.OpenWidgets);
        Assert.DoesNotContain(desks.Conversation(WorldView.PlanNodeId(key, plan))?.Items ?? [], i => i.Widget is EscalationWidget);

        log.Append(TimeProvider.System, _ => new PlanBudgetRaised { Tokens = 1_000_000 });
        tasks.Refresh();
        desks.Refresh();

        conversation = desks.Conversation(WorldView.DeskNodeId(key))!;
        var ended = Assert.IsType<EscalationWidget>(Assert.Single(conversation.Items, i => i.Widget is EscalationWidget).Widget);
        Assert.Equal(EscalationState.Ended, ended.State);
        Assert.DoesNotContain(conversation.OpenWidgets, i => i.Widget is EscalationWidget);
    }

    private async Task<(FolderTaskFeed Tasks, DeskFeed Desks, string Key, PlanLog Log, PlanEscalationView Budget)> PlanEscalationToDesk()
    {
        var (tasks, desks, key) = Feed();
        var repo = _repos[0];
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1, ["src/**"], TimeProvider.System);
        var log = new PlanLog(repo.Root, plan);
        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "of-plan", Address = "TST-PL-1-1", Steps = ["a"] });
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Writes("src/ok.txt", "nope", tokens: 10)))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "of-plan" });
        tasks.Refresh();
        var budget = Assert.Single(Assert.Single(tasks.Plans).Plan.Escalations, e => e.About == Escalations.Budget);
        log.Append(TimeProvider.System, _ => new EscalationPassed { Key = budget.Key, About = budget.About, Text = budget.Text, From = Escalations.Owner, Line = "Not mine." });
        log.Append(TimeProvider.System, _ => new EscalationPassed { Key = budget.Key, About = budget.About, Text = budget.Text, From = Escalations.Desk, Line = "Nor mine." });
        tasks.Refresh();
        return (tasks, desks, key, log, budget);
    }

    private static readonly DateTimeOffset PassedAt = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    /// <summary>The Desk's turn that says something and passes the escalation up, as its room records it.</summary>
    private void DeskPassesUp(string key, PlanEscalationView escalation)
    {
        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 0, Seq = 1, At = PassedAt.AddMinutes(-1) });
        store.Append(new Said { From = ConversationState.Agent, Text = "That one is yours.", Seq = 2, At = PassedAt.AddSeconds(-5) });
        store.Append(new PassedUp { Key = Escalations.DeskKey(new Address("TST", "PL", 1), escalation.Key), Line = "Nor mine.", Seq = 3, At = PassedAt });
    }

    [Fact]
    public async Task An_escalation_stands_at_the_time_and_beside_the_message_of_the_Desks_turn_that_passed_it_up_whichever_server_draws_it()
    {
        var (tasks, desks, key, _, budget) = await PlanEscalationToDesk();
        DeskPassesUp(key, budget);
        desks.Refresh();

        var first = Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items, i => i.Widget is EscalationWidget);

        var later = new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance, new Ago(TimeSpan.FromDays(-3)), TestEngine.Of<CommitHistoryReader>(_repos[0].Source));
        later.Refresh();
        var again = Assert.Single(later.Conversation(WorldView.DeskNodeId(key))!.Items, i => i.Widget is EscalationWidget);

        Assert.Equal(PassedAt, first.Widget!.At);
        Assert.Equal(PassedAt, again.Widget!.At);
        Assert.Equal(("m2", null), (again.Row, again.Belongs));
    }

    [Fact]
    public async Task An_escalation_the_Desk_has_no_pass_up_for_has_no_row_and_says_what_it_belongs_to()
    {
        var (_, desks, key, _, _) = await PlanEscalationToDesk();
        desks.Refresh();

        var item = Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items, i => i.Widget is EscalationWidget);

        Assert.Null(item.Row);
        Assert.StartsWith("Escalation of ", item.Belongs);
    }

    [Fact]
    public async Task An_ended_escalation_keeps_the_row_of_the_turn_that_passed_it_up()
    {
        var (tasks, desks, key, log, budget) = await PlanEscalationToDesk();
        DeskPassesUp(key, budget);
        desks.Refresh();
        Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items, i => i.Widget is EscalationWidget);
        log.Append(TimeProvider.System, _ => new PlanBudgetRaised { Tokens = 1_000_000 });
        tasks.Refresh();
        desks.Refresh();

        var item = Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items, i => i.Widget is EscalationWidget);

        Assert.Equal(EscalationState.Ended, ((EscalationWidget)item.Widget!).State);
        Assert.Equal(("m2", PassedAt), (item.Row, item.Widget.At));
    }

    private sealed class NoEnding : IPlanTaskEnding
    {
        public Task<bool> EndTaskAsync(string repository, string taskId, string reason) => Task.FromResult(false);
    }

    [Fact]
    public async Task A_landing_approved_and_a_step_completed_from_the_column_each_end_their_offer_also_after_a_restart()
    {
        var (tasks, desks, key) = Feed();
        var repo = _repos[0];
        var plan = new Address("TST", "PL", 1);
        const string document = "docs/salon/plans/TST-PL-1-first.md";
        repo.ConfigureUserName("test");
        repo.Write(document, "# First\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b; human} Look.\n- [ ] [[d]] {after c; human} More.\n");
        repo.CommitPath(document, "A plan");
        TestPlanCalls.ApprovedBeforeFollowUps(repo, plan, 100_000);
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var scheduler = TestEngine.Of<PlanSchedulerFactory>(repo.Source)
            .For(repo.Root, resources: null, dataFolder: null, root => TestEngine.Counting(root, repo.Source));
        Assert.Empty(scheduler.Next(new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero)).Select(s => s.Step));
        Assert.Null(await scheduler.CheckAsync(plan));
        var column = new PlanMoves(new FixedRepositories(new ListedRepository("repo", repo.Root)), new NoEnding(), repo.Source, TestEngine.Of<PlanBranchesFactory>(repo.Source),
            TestEngine.Of<SpendingLimitFactory>(repo.Source), TestEngine.Of<PlanApprovals>(repo.Source), TestEngine.Of<PlanMarksDone>(repo.Source), TestEngine.Of<FollowUpMarks>(repo.Source),
            TestEngine.Of<PlanLandings>(repo.Source), TestEngine.Of<PlanChanges>(repo.Source), TestEngine.Of<PlanBudgets>(repo.Source),
            TestEngine.Of<PlanDeclines>(repo.Source), dataFolder: null, resources: null, changed: null);

        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        var seq = 0;
        void Offers(PassedOffer offer)
        {
            store.Append(new TurnStarted { Turn = ++seq, SessionId = "s", Fresh = true, UpTo = 0, Seq = seq, At = PassedAt });
            store.Append(new Said { From = ConversationState.Agent, Text = "That one is yours.", Seq = ++seq, At = PassedAt });
            store.Append(new PassedUp { Key = offer.Key, Line = "Ready.", Suggestion = new SuggestedAct(offer.Commit is null ? "complete step" : "approve", null, ""), Seq = ++seq, At = PassedAt });
        }

        // The item of the offer as this server draws it, and as one started later over the same folder does.
        (string? Now, string? Restarted) Became(PassedOffer offer)
        {
            tasks.Refresh();
            desks.Refresh();
            var later = new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(repo.Source));
            later.Refresh();
            string? Drawn(DeskFeed feed) => ((OfferWidget)Assert.Single(feed.Conversation(WorldView.DeskNodeId(key))!.Items, i => i.Id == offer.Key).Widget!).Became;
            return (Drawn(desks), Drawn(later));
        }

        tasks.Refresh();
        var landing = new PassedOffer(plan, "b", Assert.Single(tasks.Plans).Plan.Landing!.Commit);
        Offers(landing);
        Assert.Equal((null, null), Became(landing));
        Assert.True((await column.ApproveLandingAsync("repo", plan)).Done);
        Assert.Equal(("Landed", "Landed"), Became(landing));

        var step = new PassedOffer(plan, "c", null);
        Offers(step);
        Assert.Equal((null, null), Became(step));
        Assert.True((await column.MarkStepDoneAsync("repo", plan, "c", "")).Done);
        Assert.Equal(("Step completed", "Step completed"), Became(step));
    }

    [Fact]
    public void A_proposal_carries_its_PR_address_and_one_with_an_older_id_carries_none()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var s = Settings(key);
        host.Record(s, new TaskProposed { Id = "SAL-PR-3", Name = "a", Description = "d", Workflow = "direct" });
        host.Record(s, new TaskProposed { Id = "P1", Name = "b", Description = "d", Workflow = "direct" });
        host.Record(s, new TaskProposed { Id = "SAL-TK-4", Name = "c", Description = "d", Workflow = "direct" });
        desks.Refresh();

        var widgets = desks.Conversation(WorldView.DeskNodeId(key))!.Items.Select(i => (ProposalWidget)i.Widget!).ToList();

        Assert.Equal(["SAL-PR-3", null, null], widgets.Select(w => w.Address));
    }

    [Fact]
    public void A_proposal_with_a_workflow_assembled_for_it_shows_that_workflow()
    {
        var (_, desks, key) = Feed();
        var assembled = Templates.Load("reviewed") with { Id = Assembly.Id };
        new ConversationHost(provider: null, TimeProvider.System).Record(Settings(key), new TaskProposed { Id = "P1", Name = "Fix it", Description = "d", Workflow = Assembly.Id, Assembled = assembled });
        desks.Refresh();

        var widget = Assert.IsType<ProposalWidget>(Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items).Widget);

        Assert.Equal(SalonJson.Serialize(assembled), SalonJson.Serialize(widget.Assembled!));
    }

    [Fact]
    public void A_decided_proposal_shows_approved_with_its_task_and_the_changed_description_or_declined_with_its_note()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var s = Settings(key);
        host.Record(s, new TaskProposed { Id = "P1", Name = "a", Description = "original", Workflow = "direct" });
        host.Record(s, new TaskProposed { Id = "P2", Name = "b", Description = "kept", Workflow = "direct" });
        host.Record(s, new TaskProposed { Id = "P3", Name = "c", Description = "third", Workflow = "direct" });
        host.Record(s, new ProposalDecided { Id = "P1", Approved = true, TaskId = "t-1", Description = "changed" });
        host.Record(s, new ProposalDecided { Id = "P2", Approved = true, TaskId = "t-2" });
        host.Record(s, new ProposalDecided { Id = "P3", Approved = false, Note = "no thanks" });
        desks.Refresh();

        var widgets = desks.Conversation(WorldView.DeskNodeId(key))!.Items.Select(i => (ProposalWidget)i.Widget!).ToList();

        Assert.Equal((ProposalState.Approved, "t-1", "changed"), (widgets[0].State, widgets[0].TaskId, widgets[0].Description));
        Assert.Equal((ProposalState.Approved, "t-2", "kept"), (widgets[1].State, widgets[1].TaskId, widgets[1].Description));
        Assert.Equal((ProposalState.Declined, null, "third", "no thanks"), (widgets[2].State, widgets[2].TaskId, widgets[2].Description, widgets[2].Note));
        Assert.All(widgets, w => Assert.False(w.Open));
    }

    [Fact]
    public void A_waiting_proposal_shows_what_it_awaits_a_held_one_shows_why_and_only_the_held_one_is_open()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var s = Settings(key);
        foreach (var id in new[] { "P1", "P2", "P3", "P4" })
        {
            host.Record(s, new TaskProposed { Id = id, Name = id, Description = "d", Workflow = "direct", After = ["SAL-TK-5", "SAL-PR-24"] });
            host.Record(s, new ProposalDecided { Id = id, Approved = true, Waiting = true });
        }

        host.Record(s, new ProposalHeld { Id = "P2", Awaited = "SAL-TK-5", Why = "SAL-TK-5 was declined" });
        host.Record(s, new WaitingProposalStarted { Id = "P3", TaskId = "t-3" });
        host.Record(s, new ProposalDropped { Id = "P4" });
        desks.Refresh();

        var widgets = desks.Conversation(WorldView.DeskNodeId(key))!.Items.Select(i => (ProposalWidget)i.Widget!).ToList();

        Assert.Equal((ProposalState.Waiting, PendingState.Answered), (widgets[0].State, widgets[0].Pending));
        Assert.Equal(["SAL-TK-5", "SAL-PR-24"], widgets[0].Waits);
        Assert.Equal((ProposalState.Held, "SAL-TK-5 was declined", PendingState.Open), (widgets[1].State, widgets[1].HeldWhy, widgets[1].Pending));
        Assert.Equal((ProposalState.Approved, "t-3"), (widgets[2].State, widgets[2].TaskId));
        Assert.Equal((ProposalState.Dropped, PendingState.Ended), (widgets[3].State, widgets[3].Pending));
    }

    [Fact]
    public void A_PR_address_opens_its_item_and_an_untaken_options_draft_opens_its_fork()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var s = Settings(key);
        host.Record(s, new TaskProposed { Id = "TST-PR-1", Name = "Fix", Description = "d", Workflow = "direct" });
        var draft = new OptionDraft(DraftActs.Message, "the owner of TST-PL-1", "Split it.") { Id = "TST-PR-3" };
        host.Record(s, new ForkPut { Id = "TST-PR-2", Fork = "Which way?", Options = [new ForkOption("a", "Split it", "Two tasks", "Low") { Draft = draft }, new ForkOption("b", "Keep it whole", "One task", "Medium")] });
        desks.Refresh();
        var desk = WorldView.DeskNodeId(key);

        Assert.Equal((desk, "TST-PR-1"), desks.Opens(key, "TST-PR-1"));
        Assert.Equal((desk, "TST-PR-2"), desks.Opens(key, "TST-PR-3"));
        Assert.Null(desks.Opens(key, "TST-PR-4"));
    }

    [Fact]
    public void A_proposal_says_where_its_task_the_plan_it_writes_and_what_it_awaits_are_opened()
    {
        var archive = new ArchivedTasks(_data);
        var (tasks, desks, key) = Feed(archive: archive);
        void Start(string id, string workflow, string address, string? writes)
        {
            var folder = Path.Combine(_repos[0].TasksDirectory, id);
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(new Workflow { Id = workflow, Steps = [new Step { Id = "implement", Kind = StepKind.Author }] }));
            new EventStore(Path.Combine(folder, "events.jsonl")).Append(
                new TaskStarted { TaskId = id, WorkflowId = workflow, BaseCommit = "c", TaskBranch = $"salon/{id}", Address = address, WritesPlan = writes, Seq = 1 });
        }

        Start("planning", "plan", "TST-TK-1", "TST-PL-2");
        Start("put-away", "direct", "TST-TK-2", null);
        archive.Set(_list.Items.Single().Path, "put-away", true);
        Until.True(() => { tasks.Refresh(); return tasks.Tasks.Count == 1 && tasks.Archived.Count == 1; }, "the tasks to be found");

        var host = new ConversationHost(provider: null, TimeProvider.System);
        var s = Settings(key);
        TaskProposed Proposed(int number, params string[] after) => new() { Id = $"TST-PR-{number}", Name = "n", Description = "d", Workflow = "direct", After = after };
        host.Record(s, Proposed(1));
        host.Record(s, new ProposalDecided { Id = "TST-PR-1", Approved = true, TaskId = "planning" });
        host.Record(s, Proposed(2));
        host.Record(s, new ProposalDecided { Id = "TST-PR-2", Approved = true, TaskId = "put-away" });
        host.Record(s, Proposed(3));
        host.Record(s, Proposed(4, "TST-TK-2", "TST-PR-1", "TST-PR-3", "TST-TK-99"));
        host.Record(s, new ProposalDecided { Id = "TST-PR-4", Approved = true, Waiting = true });
        desks.Refresh();
        var widgets = desks.Conversation(WorldView.DeskNodeId(key))!.Items.Select(i => (ProposalWidget)i.Widget!).ToList();

        Assert.Equal((key, "TST-TK-1", "TST-PL-2"), (widgets[0].Repository, widgets[0].TaskAddress, widgets[0].Plan));
        Assert.Equal(("TST-TK-2", null), (widgets[1].TaskAddress, widgets[1].Plan));
        // A proposal not started opens where it was proposed; an address salon has no record of opens nothing.
        Assert.Equal(
            [
                new AwaitedOpens("TST-TK-2", "put-away"),
                new AwaitedOpens("TST-PR-1", "planning"),
                new AwaitedOpens("TST-PR-3", Agent: WorldView.DeskNodeId(key), Item: "TST-PR-3"),
            ],
            widgets[3].Opens);
    }

    [Fact]
    public void A_fork_is_drawn_as_an_open_choice_until_it_is_answered_and_then_shows_the_answer()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        var s = Settings(key);
        host.Record(s, new ForkPut { Id = "TST-PR-1", Fork = "Which way?", Options = [new ForkOption("a", "Split it", "Two tasks", "Low"), new ForkOption("b", "Keep it whole", "One task", "Medium")] });
        desks.Refresh();

        var open = Assert.IsType<ChooseWidget>(Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items).Widget);

        Assert.True(open.Open);
        Assert.Equal(["a", "b"], open.Options.Select(o => o.Id));

        host.Record(s, new ForkAnswered { Id = "TST-PR-1", Option = "b", Words = "It is smaller", By = ConversationState.Human });
        desks.Refresh();

        var answered = Assert.IsType<ChooseWidget>(Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items).Widget);
        Assert.False(answered.Open);
        Assert.Equal((ChooseState.Chosen, "b", "you"), (answered.State, answered.Taken, answered.TakenBy));
        Assert.Equal("It is smaller", Assert.Single(answered.Replies).Text);
    }

    [Fact]
    public void Changed_is_raised_when_a_conversation_grows_and_not_when_nothing_did()
    {
        var (_, desks, key) = Feed();
        var told = 0;
        desks.Changed += () => told++;

        Assert.False(desks.Refresh());
        Assert.Equal(0, told);

        new ConversationHost(provider: null, TimeProvider.System).Say(Settings(key), ConversationState.Human, "hello");

        Assert.True(desks.Refresh());
        Assert.Equal(1, told);
        Assert.False(desks.Refresh());
        Assert.Equal(1, told);
    }

    [Fact]
    public void The_world_is_the_same_snapshot_until_something_changes()
    {
        var (_, desks, key) = Feed();

        var first = desks.World;
        Assert.Same(first, desks.World);

        new ConversationHost(provider: null, TimeProvider.System).Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();

        Assert.NotSame(first, desks.World);
    }

    [Fact]
    public void A_conversation_log_that_is_half_written_or_held_does_not_make_the_feed_throw()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();
        var path = Path.Combine(_data, "desks", key, ConversationHost.LogFile);

        File.AppendAllText(path, "{\"type\":\"said\",\"seq\":2,\"at\":");
        Assert.False(desks.Refresh());
        Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items);

        using (var hold = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            desks.Refresh();
            Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items);
        }

        File.WriteAllText(path, "garbage\nmore garbage\n");
        desks.Refresh();
        Assert.True(DeskNode(desks, key).MayBeTalkedTo);
    }

    [Fact]
    public void Without_a_desks_folder_the_origins_of_a_quotation_are_still_read()
    {
        var (tasks, _, key) = Feed();

        var read = HostApp.TasksOnly(tasks).Origins(new QuoteReference(key, "checkout", new Address("TST", "PL", 1), "a", "abc", 1, 0));

        Assert.NotNull(read);
    }

    [Fact]
    public void Without_a_desks_folder_the_world_is_as_before_and_no_desk_may_be_talked_to()
    {
        var (tasks, _, key) = Feed();
        var plain = new TaskWorldFeed(tasks);

        Assert.False(plain.World.Find(WorldView.DeskNodeId(key))!.MayBeTalkedTo);
        Assert.Null(plain.Conversation(WorldView.DeskNodeId(key)));
    }
}

[Trait("Tier", "process")]
public sealed class DeskHostBuildTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "built-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly SimulatedTestRepo _repo = new();

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    [Fact]
    public async Task The_built_host_without_desks_does_not_let_a_desk_be_talked_to_and_with_them_does()
    {
        var list = FixedRepositories.Of(_repo.Root, _repo.Source);
        await using var without = HostApp.Build(Served.With(list, _repo.Source), 0);
        await using var with = HostApp.Build(Served.With(list, _repo.Source, data: _data), 0);

        var key = list.Read()[0].Key;
        Assert.False(without.Services.GetRequiredService<IWorldFeed>().World.Find(WorldView.DeskNodeId(key))!.MayBeTalkedTo);
        Assert.True(with.Services.GetRequiredService<IWorldFeed>().World.Find(WorldView.DeskNodeId(key))!.MayBeTalkedTo);
        Assert.IsType<DeskFeed>(with.Services.GetRequiredService<IWorldFeed>());
    }

    [Fact]
    public async Task A_read_only_server_gives_the_page_nothing_to_send_a_question_through()
    {
        await using var app = HostApp.Build(Served.With(FixedRepositories.Of(_repo.Root, _repo.Source), _repo.Source, data: _data), 0);

        Assert.Null(app.Services.GetService<ITaskCommands>());
    }
}

[Trait("Tier", "process")]
public sealed class DeskPageTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "page-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly SimulatedTestRepo _repo = new();

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    [Fact]
    public async Task The_desks_column_shows_its_conversation_a_proposal_and_a_box_to_write_in()
    {
        var list = FixedRepositories.Of(_repo.Root, _repo.Source);
        var key = list.Read()[0].Key;
        var settings =new ConversationSettings(DeskRoom.Folder(_data, key), _repo.Root, "m", "s");
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Say(settings, ConversationState.Human, "What is going on <b>here</b>?");
        new EventStore(Path.Combine(settings.Directory, ConversationHost.LogFile)).Append(new Said { From = ConversationState.Agent, Text = "Nothing much.", Seq = 2, At = DateTimeOffset.UnixEpoch });
        host.Record(settings, new TaskProposed { Id = "P1", Name = "Tidy <i>up</i>", Description = "Tidy the place", Workflow = "direct", Where = "main", Why = "small" });
        await using var app = HostApp.Build(Served.With(list, _repo.Source, new NoCommands(), data: _data), 0);
        await app.StartAsync();
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        var html = await http.GetStringAsync($"/list?at={Uri.EscapeDataString(WorldView.DeskNodeId(key))}");

        Assert.Contains("What is going on &lt;b&gt;here&lt;/b&gt;?", html);
        Assert.DoesNotContain("<b>here</b>", html);
        Assert.Contains("Nothing much.", html);
        Assert.Contains("Tidy &lt;i&gt;up&lt;/i&gt;", html);
        Assert.Contains(">Approve</button>", html);
        Assert.Contains(">Decline</button>", html);
        Assert.Contains("aria-label=\"A message to Desk", html);
        Assert.Contains("class=\"tag unavailable\"", html);
    }

    [Fact]
    public async Task Without_desks_the_desks_column_says_it_cannot_be_talked_to()
    {
        var list = FixedRepositories.Of(_repo.Root, _repo.Source);
        var key = list.Read()[0].Key;
        await using var app = HostApp.Build(Served.With(list, _repo.Source, new NoCommands()), 0);
        await app.StartAsync();
        using var http = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };

        var html = await http.GetStringAsync($"/list?at={Uri.EscapeDataString(WorldView.DeskNodeId(key))}");

        Assert.Contains("class=\"muted unavailable\"", html);
        Assert.DoesNotContain("<details class=\"about\"", html);
        Assert.DoesNotContain("aria-label=\"A message to Desk", html);
    }

    private sealed class NoCommands : ITaskCommands
    {
        public IReadOnlyList<string> Workflows(string repository) => [];

        public Task<CommandOutcome> StartAsync(string repository, string description, string workflow, long? budget) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason, long? gate = null) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> SendAsync(string nodeId, string text) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archived) => Task.FromResult(new CommandOutcome(false, "no"));
    }
}
