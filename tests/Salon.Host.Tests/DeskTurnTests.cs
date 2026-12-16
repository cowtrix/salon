using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

public class DeskFailedTurnTests
{
    private static readonly FakeReply Fails = new() { When = "first", Say = "never said", Succeeded = false };

    private static readonly FakeReply Answers = new() { When = "second", Say = "answered" };

    [Fact]
    public async Task A_failing_turn_is_taken_once_exits_with_a_failure_and_leaves_what_was_said_pending()
    {
        using var world = new SimulatedDesk(Answers, Fails);

        var (exit, _) = await world.RunAsync("desk", "say", world.Key, "first");

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Single(world.Log.OfType<TurnStarted>());
        var finished = Assert.Single(world.Log.OfType<TurnFinished>());
        Assert.False(finished.Succeeded);
        Assert.Equal("first", Assert.Single(world.State.Pending).Text);
        Assert.NotNull(world.State.LastProblem);
        Assert.Null(world.State.OpenTurn);
    }

    [Fact]
    public async Task A_turn_asked_for_again_gives_one_more_try_and_a_success_clears_the_problem()
    {
        using var world = new SimulatedDesk(Answers, Fails);
        await world.RunAsync("desk", "say", world.Key, "first");

        var (exit, output) = await world.RunAsync("desk", "say", world.Key, "second");

        Assert.Equal(Program.Ok, exit);
        Assert.Contains("answered", output);
        Assert.Equal(2, world.Log.OfType<TurnStarted>().Count());
        Assert.Empty(world.State.Pending);
        Assert.Null(world.State.LastProblem);
    }

    [Fact]
    public async Task A_turn_that_fails_again_is_still_one_try_for_each_ask()
    {
        using var world = new SimulatedDesk(Fails);
        await world.RunAsync("desk", "say", world.Key, "first");

        var (exit, _) = await world.RunAsync("desk", "turn", world.Key);

        Assert.Equal(Program.SetupFailed, exit);
        Assert.Equal(2, world.Log.OfType<TurnStarted>().Count());
        Assert.Equal(2, world.Log.OfType<TurnFinished>().Count(f => !f.Succeeded));
        Assert.Single(world.State.Pending);
    }
}

// The approval here starts the stand-in; every command is run inside the test.
[Trait("Tier", "process")]
public class DeskReportsAtTurnTests
{
    /// <summary>A task the Desk dispatched, finished and approved, that has not been reported.</summary>
    private static async Task<(DeskWorld World, string TaskId)> WithFinishedTask(params FakeReply[] replies)
    {
        var world = new DeskWorld([SimulatedDesk.Proposes(), .. replies]);
        Assert.Equal(Program.Ok, (await world.RunAsync("desk", "say", world.Key, "please propose something")).ExitCode);
        var approved = await world.Machine.AnswerAsync(world.NodeId, Assert.Single(world.State.Proposals).Asked.Id, "approve", null);
        Assert.True(approved.Done, approved.Message);
        var taskId = await world.DoAsAskedAsync(approved.TaskId!);
        Assert.Equal(Program.Ok, (await world.RunAsync("decide", taskId, "approve", "--wait")).ExitCode);
        return (world, taskId);
    }

    [Fact]
    public async Task Turns_asked_for_at_once_never_write_the_same_report_twice()
    {
        var (world, taskId) = await WithFinishedTask();
        using var _ = world;

        var runs = await Task.WhenAll(
            Task.Run(() => world.RunAsync("desk", "say", world.Key, "one")),
            Task.Run(() => world.RunAsync("desk", "say", world.Key, "two")),
            Task.Run(() => world.RunAsync("desk", "turn", world.Key)),
            Task.Run(() => world.RunAsync("desk", "say", world.Key, "three")));

        Assert.Contains(runs, r => r.ExitCode == Program.Ok);
        var reports = world.Log.OfType<TaskReported>().Where(r => r.TaskId == taskId).ToList();
        Assert.Single(reports);
        var address = Assert.IsType<TaskStarted>(world.Repo.Events(taskId)[0]).Address;
        Assert.Single(world.State.Lines, l => l.Text.StartsWith($"Task `{address}`", StringComparison.Ordinal));
    }
}

// An approval here starts the stand-in.
[Trait("Tier", "process")]
public class DeskAnswerRaceTests
{
    private static async Task<DeskWorld> WithOpenProposal()
    {
        var world = new DeskWorld(SimulatedDesk.Proposes());
        Assert.Equal(Program.Ok, (await world.RunAsync("desk", "say", world.Key, "please propose something")).ExitCode);
        Assert.True(Assert.Single(world.State.Proposals).Open);
        return world;
    }

    private const string NotWaiting = "That is not a proposal that waits on you.";

    [Fact]
    public async Task Two_approvals_at_once_start_one_task_and_the_second_is_refused_as_not_waiting()
    {
        using var world = await WithOpenProposal();

        var id = Assert.Single(world.State.Proposals).Asked.Id;
        var outcomes = await Task.WhenAll(
            Task.Run(() => world.Machine.AnswerAsync(world.NodeId, id, "approve", null)),
            Task.Run(() => world.Machine.AnswerAsync(world.NodeId, id, "approve", null)));

        var done = Assert.Single(outcomes, o => o.Done);
        var refused = Assert.Single(outcomes, o => !o.Done);
        Assert.Equal(NotWaiting, refused.Message);
        Assert.Equal("asked", done.TaskId);
        Assert.Single(world.StandIn.Launches);
        Assert.Single(world.Log.OfType<ProposalDecided>());
        Assert.Single(world.Log.OfType<Said>(), s => s.From == ConversationState.Salon);
    }

    [Fact]
    public async Task An_approval_and_a_refusal_at_once_decide_the_proposal_once()
    {
        using var world = await WithOpenProposal();

        var id = Assert.Single(world.State.Proposals).Asked.Id;
        var outcomes = await Task.WhenAll(
            Task.Run(() => world.Machine.AnswerAsync(world.NodeId, id, "approve", null)),
            Task.Run(() => world.Machine.AnswerAsync(world.NodeId, id, "decline", "no")));

        Assert.Single(outcomes, o => o.Done);
        Assert.Equal(NotWaiting, Assert.Single(outcomes, o => !o.Done).Message);
        Assert.Single(world.Log.OfType<ProposalDecided>());
        Assert.Equal(outcomes.Count(o => o.TaskId is not null), world.StandIn.Launches.Count);
    }
}

// An approval here starts the stand-in.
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
        var host = new ConversationHost(provider: null, TimeProvider.System);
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
        Assert.Single(world.StandIn.Launches);
    }
}

public class DeskWithoutModelTests
{
    [Fact]
    public async Task The_Desk_uses_the_model_chosen_for_its_conversation()
    {
        using var world = new SimulatedDesk();
        world.Repo.WriteConfig(ConfigLoader.Load(world.Repo.Root) with
        {
            Models = new Dictionary<string, string> { ["strong"] = "ordinary", ["selected"] = "special" },
            RoleModels = new Dictionary<string, string> { ["desk"] = "selected" },
        });

        await world.RunAsync("desk", "say", world.Key, "hello");

        Assert.Equal("special", Assert.Single(world.Log.OfType<TurnStarted>()).Model);
    }

    [Fact]
    public async Task A_repository_whose_config_names_no_model_fails_the_desk_with_a_message_and_writes_nothing()
    {
        using var world = new SimulatedDesk();
        world.Repo.WriteConfig(ConfigLoader.Load(world.Repo.Root) with { Models = new Dictionary<string, string>() });

        var say = await world.RunAsync("desk", "say", world.Key, "hello");
        var turn = await world.RunAsync("desk", "turn", world.Key);

        Assert.Equal((Program.SetupFailed, Program.SetupFailed), (say.ExitCode, turn.ExitCode));
        Assert.Contains("names no model", say.Output);
        Assert.DoesNotContain("Unhandled exception", say.Output + turn.Output);
        Assert.Empty(world.Log);
    }
}
