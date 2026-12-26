using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

/// <summary>
/// A simulated repository that <c>salon</c> is run on inside the test, with a folder beside it for salon's data and for
/// the files a command is handed, so that none of them shows in the repository.
/// </summary>
internal sealed class CommandedRepo : IDisposable
{
    private readonly string _beside = Path.Combine(Path.GetTempPath(), "salon-tests", "command-" + Guid.NewGuid().ToString("N")[..12]);
    private int _files;

    public CommandedRepo() => Directory.CreateDirectory(_beside);

    public SimulatedTestRepo Repo { get; } = new();

    /// <summary>The folder salon keeps its data in, for what a test has to set there before it runs a command.</summary>
    public string Data => _beside;

    /// <summary>Runs a command line, and waits for a command that drives a task until the task stops.</summary>
    public Task<(int ExitCode, string Output)> Salon(params string[] arguments) => Salon(_ => { }, arguments);

    /// <param name="register">Replaces what the run is made of.</param>
    public Task<(int ExitCode, string Output)> Salon(Action<Microsoft.Extensions.DependencyInjection.IServiceCollection> register, params string[] arguments) =>
        InProcessSalon.RunAsync(Repo.Root, _beside, Repo.Source, register,
            arguments is ["task" or "resume" or "retry" or "decide" or "budget" or "answer" or "merge", ..] ? [.. arguments, "--wait"] : arguments);

    public string File(string content, string extension = "json")
    {
        var path = Path.Combine(_beside, $"file-{++_files}.{extension}");
        System.IO.File.WriteAllText(path, content);
        return path;
    }

    public string Script(FakeScript script) => File(script.ToJson());

    public string Workflow(Workflow workflow) => File(SalonJson.Serialize(workflow));

    /// <summary>
    /// The direct workflow without its check step. A command's checks are run by the shell, so a workflow that has none
    /// is what lets a test of a command start no process. Its author writes only under <c>docs/</c>, as a review that no
    /// check comes before requires.
    /// </summary>
    public static Workflow Unchecked
    {
        get
        {
            var direct = Templates.Load("direct");
            return direct with
            {
                Steps = [.. direct.Steps.Where(s => s.Kind != StepKind.Check).Select(s => s.Kind == StepKind.Author ? s with { WriteScope = ["docs/notes/**"] } : s)],
            };
        }
    }

    /// <summary>The file <see cref="Passing"/> writes.</summary>
    public const string Written = "docs/notes/ok.txt";

    /// <summary>An attempt of <see cref="Unchecked"/>'s author that changes a file it may.</summary>
    public static FakeAttempt Passing => SimulatedTestRepo.Writes(Written, "pass");

    /// <summary>Starts a task of the unchecked workflow with the fake provider, and gives its id too.</summary>
    public async Task<(int ExitCode, string Output, string TaskId)> Start(FakeScript script, params string[] more)
    {
        var (exitCode, output) = await Salon(["task", Workflow(Unchecked), "--provider", "fake", "--script", Script(script), .. more]);
        return (exitCode, output, TaskIdFrom(output));
    }

    public static string TaskIdFrom(string output)
    {
        var line = output.Split('\n').FirstOrDefault(l => l.StartsWith("task ", StringComparison.Ordinal))
            ?? throw new InvalidOperationException($"No task was started: {output}");
        return line.Split(' ')[1].TrimEnd(':');
    }

    public void Dispose()
    {
        Repo.Dispose();
        try
        {
            Directory.Delete(_beside, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }
}
