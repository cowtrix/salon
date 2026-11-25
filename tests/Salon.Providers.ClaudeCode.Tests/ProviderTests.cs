using System.Diagnostics;
using Salon.Providers;
using Salon.Providers.ClaudeCode;

namespace Salon.Providers.ClaudeCode.Tests;

/// <summary>Runs the provider against the stub executable, in a throwaway working directory.</summary>
public sealed class ProviderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    public ProviderTests()
    {
        Directory.CreateDirectory(Work);
        Directory.CreateDirectory(Scratch);
    }

    private string Work => Path.Combine(_root, "work");

    private string Scratch => Path.Combine(_root, "scratch");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    internal static string StubPath()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var tests = output.Parent!.Parent!.Parent!.Parent!.FullName;
        var name = OperatingSystem.IsWindows() ? "stub-claude.exe" : "stub-claude";
        return Path.Combine(tests, "StubClaude", "bin", output.Parent.Name, output.Name, name);
    }

    private async Task<List<AgentEvent>> RunAsync(StepRequest request, CancellationToken cancellationToken = default)
    {
        var events = new List<AgentEvent>();
        await foreach (var e in new ClaudeCodeProvider(StubPath()).RunStepAsync(request, cancellationToken))
        {
            events.Add(e);
        }

        return events;
    }

    private StepRequest Author(string mode) => Requests.Author(Work, Scratch) with { Prompt = $"Do the work.\n[stub:{mode}]\n" };

    private StepRequest Verify(string mode) => Requests.Verify(Work, Scratch) with { Prompt = $"Review it.\n[stub:{mode}]\n" };

    private bool StubIsRunning()
    {
        var id = int.Parse(File.ReadAllText(Path.Combine(Scratch, "stub.pid")));
        try
        {
            using var process = Process.GetProcessById(id);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    [Fact]
    public async Task An_author_step_runs_in_the_working_directory_and_reports_what_it_did()
    {
        var events = await RunAsync(Author("author"));

        Assert.Equal("pass v1", File.ReadAllText(Path.Combine(Work, "src", "ok.txt")));
        Assert.Equal(
            [
                new AgentFileChanged("src/ok.txt"),
                new AgentText("wrote pass v1"),
                new AgentUsage(60, 5, CachedInputTokens: 30),
                new AgentFinished("wrote pass v1", Succeeded: true),
            ],
            events.Where(e => e is not AgentToolCall));
        Assert.Equal(ClaudeCommand.Arguments(Author("author")), File.ReadAllLines(Path.Combine(Scratch, "stub.args")));
    }

    [Fact]
    public async Task A_non_zero_exit_fails_the_step_with_the_exit_code_and_standard_error()
    {
        var finished = Assert.IsType<AgentFinished>((await RunAsync(Author("exit3")))[^1]);

        Assert.False(finished.Succeeded);
        Assert.Equal("claude ended without a result (exit code 3).\nstub: giving up", finished.Result);
    }

    [Fact]
    public async Task A_session_that_stops_without_a_result_fails_the_step()
    {
        var events = await RunAsync(Author("noresult"));

        Assert.Equal(
            [new AgentText("about to stop"), new AgentFinished("claude ended without a result (exit code 0).", Succeeded: false)],
            events);
    }

    [Fact]
    public async Task A_reported_error_fails_the_step()
    {
        var finished = Assert.IsType<AgentFinished>((await RunAsync(Author("error")))[^1]);

        Assert.False(finished.Succeeded);
        Assert.Equal("claude reported an error (error_during_execution). the model refused", finished.Result);
    }

    [Fact]
    public async Task A_malformed_verdict_fails_the_step()
    {
        var finished = Assert.IsType<AgentFinished>((await RunAsync(Verify("badverdict")))[^1]);

        Assert.False(finished.Succeeded);
        Assert.Equal("The verdict was missing or malformed, which counts as a fail.", finished.Result);
    }

    [Fact]
    public async Task A_step_that_outlives_its_timeout_fails_and_leaves_no_process_behind()
    {
        var watch = Stopwatch.StartNew();

        var events = await RunAsync(Author("hang") with { Timeout = TimeSpan.FromSeconds(3) });

        var finished = Assert.IsType<AgentFinished>(events[^1]);
        Assert.False(finished.Succeeded);
        Assert.StartsWith("claude was stopped after 0.05 minutes without finishing.", finished.Result);
        Assert.Contains(new AgentText("thinking for a long time"), events);
        Assert.InRange(watch.Elapsed, TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(30));
        Assert.False(StubIsRunning());
    }

    [Fact]
    public async Task Cancelling_a_step_stops_the_process()
    {
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(3));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunAsync(Author("hang"), cancel.Token));

        Assert.False(StubIsRunning());
    }

    [Fact]
    public async Task A_missing_executable_is_an_error_the_driver_can_report()
    {
        var provider = new ClaudeCodeProvider(Path.Combine(_root, "no-such-claude"));

        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await foreach (var _ in provider.RunStepAsync(Author("author"), CancellationToken.None))
            {
            }
        });
    }

    [Fact]
    public void The_adapter_references_only_the_provider_contract()
    {
        var references = typeof(ClaudeCodeProvider).Assembly.GetReferencedAssemblies().Select(a => a.Name!);

        Assert.Equal(["Salon.Providers.Abstractions"], references.Where(name => name.StartsWith("Salon", StringComparison.Ordinal)));
    }
}
