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
        feed.Open();
        return (feed, repo);
    }

    private static IReadOnlyList<(string, string, string)> Shown(FolderTaskFeed feed) =>
        [.. Assert.Single(feed.Plans).Plan.Escalations.Select(e => (e.Key, e.About, e.Text))];

    private static IReadOnlyList<(string, string, string)> Current(SimulatedTestRepo repo) =>
        [.. PlanEscalations.Current(repo.Source.ArchiveAt(repo.Root), new PlanLog(repo.Root, Plan).State(), null).Select(e => (e.Key, e.About, e.Text))];

    private static readonly Address Second = new("TST", "PL", 2);

    private static readonly Address Unapproved = new("TST", "PL", 3);

    private static void Approve(SimulatedTestRepo repo, Address plan)
    {
        repo.Write($"docs/salon/plans/{plan}-more.md", SimulatedFeeds.PlanText);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
    }

    /// <summary>A log that is not an approval: its plan has a log and is not approved.</summary>
    private static void Logged(SimulatedTestRepo repo, Address plan) =>
        new PlanLog(repo.Root, plan).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "x", Address = $"{plan}-x", Steps = ["a"] });

    private static (FolderTaskFeed Feed, SimulatedTestRepo Repo) FedWithThreeLogs()
    {
        var repo = new SimulatedTestRepo();
        SimulatedFeeds.Approved(repo);
        Approve(repo, Second);
        Logged(repo, Unapproved);
        var feed = SimulatedFeeds.Feed(repo, repo.Source);
        feed.Open();
        return (feed, repo);
    }

    [Fact]
    public void A_refresh_with_no_plan_log_moved_opens_no_plan_log()
    {
        var (feed, repo) = FedWithThreeLogs();
        using var _ = repo;
        Assert.Equal(3, feed.Reads.PlanLogs);
        Assert.Equal([Plan, Second], feed.Plans.Select(p => p.Plan.Address));

        feed.Refresh();

        Assert.Equal(3, feed.Reads.PlanLogs);
        Assert.Equal([Plan, Second], feed.Plans.Select(p => p.Plan.Address));
    }

    [Fact]
    public void An_event_added_to_one_plan_log_opens_that_log_only_and_is_shown()
    {
        var (feed, repo) = FedWithThreeLogs();
        using var _ = repo;
        Assert.Empty(feed.Plans.Single(p => p.Plan.Address == Plan).Plan.Escalations);

        Task(repo, "one", "a");
        feed.Refresh();

        Assert.Equal(4, feed.Reads.PlanLogs);
        Assert.Single(feed.Plans.Single(p => p.Plan.Address == Plan).Plan.Escalations);
        Assert.Empty(feed.Plans.Single(p => p.Plan.Address == Second).Plan.Escalations);
    }

    [Fact]
    public void A_plan_that_was_not_approved_is_shown_once_its_log_records_an_approval()
    {
        var (feed, repo) = FedWithThreeLogs();
        using var _ = repo;
        repo.Write($"docs/salon/plans/{Unapproved}-more.md", SimulatedFeeds.PlanText);
        repo.Commit("A plan");

        PlanApprovals.Approve(repo.Root, repo.Source, Unapproved, 1000, ["src/**"], TimeProvider.System);
        feed.Refresh();

        Assert.Equal([Plan, Second, Unapproved], feed.Plans.Select(p => p.Plan.Address));
    }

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
        Assert.Equal(2, Shown(feed).Count);

        Log(repo, "one", lines: 1);
        feed.Refresh();

        Assert.Equal(3, feed.Reads.PlanTaskLogs);
        Assert.Equal(Current(repo), Shown(feed));
        Assert.False(feed.Refresh());
        Assert.Equal(3, feed.Reads.PlanTaskLogs);
    }

    [Fact]
    public void A_plan_whose_task_log_could_not_be_opened_once_shows_its_escalations_later_with_nothing_moved()
    {
        FileStream? held = null;
        // A task at every step that could start: a plan with a step next is read whole again whatever it holds.
        var (feed, repo) = Fed(r =>
        {
            Task(r, "one", "a");
            Task(r, "two", "b");
            held = new FileStream(Path.Combine(r.TasksDirectory, "one", "events.jsonl"), FileMode.Open, FileAccess.Read, FileShare.None);
        });
        using var _ = repo;
        using (held)
        {
            Assert.False(Assert.Single(feed.Plans).Plan.EscalationsRead);
        }

        Until.True(() => { feed.Refresh(); return Shown(feed).Count == 2; }, "both escalations to be read");
        Assert.True(Assert.Single(feed.Plans).Plan.EscalationsRead);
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
