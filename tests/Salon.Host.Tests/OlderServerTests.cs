using Bunit;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.UI;
using Salon.UI.Components;

namespace Salon.Host.Tests;

public sealed class OlderServerTests : BunitContext
{
    private const string Built = "aaaaaaaaaaaa";
    private const string Installed = "bbbbbbbbbbbb";

    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "older-" + Guid.NewGuid().ToString("N")[..12]);

    public OlderServerTests()
    {
        Directory.CreateDirectory(_data);
        File.WriteAllText(Path.Combine(_data, MachineBudget.FileName), """{ "memoryMb": 6144, "cpus": 8 }""");
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddScoped<OptionalParts>();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        try
        {
            Directory.Delete(_data, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    private void Install(string text) => File.WriteAllText(Path.Combine(_data, "current"), text + "\n");

    private MachineFeed Feed(string running)
    {
        var feed = new MachineFeed(
            _data, new NoTasks(), budget => new ResourceQueue(_data, budget, TimeProvider.System),
            interval: TimeSpan.FromMilliseconds(20), served: Program.Served(running, _data));
        Services.AddSingleton<IMachineFeed>(feed);
        return feed;
    }

    // Above the tests: TestTierTests would count these members as starting salon beside the test that does.
    private sealed class NoTasks : ITaskFeed
    {
        public IReadOnlyList<RepositoryView> Repositories => [];

        public string? Problem => null;

        public IReadOnlyList<TaskView> Tasks => [];

        public event Action? Changed
        {
            add { }
            remove { }
        }

        public IReadOnlyList<TaskView> Archived => [];

        public TaskView? Find(string repository, string taskId) => null;

        public Task<string?> ChangeAsync(string repository, string taskId) => Task.FromResult<string?>(null);

        public Task<string?> RecordAsync(string repository, string taskId, string fileName) => Task.FromResult<string?>(null);
    }

    [Fact]
    public async Task An_install_made_under_a_running_server_is_told_on_the_page()
    {
        Install(Built);
        var feed = Feed(Built);
        await feed.StartAsync(CancellationToken.None);
        try
        {
            var machine = Render<MachineBlock>();
            var bar = Render<OlderServerLine>();
            Assert.Empty(machine.FindAll(".machine-flag"));
            Assert.Empty(bar.Markup.Trim());

            Install(Installed);

            var wait = TimeSpan.FromSeconds(30);
            machine.WaitForAssertion(() => Assert.Single(machine.FindAll(".machine-flag")), wait);
            // Through the renderer's own queue, so that the press is over before the panel is looked for.
            await machine.InvokeAsync(() => machine.Find(".machine-toggle").Click());
            var told = machine.Find(".machine-panel .problem").TextContent;
            Assert.Contains(Built, told);
            Assert.Contains(Installed, told);
            Assert.Contains("Start the server again", told);
            bar.WaitForAssertion(() => Assert.Equal(told, bar.Find(".older-server").TextContent), wait);
        }
        finally
        {
            await feed.StopAsync(CancellationToken.None);
        }
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Built)]
    [InlineData("half a na")]
    public void No_difference_that_can_be_read_tells_nothing(string? current)
    {
        if (current is not null)
        {
            Install(current);
        }

        var feed = Feed(Built);
        feed.Refresh();

        Assert.Null(feed.Machine.Older);
    }

    [Fact]
    public void A_server_from_the_source_tree_says_nothing()
    {
        Install(Installed);
        var feed = Feed("dev");
        feed.Refresh();

        Assert.Null(feed.Machine.Older);
    }

    [Fact]
    public void A_budget_that_cannot_be_read_is_still_told_beside_the_old_build()
    {
        File.WriteAllText(Path.Combine(_data, MachineBudget.FileName), "not a budget");
        Install(Installed);
        var feed = Feed(Built);
        feed.Refresh();

        var machine = Render<MachineBlock>();
        machine.Find(".machine-toggle").Click();

        Assert.NotNull(feed.Machine.Problem);
        Assert.Equal(
            [feed.Machine.Problem, feed.Machine.Older!.Said],
            machine.FindAll(".machine-panel .problem").Select(p => p.TextContent));
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task The_server_as_it_is_built_hands_the_build_in_use_to_the_page()
    {
        using var repo = new SimulatedTestRepo();
        var program = Served.With(FixedRepositories.Of(repo.Root, repo.Source), repo.Source, data: _data);
        program.AddSingleton(Program.Served(Built, _data)!);
        await using var app = HostApp.Build(program, port: 0);
        Install(Installed);

        app.Services.GetRequiredService<MachineFeed>().Refresh();

        Assert.Equal(new OlderServer(Built, Installed), app.Services.GetRequiredService<IMachineFeed>().Machine.Older);
    }
}
