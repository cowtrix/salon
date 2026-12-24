using System.Buffers.Binary;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Salon.Core;

namespace Salon.Engine.Tests;

/// <summary>The looker against a real browser of the machine's. The page is served by the test; the command only has to stay up.</summary>
[Trait("Tier", "process")]
public sealed class PageLookerTests : IDisposable
{
    private const string Page = """
        <!doctype html><html><head><title>t</title>
        <style>body { margin: 0; background: #0a0; }</style></head>
        <body><script>
          document.title = (matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light') + ' ' + innerWidth + 'x' + innerHeight + ' ' + location.pathname + location.search;
          if (location.pathname === '/noisy') { console.error('said', 'aloud'); throw new Error('thrown here'); }
        </script></body></html>
        """;

    /// <summary>A page that says in its title what has been done to it, and has a bar that moves for a while once asked.</summary>
    private const string Acted = """
        <!doctype html><html><head><title></title><style>
          body { margin: 0 } #bar { width: 50px; height: 50px; background: #00a }
          #bar.moving { animation: across 5s linear forwards } @keyframes across { to { margin-left: 700px } }
          #pad { width: 200px; height: 100px; background: #ccc }
        </style></head><body>
          <div id="bar"></div><button id="go">Go</button><label for="words">Words</label><input id="words">
          <a href="">Away</a><div id="pad"></div>
          <script>
            const done = [];
            const say = what => { if (!done.includes(what)) { done.push(what); document.title = done.join(' '); } };
            if (location.search === '?gone') { go.textContent = 'Other'; }
            go.onclick = () => { bar.className = 'moving'; say('clicked'); };
            words.onkeydown = e => { if (e.key === 'Enter') { say('typed:' + words.value); say('entered'); } };
            pad.onmouseover = () => say('hovered');
            pad.onwheel = () => say('wheeled');
            let from = null;
            pad.onmousedown = e => from = e.clientX;
            addEventListener('mouseup', e => { if (from !== null && e.clientX - from === 30) { say('dragged'); } });
            document.querySelector('a').href = 'http://127.0.0.2:' + location.port + '/';
          </script>
        </body></html>
        """;

    private const string Buttons = """
        <!doctype html><html><head><title>b</title></head><body>
          <script>for (let i = 1; i <= 40; i++) { document.body.append(Object.assign(document.createElement('button'), { textContent: 'Button ' + i })); }</script>
        </body></html>
        """;

    private static readonly Salon.SourceControl.Simulated.SimulatedSourceControl Source = new();
    private readonly string _folder = Directory.CreateTempSubdirectory("salon-looker-").FullName;
    private readonly HttpListener _listener = new();
    private readonly int _port;

    public PageLookerTests()
    {
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            _port = ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        _listener.Prefixes.Add($"http://127.0.0.1:{_port}/");
        _listener.Start();
        _ = ServeAsync();
    }

    public void Dispose()
    {
        _listener.Close();
        Directory.Delete(_folder, recursive: true);
    }

    private async Task ServeAsync()
    {
        try
        {
            while (true)
            {
                var context = await _listener.GetContextAsync();
                var body = Encoding.UTF8.GetBytes(context.Request.Url?.AbsolutePath switch { "/act" => Acted, "/buttons" => Buttons, _ => Page });
                context.Response.ContentType = "text/html; charset=utf-8";
                await context.Response.OutputStream.WriteAsync(body);
                context.Response.Close();
            }
        }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }

    /// <summary>A command that stays up for a minute and serves nothing. It carries the port so that the test can see it was given.</summary>
    private static string StaysUp => OperatingSystem.IsWindows() ? "ping -n 60 127.0.0.1 > NUL & rem {port}" : "sleep 60 # {port}";

    private LookJob Job(string serve, params string[] paths) => new(
        new LookRequest(serve, new Dictionary<string, string>(), paths, 800, 600, false, 0, null),
        _folder, _folder, 7, TimeSpan.FromMinutes(2));

    private static bool Gone(int? process)
    {
        Assert.NotNull(process);
        try
        {
            using var found = Process.GetProcessById(process.Value);
            return found.HasExited;
        }
        catch (ArgumentException)
        {
            return true;
        }
    }

    private static (int Width, int Height) SizeOf(string png)
    {
        var bytes = File.ReadAllBytes(png);
        Assert.Equal([0x89, (byte)'P', (byte)'N', (byte)'G'], bytes[..4]);
        return (BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4)), BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4)));
    }

    [Fact]
    public async Task Each_path_has_a_picture_of_the_size_asked_with_its_title_and_nothing_is_left_running_or_behind()
    {
        Assert.NotNull(HeadlessBrowser.FindBrowser());
        int? served = null;
        int? browser = null;
        var job = Job(StaysUp, "/one", "/two?at=x") with { Started = p => served = p.Id };

        var result = await new PageLooker(Source, () => _port, p =>browser = p.Id).LookAsync(job, CancellationToken.None);

        Assert.Null(result.Failure);
        Assert.Equal(ToolProcessEnd.Completed, result.End);
        Assert.Equal(["/one", "/two?at=x"], result.Pages.Select(p => p.Path));
        Assert.Equal(["light 800x600 /one", "light 800x600 /two?at=x"], result.Pages.Select(p => p.Title));
        Assert.All(result.Pages, p => Assert.Null(p.Failure));
        Assert.All(result.Pages, p => Assert.Empty(p.Errors));
        Assert.Equal([Path.Combine(_folder, "looks", "7-1.png"), Path.Combine(_folder, "looks", "7-2.png")], result.Pages.SelectMany(p => p.Files));
        Assert.All(result.Pages, p => Assert.Equal((800, 600), SizeOf(Assert.Single(p.Files))));
        Assert.True(Gone(served));
        Assert.True(Gone(browser));
        Assert.Equal(["looks"], Directory.GetDirectories(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task The_command_is_given_its_environment_with_the_folder_made_for_the_call()
    {
        var job = Job(OperatingSystem.IsWindows() ? "echo [%LOOK_TRIAL%] {port}" : "echo [$LOOK_TRIAL] {port}", "/");
        var env = new Dictionary<string, string> { ["LOOK_TRIAL"] = "at {home} end" };

        var result = await new PageLooker(Source).LookAsync(job with { Request = job.Request with { Env = env } }, CancellationToken.None);

        Assert.Contains($"[at {Path.Combine(_folder, "look-7-home")} end]", result.Served);
    }

    [Fact]
    public async Task The_made_up_page_of_salon_is_served_from_its_build_and_the_plane_is_in_the_picture()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var root = output.Parent!.Parent!.Parent!.Parent!.Parent!.FullName;
        var salon = Path.Combine(root, "src", "Salon.Cli", "bin", output.Parent.Name, output.Name, "salon.dll");
        Assert.True(File.Exists(salon), $"{salon} is not built.");
        var request = new LookRequest(
            $"dotnet \"{salon}\" serve --mock plans --port {{port}}",
            new Dictionary<string, string> { ["SALON_HOME"] = "{home}" },
            ["/plane", "/list"], 1200, 800, false, 5, null);

        var name = CommandMeasure.NameFor(Guid.NewGuid().ToString("N"));
        var server = 0;
        var browser = 0;
        long held = 0;
        List<int> measured = [];
        List<(int Id, int Parent)> running = [];
        // The browser has just started here, and the server has answered.
        var looker = new PageLooker(Source, browserStarted: process =>
        {
            browser = process.Id;
            measured = CommandMeasure.ProcessIdsOf(name) ?? [];
            held = CommandMeasure.HoldsMb(name) ?? 0;
            running = BrowserProcess.Parents();
        });
        var job = new LookJob(request, root, _folder, 3, TimeSpan.FromMinutes(3), p => server = p.Id, name);

        var result = await looker.LookAsync(job, CancellationToken.None);

        Assert.Null(result.Failure);
        if (OperatingSystem.IsWindows())
        {
            // The peak is that of one job, which holds the browser and what the server's shell started to serve the page.
            Assert.Contains(browser, measured);
            Assert.Contains(running, p => p.Parent == server && measured.Contains(p.Id));
            Assert.NotNull(result.Usage);
            Assert.True(held > 0 && result.Usage.PeakMemoryMb >= held, $"{result.Usage.PeakMemoryMb} MB recorded, {held} MB held");
            Assert.True(result.Usage.ProcessorMs > 0);
        }
        else
        {
            Assert.Null(result.Usage);
        }
        Assert.Contains("scene plans", result.Served);
        Assert.Equal(["salon", "All tasks · salon"], result.Pages.Select(p => p.Title));
        Assert.All(result.Pages, p => Assert.Null(p.Failure));
        Assert.All(result.Pages, p => Assert.Empty(p.Errors));
        Assert.All(result.Pages, p => Assert.Equal((1200, 800), SizeOf(Assert.Single(p.Files))));
        // A picture of the plane with its marks drawn is far larger than one of an empty page.
        var plane = new FileInfo(result.Pages[0].Files[0]);
        Assert.True(plane.Length > 30_000, $"{plane.Length} bytes");
        Assert.Equal(["looks"], Directory.GetDirectories(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task A_dark_look_is_shown_the_dark_page_and_what_a_page_writes_to_its_console_as_errors_is_given()
    {
        var job = Job(StaysUp, "/noisy");

        var result = await new PageLooker(Source, () => _port).LookAsync(job with { Request = job.Request with { Dark = true } }, CancellationToken.None);

        var page = Assert.Single(result.Pages);
        Assert.StartsWith("dark 800x600", page.Title, StringComparison.Ordinal);
        Assert.Contains(page.Errors, e => e.Contains("said aloud", StringComparison.Ordinal));
        Assert.Contains(page.Errors, e => e.Contains("thrown here", StringComparison.Ordinal));
        Assert.Single(page.Files);
    }

    [Fact]
    public async Task Steps_act_on_each_path_with_pictures_between_that_differ_while_something_moves()
    {
        var request = Stepping(
            """
            [{"do":"picture"},{"do":"click","name":"Go","role":"button"},{"do":"wait","ms":200},{"do":"picture"},
             {"do":"wait","ms":400},{"do":"picture"},{"do":"type","text":"hi","name":"Words"},{"do":"press","key":"Enter"},
             {"do":"hover","css":"#pad"},{"do":"wheel","css":"#pad","by":[0,40]},{"do":"drag","css":"#pad","by":[30,0]}]
            """,
            "/act", "/act?again");

        var result = await new PageLooker(Source, () => _port).LookAsync(request, CancellationToken.None);

        Assert.Null(result.Failure);
        Assert.All(result.Pages, p => Assert.Null(p.Undone));
        Assert.All(result.Pages, p => Assert.Empty(p.Errors));
        Assert.Equal(
            Enumerable.Range(1, 4).Select(n => Path.Combine(_folder, "looks", $"7-2-{n}.png")),
            result.Pages[1].Files);
        var pictures = result.Pages[0].Files.Select(File.ReadAllBytes).ToList();
        Assert.NotEqual(pictures[0], pictures[1]);
        Assert.NotEqual(pictures[1], pictures[2]);
        Assert.All(result.Pages, p => Assert.Equal("clicked typed:hi entered hovered wheeled dragged", p.Title));
    }

    [Fact]
    public async Task Tab_pressed_many_times_in_one_step_leaves_focus_on_the_button_that_many_along_and_the_answer_says_which()
    {
        var request = Stepping(
            """[{"do":"focus"},{"do":"press","key":"Tab","times":3},{"do":"focus"},{"do":"press","key":"Tab","times":27},{"do":"press","key":"Shift+Tab"}]""",
            "/buttons");

        var result = await new PageLooker(Source, () => _port).LookAsync(request, CancellationToken.None);

        var page = Assert.Single(result.Pages);
        Assert.Null(page.Undone);
        Assert.Equal(3, page.Focus.Count);
        Assert.Equal("Focus at step 1: nothing is focused: focus is on the page's body.", page.Focus[0]);
        Assert.StartsWith("Focus at step 3: button \"Button 3\" (<button>, ", page.Focus[1], StringComparison.Ordinal);
        Assert.StartsWith("Focus at the end: button \"Button 29\" (<button>, body > button:nth-of-type(29)", page.Focus[2], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_step_that_cannot_be_done_ends_that_paths_steps_keeps_its_pictures_and_other_paths_go_on()
    {
        var request = Stepping(
            """[{"do":"picture"},{"do":"click","name":"Go"},{"do":"picture"}]""",
            "/act?gone", "/act");

        var result = await new PageLooker(Source, () => _port).LookAsync(request, CancellationToken.None);

        Assert.Equal("Step 2 (click): nothing is named \"Go\". Buttons on the page: \"Other\".", result.Pages[0].Undone);
        Assert.Single(result.Pages[0].Files);
        Assert.Null(result.Pages[1].Undone);
        Assert.Equal(2, result.Pages[1].Files.Count);
    }

    [Theory]
    [InlineData("""{"do":"click","css":"["}""", "Step 1 (click): ")]
    [InlineData("""{"do":"press","key":"Nothing"}""", "Step 1 (press): \"Nothing\" is not a key.")]
    public async Task A_step_the_browser_cannot_carry_out_is_one_that_cannot_be_done(string step, string said)
    {
        var result = await new PageLooker(Source, () => _port).LookAsync(Stepping($"[{step}]", "/act"), CancellationToken.None);

        Assert.Null(result.Failure);
        var page = Assert.Single(result.Pages);
        Assert.StartsWith(said, page.Undone, StringComparison.Ordinal);
        Assert.Empty(page.Files);
    }

    [Fact]
    public async Task A_step_does_not_act_once_the_tab_has_left_what_the_command_serves()
    {
        var result = await new PageLooker(Source, () => _port).LookAsync(
            Stepping("""[{"do":"click","name":"Away"},{"do":"wait","ms":1000},{"do":"press","key":"Enter"}]""", "/act"), CancellationToken.None);

        var page = Assert.Single(result.Pages);
        Assert.Equal("Step 3 (press): the page is no longer one that the repository's command serves.", page.Undone);
        Assert.Empty(page.Files);
    }

    private LookJob Stepping(string steps, params string[] paths)
    {
        var read = ToolCommands.Looking(
            new SalonConfig { Tools = new ToolsConfig { Look = new LookTool { Serve = StaysUp, Settle = 0 } } },
            ["", "", "800", "600", .. paths, ToolCommands.StepsPrefix + steps]);
        Assert.Null(read.Refusal);
        return Job(StaysUp) with { Request = read.Request! };
    }

    [Fact]
    public async Task A_command_that_ends_before_its_port_answers_is_said_with_what_it_printed()
    {
        var unused = new PageLooker(Source);

        var result = await unused.LookAsync(Job("echo could not start on {port}", "/"), CancellationToken.None);

        Assert.Empty(result.Pages);
        Assert.Contains("ended with code 0 before the page answered", result.Failure);
        Assert.True(result.ServingEnded);
        Assert.Contains("could not start on ", result.Served);
        Assert.DoesNotContain("{port}", result.Served);
        Assert.Equal(["looks"], Directory.GetDirectories(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public async Task A_look_that_is_stopped_ends_the_command_and_says_so()
    {
        int? served = null;
        using var stop = new CancellationTokenSource();
        var silent = new PageLooker(Source);
        var job = Job(StaysUp, "/") with { Started = p => { served = p.Id; stop.CancelAfter(TimeSpan.FromSeconds(1)); } };

        var result = await silent.LookAsync(job, stop.Token);

        Assert.Equal(ToolProcessEnd.Stopped, result.End);
        Assert.NotNull(result.Failure);
        Assert.True(Gone(served));
    }

    [Fact]
    public async Task A_browser_named_and_not_there_is_said()
    {
        var job = Job(StaysUp, "/");

        var result = await new PageLooker(Source, () => _port).LookAsync(job with { Request = job.Request with { Browser = Path.Combine(_folder, "no-browser") } }, CancellationToken.None);

        Assert.Contains("tools.look.browser", result.Failure);
        Assert.Empty(result.Pages);
    }
}
