using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Engine.Tests;

namespace Salon.Host.Tests;

/// <summary>
/// A simulated repository whose salon.json names the fake provider, a launcher of it that starts the stand-in, and the
/// means to do inside the test what was asked to be started.
/// </summary>
internal sealed class SimulatedLaunch : IDisposable
{
    private readonly string _outside = Path.Combine(Path.GetTempPath(), "salon-tests", "launch-sim-" + Guid.NewGuid().ToString("N")[..12]);

    public SimulatedLaunch(Providers.Fake.FakeScript? fake = null, string provider = "fake", SimulatedLaunch? beside = null, int? takeInIntervalMinutes = null)
    {
        Directory.CreateDirectory(_outside);
        Script = Path.Combine(_outside, "fake-script.json");
        File.WriteAllText(Script, (fake ?? SimulatedTestRepo.Script(SimulatedTestRepo.Passing)).ToJson());
        Repo = new SimulatedTestRepo(SimulatedTestRepo.DefaultConfig with
        {
            Provider = provider,
            ProviderOptions = new Dictionary<string, string> { ["script"] = Script },
            TakeInIntervalMinutes = takeInIntervalMinutes,
        }, beside?.Repo);
        Launcher = StandIn.Launcher(Repo.Root);
    }

    public SimulatedTestRepo Repo { get; }

    public string Script { get; }

    public StandIn StandIn { get; } = new();

    public DataFolder Home { get; } = new();

    public TaskLauncher Launcher { get; }

    public string Folder(string taskId) => Path.Combine(Repo.TasksDirectory, taskId);

    /// <summary>What a task's driver.out holds, which a command run inside the test still has open.</summary>
    public string DriverOutput(string taskId)
    {
        using var stream = new FileStream(Path.Combine(Folder(taskId), "driver.out"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        return new StreamReader(stream).ReadToEnd();
    }

    /// <summary>Does what the latest start asked for.</summary>
    public Task<(int ExitCode, string Output)> RunLastAsync() => StandIn.RunAsync(StandIn.Launches[^1], Home.Path, Repo.Source);

    /// <summary>Asks for a task and does what was asked, to where the task comes to rest. Its id.</summary>
    public async Task<string> TaskAsync(string description = "Do it", string workflow = "direct", long? budget = null)
    {
        var asked = await Launcher.StartAsync(description, workflow, budget);
        Assert.True(asked.Done, asked.Message);
        var (_, output) = await RunLastAsync();
        return Driven(output);
    }

    /// <summary>As <see cref="TaskAsync"/>, for a task dispatched by the one named; empty for the person.</summary>
    public async Task<string> TaskStartedByAsync(string dispatchedBy)
    {
        var asked = await Launcher.StartAsync("Do it", "direct", null, dispatchedBy);
        Assert.True(asked.Done, asked.Message);
        var (_, output) = await RunLastAsync();
        return Driven(output);
    }

    /// <summary>The task a command run by <see cref="StandIn.RunAsync"/> said it was driving.</summary>
    public static string Driven(string output)
    {
        var line = output.Split('\n').FirstOrDefault(l => l.StartsWith(TaskLauncher.DrivingPrefix, StringComparison.Ordinal));
        Assert.True(line is not null, output);
        return line[TaskLauncher.DrivingPrefix.Length..].Trim();
    }

    public void Dispose()
    {
        StandIn.Dispose();
        Repo.Dispose();
        Home.Dispose();
        try
        {
            Directory.Delete(_outside, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}

/// <summary>What the stand-in was started with. <paramref name="Files"/> holds the text of each file an argument named.</summary>
internal sealed record Launched(string[] Arguments, Dictionary<string, string> Files, string WorkingFolder, int ProcessId)
{
    /// <summary>The value given after an option.</summary>
    public string After(string option) => Arguments[Array.IndexOf(Arguments, option) + 1];
}

/// <summary>
/// The program a test gives in place of <c>salon</c> where something is to be started. It records what it was started
/// with and answers as told. What the command would do to a repository, <see cref="RunAsync"/> does inside the test.
/// </summary>
internal sealed class StandIn : IDisposable
{
    private readonly string _folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "salon-tests", "stand-in-" + Guid.NewGuid().ToString("N")[..12])).FullName;
    private int _run;

    public string FileName => "dotnet";

    public IReadOnlyList<string> Leading => [Path.Combine(Commands.BuildOutput("tests", "StubSalon"), "stub-salon.dll"), "--stand-in", _folder];

    public TaskLauncher Launcher(string repositoryRoot) => new(repositoryRoot, FileName, Leading);

    /// <summary>Holds a refused command to never having said it drives, which a launcher takes as done whatever follows.</summary>
    public static void NeverDriving(string output) =>
        Assert.DoesNotContain(output.Split('\n'), line => line.StartsWith(TaskLauncher.DrivingPrefix, StringComparison.Ordinal));

    /// <summary>Every start so far, the earliest first.</summary>
    public IReadOnlyList<Launched> Launches =>
        [.. Directory.GetFiles(_folder, "launch-*.json").Order(StringComparer.Ordinal).Select(f => JsonSerializer.Deserialize<Launched>(File.ReadAllText(f))!)];

    public void Says(string output, int exitCode = 0, string complains = "")
    {
        File.WriteAllText(Path.Combine(_folder, "says"), output);
        File.WriteAllText(Path.Combine(_folder, "exits"), exitCode.ToString(System.Globalization.CultureInfo.InvariantCulture));
        File.WriteAllText(Path.Combine(_folder, "complains"), complains);
    }

    /// <summary>Has each start go on after it has answered, until <see cref="LetGo"/>.</summary>
    public void Hold() => File.WriteAllText(Path.Combine(_folder, "holds"), "");

    public void LetGo() => File.Delete(Path.Combine(_folder, "holds"));

    /// <summary>
    /// Runs inside the test what the stand-in was asked to start, on the source control given. The files the command
    /// named are written again, because the launcher removes them once the start has answered.
    /// </summary>
    public Task<(int ExitCode, string Output)> RunAsync(Launched launch, string dataFolder, SourceControl.ISourceControl sourceControl, Action<IServiceCollection>? register = null)
    {
        var again = Directory.CreateDirectory(Path.Combine(_folder, $"again-{_run++}")).FullName;
        var arguments = launch.Arguments.Select(argument =>
        {
            // A file still there was not the launcher's to remove, and may be a program, which is no text.
            if (!launch.Files.TryGetValue(argument, out var text) || File.Exists(argument))
            {
                return argument;
            }

            var copy = Path.Combine(again, Path.GetFileName(argument));
            File.WriteAllText(copy, text);
            return copy;
        }).ToArray();
        return InProcessSalon.RunAsync(launch.WorkingFolder, dataFolder, sourceControl, register ?? (_ => { }), arguments);
    }

    public void Dispose()
    {
        LetGo();
        try
        {
            Directory.Delete(_folder, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
