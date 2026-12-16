using System.Text.Json;
using Salon.Providers.Codex;

namespace Salon.Providers.Codex.Tests;

public class StreamTests
{
    private static void Answer(CodexStream stream, string text, string phase = "final_answer") =>
        stream.Read(JsonSerializer.Serialize(new { type = "item.completed", item = new { type = "agent_message", text, phase } }));

    [Theory]
    [InlineData("{\"verdict\":\"pass\"}", true, false)]
    [InlineData("{\"verdict\":\"fail\"}", false, false)]
    [InlineData("{\"verdict\":\"pass\",\"extra\":true}", false, true)]
    [InlineData("pass", false, true)]
    [InlineData("", false, true)]
    public void A_verdict_of_fail_is_an_answer_and_an_unreadable_verdict_is_not(string text, bool success, bool missing)
    {
        var stream = new CodexStream(AgentStepKind.Verify);
        Answer(stream, text);
        stream.Read("""{"type":"turn.completed"}""");
        var finish = stream.Finish(0, "", false);
        Assert.Equal((success, missing), (finish.Succeeded, finish.NoAnswer));
    }

    [Fact]
    public void A_reviewer_can_explain_a_failure_before_its_verdict_when_it_cannot_send_a_report()
    {
        var stream = new CodexStream(AgentStepKind.Verify);
        Answer(stream, "The new guard rejects 37.", "commentary");
        Answer(stream, """{"verdict":"fail"}""");
        stream.Read("""{"type":"turn.completed"}""");
        Assert.Equal("The new guard rejects 37.", stream.Finish(0, "", false).Result);
    }

    [Fact]
    public void A_completed_turn_charges_each_token_once_including_cached_input_and_reasoning()
    {
        var stream = new CodexStream(AgentStepKind.Author);
        var usage = stream.Read("""{"type":"turn.completed","usage":{"input_tokens":120,"cached_input_tokens":80,"output_tokens":32,"reasoning_output_tokens":11}}""");
        Assert.Equal(new AgentUsage(120, 32, 80), usage);
    }

    [Theory]
    [InlineData("""{"type":"thread.started","thread_id":"t","model":"model-b"}""", "model-b")]
    [InlineData("""{"type":"thread.started","thread_id":"t"}""", null)]
    public void The_model_codex_reports_is_passed_on_and_none_is_guessed(string line, string? model)
    {
        var read = new CodexStream(AgentStepKind.Author).Read(line);

        Assert.Equal(model, (read as AgentModels)?.Models.Single());
    }

    [Theory]
    [InlineData("commentary", true, 0, false)]
    [InlineData("final_answer", false, 0, false)]
    [InlineData("final_answer", true, 1, false)]
    [InlineData("final_answer", true, 0, true)]
    public void An_incomplete_attempt_gives_no_answer(string phase, bool completed, int exit, bool timedOut)
    {
        var stream = new CodexStream(AgentStepKind.Author);
        Answer(stream, "Working", phase);
        if (completed)
        {
            stream.Read("""{"type":"turn.completed"}""");
        }

        var end = stream.Finish(exit, "", timedOut);
        Assert.True(end.NoAnswer);
        Assert.Equal(timedOut, end.TimedOut);
    }

    [Theory]
    [InlineData("usage_limit_reached", true)]
    [InlineData("server_error", false)]
    public void Only_an_exhausted_allowance_stops_other_tasks(string code, bool limit)
    {
        var stream = new CodexStream(AgentStepKind.Author);
        stream.Read(JsonSerializer.Serialize(new { type = "turn.failed", error = new { code, message = "Stopped" } }));
        var end = stream.Finish(1, "", false);
        Assert.Equal(limit, end.Limit is not null);
        Assert.True(end.NoAnswer);
    }
}
