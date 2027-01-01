using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class SlowWorkTests : IDisposable
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private readonly TempFolder _data = new();
    private readonly HandTime _time = new() { From = Noon };

    public void Dispose() => _data.Dispose();

    private string SlowFile => Path.Combine(_data.Path, "slow-work.jsonl");

    private List<JsonElement> Lines() =>
        File.Exists(SlowFile) ? [.. File.ReadAllLines(SlowFile).Select(line => JsonDocument.Parse(line).RootElement)] : [];

    private static void Approve(SimulatedTestRepo repo, Address plan, string text)
    {
        var document = $"docs/salon/plans/{plan}-a-plan.md";
        repo.Write(document, text);
        repo.CommitPath(document, "A plan");
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**"], TimeProvider.System);
    }

    private static IRepository Open(SimulatedTestRepo repo, ISourceControl source) => source.Open(repo.Root, new("test", "test@localhost"));

    /// <summary>A repository with a gate that is shown, so that its landing can be approved.</summary>
    private static async Task<SimulatedTestRepo> Shown()
    {
        var repo = new SimulatedTestRepo(DefaultConfig);
        repo.ConfigureUserName("test");
        Approve(repo, One, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        var scheduler = TestEngine.PlanScheduler(repo.Root, repo.Source, new SimulatedChecks());
        await repo.DriverWithChecks(new FakeProvider(Script(Writes("src/ok.txt", "pass"))))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        scheduler.Next(Noon);
        Assert.Null(await scheduler.CheckAsync(One));
        Assert.NotNull(new PlanLog(repo.Root, One).State().Landing);
        return repo;
    }

    /// <summary>The person's approval, which lands outside any round, over a source that is slow at one call.</summary>
    private Landed Land(SimulatedTestRepo repo, string slowAt, int seconds, Exception? thenThrows = null)
    {
        var slowed = false;
        var source = new RecordingSourceControl(repo.Source)
        {
            Before = call =>
            {
                if (call == slowAt && !slowed)
                {
                    slowed = true;
                    _time.Advance(TimeSpan.FromSeconds(seconds));
                    if (thenThrows is not null)
                    {
                        throw thenThrows;
                    }
                }
            },
        };
        var landed = PlanLandings.Approve(Open(repo, source), One, _time, source, dataFolder: _data.Path);
        Assert.True(slowed);
        return landed;
    }

    [Theory]
    [InlineData(nameof(IRepository.AddWorkingCopy), 40_000, 0)]
    [InlineData(nameof(IRepository.FastForward), 0, 40_000)]
    public async Task A_slow_landing_is_recorded_with_the_time_up_to_its_tick_and_after_it(string slowAt, int toTick, int afterTick)
    {
        using var repo = await Shown();

        Assert.NotNull(Land(repo, slowAt, 40).Commit);

        var line = Assert.Single(Lines());
        Assert.Equal("landing", line.GetProperty("kind").GetString());
        Assert.Equal(Noon, line.GetProperty("began").GetDateTimeOffset());
        Assert.Equal(40_000, line.GetProperty("durationMs").GetInt64());
        Assert.Equal(Open(repo, repo.Source).MainRootFolder, line.GetProperty("repository").GetString());
        Assert.Equal("TST-PL-1", line.GetProperty("plan").GetString());
        Assert.True(line.GetProperty("ticked").GetBoolean());
        Assert.Equal(toTick, line.GetProperty("toTickMs").GetInt64());
        Assert.Equal(afterTick, line.GetProperty("afterTickMs").GetInt64());
    }

    [Fact]
    public async Task A_slow_landing_that_fails_before_its_tick_is_recorded_as_having_none_and_fails_as_it_did()
    {
        using var repo = await Shown();
        var failure = new SourceControlException("no working copy");

        Assert.Same(failure, Assert.Throws<SourceControlException>(() => Land(repo, nameof(IRepository.AddWorkingCopy), 40, failure)));

        var line = Assert.Single(Lines());
        Assert.False(line.GetProperty("ticked").GetBoolean());
        Assert.False(line.TryGetProperty("toTickMs", out _));
        Assert.False(line.TryGetProperty("afterTickMs", out _));
    }

    [Fact]
    public async Task A_landing_of_30_seconds_is_not_recorded()
    {
        using var repo = await Shown();

        Assert.NotNull(Land(repo, nameof(IRepository.FastForward), 30).Commit);

        Assert.False(File.Exists(SlowFile));
    }

    [Fact]
    public async Task A_record_that_cannot_be_written_does_not_stop_the_landing()
    {
        using var repo = await Shown();
        Directory.CreateDirectory(SlowFile);

        var landed = Land(repo, nameof(IRepository.FastForward), 40);

        Assert.NotNull(landed.Commit);
        Assert.Single(new PlanLog(repo.Root, One).Read().OfType<LandingMerged>());
    }

    [Fact]
    public void A_slow_taking_in_and_the_reading_it_is_in_are_recorded_for_their_plan_alone()
    {
        using var repo = new SimulatedTestRepo(DefaultConfig with { TakeInIntervalMinutes = 0 });
        repo.ConfigureUserName("test");
        Approve(repo, One, "# One\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        // Approved after the first, so its document's commit leaves only the first plan's branch behind.
        Approve(repo, Two, "# Two\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        var source = new RecordingSourceControl(repo.Source)
        {
            Before = call =>
            {
                if (call == nameof(IRepository.AdvanceBranch))
                {
                    _time.Advance(TimeSpan.FromSeconds(40));
                }
            },
        };
        var scheduler = TestEngine.PlanScheduler(repo.Root, source, new SimulatedChecks(), dataFolder: _data.Path, time: _time);

        scheduler.Next(Noon);

        Assert.Equal(
            [("takingIn", "TST-PL-1", 40_000L), ("reading", "TST-PL-1", 40_000L)],
            Lines().Select(line => (line.GetProperty("kind").GetString(), line.GetProperty("plan").GetString(), line.GetProperty("durationMs").GetInt64())));
        Assert.All(Lines(), line => Assert.Equal(Open(repo, repo.Source).MainRootFolder, line.GetProperty("repository").GetString()));
    }

    [Fact]
    public void The_record_keeps_the_newest_200_lines_and_one_it_cannot_read_stops_no_new_one()
    {
        File.WriteAllLines(SlowFile, ["oldest", "not JSON", .. Enumerable.Range(3, 198).Select(number => $"{{\"number\":{number}}}")]);

        using (SlowTiming.Reading(_data.Path, _time, "repository", One))
        {
            _time.Advance(TimeSpan.FromSeconds(40));
        }

        var lines = File.ReadAllLines(SlowFile);
        Assert.Equal(200, lines.Length);
        Assert.Equal("not JSON", lines[0]);
        Assert.Equal("reading", JsonDocument.Parse(lines[^1]).RootElement.GetProperty("kind").GetString());
    }
}
