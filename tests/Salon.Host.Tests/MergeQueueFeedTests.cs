using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>What the feed says of the merge queues kept in the data folder.</summary>
public class MergeQueueFeedTests
{
    private static void WriteTask(SimulatedTestRepo repo, string id, params TaskEvent[] events) => WriteTask(repo, id, null, events);

    /// <summary>A task's log, which is of a step of <paramref name="plan"/> where one is given.</summary>
    private static void WriteTask(SimulatedTestRepo repo, string id, Address? plan, params TaskEvent[] events)
    {
        var folder = Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, id)).FullName;
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("direct")));
        var log = new EventStore(Path.Combine(folder, "events.jsonl"));
        var seq = 1;
        log.Append(new TaskStarted
        {
            TaskId = id,
            WorkflowId = "direct",
            BaseCommit = "1111111111",
            TaskBranch = $"salon/{id}",
            Plan = plan?.ToString(),
            Steps = plan is null ? null : [$"{plan}a"],
            Seq = seq,
        });
        foreach (var e in events)
        {
            log.Append(e with { Seq = ++seq });
        }
    }

    private static string[] Files(string data) =>
        [.. Directory.EnumerateFiles(data, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(file => $"{file}: {File.ReadAllText(file)}")];

    [Fact]
    public void Those_behind_the_head_wait_in_their_places_until_they_move_up_and_never_on_the_person()
    {
        using var repo = new SimulatedTestRepo();
        using var folder = new TempFolder();
        var data = folder.Path;
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        WriteTask(repo, "one");
        // Its merge is held, which without a place in a queue waits on the person.
        WriteTask(repo, "two", new TaskFinished { Outcome = TaskOutcome.Approved }, new MergeHeld { Into = "main", Reason = "The checkout has changes." });
        WriteTask(repo, "three");
        var queues = new MergeQueueFile(data);
        foreach (var holder in new[] { "gone", "one", "two", "three" })
        {
            queues.Join(repository, "main", holder, null);
        }

        queues.Join(repository, "release", "one", null);
        queues.Name(repository, place => place.Holder == "gone", int.MaxValue, null);
        var before = Files(data);
        var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source), dataFolder: data);
        TaskView Shown(string id) => feed.Tasks.Single(task => task.TaskId == id);
        WorldNode Node(string id)
        {
            var world = WorldView.Of(feed.Repositories.Select(r => r.World), feed.Tasks, feed.Plans);
            return world.Find(WorldView.TaskNodeId(feed.Repositories[0].Key, id))!;
        }

        feed.Open();
        Until.True(() => { feed.Refresh(); return feed.Tasks.Count == 3 && feed.Repositories is [{ Queues.Count: > 0 }]; }, "the queue to be read");

        // The place of the process that has gone is no place, and a queue of one is no wait.
        var queue = Assert.Single(feed.Repositories[0].Queues);
        Assert.Equal("main", queue.Branch);
        Assert.Equal(["one", "two", "three"], queue.Holders);
        Assert.Null(Shown("one").Queued);
        Assert.Equal(new MergeWait("main", 2, 3), Shown("two").Queued);
        Assert.Equal(new MergeWait("main", 3, 3), Shown("three").Queued);
        Assert.False(WaitRule.Task(Shown("two")));
        Assert.False(Node("two").WaitsOnHuman);
        Assert.NotEqual(NodeState.AwaitingHuman, Node("two").State);
        Assert.Equal(before, Files(data));

        queues.Leave(repository, "main", "one");
        Until.True(() => { feed.Refresh(); return Shown("two").Queued is null; }, "the second to move up");
        Assert.Equal(new MergeWait("main", 2, 2), Shown("three").Queued);

        queues.Leave(repository, "main", "three");
        Until.True(() => { feed.Refresh(); return feed.Repositories[0].Queues.Count == 0; }, "the queue to be over");
        Assert.True(Node("two").WaitsOnHuman);
    }

    [Fact]
    public void A_task_of_a_plan_behind_the_head_for_its_plans_branch_is_shown_as_waiting_to_merge()
    {
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig);
        using var folder = new TempFolder();
        repo.ConfigureUserName("test");
        repo.Write(document, "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(document, "A plan");
        var address = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, address, 1000, ["src/**"], TimeProvider.System);
        var branch = new PlanLog(repo.Root, address).State().Branch!;
        WriteTask(repo, "two", address, new MergeQueued { Branch = branch });
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var queues = new MergeQueueFile(folder.Path);
        queues.Join(repository, branch, "one", null);
        queues.Join(repository, branch, "two", null);
        var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source), dataFolder: folder.Path);
        feed.Open();
        Until.True(() => { feed.Refresh(); return feed.Tasks.Count == 1 && feed.Plans.Count == 1 && feed.Repositories is [{ Queues.Count: 1 }]; }, "the task and the queue to be read");

        var task = Assert.Single(feed.Tasks);
        Assert.Equal(new MergeWait(branch, 2, 2), task.Queued);
        var world = WorldView.Of(feed.Repositories.Select(r => r.World), feed.Tasks, feed.Plans);
        Assert.True(world.Find(WorldView.TaskNodeId(feed.Repositories[0].Key, "two"))!.WaitsToMerge);
        Assert.DoesNotContain(world.Nodes, node => node.WaitsOnHuman || node.WaitsInside);
    }

    [Fact]
    public void A_refused_landing_that_waits_in_a_queue_again_does_not_wait_on_the_person()
    {
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig);
        using var folder = new TempFolder();
        repo.ConfigureUserName("test");
        repo.Write(document, "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath(document, "A plan");
        var address = new Address("TST", "PL", 1);
        PlanApprovals.Approve(repo.Root, repo.Source, address, 1000, ["src/**"], TimeProvider.System);
        var log = new PlanLog(repo.Root, address);
        log.Append(TimeProvider.System, _ => new LandingApproved { Gate = "b", Commit = "1111111111" });
        log.Append(TimeProvider.System, _ => new LandingRefused { Gate = "b", Reason = "The checkout has changes.", Paths = ["src/a.txt"] });
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var queues = new MergeQueueFile(folder.Path);
        queues.Join(repository, "main", "one", null);
        queues.Join(repository, "main", address.ToString(), null);
        var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source), dataFolder: folder.Path);
        feed.Open();
        Until.True(() => { feed.Refresh(); return feed.Plans.Count == 1 && feed.Repositories is [{ Queues.Count: 1 }]; }, "the plan and the queue to be read");

        Assert.Equal(MergeWait.Waiting, feed.Plans[0].Plan.Doing?.State);
        var world = WorldView.Of(feed.Repositories.Select(r => r.World), feed.Tasks, feed.Plans);
        Assert.DoesNotContain(world.Nodes, node => node.WaitsOnHuman || node.WaitsInside);

        // At the head it takes no place from anyone, and what the checkout refused is said again until it merges.
        queues.Leave(repository, "main", "one");
        Until.True(() => { feed.Refresh(); return feed.Repositories[0].Queues.Count == 0; }, "the plan to move up");
        world = WorldView.Of(feed.Repositories.Select(r => r.World), feed.Tasks, feed.Plans);
        Assert.True(world.Find(WorldView.PlanStepNodeId(feed.Repositories[0].Key, address, "b"))!.WaitsOnHuman);
    }

    [Fact]
    public void Queues_that_cannot_be_read_are_not_shown_as_empty()
    {
        using var repo = new SimulatedTestRepo();
        using var folder = new TempFolder();
        var data = folder.Path;
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var queues = new MergeQueueFile(data);
        queues.Join(repository, "main", "one", null);
        queues.Join(repository, "main", "two", null);
        var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source), dataFolder: data);
        feed.Open();
        Until.True(() => { feed.Refresh(); return feed.Repositories is [{ Queues.Count: 1 }]; }, "the queue to be read");

        using var locked = new FileStream(Path.Combine(data, MergeQueueFile.FileName), FileMode.Open, FileAccess.Read, FileShare.None);
        Until.True(() => { feed.Refresh(); return feed.Repositories[0].QueueProblem is not null; }, "the reason");

        Assert.Null(feed.Problem);
        Assert.Contains("could not be read", feed.Repositories[0].QueueProblem);
        Assert.Single(feed.Repositories[0].Queues);
    }
}
