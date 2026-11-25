using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>The real server on a free port, asked for pages over HTTP. Prerendering puts the content in the response.</summary>
public sealed class HostTests : IAsyncLifetime
{
    private readonly TestRepo _repo = new();
    private readonly HttpClient _http = new();
    private WebApplication _app = null!;
    private RunResult _gate = null!;

    private static Workflow Reviewed => Templates.Load("reviewed");

    private Uri Address => new(_app.Urls.Single());

    private string Runs => $"/r/{_repo.Key()}/runs";

    public async Task InitializeAsync()
    {
        var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["src/page.html"] = "<b>bold</b>\n" }, InputTokens = 1200, OutputTokens = 34, Result = "Wrote <i>it</i>." };
        _gate = await _repo.Driver(new FakeProvider(Script(attempt))).StartAsync(Reviewed, new RunOptions { RunId = "at-gate", Task = "Add a page <script>alert(1)</script>" });
        await _repo.Driver(new FakeProvider(Script(Failing))).StartAsync(Reviewed, new RunOptions { RunId = "gave-up", Task = "Never passes" });

        _app = HostApp.Build(_repo.Root, port: 0);
        await _app.StartAsync();
        _http.BaseAddress = Address;
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        await _app.DisposeAsync();
        _repo.Dispose();
    }

    private async Task<string> Page(string path)
    {
        using var response = await _http.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadAsStringAsync();
    }

    [Fact]
    public async Task The_runs_page_lists_the_repositorys_runs()
    {
        var html = await Page("/");

        Assert.Contains("<title>Runs · salon</title>", html);
        Assert.Contains($"href=\"r/{_repo.Key()}/runs/at-gate\"", html);
        Assert.Contains($"href=\"r/{_repo.Key()}/runs/gave-up\"", html);
        Assert.Contains("Waiting on you", html);
        Assert.Contains("salon decide at-gate approve", html);
        Assert.Contains("Add a page &lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains(WebUtility.HtmlEncode(Path.GetFullPath(_repo.Root)), html);
    }

    [Fact]
    public async Task The_stylesheet_and_the_script_the_page_names_are_served_with_content()
    {
        var html = await Page("/");
        var stylesheet = Regex.Match(html, "<link rel=\"stylesheet\" href=\"([^\"]+)\"").Groups[1].Value;
        var script = Regex.Match(html, "<script src=\"([^\"]+)\"").Groups[1].Value;

        Assert.Matches(@"^_content/Salon\.UI/salon\..*css$", stylesheet);
        Assert.Matches(@"^_framework/blazor\.web\..*js$", script);
        Assert.Contains("--passed:", await Page(stylesheet));
        Assert.True((await Page(script)).Length > 50_000);
    }

    [Fact]
    public async Task A_run_page_shows_the_graph_and_the_step_the_run_is_at()
    {
        var html = await Page($"{Runs}/at-gate");

        Assert.Contains("<title>at-gate · salon</title>", html);
        Assert.Contains("<svg class=\"graph\"", html);
        Assert.Equal(4, Regex.Matches(html, "<g class=\"node ").Count);
        Assert.Contains("model-b", html);
        Assert.Contains("model-c", html);
        Assert.Contains("back 0 of 2", html);
        Assert.Contains("id=\"step-heading\">approve</h2>", html);
        Assert.Contains("salon/at-gate", html);
    }

    [Fact]
    public async Task The_address_can_name_the_step_and_the_tab_to_open()
    {
        var step = await Page($"{Runs}/at-gate?step=implement");
        var budget = await Page($"{Runs}/at-gate?tab=budget");
        var change = await Page($"{Runs}/at-gate?tab=change");
        var records = await Page($"{Runs}/at-gate?tab=records");
        var escalated = await Page($"{Runs}/gave-up?step=check");

        Assert.Contains("id=\"step-heading\">implement</h2>", step);
        Assert.Contains("Wrote &lt;i&gt;it&lt;/i&gt;.", step);
        Assert.Contains("1,200 in · 34 out", step);
        Assert.Contains("fake: implement attempt 1", step);
        Assert.Contains("<code>src/page.html</code>", step);

        Assert.Contains("id=\"budget-heading\"", budget);
        Assert.Contains("<b>1,234</b> tokens used", budget);

        Assert.Contains("<span class=\"add\">&#x2B;&lt;b&gt;bold&lt;/b&gt;</span>", change);
        Assert.DoesNotContain("<b>bold</b>", change);
        Assert.DoesNotContain("summary.md", change);

        Assert.Contains("stopped: gate", records);
        Assert.Contains("No outcome yet.", records);

        Assert.Contains("Escalated at step check.", escalated);
        Assert.Contains("id=\"step-heading\">check</h2>", escalated);
        Assert.Contains("exit 1", escalated);
    }

    [Theory]
    [InlineData("/runs/at-gate")]
    [InlineData("/r/no-such-repository/runs/at-gate")]
    [InlineData("/r/runs/at-gate")]
    [InlineData("/r/..%2F..%2Fx/runs/at-gate")]
    public async Task A_run_asked_for_without_its_repositorys_key_is_not_found(string path)
    {
        using var response = await _http.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("Add a page", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_key_in_another_case_is_not_the_repository()
    {
        using var response = await _http.GetAsync($"/r/{_repo.Key().ToUpperInvariant()}/runs/at-gate");

        Assert.Equal(_repo.Key().Any(char.IsLetter) ? HttpStatusCode.NotFound : HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task The_pages_name_the_repositorys_folder_and_claim_no_single_repository()
    {
        var runs = await Page("/");
        var run = await Page($"{Runs}/at-gate");

        Assert.Contains("1 repository", runs);
        Assert.DoesNotContain("read-only", runs);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(_repo.Root), runs);
        Assert.Contains($"Decide in a terminal in {System.Net.WebUtility.HtmlEncode(_repo.Root)}:", run);
    }

    [Fact]
    public async Task An_unknown_run_and_an_unknown_address_say_not_found()
    {
        using var unknown = await _http.GetAsync($"{Runs}/no-such-run");
        var run = await unknown.Content.ReadAsStringAsync();
        using var address = await _http.GetAsync("/no/such/page");
        using var traversal = await _http.GetAsync($"{Runs}/..%2F..%2Fsalon.json");

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Contains("Not found", run);
        Assert.Equal(HttpStatusCode.NotFound, address.StatusCode);
        Assert.Contains("Not found", await address.Content.ReadAsStringAsync());
        Assert.DoesNotContain("model-b", await traversal.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task It_listens_on_the_loopback_address_only()
    {
        Assert.Equal("127.0.0.1", Address.Host);
        Assert.Equal(Uri.UriSchemeHttp, Address.Scheme);
        Assert.NotEqual(0, Address.Port);

        var others = Dns.GetHostAddresses(Dns.GetHostName()).Where(a => a.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a));
        foreach (var other in others)
        {
            using var socket = new TcpClient();
            await Assert.ThrowsAnyAsync<SocketException>(() => socket.ConnectAsync(other, Address.Port).WaitAsync(TimeSpan.FromSeconds(5)));
        }
    }

    [Theory]
    [InlineData("evil.example", HttpStatusCode.BadRequest)]
    [InlineData("localhost", HttpStatusCode.OK)]
    [InlineData("127.0.0.1", HttpStatusCode.OK)]
    public async Task A_request_under_another_host_name_is_refused(string host, HttpStatusCode expected)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/");
        request.Headers.Host = $"{host}:{Address.Port}";

        using var response = await _http.SendAsync(request);

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("http://evil.example", HttpStatusCode.Forbidden)]
    [InlineData("null", HttpStatusCode.Forbidden)]
    [InlineData("http://127.0.0.1:1", HttpStatusCode.Forbidden)]
    [InlineData("http://localhost:{port}", HttpStatusCode.Forbidden)]
    [InlineData("https://127.0.0.1:{port}", HttpStatusCode.Forbidden)]
    [InlineData("file://127.0.0.1:{port}", HttpStatusCode.Forbidden)]
    [InlineData("http://127.0.0.1:{port}", HttpStatusCode.OK)]
    public async Task A_request_sent_by_a_page_that_is_not_this_servers_own_is_refused(string origin, HttpStatusCode expected)
    {
        foreach (var path in new[] { "/", $"{Runs}/at-gate", "/_blazor/negotiate?negotiateVersion=1" })
        {
            using var request = new HttpRequestMessage(path.StartsWith("/_blazor", StringComparison.Ordinal) ? HttpMethod.Post : HttpMethod.Get, path);
            request.Headers.Add("Origin", origin.Replace("{port}", Address.Port.ToString()));

            using var response = await _http.SendAsync(request);

            Assert.Equal(expected, response.StatusCode);
        }
    }

    [Theory]
    [InlineData("GET / HTTP/1.1\r\nHost:\r\nConnection: close\r\n\r\n")]
    [InlineData("GET / HTTP/1.0\r\n\r\n")]
    public async Task A_request_that_names_no_host_is_refused(string request)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(IPAddress.Loopback, Address.Port);
        var stream = client.GetStream();
        await stream.WriteAsync(System.Text.Encoding.ASCII.GetBytes(request));
        using var reader = new StreamReader(stream);

        var status = await reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Contains(" 400 ", status);
    }

    [Fact]
    public async Task Serving_pages_changes_nothing_in_the_repository()
    {
        string[] Fingerprint() =>
        [
            string.Join('\n', _repo.Status()),
            _repo.Git("for-each-ref", "--format=%(refname) %(objectname)"),
            _repo.Git("worktree", "list", "--porcelain"),
            string.Join('\n', Directory.EnumerateFiles(_repo.RunsDirectory, "*", SearchOption.AllDirectories).Order().Select(f => $"{f} {new FileInfo(f).Length} {File.GetLastWriteTimeUtc(f).Ticks}")),
        ];
        var before = Fingerprint();

        foreach (var path in new[] { "/", $"{Runs}/at-gate", $"{Runs}/at-gate?tab=change", $"{Runs}/at-gate?tab=records", $"{Runs}/at-gate?tab=budget", $"{Runs}/gave-up?tab=records", $"{Runs}/gave-up?tab=change" })
        {
            await Page(path);
        }

        await Task.Delay(FolderRunFeed.Interval * 3);
        Assert.Equal(before, Fingerprint());
    }
}

public class HostSourceTests
{
    [Fact]
    public void The_host_writes_no_file_and_starts_no_process()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Salon.slnx")))
        {
            directory = directory.Parent;
        }

        var source = Path.Combine(directory.FullName, "src", "Salon.Host");
        var files = Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories)
            .Where(f => Path.GetExtension(f) is ".cs" or ".razor" && !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"))
            .ToList();
        string[] forbidden =
        [
            "File.", "FileStream", "FileInfo", "StreamWriter", "Directory.Create", "Directory.Delete", "Directory.Move", "DirectoryInfo",
            "Process", "Driver", "EventStore.Append", ".Append(",
        ];

        Assert.Contains(files, f => f.EndsWith("FolderRunFeed.cs", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("HostApp.cs", StringComparison.Ordinal));
        Assert.All(files, f => Assert.All(forbidden, word => Assert.DoesNotContain(word, File.ReadAllText(f))));
    }

    [Fact]
    public void The_host_holds_no_page()
    {
        var pages = typeof(HostApp).Assembly.GetTypes().Where(t => t.GetCustomAttributes(typeof(Microsoft.AspNetCore.Components.RouteAttribute), inherit: false).Length > 0);

        Assert.Empty(pages);
    }
}
