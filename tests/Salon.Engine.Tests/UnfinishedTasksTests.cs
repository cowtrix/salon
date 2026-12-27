using Salon.Core;

namespace Salon.Engine.Tests;

/// <summary>The unfinished tasks as one reader of them sees them from one read to the next.</summary>
public sealed class UnfinishedTasksTests : IDisposable
{
    private const string Id = "20261226-1000-alpha";
    private const string LogPath = $"docs/salon/tasks/{Id}/events.jsonl";

    private static readonly string Started = Line(
        new TaskStarted { TaskId = Id, WorkflowId = "direct", BaseCommit = "1111111111", TaskBranch = "sal/x", Seq = 1 });

    private static readonly string Finished = Started + Line(new TaskFinished { Outcome = TaskOutcome.Approved, Seq = 2 });

    private readonly SimulatedWorld _world = new(new Dictionary<string, string>
    {
        [$"docs/salon/tasks/{Id}/workflow.json"] = "{}",
        [LogPath] = Finished,
    });

    private readonly UnfinishedTasks _tasks = new();

    public void Dispose() => _world.Dispose();

    private static string Line(TaskEvent e) => SalonJson.SerializeEvent(e) + "\n";

    private string Log => Path.Combine(_world.Root, LogPath);

    private TaskArchive Archive() => new(_world.Root, _world.Source);

    private IEnumerable<string> Read(UnfinishedTasks? tasks = null) => (tasks ?? _tasks).Read(Archive()).Select(task => task.Name);

    [Fact]
    public void A_finished_task_that_another_process_reopens_is_read_again()
    {
        Assert.Empty(Read());

        File.AppendAllText(Log, Line(new MergeReopened { Seq = 3 }));

        Assert.Equal([Id], Read());
    }

    [Fact]
    public void A_finished_task_whose_log_has_not_moved_is_not_opened_again()
    {
        Assert.Empty(Read());
        var written = File.GetLastWriteTimeUtc(Log);

        // A log of the same length and time that would read as unfinished: blank lines are passed over.
        File.WriteAllText(Log, Started.PadRight(Finished.Length, '\n'));
        File.SetLastWriteTimeUtc(Log, written);

        Assert.Empty(Read());
        Assert.Equal([Id], Read(new UnfinishedTasks()));
    }

    [Fact]
    public void A_finished_task_whose_log_is_written_again_at_the_same_length_is_read_again()
    {
        Assert.Empty(Read());
        var written = File.GetLastWriteTimeUtc(Log);

        File.WriteAllText(Log, Started.PadRight(Finished.Length, '\n'));
        File.SetLastWriteTimeUtc(Log, written.AddSeconds(5));

        Assert.Equal([Id], Read());
    }
}
