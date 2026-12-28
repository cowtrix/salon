using Salon.Core;

namespace Salon.Core.Tests;

public class StepSessionsTests
{
    private static readonly DateTimeOffset Ended = new(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);

    private static StepStarted Started(bool wentOn = false, int attempt = 1, string id = "s1", bool elsewhere = false) =>
        new()
        {
            StepId = "implement",
            Attempt = attempt,
            BaseCommit = "c0",
            Model = "model-b",
            Session = new() { Id = id, Provider = "fake", WentOn = wentOn, Elsewhere = elsewhere },
        };

    private static StepFinished Finished(bool succeeded = true, bool asking = false, bool timedOut = false, bool noAnswer = false, bool blocked = false) =>
        new() { At = Ended, StepId = "implement", Attempt = 1, Succeeded = succeeded, Asking = asking, TimedOut = timedOut, NoAnswer = noAnswer, Blocked = blocked };

    private static LoopIteration Looped() => new() { From = "review", BackTo = "implement", Count = 1 };

    private static GateSentBack SentBack() => new() { StepId = "approve", BackTo = "implement", Note = "again", By = "person" };

    private static TaskState State(params TaskEvent[] events)
    {
        TaskEvent[] all = [new TaskStarted { TaskId = "r", WorkflowId = "w", BaseCommit = "c0", TaskBranch = "salon/r" }, .. events];
        return TaskState.Fold(all.Select((e, i) => e with { Seq = i + 1 }));
    }

    private static FreshBecause? Decide(TaskState state, string provider = "fake", string model = "model-b", TimeSpan after = default) =>
        StepSessions.Decide(state, "implement", provider, model, Ended + after);

    [Theory]
    [InlineData(true, false, false, false)]
    [InlineData(false, true, false, false)]
    // Stopped at its time with its work committed: the provider gave no answer, and the work is kept all the same.
    [InlineData(false, false, true, true)]
    public void The_session_is_gone_on_in_after_an_attempt_whose_work_was_kept(bool succeeded, bool asking, bool timedOut, bool noAnswer) =>
        Assert.Null(Decide(State(Started(), Finished(succeeded, asking, timedOut, noAnswer))));

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void A_discarded_attempt_is_followed_by_a_fresh_session(bool noAnswer, bool blocked) =>
        Assert.Equal(FreshBecause.Discarded, Decide(State(Started(), Finished(succeeded: false, noAnswer: noAnswer, blocked: blocked))));

    [Fact]
    public void An_attempt_that_was_interrupted_or_met_the_providers_limit_is_followed_by_a_fresh_session()
    {
        Assert.Equal(FreshBecause.Unfinished, Decide(State(Started())));
        Assert.Equal(FreshBecause.Unfinished, Decide(State(Started(), new ProviderLimitReached { StepId = "implement", Attempt = 1, Provider = "fake", Said = "limit" })));
    }

    [Fact]
    public void There_is_no_session_to_go_on_in_before_the_first_attempt_nor_after_one_that_kept_none()
    {
        Assert.Equal(FreshBecause.NoSession, Decide(State()));
        Assert.Equal(FreshBecause.NoSession, Decide(State(Started(), Finished(), Started() with { Session = null, Attempt = 2 }, Finished())));
    }

    [Fact]
    public void A_session_is_gone_on_in_after_one_send_back_and_not_after_the_next()
    {
        foreach (var sendBack in new TaskEvent[] { Looped(), SentBack() })
        {
            Assert.Null(Decide(State(Started(), Finished(), sendBack)));
            Assert.Equal(FreshBecause.SentBackAgain, Decide(State(Started(), Finished(), sendBack, Started(wentOn: true, attempt: 2), Finished(), sendBack)));
        }
    }

    [Fact]
    public void An_answered_question_and_a_time_out_are_no_send_back()
    {
        var asked = State(Started(), Finished(), Looped(), Started(wentOn: true, attempt: 2), Finished(succeeded: false, asking: true));
        var stopped = State(Started(), Finished(), Looped(), Started(wentOn: true, attempt: 2), Finished(succeeded: false, timedOut: true));

        Assert.Null(Decide(asked));
        Assert.Null(Decide(stopped));
    }

    [Fact]
    public void A_step_the_person_retries_begins_fresh() =>
        Assert.Equal(FreshBecause.Retried, Decide(State(Started(), Finished(), new Retried { StepId = "implement", From = "review", By = "person" })));

    [Theory]
    [InlineData(60, 59, null)]
    [InlineData(60, 61, FreshBecause.Expired)]
    // A provider that does not say how long it keeps a session is taken to still hold it.
    [InlineData(null, 100_000, null)]
    public void A_session_expires_once_the_time_it_is_kept_has_passed_since_the_attempt_ended(int? keptMinutes, int afterMinutes, FreshBecause? expected)
    {
        var used = new UsageReported { StepId = "implement", Attempt = 1, KeptFor = keptMinutes is { } m ? TimeSpan.FromMinutes(m) : null };

        Assert.Equal(expected, Decide(State(Started(), used, Finished()), after: TimeSpan.FromMinutes(afterMinutes)));
    }

    [Theory]
    [InlineData("claude-code", "model-b", FreshBecause.OtherProvider)]
    [InlineData("fake", "model-a", FreshBecause.OtherModel)]
    public void A_session_is_not_gone_on_in_by_another_provider_or_model(string provider, string model, FreshBecause expected) =>
        Assert.Equal(expected, Decide(State(Started(), Finished()), provider, model));

    [Fact]
    public void A_session_begun_outside_the_steps_folder_is_not_gone_on_in() =>
        Assert.Equal(FreshBecause.Elsewhere, Decide(State(Started(elsewhere: true), Finished())));

    [Fact]
    public void The_session_begun_for_a_lost_one_is_the_steps_and_did_not_go_on()
    {
        var state = State(
            Started(), Finished(), Looped(), Started(wentOn: true, attempt: 2),
            new StepSessionLost { StepId = "implement", Attempt = 2, Lost = "s1", SessionId = "s2" }, Finished(), Looped());

        Assert.Null(Decide(state));
        Assert.Equal("s2", state.AuthorSessions["implement"].Id);
        Assert.Equal(["s1", "s2"], state.BegunSessions.Select(s => s.Id));
    }

    [Fact]
    public void A_task_that_is_over_offers_no_session_and_still_names_what_it_began()
    {
        foreach (var end in new TaskEvent[] { new TaskFinished { Outcome = TaskOutcome.Approved }, new GivenUp { By = "person" } })
        {
            var state = State(Started(), Finished(), end, new MergeReopened());

            Assert.Equal(FreshBecause.NoSession, Decide(state));
            Assert.Equal(["s1"], state.BegunSessions.Select(s => s.Id));
        }
    }

    [Theory]
    [InlineData("kept", StepKind.Author, true, true)]
    [InlineData("compressed", StepKind.Author, true, true)]
    [InlineData(null, StepKind.Author, true, false)]
    [InlineData("fresh", StepKind.Author, true, false)]
    [InlineData("kept", StepKind.Verify, true, false)]
    [InlineData("kept", StepKind.Author, false, false)]
    public void Only_an_author_on_a_provider_that_resumes_keeps_a_session_where_the_repository_asks(string? setting, StepKind kind, bool resumes, bool keeps) =>
        Assert.Equal(keeps, StepSessions.Keeps(new Step { Id = "implement", Kind = kind, Role = "r", Model = "strong" }, new SalonConfig { AuthorSessions = setting }, resumes));

    [Fact]
    public void An_attempt_salon_sent_back_for_a_reply_not_yet_in_the_plan_is_not_stuck()
    {
        var own = new GateSentBack { StepId = "approve", BackTo = "implement", Note = "A reply is not in the plan.", By = "person", ForReplies = true };

        var state = State(Started(wentOn: true, attempt: 2), Finished() with { Attempt = 2 }, own);

        Assert.Null(Decide(state));
    }

    [Theory]
    [InlineData("compressed", true, StepSessions.CompressionLine, true)]
    [InlineData("kept", true, StepSessions.CompressionLine, false)]
    [InlineData("compressed", false, StepSessions.CompressionLine, false)]
    [InlineData("compressed", true, StepSessions.CompressionLine - 1, false)]
    [InlineData("compressed", true, null, false)]
    public void Only_a_large_session_whose_author_was_sent_back_is_compressed(string setting, bool sentBack, long? size, bool compresses) =>
        Assert.Equal(compresses, StepSessions.Compresses(
            new AuthorSession("s", "fake", "model-b") { SentBack = sentBack, Size = size },
            new SalonConfig { AuthorSessions = setting }));

    [Fact]
    public void The_size_and_totals_are_those_of_the_last_run_alone()
    {
        var measured = new UsageReported { StepId = "implement", Attempt = 1, SessionTokens = 200_000, Totals = new(1, 2, 3, 4) };
        var silent = new UsageReported { StepId = "implement", Attempt = 2, InputTokens = 1 };
        var compression = new UsageReported { StepId = "implement", Attempt = 2, Compression = true, Totals = new(5, 6, 7, 8) };

        var first = State(Started(), measured).AuthorSessions["implement"];
        var second = State(Started(), measured, Finished(), Started(wentOn: true, attempt: 2), compression, silent).AuthorSessions["implement"];

        Assert.Equal((200_000L, new SessionTotals(1, 2, 3, 4)), (first.Size, first.Totals));
        Assert.Equal((null, null), (second.Size, second.Totals));
    }

    // The first four bytes of the published SHA-256 of each, by three: another build must draw the same arm.
    [Theory]
    [InlineData("abc", TrialArm.Fresh)]
    [InlineData("", TrialArm.Compressed)]
    public void A_tasks_arm_is_the_same_in_every_process_and_build(string taskId, TrialArm arm) =>
        Assert.Equal(arm, StepSessions.Arm(taskId));

    [Fact]
    public void The_trial_gives_each_arm_about_a_third_of_the_tasks()
    {
        var drawn = Enumerable.Range(0, 3000).Select(n => StepSessions.Arm($"20261228-{n}-reviewed")).CountBy(a => a).ToDictionary();

        Assert.Equal(3, drawn.Count);
        Assert.All(drawn.Values, tasks => Assert.InRange(tasks, 900, 1100));
    }

    [Theory]
    [InlineData("Trial")]
    [InlineData("Kept")]
    public void A_setting_salon_does_not_act_on_is_refused(string setting)
    {
        var refused = Assert.ThrowsAny<Exception>(() => SalonJson.ParseConfig($$"""{ "authorSessions": "{{setting}}" }"""));

        Assert.Contains("authorSessions", refused.Message);
    }
}
