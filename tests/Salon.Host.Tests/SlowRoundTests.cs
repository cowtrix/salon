using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.SourceControl;
using Salon.UI;

namespace Salon.Host.Tests;

/// <summary>What the server records of a round that was slow, and of what was slow in it.</summary>
public sealed class SlowRoundTests : IDisposable
{
    private static readonly Address First = new("TST", "PL", 1);
    private static readonly Address Second = new("TST", "PL", 2);

    private readonly SimulatedTestRepo _repo = new();
    private readonly DataFolder _data = new();
    private readonly HandTime _time = new() { From = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero) };

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private string SlowFile => Path.Combine(_data.Path, "slow-work.jsonl");

    private List<JsonElement> Lines() => [.. File.ReadAllLines(SlowFile).Select(line => JsonDocument.Parse(line).RootElement)];

    [Fact]
    public async Task A_slow_round_names_the_part_that_took_longest_and_the_repository_it_ran_in()
    {
        using var other = new SimulatedTestRepo(beside: _repo);
        const string Text = "# A plan\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
        Approve(_repo, First, Text);
        Approve(other, First, Text);
        var list = new RepositoryList(_data.Path, _repo.Source);
        var here = list.Add(_repo.Root);
        var there = list.Add(other.Root);
        var commands = new SlowCommands(repository => _time.Advance(TimeSpan.FromSeconds(repository == there.Key ? 20 : 5)));
        // Each repository is set up for less than its steps' start takes in the second, and no part alone is slow.
        var runner = Runner(_repo.Source, commands, () => _time.Advance(TimeSpan.FromSeconds(15)), here, there);

        await runner.RunOnceAsync();

        var line = Assert.Single(Lines());
        Assert.Equal("round", line.GetProperty("kind").GetString());
        Assert.Equal(55_000, line.GetProperty("durationMs").GetInt64());
        Assert.Equal("ready steps", line.GetProperty("part").GetString());
        Assert.Equal(there.Path, line.GetProperty("repository").GetString());
        Assert.False(line.TryGetProperty("plan", out _));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_slow_landing_in_a_round_is_recorded_with_its_reading_and_round_and_an_unwritable_record_stops_none(bool writable)
    {
        _repo.Write($"docs/salon/plans/{First}-first.md", "# First\n\nTerritory: src/**\n\n- [ ] [[a]] {gate} Land.\n");
        _repo.Write($"docs/salon/plans/{Second}-second.md", "# Second\n\nTerritory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("Two plans");
        PlanApprovals.Approve(_repo.Root, _repo.Source, First, 1_000_000, ["src/**"], TimeProvider.System);
        PlanApprovals.Approve(_repo.Root, _repo.Source, Second, 1_000_000, ["src/**"], TimeProvider.System);
        var log = new PlanLog(_repo.Root, First);
        var commit = _repo.Head();
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "a", Commit = commit });
        log.Append(TimeProvider.System, _ => new LandingApproved { Gate = "a", Commit = commit, By = "person" });
        if (!writable)
        {
            Directory.CreateDirectory(SlowFile);
        }

        var source = new Standing(_repo.Source, (method, _, call) =>
        {
            if (method.Name == nameof(IRepository.FastForward))
            {
                _time.Advance(TimeSpan.FromSeconds(40));
            }

            return call();
        });
        var commands = new SlowCommands(_ => { });
        var runner = Runner(source, commands, () => { }, new RepositoryList(_data.Path, _repo.Source).Add(_repo.Root));

        await runner.RunOnceAsync();
        await runner.RunOnceAsync();
        await runner.Checks;

        Assert.Single(log.Read().OfType<LandingMerged>());
        Assert.Contains("TST-PL-2a", commands.Started);
        if (writable)
        {
            Assert.Equal(
                [("landing", "TST-PL-1", null), ("reading", "TST-PL-1", null), ("round", null, "plans")],
                Lines().Select(line => (Text(line, "kind"), Text(line, "plan"), Text(line, "part"))));
        }

        static string? Text(JsonElement line, string name) => line.TryGetProperty(name, out var value) ? value.GetString() : null;
    }

    private static void Approve(SimulatedTestRepo repo, Address plan, string text)
    {
        repo.Write($"docs/salon/plans/{plan}-a-plan.md", text);
        repo.Commit("A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1_000_000, ["src/**"], TimeProvider.System);
    }

    private PlanRunner Runner(ISourceControl source, SlowCommands commands, Action scheduling, params ListedRepository[] repositories) =>
        new(
            new FixedRepositories(repositories),
            commands,
            TestEngine.Of<PlanSchedulerFactory>(source, _time),
            TestEngine.Of<RetryWaitsFactory>(source, _time),
            TestEngine.Of<LimitResetsFactory>(source, _time),
            TestEngine.Of<StalledTasksFactory>(source, _time),
            TestEngine.Of<SpendingLimitFactory>(source, _time),
            TestEngine.Of<PauseChecksFactory>(source, _time),
            _time,
            resources: null,
            _data.Path)
        {
            Gone = _ => false,
            Scheduling = scheduler =>
            {
                scheduler.AnswerChecks();
                scheduling();
            },
        };

    private sealed class SlowCommands(Action<string> during) : IPlanCommands
    {
        public List<string> Started { get; } = [];

        public Task<CommandOutcome> StartStepAsync(string repository, StepToStart step)
        {
            Started.Add(step.Step);
            during(repository);
            return Task.FromResult(new CommandOutcome(true, ""));
        }
    }

}
