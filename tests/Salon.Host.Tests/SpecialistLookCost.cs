using System.Globalization;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Xunit.Abstractions;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>
/// What one quiet look at the Specialists of two repositories costs: printed, and never judged. It must not depend on
/// how the product reads, so that the same harness gives the figures from before a change and from after it. Code
/// that lacks <see cref="SpecialistActivations.Counting"/> gives no figure for what it counts.
/// </summary>
[Trait("Tier", "slow")]
public sealed class SpecialistLookCost : IDisposable
{
    private static readonly string[] Names = ["a", "b", "c", "d"];

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
    };

    private readonly ITestOutputHelper _output;
    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _one = new(Config);
    private readonly SimulatedTestRepo _two;
    private readonly FixedClock _clock = new();

    public SpecialistLookCost(ITestOutputHelper output)
    {
        _output = output;
        _two = new(Config, beside: _one);
    }

    public void Dispose()
    {
        _two.Dispose();
        _one.Dispose();
        _data.Dispose();
    }

    [Fact]
    public void What_a_quiet_look_at_the_specialists_costs_is_printed()
    {
        var calls = new Dictionary<string, int>();
        var source = CountingSource.Over(_one.Source, calls);
        (string Key, SimulatedTestRepo Repo)[] repositories = [("one", _one), ("two", _two)];
        foreach (var (_, repo) in repositories)
        {
            Activate(repo);
        }

        var pictures = TestEngine.Of<SpecialistPictures>(source, _clock);
        var news = repositories.Select(r => TestEngine.OwnerNews(_data.Path, r.Key, r.Repo.Root, source, _clock)).ToList();
        void Reading()
        {
            foreach (var (key, repo) in repositories)
            {
                Assert.Equal(Names.Length, pictures.Read(_data.Path, key, repo.Root).Count);
            }
        }

        void Round()
        {
            foreach (var each in news)
            {
                Assert.Empty(each.SpecialistTurnsDue());
            }
        }

        for (var warming = 0; warming < 3; warming++)
        {
            Reading();
            Round();
        }

        Say($"Two repositories with {Names.Length} active Specialists each, on the simulated repository; nothing waits and nothing changed.");
        Say("Bytes are GC.GetAllocatedBytesForCurrentThread: what other threads and native code allocate is left out, and");
        Say("what the simulated repository and the counting of its calls allocate is in.");
        Say("Other files opened are not counted.");
        Measure("SpecialistPictures.Read", Reading, calls);
        Measure("SpecialistTurnsDue", Round, calls);
    }

    private void Measure(string name, Action look, Dictionary<string, int> calls)
    {
        calls.Clear();
        var before = GC.GetAllocatedBytesForCurrentThread();
        look();
        var allocated = GC.GetAllocatedBytesForCurrentThread() - before;

        // Counted in a second quiet look, so that the counting adds nothing to the bytes of the first.
        var reads = new List<SpecialistRead>();
        var git = calls.ToDictionary();
        SpecialistActivations.Counting.Value = reads.Add;
        look();
        SpecialistActivations.Counting.Value = null;
        calls = git;
        var asked = calls.Where(c => !c.Key.Contains(' ')).OrderBy(c => c.Key, StringComparer.Ordinal).ToList();

        Say("");
        Say($"One quiet {name}, both repositories:");
        Say(string.Create(CultureInfo.InvariantCulture, $"  bytes allocated: {allocated}"));
        Say($"  calls to git: {asked.Sum(c => c.Value)} ({string.Join(", ", asked.Select(c => $"{c.Key} {c.Value}"))})");
        Say($"  opens of the activations file: {reads.Count(r => r == SpecialistRead.File)}");
        Say($"  takings of its lock: {reads.Count(r => r == SpecialistRead.Lock)}");
        Say($"  loads of definitions: {reads.Count(r => r == SpecialistRead.Definitions)}");
    }

    private void Activate(SimulatedTestRepo repo)
    {
        repo.ConfigureUserName("test");
        foreach (var name in Names)
        {
            repo.Write($"docs/salon/specialists/{name}.json", $$"""
                { "name": "{{name}}", "parent": "desk", "goal": "Move the data.", "progress": "Started.", "territory": "given",
                  "workflows": ["direct"], "cap": 1000000 }
                """);
        }

        repo.Commit("define");
        var repository = repo.Source.Open(repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        var events = new SpecialistEvents(_data.Path, TestEngine.Of<LandedWork>(repo.Source));
        foreach (var name in Names)
        {
            Assert.Null(activations.Activate(repository, name, activations.Look(repository, name).Difference!).Refusal);

            // The activation's own reason is handled, so that nothing waits.
            events.Handled(repository, name, events.Take(repository, name)!.Number);
        }
    }

    private void Say(string line) => _output.WriteLine(line);

    /// <summary>A fixed time, so that nothing comes due between two looks.</summary>
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
