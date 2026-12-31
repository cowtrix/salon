using Microsoft.Extensions.Logging.Abstractions;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

// On git because the change is asked for after git has pruned the commits it came from, which the simulation cannot do.
[Trait("Tier", "process")]
public class FolderTaskFeedGitTests
{
    [Fact]
    public async Task The_change_and_the_records_come_through_the_feed()
    {
        using var repo = new TestRepo();
        var driver = repo.Driver(new FakeProvider(Script(Passing)));
        var task = await driver.StartAsync(Templates.Load("direct"), new TaskOptions());
        var feed = new FolderTaskFeed(FixedRepositories.Of(repo.Root, RealGit.Source), NullLogger<FolderTaskFeed>.Instance, RealGit.Source,
            TestEngine.Of<OutsideMet>(RealGit.Source), TestEngine.Of<PlanActivityReading>(RealGit.Source),
            TimeProvider.System, dataFolder: null, TestEngine.Of<SpendingLimitFactory>(RealGit.Source), data => new PauseFile(data), data => new MergeQueueFile(data), TestEngine.Of<ReadingRepositoryFactory>(RealGit.Source), TestEngine.Of<TaskRecordsFactory>(RealGit.Source));
        feed.Open();

        var change = await feed.ChangeAsync(task.TaskId);
        Assert.Contains("+pass", change);
        Assert.DoesNotContain("summary.md", change);
        // The task's whole change is the one line the agent wrote.
        Assert.Equal(new ChangeSize(1, 1, 0), await feed.ChangeSizeAsync(task.TaskId));
        Assert.Contains("stopped: gate", await feed.RecordAsync(task.TaskId, ITaskFeed.Summary));
        Assert.Null(await feed.RecordAsync(task.TaskId, ITaskFeed.Outcome));
        Assert.Null(await feed.ChangeAsync("nothing"));
        Assert.Null(await feed.ChangeSizeAsync("nothing"));
        Assert.Null(await feed.RecordAsync("nothing", ITaskFeed.Summary));

        await driver.DecideAsync(task.TaskId, approve: false, reason: "no");
        feed.Refresh();

        Assert.Contains("no", await feed.RecordAsync(task.TaskId, ITaskFeed.Outcome));

        repo.Git("branch", "-D", task.TaskBranch);
        repo.Git("tag", "--delete", $"salon/rejected/{task.TaskBranch}");
        repo.Git("reflog", "expire", "--expire=now", "--all");
        repo.Git("gc", "--prune=now", "--quiet");

        Assert.Null(await feed.ChangeAsync(task.TaskId));
        Assert.Null(await feed.ChangeSizeAsync(task.TaskId));
    }
}
