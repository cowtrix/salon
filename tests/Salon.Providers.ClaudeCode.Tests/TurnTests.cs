using Salon.Providers;
using Salon.Providers.ClaudeCode;

namespace Salon.Providers.ClaudeCode.Tests;

internal static class Turns
{
    public const string Id = "6f1c2f3e-4b5a-4c6d-8e7f-0123456789ab";

    public const string LostLine =
        """{"type":"result","subtype":"error_during_execution","is_error":true,"num_turns":0,"session_id":"00000000-0000-4000-8000-000000000000","usage":{"input_tokens":0,"output_tokens":0},"errors":["No conversation found with session ID: 00000000-0000-4000-8000-000000000000"]}""";

    public static TurnRequest Turn(bool first = true, string message = "hello", string workingDirectory = @"C:\work\repo", string homeDirectory = @"C:\work\home") => new()
    {
        SessionId = Id,
        First = first,
        Message = message,
        Model = "model-a",
        WorkingDirectory = workingDirectory,
        HomeDirectory = homeDirectory,
    };

    public sealed class Tools : IStepTools
    {
        public IReadOnlyList<string> Names { get; init; } = ["build", "test"];

        public Task<ToolCallResult> CallAsync(string tool, IReadOnlyList<string> select, CancellationToken cancellationToken) =>
            Task.FromResult(new ToolCallResult("", 0));
    }
}

public class TurnCommandTests
{
    private static readonly string[] Start =
    [
        "-p", "--output-format", "stream-json", "--verbose",
        "--model", "model-a",
        "--restricted",
        "--permission-mode", "acceptEdits", "--permission-prompts", "none",
        "--tools", "Read,Glob,Grep",
        "--add-dir", @"C:\work\repo",
        "--strict-mcp-config", "--disable-slash-commands",
    ];

    [Fact]
    public void The_first_turn_begins_the_session_under_salons_id()
    {
        Assert.Equal([.. Start, "--session-id", Turns.Id], ClaudeCommand.TurnArguments(Turns.Turn(first: true)));
    }

    [Fact]
    public void Each_later_turn_resumes_it()
    {
        Assert.Equal([.. Start, "--resume", Turns.Id], ClaudeCommand.TurnArguments(Turns.Turn(first: false)));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_turn_never_asks_for_the_session_not_to_be_kept_and_names_it_in_only_one_way(bool first)
    {
        var arguments = ClaudeCommand.TurnArguments(Turns.Turn(first));

        Assert.DoesNotContain("--no-session-persistence", arguments);
        Assert.Single(arguments, a => a is "--session-id" or "--resume");
        Assert.Equal(Turns.Id, arguments[arguments.ToList().FindIndex(a => a is "--session-id" or "--resume") + 1]);
        Assert.Equal(first, arguments.Contains("--session-id"));
        Assert.Equal(!first, arguments.Contains("--resume"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Every_flag_that_makes_a_start_clean_is_still_there_and_nothing_can_write_or_run_a_shell(bool first)
    {
        var arguments = ClaudeCommand.TurnArguments(Turns.Turn(first), "mcp.json");

        Assert.Contains("--restricted", arguments);
        Assert.Contains("--strict-mcp-config", arguments);
        Assert.Contains("--disable-slash-commands", arguments);
        Assert.Equal("none", arguments[arguments.ToList().IndexOf("--permission-prompts") + 1]);
        Assert.Equal("Read,Glob,Grep", arguments[arguments.ToList().IndexOf("--tools") + 1]);
        Assert.Equal("Read,Glob,Grep", ClaudeCommand.ConversationTools);
        string[] forbidden = ["Bash", "PowerShell", "Edit", "MultiEdit", "Write", "NotebookEdit"];
        Assert.DoesNotContain(arguments.SelectMany(a => a.Split(',')), forbidden.Contains);
        Assert.Equal(@"C:\work\repo", arguments[arguments.ToList().IndexOf("--add-dir") + 1]);
    }

    [Fact]
    public void The_tool_server_and_the_tools_allowed_are_given_exactly_as_for_a_step()
    {
        var turn = Turns.Turn() with { Tools = new Turns.Tools { Names = ["build", "name_task"] } };
        var step = Requests.Author() with { Tools = turn.Tools };

        var turnArguments = ClaudeCommand.TurnArguments(turn, "cfg.json").ToList();
        var stepArguments = ClaudeCommand.Arguments(step, "cfg.json").ToList();

        Assert.Equal("cfg.json", turnArguments[turnArguments.IndexOf("--mcp-config") + 1]);
        Assert.Equal("mcp__salon__build,mcp__salon__name_task", turnArguments[turnArguments.IndexOf("--allowedTools") + 1]);
        Assert.Equal(stepArguments[stepArguments.IndexOf("--allowedTools") + 1], turnArguments[turnArguments.IndexOf("--allowedTools") + 1]);
    }

    [Fact]
    public void Without_a_config_file_or_without_tools_no_tool_server_is_named()
    {
        Assert.DoesNotContain("--mcp-config", ClaudeCommand.TurnArguments(Turns.Turn() with { Tools = new Turns.Tools() }, null));
        Assert.DoesNotContain("--mcp-config", ClaudeCommand.TurnArguments(Turns.Turn(), "cfg.json"));
        Assert.DoesNotContain("--allowedTools", ClaudeCommand.TurnArguments(Turns.Turn(), "cfg.json"));
    }

    [Theory]
    [InlineData(250_000, "250000")]
    [InlineData(40_000, "100000")]
    public void A_compression_size_is_passed_on_and_raised_to_the_floor(long compressAt, string expected)
    {
        var arguments = ClaudeCommand.TurnArguments(Turns.Turn() with { CompressAt = compressAt }).ToList();

        Assert.Equal(expected, arguments[arguments.IndexOf("--autocompact") + 1]);
        Assert.DoesNotContain("--autocompact", ClaudeCommand.TurnArguments(Turns.Turn()));
    }

    [Fact]
    public void The_command_line_of_a_step_is_unchanged_and_still_keeps_no_session()
    {
        var arguments = ClaudeCommand.Arguments(Requests.Author());

        Assert.Contains("--no-session-persistence", arguments);
        Assert.DoesNotContain("--session-id", arguments);
        Assert.DoesNotContain("--resume", arguments);
        Assert.Equal("Read,Glob,Grep,Edit,Write", arguments[arguments.ToList().IndexOf("--tools") + 1]);
    }
}

public class TurnStreamTests
{
    private static IReadOnlyList<AgentEvent> Replay(int exitCode, params string[] lines)
    {
        var stream = new ClaudeStream(@"C:\work\repo");
        var events = new List<AgentEvent>();
        foreach (var line in lines)
        {
            events.AddRange(stream.Read(line));
        }

        events.AddRange(stream.Finish(new ProcessEnd(exitCode)));
        return events;
    }

    [Fact]
    public void A_missing_session_is_reported_as_lost_before_the_failed_finish()
    {
        var events = Replay(1, Turns.LostLine);

        Assert.Equal(
            [new AgentUsage(0, 0, 0), new AgentSessionLost(), new AgentFinished("claude exited with code 1.", Succeeded: false, NoAnswer: true)],
            events);
    }

    [Fact]
    public void A_missing_session_is_lost_whatever_the_exit_code_and_there_is_one_event_for_it()
    {
        Assert.Single(Replay(0, Turns.LostLine), e => e is AgentSessionLost);
        Assert.False(Assert.IsType<AgentFinished>(Replay(0, Turns.LostLine)[^1]).Succeeded);
        Assert.Single(Replay(1, Turns.LostLine, Turns.LostLine), e => e is AgentSessionLost);
    }

    [Fact]
    public void The_text_may_be_any_one_of_the_errors_and_may_be_followed_by_more()
    {
        var line = """{"type":"result","is_error":true,"errors":["something else","No conversation found with session ID: abc (try later)"]}""";

        Assert.Contains(new AgentSessionLost(), Replay(1, line));
    }

    [Theory]
    [InlineData("""{"type":"result","is_error":true,"errors":["the model refused"]}""")]
    [InlineData("""{"type":"result","is_error":true,"errors":[]}""")]
    [InlineData("""{"type":"result","is_error":true,"errors":"No conversation found with session ID: x"}""")]
    [InlineData("""{"type":"result","is_error":true,"errors":[7,null,{"a":"No conversation found with session ID"}]}""")]
    [InlineData("""{"type":"result","is_error":true,"result":"No conversation found with session ID: x"}""")]
    [InlineData("""{"type":"assistant","message":{"content":[{"type":"text","text":"No conversation found with session ID: x"}]}}""")]
    [InlineData("""{"type":"result","is_error":true,"errors":["no conversation found with session id: x"]}""")]
    public void Any_other_failure_is_not_a_lost_session(string line)
    {
        var events = Replay(1, line);

        Assert.DoesNotContain(events, e => e is AgentSessionLost);
        Assert.False(Assert.IsType<AgentFinished>(events[^1]).Succeeded);
    }

    [Fact]
    public void The_sessions_size_is_what_its_own_last_model_call_read_and_a_subagents_call_is_not_counted()
    {
        var events = Replay(0,
            """{"type":"assistant","parent_tool_use_id":null,"message":{"content":[{"type":"text","text":"one"}],"usage":{"input_tokens":1,"cache_creation_input_tokens":2,"cache_read_input_tokens":3,"output_tokens":9}}}""",
            """{"type":"assistant","message":{"content":[{"type":"text","text":"two"}],"usage":{"input_tokens":10,"cache_creation_input_tokens":20,"cache_read_input_tokens":30,"output_tokens":9}}}""",
            """{"type":"assistant","parent_tool_use_id":"toolu_1","message":{"content":[{"type":"text","text":"sub"}],"usage":{"input_tokens":1000,"output_tokens":9}}}""",
            """{"type":"result","subtype":"success","is_error":false,"result":"two","usage":{"input_tokens":3,"cache_read_input_tokens":4,"output_tokens":5}}""");

        Assert.Equal(new AgentUsage(7, 5, 4, SessionTokens: 60), events.OfType<AgentUsage>().Single());
    }

    [Fact]
    public void A_session_compressed_after_its_last_model_call_has_no_size_known()
    {
        var events = Replay(0,
            """{"type":"assistant","message":{"content":[{"type":"text","text":"one"}],"usage":{"input_tokens":10,"cache_read_input_tokens":30,"output_tokens":9}}}""",
            """{"type":"system","subtype":"compact_boundary","compact_metadata":{"trigger":"auto","pre_tokens":40}}""",
            """{"type":"result","subtype":"success","is_error":false,"result":"one","usage":{"input_tokens":3,"output_tokens":5}}""");

        Assert.Equal(0, events.OfType<AgentUsage>().Single().SessionTokens);
    }

    [Fact]
    public void A_turn_that_goes_well_ends_with_what_was_said_and_is_never_read_as_a_verdict()
    {
        var events = Replay(0,
            """{"type":"assistant","message":{"content":[{"type":"text","text":"hi there"}]}}""",
            """{"type":"result","subtype":"success","is_error":false,"result":"hi there","usage":{"input_tokens":3,"cache_read_input_tokens":4,"output_tokens":5}}""");

        Assert.Equal([new AgentText("hi there"), new AgentUsage(7, 5, 4), new AgentFinished("hi there", Succeeded: true)], events);
    }

    [Fact]
    public void A_step_stream_built_from_a_request_still_reads_a_verdict()
    {
        var stream = new ClaudeStream(Requests.Verify());
        stream.Read("""{"type":"result","is_error":false,"structured_output":{"verdict":"pass","findings":[]}}""");

        Assert.True(Assert.IsType<AgentFinished>(stream.Finish(new ProcessEnd(0))[^1]).Succeeded);
    }
}

[Trait("Tier", "process")]
public sealed class TurnProviderTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "salon-tests", Guid.NewGuid().ToString("N")[..12]);

    public TurnProviderTests()
    {
        Directory.CreateDirectory(Work);
        Directory.CreateDirectory(Home);
    }

    private string Work => Path.Combine(_root, "work");

    private string Home => Path.Combine(_root, "home");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private async Task<List<AgentEvent>> RunAsync(TurnRequest request, CancellationToken cancellationToken = default)
    {
        var events = new List<AgentEvent>();
        await foreach (var e in new ClaudeCodeProvider(ProviderTests.StubPath()).RunTurnAsync(request, cancellationToken))
        {
            events.Add(e);
        }

        return events;
    }

    private TurnRequest Turn(string mode, bool first = true, string text = "Say something.") =>
        Turns.Turn(first, $"{text}\n[stub:{mode}]\n", Work, Home);

    [Fact]
    public void The_adapter_holds_conversations_and_says_so()
    {
        var provider = new ClaudeCodeProvider();

        // Salon holds a conversation only with a provider that is one of these and says it can resume.
        Assert.IsAssignableFrom<IConversationProvider>(provider);
        Assert.True(provider.Capabilities.HasFlag(ProviderCapabilities.Resume));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_turns_message_reaches_standard_input_whole_and_the_events_come_back(bool first)
    {
        var request = Turn("turn", first, "Line one.\nLine two.");

        var events = await RunAsync(request);

        Assert.Equal(request.Message, File.ReadAllText(Path.Combine(Home, "stub.input")));
        Assert.Equal(
            [new AgentText($"heard {request.Message.Length} characters"), new AgentUsage(60, 5, CachedInputTokens: 30), new AgentFinished("heard", Succeeded: true)],
            events);
        Assert.Equal(ClaudeCommand.TurnArguments(request), File.ReadAllLines(Path.Combine(Home, "stub.args")));
    }

    [Fact]
    public async Task A_turn_runs_in_the_conversations_own_directory_not_in_the_repository_and_is_given_the_repository_to_read()
    {
        await RunAsync(Turn("turn"));

        Assert.True(File.Exists(Path.Combine(Home, "stub.input")));
        Assert.False(File.Exists(Path.Combine(Work, "stub.input")));
        var arguments = File.ReadAllLines(Path.Combine(Home, "stub.args")).ToList();
        Assert.Equal(Work, arguments[arguments.IndexOf("--add-dir") + 1]);
        Assert.Single(arguments, a => a == "--add-dir");
    }

    [Fact]
    public async Task A_step_still_runs_in_its_working_directory()
    {
        var scratch = Path.Combine(_root, "scratch");
        Directory.CreateDirectory(scratch);
        var step = Requests.Author(Work, scratch) with { Prompt = "Do the work.\n[stub:author]\n" };

        await foreach (var _ in new ClaudeCodeProvider(ProviderTests.StubPath()).RunStepAsync(step, CancellationToken.None))
        {
        }

        Assert.Equal("pass v1", File.ReadAllText(Path.Combine(Work, "src", "ok.txt")));
        Assert.False(File.Exists(Path.Combine(Home, "src", "ok.txt")));
    }

    [Fact]
    public async Task A_message_with_letters_outside_ascii_reaches_standard_input_as_it_was()
    {
        var request = Turn("turn", text: "caf\u00e9 \u65e5\u672c\u8a9e \U0001F527");

        await RunAsync(request);

        Assert.Equal(request.Message, File.ReadAllText(Path.Combine(Home, "stub.input")));
    }

    [Fact]
    public async Task A_session_the_harness_does_not_have_gives_the_lost_event_then_a_failed_finish()
    {
        var events = await RunAsync(Turn("lost", first: false));

        Assert.Equal(
            [new AgentUsage(0, 0, 0), new AgentSessionLost(), new AgentFinished("claude exited with code 1.", Succeeded: false, NoAnswer: true)],
            events);
    }

    [Fact]
    public async Task A_turn_with_tools_is_pointed_at_them_and_the_token_file_is_removed()
    {
        var endpoint = new ToolEndpoint(new Uri("http://127.0.0.1:5999/mcp"), "token-xyz");
        var request = Turn("turn") with { Tools = new Turns.Tools(), ToolEndpoint = endpoint, ToolTimeout = TimeSpan.FromMinutes(3) };

        await RunAsync(request);

        var arguments = File.ReadAllLines(Path.Combine(Home, "stub.args")).ToList();
        var config = arguments[arguments.IndexOf("--mcp-config") + 1];
        Assert.Equal("mcp__salon__build,mcp__salon__test", arguments[arguments.IndexOf("--allowedTools") + 1]);
        Assert.Contains("token-xyz", File.ReadAllText(Path.Combine(Home, "stub.mcp")));
        Assert.Equal("240000", File.ReadAllText(Path.Combine(Home, "stub.tooltimeout")));
        Assert.False(File.Exists(config));
        Assert.False(Directory.Exists(Path.GetDirectoryName(config)));
    }

    [Fact]
    public async Task A_turn_with_an_endpoint_but_no_tools_gets_no_tool_server()
    {
        await RunAsync(Turn("turn") with { ToolEndpoint = new ToolEndpoint(new Uri("http://127.0.0.1:5999/mcp"), "t") });

        Assert.DoesNotContain("--mcp-config", File.ReadAllLines(Path.Combine(Home, "stub.args")));
        Assert.Equal("", File.ReadAllText(Path.Combine(Home, "stub.tooltimeout")));
    }

    [Fact]
    public async Task A_turn_that_outlives_its_timeout_fails()
    {
        var events = await RunAsync(Turn("hang") with { Timeout = TimeSpan.FromSeconds(2) });

        var finished = Assert.IsType<AgentFinished>(events[^1]);
        Assert.False(finished.Succeeded);
        Assert.StartsWith("claude was stopped after", finished.Result);
        Assert.Contains(new AgentText("thinking for a long time"), events);
    }

    [Fact]
    public async Task Cancelling_a_turn_stops_it()
    {
        using var cancel = new CancellationTokenSource(TimeSpan.FromSeconds(2));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => RunAsync(Turn("hang"), cancel.Token));
    }

    [Fact]
    public async Task A_missing_executable_is_an_error_for_a_turn_too()
    {
        var provider = new ClaudeCodeProvider(Path.Combine(_root, "no-such-claude"));

        await Assert.ThrowsAnyAsync<Exception>(async () =>
        {
            await foreach (var _ in provider.RunTurnAsync(Turn("turn"), CancellationToken.None))
            {
            }
        });
    }

    [Fact]
    public async Task A_turn_that_dies_without_a_result_fails_and_is_not_a_lost_session()
    {
        var events = await RunAsync(Turn("exit3"));

        var result = Assert.IsType<AgentFinished>(events[^1]).Result;
        Assert.Contains("exit code 3", result);
        Assert.EndsWith("\nstub: giving up", result);
        Assert.DoesNotContain(events, e => e is AgentSessionLost);
    }
}
