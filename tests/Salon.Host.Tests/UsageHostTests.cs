using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

// On git: the server is built, which can be given no other source control.
[Trait("Tier", "process")]
public sealed class UsageHostTests : IAsyncLifetime
{
    private readonly TestRepo _repo = new(DefaultConfig with { Limit = new LimitConfig { Tokens = 1_000_000 } });
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "home-" + Guid.NewGuid().ToString("N")[..12]);
    private readonly HttpClient _http = new();
    private WebApplication _app = null!;

    public async Task InitializeAsync()
    {
        var attempt = Passing with { InputTokens = 1200, OutputTokens = 34 };
        await _repo.Driver(new FakeProvider(Script(attempt))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "spent" });
        _app = HostApp.Build(FixedRepositories.Of(_repo.Root, RealGit.Source), port: 0, RealGit.Source, desks: _data);
        await _app.StartAsync();
        var feed = _app.Services.GetRequiredService<FolderTaskFeed>();
        HeldTask.WaitFor(() => { feed.Refresh(); return feed.Tasks.Count == 1; }, "the task to be read");
        _http.BaseAddress = new Uri(_app.Urls.Single());
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _app.DisposeAsync();
        _repo.Dispose();
        try
        {
            Directory.Delete(_data, recursive: true);
        }
        catch (IOException)
        {
        }
    }

    [Fact]
    public async Task The_server_serves_the_usage_page_with_what_a_task_spent_and_the_limit_with_a_way_to_allow_more()
    {
        using var response = await _http.GetAsync("/usage");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("<title>Usage · salon</title>", html);
        Assert.Contains("<h1>Usage</h1>", html);
        Assert.Contains("By model", html);
        Assert.Contains("1,234", html);
        Assert.Contains("1,000,000", html);
        Assert.Contains("Allow more", html);
        Assert.DoesNotContain("No tokens reported yet.", html);
    }
}
