using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Engine.Tests;

/// <summary>Who gives a conversation a turn, what is told first, and when salon's reports are written.</summary>
[Trait("Tier", "process")]
public sealed class DeskTurnRulesTests : IDisposable
{
    private readonly TempFolder _root = new();

    private ConversationSettings Settings => new(Path.Combine(_root.Path, "conversation"), _root.Path, "model-a", "You are the desk.");

    private FakeProvider Fake(params FakeReply[] replies) => new(new FakeScript { Sessions = Path.Combine(_root.Path, "sessions"), Replies = [.. replies] });

    private IReadOnlyList<TaskEvent> Log() => new EventStore(Path.Combine(Settings.Directory, ConversationHost.LogFile)).ReadAll();

    public void Dispose() => _root.Dispose();

    [Fact]
    public async Task Only_salons_lines_pending_give_no_turn_and_write_nothing_until_the_person_speaks_and_then_come_first()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);
        host.Say(Settings, ConversationState.Salon, "the build is red");
        var before = Log().Count;

        Assert.False(await host.RunTurnAsync(Settings));

        Assert.Equal(before, Log().Count);
        Assert.Empty(provider.Turns);
        Assert.False(ConversationHost.Read(Settings.Directory).Asked);

        host.Say(Settings, ConversationState.Human, "what now?");
        Assert.True(await host.RunTurnAsync(Settings));

        var message = Assert.Single(provider.Turns).Message;
        Assert.EndsWith("[Salon]\n  the build is red\n\n[The user]\n  what now?\n", message);
        Assert.Empty(ConversationHost.Read(Settings.Directory).Pending);
    }

    [Fact]
    public async Task A_salon_line_said_after_the_person_still_comes_before_what_the_person_said()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);
        host.Say(Settings, ConversationState.Human, "one");
        host.Say(Settings, ConversationState.Human, "two");
        host.Say(Settings, ConversationState.Salon, "late news");

        await host.RunTurnAsync(Settings);

        var message = Assert.Single(provider.Turns).Message;
        Assert.True(message.IndexOf("late news", StringComparison.Ordinal) < message.IndexOf("one", StringComparison.Ordinal));
        Assert.True(message.IndexOf("one", StringComparison.Ordinal) < message.IndexOf("two", StringComparison.Ordinal));
    }

    [Fact]
    public async Task First_runs_once_with_the_turn_held_and_before_the_turn_starts_and_what_it_says_is_told_in_that_turn()
    {
        var provider = Fake();
        var host = new ConversationHost(provider);
        host.Say(Settings, ConversationState.Human, "hello");
        var calls = 0;
        SetupError? whileHeld = null;
        var startedBefore = true;

        await host.RunTurnAsync(Settings, first: () =>
        {
            calls++;
            startedBefore = Log().OfType<TurnStarted>().Any();
            try
            {
                TaskLock.Take(Settings.Directory, "conversation").Dispose();
            }
            catch (SalonSetupException e)
            {
                whileHeld = e.Error;
            }

            host.Say(Settings, ConversationState.Salon, "told first");
        });

        Assert.Equal(1, calls);
        Assert.False(startedBefore);
        Assert.Equal(SetupError.TaskBusy, whileHeld);
        Assert.Contains("[Salon]\n  told first\n\n[The user]\n  hello\n", Assert.Single(provider.Turns).Message);
    }

    [Fact]
    public async Task First_does_not_run_when_nothing_from_the_person_is_pending_or_when_the_turn_is_held_by_another()
    {
        var host = new ConversationHost(Fake());
        var calls = 0;
        host.Say(Settings, ConversationState.Salon, "only salon");

        Assert.False(await host.RunTurnAsync(Settings, first: () => calls++));

        host.Say(Settings, ConversationState.Human, "hello");
        using (TaskLock.Take(Settings.Directory, "conversation"))
        {
            await Assert.ThrowsAsync<SalonSetupException>(() => host.RunTurnAsync(Settings, first: () => calls++));
        }

        Assert.Equal(0, calls);
    }

    [Fact]
    public async Task Several_turns_taken_at_once_run_first_once_between_them_and_a_report_is_not_written_twice()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);
        await desk.Repo.Driver(new FakeProvider(Script(Passing))).DecideAsync("t", approve: true);
        using var sessions = new TempFolder();
        var provider = new FakeProvider(new FakeScript { Sessions = sessions.Path });
        desk.Host.Say(desk.Room.Settings, ConversationState.Human, "one");

        var runs = Enumerable.Range(0, 6).Select(_ => Task.Run(async () =>
        {
            try
            {
                var host = new ConversationHost(provider);
                return await host.RunTurnAsync(desk.Room.Settings, first: () => desk.Room.ReportTasks(host));
            }
            catch (SalonSetupException e) when (e.Error == SetupError.TaskBusy)
            {
                return false;
            }
        })).ToList();
        await Task.WhenAll(runs);

        Assert.Single(desk.Log.OfType<TaskReported>());
        Assert.Single(desk.State.Lines, l => l.Text.StartsWith("Task `TST-TK-1`", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_turn_with_nothing_from_the_person_writes_no_report_for_a_task_that_finished()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);
        await desk.Repo.Driver(new FakeProvider(Script(Passing))).DecideAsync("t", approve: true);
        using var sessions = new TempFolder();
        var provider = new FakeProvider(new FakeScript { Sessions = sessions.Path });
        var host = new ConversationHost(provider);

        var turned = await host.RunTurnAsync(desk.Room.Settings, first: () => desk.Room.ReportTasks(host));

        Assert.False(turned);
        Assert.Empty(desk.Log);
        Assert.Empty(provider.Turns);
    }

    [Fact]
    public async Task A_report_is_told_with_the_next_thing_the_person_says_and_before_it_and_only_then()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);
        await desk.Repo.Driver(new FakeProvider(Script(Passing))).DecideAsync("t", approve: true);
        using var sessions = new TempFolder();
        var provider = new FakeProvider(new FakeScript { Sessions = sessions.Path });
        var host = new ConversationHost(provider);
        desk.Host.Say(desk.Room.Settings, ConversationState.Human, "and now?");

        await host.RunTurnAsync(desk.Room.Settings, first: () => desk.Room.ReportTasks(host));

        var message = Assert.Single(provider.Turns).Message;
        Assert.True(message.IndexOf("Task `TST-TK-1`: approved, and merged into `main`.", StringComparison.Ordinal) is >= 0 and var at && at < message.IndexOf("and now?", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_task_that_escalates_is_retried_and_escalates_again_is_told_twice_and_not_again_without_a_change()
    {
        using var desk = new DeskFixture();
        var driver = desk.Repo.Driver(new FakeProvider(Script(DeskFixture.Breaks)));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", DispatchedBy = Desk.Dispatcher });
        desk.Room.ReportTasks(desk.Host);
        desk.Room.ReportTasks(desk.Host);
        Assert.Single(desk.State.Reported);

        await driver.RetryAsync("t");
        desk.Room.ReportTasks(desk.Host);
        desk.Room.ReportTasks(desk.Host);
        desk.Room.ReportTasks(new ConversationHost());

        var reported = desk.Log.OfType<TaskReported>().ToList();
        Assert.Equal(2, reported.Count);
        Assert.All(reported, r => Assert.Equal("escalated", r.Standing));
        Assert.Equal(2, reported.Select(r => r.Attempts).Distinct().Count());
        Assert.Equal(2, desk.State.Reported.Count);
        Assert.Equal(2, desk.State.Lines.Count(l => l.Text.StartsWith("Task `TST-TK-1`: escalated", StringComparison.Ordinal)));
    }

    public static TheoryData<string> BadNames => new()
    {
        "‮evil",
        "evil‮",
        "⠀",
        "⠀⠀",
        "a  b",
        "a  b",
        "a 　b",
        "a​b",
        "​",
    };

    [Theory]
    [MemberData(nameof(BadNames))]
    public async Task A_name_the_task_rule_refuses_is_refused_for_a_proposal_with_the_reason(string name)
    {
        using var desk = new DeskFixture();
        var reason = TaskNames.NameRefusal(name);
        Assert.NotNull(reason);

        var result = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(name: name));

        Assert.True(result.Refused);
        Assert.StartsWith("Refused: " + reason, result.Text);
        Assert.Empty(desk.State.Proposals);
        Assert.Equal(["TurnToolCall"], desk.Log.Select(e => e.GetType().Name));
    }

    [Theory]
    [InlineData("Fix the build")]
    [InlineData("שלום")]
    public async Task A_plain_name_is_taken_for_a_proposal(string name)
    {
        using var desk = new DeskFixture();

        var result = await desk.Result(Desk.ProposeTask, DeskFixture.Propose(name: name));

        Assert.False(result.Refused, result.Text);
        Assert.Equal(name, Assert.Single(desk.State.Proposals).Asked.Name);
    }

    [Fact]
    public async Task A_task_whose_log_has_a_bad_line_in_the_middle_is_left_out_and_the_rest_are_given()
    {
        using var desk = new DeskFixture();
        await desk.Start("good", Passing);
        await desk.Start("bad", Passing);
        var path = Path.Combine(desk.Repo.TasksDirectory, "bad", "events.jsonl");
        var lines = File.ReadAllLines(path).ToList();
        Assert.True(lines.Count > 2);
        lines.Insert(1, "{ this is not an event");
        File.WriteAllLines(path, lines);

        Assert.Equal(["good"], desk.Room.Tasks().Select(t => t.TaskId));
        Assert.Equal(["good"], desk.Room.Listed().Select(t => t.TaskId));
    }
}

/// <summary>What the Desk is shown of tasks the person has archived.</summary>
[Trait("Tier", "process")]
public class DeskArchivedTests
{
    private static void Archive(DeskFixture desk, string taskId) =>
        new ArchivedTasks(desk.Data).Set(new TaskArchive(desk.Repo.Root).Root, taskId, true);

    [Fact]
    public async Task List_tasks_leaves_out_an_archived_task_and_task_status_still_opens_it()
    {
        using var desk = new DeskFixture();
        await desk.Start("kept", Passing, description: "stays");
        await desk.Start("gone", Passing, description: "archived");
        Archive(desk, "gone");

        var list = await desk.Call(Desk.ListTasks);
        var status = await desk.Result(Desk.TaskStatus, "gone");
        var kept = await desk.Result(Desk.TaskStatus, "kept");

        Assert.Contains("`TST-TK-1`", list);
        Assert.DoesNotContain("gone", list);
        Assert.EndsWith("\n1 more archived by the person and not listed. `task_status` still opens one by its id.", list);
        Assert.False(status.Refused);
        Assert.StartsWith("Task `TST-TK-2`", status.Text);
        Assert.Contains("\nThe person has archived it: it is off the page and out of your list.\n", status.Text);
        Assert.False(kept.Refused);
        Assert.DoesNotContain("archived it", kept.Text);
        Assert.True((await desk.Result(Desk.TaskStatus, "never")).Refused);
        Assert.Equal(["kept"], desk.Room.Listed().Select(t => t.TaskId));
        Assert.Equal(2, desk.Room.Tasks().Count);
    }

    [Fact]
    public async Task When_every_task_is_archived_list_tasks_says_there_are_none()
    {
        using var desk = new DeskFixture();
        await desk.Start("gone", Passing);
        Archive(desk, "gone");

        Assert.Equal("This repository has no tasks.\n1 more archived by the person and not listed. `task_status` still opens one by its id.", await desk.Call(Desk.ListTasks));
    }

    [Fact]
    public async Task An_archived_task_the_desk_dispatched_is_still_reported()
    {
        using var desk = new DeskFixture();
        await desk.Start("gone", Passing);
        await desk.Repo.Driver(new FakeProvider(Script(Passing))).DecideAsync("gone", approve: true);
        Archive(desk, "gone");

        desk.Room.ReportTasks(desk.Host);

        Assert.Equal([("gone", "approved, and merged into `main`")], desk.State.Reported.Select(r => (r.TaskId, r.Standing)));
    }

    [Fact]
    public async Task A_task_of_the_same_id_in_another_repository_is_not_taken_as_archived()
    {
        using var desk = new DeskFixture();
        await desk.Start("t", Passing);
        new ArchivedTasks(desk.Data).Set(Path.Combine(desk.Data, "elsewhere"), "t", true);

        Assert.Equal(["t"], desk.Room.Listed().Select(t => t.TaskId));
    }
}
