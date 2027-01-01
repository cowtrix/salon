using System.Text.Json;
using Microsoft.Extensions.Logging.Abstractions;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>A feed of one repository, asked without naming it.</summary>
internal static class OneRepository
{
    public static string Key(this TestRepo repo) => RepositoryList.KeyFor(Path.GetFileName(repo.Root), []);

    /// <summary>
    /// Reads until a repository has been opened and its tasks and plans are held. One refresh waits only SeekPatience
    /// for the look, which a loaded machine can outlast. Stops at the first reading of the opened repository, so that
    /// the feed's counts of what it read are those of one reading. Returns whether any of the readings found a change.
    /// For a feed that nothing else is reading at the same time.
    /// </summary>
    public static bool Open(this FolderTaskFeed feed)
    {
        var changed = false;
        Until.True(
            () =>
            {
                changed |= feed.Refresh();
                // Only an opened repository's icon is timed.
                return feed.LastTimes.Icon > TimeSpan.Zero;
            },
            "the repository to be opened");
        return changed;
    }

    public static string Only(this ITaskFeed feed) => feed.Repositories.Single().Key;

    public static TaskView? Find(this FolderTaskFeed feed, string taskId) => feed.Find(feed.Only(), taskId);

    public static Task<string?> ChangeAsync(this FolderTaskFeed feed, string taskId) => feed.ChangeAsync(feed.Only(), taskId);

    public static Task<ChangeSize?> ChangeSizeAsync(this FolderTaskFeed feed, string taskId) => feed.ChangeSizeAsync(feed.Only(), taskId);

    public static Task<string?> RecordAsync(this FolderTaskFeed feed, string taskId, string fileName) => feed.RecordAsync(feed.Only(), taskId, fileName);
}

public class FolderTaskFeedTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static Workflow Reviewed => Templates.Load("reviewed");

    private static FixedRepositories Listed(SimulatedTestRepo repo) => new(new ListedRepository(repo.Key(), repo.Root));

    private static FolderTaskFeed Feed(SimulatedTestRepo repo, Microsoft.Extensions.Logging.ILogger<FolderTaskFeed>? logger = null) =>
        repo.Source.FeedOf(Listed(repo), logger: logger);

    private static string LogPath(SimulatedTestRepo repo, string taskId) => Path.Combine(repo.TasksDirectory, taskId, "events.jsonl");

    private static string Json(TaskView view) => JsonSerializer.Serialize(view);

    private static TaskView Rebuilt(SimulatedTestRepo repo, string taskId, Workflow workflow) => TaskView.Build(taskId, workflow, repo.Events(taskId), ConfigLoader.Load(repo.Root), ConfigLoader.Load(repo.Root)) with { Repository = repo.Key() };

    private static void Weigh(SimulatedTestRepo repo, SalonConfig config, double weight) =>
        repo.WriteConfig(config with { Weights = config.Models.Keys.ToDictionary(level => level, _ => weight) });

    [Fact]
    public async Task A_raise_of_the_budget_that_is_kept_shows_at_the_next_look()
    {
        using var repo = new SimulatedTestRepo();
        var task = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "r", Budget = 1000 });
        var feed = Feed(repo);
        feed.Open();
        Assert.Equal(1000, feed.Find("r")!.Budget);

        new KeptReplies(task.TaskDirectory).Keep(new BudgetAdded { Tokens = 500, By = "sean", KeptAs = "a" });

        Assert.True(feed.Refresh());
        Assert.Equal(1500, feed.Find("r")!.Budget);
        Assert.Equal(500, feed.Find("r")!.BudgetNotRecorded);
    }

    [Fact]
    public async Task A_changed_weight_changes_a_tasks_view_with_nothing_else_changed()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing with { InputTokens = 100 }))).StartAsync(Direct, new TaskOptions { TaskId = "r" });
        var config = ConfigLoader.Load(repo.Root);
        var feed = Feed(repo);
        feed.Open();
        Assert.Equal(100, feed.Find("r")!.WeightedTokens);
        Assert.False(feed.Refresh());

        Weigh(repo, config, 2.5);

        Assert.True(feed.Refresh());
        Assert.Equal(250, feed.Find("r")!.WeightedTokens);
        Assert.False(feed.Refresh());
    }

    [Fact]
    public async Task While_salon_json_cannot_be_read_a_view_gives_no_weighted_use_and_gives_it_again_once_it_reads()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing with { InputTokens = 100 }))).StartAsync(Direct, new TaskOptions { TaskId = "r" });
        var config = ConfigLoader.Load(repo.Root);
        var feed = Feed(repo);
        feed.Open();

        repo.Write(SalonConfig.RelativePath, "{ not json");

        Assert.True(feed.Refresh());
        var broken = feed.Find("r")!;
        Assert.Null(broken.WeightedTokens);
        Assert.Null(broken.WeightedByModel);
        Assert.All(broken.Steps, step => Assert.Null(step.WeightedTokens));
        Assert.Equal(100, broken.TokensByModel.Values.Sum());
        Assert.False(feed.Refresh());

        Weigh(repo, config, 3);

        Assert.True(feed.Refresh());
        Assert.Equal(300, feed.Find("r")!.WeightedTokens);
    }

    [Fact]
    public async Task A_task_asked_for_whole_has_the_transcript_and_the_checks_of_its_attempts_and_a_task_not_held_is_null()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Reviewed, new TaskOptions { TaskId = "r" });
        var feed = Feed(repo);
        feed.Open();

        var whole = await feed.WholeAsync(feed.Only(), "r");

        Assert.Equal(Json(feed.Find("r")!), Json(whole!));
        Assert.Contains(whole!.Steps.SelectMany(s => s.Attempts), a => a.Transcript.Count > 0 || a.Checks.Count > 0);
        Assert.Null(await feed.WholeAsync(feed.Only(), "nothing"));
    }

    [Fact]
    public async Task It_lists_the_tasks_of_the_repository_newest_first()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "z-oldest" });
        await repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(Direct, new TaskOptions { TaskId = "m-middle" });
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Reviewed, new TaskOptions { TaskId = "a-newest", Description = "the description" });
        repo.Write("docs/salon/tasks/20261124-by-hand/summary.md", "not a task");
        var feed = Feed(repo);

        Assert.Empty(feed.Tasks);
        Assert.True(feed.Open());

        var checkout = Salon.Engine.GateSources.CheckoutOf(Path.GetFullPath(repo.Root));
        Assert.Equal([new RepositoryView(repo.Key(), Path.GetFullPath(repo.Root)) { Checkout = checkout, Prefix = "TST" }], feed.Repositories);
        Assert.Equal(["a-newest", "m-middle", "z-oldest"], feed.Tasks.Select(r => r.TaskId));
        Assert.Equal([TaskOutcome.AwaitingGate, TaskOutcome.Escalated, TaskOutcome.AwaitingGate], feed.Tasks.Select(r => r.Outcome));
        Assert.Equal("the description", feed.Find("a-newest")!.Description);
        Assert.Equal(Json(Rebuilt(repo, "a-newest", Reviewed)), Json(feed.Find("a-newest")!));
        Assert.Null(feed.Find("20261124-by-hand"));
        Assert.Null(feed.Find("nothing"));
    }

    [Fact]
    public void A_repository_is_given_with_its_own_icon_when_it_has_one()
    {
        using var plain = new SimulatedTestRepo();
        using var pictured = new SimulatedTestRepo();
        pictured.Write("docs/salon/icon.png", "png");
        // Each is a simulation of its own, so each folder is opened by the one that holds it.
        var feed = new FolderTaskFeed(new FixedRepositories([new("plain", plain.Root), new("pictured", pictured.Root)]), NullLogger<FolderTaskFeed>.Instance,
            open: path => (path == plain.Root ? plain : pictured).Source.ArchiveAt(path), sourceControl: plain.Source,
            outside: TestEngine.Of<OutsideMet>(plain.Source), activity: TestEngine.Of<PlanActivityReading>(plain.Source), time: TimeProvider.System, dataFolder: null,
            spending: TestEngine.Of<SpendingLimitFactory>(plain.Source), pauses: data => new PauseFile(data), queues: data => new MergeQueueFile(data), readers: TestEngine.Of<ReadingRepositoryFactory>(plain.Source), records: TestEngine.Of<TaskRecordsFactory>(plain.Source), isRepository: Directory.Exists);

        Until.True(() => { feed.Refresh(); return feed.Repositories[1].Icon is not null; }, "the icon to be read");

        Assert.Null(feed.Repositories[0].Icon);
        Assert.Equal($"data:image/png;base64,{Convert.ToBase64String("png"u8)}", feed.Repositories[1].Icon);
    }

    [Fact]
    public void An_icon_added_changed_or_taken_away_shows_at_the_next_look_with_nothing_else_changed()
    {
        using var repo = new SimulatedTestRepo();
        var feed = Feed(repo);
        feed.Open();
        Assert.Null(feed.Repositories.Single().Icon);
        Assert.False(feed.Refresh());

        repo.Write("docs/salon/icon.png", "one");
        Assert.True(feed.Refresh());
        Assert.Equal($"data:image/png;base64,{Convert.ToBase64String("one"u8)}", feed.Repositories.Single().Icon);
        Assert.False(feed.Refresh());

        repo.Write("docs/salon/icon.png", "another");
        Assert.True(feed.Refresh());
        Assert.Equal($"data:image/png;base64,{Convert.ToBase64String("another"u8)}", feed.Repositories.Single().Icon);

        File.Delete(Path.Combine(repo.Root, "docs", "salon", "icon.png"));
        Assert.True(feed.Refresh());
        Assert.Null(feed.Repositories.Single().Icon);
    }

    [Fact]
    public async Task A_poll_that_finds_something_new_says_so_once_and_one_that_finds_nothing_does_not()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var feed = Feed(repo);
        feed.Open();
        var task = await driver.StartAsync(Direct, new TaskOptions());
        var raised = 0;
        feed.Changed += () => raised++;

        Assert.True(feed.Refresh());
        Assert.False(feed.Refresh());
        Assert.False(feed.Refresh());
        Assert.Equal(1, raised);
        var before = feed.Tasks;
        Assert.Equal(TaskOutcome.AwaitingGate, feed.Find(task.TaskId)!.Outcome);

        await driver.DecideAsync(task.TaskId, approve: true, reason: "fine");

        Assert.Equal(TaskOutcome.AwaitingGate, feed.Find(task.TaskId)!.Outcome);
        Assert.True(feed.Refresh());
        Assert.Equal(2, raised);
        Assert.Equal(TaskOutcome.Approved, feed.Find(task.TaskId)!.Outcome);
        Assert.True(feed.Find(task.TaskId)!.Finished);
        Assert.Equal("fine", feed.Find(task.TaskId)!.FindStep("approve")!.Attempts[0].Decision!.Reason);
        Assert.Equal(TaskOutcome.AwaitingGate, before[0].Outcome);
        Assert.False(feed.Refresh());
        Assert.Equal(2, raised);
    }

    [Fact]
    public async Task A_task_started_or_removed_later_appears_and_disappears()
    {
        using var repo = new SimulatedTestRepo();
        var feed = Feed(repo);
        feed.Open();
        Assert.False(feed.Refresh());

        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "later" });
        Assert.True(feed.Refresh());
        Assert.Equal(["later"], feed.Tasks.Select(r => r.TaskId));

        Directory.Delete(Path.Combine(repo.TasksDirectory, "later"), recursive: true);
        Assert.True(feed.Refresh());
        Assert.Empty(feed.Tasks);
        Assert.Null(feed.Find("later"));
    }

    [Fact]
    public async Task A_log_with_an_unreadable_line_is_shown_up_to_that_line_with_the_problem_stated_and_other_tasks_are_intact()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "good" });
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "damaged" });
        var readable = repo.Events("damaged").Count;
        File.AppendAllText(LogPath(repo, "damaged"), "{ this is not an event\n{\"type\":\"taskFinished\",\"outcome\":\"Approved\",\"seq\":99}\n");
        var feed = Feed(repo);

        feed.Open();

        var damaged = feed.Find("damaged")!;
        Assert.NotNull(damaged.Problem);
        Assert.Equal(readable, damaged.EventCount);
        Assert.Equal(TaskOutcome.AwaitingGate, damaged.Outcome);
        Assert.Null(feed.Find("good")!.Problem);
        Assert.Equal(Json(Rebuilt(repo, "good", Direct)), Json(feed.Find("good")!));
        Assert.False(feed.Refresh());
    }

    [Theory]
    [InlineData("{\"type\":\"stepStarted\",\"stepId\":null,\"attempt\":1,\"baseCommit\":\"x\"}")]
    public async Task A_line_of_json_that_is_not_an_event_troubles_only_its_own_task(string line)
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Direct, new TaskOptions { TaskId = "good" });
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "bad" });
        File.AppendAllText(LogPath(repo, "bad"), line + "\n");
        var feed = Feed(repo);

        feed.Open();
        await driver.DecideAsync("good", approve: true);
        feed.Refresh();

        Assert.NotNull(feed.Find("bad")!.Problem);
        Assert.Equal(TaskOutcome.AwaitingGate, feed.Find("bad")!.Outcome);
        Assert.Equal(TaskOutcome.Approved, feed.Find("good")!.Outcome);
        Assert.False(feed.Refresh());
        Assert.False(feed.Refresh());
    }

    [Fact]
    public async Task A_workflow_file_that_names_a_step_twice_troubles_no_task()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "good" });
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "twice" });
        var twice = Direct with { Steps = [.. Direct.Steps, Direct.Steps[0]] };
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "twice", "workflow.json"), SalonJson.Serialize(twice));
        var feed = Feed(repo);

        feed.Open();

        Assert.Equal(["twice", "good"], feed.Tasks.Select(r => r.TaskId));
        Assert.Null(feed.Find("twice")!.Problem);
        Assert.Equal(Direct.Steps.Count, feed.Find("twice")!.Steps.Count);
        Assert.Equal(TaskOutcome.AwaitingGate, feed.Find("good")!.Outcome);
        Assert.False(feed.Refresh());
    }

    [Fact]
    public async Task A_task_folder_deleted_and_made_again_under_the_same_id_is_read_as_the_new_task()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "again" });
        var feed = Feed(repo);
        feed.Open();
        Assert.Equal("direct", feed.Find("again")!.WorkflowId);

        var oldBranch = repo.Branch("again");
        Directory.Delete(Path.Combine(repo.TasksDirectory, "again"), recursive: true);
        repo.DeleteBranch(oldBranch);
        var many = Enumerable.Range(0, 30).ToDictionary(i => $"src/file{i}.txt", i => $"content {i}");
        var script = new FakeScript { Steps = { ["implement"] = [new FakeAttempt { Files = new(many) { ["src/ok.txt"] = "pass" } }] } };
        await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Reviewed, new TaskOptions { TaskId = "again", Description = "the second task" });

        Assert.True(feed.Refresh());
        Assert.Null(feed.Find("again")!.Problem);
        Assert.Equal(Json(Rebuilt(repo, "again", Reviewed)), Json(feed.Find("again")!));
        Assert.Equal("the second task", feed.Find("again")!.Description);
    }

    [Fact]
    public async Task A_listener_that_fails_does_not_keep_the_change_from_the_others()
    {
        using var repo = new SimulatedTestRepo();
        var feed = Feed(repo);
        feed.Open();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions());
        var heard = 0;
        feed.Changed += () => throw new InvalidOperationException("a broken page");
        feed.Changed += () => heard++;

        Assert.True(feed.Refresh());

        Assert.Equal(1, heard);
        Assert.Single(feed.Tasks);
    }

    [Fact]
    public async Task A_task_whose_workflow_file_is_damaged_is_listed_with_the_problem()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "odd" });
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "odd", "workflow.json"), "{ nope");
        var feed = Feed(repo);

        feed.Open();

        Assert.NotNull(feed.Find("odd")!.Problem);
        Assert.Empty(feed.Find("odd")!.Steps);
    }

    [Fact]
    public async Task A_log_replaced_by_a_shorter_one_is_read_again_from_its_start()
    {
        using var repo = new SimulatedTestRepo();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "task" });
        var feed = Feed(repo);
        feed.Open();
        var lines = File.ReadAllLines(LogPath(repo, "task"));

        File.WriteAllText(LogPath(repo, "task"), string.Join('\n', lines.Take(2)) + "\n");

        Assert.True(feed.Refresh());
        Assert.Equal(2, feed.Find("task")!.EventCount);
        Assert.Equal(TaskOutcome.Running, feed.Find("task")!.Outcome);
    }

    [Fact]
    public async Task A_task_driven_while_the_feed_reads_continually_finishes_untroubled_and_the_feed_ends_with_the_whole_log()
    {
        using var repo = new SimulatedTestRepo();
        var feed = Feed(repo);
        feed.Open();
        using var stop = new CancellationTokenSource();
        var polls = 0;
        var reader = Task.Run(() =>
        {
            while (!stop.IsCancellationRequested)
            {
                feed.Refresh();
                Interlocked.Increment(ref polls);
            }
        });

        var many = Enumerable.Range(0, 40).ToDictionary(i => $"src/file{i}.txt", i => $"content {i}");
        var script = new FakeScript
        {
            Steps =
            {
                ["implement"] = [new FakeAttempt { Files = new(many) { ["src/ok.txt"] = "nope" } }, new FakeAttempt { Files = new(many) { ["src/ok.txt"] = "pass" }, InputTokens = 10 }],
            },
        };
        var driver = repo.DriverWithChecks(new FakeProvider(script));
        var task = await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "watched" });
        var decided = await driver.DecideAsync("watched", approve: true);

        Until.True(() => Volatile.Read(ref polls) > 1, "the reader to read more than once");
        stop.Cancel();
        await reader;
        feed.Refresh();

        Assert.Equal(TaskOutcome.AwaitingGate, task.Outcome);
        Assert.Equal(TaskOutcome.Approved, decided.Outcome);
        Assert.Null(feed.Find("watched")!.Problem);
        Assert.Equal(Json(Rebuilt(repo, "watched", Reviewed)), Json((await feed.WholeAsync(feed.Find("watched")!.Repository, "watched"))!));
        Assert.Equal(2, feed.Find("watched")!.FindStep("implement")!.Attempts.Count);
    }

    [Fact]
    public void An_approved_plan_is_read_from_its_log_and_its_document_on_the_plans_branch()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# The first plan\n\nTerritory: src/**\n\n- [x] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after b; gate} Land.\n");
        repo.Commit("A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        var feed = Feed(repo);

        feed.Open();

        var read = Assert.Single(feed.Plans);
        Assert.Equal(repo.Key(), read.Repository);
        Assert.Equal(plan, read.Plan.Address);
        Assert.Equal("The first plan", read.Plan.Title);
        Assert.True(read.Plan.Runs);
        Assert.Equal([PlanStepState.Done, PlanStepState.Ready, PlanStepState.Waiting], read.Plan.Steps.Select(s => s.State));
        Assert.Equal(["a", "b", "c"], read.Plan.Steps.Select(s => s.Letter));
        Assert.False(feed.Refresh());
    }

    [Fact]
    public void The_budget_worked_out_for_a_plan_not_approved_is_the_one_its_approval_takes()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "Territory: src/**\n\n- [ ] [[a]] {gate} Land.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after b; gate} Land.\n");
        repo.Write("docs/salon/tasks/past/summary.md", "---\nworkflow: reviewed\nended: 2026-11-01T10:00:00Z\nby-model: model-b=600\n---\n");
        repo.Commit("A plan and a past task");
        var feed = Feed(repo);

        feed.Open();

        var shown = Assert.Single(feed.Plans).Plan.WorkedOut!;
        Assert.Equal(700, shown.Total);
        var approval = PlanApprovals.AsWritten(repo.Root, repo.Source, new Address("TST", "PL", 1), null, TimeProvider.System);
        Assert.Equal(shown.Account(), approval.Worked.Account());
        Assert.Equal(700, approval.Approved.Budget);
    }

    [Fact]
    public void The_page_works_a_budget_out_again_when_a_weight_changes_and_keeps_the_plan_while_salon_json_cannot_be_read()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "Territory: src/**\n\n- [ ] [[a]] {gate} Land.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after b; gate} Land.\n");
        repo.Write("docs/salon/tasks/past/summary.md", "---\nworkflow: reviewed\nended: 2026-11-01T10:00:00Z\nby-model: model-b=600\n---\n");
        repo.Commit("A plan and a past task");
        var feed = Feed(repo);
        feed.Open();
        PlanView Shown()
        {
            feed.Refresh();
            return Assert.Single(feed.Plans).Plan;
        }

        Assert.Equal(700, Shown().WorkedOut!.Total);

        repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Weights = new Dictionary<string, double> { ["strong"] = 2 } });
        Assert.Equal(1400, Shown().WorkedOut!.Total);

        repo.Write(SalonConfig.RelativePath, "{ not json");
        Assert.Null(Shown().WorkedOut);

        repo.WriteConfig(SimulatedTestRepo.DefaultConfig);
        Assert.Equal(700, Shown().WorkedOut!.Total);
    }

    [Fact]
    public void A_plan_never_approved_is_read_from_the_checkout_with_what_approving_it_would_be_refused_for()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "# Second\n\n- [ ] [[a]] One.\n");
        repo.Write("docs/salon/plans/old_plan.md", "# Not addressed\n");
        repo.Commit("Plans");
        var feed = Feed(repo);

        feed.Open();

        Assert.Equal(["TST-PL-1", "TST-PL-2"], feed.Plans.Select(p => p.Plan.Address.ToString()));
        var first = feed.Plans[0].Plan;
        Assert.Equal((true, false, "First", (long?)null), (first.Unapproved, first.Runs, first.Title, first.Budget));
        Assert.Equal(["src/**"], first.Territory);
        Assert.Empty(first.Refusals);
        Assert.Equal(["a", "b"], first.Steps.Select(s => s.Letter));
        Assert.Contains("A plan is approved with a territory: the paths its tasks may write.", feed.Plans[1].Plan.Refusals);
        Assert.False(feed.Refresh());

        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First, changed\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        Assert.True(feed.Refresh());
        Assert.Contains("Its document has changes that are not committed.", feed.Plans[0].Plan.Refusals);

        repo.Commit("Changed");
        PlanApprovals.AsWritten(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, TimeProvider.System);
        feed.Refresh();

        Assert.Equal([(false, true), (true, false)], feed.Plans.Select(p => (p.Plan.Unapproved, p.Plan.Runs)));
    }

    [Fact]
    public void A_territory_an_approved_change_gives_a_running_plan_replaces_the_one_shown()
    {
        using var repo = new SimulatedTestRepo();
        const string Document = "# First\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n";
        repo.Write("docs/salon/plans/TST-PL-1-first.md", Document);
        repo.Commit("A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        var feed = Feed(repo);
        feed.Open();

        // The same steps and no budget added, so that the territory is all that moves.
        new PlanLog(repo.Root, plan).Append(TimeProvider.System, _ => new ChangeApproved
        {
            Change = 1,
            Steps = [.. Plans.Read(plan, Document).Steps.Select(ApprovedStep.Of)],
            Territory = ["docs/**"],
            Commit = repo.Head(),
        });
        feed.Refresh();

        Assert.Equal(["docs/**"], Assert.Single(feed.Plans).Plan.Territory);
    }

    [Fact]
    public async Task A_held_step_comes_to_say_no_turn_is_coming_with_nothing_of_the_plan_or_the_forks_standing_moved()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();
        repo.ConfigureUserName("test");
        const string Document = "docs/salon/plans/TST-PL-1-first.md";
        repo.Write(Document, "# First\n\n- [ ] [[a]] One.\n- [ ] [[b]] Two.\n- [ ] [[c]] {after a, b; gate} Land.\n");
        repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 100_000, ["src/**", "tests/**"], TimeProvider.System);
        // A task that failed and was not merged counts as under way, which lets the plan's view be kept from one look to the next.
        await repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Failing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        var desk = new ConversationSettings(DeskRoom.Folder(home.Path, "repo"), repo.Root, "model", "");
        Directory.CreateDirectory(desk.Directory);
        var host = new ConversationHost(provider: null, TimeProvider.System);
        host.Record(desk, new ForkPut { Id = "TST-PR-1", Fork = "Which way?", Options = [new("a", "one", "x", "none"), new("b", "two", "y", "none")], Holds = ["TST-PL-1b"] });
        Assert.True(ForkAnswers.Record(host, desk, "TST-PR-1", "a", null, ConversationState.Human, desk: true).Done);

        var feed = repo.Source.FeedOf(new FixedRepositories(new ListedRepository("repo", repo.Root)), dataFolder: home.Path);
        feed.Refresh();
        string Still() => Assert.Single(feed.Plans.Single().Plan.Steps.Single(step => step.Letter == "b").Forks).Still;
        Assert.Equal(1, feed.Plans.Single().Plan.TasksUnderWay);
        Assert.All(feed.Plans.Single().Plan.Steps, step => Assert.Null(step.Next));
        Assert.Equal("answered; the agent has still to act on the answer", Still());

        var log = new EventStore(Path.Combine(desk.Directory, ConversationHost.LogFile));
        var last = ConversationHost.Read(desk.Directory).LastSeq;
        log.Append(new TurnStarted { Turn = 1, SessionId = "s", UpTo = last, Seq = last + 1 });
        log.Append(new TurnFinished { Turn = 1, Succeeded = false, Seq = last + 2 });
        feed.Refresh();

        Assert.Contains("no turn is coming: its turn failed", Still(), StringComparison.Ordinal);
    }

    [Fact]
    public void A_plan_finished_without_ever_being_run_is_not_one_to_approve()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/done/TST-PL-1-by-hand.md", "# By hand\n\n- [x] [[a]] {gate} Land.\n");
        repo.Commit("Plans");
        var feed = Feed(repo);
        var said = new StringWriter();

        feed.Open();
        var code = TestEngine.PlanCheck(repo.Root, said, repo.Source).Run();
        var refused = Assert.Throws<SalonSetupException>(() => PlanApprovals.AsWritten(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, TimeProvider.System));

        Assert.Empty(feed.Plans);
        Assert.Equal(Program.Ok, code);
        Assert.DoesNotContain("TST-PL-1", said.ToString());
        Assert.Contains("is finished", refused.Message);
    }

    [Fact]
    public void A_plan_declined_before_approval_is_not_one_to_approve_and_a_plan_not_approved_counts_its_tasks_under_way()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/declined/TST-PL-1-no.md", "# No\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "# Second\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        repo.Commit("Plans");
        var log = LogPath(repo, "writing");
        Directory.CreateDirectory(Path.GetDirectoryName(log)!);
        File.WriteAllText(Path.Combine(repo.TasksDirectory, "writing", "workflow.json"), "{}");
        var events = new EventStore(log);
        events.Append(new TaskStarted { TaskId = "writing", WorkflowId = "plan", BaseCommit = "c", TaskBranch = "salon/writing", WritesPlan = "TST-PL-2", Seq = 1 });
        var feed = Feed(repo);

        feed.Open();

        Assert.Equal(["TST-PL-2"], feed.Plans.Select(p => p.Plan.Address.ToString()));
        Assert.Equal(1, feed.Plans[0].Plan.TasksUnderWay);

        events.Append(new TaskFinished { Outcome = TaskOutcome.Escalated, Seq = 2 });

        Assert.True(feed.Refresh());
        Assert.Equal(0, feed.Plans[0].Plan.TasksUnderWay);
    }

    [Fact]
    public void A_plan_not_approved_is_judged_again_as_a_running_plans_branch_moves_and_as_that_plan_ends()
    {
        using var repo = new SimulatedTestRepo();
        const string Running = "docs/salon/plans/TST-PL-1-first.md";
        const string Gate = "- [ ] [[c]] {after a; gate} Land.\n";
        repo.Write(Running, "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n" + Gate);
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "# Second\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n  - Files: src/x.cs\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("Plans");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        // The shared file is listed on the branch alone, so that it goes with the plan's end.
        void OnBranch(string tick, string why)
        {
            repo.CheckOutBranch("tst/pl-1");
            repo.Write(Running, $"# First\n\nTerritory: src/**\n\n- [{tick}] [[a]] One.\n  - Files: src/x.cs\n" + Gate);
            // The document alone: the plan's log, not committed, stays where the feed reads it.
            repo.CommitPath(Running, why);
            repo.CheckOutBranch("main");
        }

        OnBranch(" ", "A file listed");
        var feed = Feed(repo);
        IReadOnlyList<string> Refusals() => feed.Plans.Single(p => p.Plan.Unapproved).Plan.Refusals;

        feed.Open();

        Assert.Contains(Refusals(), refusal => refusal.Contains("`src/x.cs`", StringComparison.Ordinal));
        Assert.False(feed.Refresh());

        OnBranch("x", "A step ticked");

        Assert.True(feed.Refresh());
        Assert.Empty(Refusals());

        OnBranch(" ", "A step unticked");

        Assert.True(feed.Refresh());
        Assert.NotEmpty(Refusals());

        new PlanLog(repo.Root, plan).Append(TimeProvider.System, _ => new PlanDeclined { Commit = "c", Tag = "t" });

        Assert.True(feed.Refresh());
        Assert.Empty(Refusals());
    }

    [Fact]
    public void A_plan_not_approved_is_judged_by_a_needed_plan_as_its_branch_has_it()
    {
        using var repo = new SimulatedTestRepo();
        const string Running = "docs/salon/plans/TST-PL-1-first.md";
        repo.Write(Running, "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[c]] {after a; gate} Land.\n");
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "# Second\n\nTerritory: src/**\n\n- [ ] [[a]] {after TST-PL-1d} One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("Plans");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        var feed = Feed(repo);
        IReadOnlyList<string> Refusals() => feed.Plans.Single(p => p.Plan.Unapproved).Plan.Refusals;

        feed.Open();

        Assert.NotEmpty(Refusals());

        repo.CheckOutBranch("tst/pl-1");
        repo.Write(Running, "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[d]] Four.\n- [ ] [[c]] {after a, d; gate} Land.\n");
        repo.CommitPath(Running, "A step added");
        repo.CheckOutBranch("main");

        Assert.True(feed.Refresh());
        Assert.Empty(Refusals());

        repo.DeleteBranch("tst/pl-1");

        Assert.True(feed.Refresh());
        Assert.Contains(Refusals(), refusal => refusal.StartsWith("TST-PL-1, which this plan needs, cannot be read", StringComparison.Ordinal));
    }

    [Fact]
    public void A_plan_not_approved_or_with_no_document_to_read_is_left_out()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        Directory.CreateDirectory(Path.Combine(repo.Root, "docs", "salon", "plan-runs", "TST-PL-2"));
        repo.DeleteBranch("tst/pl-1");
        var feed = Feed(repo);

        feed.Open();

        Assert.Empty(feed.Plans);
    }

    [Fact]
    public void A_step_after_a_step_of_another_plan_reads_ready_when_that_step_is_met_and_waiting_when_not()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "# Second\n\nTerritory: src/**\n\n- [x] [[a]] Done.\n- [ ] [[b]] Not done.\n- [ ] [[c]] {after b; gate} Land.\n");
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] {after TST-PL-2a} Met.\n- [ ] [[b]] {after TST-PL-2b} Unmet.\n- [ ] [[c]] {after a, b; gate} Land.\n");
        repo.Commit("Plans");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 2), 1000, ["src/**"], TimeProvider.System);
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        var feed = Feed(repo);

        feed.Open();

        var first = feed.Plans.Single(p => p.Plan.Address == new Address("TST", "PL", 1)).Plan;
        Assert.Equal(PlanStepState.Ready, first.Steps.Single(s => s.Letter == "a").State);
        Assert.Equal(PlanStepState.Waiting, first.Steps.Single(s => s.Letter == "b").State);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_plan_whose_branch_is_gone_is_shown_where_finished_and_else_warned_of_once_and_left_off(bool finished)
    {
        using var repo = new SimulatedTestRepo();
        const string Open = "docs/salon/plans/TST-PL-1-first.md";
        repo.Write(Open, "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
        if (finished)
        {
            new PlanLog(repo.Root, plan).Append(TimeProvider.System, _ => new LandingMerged { Gate = "b", Commit = "c", From = "c" });
            File.Delete(Path.Combine(repo.Root, Open));
            repo.Write("docs/salon/plans/done/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [x] [[a]] One.\n- [x] [[b]] {after a; gate} Land.\n");
            repo.Commit("Finished");
        }

        repo.DeleteBranch("tst/pl-1");
        var logger = new Capture();
        var feed = Feed(repo, logger);

        feed.Open();
        feed.Refresh();
        feed.Refresh();

        if (finished)
        {
            var shown = Assert.Single(feed.Plans).Plan;
            Assert.True(shown.Finished);
            Assert.Equal(["a", "b"], shown.Steps.Select(s => s.Letter));
            Assert.Empty(logger.Warnings);
        }
        else
        {
            Assert.Empty(feed.Plans);
            var warning = Assert.Single(logger.Warnings);
            Assert.Contains("TST-PL-1", warning);
            Assert.Contains("left off the page", warning);
        }
    }

    [Fact]
    public void A_plan_whose_document_has_errors_is_warned_of_once_and_stays_on_the_page()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 1), 1000, ["src/**"], TimeProvider.System);
        repo.CheckOutBranch("tst/pl-1");
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [x] **a** One.\n- [ ] [[b]] {gate} Land.\n");
        // The document alone: the plan's log, not committed, stays where the feed reads it.
        repo.CommitPath("docs/salon/plans/TST-PL-1-first.md", "The bold form");
        repo.CheckOutBranch("main");
        var logger = new Capture();
        var feed = Feed(repo, logger);

        feed.Open();
        feed.Refresh();

        Assert.Equal(["b"], Assert.Single(feed.Plans).Plan.Steps.Select(s => s.Letter));
        var warning = Assert.Single(logger.Warnings);
        Assert.Contains("TST-PL-1 on tst/pl-1", warning);
        Assert.Contains("errors: 1.", warning);
        Assert.Contains("Line 5 is a checkbox that is not a step: its label is in bold.", warning);
    }

    [Fact]
    public async Task A_plans_escalations_follow_its_tasks_logs_and_what_it_has_spent()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1, ["src/**"], TimeProvider.System);
        var log = new PlanLog(repo.Root, plan);
        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "of-plan", Address = "TST-PL-1-1", Steps = ["a"] });
        var feed = Feed(repo);
        feed.Open();
        Assert.Empty(Assert.Single(feed.Plans).Plan.Escalations);

        // Neither the plan's log nor its branch moves: only the task's own log is written.
        await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "nope", tokens: 10)))).StartAsync(Direct, new TaskOptions { TaskId = "of-plan" });

        Assert.True(feed.Refresh());
        var shown = Assert.Single(feed.Plans).Plan.Escalations;
        var task = Assert.Single(shown, e => e.TaskId == "of-plan");
        Assert.Equal(Escalations.Owner, task.With);
        Assert.Single(shown, e => e.About == Escalations.Budget);
        Assert.False(feed.Refresh());

        log.Append(TimeProvider.System, _ => new EscalationPassed { Key = task.Key, About = task.About, Text = task.Text, From = Escalations.Owner, Line = "Not mine." });

        Assert.True(feed.Refresh());
        var passed = Assert.Single(Assert.Single(feed.Plans).Plan.Escalations, e => e.TaskId == "of-plan");
        Assert.Equal(Escalations.Desk, passed.With);
        Assert.Contains("Not mine.", Assert.Single(passed.Passes));

        // A task's log that cannot be read leaves the plan on the page.
        File.WriteAllText(LogPath(repo, "of-plan"), "not an event\nnor this\n");

        Assert.True(feed.Refresh());
        Assert.DoesNotContain(Assert.Single(feed.Plans).Plan.Escalations, e => e.TaskId == "of-plan");
    }

    [Fact]
    public async Task A_plans_view_is_weighted_anew_as_salon_json_changes_and_raises_nothing_for_the_budget_while_it_cannot_be_read()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1, ["src/**"], TimeProvider.System);
        new PlanLog(repo.Root, plan).Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "of-plan", Address = "TST-PL-1-1", Steps = ["a"] });
        await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "nope", tokens: 10)))).StartAsync(Direct, new TaskOptions { TaskId = "of-plan" });
        var config = ConfigLoader.Load(repo.Root);
        var feed = Feed(repo);
        PlanView Shown() => Assert.Single(feed.Plans).Plan;
        feed.Open();
        var used = Shown().Spent!.Used;
        Assert.True(used > 0);
        Assert.Single(Shown().Escalations, e => e.About == Escalations.Budget);

        void Write(string text) => repo.Write(SalonConfig.RelativePath, text);
        var tripled = SalonJson.Serialize(config with { Weights = config.Models.Keys.ToDictionary(level => level, _ => 3.0) });
        Write(tripled);
        Assert.True(feed.Refresh());
        Assert.Equal(used * 3, Shown().Spent!.Used);

        Write("{ not json");
        Assert.True(feed.Refresh());
        Assert.Null(Shown().Spent);
        Assert.DoesNotContain(Shown().Escalations, e => e.About == Escalations.Budget);
        Assert.Single(Shown().Escalations, e => e.TaskId == "of-plan");

        Write(tripled);
        Assert.True(feed.Refresh());
        Assert.Equal(used * 3, Shown().Spent!.Used);
        Assert.Single(Shown().Escalations, e => e.About == Escalations.Budget);
    }

    [Fact]
    public async Task A_running_plans_view_carries_what_it_has_used_and_its_budget_as_they_move()
    {
        using var repo = new SimulatedTestRepo();
        repo.Write("docs/salon/plans/TST-PL-1-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("A plan");
        var plan = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1_000, ["src/**"], TimeProvider.System);
        var log = new PlanLog(repo.Root, plan);
        log.Append(TimeProvider.System, _ => new TaskDispatched { TaskId = "of-plan", Address = "TST-PL-1-1", Steps = ["a"] });
        var data = TempFolder.Make();
        try
        {
            var feed = repo.Source.FeedOf(Listed(repo), dataFolder: data);
            PlanSpent Counted() => TestEngine.Of<SpendingLimitFactory>(repo.Source).ForPlans(repo.Root, data, repo.Key()).Plan(plan, log.State());
            PlanSpent Shown() => Assert.Single(feed.Plans).Plan.Spent!;
            feed.Open();
            Assert.Equal(new PlanSpent(0, 0, 1_000), Shown());

            // Only the task's own log is written.
            await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "nope", tokens: 10)))).StartAsync(Direct, new TaskOptions { TaskId = "of-plan" });
            Assert.True(feed.Refresh());
            var ofTask = Shown();
            Assert.True(ofTask.Tasks > 0);
            Assert.Equal(Counted(), ofTask);
            Assert.False(feed.Refresh());

            // Only the owner's log is written, with nothing escalated changed by it.
            var folder = Path.Combine(PlanNoteFile.Folder(data, repo.Key()), plan.ToString());
            Directory.CreateDirectory(folder);
            var owner = Path.Combine(folder, ConversationHost.LogFile);
            new EventStore(owner).Append(new TurnUsage { Turn = 1, InputTokens = 30, OutputTokens = 12, Seq = 1, At = DateTimeOffset.UnixEpoch });
            Assert.True(feed.Refresh());
            Assert.Equal(ofTask with { Owner = 42 }, Shown());
            Assert.Equal(Counted(), Shown());

            // A log that cannot be read for now counts as it last did.
            using (var held = new FileStream(owner, FileMode.Append, FileAccess.Write, FileShare.None))
            {
                held.Write("\n"u8);
                held.Flush();
                feed.Refresh();
                Assert.Equal(ofTask with { Owner = 42 }, Shown());
            }

            log.Append(TimeProvider.System, _ => new PlanBudgetRaised { Tokens = 500 });
            Assert.True(feed.Refresh());
            Assert.Equal(1_500, Shown().Budget);
            Assert.Equal(Counted(), Shown());

            log.Append(TimeProvider.System, _ => new PlanDeclined { Commit = repo.Rev("tst/pl-1"), Tag = "declined" });
            Assert.True(feed.Refresh());
            Assert.Null(Assert.Single(feed.Plans).Plan.Spent);
        }
        finally
        {
            TempFolder.Remove(data);
        }
    }

    private sealed class Capture : Microsoft.Extensions.Logging.ILogger<FolderTaskFeed>
    {
        public List<string> Warnings { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;

        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, Microsoft.Extensions.Logging.EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel == Microsoft.Extensions.Logging.LogLevel.Warning)
            {
                Warnings.Add(formatter(state, exception));
            }
        }
    }

    // In the process tier because the feed reads on its own real timer.
    [Trait("Tier", "process")]
    [Fact]
    public async Task The_hosted_loop_picks_up_changes_by_itself()
    {
        using var repo = new SimulatedTestRepo();
        var feed = Feed(repo);
        var changed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        // The list and the repository's opening are changes too, which may be raised before the task is written.
        feed.Changed += () =>
        {
            if (feed.Find("seen") is not null)
            {
                changed.TrySetResult();
            }
        };
        await feed.StartAsync(CancellationToken.None);
        try
        {
            await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "seen" });

            await changed.Task.WaitAsync(TimeSpan.FromSeconds(60));
        }
        finally
        {
            await feed.StopAsync(CancellationToken.None);
        }
    }
}
