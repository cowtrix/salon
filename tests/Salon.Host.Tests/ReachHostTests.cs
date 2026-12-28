using System.Buffers.Text;
using System.Net;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Components.Server.Circuits;
using Microsoft.Extensions.DependencyInjection;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using Salon.UI;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Host.Tests;

/// <summary>The real server with reach on, asked over HTTP as a phone's requests arrive from the proxy.</summary>
[Trait("Tier", "process")]
public sealed class ReachHostTests : IAsyncLifetime
{
    private const string Name = "phone.example.ts.net";
    private const string Outside = "https://" + Name;
    private const string Description = "Add a page for the phone";

    private readonly SimulatedTestRepo _repo = new();
    private readonly DataFolder _data = new();
    private readonly Later _clock = new();
    private readonly HttpClient _http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false });
    private WebApplication? _app;

    /// <summary>The time as it is, or some way ahead of it.</summary>
    private sealed class Later : TimeProvider
    {
        public TimeSpan Ahead { get; set; }

        public override DateTimeOffset GetUtcNow() => System.GetUtcNow() + Ahead;
    }

    private Reach Store => new(_data.Path, _clock);

    private string Machine => _app!.Urls.First();

    private string Phone => _app!.Urls.Last();

    private string Task_ => $"/r/{_repo.Key()}/tasks/at-gate";

    public async Task InitializeAsync()
    {
        await _repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "at-gate", Description = Description });
        Directory.CreateDirectory(_data.Path);
    }

    public async Task DisposeAsync()
    {
        _http.Dispose();
        if (_app is not null)
        {
            await _app.DisposeAsync();
        }

        _data.Dispose();
        _repo.Dispose();
    }

    private WebApplication Server(ITaskCommands? commands = null, IFolders? folders = null, Action<IServiceCollection>? more = null)
    {
        var services = Served.With(FixedRepositories.Of(_repo.Root, _repo.Source), _repo.Source, commands, folders, data: _data.Path)
            .AddSingleton<TimeProvider>(_clock)
            .AddSingleton(new ReachPort(0));
        more?.Invoke(services);
        return HostApp.Build(services, port: 0);
    }

    private async Task StartAsync(bool reach = true, ITaskCommands? commands = null, IFolders? folders = null, Action<IServiceCollection>? more = null)
    {
        if (reach)
        {
            Store.On(Outside);
        }

        _app = Server(commands, folders, more);
        await _app.StartAsync();
        var feed = _app.Services.GetRequiredService<FolderTaskFeed>();
        Until.True(() => { feed.Refresh(); return feed.Tasks.Count == 1; }, "the task to be read");
    }

    private Task<HttpResponseMessage> AskAsync(string url, HttpMethod? method = null, string? cookie = null, string? origin = null, HttpContent? content = null, params (string Name, string Value)[] headers)
    {
        var request = new HttpRequestMessage(method ?? HttpMethod.Get, url) { Content = content };
        if (cookie is not null)
        {
            request.Headers.Add("Cookie", cookie);
        }

        if (origin is not null)
        {
            request.Headers.Add("Origin", origin);
        }

        foreach (var (name, value) in headers)
        {
            Assert.True(request.Headers.TryAddWithoutValidation(name, value));
        }

        return _http.SendAsync(request);
    }

    private Task<HttpResponseMessage> EnterAsync(string code) =>
        AskAsync($"{Phone}/pair", HttpMethod.Post, origin: Outside, content: new FormUrlEncodedContent([new("code", code)]));

    /// <summary>The cookie, as a request sends it back, of a device paired through the page.</summary>
    private async Task<string> PairAsync()
    {
        using var response = await EnterAsync(Store.Pair());
        return Assert.Single(response.Headers.GetValues("Set-Cookie")).Split(';')[0];
    }

    private static void SaysNothingOfSalons(string body, string repository)
    {
        Assert.DoesNotContain(repository, body);
        Assert.DoesNotContain(Description, body);
        Assert.DoesNotContain("Repositories", body);
        Assert.DoesNotContain("blazor.web", body);
    }

    [Fact]
    public async Task With_reach_off_as_it_starts_the_server_has_one_listener()
    {
        await StartAsync(reach: false);

        Assert.Single(_app!.Urls);
    }

    [Fact]
    public async Task With_reach_on_both_listeners_are_on_this_machine_alone_and_the_address_announced_is_its_own()
    {
        Store.On(Outside);
        _app = Server();
        using var stop = new CancellationTokenSource();
        var announced = new TaskCompletionSource<string>();
        var serving = HostApp.ServeAsync(_app, TextWriter.Null, announced.SetResult, stop.Token);
        var address = await announced.Task.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(2, _app.Urls.Count);
        Assert.All(_app.Urls, url => Assert.StartsWith("http://127.0.0.1:", url));
        using var page = await AskAsync($"{address}/list");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        using var away = await AskAsync($"{_app.Urls.Single(url => url != address)}/list");
        Assert.Equal(HttpStatusCode.Redirect, away.StatusCode);

        await stop.CancelAsync();
        await serving.WaitAsync(TimeSpan.FromSeconds(30));
    }

    [Fact]
    public async Task A_device_that_is_not_paired_gets_the_pairing_page_and_nothing_else()
    {
        await StartAsync();
        var key = _repo.Key();

        foreach (var path in new[] { "/", "/list", Task_, "/no/such/page", "/not-found", "/usage", "/pair/more", "/_framework/blazor.web.js", "/_content/Salon.UI/plane.js", "/_content/Salon.UI/install.js" })
        {
            using var response = await AskAsync(Phone + path);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal("/pair", response.Headers.Location!.OriginalString);
            SaysNothingOfSalons(await response.Content.ReadAsStringAsync(), key);
        }

        foreach (var (method, path) in new[] { (HttpMethod.Get, "/_blazor?id=any"), (HttpMethod.Post, "/_blazor/negotiate?negotiateVersion=1"), (HttpMethod.Post, "/"), (HttpMethod.Put, "/pair") })
        {
            using var response = await AskAsync(Phone + path, method, origin: Outside);

            Assert.Contains(response.StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.MethodNotAllowed });
            SaysNothingOfSalons(await response.Content.ReadAsStringAsync(), key);
        }

        using var pairing = await AskAsync($"{Phone}/pair");
        var html = await pairing.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, pairing.StatusCode);
        Assert.Contains("name=\"code\"", html);
        SaysNothingOfSalons(html, key);
        var stylesheet = Regex.Match(html, "<link rel=\"stylesheet\" href=\"([^\"]+)\"").Groups[1].Value;
        using var style = await AskAsync(Phone + stylesheet);
        Assert.Equal(HttpStatusCode.OK, style.StatusCode);
        Assert.Contains("--passed:", await style.Content.ReadAsStringAsync());

        // A status with no body is otherwise answered with the page that lists the repositories.
        using var beyond = await AskAsync(Phone + stylesheet, headers: ("Range", "bytes=99999999-"));
        SaysNothingOfSalons(await beyond.Content.ReadAsStringAsync(), key);

        // What a phone takes to add salon to its home screen, which it may ask for without the cookie.
        var manifest = new Uri($"{Phone}/_content/Salon.UI/salon.webmanifest");
        var script = new Uri($"{Phone}/_content/Salon.UI/worker.js");
        using var named = JsonDocument.Parse(await _http.GetStringAsync(manifest));
        Uri[] inManifest = [.. named.RootElement.GetProperty("icons").EnumerateArray().Select(icon => new Uri(manifest, icon.GetProperty("src").GetString()))];
        // The head is the page's own, which an unpaired device does not get.
        var page = await _http.GetStringAsync($"{Machine}/list");
        Uri[] inHead = [.. Regex.Matches(page, "<link rel=\"apple-touch-icon\" href=\"([^\"]+)\"").Select(link => new Uri(new Uri(Phone), link.Groups[1].Value))];
        Uri[] inNotice = [.. Regex.Matches(await _http.GetStringAsync(script), "icon: '([^']+)'").Select(icon => new Uri(script, icon.Groups[1].Value))];
        Assert.NotEmpty(inManifest);
        Assert.NotEmpty(inHead);
        Assert.NotEmpty(inNotice);

        foreach (var url in new[] { manifest, script }.Concat(inManifest).Concat(inHead).Concat(inNotice).Distinct())
        {
            using var file = await AskAsync(url.AbsoluteUri);
            Assert.Equal(HttpStatusCode.OK, file.StatusCode);
            if (url.AbsolutePath.EndsWith(".png", StringComparison.Ordinal))
            {
                Assert.Equal("image/png", file.Content.Headers.ContentType?.MediaType);
            }

            using var past = await AskAsync(url.AbsoluteUri, headers: ("Range", "bytes=99999999-"));
            SaysNothingOfSalons(await past.Content.ReadAsStringAsync(), key);
        }

        // Without it a browser would not let the worker have the whole page.
        using var worker = await AskAsync(script.AbsoluteUri);
        Assert.Equal("/", Assert.Single(worker.Headers.GetValues("Service-Worker-Allowed")));
    }

    [Fact]
    public async Task The_right_code_signs_the_device_in_and_a_wrong_or_used_one_does_not()
    {
        await StartAsync();
        var code = Store.Pair();

        using var wrong = await EnterAsync("0000-0000-0000");
        using var right = await EnterAsync(code);
        using var used = await EnterAsync(code);

        var cookie = Assert.Single(right.Headers.GetValues("Set-Cookie"));
        var attributes = cookie.ToLowerInvariant().Split("; ");
        Assert.Contains("secure", attributes);
        Assert.Contains("httponly", attributes);
        Assert.Contains("samesite=strict", attributes);
        Assert.Equal(HttpStatusCode.SeeOther, right.StatusCode);
        Assert.Equal("/", right.Headers.Location!.OriginalString);
        using var page = await AskAsync($"{Phone}/list", cookie: cookie.Split(';')[0]);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Contains(Description, await page.Content.ReadAsStringAsync());

        Assert.False(wrong.Headers.Contains("Set-Cookie"));
        Assert.False(used.Headers.Contains("Set-Cookie"));
        Assert.Equal(wrong.StatusCode, used.StatusCode);
        Assert.Equal(await wrong.Content.ReadAsStringAsync(), await used.Content.ReadAsStringAsync());
    }

    [Theory]
    [InlineData(Name, HttpStatusCode.OK)]
    [InlineData("localhost", HttpStatusCode.OK)]
    [InlineData("127.0.0.1", HttpStatusCode.OK)]
    [InlineData("evil.example", HttpStatusCode.BadRequest)]
    public async Task The_reach_port_takes_the_outside_name_or_a_name_of_this_machine(string host, HttpStatusCode expected)
    {
        await StartAsync();

        using var response = await AskAsync($"{Phone}/pair", headers: ("Host", host));

        Assert.Equal(expected, response.StatusCode);
    }

    [Theory]
    [InlineData("POST", Outside, HttpStatusCode.OK)]
    [InlineData("POST", null, HttpStatusCode.Forbidden)]
    [InlineData("POST", "null", HttpStatusCode.Forbidden)]
    [InlineData("POST", "http://" + Name, HttpStatusCode.Forbidden)]
    [InlineData("POST", "https://evil.example", HttpStatusCode.Forbidden)]
    [InlineData("POST", "http://127.0.0.1:{port}", HttpStatusCode.Forbidden)]
    [InlineData("POST", "https://127.0.0.1:{port}", HttpStatusCode.Forbidden)]
    [InlineData("GET", null, HttpStatusCode.OK)]
    [InlineData("GET", "https://evil.example", HttpStatusCode.Forbidden)]
    public async Task The_reach_port_takes_no_origin_but_the_outside_address(string method, string? origin, HttpStatusCode expected)
    {
        await StartAsync();
        var cookie = await PairAsync();
        var path = method == "POST" ? "/_blazor/negotiate?negotiateVersion=1" : "/list";

        using var response = await AskAsync(Phone + path, new HttpMethod(method), cookie, origin?.Replace("{port}", $"{new Uri(Phone).Port}"));

        Assert.Equal(expected, response.StatusCode);
    }

    /// <summary>The token of a connection the page is about to open, or null where the server will not give one.</summary>
    private async Task<string?> NegotiateAsync(string? cookie, string? at = null, string origin = Outside)
    {
        using var response = await AskAsync($"{at ?? Phone}/_blazor/negotiate?negotiateVersion=1", HttpMethod.Post, cookie, origin);
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            return null;
        }

        using var answer = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return answer.RootElement.GetProperty("connectionToken").GetString();
    }

    private async Task<ClientWebSocket> ConnectAsync(string token, string? cookie, string? origin = Outside, string? at = null)
    {
        var socket = new ClientWebSocket();
        if (cookie is not null)
        {
            socket.Options.SetRequestHeader("Cookie", cookie);
        }

        if (origin is not null)
        {
            socket.Options.SetRequestHeader("Origin", origin);
        }

        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            await socket.ConnectAsync(new Uri($"ws{(at ?? Phone)["http".Length..]}/_blazor?id={token}"), limit.Token);
            return socket;
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    /// <summary>A connection as the page's script leaves it open, and a task that ends when the server ends it.</summary>
    private async Task<(ClientWebSocket Socket, Task Ended)> OpenAsync(string? cookie, string? at = null, string origin = Outside)
    {
        var socket = await ConnectAsync((await NegotiateAsync(cookie, at, origin))!, cookie, origin, at);
        await socket.SendAsync(Encoding.UTF8.GetBytes("{\"protocol\":\"blazorpack\",\"version\":1}\u001e"), WebSocketMessageType.Text, true, CancellationToken.None);
        var buffer = new byte[4096];
        var answer = await socket.ReceiveAsync(buffer, CancellationToken.None).WaitAsync(TimeSpan.FromSeconds(30));
        Assert.Equal("{}\u001e", Encoding.UTF8.GetString(buffer, 0, answer.Count));

        async Task Ended()
        {
            try
            {
                while ((await socket.ReceiveAsync(buffer, CancellationToken.None)).MessageType != WebSocketMessageType.Close)
                {
                }
            }
            catch (WebSocketException)
            {
            }
        }

        return (socket, Ended());
    }

    [Fact]
    public async Task A_paired_device_is_shown_no_way_to_start_a_task_or_add_a_repository()
    {
        var reached = new List<string>();
        await StartAsync(commands: Recorder.Of<ITaskCommands>(reached), folders: Recorder.Of<IFolders>(reached));
        var cookie = await PairAsync();

        using var phone = await AskAsync($"{Phone}/list", cookie: cookie);
        using var machine = await AskAsync($"{Machine}/list");
        var (there, here) = (await phone.Content.ReadAsStringAsync(), await machine.Content.ReadAsStringAsync());

        Assert.Contains(Description, there);
        foreach (var control in new[] { ">New task<", "Add repository<" })
        {
            Assert.Contains(control, here);
            Assert.DoesNotContain(control, there);
        }
    }

    // Every click runs in the circuit, which has a scope of its own and no request.
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_open_page_knows_whether_a_paired_device_opened_it(bool paired)
    {
        var reached = new List<string>();
        var asked = new TaskCompletionSource<(string? Listing, string Added, bool? Kept)>(TaskCreationOptions.RunContinuationsAsynchronously);
        await StartAsync(
            commands: Recorder.Of<ITaskCommands>(reached), folders: Recorder.Of<IFolders>(reached),
            more: services => services.AddScoped<CircuitHandler>(provider => new AsksOnOpening(provider, asked)));
        var (at, origin) = paired ? (Phone, Outside) : (Machine, Machine);
        var (socket, _) = await OpenAsync(paired ? await PairAsync() : null, at, origin);
        using var open = socket;
        reached.Clear();

        await socket.SendAsync(Invocation("StartCircuit", $"{origin}/", $"{origin}/", "[]", ""), WebSocketMessageType.Binary, true, CancellationToken.None);
        // A circuit started with nothing to draw is not opened until the script first says what to draw.
        await socket.SendAsync(Invocation("UpdateRootComponents", """{"batchId":1,"operations":[]}""", ""), WebSocketMessageType.Binary, true, CancellationToken.None);
        var (listing, added, kept) = await asked.Task.WaitAsync(TimeSpan.FromSeconds(30));

        // Only a paired device's page may have notices, and its subscription is kept as that device's.
        Assert.Equal(paired ? true : null, kept);
        Assert.Equal(paired, File.Exists(Path.Combine(_data.Path, "reach.json"))
            && File.ReadAllText(Path.Combine(_data.Path, "reach.json")).Contains(AsksOnOpening.Endpoint));

        if (paired)
        {
            Assert.Equal(PairedPage.Refusal, listing);
            Assert.Equal(PairedPage.Refusal, added);
            Assert.DoesNotContain("ListAsync", reached);
            Assert.DoesNotContain("AddRepositoryAsync", reached);
        }
        else
        {
            Assert.Null(listing);
            Assert.Contains("ListAsync", reached);
            Assert.Contains("AddRepositoryAsync", reached);
        }
    }

    /// <summary>Asks, from inside a circuit, for two moves that are made at the machine.</summary>
    private sealed class AsksOnOpening(IServiceProvider services, TaskCompletionSource<(string? Listing, string Added, bool? Kept)> asked) : CircuitHandler
    {
        public const string Endpoint = "https://push.example.net/send/abc";

        public override async Task OnCircuitOpenedAsync(Circuit circuit, CancellationToken cancellationToken)
        {
            try
            {
                var page = services.GetRequiredService<OptionalParts>();
                var listing = await page.Folders!.ListAsync(null);
                var added = await page.Commands!.AddRepositoryAsync("x");
                using var phone = ECDiffieHellman.Create(ECCurve.NamedCurves.nistP256);
                var point = phone.ExportParameters(false).Q;
                var kept = page.Notices?.Subscribe(
                    Endpoint, Base64Url.EncodeToString([4, .. point.X!, .. point.Y!]), Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(16)));
                asked.TrySetResult((listing.Problem, added.Message, kept));
            }
            catch (Exception e)
            {
                asked.TrySetException(e);
            }
        }
    }

    /// <summary>A call the page's script makes of the server, as the hub's protocol packs it.</summary>
    private static byte[] Invocation(string method, params string[] arguments)
    {
        // Its kind, no headers, no id to answer to, the method, the arguments and no streams.
        var message = new List<byte> { 0x96, 0x01, 0x80, 0xc0 };
        Text(message, method);
        message.Add((byte)(0x90 | arguments.Length));
        foreach (var argument in arguments)
        {
            Text(message, argument);
        }

        message.Add(0x90);
        // Its length goes ahead of it, seven bits to a byte.
        var length = message.Count;
        return length < 128 ? [(byte)length, .. message] : [(byte)(length | 0x80), (byte)(length >> 7), .. message];
    }

    private static void Text(List<byte> message, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        message.AddRange(bytes.Length < 32 ? [(byte)(0xa0 | bytes.Length)] : [(byte)0xd9, (byte)bytes.Length]);
        message.AddRange(bytes);
    }

    [Fact]
    public async Task A_web_socket_with_no_origin_is_refused()
    {
        await StartAsync();
        var cookie = await PairAsync();
        var token = await NegotiateAsync(cookie);

        await Assert.ThrowsAsync<WebSocketException>(() => ConnectAsync(token!, cookie, origin: null));
    }

    [Theory]
    [InlineData("forget")]
    [InlineData("off")]
    [InlineData("unused")]
    public async Task An_open_page_stops_within_seconds_of_its_device_being_signed_out_and_stays_out(string how)
    {
        await StartAsync();
        var cookie = await PairAsync();
        var (socket, ended) = await OpenAsync(cookie);
        using var open = socket;
        var device = Assert.Single(Store.Devices());

        // A day short of 30 unused, and looked at meanwhile, the device still stands: looking is no use of it, and neither
        // is what an open connection sends.
        _clock.Ahead = TimeSpan.FromDays(29);
        using (await AskAsync($"{Phone}/_blazor?id=none", cookie: cookie))
        {
        }

        await Task.Delay(TimeSpan.FromSeconds(2.5));
        Assert.False(ended.IsCompleted);

        switch (how)
        {
            case "forget":
                Assert.True(Store.Forget(device.Id));
                break;
            case "off":
                Store.Off();
                break;
            default:
                Assert.Equal(device.Used, Assert.Single(Store.Devices()).Used);
                _clock.Ahead = TimeSpan.FromDays(30) + TimeSpan.FromMinutes(1);
                break;
        }

        await ended.WaitAsync(TimeSpan.FromSeconds(5));

        Assert.Null(await NegotiateAsync(cookie));
        await Assert.ThrowsAsync<WebSocketException>(() => ConnectAsync("any", cookie));
        using var poll = await AskAsync($"{Phone}/_blazor?id=any", cookie: cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, poll.StatusCode);
        using var page = await AskAsync($"{Phone}/list", cookie: cookie);
        Assert.Equal(HttpStatusCode.Redirect, page.StatusCode);
    }

    [Fact]
    public async Task A_reach_file_that_cannot_be_read_for_a_moment_signs_no_device_out()
    {
        await StartAsync();
        var cookie = await PairAsync();
        var (socket, ended) = await OpenAsync(cookie);
        using var open = socket;

        using (new FileStream(Store.FilePath, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            using var refused = await AskAsync($"{Phone}/list", cookie: cookie);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, refused.StatusCode);
            Assert.False(refused.Headers.Contains("Set-Cookie"));
            SaysNothingOfSalons(await refused.Content.ReadAsStringAsync(), _repo.Key());
            await Task.Delay(TimeSpan.FromSeconds(1.2));
        }

        await Task.Delay(TimeSpan.FromSeconds(3.5));
        Assert.False(ended.IsCompleted);
        using var page = await AskAsync($"{Phone}/list", cookie: cookie);
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
    }

    [Theory]
    [InlineData("X-Forwarded-For", "100.64.0.1")]
    [InlineData("X-Forwarded-Host", Name)]
    [InlineData("X-Forwarded-Proto", "https")]
    [InlineData("Forwarded", "for=100.64.0.1")]
    [InlineData("Tailscale-User-Login", "someone@example.com")]
    public async Task The_machines_own_port_refuses_what_a_proxy_passed_on(string header, string value)
    {
        await StartAsync();

        using var response = await AskAsync($"{Machine}/list", headers: (header, value));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.DoesNotContain(Description, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task The_machines_own_port_still_refuses_the_outside_name()
    {
        await StartAsync();

        using var response = await AskAsync($"{Machine}/list", headers: ("Host", Name));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(Description, await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task A_server_that_starts_while_the_reach_file_cannot_be_read_serves_this_machine_alone_and_names_the_file()
    {
        File.WriteAllText(Store.FilePath, "not json");
        _app = Server();
        using var stop = new CancellationTokenSource();
        var output = new StringWriter();
        var announced = new TaskCompletionSource<string>();
        var serving = HostApp.ServeAsync(_app, output, announced.SetResult, stop.Token);
        await announced.Task.WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Single(_app.Urls);
        Assert.Contains(Store.FilePath, output.ToString());

        await stop.CancelAsync();
        await serving.WaitAsync(TimeSpan.FromSeconds(30));
    }
}
