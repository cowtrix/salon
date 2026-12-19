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
