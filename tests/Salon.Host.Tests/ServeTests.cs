using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>What `serve` can be asked without starting it.</summary>
public class ServeWithNothingStartedTests
{
    [Fact]
    public void A_made_up_world_is_served_beside_the_machines_server_and_never_on_its_port()
    {
        // A person looking at a made-up world relies on the machine's own server keeping its port.
        Assert.NotEqual(HostApp.DefaultPort, Program.MockPort);
        Assert.Equal(("swarm", 5141), Program.MockArguments(["serve", "--mock", "swarm"]));
        Assert.Equal(("swarm", 6000), Program.MockArguments(["serve", "--mock", "swarm", "--port", "6000"]));
        Assert.Null(Program.MockArguments(["serve", "--mock", "--port"]));
        Assert.Null(Program.MockArguments(["serve", "--mock", "swarm", "--port", "70000"]));
        Assert.Null(Program.MockArguments(["serve", "--mock"]));
    }

    [Fact]
    public async Task Under_a_scene_the_host_has_only_what_it_was_handed()
    {
        var world = Salon.Mock.Scenes.Load("three-repositories")!;
        await using var app = Program.MockApp(world, port: 0, TimeProvider.System);

        Assert.Same(world, app.Services.GetRequiredService<Salon.UI.ITaskFeed>());
        Assert.Same(world, app.Services.GetRequiredService<Salon.UI.IWorldFeed>());
        Assert.Same(world, app.Services.GetRequiredService<Salon.UI.ITaskCommands>());
        Assert.Same(world, app.Services.GetRequiredService<Salon.UI.IFolders>());
        Assert.Null(app.Services.GetService<FolderTaskFeed>());
        Assert.Empty(app.Services.GetServices<IHostedService>().OfType<FolderTaskFeed>());
    }

    [Fact]
    public void The_program_knows_the_made_up_world_and_the_host_does_not()
    {
        static string?[] References(System.Reflection.Assembly assembly) => [.. assembly.GetReferencedAssemblies().Select(a => a.Name)];

        Assert.Contains("Salon.Mock", References(typeof(Program).Assembly));
        Assert.DoesNotContain("Salon.Mock", References(typeof(HostApp).Assembly));
        Assert.DoesNotContain("Salon.Mock", References(typeof(Salon.UI.ITaskFeed).Assembly));

        var src = new DirectoryInfo(AppContext.BaseDirectory);
        while (!File.Exists(Path.Combine(src!.FullName, "Salon.slnx")))
        {
            src = src.Parent;
        }

        string Project(string name) => File.ReadAllText(Path.Combine(src.FullName, "src", name, $"{name}.csproj"));
        Assert.Contains("Salon.Mock", Project("Salon.Cli"));
        Assert.DoesNotContain("Salon.Mock", Project("Salon.Host"));
        Assert.DoesNotContain("Salon.Mock", Project("Salon.UI"));
        Assert.DoesNotContain("Salon.Mock", Project("Salon.Core"));
        Assert.DoesNotContain("Salon.Mock", Project("Salon.Engine"));
    }

    [Fact]
    public void Taking_the_lock_removes_the_address_a_killed_server_left()
    {
        using var home = new DataFolder();
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(home.OwnerFile, """{"processId":1,"address":"http://127.0.0.1:1","version":"dev"}""");

        using var held = ServerLock.Take(home.Path, Thread.Sleep);

        Assert.False(File.Exists(home.OwnerFile));
        Assert.Contains("is starting", Assert.Throws<InvalidOperationException>(() => ServerLock.Take(home.Path, _ => { })).Message);
    }

    // No process has the first id, and the second is this one's, started at another time than the file says.
    [Theory]
    [InlineData("""{"processId":2147483647,"address":"http://127.0.0.1:1","version":"dev"}""")]
    [InlineData("""{"processId":SELF,"address":"http://127.0.0.1:1","version":"dev","startedAt":"2000-01-01T00:00:00+00:00"}""")]
    public void A_lock_let_go_a_moment_after_its_server_ended_is_taken(string left)
    {
        using var home = new DataFolder();
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(home.OwnerFile, left.Replace("SELF", $"{Environment.ProcessId}"));
        using var lingering = new FileStream(Path.Combine(home.Path, ServerLock.LockFile), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);

        using var held = ServerLock.Take(home.Path, _ => lingering.Dispose());

        Assert.False(File.Exists(home.OwnerFile));
    }

    // What a command names as the process of a landing it approves and cannot merge yet.
    [Fact]
    public void A_command_finds_the_process_of_a_server_only_while_it_runs()
    {
        using var home = new DataFolder();
        Directory.CreateDirectory(home.Path);
        Assert.Null(ServerLock.Serving(home.Path));
        using (var held = ServerLock.Take(home.Path, Thread.Sleep))
        {
            held.Announce("http://127.0.0.1:1", "dev");
            Assert.Equal(Environment.ProcessId, ServerLock.Serving(home.Path)?.Id);
        }

        Assert.Null(ServerLock.Serving(home.Path));
    }

    [Fact]
    public void A_running_server_that_an_earlier_build_wrote_down_is_still_refused_at_once()
    {
        using var home = new DataFolder();
        using var held = ServerLock.Take(home.Path, Thread.Sleep);
        File.WriteAllText(home.OwnerFile, $$"""{"processId":{{Environment.ProcessId}},"address":"http://127.0.0.1:1","version":"dev"}""");

        var refused = Assert.Throws<InvalidOperationException>(() => ServerLock.Take(home.Path, _ => Assert.Fail("It waited.")));

        Assert.Contains("already serving at http://127.0.0.1:1", refused.Message);
    }

    [Fact]
    public void The_lock_of_a_server_that_ended_leaves_no_address_behind()
    {
        using var home = new DataFolder();
        using (var held = ServerLock.Take(home.Path, Thread.Sleep))
        {
            held.Announce("http://127.0.0.1:1", "dev");
            Assert.True(File.Exists(home.OwnerFile));
            Assert.Contains("already serving at http://127.0.0.1:1", Assert.Throws<InvalidOperationException>(() => ServerLock.Take(home.Path, Thread.Sleep)).Message);
        }

        Assert.False(File.Exists(home.OwnerFile));
        ServerLock.Take(home.Path, Thread.Sleep).Dispose();
    }

    [Fact]
    public async Task A_scene_that_is_not_one_is_named_with_the_scenes_there_are()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();

        var (exitCode, output) = await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, "serve", "--mock", "no-such-scene");

        Assert.Equal(Program.Invalid, exitCode);
        Assert.Contains("'no-such-scene'", output);
        Assert.Contains("quiet-task", output);
        Assert.False(File.Exists(home.OwnerFile));
    }

    [Theory]
    [InlineData("serve", "--port", "nope")]
    [InlineData("serve", "--port", "70000")]
    [InlineData("serve", "--open")]
    [InlineData("repos", "add", "a", "b")]
    [InlineData("repos", "remove")]
    [InlineData("run", "direct", "--provider", "fake")]
    // With --wait, because a task command without it starts a second salon to drive.
    [InlineData("task", "direct", "--provider", "fake", "--task", "the old flag", "--wait")]
    public async Task Arguments_a_command_does_not_know_print_the_usage_and_exit_1(params string[] arguments)
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();

        var (exitCode, output) = await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, arguments);

        Assert.Equal(Program.Invalid, exitCode);
        // A command the person is to type, which shows the usage was printed.
        Assert.Contains("salon serve", output);
        Assert.False(File.Exists(Path.Combine(home.Path, ServerLock.LockFile)));
    }

    [Fact]
    public void The_machines_own_data_folder_is_known_however_it_is_spelled()
    {
        var machine = Salon.Install.SalonHome.Machine;

        Assert.True(Salon.Install.SalonHome.IsMachineFolder(machine));
        Assert.True(Salon.Install.SalonHome.IsMachineFolder(machine + Path.DirectorySeparatorChar));
        Assert.True(Salon.Install.SalonHome.IsMachineFolder(Path.Combine(machine, "versions", "..")));
        Assert.Equal(OperatingSystem.IsWindows(), Salon.Install.SalonHome.IsMachineFolder(machine.ToUpperInvariant()));
        Assert.False(Salon.Install.SalonHome.IsMachineFolder(machine + "-other"));
        Assert.False(Salon.Install.SalonHome.IsMachineFolder(Path.Combine(machine, "inside")));
        Assert.False(Salon.Install.SalonHome.IsMachine);
    }
}

/// <summary>A server run inside the test, on the simulation.</summary>
// Each test here opens a socket.
[Trait("Tier", "process")]
public class ServeInProcessTests
{
    private static Task<TaskResult> RunIn(SimulatedTestRepo repo, string taskId) =>
        repo.DriverWithChecks(new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = taskId });

    private static string Key(SimulatedTestRepo repo) => RepositoryList.KeyFor(Path.GetFileName(repo.Root), []);

    private static async Task ShownAsync(Func<Task<bool>> holds, string what)
    {
        for (var waited = 0; !await holds(); waited++)
        {
            Assert.True(waited < 600, $"Waited for {what}.");
            await Task.Delay(50);
        }
    }

    [Fact]
    public async Task Serve_shows_the_tasks_of_every_listed_repository_whichever_folder_it_starts_in()
    {
        using var one = new SimulatedTestRepo();
        using var two = new SimulatedTestRepo(beside: one);
        await RunIn(one, "in-one");
        await RunIn(two, "in-two");
        using var home = new DataFolder();
        var list = new RepositoryList(home.Path, one.Source);
        list.Add(one.Root);
        list.Add(two.Root);

        await using var server = await InProcessSalon.Server.StartAsync(Path.Combine(one.Root, "src"), home.Path, one.Source);
        using var http = new HttpClient();
        var html = "";
        await ShownAsync(
            async () => (html = await http.GetStringAsync($"{server.Address}/list")).Contains("/tasks/in-one") && html.Contains("/tasks/in-two"),
            "the tasks of both repositories to show");

        Assert.Equal(["repositories 2"], server.Before);
        Assert.Contains($"href=\"r/{Key(one)}/tasks/in-one\"", html);
        Assert.Contains($"href=\"r/{Key(two)}/tasks/in-two\"", html);
        Assert.Contains("<title>in-one · salon</title>", await http.GetStringAsync($"{server.Address}/r/{Key(one)}/tasks/in-one"));
        var stylesheet = Regex.Match(html, "<link rel=\"stylesheet\" href=\"([^\"]+)\"").Groups[1].Value;
        Assert.Contains("--passed:", await http.GetStringAsync($"{server.Address}/{stylesheet}"));
    }

    [Fact]
    public async Task A_repository_added_or_removed_while_the_server_runs_shows_without_a_restart()
    {
        using var repo = new SimulatedTestRepo();
        await RunIn(repo, "added-later");
        using var home = new DataFolder();
        await using var server = await InProcessSalon.Server.StartAsync(repo.Root, home.Path, repo.Source);
        using var http = new HttpClient();
        Task<string> List() => http.GetStringAsync($"{server.Address}/list");
        Assert.DoesNotContain("added-later", await List());

        Assert.Equal(Program.Ok, (await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, "repos", "add")).ExitCode);
        await ShownAsync(async () => (await List()).Contains($"href=\"r/{Key(repo)}/tasks/added-later\""), "the added repository's task to show");

        Assert.Equal(Program.Ok, (await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, "repos", "remove", Key(repo))).ExitCode);
        await ShownAsync(async () => !(await List()).Contains("added-later"), "the removed repository to go");
    }

    [Fact]
    public async Task Servers_under_different_data_folders_do_not_block_each_other()
    {
        using var repo = new SimulatedTestRepo();
        using var one = new DataFolder();
        using var two = new DataFolder();

        await using var first = await InProcessSalon.Server.StartAsync(repo.Root, one.Path, repo.Source);
        await using var second = await InProcessSalon.Server.StartAsync(repo.Root, two.Path, repo.Source);

        Assert.NotEqual(first.Address, second.Address);
    }

    [Fact]
    public async Task Serve_with_a_scene_shows_a_made_up_world_and_holds_the_data_folders_lock()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();
        await using var server = await InProcessSalon.Server.StartAsync(repo.Root, home.Path, repo.Source, "--mock", "quiet-task");
        using var http = new HttpClient();

        var html = await http.GetStringAsync($"{server.Address}/list");

        Assert.Equal(["scene quiet-task: one quiet task", "repositories 1"], server.Before);
        Assert.Contains("Start page greeting", html);
        Assert.Contains("New task", html);
        Assert.Contains(server.Address, File.ReadAllText(home.OwnerFile));

        var (exitCode, output) = await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, "serve", "--mock", "quiet-task", "--port", "0");
        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(server.Address, output);
    }

    [Fact]
    public async Task A_port_held_by_something_else_is_said_to_be_that_and_the_lock_is_let_go()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();
        using var other = new TcpListener(IPAddress.Loopback, 0);
        other.Start();
        var port = ((IPEndPoint)other.LocalEndpoint).Port;

        var (exitCode, output) = await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, "serve", "--port", $"{port}");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains($"Port {port} is in use by something that is not this salon server.", output);
        Assert.DoesNotContain("already serving", output);
        Assert.False(File.Exists(home.OwnerFile));
        ServerLock.Take(home.Path, Thread.Sleep).Dispose();
    }

    [Theory]
    [InlineData(false, "which phones reach salon on, is in use.")]
    [InlineData(true, "is the one phones reach salon on.")]
    public async Task A_taken_reach_port_is_the_one_named_also_where_it_was_given_as_the_servers_own(bool askedFor, string said)
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();
        new Reach(home.Path, TimeProvider.System).On("https://phone.example.ts.net");
        using var other = new TcpListener(IPAddress.Loopback, 0);
        other.Start();
        var port = ((IPEndPoint)other.LocalEndpoint).Port;
        if (askedFor)
        {
            // Then it is the server's own listener that has it.
            other.Stop();
        }

        var (exitCode, output) = await InProcessSalon.RunAsync(
            repo.Root, home.Path, repo.Source, salon => salon.AddSingleton(new ReachPort(port)), "serve", "--port", askedFor ? $"{port}" : "0");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains($"Port {port}", output);
        Assert.Contains(said, output);
        ServerLock.Take(home.Path, Thread.Sleep).Dispose();
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_stops_a_starting_server_naming_the_file()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();
        Directory.CreateDirectory(home.Path);
        var list = new RepositoryList(home.Path, repo.Source);
        File.WriteAllText(list.FilePath, "not json");

        var (exitCode, output) = await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, "serve", "--port", "0");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(list.FilePath, output);
        Assert.False(File.Exists(home.OwnerFile));
    }
}

// Each test here starts `salon`. On git where there is a repository, which the started program opens with git.
[Trait("Tier", "process")]
public class ServeCommandTests
{
    private static async Task<(int ExitCode, string Error)> RefusedAsync(Process server)
    {
        try
        {
            var error = await server.StandardError.ReadToEndAsync().WaitAsync(TimeSpan.FromSeconds(30));
            await server.WaitForExitAsync();
            return (server.ExitCode, error);
        }
        catch (TimeoutException)
        {
            await TestHome.StopAsync(server);
            throw new InvalidOperationException("The server was to be refused, and it went on running.");
        }
    }

    [Fact]
    public async Task Serve_starts_outside_any_repository_with_nothing_listed()
    {
        using var home = new TestHome();
        using var server = home.Serve();
        try
        {
            var (address, before) = await TestHome.ListeningAsync(server);
            using var http = new HttpClient();

            var html = await http.GetStringAsync($"{address}/list");

            Assert.Equal(["repositories 0"], before);
            Assert.Contains("No repositories yet.", html);
            Assert.Contains("class=\"primary\">Add repository</button>", html);
            Assert.Contains("class=\"side-add\">&#x2B; Add repository</button>", html);
            Assert.DoesNotContain("New task", html);
            var stylesheet = Regex.Match(html, "<link rel=\"stylesheet\" href=\"([^\"]+)\"");
            Assert.True(stylesheet.Success, html);
            Assert.Contains("--passed:", await http.GetStringAsync(new Uri(new Uri(address), stylesheet.Groups[1].Value)));
        }
        finally
        {
            await TestHome.StopAsync(server);
        }
    }

    // On git: the whole of it is real, from the server through the `salon` it starts to the branch the task lands on.
    [Fact]
    public async Task A_server_starts_the_ready_step_of_an_approved_plan_and_its_task_lands_on_the_plans_branch()
    {
        var one = new Address("TST", "PL", 1);
        using var launch = new LaunchRepo();
        launch.Repo.Write("docs/salon/plans/TST-PL-1-a-plan.md", "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        launch.Repo.Commit("A plan");
        PlanApprovals.Approve(launch.Repo.Root, RealGit.Source, one, 1000, ["src/**", "tests/**"], TimeProvider.System);
        using var home = new TestHome();
        home.List.Add(launch.Repo.Root);

        using var server = home.Serve();
        try
        {
            await TestHome.ListeningAsync(server);
            var waited = Stopwatch.StartNew();
            while (new PlanLog(launch.Repo.Root, one).State() is var state && state.Landing is null)
            {
                Assert.True(waited.Elapsed < TimeSpan.FromMinutes(3), "no task of the plan was landed");
                await Task.Delay(200);
            }
        }
        finally
        {
            await TestHome.StopAsync(server);
        }

        var task = Assert.Single(new PlanLog(launch.Repo.Root, one).State().Tasks);
        Assert.Equal(launch.Repo.Git("rev-parse", "tst/pl-1").Trim(), task.Merged);
    }

    [Fact]
    public void A_build_of_the_source_tree_does_not_serve_the_machines_own_data_folder_with_a_made_up_world_or_without()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Path);

        foreach (var made in new string[][] { [], ["--mock", "quiet-task"] })
        {
            var (exitCode, output) = Commands.Run("dotnet", home.Path, [(TestHome.Variable, "")], [HeldTask.Cli, "serve", .. made, "--port", "0"]);

            Assert.Equal(Program.SetupFailed, exitCode);
            Assert.Contains("A build of the source tree does not serve the machine's own data folder", output);
            Assert.Contains("SALON_HOME", output);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A_second_server_is_refused_and_told_where_the_first_is(bool onTheSamePort)
    {
        using var home = new TestHome();
        using var first = home.Serve();
        try
        {
            var (address, _) = await TestHome.ListeningAsync(first);

            using var second = home.Serve(port: onTheSamePort ? new Uri(address).Port : 0);
            var (exitCode, error) = await RefusedAsync(second);

            Assert.Equal(Program.SetupFailed, exitCode);
            Assert.Contains($"salon is already serving at {address} (process {first.Id}, version dev)", error);
            Assert.False(first.HasExited);
            using var http = new HttpClient();
            Assert.Contains("salon", await http.GetStringAsync(address));
        }
        finally
        {
            await TestHome.StopAsync(first);
        }
    }

    [Fact]
    public async Task A_second_server_that_arrives_before_the_first_is_listening_is_told_one_is_starting()
    {
        using var home = new TestHome();
        using (ServerLock.Take(home.Path, Thread.Sleep))
        {
            using var second = home.Serve();
            var (exitCode, error) = await RefusedAsync(second);

            Assert.Equal(Program.SetupFailed, exitCode);
            Assert.Contains("Another salon server is starting on this machine", error);
        }
    }

    [Fact]
    public async Task A_server_that_was_killed_does_not_block_the_next_nor_leave_it_its_address()
    {
        using var home = new TestHome();
        using var first = home.Serve();
        string gone;
        try
        {
            (gone, _) = await TestHome.ListeningAsync(first);
        }
        finally
        {
            await TestHome.StopAsync(first);
        }

        Assert.Equal(gone, JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(home.OwnerFile)).GetProperty("address").GetString());

        using var next = home.Serve();
        try
        {
            var (address, _) = await TestHome.ListeningAsync(next);
            var owner = JsonSerializer.Deserialize<JsonElement>(File.ReadAllText(home.OwnerFile));

            Assert.Equal(address, owner.GetProperty("address").GetString());
            Assert.Equal(next.Id, owner.GetProperty("processId").GetInt32());
        }
        finally
        {
            await TestHome.StopAsync(next);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Serve_takes_no_listener_from_settings_in_the_environment(bool preferHostingUrls)
    {
        using var home = new TestHome();
        int extra;
        using (var probe = new TcpListener(IPAddress.Loopback, 0))
        {
            probe.Start();
            extra = ((IPEndPoint)probe.LocalEndpoint).Port;
        }

        (string, string)[] environment = preferHostingUrls
            ? [("ASPNETCORE_PREFERHOSTINGURLS", "true"), ("ASPNETCORE_URLS", $"http://0.0.0.0:{extra}"), ("DOTNET_URLS", $"http://0.0.0.0:{extra}")]
            : [("Kestrel__Endpoints__Extra__Url", $"http://0.0.0.0:{extra}"), ("ASPNETCORE_URLS", $"http://0.0.0.0:{extra}")];
        using var server = home.Serve(environment: environment);
        try
        {
            // Kestrel first warns that it is setting aside the address the environment asked for.
            var (address, _) = await TestHome.ListeningAsync(server);

            Assert.DoesNotContain($":{extra}", address);
            using var client = new TcpClient();
            await Assert.ThrowsAnyAsync<SocketException>(() => client.ConnectAsync(IPAddress.Loopback, extra));
        }
        finally
        {
            await TestHome.StopAsync(server);
        }
    }
}
