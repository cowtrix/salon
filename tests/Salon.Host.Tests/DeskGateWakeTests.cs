using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The server has a Desk take a turn when a task it dispatched waits at a gate that goes to it, once.</summary>
public class DeskGateWakeTests : IDisposable
{
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "gatewake-" + Guid.NewGuid().ToString("N")[..12]);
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

    private async Task<DeskFeed> Feed(string dispatchedBy)
    {
        _list.Add(_repo, "one");
        var direct = Templates.Load("direct");
        var workflow = direct with
        {
            Steps = [.. direct.Steps.Take(3), new Step { Id = "look", Kind = StepKind.HumanGate, GoesTo = GateTo.Desk }, .. direct.Steps.Skip(3)],
        };
        await _repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(workflow, new TaskOptions { TaskId = "t", DispatchedBy = dispatchedBy });
        var tasks = _repo.Source.FeedOf(_list);
        // One refresh waits only SeekPatience for the look, which a loaded machine can outlast, and nothing here
        // reads the tasks again: a task not read now would never wake the Desk.
        Until.True(() => { tasks.Refresh(); return tasks.Find("one", "t") is not null; }, "the task to be read");
        return new DeskFeed(tasks, _data, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(_repo.Source), key => { lock (_woken) { _woken.Add(key); } return Task.CompletedTask; });
    }

    [Fact]
    public async Task A_desk_task_at_a_desk_gate_wakes_it_once_and_the_gate_still_waits_on_the_user()
    {
        var feed = await Feed(Desk.Dispatcher);
        Until.True(() => { lock (_woken) { return _woken.Count >= 1; } }, "the Desk to be woken");

        feed.Refresh();
        feed.Refresh();
        await Task.Delay(200);

        Assert.Equal(["one"], _woken);
        Assert.Contains(feed.World.Nodes, n => n.State == NodeState.AwaitingHuman);
    }

    [Fact]
    public async Task A_task_the_user_started_at_a_desk_gate_wakes_nothing()
    {
        var feed = await Feed("");

        feed.Refresh();
        await Task.Delay(200);

        Assert.Empty(_woken);
    }
}
