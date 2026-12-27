using System.Reflection;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>What a reading of the Specialists asks of git, and that a change made beside it is seen.</summary>
public sealed class SpecialistCountsTests : IDisposable
{
    private const string Key = "one";
    private const int Cap = 1_000_000;

    private static readonly SalonConfig Config = DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>(DefaultConfig.Scopes) { ["given"] = new() { Paths = ["src/**"] } },
    };

    private readonly DataFolder _data = new();
    private readonly SimulatedTestRepo _repo = new(Config);
    private readonly Dictionary<string, int> _calls = [];
    private readonly FixedClock _clock = new();

    public SpecialistCountsTests()
    {
        _repo.ConfigureUserName("test");
        foreach (var name in new[] { "a", "b", "c", "d", "e" })
        {
            Define(name, "Move the data.", Cap);
        }

        _repo.Commit("define");
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public void A_reading_asks_git_for_no_more_files_or_lists_when_more_specialists_are_active()
    {
        int FilesAsked(int active)
        {
            _calls.Clear();
            var read = Read(Pictures(CountingSource.Over(_repo.Source, _calls)));
            Assert.Equal(active, read.Count(p => p.Phase == SpecialistPhase.Active && p.Spend is not null));
            return Files();
        }

        Activate("a", "b");
        var two = FilesAsked(2);
        Activate("c", "d", "e");

        Assert.Equal(two, FilesAsked(5));
    }

    [Fact]
    public void A_reading_at_a_head_that_has_not_moved_asks_git_for_no_file_or_list()
    {
        Activate("a", "b");
        var pictures = Pictures(CountingSource.Over(_repo.Source, _calls));
        Read(pictures);
        Assert.NotEqual(0, Files());
        _calls.Clear();

        Read(pictures);

        Assert.Equal(0, Files());
    }

    [Fact]
    public void A_definition_committed_by_git_and_its_cap_are_shown_by_the_next_reading()
    {
        Activate("a");
        var pictures = Pictures(_repo.Source);
        Assert.Equal(Cap, Of(Read(pictures), "a").Spend!.Cap);

        Define("a", "Move the data.", 7);
        Define("f", "Write the pages.", Cap);
        _repo.Commit("redefine");
        var read = Read(pictures);

        Assert.Equal(7, Of(read, "a").Spend!.Cap);
        Assert.Equal("Write the pages.", Of(read, "f").Goal);
    }

    [Fact]
    public void A_limit_edited_by_hand_and_not_committed_is_shown_by_the_next_reading()
    {
        Activate("a");
        var pictures = Pictures(_repo.Source);
        Limit(500);
        Assert.Equal(500, Of(Read(pictures), "a").Spend!.RepositoryLimit);

        Limit(900);

        Assert.Equal(900, Of(Read(pictures), "a").Spend!.RepositoryLimit);
    }

    [Fact]
    public void An_activation_written_by_another_process_is_shown_by_the_next_reading()
    {
        var pictures = Pictures(_repo.Source);
        Assert.Equal(SpecialistPhase.Inactive, Of(Read(pictures), "a").Phase);

        Activate("a");

        Assert.Equal(SpecialistPhase.Active, Of(Read(pictures), "a").Phase);
    }

    [Fact]
    public void Spending_written_by_another_process_is_shown_by_the_next_reading()
    {
        Activate("a", "b");
        Limit(5000);
        var pictures = Pictures(_repo.Source);
        Assert.Equal(0, Of(Read(pictures), "a").Spend!.Spent);

        var folder = SpecialistRoom.Folder(_data.Path, Key, "a");
        Directory.CreateDirectory(folder);
        var log = new EventStore(Path.Combine(folder, ConversationHost.LogFile));
        log.Append(new TurnStarted { Turn = 1, SessionId = "s", Fresh = true, Seq = 1, At = _clock.GetUtcNow() });
        log.Append(new TurnUsage { Turn = 1, InputTokens = 100, OutputTokens = 20, Seq = 2, At = _clock.GetUtcNow() });
        var read = Read(pictures);

        Assert.Equal((120, 120), (Of(read, "a").Spend!.Spent, Of(read, "a").Spend!.RepositorySpent));
        Assert.Equal((0, 120), (Of(read, "b").Spend!.Spent, Of(read, "b").Spend!.RepositorySpent));
    }

    [Fact]
    public void A_definition_committed_after_the_reading_asked_head_is_the_one_judged_under_the_next_lock()
    {
        Activate("a");
        var committed = false;
        var source = new StandSource(_repo.Source, (method, _, call) =>
        {
            var answer = call();
            if (method.Name == nameof(IRepository.Head) && !committed)
            {
                committed = true;
                Define("a", "Move the data.", 7);
                _repo.Commit("lower the cap");
            }

            return answer;
        });

        var read = Read(Pictures(source));

        Assert.Contains("definition-changed", Of(read, "a").Reasons);
    }

    [Fact]
    public void A_definition_is_loaded_again_once_the_records_of_ancestry_change_though_head_stands()
    {
        Activate("a");
        var records = "";
        var source = new StandSource(_repo.Source, (method, args, call) =>
            method.Name == nameof(IRepository.AncestryRecords) ? records
            : records.Length > 0 && method.Name == nameof(IRepository.ReadFileAt) && (string)args[1]! == DefinitionPath("a")
                ? Definition("a", "Move the data.", 7)
                : call());
        var pictures = Pictures(source);
        Assert.Equal(Cap, Of(Read(pictures), "a").Spend!.Cap);

        records = "a replaced commit";

        Assert.Equal(7, Of(Read(pictures), "a").Spend!.Cap);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_task_that_ended_is_not_among_the_waits_shown_before_any_look_has_ended_the_wait(bool paused)
    {
        Activate("a");
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing with
        {
            Files = new Dictionary<string, string> { ["src/made.txt"] = "made\n", ["src/ok.txt"] = "pass\n" },
        })));
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var task = TaskState.Fold(TaskArchive.OfMain(repository).Events("t").ReadFrom(0).Events).Address!;
        var events = new SpecialistEvents(_data.Path, TestEngine.Of<LandedWork>(_repo.Source, null));
        Assert.True(events.Wait(repository, "a", task, drop: false).Done);
        if (paused)
        {
            var file = Path.Combine(_data.Path, SpecialistActivations.FileName);
            File.WriteAllText(file, File.ReadAllText(file).Replace("\"paused\": false", "\"paused\": true", StringComparison.Ordinal));
        }

        var pictures = Pictures(_repo.Source);
        Assert.Equal([new SpecialistTaskLink("t", task)], Of(Read(pictures), "a").WaitsOn);

        await driver.DecideAsync("t", approve: false);

        var after = Of(Read(pictures), "a");
        Assert.Equal(paused ? SpecialistPhase.Paused : SpecialistPhase.Active, after.Phase);
        Assert.Empty(after.WaitsOn);
    }

    private static string DefinitionPath(string name) => $"docs/salon/specialists/{name}.json";

    private static string Definition(string name, string goal, long cap) => $$"""
        { "name": "{{name}}", "parent": "desk", "goal": "{{goal}}", "progress": "Started.", "territory": "given",
          "workflows": ["direct"], "cap": {{cap}} }
        """;

    private void Define(string name, string goal, long cap) => _repo.Write(DefinitionPath(name), Definition(name, goal, cap));

    private void Activate(params string[] names)
    {
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        foreach (var name in names)
        {
            Assert.Null(activations.Activate(repository, name, activations.Look(repository, name).Difference!).Refusal);
        }
    }

    private void Limit(long tokens) => _repo.WriteConfig(Config with { Limit = new LimitConfig { Tokens = tokens } });

    private SpecialistPictures Pictures(ISourceControl source) => TestEngine.Of<SpecialistPictures>(source, _clock);

    private IReadOnlyList<SpecialistPicture> Read(SpecialistPictures pictures) => pictures.Read(_data.Path, Key, _repo.Root);

    private static SpecialistPicture Of(IReadOnlyList<SpecialistPicture> read, string name) => read.Single(p => p.Name == name);

    private int Files() =>
        new[] { nameof(IRepository.ReadFileAt), nameof(IRepository.FileExistsAt), nameof(IRepository.ListFilesAt), nameof(IRepository.ListFilesUnder) }
            .Sum(call => SimulatedFeeds.Count(_calls, call));

    /// <summary>A fixed time, so that no period ends between what a test spends and its reading.</summary>
    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    private sealed class StandSource(ISourceControl inner, Func<MethodInfo, object?[], Func<object?>, object?> stand) : ISourceControl
    {
        public IReadOnlyList<string> RepositoryVariables => inner.RepositoryVariables;

        public bool BelongsToRepository(string folder) => inner.BelongsToRepository(folder);

        public IRepository Open(string folder, Signature author) => Stand.Over(inner.Open(folder, author), stand);
    }
}
