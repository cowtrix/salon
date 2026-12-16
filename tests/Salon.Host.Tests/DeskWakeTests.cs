using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The server has a Desk take a turn when a task it dispatched escalates, once, and never while a turn is open.</summary>
public class DeskWakeTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "wake-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly SimulatedTestRepo _repo = new();
    private readonly ChangingList _list = new();
    private readonly List<string> _woken = [];

    public void Dispose()
    {
        _repo.Dispose();
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private async Task<DeskFeed> Feed(string taskId, string dispatchedBy)
    {
        _list.Add(_repo, "one");
        await _repo.DriverWithChecks(new FakeProvider(Script(Passing with { Throw = "boom" })))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = taskId, DispatchedBy = dispatchedBy });
        var tasks = _repo.Source.FeedOf(_list);
        // One refresh waits only SeekPatience for the look, which a loaded machine can outlast, and nothing here
        // reads the tasks again: a task not read now would never wake the Desk.
        Until.True(() => { tasks.Refresh(); return tasks.Find("one", taskId) is not null; }, "the task to be read");
        return new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source), key => { lock (_woken) { _woken.Add(key); } return Task.CompletedTask; });
    }

    private void WaitForWake(int count) => Until.True(() => { lock (_woken) { return _woken.Count >= count; } }, "the Desk to be woken");

    [Fact]
    public async Task An_escalated_task_the_desk_dispatched_wakes_it_once_however_often_the_feed_reads()
    {
        var feed = await Feed("t", Desk.Dispatcher);
        WaitForWake(1);

        feed.Refresh();
        feed.Refresh();
        await Task.Delay(200);

        Assert.Equal(["one"], _woken);
    }

    [Fact]
    public async Task An_escalated_task_the_human_started_wakes_nothing()
    {
        var feed = await Feed("t", "");

        feed.Refresh();
        await Task.Delay(200);

        Assert.Empty(_woken);
    }

    [Fact]
    public async Task An_escalation_during_an_open_turn_wakes_the_desk_when_the_turn_ends()
    {
        var folder = DeskRoom.Folder(_data, "one");
        var store = new EventStore(Path.Combine(folder, ConversationHost.LogFile));
        Directory.CreateDirectory(folder);
        store.Append(new Said { From = ConversationState.Human, Text = "hi", Seq = 1, At = DateTimeOffset.UnixEpoch });
        store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, UpTo = 1, Seq = 2, At = DateTimeOffset.UnixEpoch });
        var feed = await Feed("t", Desk.Dispatcher);
        await Task.Delay(200);
        Assert.Empty(_woken);

        store.Append(new TurnFinished { Turn = 1, Succeeded = true, Seq = 3, At = DateTimeOffset.UnixEpoch });
        feed.Refresh();
        WaitForWake(1);

        Assert.Equal(["one"], _woken);
    }
}
