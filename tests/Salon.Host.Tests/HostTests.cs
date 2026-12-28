using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The real server on a free port, asked for pages over HTTP. Prerendering puts the content in the response.</summary>
[Trait("Tier", "process")]
public sealed class HostTests(HostTests.Served served) : IClassFixture<HostTests.Served>
{
    /// <summary>
    /// A repository with one task at its gate and one that gave up, and the server over it. The class's tests
    /// share one, so none of them may write to the repository, its tasks or anything the server holds.
    /// </summary>
    public sealed class Served : IAsyncLifetime
    {
        private WebApplication _app = null!;

        internal SimulatedTestRepo Repo { get; } = new();

        public HttpClient Http { get; } = new();

        public TaskResult Gate { get; private set; } = null!;

        public Uri Address => new(_app.Urls.Single());

        public string Tasks => $"/r/{Repo.Key()}/tasks";

        public async Task InitializeAsync()
        {
            var reviewed = Templates.Load("reviewed");
            var attempt = new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["src/page.html"] = "<b>bold</b>\n" }, InputTokens = 1200, OutputTokens = 34, Result = "Wrote <i>it</i>." };
            Gate = await Repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(reviewed, new TaskOptions { TaskId = "at-gate", Description = "Add a page <script>alert(1)</script>" });
            await Repo.DriverWithChecks(new FakeProvider(Script(Failing))).StartAsync(reviewed, new TaskOptions { TaskId = "gave-up", Description = "Never passes" });

            _app = HostApp.Build(Tests.Served.With(FixedRepositories.Of(Repo.Root, Repo.Source), Repo.Source), port: 0);
            await _app.StartAsync();
            var feed = _app.Services.GetRequiredService<FolderTaskFeed>();
            Until.True(() => { feed.Refresh(); return feed.Tasks.Count == 2; }, "the tasks to be read");
            Http.BaseAddress = Address;
        }

        public async Task DisposeAsync()
        {
            Http.Dispose();
            await _app.DisposeAsync();
            Repo.Dispose();
        }

        public async Task<string> Page(string path)
        {
            using var response = await Http.GetAsync(path);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await response.Content.ReadAsStringAsync();
        }
    }

    private readonly SimulatedTestRepo _repo = served.Repo;
    private readonly HttpClient _http = served.Http;

    private Uri Address => served.Address;

    private string Tasks => served.Tasks;

    private Task<string> Page(string path) => served.Page(path);

    [Fact]
    public async Task The_tasks_page_lists_the_repositorys_tasks()
    {
        var html = await Page("/list");

        Assert.Contains("<title>All tasks · salon</title>", html);
        Assert.Contains($"href=\"r/{_repo.Key()}/tasks/at-gate\"", html);
        Assert.Contains($"href=\"r/{_repo.Key()}/tasks/gave-up\"", html);
        Assert.Contains("Waiting on you", html);
        Assert.Contains("Add a page &lt;script&gt;alert(1)&lt;/script&gt;", html);
        Assert.DoesNotContain("<script>alert(1)</script>", html);
        Assert.Contains(WebUtility.HtmlEncode(Path.GetFullPath(_repo.Root)), html);
    }

    [Fact]
    public async Task The_root_draws_the_sidebar_and_nothing_of_either_skin_until_it_is_live_and_leads_on()
    {
        var html = await Page("/");

        Assert.Contains("<title>salon</title>", html);
        Assert.Contains("aria-label=\"Repositories\"", html);
        // salon.css lays out a skin's plane by the `plane` class: the list draws none, and no task is in the page yet.
        Assert.DoesNotContain("class=\"plane\"", html);
        Assert.DoesNotContain("at-gate", html);
    }

    [Fact]
    public async Task The_plane_page_has_the_sidebar_and_the_plane_with_no_mark_drawn_until_it_is_live()
    {
        var html = await Page("/plane");

        Assert.Contains("<title>salon</title>", html);
        Assert.Contains("aria-label=\"Repositories\"", html);
        // salon.css lays out the plane by this class.
        Assert.Contains("class=\"plane\"", html);
        Assert.DoesNotContain("at-gate", html);
        Assert.Contains("href=\"plane\"", html);
    }

    [Fact]
    public async Task A_task_selected_in_the_address_is_prerendered_in_the_column_with_how_to_decide_it()
    {
        var html = await Page($"/list?at={Uri.EscapeDataString($"{_repo.Key()}/at-gate")}");

        Assert.Contains("salon decide at-gate approve", html);
        // A screen reader says which row is selected by `aria-selected`.
        Assert.Matches($"id=\"row:{Regex.Escape(_repo.Key())}/at-gate\"[^>]*aria-selected=\"true\"", html);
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
    public async Task The_manifest_the_page_names_and_each_of_its_icons_are_served()
    {
        var html = await Page("/");
        var named = new Uri(Address, Regex.Match(html, "<link rel=\"manifest\" href=\"([^\"]+)\"").Groups[1].Value);

        using var manifest = await _http.GetAsync(named);
        Assert.Equal(HttpStatusCode.OK, manifest.StatusCode);
        // What a browser takes for a web app manifest.
        Assert.Equal("application/manifest+json", manifest.Content.Headers.ContentType?.MediaType);
        using var said = JsonDocument.Parse(await manifest.Content.ReadAsStringAsync());
        var icons = said.RootElement.GetProperty("icons").EnumerateArray().ToList();
        Assert.NotEmpty(icons);
        foreach (var icon in icons)
        {
            using var picture = await _http.GetAsync(new Uri(named, icon.GetProperty("src").GetString()));
            Assert.Equal(HttpStatusCode.OK, picture.StatusCode);
            Assert.Equal(icon.GetProperty("type").GetString(), picture.Content.Headers.ContentType?.MediaType);
            Assert.NotEmpty(await picture.Content.ReadAsByteArrayAsync());
        }
    }

    [Fact]
    public async Task A_task_page_shows_the_graph_and_the_step_the_task_is_at()
    {
        var html = await Page($"{Tasks}/at-gate");
        var graph = await Page($"{Tasks}/at-gate?tab=workflow");

        Assert.Contains("<title>at-gate · salon</title>", html);
        // A screen reader names the graph and each of its steps by these labels.
        Assert.Contains("aria-label=\"Workflow steps\"", graph);
        Assert.Equal(4, Regex.Matches(graph, "role=\"button\" aria-pressed=\"(true|false)\" aria-label=\"").Count);
        Assert.Contains("model-b", graph);
        Assert.Contains("model-c", graph);
        Assert.Contains("back 0 of 2", graph);
        Assert.Contains(">approve</h2>", html);
        Assert.Contains(served.Gate.TaskBranch, html);
        Assert.Contains($"Decide in a terminal in {WebUtility.HtmlEncode(_repo.Root)}:", html);
    }

    [Fact]
    public async Task The_address_can_name_the_step_and_the_tab_to_open()
    {
        var step = await Page($"{Tasks}/at-gate?step=implement");
        var budget = await Page($"{Tasks}/at-gate?tab=budget");
        var change = await Page($"{Tasks}/at-gate?tab=change");
        var records = await Page($"{Tasks}/at-gate?tab=records");
        var escalated = await Page($"{Tasks}/gave-up?step=check");

        static string Read(string html) => Regex.Replace(html, "<[^>]+>", "");

        Assert.Contains(">implement</h2>", step);
        Assert.Contains("Wrote &lt;i&gt;it&lt;/i&gt;.", step);
        // The page writes the dot of the figure as a character reference.
        Assert.Contains("1,200 in · 34 out", WebUtility.HtmlDecode(Read(step)));
        Assert.Contains("fake: implement attempt 1", step);

        // The budget panel is named to a screen reader by this heading.
        Assert.Contains("id=\"budget-heading\"", budget);
        Assert.Contains("1,234 tokens used", Read(budget));

        // salon.css colours an added line of a diff by `add`.
        Assert.Contains("class=\"add\">&#x2B;&lt;b&gt;bold&lt;/b&gt;<", change);
        Assert.DoesNotContain("<b>bold</b>", change);
        Assert.Contains("src/page.html", change);
        Assert.DoesNotContain("summary.md", change);

        Assert.Contains("task: at-gate", records);
        Assert.Contains("No outcome yet.", records);

        Assert.Contains("At check", Read(escalated));
        Assert.Contains(">check</h2>", escalated);
        Assert.Contains("exit 1", escalated);
    }

    [Theory]
    [InlineData("/tasks/at-gate")]
    [InlineData("/r/no-such-repository/tasks/at-gate")]
    [InlineData("/r/tasks/at-gate")]
    [InlineData("/r/..%2F..%2Fx/tasks/at-gate")]
    public async Task A_task_asked_for_without_its_repositorys_key_is_not_found(string path)
    {
        using var response = await _http.GetAsync(path);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("Add a page", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_key_in_another_case_is_not_the_repository()
    {
        using var response = await _http.GetAsync($"/r/{_repo.Key().ToUpperInvariant()}/tasks/at-gate");

        Assert.Equal(_repo.Key().Any(char.IsLetter) ? HttpStatusCode.NotFound : HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Every_page_has_the_sidebar_linking_to_all_tasks_and_to_the_repository()
    {
        foreach (var path in new[] { "/", $"/r/{_repo.Key()}", $"{Tasks}/at-gate", "/not-found" })
        {
            var html = await Page(path);

            Assert.Contains("aria-label=\"Repositories\"", html);
            Assert.Contains(">All tasks<", html);
            Assert.Contains($"href=\"r/{_repo.Key()}\"", html);
            Assert.Contains($">{_repo.Key()}<", html);
            // tooltip.js shows the count's `data-tip`.
            Assert.Contains("data-tip=\"Waiting on you\">2<", html);
            Assert.DoesNotContain("Add repository", html);
            Assert.DoesNotContain("New task", html);
        }
    }

    [Fact]
    public async Task A_repositorys_page_lists_its_tasks_under_its_name_with_its_folder()
    {
        var html = await Page($"/r/{_repo.Key()}?at={_repo.Key()}");

        Assert.Contains($"<title>{_repo.Key()} · salon</title>", html);
        Assert.Contains($">{_repo.Key()}</h1>", html);
        Assert.Contains(WebUtility.HtmlEncode(Path.GetFullPath(_repo.Root)), html);
        Assert.Contains($"href=\"r/{_repo.Key()}/tasks/at-gate\"", html);
        Assert.Contains($"href=\"r/{_repo.Key()}/tasks/gave-up\"", html);
    }

    [Fact]
    public async Task A_page_for_a_repository_that_is_not_listed_says_it_is_not_found()
    {
        using var response = await _http.GetAsync("/r/no-such-repository");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Not found", html);
        Assert.DoesNotContain("Add a page", html[html.IndexOf("<main", StringComparison.Ordinal)..]);
    }

    [Fact]
    public async Task An_unknown_task_and_an_unknown_address_say_not_found()
    {
        using var unknown = await _http.GetAsync($"{Tasks}/no-such-task");
        var task = await unknown.Content.ReadAsStringAsync();
        using var address = await _http.GetAsync("/no/such/page");
        using var traversal = await _http.GetAsync($"{Tasks}/..%2F..%2Fsalon.json");

        Assert.Equal(HttpStatusCode.NotFound, unknown.StatusCode);
        Assert.Contains("Not found", task);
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
            await Assert.ThrowsAnyAsync<SocketException>(() => socket.ConnectAsync(other, Address.Port).WaitAsync(TimeSpan.FromSeconds(30)));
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
    [InlineData("null", HttpStatusCode.Forbidden)]
    [InlineData("http://127.0.0.1:1", HttpStatusCode.Forbidden)]
    [InlineData("http://localhost:{port}", HttpStatusCode.Forbidden)]
    [InlineData("https://127.0.0.1:{port}", HttpStatusCode.Forbidden)]
    [InlineData("http://127.0.0.1:{port}", HttpStatusCode.OK)]
    public async Task A_request_sent_by_a_page_that_is_not_this_servers_own_is_refused(string origin, HttpStatusCode expected)
    {
        foreach (var path in new[] { "/", $"{Tasks}/at-gate", "/_blazor/negotiate?negotiateVersion=1" })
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
        // A server of its own: one that other tests have asked already would hide what a first serving writes.
        var fresh = new Served();
        await fresh.InitializeAsync();
        try
        {
            var repo = fresh.Repo;
            var tasks = fresh.Tasks;

            string[] Fingerprint() =>
            [
                string.Join('\n', repo.Status()),
                $"{repo.CheckedOutBranch()} {repo.Head()}",
                string.Join('\n', repo.SalonBranches().Select(b => $"{b} {repo.Rev(b)}")),
                string.Join('\n', repo.Tags().Select(t => $"{t} {repo.TagId(t)}")),
                $"{repo.WorkingCopyCount()}",
                string.Join('\n', Directory.EnumerateFiles(repo.TasksDirectory, "*", SearchOption.AllDirectories).Order().Select(f => $"{f} {new FileInfo(f).Length} {File.GetLastWriteTimeUtc(f).Ticks}")),
            ];
            var before = Fingerprint();

            foreach (var path in new[] { "/", $"{tasks}/at-gate", $"{tasks}/at-gate?tab=change", $"{tasks}/at-gate?tab=records", $"{tasks}/at-gate?tab=budget", $"{tasks}/gave-up?tab=records", $"{tasks}/gave-up?tab=change" })
            {
                await fresh.Page(path);
            }

            await Task.Delay(FolderTaskFeed.Interval * 3);
            Assert.Equal(before, Fingerprint());
        }
        finally
        {
            await fresh.DisposeAsync();
        }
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

        Assert.Contains(files, f => f.EndsWith("FolderTaskFeed.cs", StringComparison.Ordinal));
        Assert.Contains(files, f => f.EndsWith("HostApp.cs", StringComparison.Ordinal));
        Assert.All(files, f => Assert.All(forbidden, word => Assert.DoesNotContain(word, File.ReadAllText(f))));
    }
}
