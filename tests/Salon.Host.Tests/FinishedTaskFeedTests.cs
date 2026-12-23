using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>What the feed holds of a task that is finished: what lists show, and its log read again where one task is opened.</summary>
public class FinishedTaskFeedTests
{
    private static readonly Workflow Flow = new()
    {
        Id = "w",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author, Model = "strong", WriteScope = ["src/**"] },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["build"] },
        ],
    };

    /// <summary>A task with a transcript and a failed check, that ends as <paramref name="ending"/>, with <paramref name="more"/> lines after.</summary>
    private static void Task(SimulatedTestRepo repo, string id, TaskEvent? ending, int more = 0)
    {
        List<TaskEvent> events =
        [
            new TaskStarted { TaskId = id, WorkflowId = Flow.Id, BaseCommit = "c", TaskBranch = $"salon/{id}", Models = SimulatedTestRepo.DefaultConfig.Models },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c", Model = "model-b" },
            new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "I wrote it" },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "build" },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 4, ExitCode = 0, Output = "built" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 1000, OutputTokens = 100 },
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c", Model = "model-b" },
            new CheckResult { StepId = "check", Attempt = 1, Name = "build", ExitCode = 1, Output = "boom" },
        ];
        events.AddRange(Enumerable.Range(0, more).Select(n => new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = $"again {n}" }));
        if (ending is not null)
        {
            events.Add(ending);
        }

        repo.Write($"docs/salon/tasks/{id}/workflow.json", SalonJson.Serialize(Flow));
        repo.Write(
            $"docs/salon/tasks/{id}/events.jsonl",
            string.Concat(events.Select((e, n) => SalonJson.SerializeEvent(e with { Seq = n + 1, At = DateTimeOffset.UnixEpoch.AddSeconds(n) }) + "\n")));
    }

    private static readonly TaskEvent Merged = new Salon.Core.Merged { Into = "main", Commit = "abc" };

    private static readonly TaskEvent GivenUp = new Salon.Core.GivenUp { By = "me", Reason = "no" };

    private static FolderTaskFeed Fed(SimulatedTestRepo repo)
    {
        var feed = SimulatedFeeds.Feed(repo, repo.Source);
        feed.Open();
        return feed;
    }

    private static IEnumerable<AttemptView> Attempts(TaskView task) => task.Steps.SelectMany(s => s.Attempts);

    [Fact]
    public async Task A_merged_task_opened_after_a_refresh_shows_its_transcript_and_check_output_and_its_list_view_has_none()
    {
        using var repo = new SimulatedTestRepo();
        Task(repo, "one", Merged);
        var feed = Fed(repo);
        feed.Refresh();

        var listed = Assert.Single(feed.Tasks);
        Assert.All(Attempts(listed), a => Assert.Empty(a.Transcript));
        Assert.All(Attempts(listed).SelectMany(a => a.Checks), c => Assert.Empty(c.Output));
        Assert.All(Attempts(listed), a => Assert.Empty(a.CheckReports));
        var whole = await feed.WholeAsync(listed.Repository, "one");

        Assert.Contains(Attempts(whole!).SelectMany(a => a.Transcript), t => t.Text == "I wrote it");
        Assert.Equal("boom", Assert.Single(Attempts(whole!).SelectMany(a => a.Checks)).Output);
        Assert.Equal(listed.WeightedTokens, whole!.WeightedTokens);
        Assert.Equal(listed.EventCount, whole.EventCount);
    }

    [Fact]
    public async Task A_given_up_task_that_is_retried_shows_its_new_events_in_the_list_and_in_the_whole_task()
    {
        using var repo = new SimulatedTestRepo();
        Task(repo, "one", GivenUp);
        var feed = Fed(repo);
        var before = Assert.Single(feed.Tasks).EventCount;

        Task(repo, "one", null, more: 3);
        Assert.True(feed.Refresh());

        var listed = Assert.Single(feed.Tasks);
        Assert.Equal(before + 2, listed.EventCount);
        var whole = await feed.WholeAsync(listed.Repository, "one");
        Assert.Contains(Attempts(whole!).SelectMany(a => a.Transcript), t => t.Text == "again 2");
    }

    [Fact]
    public void A_changed_model_weight_reaches_the_figures_of_a_merged_task()
    {
        using var repo = new SimulatedTestRepo();
        repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Weights = new Dictionary<string, double> { ["strong"] = 2 } });
        Task(repo, "one", Merged);
        var feed = Fed(repo);
        var before = Assert.Single(feed.Tasks).WeightedTokens;
        Assert.NotNull(before);

        repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Weights = new Dictionary<string, double> { ["strong"] = 10 } });
        feed.Refresh();

        var listed = Assert.Single(feed.Tasks);
        Assert.Equal(before * 5, listed.WeightedTokens);
        Assert.True(listed.Stripped);
    }

    [Fact]
    public void A_refresh_with_nothing_changed_opens_no_finished_task_log()
    {
        using var repo = new SimulatedTestRepo();
        Task(repo, "one", Merged);
        Task(repo, "two", GivenUp);
        var feed = Fed(repo);
        feed.Refresh();
        var opened = feed.Reads.LogOpens;

        Assert.False(feed.Refresh());

        Assert.Equal(opened, feed.Reads.LogOpens);
    }

    [Fact]
    public async Task The_desk_still_finds_the_failed_check_of_a_merged_task_in_the_whole_task()
    {
        using var repo = new SimulatedTestRepo();
        Task(repo, "one", Merged);
        var feed = Fed(repo);
        var listed = Assert.Single(feed.Tasks);

        var whole = await feed.WholeAsync(listed.Repository, "one");

        Assert.Contains("Check `build` failed", Desk.StepStatus(whole!, "check"));
    }

    [Fact]
    public void A_plan_reads_the_log_of_a_finished_task_itself_and_counts_it()
    {
        using var repo = new SimulatedTestRepo();
        SimulatedFeeds.Approved(repo);
        new PlanLog(repo.Root, SimulatedFeeds.Plan).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "one", Address = $"{SimulatedFeeds.Plan}-one", Steps = ["a"] });
        Task(repo, "one", Merged);

        var feed = Fed(repo);

        Assert.Equal(1, feed.Reads.PlanTaskLogs);
        Assert.Equal(2, feed.Reads.LogOpens);
    }
}
