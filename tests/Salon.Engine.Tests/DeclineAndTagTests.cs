using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A task's branch is named from its address, tagged when it ends unmerged, and may be declined where it waits.</summary>
public class DeclineAndTagTests
{
    private static Workflow Direct => Templates.Load("direct");

    private static Workflow Reviewed => Templates.Load("reviewed");

    private static SimulatedTestRepo RepoWithIgnoreRules()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        // The simulation reads only the top .gitignore and has no negation: the run state docs/salon/.gitignore ignores,
        // named file by file, with the summary and the outcome left out as that file leaves them.
        repo.Write(".gitignore", "docs/salon/tasks/*/events.jsonl\ndocs/salon/tasks/*/task.json\ndocs/salon/tasks/*/task.lock\ndocs/salon/tasks/*/replies.lock\ndocs/salon/tasks/*/workflow.json\ndocs/salon/boards/\n");
        repo.Commit("ignore run state");
        return repo;
    }

    private static async Task<(Driver Driver, TaskResult Task)> AtGate(SimulatedTestRepo repo)
    {
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        return (driver, await driver.StartAsync(Direct, new TaskOptions()));
    }

    private static async Task<(Driver Driver, TaskResult Task)> ApprovedHeld(SimulatedTestRepo repo)
    {
        var (driver, task) = await AtGate(repo);
        repo.DetachHead();
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.CheckOutBranch("main");
        return (driver, task);
    }

    [Fact]
    public async Task A_started_task_is_on_a_branch_named_from_its_address_and_so_is_the_next_on_another()
    {
        using var repo = new SimulatedTestRepo();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Passing)));

        var first = await driver.StartAsync(Direct, new TaskOptions());
        var second = await driver.StartAsync(Direct, new TaskOptions());

        Assert.Equal("tst/tk-1", first.TaskBranch);
        Assert.Equal("tst/tk-2", second.TaskBranch);
        Assert.Equal(["tst/tk-1", "tst/tk-2"], repo.SalonBranches().Order());
        foreach (var task in new[] { first, second })
        {
            var started = repo.Events(task.TaskId).OfType<TaskStarted>().Single();
            Assert.Equal(Addresses.Parse(started.Address)!.Value.Branch, started.TaskBranch);
            Assert.Equal(task.TaskBranch, started.TaskBranch);
            using var info = JsonDocument.Parse(File.ReadAllText(Path.Combine(task.TaskDirectory, "task.json")));
            Assert.Equal(task.TaskBranch, info.RootElement.GetProperty("taskBranch").GetString());
        }
    }

    [Fact]
    public async Task Rejecting_at_the_gate_tags_the_branch_head_once()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var head = repo.Rev(task.TaskBranch);

        await driver.DecideAsync(task.TaskId, approve: false);

        var tag = $"salon/rejected/{task.TaskBranch}";
        Assert.Equal([tag], repo.Tags());
        Assert.Equal(head, repo.TagId(tag));
        var tagged = Assert.Single(repo.Events(task.TaskId).OfType<BranchTagged>());
        Assert.Equal((tag, head), (tagged.Tag, tagged.Commit));
        Assert.Equal(tag, TaskState.Fold(repo.Events(task.TaskId)).Tag);

        var events = repo.Events(task.TaskId).Count;
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).ResumeAsync(task.TaskId);

        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Single(repo.Events(task.TaskId).OfType<BranchTagged>());
    }

    [Fact]
    public async Task Giving_up_an_escalated_task_tags_its_branch_declined()
    {
        using var repo = RepoWithIgnoreRules();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        var task = await driver.StartAsync(Reviewed, new TaskOptions());
        Assert.Equal(TaskOutcome.Escalated, task.Outcome);
        var head = repo.Rev(task.TaskBranch);
        Assert.Empty(repo.Tags());

        await driver.GiveUpAsync(task.TaskId);

        var tag = $"salon/declined/{task.TaskBranch}";
        Assert.Equal([tag], repo.Tags());
        Assert.Equal(head, repo.TagId(tag));
        Assert.Equal((tag, head), Assert.Single(repo.Events(task.TaskId).OfType<BranchTagged>()) is { } t ? (t.Tag, t.Commit) : default);
    }

    [Fact]
    public async Task A_task_declined_at_its_gate_escalates_there_finishes_given_up_is_tagged_and_merges_nothing()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var main = repo.Head();
        var head = repo.Rev(task.TaskBranch);
        var before = repo.Events(task.TaskId).Count;

        var result = await driver.GiveUpAsync(task.TaskId, "not wanted");

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        var added = repo.Events(task.TaskId).Skip(before).ToList();
        var escalated = Assert.IsType<Escalated>(added[0]);
        Assert.Equal("approve", escalated.StepId);
        Assert.StartsWith("Declined at the gate, by ", escalated.Reason);
        var given = Assert.IsType<GivenUp>(added[1]);
        Assert.Equal("not wanted", given.Reason);
        Assert.Contains(added, e => e is TaskFinished { Outcome: TaskOutcome.Escalated });
        var state = TaskState.Fold(repo.Events(task.TaskId));
        Assert.True(state.Finished);
        Assert.True(state.GivenUp);
        Assert.Equal($"salon/declined/{task.TaskBranch}", state.Tag);
        Assert.Equal(head, repo.TagId($"salon/declined/{task.TaskBranch}"));
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Empty(repo.Events(task.TaskId).OfType<MergeHeld>());
        AssertSummaryAloneCommittedOn(repo, task.TaskId, main);
    }

    private static string SummaryOf(string taskId) => $"docs/salon/tasks/{taskId}/summary.md";

    /// <summary>One commit on <paramref name="main"/> that holds the declined task's summary and nothing else.</summary>
    private static void AssertSummaryAloneCommittedOn(SimulatedTestRepo repo, string taskId, string main)
    {
        Assert.Equal(main, repo.Before("main"));
        Assert.Equal([SummaryOf(taskId)], repo.ChangedIn("main"));
        Assert.Contains("declined the task: not wanted", repo.Show("main", SummaryOf(taskId)));
        Assert.DoesNotContain(repo.ChangedPaths(), path => path.EndsWith("summary.md", StringComparison.Ordinal));
    }

    [Fact]
    public async Task A_task_declined_where_it_escalated_has_its_summary_committed_once()
    {
        using var repo = RepoWithIgnoreRules();
        var driver = repo.DriverWithChecks(new FakeProvider(Script(Failing)));
        var task = await driver.StartAsync(Reviewed, new TaskOptions());
        var main = repo.Head();

        await driver.GiveUpAsync(task.TaskId, "not wanted");
        await driver.ResumeAsync(task.TaskId);

        AssertSummaryAloneCommittedOn(repo, task.TaskId, main);
    }

    [Theory]
    [InlineData("a task's branch")]
    [InlineData("a plan's branch")]
    [InlineData("a merge")]
    public async Task A_declined_summary_is_written_and_not_committed_where_salon_may_not_commit(string where)
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        switch (where)
        {
            // Its own branch checked out refuses the move altogether, so this is another task's.
            case "a task's branch":
                repo.StartBranch("tst/tk-9");
                break;
            case "a plan's branch":
                repo.StartBranch("tst/pl-1");
                break;
            default:
                repo.MarkUnderWay(where);
                break;
        }

        var head = repo.Head();

        await driver.GiveUpAsync(task.TaskId, "not wanted");

        Assert.Equal(head, repo.Head());
        Assert.Contains("declined the task: not wanted", File.ReadAllText(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.True(TaskState.Fold(repo.Events(task.TaskId)).Finished);
    }

    [Fact]
    public async Task A_summary_that_cannot_be_committed_does_not_stop_the_decline()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        var main = repo.Head();
        File.AppendAllText(Path.Combine(repo.Root, ".gitignore"), "docs/salon/tasks/*/summary.md\n");

        await driver.GiveUpAsync(task.TaskId, "not wanted");

        Assert.Equal(main, repo.Head());
        Assert.True(File.Exists(Path.Combine(task.TaskDirectory, "summary.md")));
        Assert.Equal($"salon/declined/{task.TaskBranch}", TaskState.Fold(repo.Events(task.TaskId)).Tag);
    }

    [Fact]
    public async Task Declining_an_approved_task_whose_merge_was_held_leaves_it_approved_given_up_and_tagged()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await ApprovedHeld(repo);
        var main = repo.Head();
        var head = repo.Rev(task.TaskBranch);
        var before = repo.Events(task.TaskId).Count;

        var result = await driver.GiveUpAsync(task.TaskId, "not wanted");

        Assert.Equal(TaskOutcome.Approved, result.Outcome);
        var added = repo.Events(task.TaskId).Skip(before).Select(e => e.GetType()).ToList();
        Assert.Equal([typeof(GivenUp), typeof(SummaryRecorded), typeof(BranchTagged)], added);
        var state = TaskState.Fold(repo.Events(task.TaskId));
        Assert.True(state.GivenUp);
        Assert.True(state.Finished);
        Assert.Equal(TaskOutcome.Approved, state.Outcome);
        Assert.Equal(head, repo.TagId($"salon/declined/{task.TaskBranch}"));
        AssertSummaryAloneCommittedOn(repo, task.TaskId, main);
        var declined = repo.Head();

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.MergeAsync(task.TaskId));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Empty(repo.Events(task.TaskId).OfType<Merged>());
        Assert.Equal(declined, repo.Head());
    }

    [Fact]
    public async Task Declining_a_task_that_was_approved_and_merged_is_refused_and_appends_nothing()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        Assert.Empty(repo.Events(task.TaskId).OfType<BranchTagged>());
        var events = repo.Events(task.TaskId).Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.GiveUpAsync(task.TaskId));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Empty(repo.Tags());
    }

    [Fact]
    public async Task Declining_a_rejected_task_is_refused_and_appends_nothing()
    {
        using var repo = RepoWithIgnoreRules();
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: false);
        var events = repo.Events(task.TaskId).Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.GiveUpAsync(task.TaskId));

        Assert.Equal(SetupError.NothingToActOn, refused.Error);
        Assert.Equal(events, repo.Events(task.TaskId).Count);
        Assert.Single(repo.Tags());
    }
}
