using Salon.Core;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>The squashes of a repository's logs are read once for a look, and no wait misses one for that.</summary>
public sealed class LandedWorkLookTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    private static readonly Address One = new("TST", "PL", 1);
    private static readonly After Task1 = new(new Address("TST", "TK", 1), null);

    private readonly SimulatedTestRepo _repo = new();

    public LandedWorkLookTests() => _repo.ConfigureUserName("test");

    public void Dispose() => _repo.Dispose();

    private IRepository Repository() => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private OutsideMet Outside() => TestEngine.Of<OutsideMet>(_repo.Source);

    private bool Holds(OutsideMet outside, IRepository repository, string tip)
    {
        var unmet = false;
        return outside.Holds(repository, tip, Task1, ref unmet);
    }

    /// <summary>A plan whose one task is merged into its branch, which has not landed. Gives the task's merge.</summary>
    private async Task<string> PlanWithMergedTask()
    {
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);

        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var started = await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        if (started.Outcome == TaskOutcome.AwaitingGate)
        {
            await driver.DecideAsync("t", approve: true);
        }

        return TaskState.Fold(_repo.Events("t")).Merge!.Commit!;
    }

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 3)]
    public async Task Waits_judged_in_one_look_read_the_logs_once_and_outside_a_look_once_each(bool inALook, int readings)
    {
        await PlanWithMergedTask();
        var landing = SquashedLanding.Of(_repo, One, "b");
        var repository = Repository();
        var outside = Outside();
        using var look = inALook ? TaskListing.Open() : null;
        var before = LandedWork.Stamps(_repo.Root);

        for (var wait = 0; wait < 3; wait++)
        {
            Assert.True(Holds(outside, repository, landing.Squash));
        }

        // One reading asks each of the two logs once: the task's and the plan's.
        Assert.Equal(2 * readings, LandedWork.Stamps(_repo.Root) - before);
    }

    [Fact]
    public async Task A_wait_sees_a_squash_that_a_landing_wrote_in_the_same_look()
    {
        _repo.WriteConfig(DefaultConfig with { LandAs = SalonConfig.Squash });
        _repo.Commit("land as one commit");
        var merge = await PlanWithMergedTask();
        var scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks());
        scheduler.Next(TimeProvider.System.GetUtcNow());
        Assert.Null(await scheduler.CheckAsync(One));
        var repository = Repository();
        var outside = Outside();
        using var look = TaskListing.Open();
        Assert.False(Holds(outside, repository, repository.Head()));

        PlanLandings.Approve(repository, One, TimeProvider.System, _repo.Source);

        Assert.False(repository.IsAncestor(merge, repository.Head()));
        Assert.True(Holds(outside, repository, repository.Head()));
    }

    [Fact]
    public async Task A_squash_that_another_process_wrote_is_seen_by_the_next_look()
    {
        await PlanWithMergedTask();
        var repository = Repository();
        var outside = Outside();
        var log = new PlanLog(_repo.Root, One);
        var from = repository.Head();
        var stretch = repository.ResolveBranch(One.Branch);
        var squash = repository.CommitAs(stretch, [from], new CommitMessage(CommitKind.Change, "gate b"));
        using (TaskListing.Open())
        {
            Assert.False(Holds(outside, repository, squash));

            // Written to the file alone, as by another process: nothing in this one is told.
            var made = new LandingMerged
            {
                Gate = "b", Commit = squash, From = from, Stretch = stretch, Seq = log.State().LastSeq + 1, At = TimeProvider.System.GetUtcNow(),
            };
            File.AppendAllText(log.File, SalonJson.SerializePlanEvent(made) + "\n");
        }

        using (TaskListing.Open())
        {
            Assert.True(Holds(outside, repository, squash));
        }
    }

    [Fact]
    public async Task A_look_keeps_each_repositorys_squashes_apart()
    {
        await PlanWithMergedTask();
        var landing = SquashedLanding.Of(_repo, One, "b");
        using var other = new SimulatedTestRepo();
        var empty = other.Source.Open(other.Root, new("test", "test@localhost"));
        using var look = TaskListing.Open();
        // A commit that is not there sends the other repository to its logs.
        Assert.False(TestEngine.Of<LandedWork>(other.Source).In(empty)(new string('0', 40), other.Head()));

        Assert.True(Holds(Outside(), Repository(), landing.Squash));
    }

    [Fact]
    public void A_reading_during_which_the_look_dropped_what_it_shares_is_not_kept()
    {
        using var look = TaskListing.Open();
        TaskListing.Squashes<string>(_repo.Root, () =>
        {
            TaskListing.Drop();
            return ["read before what was written"];
        });

        Assert.Equal(["read after"], TaskListing.Squashes<string>(_repo.Root, () => ["read after"]));
    }
}
