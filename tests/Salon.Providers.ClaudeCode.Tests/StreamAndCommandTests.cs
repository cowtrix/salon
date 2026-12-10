using Salon.Providers;
using Salon.Providers.ClaudeCode;

namespace Salon.Providers.ClaudeCode.Tests;

internal static class Requests
{
    public static StepRequest Author(string workingDirectory = @"C:\work\repo", string scratch = @"C:\work\scratch") => new()
    {
        TaskId = "r",
        StepId = "implement",
        Attempt = 1,
        Role = "",
        Prompt = "",
        Model = "model-a",
        Kind = AgentStepKind.Author,
        WorkingDirectory = workingDirectory,
        ScratchDirectory = scratch,
    };

    public static StepRequest Verify(string workingDirectory = @"C:\work\repo", string scratch = @"C:\work\scratch") =>
        Author(workingDirectory, scratch) with { StepId = "review", Kind = AgentStepKind.Verify };
}

public class StreamTests
{
    private static IReadOnlyList<AgentEvent> Replay(string fixture, StepRequest request, int exitCode = 0)
    {
        var stream = new ClaudeStream(request);
        var events = new List<AgentEvent>();
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", fixture)))
        {
            events.AddRange(stream.Read(line));
        }

        events.AddRange(stream.Finish(new ProcessEnd(exitCode)));
        return events;
    }

    [Fact]
    public void A_recorded_edit_session_becomes_a_tool_call_a_changed_file_text_usage_and_success()
    {
        var events = Replay("edit.jsonl", Requests.Author());

        Assert.Equal(
            [
                new AgentToolCall("Write", """{"file_path":"C:\\work\\repo\\b.txt","content":"ok\n"}"""),
                new AgentFileChanged("b.txt"),
                new AgentText("done"),
                new AgentUsage(4 + 36375 + 36110, 144, CachedInputTokens: 36110, SessionTokens: 36377),
                new AgentFinished("done", Succeeded: true),
            ],
            events);
    }

    [Fact]
    public void A_recorded_verdict_session_ends_with_the_verdict_and_its_findings()
    {
        var events = Replay("verdict.jsonl", Requests.Verify());

        Assert.Equal(["Read", "Write", "StructuredOutput"], events.OfType<AgentToolCall>().Select(c => c.Name));
        Assert.Equal(new AgentUsage(4 + 8154 + 7770, 480, CachedInputTokens: 7770, SessionTokens: 8156), events[^2]);
        var finished = Assert.IsType<AgentFinished>(events[^1]);
        Assert.True(finished.Succeeded);
        Assert.Equal(2, finished.Result.Split('\n').Length);
        Assert.StartsWith("- Read a.txt: it contains \"hello\" (line 1), so the pass condition is met.\n- Attempted to create c.txt", finished.Result);
    }

    [Fact]
    public void The_same_session_read_as_an_author_step_reports_its_result_text_not_a_verdict()
    {
        var finished = Assert.IsType<AgentFinished>(Replay("verdict.jsonl", Requests.Author())[^1]);

        Assert.True(finished.Succeeded);
        Assert.StartsWith("{\"verdict\":\"pass\"", finished.Result);
    }

    [Theory]
    [InlineData("not json at all")]
    [InlineData("")]
    [InlineData("[1, 2]")]
    [InlineData("\"text\"")]
    [InlineData("""{"type":"something_new","payload":{}}""")]
    [InlineData("""{"type":"system","subtype":"thinking_tokens","estimated_tokens":5}""")]
    [InlineData("""{"type":"assistant"}""")]
    [InlineData("""{"type":"assistant","message":{"content":"plain"}}""")]
    [InlineData("""{"type":"assistant","message":{"content":[7,{"type":"thinking","thinking":""},{"type":"text","text":""}]}}""")]
    [InlineData("""{"type":"user","message":{"content":[{"type":"tool_result","content":"x"}]}}""")]
    public void A_line_that_is_malformed_or_unknown_gives_no_events(string line)
    {
        Assert.Empty(new ClaudeStream(Requests.Author()).Read(line));
    }

    [Theory]
    [InlineData("C:\\\\work\\\\repository\\\\x.txt")]
    [InlineData("C:\\\\work\\\\scratch\\\\note.txt")]
    public void A_file_written_outside_the_working_directory_is_not_reported_as_a_change(string path)
    {
        var events = new ClaudeStream(Requests.Author()).Read(
            $$$"""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"Write","input":{"file_path":"{{{path}}}"}}]}}""");

        Assert.IsType<AgentToolCall>(Assert.Single(events));
    }

    [Theory]
    [InlineData("src/a.txt", "src/a.txt")]
    [InlineData("src\\\\a.txt", "src/a.txt")]
    [InlineData("./src/a.txt", "src/a.txt")]
    [InlineData("src/../b.txt", "b.txt")]
    public void A_path_given_relative_to_the_working_directory_is_reported_relative(string path, string expected)
    {
        var events = new ClaudeStream(Requests.Author()).Read(
            $$$"""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"Edit","input":{"file_path":"{{{path}}}"}}]}}""");

        Assert.Equal(expected, events.OfType<AgentFileChanged>().Single().Path);
    }

    [Theory]
    [InlineData("../x.txt")]
    [InlineData("src/../../x.txt")]
    [InlineData("/etc/x.txt")]
    [InlineData("D:\\\\elsewhere\\\\x.txt")]
    public void A_relative_path_that_leads_out_of_the_working_directory_is_not_counted(string path)
    {
        var events = new ClaudeStream(Requests.Author()).Read(
            $$$"""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"Write","input":{"file_path":"{{{path}}}"}}]}}""");

        Assert.IsType<AgentToolCall>(Assert.Single(events));
    }

    [Fact]
    public void A_recorded_session_that_compressed_five_times_reports_each_one()
    {
        var events = Replay("compaction.jsonl", Requests.Author());

        Assert.Equal(
            [72880L, 68983, 74154, 69489, 74465],
            events.OfType<AgentSessionCompressed>().Select(c => c.TokensBefore));
        Assert.All(events.OfType<AgentSessionCompressed>(), c => Assert.Equal(CompressionTrigger.Auto, c.Trigger));
        Assert.Equal(new AgentUsage(38 + 337873 + 456168, 5173, CachedInputTokens: 456168, SessionTokens: 56897), events[^2]);
        Assert.True(Assert.IsType<AgentFinished>(events[^1]).Succeeded);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("\"12\"")]
    [InlineData("1.5")]
    [InlineData("{}")]
    public void A_token_count_that_is_not_a_whole_number_counts_as_zero(string value)
    {
        var stream = new ClaudeStream(Requests.Author());
        var compressed = stream.Read($$$"""{"type":"system","subtype":"compact_boundary","compact_metadata":{"trigger":"auto","pre_tokens":{{{value}}}}}""");
        stream.Read($$$"""{"type":"result","is_error":false,"result":"done","usage":{"input_tokens":{{{value}}},"output_tokens":7}}""");

        var events = stream.Finish(new ProcessEnd(0));

        Assert.Equal([new AgentSessionCompressed(CompressionTrigger.Auto, 0)], compressed);
        Assert.Equal([new AgentUsage(0, 7), new AgentFinished("done", Succeeded: true)], events);
    }

    [Theory]
    [InlineData("""{"type":"system","subtype":"compact_boundary","compact_metadata":{"trigger":"auto","pre_tokens":150000}}""", CompressionTrigger.Auto, 150000)]
    [InlineData("""{"type":"system","subtype":"compact_boundary","compact_metadata":{"trigger":"manual","pre_tokens":9}}""", CompressionTrigger.Requested, 9)]
    [InlineData("""{"type":"system","subtype":"compact_boundary"}""", CompressionTrigger.Auto, 0)]
    public void A_compaction_marker_becomes_a_compression_event(string line, CompressionTrigger trigger, long tokens)
    {
        Assert.Equal([new AgentSessionCompressed(trigger, tokens)], new ClaudeStream(Requests.Author()).Read(line));
    }

    private static AgentFinished End(StepRequest request, ProcessEnd end, params string[] lines)
    {
        var stream = new ClaudeStream(request);
        foreach (var line in lines)
        {
            stream.Read(line);
        }

        return Assert.IsType<AgentFinished>(stream.Finish(end)[^1]);
    }

    private const string Success = """{"type":"result","subtype":"success","is_error":false,"result":"done","structured_output":{"verdict":"pass","findings":[]}}""";

    [Theory]
    [InlineData("""{"type":"result","is_error":false}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":{"verdict":"maybe","findings":[]}}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":{"verdict":"fail"}}""")]
    public void A_missing_or_malformed_verdict_is_no_answer(string line)
    {
        var finished = End(Requests.Verify(), new ProcessEnd(0), line);

        Assert.Equal((false, true), (finished.Succeeded, finished.NoAnswer));
    }

    [Theory]
    [InlineData("pass", true)]
    [InlineData("fail", false)]
    public void A_verdict_that_was_given_is_an_answer(string verdict, bool succeeded)
    {
        var finished = End(Requests.Verify(), new ProcessEnd(0),
            $$$"""{"type":"result","is_error":false,"structured_output":{"verdict":"{{{verdict}}}","findings":[]}}""");

        Assert.Equal((succeeded, false), (finished.Succeeded, finished.NoAnswer));
    }

    [Fact]
    public void An_ordinary_successful_result_is_an_answer() =>
        Assert.False(End(Requests.Author(), new ProcessEnd(0), Success).NoAnswer);

    [Theory]
    [InlineData(0, true, Success)]
    [InlineData(3, false, Success)]
    [InlineData(0, false, """{"type":"result","subtype":"error_during_execution","is_error":true,"result":"no"}""")]
    [InlineData(0, false, """{"type":"assistant"}""")]
    public void A_session_stopped_broken_or_without_a_result_is_no_answer(int exitCode, bool timedOut, string line)
    {
        var finished = End(Requests.Author(), new ProcessEnd(exitCode, TimedOutAfter: timedOut ? TimeSpan.FromMinutes(1) : null), line);

        Assert.Equal((false, true), (finished.Succeeded, finished.NoAnswer));
    }

    [Fact]
    public void No_result_line_is_a_failure_that_carries_the_end_of_standard_error()
    {
        var finished = End(Requests.Author(), new ProcessEnd(0, "warning\nthe last words\n"));

        Assert.False(finished.Succeeded);
        Assert.Contains("exit code 0", finished.Result);
        Assert.EndsWith("\nwarning\nthe last words", finished.Result);
        Assert.Empty(new ClaudeStream(Requests.Author()).Finish(new ProcessEnd(0)).OfType<AgentUsage>());
    }

    [Fact]
    public void A_recorded_session_cut_off_before_its_result_gives_what_its_model_calls_used_each_counted_once()
    {
        var stream = new ClaudeStream(Requests.Verify());
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "verdict.jsonl")).Where(l => !l.Contains("\"type\":\"result\"", StringComparison.Ordinal)))
        {
            stream.Read(line);
        }

        var events = stream.Finish(new ProcessEnd(1, TimedOutAfter: TimeSpan.FromMinutes(1)));

        // Two calls, each on two lines. The result would have said 480 out: a line's output count is not the final one.
        Assert.Equal(new AgentUsage(4 + 8154 + 7770, 16 + 5, CachedInputTokens: 7770, SessionTokens: 8156, AtLeast: true), events[0]);
        Assert.Single(events.OfType<AgentUsage>());
    }

    [Fact]
    public void A_subagents_call_counts_among_the_tokens_of_a_session_with_no_result()
    {
        var stream = new ClaudeStream(Requests.Author());
        stream.Read("""{"type":"assistant","message":{"id":"msg_1","content":[],"usage":{"input_tokens":1,"output_tokens":2}}}""");
        stream.Read("""{"type":"assistant","parent_tool_use_id":"toolu_1","message":{"id":"msg_2","content":[],"usage":{"input_tokens":10,"output_tokens":20}}}""");

        Assert.Equal(new AgentUsage(11, 22, SessionTokens: 1, AtLeast: true), stream.Finish(new ProcessEnd(1)).OfType<AgentUsage>().Single());
    }

    [Fact]
    public void A_non_zero_exit_is_a_failure_even_after_a_successful_result()
    {
        var finished = End(Requests.Author(), new ProcessEnd(1), Success);

        Assert.False(finished.Succeeded);
        Assert.Contains("code 1.", finished.Result);
        Assert.EndsWith("done", finished.Result);
    }

    [Fact]
    public void A_timeout_is_a_failure_whatever_the_stream_said()
    {
        var finished = End(Requests.Author(), new ProcessEnd(-1, "", TimeSpan.FromMinutes(30)), Success);

        Assert.False(finished.Succeeded);
        Assert.True(finished.TimedOut);
        Assert.Contains("30 minutes", finished.Result);
        Assert.False(End(Requests.Author(), new ProcessEnd(1, "", null), Success).TimedOut);
    }

    [Theory]
    [InlineData("""{"type":"result","subtype":"error_max_turns","is_error":true,"result":"ran out of turns"}""")]
    [InlineData("""{"type":"result","subtype":"success","result":"is_error is missing"}""")]
    public void A_result_that_is_not_plainly_free_of_error_is_a_failure(string line)
    {
        Assert.False(End(Requests.Author(), new ProcessEnd(0), line).Succeeded);
    }

    [Theory]
    [InlineData("""{"type":"result","is_error":false,"result":"x"}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":"pass"}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":{"verdict":"maybe","findings":[]}}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":{"verdict":"pass"}}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":{"verdict":"pass","findings":"none"}}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":{"verdict":"pass","findings":[1]}}""")]
    public void A_missing_or_malformed_verdict_is_a_fail(string line)
    {
        var finished = End(Requests.Verify(), new ProcessEnd(0), line);

        Assert.False(finished.Succeeded);
        // The word that tells this failure from the others of a session.
        Assert.Contains("verdict", finished.Result);
    }

    [Fact]
    public void A_fail_verdict_fails_the_step_and_its_findings_are_the_result()
    {
        var finished = End(Requests.Verify(), new ProcessEnd(0),
            """{"type":"result","is_error":false,"structured_output":{"verdict":"fail","findings":["a is wrong","b is missing"]}}""");

        Assert.False(finished.Succeeded);
        Assert.Equal("- a is wrong\n- b is missing", finished.Result);
    }
}

public class CommandTests
{
    private static readonly string[] Common =
    [
        "-p", "--output-format", "stream-json", "--verbose",
        "--model", "model-a",
        "--restricted",
        "--permission-mode", "acceptEdits", "--permission-prompts", "none",
    ];

    private static readonly string[] Tail =
    [
        "--add-dir", @"C:\work\scratch",
        "--strict-mcp-config", "--disable-slash-commands",
        "--no-session-persistence",
    ];

    [Fact]
    public void An_author_step_gets_the_file_tools()
    {
        Assert.Equal([.. Common, "--tools", "Read,Glob,Grep,Edit,Write", .. Tail], ClaudeCommand.Arguments(Requests.Author()));
    }

    [Fact]
    public void A_verify_step_cannot_edit_and_must_answer_in_the_verdict_schema()
    {
        Assert.Equal(
            [.. Common, "--tools", "Read,Glob,Grep,Write", .. Tail, "--json-schema", ClaudeCommand.VerdictSchema],
            ClaudeCommand.Arguments(Requests.Verify()));
        using var schema = System.Text.Json.JsonDocument.Parse(ClaudeCommand.VerdictSchema);
        Assert.Equal(["verdict", "findings"], schema.RootElement.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
    }

    [Theory]
    [InlineData(250_000, "250000")]
    [InlineData(100_000, "100000")]
    [InlineData(40_000, "100000")]
    public void A_compression_size_is_passed_on_and_raised_to_the_floor(long compressAt, string expected)
    {
        Assert.Equal(
            [.. Common, "--tools", "Read,Glob,Grep,Edit,Write", .. Tail, "--autocompact", expected],
            ClaudeCommand.Arguments(Requests.Author() with { CompressAt = compressAt }));
    }

    [Fact]
    public void Every_command_is_restricted_and_none_offers_a_shell()
    {
        StepRequest[] requests = [Requests.Author(), Requests.Verify(), Requests.Verify() with { CompressAt = 1 }];

        Assert.All(requests, request =>
        {
            var arguments = ClaudeCommand.Arguments(request);
            Assert.Contains("--restricted", arguments);
            Assert.DoesNotContain(arguments, a => a.Contains("Bash", StringComparison.OrdinalIgnoreCase) || a.Contains("PowerShell", StringComparison.OrdinalIgnoreCase));
        });
    }

    [Fact]
    public void A_key_for_the_api_is_kept_from_claude_code_unless_salon_is_told_to_use_it()
    {
        var environment = new Dictionary<string, string?> { ["ANTHROPIC_API_KEY"] = "k", ["ANTHROPIC_AUTH_TOKEN"] = "t", ["PATH"] = "p" };

        Assert.Equal(["ANTHROPIC_API_KEY", "ANTHROPIC_AUTH_TOKEN"], ClaudeCommand.Dropped(environment));
        Assert.Empty(ClaudeCommand.Dropped(new Dictionary<string, string?> { ["PATH"] = "p" }));

        environment[ClaudeCommand.UseApiKey] = "1";
        Assert.Empty(ClaudeCommand.Dropped(environment));
        environment[ClaudeCommand.UseApiKey] = "0";
        Assert.Equal(2, ClaudeCommand.Dropped(environment).Count);
    }
}
