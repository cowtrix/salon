using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;

namespace Salon.Host.Tests;

public class PauseFeedTests
{
    [Fact]
    public async Task A_recorded_pause_reaches_the_feed_and_so_does_that_of_a_delegated_tasks_Specialist()
    {
        using var repo = new SimulatedTestRepo();
        var data = Directory.CreateTempSubdirectory("salon-pause-").FullName;
        repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = ["src/**"] } } });
        repo.Write("docs/salon/specialists/writer.json", """
            { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
              "workflows": ["direct"], "cap": 1000000 }
            """);
        repo.Commit("define");
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(data);
        Assert.Null(activations.Activate(repository, "writer", activations.Look(repository, "writer").Difference!).Refusal);
        var driver = repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing with { Files = new() { ["src/ok.txt"] = "pass\n" } })));
        driver.Limit = new SpendingLimit(repo.Root, repo.Source, TimeProvider.System, null, Path.Combine(data, SpendingLimit.AllowedFileName),
            plansFolder: null, new SpecialistFolders(data, "pause-tests"));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = "writer" });
        new PauseFile(data).Pause(repository, PauseNode.Repository);
        Assert.Null(new SpecialistControls(data, "pause-tests", TestEngine.Of<LandedWork>(repo.Source)).Pause(repository, "writer").Refusal);
        var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source), dataFolder: data);

        feed.Open();
        Until.True(() => { feed.Refresh(); return feed.Repositories is [{ Paused.Count: 2 }]; }, "the pauses to be read");

        Assert.Equal([PauseNode.Repository, PauseNode.Specialist("writer")], Assert.Single(feed.Repositories).Paused);
        Directory.Delete(data, recursive: true);
    }

    [Fact]
    public void A_paused_repository_is_pausing_on_the_page_until_its_Desks_turn_ends()
    {
        using var repo = new SimulatedTestRepo();
        var data = Directory.CreateTempSubdirectory("salon-pause-").FullName;
        try
        {
            new PauseFile(data).Pause(repo.Source.Open(repo.Root, new("test", "test@localhost")), PauseNode.Repository);
            var list = new ChangingList();
            list.Add(repo, "one");
            var tasks = repo.Source.FeedOf(list, dataFolder: data);
            Until.True(() => { tasks.Refresh(); return tasks.Repositories is [{ Paused.Count: 1 }]; }, "the pauses to be read");
            using var feed = new DeskFeed(tasks, data, NullLogger<DeskFeed>.Instance, TimeProvider.System, TestEngine.Of<CommitHistoryReader>(repo.Source));
            var folder = DeskRoom.Folder(data, "one");
            Directory.CreateDirectory(folder);
            var store = new EventStore(Path.Combine(folder, ConversationHost.LogFile));
            NodeState Shown()
            {
                feed.Refresh();
                return feed.World.Find("one")!.State;
            }

            using var giving = TaskLock.Take(folder, "conversation");
            store.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Seq = 1, At = DateTimeOffset.UnixEpoch });
            Assert.Equal(NodeState.Pausing, Shown());

            store.Append(new TurnFinished { Turn = 1, Succeeded = true, Seq = 2, At = DateTimeOffset.UnixEpoch });
            Assert.Equal(NodeState.Paused, Shown());
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }

    private static void WriteTask(SimulatedTestRepo repo, string id, string? specialist = null)
    {
        var folder = Directory.CreateDirectory(Path.Combine(repo.TasksDirectory, id)).FullName;
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("direct")));
        new EventStore(Path.Combine(folder, "events.jsonl")).Append(new TaskStarted
        {
            TaskId = id, WorkflowId = "direct", BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Specialist = specialist, Seq = 1,
        });
    }

    private static string[] Files(string data) =>
        [.. Directory.EnumerateFiles(data, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal)
            .Select(file => $"{file}: {File.ReadAllText(file)}")];

    [Fact]
    public void Damaged_activations_leave_every_repository_read_and_give_their_reason_until_mended()
    {
        using var one = new SimulatedTestRepo();
        using var two = new SimulatedTestRepo(beside: one);
        var data = Directory.CreateTempSubdirectory("salon-pause-").FullName;
        try
        {
            var damaged = Path.Combine(data, SpecialistActivations.FileName);
            File.WriteAllText(damaged, "not json");
            new PauseFile(data).Pause(one.Source.Open(one.Root, new("test", "test@localhost")), PauseNode.Repository);
            WriteTask(one, "first", "writer");
            var list = new ChangingList();
            list.Add(one, "one");
            list.Add(two, "two");
            var feed = one.Source.FeedOf(list, dataFolder: data);
            Until.True(() => { feed.Refresh(); return feed.Find("one", "first") is not null && feed.Repositories.Count == 2; }, "the first reading");
            // Also where no task names a Specialist.
            Until.True(() => { feed.Refresh(); return feed.Repositories.All(r => r.PauseProblem is not null); }, "the reason for both");

            WriteTask(one, "later");
            WriteTask(two, "other", "writer");

            Until.True(() => { feed.Refresh(); return feed.Find("one", "later") is not null && feed.Find("two", "other") is not null; }, "the new tasks");
            var shown = feed.Repositories.Single(r => r.Key == "one");
            Assert.Contains("cannot be understood", shown.PauseProblem);
            Assert.Equal([PauseNode.Repository], shown.Paused);

            File.Delete(damaged);
            Until.True(() => { feed.Refresh(); return feed.Repositories.All(r => r.PauseProblem is null); }, "the reason to go");
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }

    [Fact]
    public void Reading_the_pauses_of_a_delegated_task_leaves_the_data_folder_as_it_was()
    {
        using var repo = new SimulatedTestRepo();
        var data = Directory.CreateTempSubdirectory("salon-pause-").FullName;
        try
        {
            new PauseFile(data).Pause(repo.Source.Open(repo.Root, new("test", "test@localhost")), PauseNode.Repository);
            WriteTask(repo, "first", "writer");
            var before = Files(data);
            var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source), dataFolder: data);

            feed.Open();
            Until.True(() => { feed.Refresh(); return feed.Repositories is [{ Paused.Count: 1 }]; }, "the pauses to be read");

            Assert.Equal(before, Files(data));
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }

    [Theory]
    [InlineData("desk")]
    [InlineData("owner")]
    [InlineData("specialist")]
    public void A_held_agents_turn_is_pausing_on_the_page_only_while_a_process_gives_it(string agent)
    {
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = ["notes/**"] } },
        });
        var data = Directory.CreateTempSubdirectory("salon-pause-").FullName;
        try
        {
            const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
            var address = new Address("TST", "PL", 1);
            repo.Write(document, "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} One.\n");
            repo.Write("docs/salon/specialists/writer.json", """
                { "name": "writer", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
                  "workflows": ["docs"], "cap": 800 }
                """);
            repo.Commit("define");
            PlanApprovals.Approve(repo.Root, repo.Source, address, 1000, ["src/**"], TimeProvider.System);
            var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
            var activations = new SpecialistActivations(data);
            Assert.Null(activations.Activate(repository, "writer", activations.Look(repository, "writer").Difference!).Refusal);
            new PauseFile(data).Pause(repository, PauseNode.Repository);
            var list = new ChangingList();
            list.Add(repo, "one");
            var tasks = repo.Source.FeedOf(list, dataFolder: data);
            Until.True(() => { tasks.Refresh(); return tasks.Repositories is [{ Paused.Count: 1 }] && tasks.Plans.Count == 1; }, "the plan to be read");
            var plan = WorldView.PlanNodeId("one", address);
            var (folder, node) = agent switch
            {
                "desk" => (DeskRoom.Folder(data, "one"), WorldView.DeskNodeId("one")),
                "owner" => (OwnerRoom.Folder(data, "one", address), plan),
                _ => (SpecialistRoom.Folder(data, "one", "writer"), WorldView.SpecialistNodeId("one", "writer")),
            };
            Directory.CreateDirectory(folder);
            var giving = TaskLock.Take(folder, "conversation");
            new EventStore(Path.Combine(folder, ConversationHost.LogFile))
                .Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Seq = 1, At = DateTimeOffset.UnixEpoch });
            using var feed = new DeskFeed(
                tasks, data, NullLogger<DeskFeed>.Instance, new NothingHeld(), TestEngine.Of<CommitHistoryReader>(repo.Source),
                specialists: TestEngine.Of<SpecialistPictures>(repo.Source));
            NodeState[] Shown() => [feed.World.Find("one")!.State, feed.World.Find(node)!.State];

            feed.Refresh();
            Assert.Equal([NodeState.Pausing, NodeState.Pausing], Shown());

            giving.Dispose();

            // Only the process has gone. A Specialist's picture is read again every few seconds.
            Until.True(() => { feed.Refresh(); return Shown().SequenceEqual([NodeState.Paused, NodeState.Paused]); }, "the dead turn to show");
            if (agent == "owner")
            {
                // What the owner's mark on the plane is drawn by.
                Assert.True(feed.Conversation(plan)!.Abandoned);
            }
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }

    [Fact]
    public void A_pauses_file_that_cannot_be_understood_is_shown_with_its_reason()
    {
        using var repo = new SimulatedTestRepo();
        var data = Directory.CreateTempSubdirectory("salon-pause-").FullName;
        try
        {
            File.WriteAllText(Path.Combine(data, PauseFile.FileName), "not json");
            var feed = repo.Source.FeedOf(FixedRepositories.Of(repo.Root, repo.Source), dataFolder: data);

            feed.Open();
            Until.True(() => { feed.Refresh(); return feed.Repositories is [{ PauseProblem: not null }]; }, "the pauses to be read");

            Assert.Null(feed.Problem);
            Assert.Contains("cannot be understood", Assert.Single(feed.Repositories).PauseProblem);
        }
        finally
        {
            Directory.Delete(data, recursive: true);
        }
    }
}
