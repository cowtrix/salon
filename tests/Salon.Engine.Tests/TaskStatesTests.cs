using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public sealed class TaskStatesTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    [Fact]
    public void A_kept_state_holds_what_a_check_came_to_and_none_of_what_it_said()
    {
        var states = TestEngine.TaskStates(_repo.Root, _repo.Source);
        Record("t", Failed(1, "build"));
        var first = states.Read("t")!.Checks["build"];
        Record("t", Failed(2, "test"));
        var added = states.Read("t")!.Checks["test"];

        Assert.All([first, added], check =>
        {
            Assert.Equal("", check.Output);
            Assert.Equal(("", ""), (check.Rerun!.First, check.Rerun.Second));
            Assert.Equal((7, "abcdef1", "it broke off"), (check.ExitCode, check.Commit, check.Rerun.Fault));
            Assert.Equal(["One"], check.Rerun.Tests);
        });
    }

    [Fact]
    public async Task Several_threads_asking_at_once_are_each_answered_right()
    {
        var ids = Enumerable.Range(0, 200).Select(n => $"t{n}").ToList();
        foreach (var (id, n) in ids.Select((id, n) => (id, n)))
        {
            Record(id, Failed(1, "build") with { Attempt = n });
        }

        var states = TestEngine.TaskStates(_repo.Root, _repo.Source);
        using var together = new Barrier(8);

        var answers = await Task.WhenAll(Enumerable.Range(0, together.ParticipantCount).Select(_ => Task.Factory.StartNew(
            () =>
            {
                together.SignalAndWait();
                return ids.Select(id => states.Read(id)?.Checks["build"].Attempt).ToList();
            },
            TaskCreationOptions.LongRunning)));

        Assert.All(answers, answer => Assert.Equal(Enumerable.Range(0, ids.Count).Select(n => (int?)n), answer));
    }

    private static CheckResult Failed(long seq, string name) => new()
    {
        Seq = seq,
        At = DateTimeOffset.UnixEpoch,
        StepId = "check",
        Attempt = 1,
        Name = name,
        ExitCode = 7,
        Commit = "abcdef1",
        Output = "a long log",
        Rerun = new CheckRerun { Check = name, Fault = "it broke off", Tests = ["One"], First = "what the first run said", Second = "and the second" },
    };

    private void Record(string id, TaskEvent e)
    {
        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        new EventStore(Path.Combine(folder, "events.jsonl")).Append(e);
    }
}
