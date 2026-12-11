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

    private static Task<TaskResult> RunIn(TestRepo repo, string taskId) =>
        repo.Driver(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = taskId });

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
        }
        finally
        {
            await TestHome.StopAsync(server);
        }
    }

    [Fact]
    public async Task Serve_with_a_scene_shows_a_made_up_world_and_holds_the_data_folders_lock()
    {
        using var home = new TestHome();
        using var server = home.ServeMock("quiet-task");
        try
        {
            var (address, before) = await TestHome.ListeningAsync(server);
            using var http = new HttpClient();

            var html = await http.GetStringAsync($"{address}/list");

            Assert.Equal(["scene quiet-task: one quiet task", "repositories 1"], before);
            Assert.Contains("Start page greeting", html);
            Assert.Contains("New task", html);
            Assert.Contains(address, File.ReadAllText(home.OwnerFile));

            var (exitCode, output) = Commands.Run("dotnet", home.Path, [home.Setting], HeldTask.Cli, "serve", "--mock", "quiet-task", "--port", "0");
            Assert.Equal(Program.SetupFailed, exitCode);
            Assert.Contains(address, output);
        }
        finally
        {
            await TestHome.StopAsync(server);
        }
    }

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
    public void A_scene_that_is_not_one_is_named_with_the_scenes_there_are()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Path);

        var (exitCode, output) = Commands.Run("dotnet", home.Path, [home.Setting], HeldTask.Cli, "serve", "--mock", "no-such-scene");

        Assert.Equal(Program.Invalid, exitCode);
<<<<<<< 051ad6bbc45edf493c11793fe6ec4ebd9e4d4e09
        Assert.Contains("'no-such-scene'", output);
        Assert.Contains("quiet-task", output);
=======
        Assert.Contains("There is no scene 'no-such-scene'. The scenes are: quiet-task, queue, half-held, fully-held, review-loop, loops, swarm, three-repositories, concept, questions, sixty-finished, thirty-live, fifty-live, failing-checks, plans, plan-waits-on-you, merge-held, kept-reply, answer-not-in-plan, friction, rights, provider-limit, waiting-check, plan-tree, long-text, held-by-gate, waiting-inside.", output);
>>>>>>> 48f0b3cbe9c6ad4dfd1429ef3eb4ffd7e220bcdc
        Assert.False(File.Exists(home.OwnerFile));
    }

    [Fact]
    public void A_made_up_world_is_not_served_from_the_machines_own_data_folder()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Path);

        var (exitCode, output) = Commands.Run("dotnet", home.Path, [(TestHome.Variable, "")], HeldTask.Cli, "serve", "--mock", "quiet-task", "--port", "0");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains("A build of the source tree does not serve the machine's own data folder", output);
    }

    [Fact]
    public async Task Under_a_scene_the_host_has_only_what_it_was_handed()
    {
        var world = Salon.Mock.Scenes.Load("three-repositories")!;
        await using var app = Program.MockApp(world, port: 0);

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
    public void A_build_of_the_source_tree_does_not_serve_the_machines_own_data_folder()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Path);

        var (exitCode, output) = Commands.Run("dotnet", home.Path, [(TestHome.Variable, "")], HeldTask.Cli, "serve", "--port", "0");

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains("A build of the source tree does not serve the machine's own data folder", output);
        Assert.Contains("SALON_HOME", output);
    }

    [Fact]
    public async Task Serve_shows_the_tasks_of_every_listed_repository_whichever_folder_it_starts_in()
    {
        using var one = new TestRepo();
        using var two = new TestRepo();
        await RunIn(one, "in-one");
        await RunIn(two, "in-two");
        using var home = new TestHome().Listing(one, two);
        using var server = home.Serve(directory: Path.Combine(one.Root, "src"));
        try
        {
            var (address, before) = await TestHome.ListeningAsync(server);
            using var http = new HttpClient();

            var html = "";
            HeldTask.WaitFor(
                () => (html = http.GetStringAsync($"{address}/list").Result).Contains("/tasks/in-one") && html.Contains("/tasks/in-two"),
                "the tasks of both repositories to show");

            Assert.Equal(["repositories 2"], before);
            Assert.Contains($"href=\"r/{one.Key()}/tasks/in-one\"", html);
            Assert.Contains($"href=\"r/{two.Key()}/tasks/in-two\"", html);
            Assert.Contains("<title>in-one · salon</title>", await http.GetStringAsync($"{address}/r/{one.Key()}/tasks/in-one"));
            var stylesheet = Regex.Match(html, "<link rel=\"stylesheet\" href=\"([^\"]+)\"").Groups[1].Value;
            Assert.Contains("--passed:", await http.GetStringAsync($"{address}/{stylesheet}"));
        }
        finally
        {
            await TestHome.StopAsync(server);
        }
    }

    [Fact]
    public async Task A_repository_added_or_removed_while_the_server_runs_shows_without_a_restart()
    {
        using var repo = new TestRepo();
        await RunIn(repo, "added-later");
        using var home = new TestHome();
        using var server = home.Serve();
        try
        {
            var (address, _) = await TestHome.ListeningAsync(server);
            using var http = new HttpClient();
            Assert.DoesNotContain("added-later", await http.GetStringAsync($"{address}/list"));

            Assert.Equal(0, Commands.Run("dotnet", repo.Root, [home.Setting], HeldTask.Cli, "repos", "add").ExitCode);
            HeldTask.WaitFor(() => http.GetStringAsync($"{address}/list").Result.Contains($"href=\"r/{repo.Key()}/tasks/added-later\""), "the added repository's task to show");

            Assert.Equal(0, Commands.Run("dotnet", home.Path, [home.Setting], HeldTask.Cli, "repos", "remove", repo.Key()).ExitCode);
            HeldTask.WaitFor(() => !http.GetStringAsync($"{address}/list").Result.Contains("added-later"), "the removed repository to go");
        }
        finally
        {
            await TestHome.StopAsync(server);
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
        using (ServerLock.Take(home.Path))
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

    [Fact]
    public void Taking_the_lock_removes_the_address_a_killed_server_left()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(home.OwnerFile, """{"processId":1,"address":"http://127.0.0.1:1","version":"dev"}""");

        using var held = ServerLock.Take(home.Path);

        Assert.False(File.Exists(home.OwnerFile));
        Assert.Contains("is starting", Assert.Throws<InvalidOperationException>(() => ServerLock.Take(home.Path)).Message);
    }

    [Fact]
    public void The_lock_of_a_server_that_ended_leaves_no_address_behind()
    {
        using var home = new TestHome();
        using (var held = ServerLock.Take(home.Path))
        {
            held.Announce("http://127.0.0.1:1", "dev");
            Assert.True(File.Exists(home.OwnerFile));
            Assert.Contains("already serving at http://127.0.0.1:1", Assert.Throws<InvalidOperationException>(() => ServerLock.Take(home.Path)).Message);
        }

        Assert.False(File.Exists(home.OwnerFile));
        ServerLock.Take(home.Path).Dispose();
    }

    [Fact]
    public async Task Servers_under_different_data_folders_do_not_block_each_other()
    {
        using var one = new TestHome();
        using var two = new TestHome();
        using var first = one.Serve();
        try
        {
            using var second = two.Serve();
            try
            {
                var (firstAddress, _) = await TestHome.ListeningAsync(first);
                var (secondAddress, _) = await TestHome.ListeningAsync(second);

                Assert.NotEqual(firstAddress, secondAddress);
            }
            finally
            {
                await TestHome.StopAsync(second);
            }
        }
        finally
        {
            await TestHome.StopAsync(first);
        }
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

    [Fact]
    public async Task A_port_held_by_something_else_is_said_to_be_that_and_the_lock_is_let_go()
    {
        using var home = new TestHome();
        using var other = new TcpListener(IPAddress.Loopback, 0);
        other.Start();
        var port = ((IPEndPoint)other.LocalEndpoint).Port;

        using var refused = home.Serve(port: port);
        var (exitCode, error) = await RefusedAsync(refused);

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains($"Port {port} is in use by something that is not this salon server.", error);
        Assert.DoesNotContain("already serving", error);
        Assert.False(File.Exists(home.OwnerFile));
        ServerLock.Take(home.Path).Dispose();
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_stops_a_starting_server_naming_the_file()
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Path);
        File.WriteAllText(home.List.FilePath, "not json");

        using var server = home.Serve();
        var (exitCode, error) = await RefusedAsync(server);

        Assert.Equal(Program.SetupFailed, exitCode);
        Assert.Contains(home.List.FilePath, error);
        Assert.False(File.Exists(home.OwnerFile));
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

    [Theory]
    [InlineData("serve", "--port", "nope")]
    [InlineData("serve", "--port", "70000")]
    [InlineData("serve", "--open")]
    [InlineData("repos", "add", "a", "b")]
    [InlineData("repos", "remove")]
    [InlineData("run", "direct", "--provider", "fake")]
    [InlineData("task", "direct", "--provider", "fake", "--task", "the old flag")]
    [InlineData("task", "direct", "--provider", "fake", "--run-id", "r1")]
    public void Arguments_a_command_does_not_know_print_the_usage_and_exit_1(params string[] arguments)
    {
        using var home = new TestHome();
        Directory.CreateDirectory(home.Path);

        var (exitCode, output) = Commands.Run("dotnet", home.Path, [home.Setting], [HeldTask.Cli, .. arguments]);

        Assert.Equal(Program.Invalid, exitCode);
        // A command the person is to type, which shows the usage was printed.
        Assert.Contains("salon serve", output);
        Assert.False(File.Exists(Path.Combine(home.Path, ServerLock.LockFile)));
    }
}
