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
/// A repository whose salon.json names the fake provider with a script for a Desk as well as for tasks, listed
/// in this test process's own data folder, which is never the machine's.
/// </summary>
internal sealed class DeskWorld : IDisposable
{
    private readonly string _sessions = Path.Combine(Path.GetTempPath(), "salon-tests", "sessions-" + Guid.NewGuid().ToString("N")[..12]);

    public DeskWorld(params FakeReply[] replies)
    {
        Home = Environment.GetEnvironmentVariable(TestHome.Variable)!;
        Launch = new LaunchRepo(fake: Script(Passing) with { Sessions = _sessions, Replies = [.. replies] });
        List = new RepositoryList(Home);
        Listed = List.Add(Launch.Repo.Root);
    }

    public string Home { get; }

    public LaunchRepo Launch { get; }

    public RepositoryList List { get; }

    public ListedRepository Listed { get; }

    public string Key => Listed.Key;

    public string NodeId => WorldView.DeskNodeId(Key);

    public string Folder => DeskRoom.Folder(Home, Key);

    public string Sessions => _sessions;

    public ConversationState State => ConversationHost.Read(Folder);

    public ConversationSettings Settings => new(Folder, Launch.Repo.Root, "model-a", "");

    public MachineCommands Machine => new(List, null, "dotnet", [HeldTask.Cli], null, Home);

    public IReadOnlyList<TaskEvent> Log => File.Exists(Path.Combine(Folder, ConversationHost.LogFile)) ? new EventStore(Path.Combine(Folder, ConversationHost.LogFile)).ReadAll() : [];

    public (int ExitCode, string Output) Salon(params string[] arguments) =>
        Commands.Run("dotnet", Launch.Repo.Root, [], [HeldTask.Cli, .. arguments]);

    public void Say(string text) => new ConversationHost().Say(Settings, ConversationState.Human, text);

    /// <summary>Waits until no process holds the conversation's turn.</summary>
    public void WaitUntilNoTurn() =>
        HeldTask.WaitFor(() => TaskLock.Driver(Folder) is null && !File.Exists(Path.Combine(Folder, TaskLock.OwnerFile)), "the Desk's turn to end");

    public string[] Sessioned => Directory.Exists(_sessions) ? Directory.GetFiles(_sessions).SelectMany(File.ReadAllLines).ToArray() : [];

    public static FakeReply Proposes(string when = "propose", string name = "Fix it", string workflow = "direct", string description = "Do the thing\nin full") => new()
    {
        When = when,
        Say = "I have proposed it",
        ToolCalls = [new FakeToolCall { Tool = Desk.ProposeTask, Select = [name, description, workflow, "0", "nothing else is near"] }],
    };

    public void Dispose()
    {
        WaitUntilNoTurn();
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

// On git: these start `salon desk`, which opens the listed repository with git.
[Trait("Tier", "process")]
public class DeskCliTests
{
    [Fact]
    public void Say_writes_the_persons_line_runs_a_turn_and_prints_what_the_agent_answered()
    {
        using var world = new DeskWorld(new FakeReply { When = "hello", Say = "Hello yourself" });

        var (exit, output) = world.Salon("desk", "say", world.Key, "  hello there  ");

        Assert.Equal(Program.Ok, exit);
        Assert.Equal("fake turn 1: Hello yourself", output.Trim());
        Assert.Equal(Path.Combine(world.Home, "desks", world.Key, "conversation.jsonl"), Path.Combine(world.Folder, ConversationHost.LogFile));
        var lines = world.State.Lines;
        Assert.Equal([(ConversationState.Human, "hello there"), (ConversationState.Agent, "fake turn 1: Hello yourself")], lines.Select(l => (l.From, l.Text)));
        Assert.Empty(world.State.Pending);
        Assert.Null(world.State.OpenTurn);
    }

    [Fact]
    public void The_first_turn_is_told_the_repository_and_the_next_is_the_session_continued()
    {
        using var world = new DeskWorld();

        world.Salon("desk", "say", world.Key, "one");
        world.Salon("desk", "say", world.Key, "two");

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
    public void A_repository_that_is_not_listed_is_refused_and_nothing_is_written()
    {
        using var world = new DeskWorld();

        var (exit, output) = world.Salon("desk", "say", "no-such-key", "hello");
        var turn = world.Salon("desk", "turn", "no-such-key");

        Assert.Equal((Program.SetupFailed, Program.SetupFailed), (exit, turn.ExitCode));
        Assert.Contains("No repository 'no-such-key' is listed.", output);
        Assert.Contains("No repository 'no-such-key' is listed.", turn.Output);
        Assert.False(Directory.Exists(DeskRoom.Folder(world.Home, "no-such-key")));
        Assert.Empty(world.Log);
    }

    [Fact]
    public void An_empty_say_is_refused_with_nothing_written()
    {
        using var world = new DeskWorld();

        var (exit, output) = world.Salon("desk", "say", world.Key, "   ");

        Assert.Equal(Program.Invalid, exit);
        Assert.Contains("Say something.", output);
        Assert.Empty(world.Log);
    }

    [Fact]
    public void A_scripted_proposal_leaves_a_proposal_and_a_line_saying_so_and_starts_no_task()
    {
        using var world = new DeskWorld(DeskWorld.Proposes());

        var (exit, output) = world.Salon("desk", "say", world.Key, "please propose something");

        Assert.Equal(Program.Ok, exit);
        var lines = output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        Assert.Contains("proposed TST-TK-1: Fix it (direct); approve or turn it down on the page", lines);
        Assert.Contains(lines, l => l.StartsWith("fake: propose_task said: Put to the user as proposal TST-TK-1. Nothing has started."));
        var proposal = Assert.Single(world.State.Proposals);
        Assert.True(proposal.Open);
        Assert.Equal(("Fix it", "Do the thing\nin full", "direct", "alongside", "nothing else is near"), (proposal.Asked.Name, proposal.Asked.Description, proposal.Asked.Workflow, proposal.Asked.Where, proposal.Asked.Why));
        Assert.Equal(["propose_task"], world.Log.OfType<TurnToolCall>().Select(c => c.Name));
        Assert.False(Directory.Exists(world.Launch.Repo.TasksDirectory));
        Assert.Empty(world.Launch.Repo.SalonBranches());
    }

    [Fact]
    public void A_proposal_from_an_earlier_turn_is_not_printed_again_by_a_later_one()
    {
        using var world = new DeskWorld(DeskWorld.Proposes());
        world.Salon("desk", "say", world.Key, "please propose something");

        var (exit, output) = world.Salon("desk", "say", world.Key, "and now?");

        Assert.Equal(Program.Ok, exit);
        Assert.DoesNotContain("proposed TST-TK-1", output);
        Assert.Single(world.State.Proposals);
    }

    [Fact]
    public void A_turn_with_nothing_pending_writes_nothing_and_prints_nothing()
    {
        using var world = new DeskWorld();
        world.Salon("desk", "say", world.Key, "hello");
        var before = world.Log.Count;

        var (exit, output) = world.Salon("desk", "turn", world.Key);

        Assert.Equal((Program.Ok, ""), (exit, output));
        Assert.Equal(before, world.Log.Count);
    }

    [Fact]
    public void A_turn_on_a_line_said_by_other_means_answers_it()
    {
        using var world = new DeskWorld(new FakeReply { When = "pending", Say = "answered" });
        world.Say("something pending");

        var (exit, output) = world.Salon("desk", "turn", world.Key);

        Assert.Equal(Program.Ok, exit);
        Assert.Equal("fake turn 1: answered", output.Trim());
        Assert.Empty(world.State.Pending);
    }

    [Fact]
    public void A_detached_turn_says_it_is_driving_and_goes_on_writing_the_conversation_and_a_driver_file_of_its_own()
    {
        using var world = new DeskWorld(new FakeReply { When = "pending", Say = "answered" });
        world.Say("something pending");

        var (exit, output) = world.Salon("--detached", "desk", "turn", world.Key);

        Assert.Equal(Program.Ok, exit);
        Assert.Equal($"driving desk:{world.Key}", output.Trim());
        HeldTask.WaitFor(() => world.State.Lines.Any(l => l.From == ConversationState.Agent), "the Desk to answer");
        world.WaitUntilNoTurn();
        var driverOut = Path.Combine(world.Folder, "driver.out");
        Assert.True(File.Exists(driverOut));
        string text;
        using (var stream = new FileStream(driverOut, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var reader = new StreamReader(stream))
        {
            text = reader.ReadToEnd();
        }

        Assert.Matches($@"^--- \d{{4}}-\d\d-\d\d \d\d:\d\d:\d\d salon dev: desk turn {world.Key}", text);
        Assert.Contains("fake turn 1: answered", text);
        Assert.Equal("fake turn 1: answered", world.State.Lines.Single(l => l.From == ConversationState.Agent).Text);
    }

    [Fact]
    public void A_turn_refused_as_busy_is_tried_again_for_a_few_seconds_and_then_runs()
    {
        using var world = new DeskWorld(new FakeReply { When = "pending", Say = "answered" });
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
        using var world = new DeskWorld();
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
        using var world = new DeskWorld(new FakeReply { When = "first", Say = "answered" });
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

    private static Process StartTurn(DeskWorld world)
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

    [Fact]
    public void A_provider_option_flag_dispatched_by_is_not_passed_on_to_the_provider()
    {
        using var world = new DeskWorld();
        var script = ConfigLoader.Load(world.Launch.Repo.Root).ProviderOptions["script"];

        var (exit, output) = Commands.Run("dotnet", world.Launch.Repo.Root, [], HeldTask.Cli, "task", "direct", "--provider", "fake", "--script", script, "--task-id", "by-desk", "--dispatched-by", "desk", "--wait");

        Assert.True(Directory.Exists(world.Launch.Folder("by-desk")), output);
        Assert.DoesNotContain("dispatched", File.ReadAllText(Path.Combine(world.Launch.Folder("by-desk"), "task.json")));
        var started = Assert.IsType<TaskStarted>(world.Launch.Repo.Events("by-desk")[0]);
        Assert.Equal("desk", started.DispatchedBy);
        Assert.NotEqual(Program.Invalid, exit);
    }

    [Fact]
    public void A_task_started_without_the_flag_has_no_dispatcher()
    {
        using var world = new DeskWorld();
        var script = ConfigLoader.Load(world.Launch.Repo.Root).ProviderOptions["script"];

        Commands.Run("dotnet", world.Launch.Repo.Root, [], HeldTask.Cli, "task", "direct", "--provider", "fake", "--script", script, "--task-id", "by-human", "--wait");

        Assert.Equal("", Assert.IsType<TaskStarted>(world.Launch.Repo.Events("by-human")[0]).DispatchedBy);
    }
}

// On git: the launcher starts `salon`, which opens the repository with git.
[Trait("Tier", "process")]
public class DeskLauncherTests
{
    [Fact]
    public async Task The_launcher_starts_a_task_with_the_dispatcher_given_and_without_one_leaves_the_flag_off()
    {
        using var launch = new LaunchRepo();

        var byDesk = await launch.Launcher.StartAsync("from the desk", "direct", null, Desk.Dispatcher);
        var byHuman = await launch.Launcher.StartAsync("from the human", "direct", null);

        Assert.True(byDesk.Done, byDesk.Message);
        Assert.True(byHuman.Done, byHuman.Message);
        launch.WaitUntilAtRest(byDesk.TaskId!);
        launch.WaitUntilAtRest(byHuman.TaskId!);
        Assert.Equal("desk", Assert.IsType<TaskStarted>(launch.Repo.Events(byDesk.TaskId!)[0]).DispatchedBy);
        Assert.Equal("", Assert.IsType<TaskStarted>(launch.Repo.Events(byHuman.TaskId!)[0]).DispatchedBy);
        Assert.DoesNotContain("--dispatched-by", launch.DriverOutput(byHuman.TaskId!));
        Assert.Contains("--dispatched-by desk", launch.DriverOutput(byDesk.TaskId!));
        Assert.DoesNotContain("--dispatched-by desk --dispatched-by", launch.DriverOutput(byDesk.TaskId!));
    }

    [Fact]
    public async Task The_desk_turn_is_launched_detached_and_the_launcher_says_it_is_being_driven()
    {
        using var world = new DeskWorld(new FakeReply { When = "pending", Say = "answered" });
        world.Say("something pending");

        var outcome = await new TaskLauncher(world.Launch.Repo.Root, "dotnet", [HeldTask.Cli]).DeskTurnAsync(world.Key);

        Assert.True(outcome.Done, outcome.Message);
        Assert.Equal($"desk:{world.Key}", outcome.TaskId);
        HeldTask.WaitFor(() => world.State.Lines.Any(l => l.From == ConversationState.Agent), "the Desk to answer");
    }

    [Fact]
    public async Task A_desk_turn_that_cannot_start_is_reported_with_what_it_said()
    {
        using var world = new DeskWorld();

        var outcome = await new TaskLauncher(world.Launch.Repo.Root, "dotnet", [HeldTask.Cli]).DeskTurnAsync("no-such-key");

        Assert.False(outcome.Done);
        Assert.Contains("No repository 'no-such-key' is listed.", outcome.Message);
    }
}

// On git: the commands can be given no other source control, and they start `salon` for turns and tasks.
[Trait("Tier", "process")]
public class DeskMachineCommandsTests
{
    private static async Task<CommandOutcome> SendAndWait(DeskWorld world, string text)
    {
        var outcome = await world.Machine.SendAsync(world.NodeId, text);
        if (outcome.Done)
        {
            HeldTask.WaitFor(() => world.State.Pending.Count() == 0 && world.State.OpenTurn is null && world.State.Lines.Any(l => l.From == ConversationState.Agent), "the Desk to answer");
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
    public async Task Without_a_data_folder_both_are_refused()
    {
        using var world = new DeskWorld();
        var commands = new MachineCommands(world.List, null, "dotnet", [HeldTask.Cli]);

        var sent = await commands.SendAsync(world.NodeId, "hello");
        var answered = await commands.AnswerAsync(world.NodeId, "P1", "approve", null);

        Assert.Equal((false, "That cannot be talked to."), (sent.Done, sent.Message));
        Assert.Equal((false, "That cannot be answered here."), (answered.Done, answered.Message));
        Assert.Empty(world.Log);
    }

    [Fact]
    public async Task What_is_said_is_kept_when_a_turn_cannot_be_taken_and_the_page_is_told()
    {
        using var world = new DeskWorld();
        Directory.CreateDirectory(world.Folder);
        using var held = TaskLock.Take(world.Folder, "conversation");

        var outcome = await world.Machine.SendAsync(world.NodeId, "while you are busy");

        Assert.Equal("while you are busy", Assert.Single(world.State.Pending).Text);
        Assert.True(outcome.Done, outcome.Message);
    }

    private static async Task<(DeskWorld World, string Id)> WithOpenProposal(string workflow = "direct")
    {
        var world = new DeskWorld(DeskWorld.Proposes(workflow: workflow));
        var outcome = await SendAndWait(world, "please propose something");
        Assert.True(outcome.Done, outcome.Message);
        HeldTask.WaitFor(() => world.State.Proposals.Count == 1, "the proposal");
        return (world, "TST-TK-1");
    }

    [Fact]
    public async Task Approving_an_open_proposal_starts_the_task_as_dispatched_by_the_desk_records_it_and_says_so_in_the_conversation()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        var outcome = await world.Machine.AnswerAsync(world.NodeId, id, "approve", null);

        Assert.True(outcome.Done, outcome.Message);
        Assert.NotNull(outcome.TaskId);
        world.Launch.WaitUntilAtRest(outcome.TaskId);
        var started = Assert.IsType<TaskStarted>(world.Launch.Repo.Events(outcome.TaskId)[0]);
        Assert.Equal(("desk", "Do the thing\nin full"), (started.DispatchedBy, started.Description));
        var decided = Assert.Single(world.State.Proposals).Decided!;
        Assert.Equal((id, true, outcome.TaskId, null, ""), (decided.Id, decided.Approved, decided.TaskId, decided.Description, decided.Note));
        var told = world.State.Lines.Last();
        Assert.Equal(ConversationState.Salon, told.From);
        var address = Driver.ReadTaskInfo(world.Launch.Repo.Root, outcome.TaskId).Address;
        Assert.NotNull(address);
        Assert.Contains($"approved proposal {id}", told.Text);
        Assert.Contains($"`{address}`", told.Text);
    }

    [Fact]
    public async Task Approving_a_proposal_to_rewrite_a_plan_starts_a_task_that_rewrites_it()
    {
        using var world = new DeskWorld(new FakeReply
        {
            When = "propose",
            Say = "I have proposed it",
            ToolCalls = [new FakeToolCall { Tool = Desk.ProposeTask, Select = ["Plan again", "Rewrite it", Plans.Workflow, "0", "", "", "", "TST-PL-3"] }],
        });
        world.Launch.Repo.Write("docs/salon/plans/TST-PL-3-a-plan.md", "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        world.Launch.Repo.Commit("A plan");
        Assert.True((await SendAndWait(world, "please propose something")).Done);
        HeldTask.WaitFor(() => world.State.Proposals.Count == 1, "the proposal");

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "approve", null);

        Assert.True(outcome.Done, outcome.Message);
        world.Launch.WaitUntilAtRest(outcome.TaskId!);
        var started = Assert.IsType<TaskStarted>(world.Launch.Repo.Events(outcome.TaskId!)[0]);
        Assert.Equal(("TST-PL-3", "docs/salon/plans/TST-PL-3-a-plan.md"), (started.WritesPlan, started.RewrittenDocument));
    }

    [Fact]
    public async Task When_the_decision_is_recorded_but_the_desk_cannot_be_told_the_message_says_so_and_not_that_the_proposal_still_waits()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;
        var log = Path.Combine(world.Folder, ConversationHost.LogFile);
        using var stop = new CancellationTokenSource();
        var closed = Task.Factory.StartNew(() =>
        {
            // Spins for the decision to reach the log and makes the log read-only before the line that follows it is written.
            while (!stop.IsCancellationRequested)
            {
                try
                {
                    using var stream = new FileStream(log, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
                    if (new StreamReader(stream).ReadToEnd().Contains("proposalDecided", StringComparison.Ordinal))
                    {
                        File.SetAttributes(log, FileAttributes.ReadOnly);
                        return true;
                    }
                }
                catch (IOException)
                {
                }
            }

            return false;
        }, TaskCreationOptions.LongRunning);
        CommandOutcome outcome;
        try
        {
            outcome = await world.Machine.AnswerAsync(world.NodeId, id, "approve", null);
        }
        finally
        {
            stop.Cancel();
            await closed;
            File.SetAttributes(log, FileAttributes.Normal);
        }

        Assert.True(await closed, "the log was not made read-only in time to arrange the failure");
        Assert.True(outcome.Done);
        Assert.NotNull(outcome.TaskId);
        world.Launch.WaitUntilAtRest(outcome.TaskId);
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
        var log = Path.Combine(world.Folder, ConversationHost.LogFile);
        File.SetAttributes(log, FileAttributes.ReadOnly);
        CommandOutcome outcome;
        try
        {
            outcome = await world.Machine.AnswerAsync(world.NodeId, id, "approve", null);
        }
        finally
        {
            File.SetAttributes(log, FileAttributes.Normal);
        }

        Assert.True(outcome.Done);
        world.Launch.WaitUntilAtRest(outcome.TaskId!);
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
        var config = DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**", "tests/**"] } } };
        world.Launch.Repo.WriteConfig(ConfigLoader.Load(world.Launch.Repo.Root) with { Scopes = config.Scopes });
        var assembled = Assembly.Build("""
            { "steps": [
              { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
              { "id": "check", "step": "check" },
              { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
              { "id": "approve", "step": "approve" } ],
              "loops": [ { "from": "check", "backTo": "implement", "limit": 4 } ] }
            """, config, Assembly.Id).Workflow!;
        new ConversationHost().Record(world.Settings, new TaskProposed { Id = "P1", Name = "Fix it", Description = "Do the thing", Workflow = Assembly.Id, Assembled = assembled });

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "P1", "approve", text);

        Assert.True(outcome.Done, outcome.Message);
        world.Launch.WaitUntilAtRest(outcome.TaskId!);
        var started = Assert.IsType<TaskStarted>(world.Launch.Repo.Events(outcome.TaskId!)[0]);
        Assert.Equal(("assembled", "desk", asked), (started.WorkflowId, started.DispatchedBy, started.Description));
        Assert.Equal(SalonJson.Serialize(assembled), SalonJson.Serialize(new TaskArchive(world.Launch.Repo.Root).Workflow(outcome.TaskId!)));
        Assert.Equal(outcome.TaskId, Assert.Single(world.State.Proposals).Decided!.TaskId);
    }

    [Fact]
    public async Task Approving_with_changed_text_asks_the_task_the_changed_text_and_the_decision_holds_it()
    {
        var (world, id) = await WithOpenProposal();
        using var _ = world;

        var outcome = await world.Machine.AnswerAsync(world.NodeId, id, "approve", "  Do a smaller thing  ");

        Assert.True(outcome.Done, outcome.Message);
        world.Launch.WaitUntilAtRest(outcome.TaskId!);
        Assert.Equal("Do a smaller thing", Assert.IsType<TaskStarted>(world.Launch.Repo.Events(outcome.TaskId!)[0]).Description);
        var decided = Assert.Single(world.State.Proposals).Decided!;
        Assert.Equal("Do a smaller thing", decided.Description);
        var address = Driver.ReadTaskInfo(world.Launch.Repo.Root, outcome.TaskId!).Address;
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
        world.Launch.WaitUntilAtRest(outcome.TaskId!);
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
        Assert.False(Directory.Exists(world.Launch.Repo.TasksDirectory));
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

        Assert.Equal((false, "That is not a proposal that waits on you."), (again.Done, again.Message));
        Assert.Equal(after, world.Log.Count);
        Assert.False(Directory.Exists(world.Launch.Repo.TasksDirectory));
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
        var host = new ConversationHost();
        host.Record(world.Settings, new TaskProposed { Id = "P2", Name = "Ghost", Description = "d", Workflow = "no-such-workflow" });
        var before = world.Log.Count;

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "P2", "approve", null);

        Assert.Equal((false, "'no-such-workflow' is not a workflow of this repository."), (outcome.Done, outcome.Message));
        Assert.True(world.State.Proposals.Single(p => p.Asked.Id == "P2").Open);
        Assert.Equal(before, world.Log.Count);
        Assert.True(world.State.Proposals.Single(p => p.Asked.Id == id).Open);
    }

    [Fact]
    public async Task A_proposal_with_no_text_left_to_ask_is_refused_by_the_launcher_and_stays_open()
    {
        var (world, _) = await WithOpenProposal();
        using var _w = world;
        new ConversationHost().Record(world.Settings, new TaskProposed { Id = "P2", Name = "Blank", Description = "  ", Workflow = "direct" });

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "P2", "approve", null);

        Assert.Equal((false, "Say what the task is to do."), (outcome.Done, outcome.Message));
        Assert.True(world.State.Proposals.Single(p => p.Asked.Id == "P2").Open);
    }
}

// On git: a whole run through started `salon` processes, which are given git and no simulation.
[Trait("Tier", "process")]
public class DeskWholeRunTests
{
    [Fact]
    public async Task Say_then_propose_then_approve_then_the_task_to_its_gate_then_a_report_only_once_it_completes()
    {
        using var world = new DeskWorld(DeskWorld.Proposes());

        var said = world.Salon("desk", "say", world.Key, "please propose something");
        Assert.Equal(Program.Ok, said.ExitCode);
        Assert.Contains("proposed TST-TK-1", said.Output);

        var approved = await world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "approve", null);
        Assert.True(approved.Done, approved.Message);
        var taskId = approved.TaskId!;
        world.Launch.WaitUntilAtRest(taskId);
        Assert.Contains(world.Launch.Repo.Events(taskId), e => e is GateOpened);

        var atGate = world.Salon("desk", "say", world.Key, "how is it going?");
        Assert.Equal(Program.Ok, atGate.ExitCode);
        Assert.Empty(world.State.Reported);
        Assert.DoesNotContain(world.State.Lines, l => l.Text.StartsWith("Task `", StringComparison.Ordinal));
        var gateTurn = world.Sessioned.Last();
        Assert.DoesNotContain("Task `", gateTurn);
        Assert.Contains("The user approved proposal TST-TK-1", gateTurn);

        var decide = world.Salon("decide", taskId, "approve", "--wait");
        Assert.Equal(Program.Ok, decide.ExitCode);
        Assert.Empty(world.State.Reported);

        var done = world.Salon("desk", "say", world.Key, "and now?");

        Assert.Equal(Program.Ok, done.ExitCode);
        Assert.Equal([(taskId, "approved, and merged into `main`")], world.State.Reported.Select(r => (r.TaskId, r.Standing)));
        var report = world.State.Lines.Single(l => l.Text.StartsWith("Task `", StringComparison.Ordinal));
        Assert.Equal(ConversationState.Salon, report.From);
        var address = Assert.IsType<TaskStarted>(world.Launch.Repo.Events(taskId)[0]).Address;
        Assert.StartsWith($"Task `{address}`: approved, and merged into `main`.", report.Text);
        var message = world.Sessioned.Last();
        Assert.Contains($"[Salon] Task `{address}`: approved, and merged into `main`.", System.Text.RegularExpressions.Regex.Replace(message, @"\s+", " "));
        Assert.Contains("[The user] and now?", System.Text.RegularExpressions.Regex.Replace(message, @"\s+", " "));
        Assert.StartsWith("[Salon]", message);

        var again = world.Salon("desk", "say", world.Key, "anything else?");
        Assert.Equal(Program.Ok, again.ExitCode);
        Assert.Single(world.State.Reported);
        Assert.Single(world.State.Lines, l => l.Text.StartsWith("Task `", StringComparison.Ordinal));
        Assert.DoesNotContain("Task `", world.Sessioned.Last());
    }

    [Fact]
    public async Task A_task_the_human_started_themselves_is_never_reported_to_the_desk()
    {
        using var world = new DeskWorld();
        var started = await world.Launch.Launcher.StartAsync("mine", "direct", null);
        world.Launch.WaitUntilAtRest(started.TaskId!);
        Assert.Equal(Program.Ok, world.Salon("decide", started.TaskId!, "approve", "--wait").ExitCode);

        var said = world.Salon("desk", "say", world.Key, "hello");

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

    private (FolderTaskFeed Tasks, DeskFeed Desks, string Key) Feed(string key = "one")
    {
        var repo = new SimulatedTestRepo();
        _repos.Add(repo);
        _list.Add(repo, key);
        var tasks = repo.Source.FeedOf(_list);
        // The repository must have been opened before a test reads: until then its look is one more change.
        Until.True(() => { tasks.Refresh(); return tasks.LastTimes.Icon > TimeSpan.Zero; }, "the repository to be opened");
        return (tasks, new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance), key);
    }

    private ConversationSettings Settings(string key) => new(DeskRoom.Folder(_data, key), _repos[0].Root, "m", "s");

    private void Agent(string key, string text)
    {
        var store = new EventStore(Path.Combine(_data, "desks", key, ConversationHost.LogFile));
        store.Append(new Said { From = ConversationState.Agent, Text = text, Seq = ConversationHost.Read(Path.Combine(_data, "desks", key)).LastSeq + 1, At = DateTimeOffset.UnixEpoch });
    }

    private static WorldNode DeskNode(DeskFeed feed, string key) => feed.World.Find(WorldView.DeskNodeId(key))!;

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
        var host = new ConversationHost();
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
        new ConversationHost().Say(Settings(key), ConversationState.Human, "hello");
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
        var host = new ConversationHost();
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
        var host = new ConversationHost();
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
        var host = new ConversationHost();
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

    [Fact]
    public void A_conversation_with_no_failed_turn_carries_no_problem()
    {
        var (_, desks, key) = Feed();
        new ConversationHost().Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();

        Assert.Null(DeskNode(desks, key).Problem);
        Assert.Null(desks.Conversation(WorldView.DeskNodeId(key))!.Problem);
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
        new ConversationHost().Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();
        Assert.False(desks.Conversation(id)!.Unanswered);

        new ConversationHost(time: new Ago(DeskFeed.Grace - TimeSpan.FromSeconds(5))).Say(Settings(key), ConversationState.Human, "again");
        desks.Refresh();
        Assert.False(desks.Conversation(id)!.Unanswered);
    }

    [Fact]
    public void The_newest_line_the_person_said_decides_not_the_oldest()
    {
        var (_, desks, key) = Feed();
        var id = WorldView.DeskNodeId(key);
        new ConversationHost(time: new Ago(DeskFeed.Grace + TimeSpan.FromSeconds(30))).Say(Settings(key), ConversationState.Human, "hello");
        new ConversationHost().Say(Settings(key), ConversationState.Human, "again");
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
        new ConversationHost(time: new Ago(DeskFeed.Grace - TimeSpan.FromSeconds(1))).Say(Settings(key), ConversationState.Human, "hello");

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
        var host = new ConversationHost(time: new Ago(DeskFeed.Grace + TimeSpan.FromSeconds(30)));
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
        var host = new ConversationHost(time: new Ago(DeskFeed.Grace + TimeSpan.FromSeconds(30)));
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
        var host = new ConversationHost();
        var s = Settings(key);
        host.Say(s, ConversationState.Human, "hello");
        host.Record(s, new TaskProposed { Id = "P1", Name = "Fix it", Description = "original", Workflow = "direct", Budget = 100, Where = "main", Why = "short" });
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
    }

    [Fact]
    public void A_proposal_with_a_workflow_assembled_for_it_shows_that_workflow()
    {
        var (_, desks, key) = Feed();
        var assembled = Templates.Load("reviewed") with { Id = Assembly.Id };
        new ConversationHost().Record(Settings(key), new TaskProposed { Id = "P1", Name = "Fix it", Description = "d", Workflow = Assembly.Id, Assembled = assembled });
        desks.Refresh();

        var widget = Assert.IsType<ProposalWidget>(Assert.Single(desks.Conversation(WorldView.DeskNodeId(key))!.Items).Widget);

        Assert.Equal(SalonJson.Serialize(assembled), SalonJson.Serialize(widget.Assembled!));
    }

    [Fact]
    public void A_decided_proposal_shows_approved_with_its_task_and_the_changed_description_or_declined_with_its_note()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost();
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
    public void Changed_is_raised_when_a_conversation_grows_and_not_when_nothing_did()
    {
        var (_, desks, key) = Feed();
        var told = 0;
        desks.Changed += () => told++;

        Assert.False(desks.Refresh());
        Assert.Equal(0, told);

        new ConversationHost().Say(Settings(key), ConversationState.Human, "hello");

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

        new ConversationHost().Say(Settings(key), ConversationState.Human, "hello");
        desks.Refresh();

        Assert.NotSame(first, desks.World);
    }

    [Fact]
    public void A_conversation_log_that_is_half_written_or_held_does_not_make_the_feed_throw()
    {
        var (_, desks, key) = Feed();
        var host = new ConversationHost();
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
    public void Without_a_desks_folder_the_world_is_as_before_and_no_desk_may_be_talked_to()
    {
        var (tasks, _, key) = Feed();
        var plain = new TaskWorldFeed(tasks);

        Assert.False(plain.World.Find(WorldView.DeskNodeId(key))!.MayBeTalkedTo);
        Assert.Null(plain.Conversation(WorldView.DeskNodeId(key)));
    }
}

// On git because the built host takes no source control: it opens the repository with git.
[Trait("Tier", "process")]
public sealed class DeskHostBuildTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "built-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly TestRepo _repo = new();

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
        var list = FixedRepositories.Of(_repo.Root);
        await using var without = HostApp.Build(list, 0);
        await using var with = HostApp.Build(list, 0, desks: _data);

        var key = list.Read()[0].Key;
        Assert.False(without.Services.GetRequiredService<IWorldFeed>().World.Find(WorldView.DeskNodeId(key))!.MayBeTalkedTo);
        Assert.True(with.Services.GetRequiredService<IWorldFeed>().World.Find(WorldView.DeskNodeId(key))!.MayBeTalkedTo);
        Assert.IsType<DeskFeed>(with.Services.GetRequiredService<IWorldFeed>());
    }
}

// On git: the server is built, which can be given no other source control.
[Trait("Tier", "process")]
public sealed class DeskPageTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "page-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly TestRepo _repo = new();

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
        var list = FixedRepositories.Of(_repo.Root);
        var key = list.Read()[0].Key;
        var settings = new ConversationSettings(DeskRoom.Folder(_data, key), _repo.Root, "m", "s");
        var host = new ConversationHost();
        host.Say(settings, ConversationState.Human, "What is going on <b>here</b>?");
        new EventStore(Path.Combine(settings.Directory, ConversationHost.LogFile)).Append(new Said { From = ConversationState.Agent, Text = "Nothing much.", Seq = 2, At = DateTimeOffset.UnixEpoch });
        host.Record(settings, new TaskProposed { Id = "P1", Name = "Tidy <i>up</i>", Description = "Tidy the place", Workflow = "direct", Where = "main", Why = "small" });
        await using var app = HostApp.Build(list, 0, new NoCommands(), desks: _data);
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
        var list = FixedRepositories.Of(_repo.Root);
        var key = list.Read()[0].Key;
        await using var app = HostApp.Build(list, 0, new NoCommands());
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

        public Task<CommandOutcome> DecideAsync(string repository, string taskId, bool approve, string reason) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> AddRepositoryAsync(string path) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> RemoveRepositoryAsync(string repository) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> SendAsync(string nodeId, string text) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> AnswerAsync(string nodeId, string itemId, string? option, string? text) => Task.FromResult(new CommandOutcome(false, "no"));

        public Task<CommandOutcome> ArchiveAsync(string repository, string taskId, bool archived) => Task.FromResult(new CommandOutcome(false, "no"));
    }
}
