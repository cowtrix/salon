using System.Diagnostics;
using Salon.Providers;
using Salon.Providers.ClaudeCode;

namespace Salon.Providers.ClaudeCode.Tests;

/// <summary>Runs the provider against the stub executable, in a throwaway working directory.</summary>
[Trait("Tier", "process")]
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

    private sealed class NoTools : IStepTools
    {
        public IReadOnlyList<string> Names { get; init; } = ["build", "test"];

        public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken) =>
            Task.FromResult(new ToolCallResult("", 0));
    }

    [Fact]
    public async Task A_step_with_tools_is_pointed_at_them_and_the_token_file_is_kept_out_of_reach_and_removed()
    {
        var endpoint = new ToolEndpoint(new Uri("http://127.0.0.1:5999/mcp"), "token-123");
        var request = Author("author") with { Tools = new NoTools(), ToolEndpoint = endpoint, ToolTimeout = TimeSpan.FromMinutes(3) };

        await RunAsync(request);

        var arguments = File.ReadAllLines(Path.Combine(Scratch, "stub.args")).ToList();
        var configPath = arguments[arguments.IndexOf("--mcp-config") + 1];
        Assert.Equal("mcp__salon__build,mcp__salon__test", arguments[arguments.IndexOf("--allowedTools") + 1]);
        Assert.Contains("--strict-mcp-config", arguments);
        Assert.Equal(ClaudeCommand.AuthorTools, arguments[arguments.IndexOf("--tools") + 1]);
        Assert.Equal(
            """{"mcpServers":{"salon":{"type":"http","url":"http://127.0.0.1:5999/mcp","headers":{"Authorization":"Bearer token-123"},"timeout":240000}}}""",
            File.ReadAllText(Path.Combine(Scratch, "stub.mcp")));
        Assert.Equal("240000", File.ReadAllText(Path.Combine(Scratch, "stub.tooltimeout")));
        Assert.False(File.Exists(configPath));
        Assert.False(Directory.Exists(Path.GetDirectoryName(configPath)));
        Assert.False(Path.GetFullPath(configPath).StartsWith(Path.GetFullPath(_root), StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("build,test,name_task", "mcp__salon__build,mcp__salon__test,mcp__salon__name_task")]
    [InlineData("name_task", "mcp__salon__name_task")]
    [InlineData("build,test", "mcp__salon__build,mcp__salon__test")]
    public async Task The_naming_tool_is_allowed_exactly_when_the_step_has_it(string names, string allowed)
    {
        var endpoint = new ToolEndpoint(new Uri("http://127.0.0.1:5999/mcp"), "token-123");
        var request = Author("author") with { Tools = new NoTools { Names = names.Split(',') }, ToolEndpoint = endpoint };

        await RunAsync(request);

        var arguments = File.ReadAllLines(Path.Combine(Scratch, "stub.args")).ToList();
        Assert.Equal(allowed, arguments[arguments.IndexOf("--allowedTools") + 1]);
    }

    [Fact]
    public void A_call_to_the_naming_tool_is_not_reported_as_a_tool_call()
    {
        var stream = new ClaudeStream(Author("author"));

        var own = stream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"mcp__salon__name_task","input":{"name":"A","icon":"x"}}]}}""");

        Assert.Empty(own);
    }

    [Fact]
    public async Task The_token_file_is_removed_when_the_harness_cannot_be_started()
    {
        var before = Directory.GetDirectories(Path.GetTempPath(), "salon-mcp-*").ToHashSet();
        var request = Author("author") with { Tools = new NoTools(), ToolEndpoint = new ToolEndpoint(new Uri("http://127.0.0.1:5999/mcp"), "token-123") };

        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await foreach (var _ in new ClaudeCodeProvider(Path.Combine(_root, "no-such-claude")).RunStepAsync(request, CancellationToken.None))
            {
            }
        });

        Assert.DoesNotContain(
            Directory.GetDirectories(Path.GetTempPath(), "salon-mcp-*").Except(before),
            d => File.Exists(Path.Combine(d, "mcp.json")) && File.ReadAllText(Path.Combine(d, "mcp.json")).Contains("token-123"));
    }

    [Fact]
    public async Task A_step_without_an_endpoint_gets_no_tool_server_and_no_timeout_setting()
    {
        await RunAsync(Author("author") with { Tools = new NoTools() });

        var arguments = File.ReadAllLines(Path.Combine(Scratch, "stub.args"));
        Assert.DoesNotContain("--mcp-config", arguments);
        Assert.DoesNotContain("--allowedTools", arguments);
        Assert.Equal("", File.ReadAllText(Path.Combine(Scratch, "stub.tooltimeout")));
        Assert.Equal(StepMark.Value, File.ReadAllText(Path.Combine(Scratch, "stub.step")));
    }

    [Fact]
    public void Calls_to_salons_own_tools_are_not_reported_as_tool_calls()
    {
        var stream = new ClaudeStream(Author("author"));

        var own = stream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"mcp__salon__test","input":{"select":["A"]}}]}}""");
        var other = stream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"Grep","input":{"pattern":"x"}}]}}""");

        Assert.Empty(own);
        Assert.Equal("Grep", Assert.IsType<AgentToolCall>(Assert.Single(other)).Name);
    }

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
        Assert.True(finished.NoAnswer);
        Assert.Contains("exit code 3", finished.Result);
        Assert.EndsWith("\nstub: giving up", finished.Result);
    }

    [Fact]
    public async Task A_session_that_stops_without_a_result_fails_the_step()
    {
        var events = await RunAsync(Author("noresult"));

        Assert.Equal(2, events.Count());
        Assert.Equal(new AgentText("about to stop"), events[0]);
        var finished = Assert.IsType<AgentFinished>(events[1]);
        Assert.Equal((false, true), (finished.Succeeded, finished.NoAnswer));
        Assert.Contains("exit code 0", finished.Result);
    }

    [Fact]
    public async Task A_reported_error_fails_the_step()
    {
        var finished = Assert.IsType<AgentFinished>((await RunAsync(Author("error")))[^1]);

        Assert.False(finished.Succeeded);
        Assert.True(finished.NoAnswer);
        Assert.Contains("(error_during_execution)", finished.Result);
        Assert.EndsWith("the model refused", finished.Result);
    }

    [Fact]
    public async Task A_malformed_verdict_fails_the_step()
    {
        var finished = Assert.IsType<AgentFinished>((await RunAsync(Verify("badverdict")))[^1]);

        Assert.False(finished.Succeeded);
        Assert.True(finished.NoAnswer);
        // The word that tells this failure from the others of a session.
        Assert.Contains("verdict", finished.Result);
    }

    [Fact]
    public async Task A_step_that_outlives_its_timeout_fails_and_leaves_no_process_behind()
    {
        var watch = Stopwatch.StartNew();

        var events = await RunAsync(Author("hang") with { Timeout = TimeSpan.FromSeconds(3) });

        var finished = Assert.IsType<AgentFinished>(events[^1]);
        Assert.False(finished.Succeeded);
        Assert.True(finished.NoAnswer);
        Assert.Contains("0.05 minutes", finished.Result);
        Assert.Contains(new AgentText("thinking for a long time"), events);
        Assert.InRange(watch.Elapsed, TimeSpan.FromSeconds(2), TimeSpan.FromMinutes(5));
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
