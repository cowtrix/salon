using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>The unfinished tasks of a plan, found without opening the log of a task that has ended.</summary>
public sealed class RecordPlanTasksTests : IDisposable
{
    private readonly SimulatedTestRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    private void Task(string id, params TaskEvent[] events)
    {
        var folder = Path.Combine(_repo.TasksDirectory, id);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("direct")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        var seq = 1;
        log.Append(new TaskStarted
        {
            TaskId = id, WorkflowId = "direct", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Description = id, Steps = ["TST-PL-1a"], Seq = seq,
        });
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq });
        }
    }

    [Fact]
    public void Building_opens_no_ended_tasks_log_and_still_names_the_unfinished_task_that_builds_the_step()
    {
        Task("merged", new TaskFinished { Outcome = TaskOutcome.Approved }, new Merged { Into = "main", Commit = "2222222222" });
        Task("running");
        var records = TestEngine.Of<TaskRecordsFactory>(_repo.Source).For(_repo.Root);
        Assert.NotNull(records.Read("merged"));
        var ended = Path.Combine(_repo.TasksDirectory, "merged");
        var opened = EventStore.LogsOpened(ended);

        var building = PlanTasks.Building(_repo.Archive(), ["TST-PL-1a"]);

        Assert.Equal("TST-PL-1a is being built by running.", building);
        Assert.Equal(opened, EventStore.LogsOpened(ended));
    }
}
