using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

public class PlanLogReadTests
{
    private static readonly Address Plan = SimulatedFeeds.Plan;

    private static readonly Workflow Flow = new() { Id = "w", Steps = [new Step { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] }] };

    /// <summary>A task of the plan, dispatched in its log, and written to stand escalated with <paramref name="lines"/> more after.</summary>
    private static void Task(SimulatedTestRepo repo, string id, string step, int lines = 0, bool escalated = true)
    {
        new PlanLog(repo.Root, Plan).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = id, Address = $"{Plan}-{id}", Steps = [step] });
        repo.Write($"docs/salon/tasks/{id}/workflow.json", SalonJson.Serialize(Flow));
        Log(repo, id, lines, escalated);
    }

    private static void Log(SimulatedTestRepo repo, string id, int lines, bool escalated = true)
    {
        List<TaskEvent> events =
        [
            new TaskStarted { TaskId = id, WorkflowId = Flow.Id, BaseCommit = "c", TaskBranch = $"salon/{id}", Models = SimulatedTestRepo.DefaultConfig.Models, Plan = Plan.ToString() },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c", Model = "model-b" },
        ];
        if (escalated)
        {
            events.Add(new Escalated { StepId = "implement", Reason = "It cannot go on." });
        }

        events.AddRange(Enumerable.Range(0, lines).Select(n => new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = $"line {n}" }));
        repo.Write(
            $"docs/salon/tasks/{id}/events.jsonl",
            string.Concat(events.Select((e, n) => SalonJson.SerializeEvent(e with { Seq = n + 1, At = DateTimeOffset.UnixEpoch.AddSeconds(n) }) + "\n")));
    }

    private static (FolderTaskFeed Feed, SimulatedTestRepo Repo) Fed(Action<SimulatedTestRepo> tasks)
    {
        var repo = new SimulatedTestRepo();
        SimulatedFeeds.Approved(repo);
        tasks(repo);
        var feed = SimulatedFeeds.Feed(repo, repo.Source);
        feed.Refresh();
        return (feed, repo);
    }

    private static IReadOnlyList<(string, string, string)> Shown(FolderTaskFeed feed) =>
        [.. Assert.Single(feed.Plans).Plan.Escalations.Select(e => (e.Key, e.About, e.Text))];

    private static IReadOnlyList<(string, string, string)> Current(SimulatedTestRepo repo) =>
        [.. PlanEscalations.Current(repo.Source.ArchiveAt(repo.Root), new PlanLog(repo.Root, Plan).State(), null).Select(e => (e.Key, e.About, e.Text))];

    [Fact]
    public void A_new_line_in_one_plan_task_reads_no_other_plan_task_log()
    {
        var (feed, repo) = Fed(r =>
        {
            Task(r, "one", "a");
            Task(r, "two", "b");
        });
        using var _ = repo;
        Assert.Equal(2, feed.Reads.PlanTaskLogs);

        Log(repo, "one", lines: 1);
        feed.Refresh();

        Assert.Equal(3, feed.Reads.PlanTaskLogs);
        Assert.False(feed.Refresh());
        Assert.Equal(3, feed.Reads.PlanTaskLogs);
    }

    [Fact]
    public void The_escalations_after_a_new_line_equal_those_of_PlanEscalations_Current()
    {
        var (feed, repo) = Fed(r =>
        {
            Task(r, "one", "a");
            Task(r, "two", "b");
        });
        using var _ = repo;
        Assert.Equal(2, Shown(feed).Count);

        Log(repo, "two", lines: 3);
        feed.Refresh();

        Assert.Equal(Current(repo), Shown(feed));
    }

    [Fact]
    public void A_plan_task_log_replaced_by_another_is_read_again()
    {
        var (feed, repo) = Fed(r =>
        {
            Task(r, "one", "a", lines: 4);
            Task(r, "two", "b");
        });
        using var _ = repo;
        Assert.Equal(2, feed.Reads.PlanTaskLogs);

        Log(repo, "one", lines: 0, escalated: false);
        feed.Refresh();

        Assert.Equal(3, feed.Reads.PlanTaskLogs);
        Assert.Equal(Current(repo), Shown(feed));
        Assert.Single(Shown(feed));
    }
}
