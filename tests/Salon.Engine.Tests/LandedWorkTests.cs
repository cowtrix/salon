using Salon.Core;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>Work landed by a squash is in the tips that hold the squash, though no ancestry says so.</summary>
public sealed class LandedWorkTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Second = "docs/salon/plans/TST-PL-2-another.md";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new();
    private readonly TempFolder _data = new();

    public LandedWorkTests() => _repo.ConfigureUserName("test");

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private IRepository Repository() => _repo.Source.Open(_repo.Root, new("test", "test@localhost"));

    private Func<string, string, bool> Lookup(IRepository repository) => TestEngine.Of<LandedWork>(_repo.Source, null).In(repository);

    private void Approve(Address plan, string document, string text)
    {
        _repo.Write(document, text);
        _repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, plan, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    private async Task<string> Run(string[] steps)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        var started = await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = steps });
        if (started.Outcome == TaskOutcome.AwaitingGate)
        {
            await driver.DecideAsync("t", approve: true);
        }

        return TaskState.Fold(_repo.Events("t")).Merge!.Commit!;
    }

    /// <summary>A plan's task merged into the plan's branch, and that branch then landed by a squash.</summary>
    private async Task<(string Merge, SquashedLanding Landing)> PlanSquashed()
    {
        Approve(One, Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        var merge = await Run(["TST-PL-1a"]);
        return (merge, SquashedLanding.Of(_repo, One, "b"));
    }

    [Fact]
    public async Task A_squashed_landing_carries_its_stretch_and_its_join_to_the_tips_that_hold_it()
    {
        var (merge, landing) = await PlanSquashed();
        var later = _repo.MakeCommit(landing.Join, new Dictionary<string, string?> { ["src/later.txt"] = "later" }, "Later");
        var repository = Repository();
        var isIn = Lookup(repository);

        Assert.False(repository.IsAncestor(merge, landing.Squash));
        Assert.True(isIn(merge, landing.Squash));
        Assert.True(isIn(landing.Stretch, landing.Squash));
        Assert.True(isIn(landing.Join, landing.Squash));
        Assert.True(isIn(landing.Squash, landing.Squash));
        Assert.False(isIn(merge, landing.From));
        Assert.False(isIn(later, landing.Squash));
        Assert.False(isIn(new string('0', 40), landing.Squash));
    }

    [Fact]
    public void A_merged_landing_carries_nothing_that_ancestry_does_not()
    {
        var before = _repo.Head();
        var elsewhere = _repo.MakeCommit(before, new Dictionary<string, string?> { ["src/elsewhere.txt"] = "x" }, "Elsewhere");
        _repo.Write("src/landed.txt", "landed");
        _repo.Commit("Landed");
        new PlanLog(_repo.Root, One).Append(TimeProvider.System, _ => new LandingMerged { Gate = "b", Commit = _repo.Head(), From = before });
        var isIn = Lookup(Repository());

        Assert.True(isIn(before, _repo.Head()));
        Assert.False(isIn(elsewhere, _repo.Head()));
        Assert.False(isIn(_repo.Head(), before));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task A_task_of_no_plan_is_carried_by_its_squash_and_not_by_a_merge(bool squashed, bool cutOffBeforeMerged)
    {
        if (squashed)
        {
            _repo.WriteConfig(DefaultConfig with { LandAs = SalonConfig.Squash });
            _repo.Commit("land as one commit");
        }

        var before = _repo.Head();
        await Run([]);
        if (cutOffBeforeMerged)
        {
            var log = Path.Combine(_repo.TasksDirectory, "t", "events.jsonl");
            File.WriteAllLines(log, File.ReadAllLines(log).Where(line => !line.Contains("\"type\":\"merged\"", StringComparison.Ordinal)));
        }

        var head = TaskState.Fold(_repo.Events("t")).Head!;
        var repository = Repository();
        var isIn = Lookup(repository);

        Assert.Equal(!squashed, repository.IsAncestor(head, _repo.Head()));
        Assert.True(isIn(head, _repo.Head()));
        Assert.False(isIn(head, before));
    }

    [Fact]
    public async Task A_step_after_a_task_of_a_plan_landed_by_a_squash_starts()
    {
        await PlanSquashed();
        Approve(new Address("TST", "PL", 2), Second, "# Another\n\n- [ ] [[a]] {after TST-TK-1} Build on it.\n- [ ] [[b]] {gate} Land.\n");

        var next = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks())
            .Next(new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero));

        Assert.Contains("TST-PL-2a", next.Select(step => step.Step));
    }

    [Fact]
    public async Task The_desk_says_a_task_of_a_plan_landed_by_a_squash_is_in_the_last_commit()
    {
        await PlanSquashed();
        var room = TestEngine.DeskRoom(_data.Path, "atlas", _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

        var status = (await room.Tools(TestEngine.Conversations()).CallAsync(Desk.TaskStatus, ["t"], CancellationToken.None)).Text;

        Assert.Contains("its work is in the last commit", status);
        Assert.DoesNotContain("NOT in the last commit", status);
    }
}

/// <summary>A plan's branch landed by a squash, written as such a landing leaves the repository and the plan's log.</summary>
internal sealed record SquashedLanding(string From, string Stretch, string Squash, string Join)
{
    public static SquashedLanding Of(SimulatedTestRepo repo, Address plan, string gate, string? stretch = null)
    {
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var branch = $"{plan.Prefix.ToLowerInvariant()}/pl-{plan.Number}";
        stretch ??= repository.ResolveBranch(branch);
        var from = repository.Head();
        var message = new CommitMessage(CommitKind.Change, $"gate {gate}");
        var squash = repository.CommitAs(stretch, [from], message);
        var join = repository.CommitAs(squash, [stretch, squash], message);
        Assert.Null(repository.FastForward(squash));
        repo.MoveBranch(branch, join);
        new PlanLog(repo.Root, plan).Append(
            TimeProvider.System, _ => new LandingMerged { Gate = gate, Commit = squash, From = from, Stretch = stretch, Join = join });
        return new SquashedLanding(from, stretch, squash, join);
    }
}
