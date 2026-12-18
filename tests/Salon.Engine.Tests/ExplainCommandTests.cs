using Microsoft.Extensions.DependencyInjection;
using Salon.Cli;
using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class ExplainCommandTests : IDisposable
{
    private const string Description = "SECRET-TASK-TEXT";
    private const string Role = "ROLE-TEXT-OF-THE-REVIEW";

    private readonly SimulatedTestRepo _repo = new();
    private readonly string _data = Path.Combine(Path.GetTempPath(), "salon-tests", "explain-" + Guid.NewGuid().ToString("N")[..12]);

    public ExplainCommandTests() => Directory.CreateDirectory(_data);

    public void Dispose()
    {
        _repo.Dispose();
        try
        {
            Directory.Delete(_data, recursive: true);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
        }
    }

    [Fact]
    public async Task A_review_leads_to_the_author_step_it_judged()
    {
        await Run(Passing);

        var review = await Explained("t", "review");

        Assert.Contains("a review, which judges implement", review);
        const string Follow = "To read a judged step: salon ";
        var next = review.Split('\n').Single(l => l.StartsWith(Follow, StringComparison.Ordinal))[Follow.Length..].Trim();
        var author = await Explained(next.Split(' ')[1..]);
        Assert.Contains("Step 'implement' of task t", author);
        Assert.Contains("Changed file: src/ok.txt", author);
        Assert.DoesNotContain(Description, review + author);
    }

    [Fact]
    public async Task Two_attempts_are_told_apart_and_a_later_change_of_settings_rewrites_neither()
    {
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [Failing, Passing] } });
        var interrupted = _repo.DriverWithChecks(provider);
        interrupted.Probe = (point, step, attempt) => point == DriverPoint.AfterStepStarted && step == "implement" && attempt == 2;
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => interrupted.StartAsync(Templates.Load("reviewed"), new TaskOptions { TaskId = "t" }));
        _repo.WriteConfig(DefaultConfig with
        {
            Models = new Dictionary<string, string> { ["cheap"] = "model-new", ["strong"] = "model-new", ["verifier"] = "model-new" },
        });
        await _repo.DriverWithChecks(provider).ResumeAsync("t");

        var first = await Explained("t", "implement", "--attempt", "1");
        var last = await Explained("t", "implement");

        Assert.Contains("Attempt 1, started 1 time.", first);
        Assert.DoesNotContain("UNFINISHED", first);
        Assert.Contains("Attempt 2, started 2 times.", last);
        Assert.Contains("UNFINISHED", last);
        // What a start recorded is what was asked then, whatever the settings say now.
        Assert.All([first, last], output =>
        {
            Assert.Contains("Requested model: model-b", output);
            Assert.DoesNotContain("model-new", output);
        });
    }

    [Fact]
    public async Task A_task_is_found_by_its_address_and_a_missing_record_is_named()
    {
        await Run(Passing);

        Assert.Contains("Step 'implement' of task t (TST-TK-1)", await Explained("TST-TK-1", "implement"));

        foreach (var file in new[] { "workflow.json", "events.jsonl" })
        {
            var path = Path.Combine(_repo.TasksDirectory, "t", file);
            var kept = File.ReadAllBytes(path);
            File.Delete(path);
            var (exitCode, output) = await Explain("TST-TK-1", "implement");
            File.WriteAllBytes(path, kept);
            Assert.NotEqual(0, exitCode);
            Assert.Contains(file, output);
        }
    }

    [Fact]
    public async Task A_step_saved_with_no_role_says_so_and_a_role_is_shown_only_when_asked_for()
    {
        await Run(Passing);

        var missing = await Explained("t", "implement", "--role");
        var unasked = await Explained("t", "implement");
        var review = await Explained("t", "review");
        var asked = await Explained("t", "review", "--role");

        Assert.Contains("Role text: unavailable.", missing);
        Assert.Contains("The role is unavailable", unasked);
        Assert.DoesNotContain("Role text", unasked);
        Assert.DoesNotContain(Role, review);
        Assert.Contains(Role, asked);
    }

    [Fact]
    public async Task With_a_broken_salon_json_the_records_are_shown_and_what_needs_it_is_left_undecided()
    {
        await Run(Passing);
        _repo.Write(SalonConfig.RelativePath, "not json");

        var output = await Explained("t", "implement");

        Assert.Contains("Requested model: model-b", output);
        Assert.Contains("this build's built-in paths only", output);
        Assert.Contains("Today's configuration:", output);
        var undecided = output.Split('\n').First(l => l.TrimStart().StartsWith("undecided:", StringComparison.Ordinal));
        Assert.All(
            [ToolCommands.Build, ToolCommands.Test, ToolCommands.Report, ToolCommands.Look],
            tool => Assert.Contains(tool, undecided.Trim()["undecided: ".Length..].Split(", ")));
    }

    [Theory]
    [InlineData("nothing", "implement", null, "'nothing'")]
    [InlineData("t", "nope", null, "'nope'")]
    [InlineData("t", "implement", "0", "not 0")]
    [InlineData("t", "implement", "9", "9")]
    [InlineData("t", "approve", "1", "'approve'")]
    public async Task What_cannot_be_selected_is_refused_by_name(string task, string step, string? attempt, string named)
    {
        await Run(Passing);

        var (exitCode, output) = await Explain(attempt is null ? [task, step] : [task, step, "--attempt", attempt]);

        Assert.NotEqual(0, exitCode);
        Assert.Contains(named, output);
    }

    [Theory]
    [InlineData("workflow.json")]
    [InlineData("events.jsonl")]
    public async Task An_unreadable_record_fails_naming_the_task_and_the_file(string file)
    {
        await Run(Passing);
        File.WriteAllText(Path.Combine(_repo.TasksDirectory, "t", file), "not json\nnot json\n");

        var (exitCode, output) = await Explain("t", "implement");

        Assert.NotEqual(0, exitCode);
        Assert.Contains("'t'", output);
        Assert.Contains(file, output);
    }

    /// <summary>A task of the reviewed workflow, its author saved with no role, run to its gate.</summary>
    private async Task Run(params FakeAttempt[] attempts)
    {
        var reviewed = Templates.Load("reviewed");
        var workflow = reviewed with
        {
            Steps = [.. reviewed.Steps.Select(s => s.Id switch
            {
                "implement" => s with { Role = "" },
                "review" => s with { Role = Role },
                _ => s,
            })],
        };
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [.. attempts] } });
        await _repo.DriverWithChecks(provider).StartAsync(workflow, new TaskOptions { TaskId = "t", Description = Description });
    }

    private async Task<string> Explained(params string[] arguments)
    {
        var (exitCode, output) = await Explain(arguments);
        Assert.True(exitCode == 0, output);
        return output;
    }

    /// <summary>Runs explain, and holds it to reading only: nothing written, started or asked of a provider.</summary>
    private async Task<(int ExitCode, string Output)> Explain(params string[] arguments)
    {
        var provider = new FakeProvider(new FakeScript());
        var commands = new TableCommandRunner();
        var servers = 0;
        var before = Left();

        var result = await InProcessSalon.RunAsync(
            _repo.Root,
            _data,
            _repo.Source,
            salon => salon
                .AddSingleton<ProviderMaker>((_, _) => provider)
                .AddSingleton<ICommandRunner>(commands)
                .AddSingleton<ToolServerMaker>(() =>
                {
                    servers++;
                    throw new InvalidOperationException("explain started a tool server.");
                }),
            ["explain", .. arguments]);

        Assert.Equal(before, Left());
        Assert.Empty(provider.Requests);
        Assert.Empty(commands.Requests);
        Assert.Equal(0, servers);
        return result;
    }

    /// <summary>The task folders byte for byte, and what source control holds.</summary>
    private string[] Left() =>
    [
        .. Directory.Exists(_repo.TasksDirectory)
            ? Directory.EnumerateFiles(_repo.TasksDirectory, "*", SearchOption.AllDirectories)
                .Order(StringComparer.Ordinal)
                .Select(f => $"{f} {Convert.ToBase64String(File.ReadAllBytes(f))}")
            : [],
        _repo.Head(),
        $"{_repo.WorkingCopyCount()} working copies",
        .. _repo.SalonBranches(),
        .. _repo.Status(),
    ];
}
