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

    // Longer than any list shows.
    private static readonly string Asked = $"{new string('d', 300)}, and test it.";

    /// <summary>A task with a transcript and a failed check, that ends as <paramref name="ending"/>, with <paramref name="then"/> appended after.</summary>
    private static void Task(SimulatedTestRepo repo, string id, TaskEvent? ending, params TaskEvent[] then)
    {
        List<TaskEvent> events =
        [
            new TaskStarted { TaskId = id, WorkflowId = Flow.Id, BaseCommit = "c", TaskBranch = $"salon/{id}", Models = SimulatedTestRepo.DefaultConfig.Models, Description = Asked },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c", Model = "model-b" },
            new AgentOutput { StepId = "implement", Attempt = 1, Kind = "text", Text = "I wrote it" },
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "build" },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 4, ExitCode = 0, Output = "built" },
            new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 1000, OutputTokens = 100 },
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c", Model = "model-b" },
            new CheckResult { StepId = "check", Attempt = 1, Name = "build", ExitCode = 1, Output = "boom" },
        ];
        if (ending is not null)
        {
            events.Add(ending);
        }

        events.AddRange(then);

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
    public async Task A_merged_task_opened_shows_the_words_its_list_view_leaves_out_or_cuts()
    {
        using var repo = new SimulatedTestRepo();
        Task(
            repo, "one",
            new ReportSent { StepId = "implement", Attempt = 1, Findings = [new Finding(FindingKind.FollowUp, "The docs", "They are old.")] },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Result = "All done." },
            Merged);
        var feed = Fed(repo);

        var listed = Assert.Single(feed.Tasks);
        var whole = (await feed.WholeAsync(listed.Repository, "one"))!;

        var cut = Attempts(listed).Single(a => a.Report is not null);
        Assert.Empty(cut.Result);
        Assert.Equal(new Finding(FindingKind.FollowUp, "", ""), Assert.Single(cut.Report!));
        Assert.EndsWith("…", listed.Description);
        var shown = Attempts(whole).Single(a => a.Report is not null);
        Assert.Equal("All done.", shown.Result);
        Assert.Equal("They are old.", Assert.Single(shown.Report!).Detail);
        Assert.Equal(Asked, whole.Description);
    }

    [Fact]
    public void A_line_written_after_a_record_was_shared_is_seen_at_the_next_look_by_those_who_keep_what_they_read()
    {
        using var repo = new SimulatedTestRepo();
        Task(repo, "one", new TaskFinished { Outcome = TaskOutcome.Approved }, Merged);
        // Writes the record.
        var written = Assert.Single(Fed(repo).Tasks).EventCount;
        var folder = Path.Combine(repo.TasksDirectory, "one");
        var plan = PlanState.Initial with { Tasks = [new PlanTask("one", "", ["a"])] };
        var spending = new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, null, null, null) { Remembers = true };
        var unfinished = new UnfinishedTasks();
        var used = new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, null, null, null).Plan(SimulatedFeeds.Plan, plan).Used;

        using (TaskListing.Open(sharingRecords: true))
        {
            Assert.NotNull(TaskRecords.KeptIn(folder));
            var log = new EventStore(Path.Combine(folder, "events.jsonl"));
            log.Append(new MergeReopened { Seq = written + 1 });
            log.Append(new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 1000, OutputTokens = 100, Seq = written + 2 });

            // Both still have the record as it was shared.
            Assert.Empty(unfinished.Read(repo.Archive()));
            Assert.Equal(used, spending.Plan(SimulatedFeeds.Plan, plan).Used);
        }

        Assert.Equal("one", Assert.Single(unfinished.Read(repo.Archive())).Name);
        Assert.Equal(2 * used, spending.Plan(SimulatedFeeds.Plan, plan).Used);
    }

    [Fact]
    public void A_line_written_between_a_refresh_reading_a_task_and_its_plan_reaches_the_plan_at_the_next_refresh()
    {
        using var repo = new SimulatedTestRepo();
        SimulatedFeeds.Approved(repo);
        new PlanLog(repo.Root, SimulatedFeeds.Plan).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "one", Address = $"{SimulatedFeeds.Plan}-one", Steps = ["a"] });
        Task(repo, "one", GivenUp);
        // Writes the record.
        var first = Fed(repo);
        var written = Assert.Single(first.Tasks).EventCount;
        var used = Assert.Single(first.Plans).Plan.Spent!.Used;

        var folder = Path.Combine(repo.TasksDirectory, "one");
        var opened = TaskRecords.Opened(folder);
        var appended = false;
        void Calling(string call)
        {
            // The first question of the repository after the task's record has been read: the plan's, not yet counted.
            if (appended || TaskRecords.Opened(folder) == opened)
            {
                return;
            }

            appended = true;
            var log = new EventStore(Path.Combine(folder, "events.jsonl"));
            log.Append(new Retried { StepId = "implement", From = "implement", Seq = written + 1 });
            log.Append(new UsageReported { StepId = "implement", Attempt = 1, InputTokens = 1000, OutputTokens = 100, Seq = written + 2 });
            log.Append(new Escalated { StepId = "implement", Reason = "It broke.", Seq = written + 3 });
        }

        var feed = SimulatedFeeds.Feed(repo, CountingSource.Over(repo.Source, [], Calling));
        feed.Open();

        Assert.True(appended);
        var before = Assert.Single(feed.Plans).Plan;
        Assert.Equal(used, before.Spent!.Used);
        Assert.DoesNotContain(before.Escalations, e => e.TaskId == "one");
        feed.Refresh();

        var after = Assert.Single(feed.Plans).Plan;
        Assert.Equal(2 * used, after.Spent!.Used);
        Assert.Single(after.Escalations, e => e.TaskId == "one");
    }

    [Fact]
    public async Task A_given_up_task_that_is_retried_shows_its_new_events_in_the_list_and_in_the_whole_task()
    {
        using var repo = new SimulatedTestRepo();
        Task(repo, "one", GivenUp);
        var feed = Fed(repo);
        var before = Assert.Single(feed.Tasks).EventCount;

        // As salon appends, which removes the task's record.
        var log = new EventStore(Path.Combine(repo.TasksDirectory, "one", "events.jsonl"));
        log.Append(new Retried { StepId = "implement", From = "implement", Seq = before + 1 });
        log.Append(new StepStarted { StepId = "implement", Attempt = 2, BaseCommit = "c", Model = "model-b", Seq = before + 2 });
        log.Append(new AgentOutput { StepId = "implement", Attempt = 2, Kind = "text", Text = "second go", Seq = before + 3 });
        Assert.True(feed.Refresh());

        var listed = Assert.Single(feed.Tasks);
        Assert.Equal(before + 3, listed.EventCount);
        var whole = await feed.WholeAsync(listed.Repository, "one");
        Assert.Contains(Attempts(whole!).SelectMany(a => a.Transcript), t => t.Text == "second go");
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
