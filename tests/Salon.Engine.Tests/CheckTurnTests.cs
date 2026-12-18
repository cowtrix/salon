using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class CheckTurnTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Soon = TimeSpan.FromSeconds(30);
    private const string Build = "echo ok";

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "turns-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly string _repository = Path.Combine(Path.GetTempPath(), "salon-tests", "a-repository");

    public void Dispose()
    {
        if (Directory.Exists(_data))
        {
            Directory.Delete(_data, recursive: true);
        }
    }

    private string Turns => Path.Combine(_data, CheckTurn.FileName);

    /// <summary>A turn asked for, and what completes if it has to wait.</summary>
    private (CheckTurn Turn, Task Waits, Task Taken) Ask(string check = "build", string? repository = null, CancellationToken cancel = default)
    {
        var waits = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var turn = new CheckTurn(_data, () => waits.TrySetResult());
        return (turn, waits.Task, turn.TakeAsync(repository ?? _repository, check, cancel));
    }

    [Fact]
    public async Task Runs_of_one_check_take_turns_in_the_order_they_asked()
    {
        var first = Ask();
        await first.Taken.WaitAsync(Soon);
        var second = Ask();
        await second.Waits.WaitAsync(Soon);
        var third = Ask();
        await third.Waits.WaitAsync(Soon);

        first.Turn.Dispose();
        await second.Taken.WaitAsync(Soon);
        Assert.False(third.Taken.IsCompleted);
        second.Turn.Dispose();
        await third.Taken.WaitAsync(Soon);
        third.Turn.Dispose();
    }

    [Fact]
    public async Task Different_checks_and_one_check_of_different_repositories_run_side_by_side()
    {
        var build = Ask();
        var test = Ask("test");
        var elsewhere = Ask(repository: _repository + "-other");

        await Task.WhenAll(build.Taken, test.Taken, elsewhere.Taken).WaitAsync(Soon);

        Assert.False(build.Waits.IsCompleted || test.Waits.IsCompleted || elsewhere.Waits.IsCompleted);
        build.Turn.Dispose();
        test.Turn.Dispose();
        elsewhere.Turn.Dispose();
    }

    [Fact]
    public async Task A_waiting_run_that_is_stopped_leaves_the_line()
    {
        var first = Ask();
        await first.Taken.WaitAsync(Soon);
        using var stopping = new CancellationTokenSource();
        var second = Ask(cancel: stopping.Token);
        await second.Waits.WaitAsync(Soon);
        var third = Ask();
        await third.Waits.WaitAsync(Soon);

        await stopping.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => second.Taken.WaitAsync(Soon));
        first.Turn.Dispose();

        await third.Taken.WaitAsync(Soon);
        third.Turn.Dispose();
    }

    [Fact]
    public async Task A_run_that_finds_the_lock_busy_keeps_its_place_and_has_its_turn()
    {
        var first = Ask();
        await first.Taken.WaitAsync(Soon);
        var waits = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var second = new CheckTurn(_data, () => waits.TrySetResult(), lockWait: TimeSpan.FromMilliseconds(30));
        var taken = second.TakeAsync(_repository, "build", default);
        await waits.Task.WaitAsync(Soon);

        using (QueueFiles.Hold(_data, "busy"))
        {
            await Task.Delay(600);
            Assert.False(taken.IsCompleted);
        }

        first.Turn.Dispose();
        await taken.WaitAsync(Soon);
    }

    [Fact]
    public async Task A_turn_whose_holders_process_is_gone_is_passed_over()
    {
        Directory.CreateDirectory(_data);
        File.WriteAllText(
            Turns,
            $$"""{ "turns": [ { "id": "gone", "repository": "{{Driver.RepositoryKey(_repository)}}", "check": "build", "processId": {{int.MaxValue}} } ] }""");

        var next = Ask();
        await next.Taken.WaitAsync(Soon);

        Assert.False(next.Waits.IsCompleted);
        Assert.DoesNotContain("\"gone\"", File.ReadAllText(Turns));
        next.Turn.Dispose();
    }

    private static SimulatedTestRepo TwoPlans()
    {
        var repo = new SimulatedTestRepo(DefaultConfig with
        {
            Alone = new HashSet<string> { "build" },
            CheckClaims = new Dictionary<string, IReadOnlyDictionary<string, int>>
            {
                ["build"] = new Dictionary<string, int> { [ResourceNames.Memory] = 100, [ResourceNames.Processors] = 1 },
                ["test"] = new Dictionary<string, int>(),
            },
        });
        repo.ConfigureUserName("test");
        foreach (var plan in new[] { One, Two })
        {
            var document = $"docs/salon/plans/TST-PL-{plan.Number}-a-plan.md";
            repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {gate} Land.\n");
            repo.CommitPath(document, "A plan");
            PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**", "tests/**"], TimeProvider.System);
        }

        // Both plans' branches take in a commit of the repository's branch, and owe their checks.
        repo.Write("src/ok.txt", "pass\n");
        repo.CommitPath("src/ok.txt", "Change ok");
        Assert.Empty(TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks()).Next(Noon));
        return repo;
    }

    private PlanBranches Branches(SimulatedTestRepo repo, ICommandRunner commands, IResourceQueue queue) =>
        TestEngine.Branches(repo.Source.Open(repo.Root, new("test", "test@localhost")), repo.Source, commands, queue, _data, TimeSpan.FromMilliseconds(5));

    private static async Task Until(Func<bool> holds)
    {
        using var patience = new CancellationTokenSource(Soon);
        while (!holds())
        {
            await Task.Delay(TimeSpan.FromMilliseconds(10), patience.Token);
        }
    }

    private static bool AwaitsTurn(PlanLog log) => log.Read().OfType<ChecksBegun>().LastOrDefault()?.AwaitsTurn == true;

    [Fact]
    public async Task Two_plans_runs_of_one_check_take_turns_and_the_waiting_one_holds_no_claim()
    {
        using var repo = TwoPlans();
        var (one, two) = (new PlanLog(repo.Root, One), new PlanLog(repo.Root, Two));
        var checks = new SimulatedChecks();
        var held = checks.Table.Holds(Build);
        var (first, second) = (new Claims(), new Claims());

        var running = Branches(repo, checks, first).CheckAsync(one);
        await checks.Table.ArrivedAsync(Soon);
        var waiting = Branches(repo, checks, second).CheckAsync(two);
        await Until(() => AwaitsTurn(two));

        Assert.Equal(0, second.Asked);
        Assert.Single(checks.Table.CommandLines);
        var shown = new StringWriter();
        TestEngine.PlanCheck(repo.Root, shown, repo.Source).Show("TST-PL-2", TestEngine.Counting(repo.Root, repo.Source), dataFolder: null);
        Assert.Contains("build waiting its turn, since ", shown.ToString());

        held.Release();
        await Task.WhenAll(running, waiting).WaitAsync(Soon);

        Assert.True(second.Asked > 0);
        Assert.Contains(two.Read().OfType<ChecksBegun>().SkipWhile(begun => !begun.AwaitsTurn), begun => !begun.AwaitsTurn);
        Assert.Null(two.State().Owed);
        Assert.DoesNotContain("\"id\"", File.ReadAllText(Turns));
    }

    [Fact]
    public async Task A_plans_run_waiting_its_turn_is_stopped_when_its_branch_moves()
    {
        using var repo = TwoPlans();
        var (one, two) = (new PlanLog(repo.Root, One), new PlanLog(repo.Root, Two));
        var checks = new SimulatedChecks();
        var held = checks.Table.Holds(Build);
        var queue = new Claims();

        var running = Branches(repo, checks, new Claims()).CheckAsync(one);
        await checks.Table.ArrivedAsync(Soon);
        var waiting = Branches(repo, checks, queue).CheckAsync(two);
        await Until(() => AwaitsTurn(two));
        await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/u.txt", "more"))))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "u", Steps = ["TST-PL-2c"] });
        await waiting.WaitAsync(Soon);

        Assert.Single(two.Read().OfType<ChecksStopped>());
        Assert.Equal(0, queue.Asked);
        Assert.False(running.IsCompleted);
        held.Release();
        await running.WaitAsync(Soon);
    }

    private sealed class Claims : IResourceQueue
    {
        private int _asked;

        public int Asked => _asked;

        public ResourceBudget Budget { get; } = ResourceBudget.Of(1000, 4);

        public Task<IResourceClaim> ClaimAsync(ResourceRequest request, CancellationToken cancel = default, Action<QueuePlace>? queued = null)
        {
            Interlocked.Increment(ref _asked);
            return Task.FromResult<IResourceClaim>(new Claim());
        }

        private sealed class Claim : IResourceClaim
        {
            public string Id { get; } = Guid.NewGuid().ToString("N");

            public void Attach(System.Diagnostics.Process command)
            {
            }

            public void Dispose()
            {
            }
        }
    }
}
