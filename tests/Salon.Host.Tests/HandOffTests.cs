using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Engine;
using Salon.Engine.Tests;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.TestRepo;

namespace Salon.Host.Tests;

/// <summary>The commands that drive a task hand over to a process of their own, unless they are told to wait.</summary>
// On git: the command that returns while its task goes on is a real `salon`; the others hand over to the stand-in.
[Trait("Tier", "process")]
public class HandOffTests
{
    /// <summary>Runs a command inside the test which hands over to the stand-in.</summary>
    private static Task<(int ExitCode, string Output)> Salon(SimulatedLaunch launch, params string[] arguments) =>
        InProcessSalon.RunAsync(launch.Repo.Root, launch.Home.Path, launch.Repo.Source,
            services => services.AddSingleton(new OtherSalon(launch.StandIn.FileName, launch.StandIn.Leading)), arguments);

    private static string ScriptIn(TestRepo repo, FakeScript script)
    {
        var path = Path.Combine(repo.Root, ".git", "fake-script.json");
        File.WriteAllText(path, script.ToJson());
        return path;
    }

    private static string[] Task(string workflow, string script, string id, params string[] more) =>
        ["task", workflow, "--provider", "fake", "--script", script, "--task-id", id, .. more];

    [Fact]
    public async Task A_command_returns_once_the_task_is_under_way_and_the_task_goes_on_without_it()
    {
        using var launch = new LaunchRepo(held: true);
        ScriptIn(launch.Repo, Script(Passing));
        File.WriteAllText(Path.Combine(launch.Repo.Root, ".git", "words.txt"), "Hold on");
        var folder = Directory.CreateDirectory(Path.Combine(launch.Repo.Root, "from-here")).FullName;
        var info = new ProcessStartInfo("dotnet") { WorkingDirectory = folder, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
        foreach (var argument in (string[])[HeldTask.Cli, .. Task("direct", "../.git/fake-script.json", "away", "--description-file", "../.git/words.txt")])
        {
            info.ArgumentList.Add(argument);
        }

        using var caller = Process.Start(info)!;
        var output = caller.StandardOutput.ReadToEndAsync();
        var error = caller.StandardError.ReadToEndAsync();

        // Both streams end while the task is held, so the process that goes on has neither of them.
        await System.Threading.Tasks.Task.WhenAll(output, error).WaitAsync(TimeSpan.FromSeconds(60));
        await caller.WaitForExitAsync();

        Assert.True(caller.ExitCode == 0, await output + await error);
        Assert.Contains("task away: under way", await output);
        Assert.Contains("driver.out", await output);
        HeldTask.WaitFor(() => launch.Waiting, "the task to reach its test check");
        var driver = TaskLock.Driver(launch.Folder("away"));
        Assert.NotNull(driver);
        Assert.NotEqual(caller.Id, driver.ProcessId);
        Assert.Equal("Hold on", Assert.IsType<TaskStarted>(launch.LiveEvents("away")[0]).Description);

        launch.LetGo();
        launch.WaitUntilAtRest("away");

        Assert.Contains(launch.Repo.Events("away"), e => e is GateOpened);
        HeldTask.WaitFor(() => launch.DriverOutput("away").Contains("task away: AwaitingGate"), "the driver to say how the task stands");
    }

    // Only the bytes a started `salon` puts in a pipe show the encoding; a command run inside a test writes to a string.
    [Fact]
    public async Task What_salon_writes_to_a_pipe_is_UTF_8_on_both_streams()
    {
        using var launch = new LaunchRepo();
        ScriptIn(launch.Repo, Script(Passing));
        var strict = new UTF8Encoding(false, throwOnInvalidBytes: true);

        async Task<(string Output, string Error)> Started(params string[] arguments)
        {
            var info = new ProcessStartInfo("dotnet") { WorkingDirectory = launch.Repo.Root, RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false };
            foreach (var argument in (string[])[HeldTask.Cli, .. arguments])
            {
                info.ArgumentList.Add(argument);
            }

            using var salon = Process.Start(info)!;
            using var output = new MemoryStream();
            using var error = new MemoryStream();
            await System.Threading.Tasks.Task.WhenAll(
                salon.StandardOutput.BaseStream.CopyToAsync(output), salon.StandardError.BaseStream.CopyToAsync(error)).WaitAsync(TimeSpan.FromSeconds(60));
            await salon.WaitForExitAsync();
            return (strict.GetString(output.ToArray()), strict.GetString(error.ToArray()));
        }

        await Started(["--wait", .. Task("direct", ".git/fake-script.json", "piped")]);

        Assert.Contains(" · ", (await Started("status", "piped")).Output);
        Assert.Contains("é·→", (await Started("status", "é·→")).Error);
    }

    [Fact]
    public async Task Wait_given_first_or_last_gives_how_the_task_stopped_and_without_it_only_that_it_was_taken_in_hand()
    {
        using var launch = new SimulatedLaunch(SimulatedTestRepo.Script(SimulatedTestRepo.Failing));
        launch.StandIn.Says("driving returned\n");

        var first = await Salon(launch, ["--wait", .. Task("reviewed", launch.Script, "first")]);
        var last = await Salon(launch, [.. Task("reviewed", launch.Script, "last"), "--wait"]);
        Assert.Empty(launch.StandIn.Launches);
        var returned = await Salon(launch, Task("reviewed", launch.Script, "returned"));
        var asked = Assert.Single(launch.StandIn.Launches);
        var (exitCode, output) = await launch.RunLastAsync();

        Assert.Equal((2, 2, 0), (first.ExitCode, last.ExitCode, returned.ExitCode));
        Assert.Contains("task first: Escalated", first.Output);
        Assert.Contains("task last: Escalated", last.Output);
        Assert.Contains("task returned: under way", returned.Output);
        Assert.Equal([TaskLauncher.Detached, .. Task("reviewed", launch.Script, "returned")], asked.Arguments);
        Assert.Equal(2, exitCode);
        Assert.Contains("task returned: Escalated", output + launch.DriverOutput("returned"));
    }

    [Fact]
    public async Task A_refusal_before_the_task_is_in_hand_reaches_the_caller_with_its_own_exit_code()
    {
        using var launch = new SimulatedLaunch();
        var direct = Templates.Load("direct");
        var noGate = Path.Combine(launch.Repo.Root, "no-gate.json");
        File.WriteAllText(noGate, SalonJson.Serialize(direct with { Steps = [.. direct.Steps.Take(3)] }));

        async Task Refused(int code, string said, params string[] arguments)
        {
            // What the started program answers is what a real one answers the same command line, run here.
            launch.StandIn.Says("", exitCode: code, complains: said + "\n");
            var caller = await Salon(launch, arguments);
            var (exitCode, output) = await launch.RunLastAsync();

            Assert.Equal((code, code), (caller.ExitCode, exitCode));
            Assert.Contains(said, caller.Output);
            Assert.Contains(said, output);
            Assert.DoesNotContain(": under way", caller.Output);
            StandIn.NeverDriving(output);
        }

        await Refused(1, "SAL007", Task(noGate, launch.Script, "never"));
        await Refused(4, "Task 'no-such-task' was not found.", "resume", "no-such-task");
        // A command the person is to type, which shows the usage was printed.
        await Refused(1, "salon decide", "decide", "no-such-task", "maybe");
    }
}

/// <summary>What a command that is to hand over nothing does, run inside the test.</summary>
public class HandOffInsideTests
{
    [Fact]
    public async Task A_command_that_drives_nothing_says_what_it_did_and_returns_its_own_exit_code()
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();
        Directory.CreateDirectory(home.Path);
        // A task of documents needs no check, and so starts nothing.
        var direct = Templates.Load("direct");
        var workflow = Path.Combine(home.Path, "plan.json");
        File.WriteAllText(workflow, SalonJson.Serialize(direct with
        {
            Id = Plans.Workflow,
            Steps = [.. direct.Steps.Where(s => s.Kind != StepKind.Check).Select(s => s.Id == "implement" ? s with { WriteScope = ["docs/notes/**"] } : s)],
        }));
        FakeToolCall Ask(string question) => new() { Tool = Questions.Ask, Select = [question, "", "Step b"] };
        var document = SimulatedTestRepo.Writes("docs/notes/ok.txt", "pass");
        var script = Path.Combine(home.Path, "fake-script.json");
        File.WriteAllText(script, SimulatedTestRepo.Script(document with { ToolCalls = [Ask("Who?"), Ask("When?")] }, document).ToJson());
        Task<(int ExitCode, string Output)> Run(params string[] arguments) => InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, arguments);
        var started = await Run("task", workflow, "--provider", "fake", "--script", script, "--task-id", "asks", "--wait");
        Assert.True(started.ExitCode == 0, started.Output);
        var number = repo.Events("asks").OfType<QuestionAsked>().First().Seq.ToString(System.Globalization.CultureInfo.InvariantCulture);

        // As the process the command hands over to is run: what it says there, and how it ends, is what the caller gets.
        var recorded = await Run("--detached", "answer", "asks", number, "Me.");
        var refused = await Run("--detached", "answer", "asks", "99", "Me.");

        Assert.Equal((0, 4), (recorded.ExitCode, refused.ExitCode));
        Assert.Contains($"question {number}: replied to", recorded.Output);
        Assert.Contains("no question 99", refused.Output);
        // The line that would have the caller say the task is under way.
        Assert.DoesNotContain(TaskLauncher.DrivingPrefix + "asks", recorded.Output);
        Assert.Equal("Me.", Assert.Single(repo.Events("asks").OfType<QuestionReplied>()).Text);
    }

    [Theory]
    [InlineData("decline", "r", "--wait")]
    [InlineData("--wait", "validate", "direct")]
    [InlineData("--detached", "resume", "r", "--wait")]
    public async Task Wait_is_refused_where_it_means_nothing(params string[] command)
    {
        using var repo = new SimulatedTestRepo();
        using var home = new DataFolder();

        var (exitCode, output) = await InProcessSalon.RunAsync(repo.Root, home.Path, repo.Source, command);

        Assert.Equal(1, exitCode);
        // A command the person is to type, which shows the usage was printed.
        Assert.Contains("salon decide", output);
    }
}
