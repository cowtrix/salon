using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>The record a task's follow-up becomes reaches the repository's branch with the task's work, and only so.</summary>
public class FollowUpMergeTests
{
    private const string Records = "docs/salon/follow-ups";

    private static Workflow Direct => Templates.Load("direct");

    private static readonly FakeAttempt Leaving = Passing with
    {
        ToolCalls = [new() { Tool = LeaveFollowUp.Tool, Select = ["Watch the import", "Read the log.", "No row is skipped.", "3"] }],
    };

    private static SimulatedTestRepo Repo(string? landAs = null)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(".gitignore", "docs/salon/tasks/*/events.jsonl\ndocs/salon/tasks/*/task.json\ndocs/salon/tasks/*/task.lock\ndocs/salon/tasks/*/replies.lock\ndocs/salon/tasks/*/workflow.json\ndocs/salon/boards/\n");
        repo.Commit("ignore run state");
        if (landAs is not null)
        {
            repo.WriteConfig(DefaultConfig with { LandAs = landAs });
            repo.Commit("land as a merge");
        }

        return repo;
    }

    private static async Task<(Driver Driver, TaskResult Task)> AtGate(SimulatedTestRepo repo, FakeAttempt? attempt = null)
    {
        var driver = repo.DriverWithChecks(new FakeProvider(Script(attempt ?? Leaving)));
        return (driver, await driver.StartAsync(Direct, new TaskOptions()));
    }

    private static IReadOnlyList<FollowUpRecord> OnMain(SimulatedTestRepo repo) =>
        [.. FollowUpRecords.Read(PlanLandings.Open(repo.Root, repo.Source), repo.Rev("main")).Records.Select(read => read.Record)];

    private static void AssertRecorded(SimulatedTestRepo repo, TaskResult task)
    {
        var record = Assert.Single(OnMain(repo));
        var state = TaskState.Fold(repo.Events(task.TaskId));
        Assert.Equal(("Watch the import", "Read the log.", "No row is skipped.", 3), (record.Title, record.Try, record.Judge, record.Days));
        Assert.Equal((state.Address, state.Head), (record.Follows.ToString(), Assert.Single(record.Commits)));
        Assert.Equal(40, record.Commits[0].Length);
    }

    /// <summary>Takes the merge out of the task's log, as though salon was cut off before it wrote it.</summary>
    private static void ForgetTheMerge(SimulatedTestRepo repo, string taskId)
    {
        var log = Path.Combine(repo.TasksDirectory, taskId, "events.jsonl");
        File.WriteAllLines(log, File.ReadAllLines(log).Where(line => !line.Contains("\"type\":\"merged\"", StringComparison.Ordinal)).ToList());
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData(SalonConfig.Merge, false)]
    [InlineData(SalonConfig.Merge, true)]
    public async Task The_record_reaches_the_branch_with_the_work(string? landAs, bool fastForward)
    {
        using var repo = Repo(landAs);
        var (driver, task) = await AtGate(repo);
        if (!fastForward)
        {
            repo.Write("README.md", "moved on\n");
            repo.CommitPath("README.md", "someone else's work");
        }

        await driver.DecideAsync(task.TaskId, approve: true);

        AssertRecorded(repo, task);
        var head = repo.Rev("main");
        Assert.Equal(head, Assert.Single(repo.Events(task.TaskId).OfType<Merged>()).Commit);
        Assert.Equal("pass", repo.Show("main", "src/ok.txt"));
        var repository = PlanLandings.Open(repo.Root, repo.Source);
        var work = repository.Describe(head).Parents[0];
        if (landAs is null)
        {
            // One commit holds the work and the record.
            Assert.Null(repository.ReadFileAt(work, "src/ok.txt"));
        }
        else
        {
            // The record is on the merge, which the branch was never moved to alone.
            var parents = repository.Describe(work).Parents;
            Assert.Equal(TaskState.Fold(repo.Events(task.TaskId)).Head, parents[1]);
            Assert.Null(repository.ReadFileAt(parents[0], "src/ok.txt"));
        }
    }

    [Fact]
    public async Task A_held_merge_tried_again_makes_one_record()
    {
        using var repo = Repo();
        repo.Write("src/ok.txt", "old\n");
        repo.CommitPath("src/ok.txt", "add ok.txt");
        var (driver, task) = await AtGate(repo);
        repo.Write("src/ok.txt", "my work in progress\n");
        await driver.DecideAsync(task.TaskId, approve: true);
        Assert.Single(repo.Events(task.TaskId).OfType<MergeHeld>());
        Assert.Empty(OnMain(repo));
        repo.RestoreFromHead("src/ok.txt");

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        AssertRecorded(repo, task);
        Assert.Equal("TST-FU-1", $"{OnMain(repo)[0].Address}");
    }

    [Theory]
    [InlineData(null)]
    [InlineData(SalonConfig.Merge)]
    public async Task A_merge_cut_off_before_it_was_recorded_is_not_made_twice(string? landAs)
    {
        using var repo = Repo(landAs);
        var (driver, task) = await AtGate(repo);
        await driver.DecideAsync(task.TaskId, approve: true);
        var head = repo.Rev("main");
        ForgetTheMerge(repo, task.TaskId);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        Assert.Equal(head, repo.Rev("main"));
        AssertRecorded(repo, task);
    }

    [Fact]
    public async Task Work_the_person_merged_by_hand_gets_its_record_in_a_commit_of_its_own()
    {
        using var repo = Repo();
        repo.Write("src/ok.txt", "old\n");
        repo.CommitPath("src/ok.txt", "add ok.txt");
        var (driver, task) = await AtGate(repo);
        repo.Write("src/ok.txt", "my work in progress\n");
        await driver.DecideAsync(task.TaskId, approve: true);
        repo.RestoreFromHead("src/ok.txt");
        repo.MergeByHand(task.TaskBranch);

        var result = await driver.MergeAsync(task.TaskId);

        Assert.True(result.Merge!.Done);
        AssertRecorded(repo, task);
    }

    [Fact]
    public async Task A_declined_task_leaves_no_record()
    {
        using var repo = Repo();
        var (driver, task) = await AtGate(repo);
        var head = repo.Rev("main");

        await driver.DecideAsync(task.TaskId, approve: false);

        Assert.Equal(head, repo.Rev("main"));
        Assert.False(Directory.Exists(Path.Combine(repo.Root, Records)));
    }
}
