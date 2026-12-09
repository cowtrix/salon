using Salon.Core;

namespace Salon.Core.Tests;

public class NoAnswerTests
{
    private static StepFinished Failed(bool noAnswer) =>
        new() { Seq = 3, StepId = "review", Attempt = 1, Succeeded = false, NoAnswer = noAnswer };

    [Fact]
    public void A_step_whose_agent_gave_no_answer_is_read_back_from_its_log_line()
    {
        var parsed = Assert.IsType<StepFinished>(SalonJson.ParseEvent(SalonJson.SerializeEvent(Failed(noAnswer: true))));

        Assert.True(parsed.NoAnswer);
        Assert.False(parsed.Succeeded);
    }

    [Fact]
    public void The_field_is_written_only_when_set()
    {
        Assert.Contains("\"noAnswer\":true", SalonJson.SerializeEvent(Failed(noAnswer: true)), StringComparison.Ordinal);
        Assert.DoesNotContain("noAnswer", SalonJson.SerializeEvent(Failed(noAnswer: false)), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void A_log_from_before_the_field_reads_it_as_unset()
    {
        var parsed = Assert.IsType<StepFinished>(SalonJson.ParseEvent(
            """{"type":"stepFinished","seq":3,"at":"2026-12-04T09:00:00+00:00","stepId":"review","attempt":1,"succeeded":false,"result":"no"}"""));

        Assert.False(parsed.NoAnswer);
        Assert.Equal("no", parsed.Result);
    }
}
