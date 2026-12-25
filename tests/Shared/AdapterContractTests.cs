using System.Diagnostics;
using System.Text.Json;

namespace Salon.Providers.Tests;

/// <summary>
/// What every real adapter must do with the process that stands in for its harness, `stub-claude`. The stub does
/// what its prompt's <c>[stub:mode]</c> says, in the form the adapter's harness prints it. A project that compiles
/// this file gives the adapter and says how the tools it granted show on the command line.
/// </summary>
public abstract class AdapterContractTests : IDisposable
{
    private const string Token = "tok-SECRET-5f3a9c";
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    protected AdapterContractTests()
    {
        Directory.CreateDirectory(Work);
        Directory.CreateDirectory(Out);
    }

    /// <summary>The adapter, set to start <paramref name="stub"/> as its harness.</summary>
    protected abstract IAgentProvider Provider(string stub);

    /// <summary>The names of the tools the harness was told to offer, from the command line it was started with.</summary>
    protected abstract IReadOnlyList<string> OfferedTools(IReadOnlyList<string> arguments);

    private string Work => Path.Combine(_root, "work");

    protected string Out => Path.Combine(_root, "out");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private static string StubPath()
    {
        var output = new DirectoryInfo(AppContext.BaseDirectory.TrimEnd(Path.DirectorySeparatorChar));
        var tests = output.Parent!.Parent!.Parent!.Parent!.FullName;
        var name = OperatingSystem.IsWindows() ? "stub-claude.exe" : "stub-claude";
        return Path.Combine(tests, "StubClaude", "bin", output.Parent.Name, output.Name, name);
    }

    private sealed class Granted(params string[] names) : IStepTools
    {
        public IReadOnlyList<string> Names { get; } = names;

        public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken) =>
            Task.FromResult(new ToolCallResult("", 0));
    }

    protected StepRequest Request(string mode, AgentStepKind kind = AgentStepKind.Author, bool tools = false) => new()
    {
        TaskId = "r",
        StepId = kind == AgentStepKind.Verify ? "review" : "implement",
        Attempt = 1,
        Role = "",
        Prompt = $"Do the work.\n[stub:{mode}]\n[out:{Out}]\n",
        Model = "model-a",
        Kind = kind,
        WorkingDirectory = Work,
        ScratchDirectory = Out,
        Tools = tools ? new Granted("test") : null,
        ToolEndpoint = tools ? new ToolEndpoint(new Uri("http://127.0.0.1:5999/mcp"), Token) : null,
    };

    protected async Task<List<AgentEvent>> RunAsync(StepRequest request, CancellationToken cancellationToken = default)
    {
        var events = new List<AgentEvent>();
        await foreach (var e in Provider(StubPath()).RunStepAsync(request, cancellationToken))
        {
            events.Add(e);
        }

        return events;
    }

    private async Task<AgentFinished> FinishAsync(StepRequest request) => Assert.IsType<AgentFinished>((await RunAsync(request))[^1]);

    private int? StubId() => int.TryParse(File.Exists(Path.Combine(Out, "stub.pid")) ? File.ReadAllText(Path.Combine(Out, "stub.pid")) : "", out var id) ? id : null;

    private async Task WaitForStubAsync()
    {
        for (var tries = 0; tries < 300 && StubId() is null; tries++)
        {
            await Task.Delay(100);
        }

        Assert.NotNull(StubId());
    }

    private async Task AssertStubGoneAsync()
    {
        var id = StubId()!.Value;
        for (var tries = 0; tries < 50; tries++)
        {
            try
            {
                using var process = Process.GetProcessById(id);
                if (process.HasExited)
                {
                    return;
                }
            }
            catch (ArgumentException)
            {
                return;
            }

            await Task.Delay(100);
        }

        Assert.Fail($"The stand-in process {id} is still running.");
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task Only_the_granted_tools_are_offered_to_the_harness()
    {
        await RunAsync(Request("author", tools: true));

        Assert.Equal(["test"], OfferedTools(File.ReadAllLines(Path.Combine(Out, "stub.args"))));
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task The_search_key_does_not_reach_the_harness()
    {
        const string Variable = Salon.Core.Rights.SearchKeyVariable;
        var before = Environment.GetEnvironmentVariable(Variable);
        try
        {
            Environment.SetEnvironmentVariable(Variable, "tvly-secret-key");

            await RunAsync(Request("author"));

            Assert.Equal("absent", File.ReadAllText(Path.Combine(Out, "stub.searchkey")));
        }
        finally
        {
            Environment.SetEnvironmentVariable(Variable, before);
        }
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_pass_a_fail_and_an_unreadable_verdict_end_differently()
    {
        var pass = await FinishAsync(Request("verdict-pass", AgentStepKind.Verify));
        var fail = await FinishAsync(Request("verdict-fail", AgentStepKind.Verify));
        var unreadable = await FinishAsync(Request("unreadable", AgentStepKind.Verify));

        Assert.Equal((true, false), (pass.Succeeded, pass.NoAnswer));
        Assert.Equal((false, false), (fail.Succeeded, fail.NoAnswer));
        Assert.Equal((false, true), (unreadable.Succeeded, unreadable.NoAnswer));
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task Usage_is_counted_once()
    {
        var events = await RunAsync(Request("usage"));

        var usage = Assert.Single(events.OfType<AgentUsage>());
        Assert.Equal(new AgentUsage(60, 5, CachedInputTokens: 30), usage with { SessionTokens = 0, FirstCallFresh = null });
    }

    private bool KeepsSessions => Provider(StubPath()).Capabilities.HasFlag(ProviderCapabilities.Resume);

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_continued_step_goes_on_in_the_session_its_first_run_began()
    {
        if (!KeepsSessions)
        {
            return;
        }

        var id = Guid.NewGuid().ToString();
        var first = Request("session") with { Session = new StepSession(id, First: true) };
        await RunAsync(first with { Prompt = "Remember the heron.\n" + first.Prompt });

        var events = await RunAsync(Request("session") with { Session = new StepSession(id, First: false) });

        Assert.Contains("heron", string.Concat(events.OfType<AgentText>().Select(t => t.Text)));
        Assert.True(Assert.IsType<AgentFinished>(events[^1]).Succeeded);
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_step_that_continues_a_session_not_held_reports_it_lost_and_says_nothing_to_the_agent()
    {
        if (!KeepsSessions)
        {
            return;
        }

        var events = await RunAsync(Request("session") with { Session = new StepSession(Guid.NewGuid().ToString(), First: false) });

        Assert.Single(events.OfType<AgentSessionLost>());
        Assert.Empty(events.OfType<AgentText>());
        var finished = Assert.IsType<AgentFinished>(events[^1]);
        Assert.Equal((false, true), (finished.Succeeded, finished.NoAnswer));
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_usage_limit_is_reported_as_the_limit_and_a_plain_error_is_not()
    {
        var limit = await FinishAsync(Request("limit"));
        var error = await FinishAsync(Request("error"));

        Assert.False(limit.Succeeded);
        Assert.NotNull(limit.Limit);
        Assert.False(error.Succeeded);
        Assert.Null(error.Limit);
        Assert.Contains("the model refused", error.Result);
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task Cancelling_a_step_ends_the_run_and_leaves_no_process()
    {
        using var cancel = new CancellationTokenSource();
        var run = Task.Run(() => RunAsync(Request("hang-holding"), cancel.Token));
        await WaitForStubAsync();
        // Its handle is taken before the cancel, so this process is asked after and not a later one with its id.
        using var stub = Process.GetProcessById(StubId()!.Value);
        _ = stub.SafeHandle;

        await cancel.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        // The run is over, so the process is: it is given no time here.
        Assert.True(stub.WaitForExit(0), $"The stand-in process {stub.Id} is still ending.");
    }

    [Fact]
    [Trait("Tier", "process")]
    public async Task A_step_that_outlives_its_timeout_ends_as_timed_out_and_leaves_no_process()
    {
        var finished = await FinishAsync(Request("hang") with { Timeout = TimeSpan.FromSeconds(3) });

        Assert.True(finished.TimedOut);
        Assert.False(finished.Succeeded);
        await AssertStubGoneAsync();
    }

    [Theory]
    [Trait("Tier", "process")]
    [InlineData("leak")]
    [InlineData("leakfail")]
    public async Task The_tool_token_appears_in_no_event_and_no_result(string mode)
    {
        var events = await RunAsync(Request(mode, tools: true));

        Assert.All(events, e => Assert.DoesNotContain(Token, JsonSerializer.Serialize(e, e.GetType())));
        Assert.Contains("[removed]", string.Concat(events.Select(e => JsonSerializer.Serialize(e, e.GetType()))));
    }
}
