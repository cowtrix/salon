using System.Text.Json;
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
        var stream = new ClaudeStream(request, TimeProvider.System);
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
                new AgentUsage(4 + 36375 + 36110, 144, CachedInputTokens: 36110, SessionTokens: 36377, KeptFor: TimeSpan.FromMinutes(5), FirstCallFresh: 36112, FiveMinuteWriteTokens: 36375, HourWriteTokens: 0, Totals: new(4, 36375, 36110, 144)),
                new AgentFinished("done", Succeeded: true),
            ],
            events.Where(e => e is not (AgentModels or AgentProviderVersion)));
        Assert.Equal(["claude-haiku-5-5"], Assert.Single(events.OfType<AgentModels>()).Models);
    }

    [Fact]
    public void A_recorded_session_reports_the_version_of_the_program_that_ran_it()
    {
        Assert.Equal(new AgentProviderVersion("2.1.331"), Assert.Single(Replay("edit.jsonl", Requests.Author()).OfType<AgentProviderVersion>()));
    }

    [Fact]
    public void A_session_whose_start_gives_no_version_reports_none()
    {
        var stream = new ClaudeStream(Requests.Author(), TimeProvider.System);

        Assert.Empty(stream.Read("""{"type":"system","subtype":"init","model":"model-b"}"""));
        Assert.Empty(stream.Finish(new ProcessEnd(0)).OfType<AgentProviderVersion>());
    }

    [Theory]
    [InlineData(true, new[] { "model-b", "model-c" })]
    [InlineData(false, new[] { "model-b" })]
    public void The_models_a_session_reports_are_each_named_once_even_when_it_gives_no_result(bool ended, string[] expected)
    {
        var stream = new ClaudeStream(Requests.Author(), TimeProvider.System);
        stream.Read("""{"type":"system","subtype":"init","model":"model-b"}""");
        if (ended)
        {
            stream.Read("""{"type":"result","is_error":false,"result":"done","modelUsage":{"model-b":{},"model-c":{}}}""");
        }

        Assert.Equal(expected, stream.Finish(new ProcessEnd(0)).OfType<AgentModels>().Single().Models);
    }

    [Fact]
    public void A_recorded_verdict_session_ends_with_the_verdict()
    {
        var events = Replay("verdict.jsonl", Requests.Verify());

        Assert.Equal(["Read", "Write", "StructuredOutput"], events.OfType<AgentToolCall>().Select(c => c.Name));
        Assert.Equal(new AgentUsage(4 + 8154 + 7770, 480, CachedInputTokens: 7770, SessionTokens: 8156, KeptFor: TimeSpan.FromMinutes(5), FirstCallFresh: 7772, FiveMinuteWriteTokens: 8154, HourWriteTokens: 0, Totals: new(4, 8154, 7770, 480)), events[^2]);
        var finished = Assert.IsType<AgentFinished>(events[^1]);
        Assert.Equal((true, false), (finished.Succeeded, finished.NoAnswer));
        Assert.Equal("pass", finished.Result);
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
    [InlineData("[1, 2]")]
    [InlineData("""{"type":"something_new","payload":{}}""")]
    [InlineData("""{"type":"system","subtype":"thinking_tokens","estimated_tokens":5}""")]
    [InlineData("""{"type":"assistant"}""")]
    [InlineData("""{"type":"assistant","message":{"content":"plain"}}""")]
    [InlineData("""{"type":"assistant","message":{"content":[7,{"type":"thinking","thinking":""},{"type":"text","text":""}]}}""")]
    [InlineData("""{"type":"user","message":{"content":[{"type":"tool_result","content":"x"}]}}""")]
    public void A_line_that_is_malformed_or_unknown_gives_no_events(string line)
    {
        Assert.Empty(new ClaudeStream(Requests.Author(), TimeProvider.System).Read(line));
    }

    [Theory]
    [InlineData("C:\\\\work\\\\repository\\\\x.txt")]
    [InlineData("C:\\\\work\\\\scratch\\\\note.txt")]
    public void A_file_written_outside_the_working_directory_is_not_reported_as_a_change(string path)
    {
        var events = new ClaudeStream(Requests.Author(), TimeProvider.System).Read(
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
        var events = new ClaudeStream(Requests.Author(), TimeProvider.System).Read(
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
        var events = new ClaudeStream(Requests.Author(), TimeProvider.System).Read(
            $$$"""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"Write","input":{"file_path":"{{{path}}}"}}]}}""");

        Assert.IsType<AgentToolCall>(Assert.Single(events));
    }

    [Fact]
    public void Calls_to_salons_own_tools_are_not_reported_as_tool_calls()
    {
        var stream = new ClaudeStream(Requests.Author(), TimeProvider.System);

        var own = stream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"mcp__salon__test","input":{"select":["A"]}}]}}""");
        var naming = stream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"mcp__salon__name_task","input":{"name":"A","icon":"x"}}]}}""");
        var other = stream.Read("""{"type":"assistant","message":{"content":[{"type":"tool_use","name":"Grep","input":{"pattern":"x"}}]}}""");

        Assert.Empty(own);
        Assert.Empty(naming);
        Assert.Equal("Grep", Assert.IsType<AgentToolCall>(Assert.Single(other)).Name);
    }

    [Fact]
    public void A_recorded_session_that_compressed_five_times_reports_each_one()
    {
        var events = Replay("compaction.jsonl", Requests.Author());

        Assert.Equal(
            [72880L, 68983, 74154, 69489, 74465],
            events.OfType<AgentSessionCompressed>().Select(c => c.TokensBefore));
        Assert.All(events.OfType<AgentSessionCompressed>(), c => Assert.Equal(CompressionTrigger.Auto, c.Trigger));
        Assert.Equal(new AgentUsage(38 + 337873 + 456168, 5173, CachedInputTokens: 456168, SessionTokens: 56897, KeptFor: TimeSpan.FromMinutes(5), FirstCallFresh: 1057, FiveMinuteWriteTokens: 337873, HourWriteTokens: 0, Totals: new(103362, 339466, 674194, 15819)), events[^2]);
        Assert.True(Assert.IsType<AgentFinished>(events[^1]).Succeeded);
    }

    [Theory]
    [InlineData("\"12\"")]
    [InlineData("1.5")]
    public void A_token_count_that_is_not_a_whole_number_counts_as_zero(string value)
    {
        var stream = new ClaudeStream(Requests.Author(), TimeProvider.System);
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
        Assert.Equal([new AgentSessionCompressed(trigger, tokens)], new ClaudeStream(Requests.Author(), TimeProvider.System).Read(line));
    }

    [Fact]
    public void A_requested_compression_gives_the_size_after_it_and_the_sessions_totals_over_every_model()
    {
        var stream = new ClaudeStream(Requests.Author(), TimeProvider.System);
        var compressed = stream.Read("""{"type":"system","subtype":"compact_boundary","compact_metadata":{"trigger":"manual","pre_tokens":150000,"post_tokens":900}}""");
        stream.Read("""{"type":"result","is_error":false,"result":"","usage":{"input_tokens":0,"output_tokens":0},"modelUsage":{"model-a":{"inputTokens":1,"cacheCreationInputTokens":2,"cacheReadInputTokens":3,"outputTokens":4},"model-b":{"inputTokens":10,"cacheCreationInputTokens":20,"cacheReadInputTokens":30,"outputTokens":40}}}""");

        var usage = Assert.Single(stream.Finish(new ProcessEnd(0)).OfType<AgentUsage>());

        Assert.Equal([new AgentSessionCompressed(CompressionTrigger.Requested, 150_000, 900)], compressed);
        Assert.Equal(new AgentSessionTotals(11, 22, 33, 44), usage.Totals);
    }

    private static AgentFinished End(StepRequest request, ProcessEnd end, params string[] lines)
    {
        var stream = new ClaudeStream(request, TimeProvider.System);
        foreach (var line in lines)
        {
            stream.Read(line);
        }

        return Assert.IsType<AgentFinished>(stream.Finish(end)[^1]);
    }

    private const string Success = """{"type":"result","subtype":"success","is_error":false,"result":"done","structured_output":{"verdict":"pass","findings":[]}}""";

    [Fact]
    public void No_result_line_is_a_failure_that_carries_the_end_of_the_error_stream_and_names_it()
    {
        var finished = End(Requests.Author(), new ProcessEnd(0, new string('x', 5_000) + "\nthe last words\n"));

        Assert.False(finished.Succeeded);
        Assert.True(finished.NoAnswer);
        Assert.Contains("exit code 0", finished.Result);
        Assert.Contains("error stream", finished.Result);
        Assert.EndsWith("\nthe last words", finished.Result);
        Assert.True(finished.Result.Length < 3_000);
        Assert.Empty(new ClaudeStream(Requests.Author(), TimeProvider.System).Finish(new ProcessEnd(0)).OfType<AgentUsage>());
    }

    [Theory]
    [InlineData(-1, true, null)]
    [InlineData(-1, true, Success)]
    [InlineData(1, false, Success)]
    [InlineData(0, false, """{"type":"result","subtype":"error_max_turns","is_error":true,"result":"ran out of turns"}""")]
    public void A_stopped_step_or_one_with_a_result_takes_nothing_from_the_error_stream(int exitCode, bool stopped, string? line)
    {
        var finished = End(
            Requests.Author(),
            new ProcessEnd(exitCode, "a harmless warning\n", stopped ? TimeSpan.FromMinutes(30) : null),
            line is null ? [] : [line]);

        Assert.False(finished.Succeeded);
        Assert.DoesNotContain("harmless", finished.Result);
    }

    [Fact]
    public void A_recorded_session_cut_off_before_its_result_gives_what_its_model_calls_used_each_counted_once()
    {
        var stream = new ClaudeStream(Requests.Verify(), TimeProvider.System);
        foreach (var line in File.ReadLines(Path.Combine(AppContext.BaseDirectory, "Fixtures", "verdict.jsonl")).Where(l => !l.Contains("\"type\":\"result\"", StringComparison.Ordinal)))
        {
            stream.Read(line);
        }

        var events = stream.Finish(new ProcessEnd(1, TimedOutAfter: TimeSpan.FromMinutes(1)));

        // Two calls, each on two lines. The result would have said 480 out: a line's output count is not the final one.
        Assert.Equal(new AgentUsage(4 + 8154 + 7770, 16 + 5, CachedInputTokens: 7770, SessionTokens: 8156, AtLeast: true, KeptFor: TimeSpan.FromMinutes(5), FirstCallFresh: 7772, FiveMinuteWriteTokens: 8154, HourWriteTokens: 0), Assert.Single(events.OfType<AgentUsage>()));
    }

    [Fact]
    public void A_subagents_call_counts_among_the_tokens_of_a_session_with_no_result()
    {
        var stream = new ClaudeStream(Requests.Author(), TimeProvider.System);
        stream.Read("""{"type":"assistant","message":{"id":"msg_1","content":[],"usage":{"input_tokens":1,"output_tokens":2}}}""");
        stream.Read("""{"type":"assistant","parent_tool_use_id":"toolu_1","message":{"id":"msg_2","content":[],"usage":{"input_tokens":10,"output_tokens":20}}}""");

        Assert.Equal(new AgentUsage(11, 22, SessionTokens: 1, AtLeast: true, FirstCallFresh: 1), stream.Finish(new ProcessEnd(1)).OfType<AgentUsage>().Single());
    }

    private static AgentUsage Usage(params string[] lines)
    {
        var stream = new ClaudeStream(Requests.Author(), TimeProvider.System);
        foreach (var line in lines)
        {
            stream.Read(line);
        }

        return stream.Finish(new ProcessEnd(1)).OfType<AgentUsage>().Single();
    }

    private static string Call(string id, int fiveMinutes, int hour, int read = 0, string parent = "null") =>
        $$$$"""{"type":"assistant","parent_tool_use_id":{{{{parent}}}},"message":{"id":"{{{{id}}}}","content":[],"usage":{"input_tokens":2,"cache_read_input_tokens":{{{{read}}}},"cache_creation_input_tokens":{{{{fiveMinutes + hour}}}},"cache_creation":{"ephemeral_5m_input_tokens":{{{{fiveMinutes}}}},"ephemeral_1h_input_tokens":{{{{hour}}}}},"output_tokens":1}}}""";

    [Theory]
    [InlineData(100, 0, 5)]
    [InlineData(100, 900, 5)]
    [InlineData(0, 900, 60)]
    [InlineData(0, 0, null)]
    public void What_a_turn_wrote_is_kept_for_the_shortest_time_anything_was_written_for(int fiveMinutes, int hour, int? minutes) =>
        Assert.Equal(minutes is { } m ? TimeSpan.FromMinutes(m) : null, Usage(Call("msg_1", fiveMinutes, hour)).KeptFor);

    [Fact]
    public void A_later_call_that_writes_for_longer_does_not_lengthen_the_time() =>
        Assert.Equal(TimeSpan.FromMinutes(5), Usage(Call("msg_1", 100, 0), Call("msg_2", 0, 900)).KeptFor);

    [Fact]
    public void A_subagents_call_is_neither_the_first_call_nor_part_of_how_long_the_session_is_kept()
    {
        var usage = Usage(Call("msg_1", 500, 0, parent: "\"toolu_1\""), Call("msg_2", 0, 900, read: 50), Call("msg_2", 0, 900, read: 50), Call("msg_3", 0, 40));

        Assert.Equal((TimeSpan.FromHours(1), 902L), (usage.KeptFor, usage.FirstCallFresh));
    }

    // A subagent's call among them: its writes were paid for as the session's own.
    [Fact]
    public void Writes_kept_five_minutes_and_an_hour_are_counted_apart_over_every_call() =>
        Assert.Equal(
            ((long?)110, (long?)920),
            Writes(Usage(Call("msg_1", 100, 900), Call("msg_1", 100, 900), Call("msg_2", 10, 20, parent: "\"toolu_1\""))));

    [Fact]
    public void A_results_writes_are_counted_apart() =>
        Assert.Equal(
            ((long?)7, (long?)40),
            Writes(Usage("""{"type":"result","usage":{"input_tokens":1,"cache_creation_input_tokens":47,"cache_creation":{"ephemeral_5m_input_tokens":7,"ephemeral_1h_input_tokens":40},"output_tokens":1}}""")));

    [Theory]
    [InlineData(""" "cache_creation_input_tokens":47, """, null)]
    [InlineData(""" "cache_creation_input_tokens":0, """, 0L)]
    [InlineData("", null)]
    public void Writes_of_no_told_length_are_unknown_unless_there_were_none(string total, long? expected)
    {
        var result = Usage($$$$"""{"type":"result","usage":{"input_tokens":1,{{{{total}}}}"output_tokens":1}}""");
        var call = Usage($$$$"""{"type":"assistant","message":{"id":"msg_1","content":[],"usage":{"input_tokens":1,{{{{total}}}}"output_tokens":1}}}""");

        Assert.Equal((expected, expected), Writes(result));
        Assert.Equal((expected, expected), Writes(call));
    }

    [Fact]
    public void One_call_that_does_not_say_how_long_it_wrote_for_leaves_the_runs_writes_unknown() =>
        Assert.Equal(
            (null, null),
            Writes(Usage(Call("msg_1", 100, 0), """{"type":"assistant","message":{"id":"msg_2","content":[],"usage":{"input_tokens":1,"cache_creation_input_tokens":47,"output_tokens":1}}}""")));

    private static (long?, long?) Writes(AgentUsage usage) => (usage.FiveMinuteWriteTokens, usage.HourWriteTokens);

    [Fact]
    public void A_non_zero_exit_is_a_failure_even_after_a_successful_result()
    {
        var finished = End(Requests.Author(), new ProcessEnd(1), Success);

        Assert.False(finished.Succeeded);
        Assert.True(finished.NoAnswer);
        Assert.Contains("code 1.", finished.Result);
        Assert.EndsWith("done", finished.Result);
    }

    [Fact]
    public void A_timeout_is_a_failure_whatever_the_stream_said()
    {
        var finished = End(Requests.Author(), new ProcessEnd(-1, "", TimeSpan.FromMinutes(30)), Success);

        Assert.False(finished.Succeeded);
        Assert.True(finished.TimedOut);
        Assert.True(finished.NoAnswer);
        Assert.Contains("30 minutes", finished.Result);
        Assert.False(End(Requests.Author(), new ProcessEnd(1, "", null), Success).TimedOut);
    }

    [Theory]
    [InlineData("""{"type":"result","subtype":"error_max_turns","is_error":true,"result":"ran out of turns"}""")]
    [InlineData("""{"type":"result","subtype":"success","result":"is_error is missing"}""")]
    public void A_result_that_is_not_plainly_free_of_error_is_a_failure(string line)
    {
        var finished = End(Requests.Author(), new ProcessEnd(0), line);

        Assert.Equal((false, true), (finished.Succeeded, finished.NoAnswer));
    }

    [Theory]
    [InlineData("""{"type":"result","is_error":false,"result":"x"}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":"pass"}""")]
    [InlineData("""{"type":"result","is_error":false,"structured_output":{"verdict":"maybe"}}""")]
    public void A_missing_or_malformed_verdict_is_a_fail(string line)
    {
        var finished = End(Requests.Verify(), new ProcessEnd(0), line);

        Assert.Equal((false, true), (finished.Succeeded, finished.NoAnswer));
        // The word that tells this failure from the others of a session.
        Assert.Contains("verdict", finished.Result);
    }

    [Fact]
    public void A_fail_verdict_fails_the_step_and_what_the_reviewer_wrote_is_left_for_the_author()
    {
        var finished = End(Requests.Verify(), new ProcessEnd(0),
            """{"type":"assistant","message":{"content":[{"type":"text","text":"a is wrong"}]}}""",
            """{"type":"assistant","parent_tool_use_id":"toolu_1","message":{"content":[{"type":"text","text":"a subagent's words"}]}}""",
            """{"type":"assistant","message":{"content":[{"type":"text","text":"b is missing"}]}}""",
            """{"type":"result","is_error":false,"structured_output":{"verdict":"fail"}}""");

        Assert.Equal((false, false), (finished.Succeeded, finished.NoAnswer));
        Assert.Equal("a is wrong\n\nb is missing", finished.Result);
    }

    private const string Fail = """{"type":"result","is_error":false,"structured_output":{"verdict":"fail"}}""";

    private static string Said(string text, string? parent = null) =>
        JsonSerializer.Serialize(new { type = "assistant", parent_tool_use_id = parent, message = new { content = new[] { new { type = "text", text } } } });

    // Every number is told apart, so a cut in the wrong place shows.
    private static string Numbers(int from, int count) => string.Concat(Enumerable.Range(from, count).Select(i => $"{i};"));

    /// <summary>What a failed review is to leave: its own blocks that are not empty, joined, trimmed, then the last 8,000 characters.</summary>
    private static string LeftOf(params string[] blocks)
    {
        var joined = string.Join("\n\n", blocks.Where(b => b.Length > 0)).Trim();
        return joined.Length > 8_000 ? joined[^8_000..] : joined;
    }

    private static void AssertLeavesTheEndOf(params string[] blocks)
    {
        var stream = new ClaudeStream(Requests.Verify(), TimeProvider.System);
        foreach (var block in blocks)
        {
            stream.Read(Said(block));
        }

        stream.Read(Fail);

        // The text and the whitespace after it, 8,000 characters of each at most.
        Assert.InRange(stream.HeldCharacters, 1, 16_000);
        Assert.Equal(LeftOf(blocks), Assert.IsType<AgentFinished>(stream.Finish(new ProcessEnd(0))[^1]).Result);
    }

    [Fact]
    public void A_failed_review_that_wrote_much_leaves_the_end_of_it_over_all_its_blocks()
    {
        AssertLeavesTheEndOf(Numbers(0, 800), Numbers(800, 800), "so", Numbers(1_600, 100));
        AssertLeavesTheEndOf("first", Numbers(0, 5_000));
        AssertLeavesTheEndOf(Numbers(0, 5_000), "last");
    }

    [Fact]
    public void Much_whitespace_at_the_end_does_not_push_out_the_words_before_it()
    {
        AssertLeavesTheEndOf(Numbers(0, 3_000), new string(' ', 20_000));
        AssertLeavesTheEndOf("a is wrong" + new string('\n', 9_000), new string('\t', 9_000), " ");
    }

    [Fact]
    public void Words_after_much_whitespace_are_left_with_the_end_of_the_whitespace_before_them()
    {
        AssertLeavesTheEndOf(Numbers(0, 3_000), new string(' ', 20_000), "after");
        AssertLeavesTheEndOf("before" + new string(' ', 5_000), new string('\n', 5_000), new string('\t', 100) + "after  ");
        AssertLeavesTheEndOf("before", new string(' ', 7_990), "after");
    }

    [Fact]
    public void Whitespace_at_block_boundaries_is_kept_between_words_and_dropped_around_them()
    {
        AssertLeavesTheEndOf(" \r\n\t ", "  first  ", "", " \u00a0\u2003\u2028 ", "\nsecond\n\n", "   ");
        AssertLeavesTheEndOf("\n", " ", "\u3000only", "\v\f");
    }

    [Fact]
    public void A_subagents_text_is_no_part_of_what_a_failed_review_leaves()
    {
        var finished = End(Requests.Verify(), new ProcessEnd(0),
            Said("a subagent's words first", "toolu_1"),
            Said("first "),
            Said(new string('s', 9_000), "toolu_1"),
            Said("  "),
            Said("   ", "toolu_1"),
            Said("second"),
            Said("a subagent's words last", "toolu_1"),
            Fail);

        Assert.Equal(LeftOf("first ", "  ", "second"), finished.Result);
    }

    [Fact]
    public void A_failed_review_that_wrote_only_whitespace_has_no_findings()
    {
        var finished = End(Requests.Verify(), new ProcessEnd(0), Said(" \n"), Said("a subagent's words", "toolu_1"), Said("\t"), Fail);

        Assert.Equal("fail, with no findings given", finished.Result);
    }

    [Fact]
    public void Only_a_session_that_ends_in_a_verdict_holds_what_its_agent_wrote()
    {
        var author = new ClaudeStream(Requests.Author(), TimeProvider.System);
        var reviewer = new ClaudeStream(Requests.Verify(), TimeProvider.System);
        foreach (var stream in new[] { author, reviewer })
        {
            stream.Read(Said("a is wrong"));
            stream.Read(Said("b is missing"));
        }

        Assert.Equal(0, author.HeldCharacters);
        Assert.NotEqual(0, reviewer.HeldCharacters);
    }
}

public class CommandTests
{
    // --restricted keeps Claude Code from reading any CLAUDE.md, the repository's or the user's,
    // so a repository's files reach an agent only by contextFiles.
    private static readonly string[] Common =
    [
        "-p", "--output-format", "stream-json", "--verbose",
        "--model", "model-a",
        "--restricted",
        "--permission-prompts", "none",
        "--tools", "",
    ];

    private static readonly string[] Tail =
    [
        "--add-dir", @"C:\work\scratch",
        "--strict-mcp-config", "--disable-slash-commands",
        "--no-session-persistence",
    ];

    [Fact]
    public void An_author_step_has_no_native_tools_that_could_write_outside_its_scope()
    {
        Assert.Equal([.. Common, .. Tail], ClaudeCommand.Arguments(Requests.Author()));
    }

    [Theory]
    [InlineData(true, "--session-id")]
    [InlineData(false, "--resume")]
    public void A_step_with_a_session_begins_or_resumes_it_and_keeps_it(bool first, string flag)
    {
        var request = Requests.Author() with { Session = new StepSession(Turns.Id, first) };

        // All of a step's command line but its last argument, which keeps no session.
        Assert.Equal([.. Common, .. Tail[..^1], flag, Turns.Id], ClaudeCommand.Arguments(request));
    }

    [Fact]
    public void Only_the_run_that_compresses_a_session_has_slash_commands()
    {
        var request = Requests.Author() with { Session = new StepSession(Turns.Id, First: false), CompressAt = 200_000 };

        Assert.Equal([.. Common, .. Tail[..^2], "--resume", Turns.Id], ClaudeCommand.Arguments(request, compression: true));
        Assert.Contains("--disable-slash-commands", ClaudeCommand.Arguments(request));
    }

    [Fact]
    public void A_verify_step_cannot_edit_and_must_answer_in_the_verdict_schema()
    {
        Assert.Equal(
            [.. Common, .. Tail, "--json-schema", ClaudeCommand.VerdictSchema],
            ClaudeCommand.Arguments(Requests.Verify()));
        using var schema = System.Text.Json.JsonDocument.Parse(ClaudeCommand.VerdictSchema);
        Assert.Equal(["verdict"], schema.RootElement.GetProperty("required").EnumerateArray().Select(e => e.GetString()));
    }

    [Theory]
    [InlineData(250_000, "250000")]
    [InlineData(40_000, "100000")]
    public void A_compression_size_is_passed_on_and_raised_to_the_floor(long compressAt, string expected)
    {
        Assert.Equal(
            [.. Common, .. Tail, "--autocompact", expected],
            ClaudeCommand.Arguments(Requests.Author() with { CompressAt = compressAt }));
    }

    [Theory]
    [InlineData("high")]
    [InlineData("xhigh")]
    public void An_effort_is_passed_by_its_name_straight_after_the_model(string effort)
    {
        var arguments = ClaudeCommand.Arguments(Requests.Author() with { Effort = effort });

        Assert.Equal(["--model", "model-a", "--effort", effort], arguments.Skip(arguments.ToList().IndexOf("--model")).Take(4));
        Assert.Equal([.. Common.Take(6), "--effort", effort, .. Common.Skip(6), .. Tail], arguments);
    }

    [Fact]
    public void No_effort_flag_is_passed_where_no_effort_is_set()
    {
        Assert.DoesNotContain("--effort", ClaudeCommand.Arguments(Requests.Author() with { Effort = null }));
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

    [Fact]
    public void The_search_key_is_kept_from_claude_code_also_where_salon_is_told_to_use_the_api_key()
    {
        var environment = new Dictionary<string, string?>
        {
            ["ANTHROPIC_API_KEY"] = "k",
            ["SALON_SEARCH_KEY"] = "s",
            [ClaudeCommand.UseApiKey] = "1",
        };

        Assert.Equal(["SALON_SEARCH_KEY"], ClaudeCommand.Dropped(environment));
    }
}
