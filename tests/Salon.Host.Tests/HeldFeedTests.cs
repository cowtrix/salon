using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using Microsoft.Extensions.DependencyInjection;

namespace Salon.Host.Tests;

/// <summary>A feed whose list of repositories the test sets.</summary>
internal sealed class ListFeed : ITaskFeed
{
    public IReadOnlyList<RepositoryView> Repositories { get; private set; } = [];

    public string? Problem => null;

    public IReadOnlyList<TaskView> Tasks => [];

    public event Action? Changed;

    public void List(params RepositoryView[] repositories)
    {
        Repositories = repositories;
        Changed?.Invoke();
    }

    public TaskView? Find(string repository, string taskId) => null;

    public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);

    public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);
}

internal sealed class SetTime(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;

    public override DateTimeOffset GetUtcNow() => Now;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
}

public sealed class HeldFeedTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2026, 11, 25, 12, 0, 0, TimeSpan.Zero);

    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", "held-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly string _data;
    private readonly ListFeed _tasks = new();
    private readonly SetTime _time = new(Noon);

    public HeldFeedTests()
    {
        _data = Path.Combine(_root, "data");
        Directory.CreateDirectory(_data);
        Limit(1_000);
        _tasks.List(new RepositoryView("one", _root));
    }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private void Write(string path, string text)
    {
        var full = Path.Combine(_root, path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, text);
    }

    private void Limit(long tokens) => Write(SalonConfig.RelativePath, SalonJson.Serialize(new SalonConfig
    {
        Models = new Dictionary<string, string> { ["cheap"] = "model-a" },
        Checks = new Dictionary<string, string> { ["build"] = "build" },
        Prefix = "TST",
        Limit = new LimitConfig { Tokens = tokens },
    }));

    private void Allowance(long tokens) => Write(
        Path.Combine("data", SpendingLimit.AllowedFileName),
        $$"""[{ "repository": {{System.Text.Json.JsonSerializer.Serialize(Path.GetFullPath(_root))}}, "from": "2026-11-25T08:00:00+00:00", "tokens": {{tokens}} }]""");

    private static Func<int> Told(HeldFeed feed)
    {
        var told = 0;
        feed.Changed += () => told++;
        return () => told;
    }

    [Fact]
    public void A_changed_configuration_or_allowance_is_seen_only_after_a_reading_which_raises_a_change()
    {
        var usage = new UsageFeed(_tasks, null, _time, TestEngine.Of<SpendingLimitFactory>(new Salon.SourceControl.Simulated.SimulatedSourceControl(), _time), _data);
        usage.Refresh();
        var told = Told(usage);

        Limit(2_000);
        Allowance(5);
        Assert.Equal((1_000, 0), (usage.Config("one")!.Limit!.Tokens, usage.Allowed("one")));

        Assert.True(usage.Refresh());
        Assert.Equal((2_000, 5), (usage.Config("one")!.Limit!.Tokens, usage.Allowed("one")));
        Assert.False(usage.Refresh());
        Assert.Equal(1, told());
    }

    // The feed tells one reading of a configuration from the next by SalonJson.Serialize, so a setting it did not
    // write would change with no word to the page.
    [Theory]
    [InlineData("""{ "models": { "cheap": { "id": "a", "weight": 2 } } }""", """{ "models": { "cheap": { "id": "a", "weight": 3 } } }""")]
    [InlineData("""{ "checks": { "test": { "run": "t" } } }""", """{ "checks": { "test": { "run": "t", "reads": "dotnet-test" } } }""")]
    [InlineData("""{ "checks": { "test": { "run": "t", "claims": { "cpus": 2 } } } }""", """{ "checks": { "test": { "run": "t", "claims": { "cpus": 4 } } } }""")]
    [InlineData("""{ "checks": { "test": { "run": "t" } } }""", """{ "checks": { "test": { "run": "t", "ignores": ["docs/**"] } } }""")]
    [InlineData("""{ "checks": { "test": { "run": "t" } }, "landing": ["test"] }""", """{ "checks": { "test": { "run": "t", "landing": true } }, "landing": ["test"] }""")]
    [InlineData("""{ "checks": { "test": { "run": "t" } } }""", """{ "checks": { "test": { "run": "t", "alone": true } } }""")]
    [InlineData("{}", """{ "rights": { "web-read": { "hosts": ["example.org"] } } }""")]
    [InlineData("{}", """{ "scopes": { "code": { "paths": ["src/**"] } } }""")]
    public void A_change_to_any_one_setting_of_a_configuration_raises_a_change(string before, string after)
    {
        Write(SalonConfig.RelativePath, before);
        var usage = new UsageFeed(_tasks, null, _time, TestEngine.Of<SpendingLimitFactory>(new Salon.SourceControl.Simulated.SimulatedSourceControl(), _time), _data);
        usage.Refresh();
        Assert.NotNull(usage.Config("one"));

        Write(SalonConfig.RelativePath, after);

        // A refused file is a change too, so each side must have been read.
        Assert.True(usage.Refresh());
        Assert.NotNull(usage.Config("one"));
        Assert.False(usage.Refresh());
    }

    [Fact]
    public void An_allowance_ends_with_its_period_with_no_file_changed()
    {
        Allowance(5);
        var usage = new UsageFeed(_tasks, null, _time, TestEngine.Of<SpendingLimitFactory>(new Salon.SourceControl.Simulated.SimulatedSourceControl(), _time), _data);
        usage.Refresh();
        Assert.Equal(5, usage.Allowed("one"));

        _time.Now = Noon.AddHours(5);

        Assert.Equal(0, usage.Allowed("one"));
        Assert.True(usage.Refresh());
    }

    [Fact]
    public void Nothing_is_said_of_a_repository_until_it_has_been_read()
    {
        var usage = new UsageFeed(_tasks, null, _time, TestEngine.Of<SpendingLimitFactory>(new Salon.SourceControl.Simulated.SimulatedSourceControl(), _time), _data);

        Assert.False(usage.Knows("one"));
        usage.Refresh();
        Assert.True(usage.Knows("one"));
    }

    [Fact]
    public void A_repository_added_to_the_list_is_read_without_being_asked_for()
    {
        _tasks.List();
        var usage = new UsageFeed(_tasks, null, _time, TestEngine.Of<SpendingLimitFactory>(new Salon.SourceControl.Simulated.SimulatedSourceControl(), _time), _data);
        usage.Refresh();

        _tasks.List(new RepositoryView("one", _root));

        Assert.True(SpinWait.SpinUntil(() => usage.Config("one") is not null, TimeSpan.FromSeconds(30)));
    }

    [Fact]
    public void A_changed_store_of_passes_is_seen_only_after_a_reading_which_raises_a_change()
    {
        var feed = new UnchangedPassFeed(_tasks, _data);
        Assert.Empty(feed.Passes()!);
        feed.Refresh();
        var told = Told(feed);

        Write(Path.Combine("data", UnchangedPassStore.FileName), "not a store");
        Assert.Empty(feed.Passes()!);

        Assert.True(feed.Refresh());
        Assert.Null(feed.Passes());
        Assert.False(feed.Refresh());
        Assert.Equal(1, told());
    }

}

public sealed class HeldWorkflowFeedTests
{
    [Fact]
    public void A_workflow_added_to_the_folder_is_offered_only_after_a_reading_which_raises_a_change()
    {
        using var repo = new SimulatedTestRepo();
        var list = FixedRepositories.Of(repo.Root, repo.Source);
        var key = list.Read().Single().Key;
        var tasks = new ListFeed();
        tasks.List(new RepositoryView(key, repo.Root));
        var feed = new WorkflowFeed(tasks, new MachineCommands(list, null, repo.Source, TestEngine.Of<OwnerRoomFactory>(repo.Source), TestEngine.Of<DeskRoomFactory>(repo.Source), TestEngine.Of<SpecialistRoomFactory>(repo.Source), TestEngine.Of<SpendingLimitFactory>(repo.Source), "dotnet", [], archive: null, dataFolder: null, pauses: null, TimeProvider.System));
        feed.Refresh();
        var told = 0;
        feed.Changed += () => told++;
        var before = feed.Of(key);

        repo.Write("docs/salon/workflows/mine.json", "{}");
        Assert.Equal(before, feed.Of(key));

        Assert.True(feed.Refresh());
        Assert.Equal(before.Append("mine.json").Order(), feed.Of(key).Order());
        Assert.False(feed.Refresh());
        Assert.Equal(1, told);
    }
}

[Trait("Tier", "process")]
public sealed class HeldFeedRepositoryTests
{
    [Fact]
    public async Task What_the_page_allows_is_read_again_without_waiting_for_the_timer()
    {
        using var repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with { Limit = new LimitConfig { Tokens = 1_000 } });
        using var temp = new TempFolder();
        var data = temp.Path;
        var list = FixedRepositories.Of(repo.Root, repo.Source);
        var key = list.Read().Single().Key;

        // The app is not started, so no timer reads.
        await using var app = HostApp.Build(Served.With(list, repo.Source, data: data), port: 0);
        var usage = app.Services.GetRequiredService<IUsageFeed>();
        Until.True(() => { app.Services.GetRequiredService<FolderTaskFeed>().Refresh(); return usage.Config(key) is not null; }, "the configuration to be read");

        Assert.Null(await app.Services.GetRequiredService<ISpendingCommands>().AllowAsync(key, 5));

        Until.True(() => usage.Allowed(key) == 5, "what was allowed to show");
    }
}
