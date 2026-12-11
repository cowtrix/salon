using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

// On git: the turns are taken by a started `salon desk`, which opens the repository with git.
[Trait("Tier", "process")]
public class DeskFailedTurnTests
{
    private static readonly FakeReply Fails = new() { When = "first", Say = "never said", Succeeded = false };

    private static readonly FakeReply Answers = new() { When = "second", Say = "answered" };

    [Fact]
    public void A_failing_turn_is_taken_once_exits_with_a_failure_and_leaves_what_was_said_pending()
    {
        using var world = new DeskWorld(Answers, Fails);

        var (exit, _) = world.Salon("desk", "say", world.Key, "first");

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Single(world.Log.OfType<TurnStarted>());
        var finished = Assert.Single(world.Log.OfType<TurnFinished>());
        Assert.False(finished.Succeeded);
        Assert.Equal("first", Assert.Single(world.State.Pending).Text);
        Assert.NotNull(world.State.LastProblem);
        Assert.Null(world.State.OpenTurn);
    }

    [Fact]
    public void A_turn_asked_for_again_gives_one_more_try_and_a_success_clears_the_problem()
    {
        using var world = new DeskWorld(Answers, Fails);
        world.Salon("desk", "say", world.Key, "first");

        var (exit, output) = world.Salon("desk", "say", world.Key, "second");

        Assert.Equal(Program.Ok, exit);
        Assert.Contains("answered", output);
        Assert.Equal(2, world.Log.OfType<TurnStarted>().Count());
        Assert.Empty(world.State.Pending);
        Assert.Null(world.State.LastProblem);
    }

    [Fact]
    public void A_turn_that_fails_again_is_still_one_try_for_each_ask()
    {
        using var world = new DeskWorld(Fails);
        world.Salon("desk", "say", world.Key, "first");

        var (exit, _) = world.Salon("desk", "turn", world.Key);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Equal(2, world.Log.OfType<TurnStarted>().Count());
        Assert.Equal(2, world.Log.OfType<TurnFinished>().Count(f => !f.Succeeded));
        Assert.Single(world.State.Pending);
    }
}

// On git: the turns are taken by a started `salon desk`, which opens the repository with git.
[Trait("Tier", "process")]
public class DeskReportsAtTurnTests
{
    /// <summary>A task the Desk dispatched, finished and approved, that has not been reported.</summary>
    private static async Task<(DeskWorld World, string TaskId)> WithFinishedTask(params FakeReply[] replies)
    {
        var world = new DeskWorld([DeskWorld.Proposes(), .. replies]);
        Assert.Equal(Program.Ok, world.Salon("desk", "say", world.Key, "please propose something").ExitCode);
        var approved = await world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "approve", null);
        Assert.True(approved.Done, approved.Message);
        world.Launch.WaitUntilAtRest(approved.TaskId!);
        Assert.Equal(Program.Ok, world.Salon("decide", approved.TaskId!, "approve", "--wait").ExitCode);
        return (world, approved.TaskId!);
    }

    [Fact]
    public async Task A_turn_asked_for_with_nothing_from_the_person_writes_no_report()
    {
        var (world, _) = await WithFinishedTask();
        using var _ = world;
        var before = world.Log.Count;

        var (exit, output) = world.Salon("desk", "turn", world.Key);

        Assert.Equal((Program.Ok, ""), (exit, output));
        Assert.Equal(before, world.Log.Count);
        Assert.Empty(world.State.Reported);
    }

    [Fact]
    public async Task Turns_taken_by_several_processes_at_once_never_write_the_same_report_twice()
    {
        var (world, taskId) = await WithFinishedTask();
        using var _ = world;

        var runs = await Task.WhenAll(
            Task.Run(() => world.Salon("desk", "say", world.Key, "one")),
            Task.Run(() => world.Salon("desk", "say", world.Key, "two")),
            Task.Run(() => world.Salon("desk", "turn", world.Key)),
            Task.Run(() => world.Salon("desk", "say", world.Key, "three")));

        Assert.Contains(runs, r => r.ExitCode == Program.Ok);
        var reports = world.Log.OfType<TaskReported>().Where(r => r.TaskId == taskId).ToList();
        Assert.Single(reports);
        var address = Assert.IsType<TaskStarted>(world.Launch.Repo.Events(taskId)[0]).Address;
        Assert.Single(world.State.Lines, l => l.Text.StartsWith($"Task `{address}`", StringComparison.Ordinal));
    }
}

// On git: the answers go through the commands, which take no other source control and start `salon` for the tasks.
[Trait("Tier", "process")]
public class DeskAnswerRaceTests
{
    private static async Task<DeskWorld> WithOpenProposal()
    {
        var world = new DeskWorld(DeskWorld.Proposes());
        Assert.Equal(Program.Ok, world.Salon("desk", "say", world.Key, "please propose something").ExitCode);
        Assert.True(Assert.Single(world.State.Proposals).Open);
        await Task.CompletedTask;
        return world;
    }

    private const string NotWaiting = "That is not a proposal that waits on you.";

    [Fact]
    public async Task Two_approvals_at_once_start_one_task_and_the_second_is_refused_as_not_waiting()
    {
        using var world = await WithOpenProposal();

        var outcomes = await Task.WhenAll(
            Task.Run(() => world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "approve", null)),
            Task.Run(() => world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "approve", null)));

        var done = Assert.Single(outcomes, o => o.Done);
        var refused = Assert.Single(outcomes, o => !o.Done);
        Assert.Equal(NotWaiting, refused.Message);
        world.Launch.WaitUntilAtRest(done.TaskId!);
        Assert.Equal([done.TaskId], Directory.GetDirectories(world.Launch.Repo.TasksDirectory).Select(Path.GetFileName));
        Assert.Single(world.Log.OfType<ProposalDecided>());
        Assert.Single(world.Log.OfType<Said>(), s => s.From == ConversationState.Salon);
    }

    [Fact]
    public async Task An_approval_and_a_refusal_at_once_decide_the_proposal_once()
    {
        using var world = await WithOpenProposal();

        var outcomes = await Task.WhenAll(
            Task.Run(() => world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "approve", null)),
            Task.Run(() => world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "decline", "no")));

        Assert.Single(outcomes, o => o.Done);
        Assert.Equal(NotWaiting, Assert.Single(outcomes, o => !o.Done).Message);
        Assert.Single(world.Log.OfType<ProposalDecided>());
        if (outcomes.FirstOrDefault(o => o.TaskId is not null)?.TaskId is { } taskId)
        {
            world.Launch.WaitUntilAtRest(taskId);
        }
    }

    [Fact]
    public async Task A_decided_proposal_cannot_be_approved_again()
    {
        using var world = await WithOpenProposal();
        var first = await world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "approve", null);
        world.Launch.WaitUntilAtRest(first.TaskId!);

        var again = await world.Machine.AnswerAsync(world.NodeId, "TST-TK-1", "approve", null);

        Assert.Equal((false, NotWaiting), (again.Done, again.Message));
        Assert.Single(Directory.GetDirectories(world.Launch.Repo.TasksDirectory));
    }
}

// On git: the commands can be given no other source control.
[Trait("Tier", "process")]
public class DeskCorruptConversationTests
{
    private static void Corrupt(DeskWorld world)
    {
        var path = Path.Combine(world.Folder, ConversationHost.LogFile);
        var lines = File.ReadAllLines(path).ToList();
        lines.Insert(1, "{ this is not an event");
        File.WriteAllLines(path, lines);
    }

    [Fact]
    public async Task Saying_to_a_desk_whose_log_has_a_bad_line_in_the_middle_is_refused_naming_the_conversation_and_does_not_throw()
    {
        using var world = new DeskWorld();
        world.Say("one");
        world.Say("two");
        Corrupt(world);
        var before = File.ReadAllText(Path.Combine(world.Folder, ConversationHost.LogFile));

        var outcome = await world.Machine.SendAsync(world.NodeId, "three");

        Assert.False(outcome.Done);
        Assert.Contains("Desk's conversation", outcome.Message);
        Assert.Equal(before, File.ReadAllText(Path.Combine(world.Folder, ConversationHost.LogFile)));
    }

    [Fact]
    public async Task Approving_a_proposal_whose_decision_cannot_be_written_says_the_task_started_and_not_to_approve_again()
    {
        using var world = new DeskWorld();
        var host = new ConversationHost();
        host.Record(world.Settings, new TaskProposed { Id = "P1", Name = "Fix it", Description = "Do it", Workflow = "direct" });
        world.Say("after");
        world.Say("after that");
        var path = Path.Combine(world.Folder, ConversationHost.LogFile);
        var lines = File.ReadAllLines(path).ToList();
        lines.Insert(2, "{ this is not an event");
        File.WriteAllLines(path, lines);

        var outcome = await world.Machine.AnswerAsync(world.NodeId, "P1", "approve", null);

        Assert.True(outcome.Done);
        Assert.NotNull(outcome.TaskId);
        Assert.Contains("was started", outcome.Message);
        Assert.Contains("Do not approve it again", outcome.Message);
        Assert.Single(Directory.GetDirectories(world.Launch.Repo.TasksDirectory));
        if (Directory.Exists(world.Launch.Repo.TasksDirectory))
        {
            foreach (var started in Directory.GetDirectories(world.Launch.Repo.TasksDirectory))
            {
                world.Launch.WaitUntilAtRest(Path.GetFileName(started));
            }
        }
    }
}

// On git: these start `salon desk`, which opens the repository with git.
[Trait("Tier", "process")]
public class DeskWithoutModelTests
{
    [Fact]
    public void A_repository_whose_config_names_no_model_fails_the_desk_with_a_message_and_writes_nothing()
    {
        using var world = new DeskWorld();
        world.Launch.Repo.WriteConfig(ConfigLoader.Load(world.Launch.Repo.Root) with { Models = new Dictionary<string, string>() });

        var say = world.Salon("desk", "say", world.Key, "hello");
        var turn = world.Salon("desk", "turn", world.Key);

        Assert.Equal((Program.SetupFailed, Program.SetupFailed), (say.ExitCode, turn.ExitCode));
        Assert.Contains("names no model", say.Output);
        Assert.DoesNotContain("Unhandled exception", say.Output + turn.Output);
        Assert.Empty(world.Log);
    }
}
