using Salon.Core;

namespace Salon.Core.Tests;

public class AttemptMeasureTests
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 18, 12, 0, 0, TimeSpan.Zero);

    private static readonly Workflow Reviewed = new()
    {
        Id = "reviewed",
        Steps =
        [
            new Step { Id = "research", Kind = StepKind.Author },
            new Step { Id = "implement", Kind = StepKind.Author, Library = "implement" },
            new Step { Id = "check", Kind = StepKind.Check },
            new Step { Id = "review", Kind = StepKind.Verify, Verifies = ["implement"] },
        ],
        Loops = [new("check", "implement", 2), new("review", "implement", 2)],
    };

    /// <summary>The log of one task, built an event at a time. Each event is at a minute after noon.</summary>
    private sealed class Log(string id = "t1")
    {
        private readonly List<TaskEvent> _events = [];
        private int _attempt = 1;
        private string _step = "implement";

        private T Add<T>(T e, int minute)
            where T : TaskEvent
        {
            _events.Add(e with { Seq = _events.Count + 1, At = Noon.AddMinutes(minute) });
            return (T)_events[^1];
        }

        public Log Start(int minute, int attempt = 1, string step = "implement", string build = "b1", TrialArm? arm = null, bool? wentOn = null)
        {
            (_attempt, _step) = (attempt, step);
            var session = wentOn is { } on ? new AttemptSession { Id = "s", Provider = "fake", WentOn = on } : null;
            Add(new StepStarted { StepId = step, Attempt = attempt, BaseCommit = "c", BuildVersion = build, Model = "m", Arm = arm, Session = session }, minute);
            return this;
        }

        public Log LoopBack(int minute, string from = "review")
        {
            Add(new LoopIteration { From = from, BackTo = "implement", Count = 1 }, minute);
            return this;
        }

        public Log SendBack(int minute, bool forReplies = false)
        {
            Add(new GateSentBack { StepId = "approve", BackTo = "implement", ForReplies = forReplies }, minute);
            return this;
        }

        public Log Review(int minute, int attempt, bool passed, params string[] findings)
        {
            Add(new ReportSent { StepId = "review", Attempt = attempt, Findings = [.. findings.Select(t => new Finding(FindingKind.ToFix, t, ""))] }, minute);
            Add(new StepFinished { StepId = "review", Attempt = attempt, Succeeded = passed }, minute);
            return this;
        }

        public Log Escalate(int minute, string from, string reason)
        {
            Add(new Escalated { StepId = from, Reason = reason }, minute);
            return this;
        }

        public Log Compression(int minute, long input, long output)
        {
            Add(new UsageReported { StepId = _step, Attempt = _attempt, InputTokens = input, OutputTokens = output, Compression = true }, minute);
            return this;
        }

        public Log Use(int minute, long input, long cached = 0, long output = 0, long? five = null, long? hour = null, long? size = null, bool atLeast = false)
        {
            Add(
                new UsageReported
                {
                    StepId = _step,
                    Attempt = _attempt,
                    InputTokens = input,
                    CachedInputTokens = cached,
                    OutputTokens = output,
                    FiveMinuteWriteTokens = five,
                    HourWriteTokens = hour,
                    SessionTokens = size,
                    AtLeast = atLeast,
                },
                minute);
            return this;
        }

        public Log Read(int minute, string path)
        {
            var call = Add(new ToolCallStarted { StepId = _step, Attempt = _attempt, Tool = "read_file", Select = [path, "1"] }, minute);
            Add(new ToolCallFinished { StepId = _step, Attempt = _attempt, Call = call.Seq, ExitCode = 0, Output = "Gave 10 characters." }, minute);
            return this;
        }

        public Log Squeeze(int minute)
        {
            Add(new SessionCompressed { StepId = _step, Attempt = _attempt, Trigger = "auto" }, minute);
            return this;
        }

        public Log Finish(int minute)
        {
            Add(new StepFinished { StepId = _step, Attempt = _attempt, Succeeded = true, Result = "pass" }, minute);
            return this;
        }

        public SavedTask Task => new(id, Reviewed, null, _events);
    }

    private static AttemptFigures Figures(params Log[] logs) =>
        AttemptFigures.Of(AttemptMeasure.Of(logs.Select(l => l.Task)), new SalonConfig(), new CostShares());

    [Fact]
    public void An_attempt_sent_back_is_a_repeat_and_is_in_no_figure_of_the_first_attempts()
    {
        var figures = Figures(new Log()
            .Start(0).Use(1, 100, output: 10).Finish(2)
            .Start(10, attempt: 2).Use(11, 900, output: 10).Finish(14));

        Assert.Equal((1, 100d, 2d), (figures.First.Attempts, figures.First.FreshInput, figures.First.Minutes));
        Assert.Equal((1, 900d, 4d), (figures.Repeat.Attempts, figures.Repeat.FreshInput, figures.Repeat.Minutes));
        Assert.Equal(910d / 1020d, figures.RepeatShare!.Value, 6);
    }

    [Fact]
    public void A_restarted_attempt_is_one_attempt_with_both_starts_summed_and_the_pause_left_out()
    {
        var figures = Figures(new Log()
            .Start(0).Read(1, "a.cs").Use(3, 100, cached: 40)
            .Start(60).Read(61, "a.cs").Use(62, 200).Finish(65));

        Assert.Equal((1, 0), (figures.First.Attempts, figures.Repeat.Attempts));
        Assert.Equal((260d, 2d, 8d), (figures.First.FreshInput, figures.First.ToolCalls, figures.First.Minutes));
    }

    [Fact]
    public void An_attempt_that_never_finished_and_one_with_no_recorded_usage_are_in_no_median()
    {
        var figures = Figures(
            new Log("a").Start(0).Use(1, 100).Finish(2),
            new Log("b").Start(0).Finish(30),
            new Log("c").Start(0).Use(1, 5000));

        Assert.Equal((2, 1), (figures.First.Attempts, figures.First.Recorded));
        Assert.Equal((100d, 2d), (figures.First.FreshInput, figures.First.Minutes));
    }

    [Fact]
    public void A_missing_size_counts_as_nothing_neither_below_a_line_nor_in_a_median()
    {
        var figures = Figures(
            new Log("large").Start(0).Use(1, 10, size: 120_000).Finish(2).Start(3, attempt: 2).Use(4, 10).Finish(5),
            new Log("unsaid").Start(0).Use(1, 10).Finish(2).Start(3, attempt: 2).Use(4, 10).Finish(5),
            new Log("compressed").Start(0).Use(1, 10, size: 120_000).Squeeze(1).Finish(2).Start(3, attempt: 2).Use(4, 10).Finish(5));

        Assert.Equal((3, 1), (figures.Repeat.Attempts, figures.SizedBefore));
        Assert.Equal([1, 1, 1, 0], AttemptFigures.Sizes.Select(s => figures.AtOrOver[s]));
        Assert.Equal((1d, 1, 120_000d), (figures.AtOrOverShare(100_000)!.Value, figures.First.Sized, figures.First.SessionAtEnd));
    }

    [Fact]
    public void A_recorded_cache_write_is_priced_at_its_share_and_not_as_a_fresh_token()
    {
        var figures = Figures(new Log().Start(0).Use(1, 1000, cached: 400, output: 10, five: 200, hour: 100).Finish(2));

        // 300 fresh, 200 at 1.25, 100 at 2, 400 at 0.05 and 10 at 5.
        Assert.Equal(300 + 250 + 200 + 20 + 50, figures.First.Cost, 6);
        Assert.Equal(0, figures.First.CostTooLow);
        Assert.Equal(600d, figures.First.FreshInput);
    }

    [Theory]
    [InlineData(0L, 0L, false, 0)]
    [InlineData(null, 0L, false, 1)]
    [InlineData(0L, null, false, 1)]
    [InlineData(0L, 0L, true, 1)]
    public void A_cost_is_marked_too_low_where_a_write_count_is_missing_or_use_is_a_lower_bound(long? five, long? hour, bool atLeast, int marked)
    {
        var figures = Figures(new Log().Start(0).Use(1, 100, five: five, hour: hour, atLeast: atLeast).Finish(2));

        Assert.Equal((100d, marked), (figures.First.Cost, figures.First.CostTooLow));
    }

    [Fact]
    public void The_hour_runs_from_the_finish_of_the_attempt_before_and_is_unknown_without_one()
    {
        var figures = Figures(
            new Log("within").Start(0).Finish(30).Start(90, attempt: 2).Finish(91),
            new Log("later").Start(0).Finish(30).Start(91, attempt: 2).Finish(92),
            new Log("unfinished-before").Start(0).Start(5, attempt: 2).Finish(6));

        Assert.Equal((1, 1, 1), (figures.WithinHour, figures.AfterHour, figures.HourUnknown));
    }

    [Fact]
    public void Files_an_earlier_step_read_are_counted_only_for_first_attempts_that_had_one()
    {
        var figures = Figures(
            new Log("researched")
                .Start(0, step: "research").Read(1, "a.cs").Finish(2)
                .Start(3).Read(4, "a.cs").Read(4, "a.cs").Read(4, "b.cs").Use(5, 10).Finish(6),
            new Log("alone").Start(0).Read(1, "c.cs").Use(2, 10).Finish(3));

        Assert.Equal((1, 2, 1, 1), (figures.ReadEarlier, figures.ReadFiles, figures.ReadShareAttempts, figures.NoEarlierStep));
    }

    [Fact]
    public void An_attempt_is_in_the_arm_its_start_records_though_it_began_fresh_and_in_none_where_it_records_none()
    {
        var figures = Figures(
            new Log("a").Start(0, arm: TrialArm.Kept, wentOn: false).Finish(1).LoopBack(2).Start(3, attempt: 2, arm: TrialArm.Kept, wentOn: false).Finish(4),
            new Log("b").Start(0, arm: TrialArm.Compressed).Finish(1),
            new Log("c").Start(0).Finish(1));

        Assert.Equal(
            [(TrialArm.Fresh, 0, 0, 0), (TrialArm.Kept, 2, 1, 0), (TrialArm.Compressed, 1, 0, 0)],
            figures.Arms.OrderBy(a => a.Key).Select(a => (a.Key, a.Value.Attempts, a.Value.SentBack.Attempts, a.Value.WentOn)));
    }

    [Theory]
    [InlineData("loop", 1)]
    [InlineData("gate", 1)]
    [InlineData("salon's own", 0)]
    [InlineData("a question or a time-out", 0)]
    public void An_attempt_is_sent_back_by_a_loop_or_a_person_at_a_gate_alone(string how, int sentBack)
    {
        var log = new Log().Start(0, arm: TrialArm.Fresh).Finish(1);
        log = how switch
        {
            "loop" => log.LoopBack(2),
            "gate" => log.SendBack(2),
            "salon's own" => log.SendBack(2, forReplies: true),
            _ => log,
        };

        var figures = Figures(log.Start(3, attempt: 2, arm: TrialArm.Fresh).Finish(4));

        Assert.Equal(sentBack, figures.Arms[TrialArm.Fresh].SentBack.Attempts);
    }

    [Fact]
    public void An_arms_cost_and_minutes_are_those_of_its_sent_back_attempts_with_their_compression_calls()
    {
        var arm = Figures(new Log()
            .Start(0, arm: TrialArm.Compressed).Use(1, 5000, size: StepSessions.CompressionLine).Finish(2)
            .LoopBack(3)
            .Start(10, attempt: 2, arm: TrialArm.Compressed, wentOn: true).Compression(12, 100, 10).Squeeze(12).Use(13, 200, output: 20).Finish(16))
            .Arms[TrialArm.Compressed];

        Assert.Equal((1, 1, 1, 0, 1), (arm.SentBack.Attempts, arm.WentOn, arm.OverLine, arm.SizeUnknown, arm.CompressionCalls));
        // 300 fresh and 30 of output at five each, and no part of the first attempt.
        Assert.Equal((450d, 330L, 6d), (arm.SentBack.Cost, arm.Weighted, arm.SentBack.Minutes));
    }

    [Theory]
    [InlineData(149_999L, 0, 0)]
    [InlineData(null, 0, 1)]
    public void A_sent_back_attempt_is_over_the_line_only_where_the_size_before_is_known_to_be(long? size, int over, int unknown)
    {
        var arm = Figures(new Log()
            .Start(0, arm: TrialArm.Fresh).Use(1, 10, size: size).Finish(2)
            .LoopBack(3).Start(4, attempt: 2, arm: TrialArm.Fresh).Finish(5)).Arms[TrialArm.Fresh];

        Assert.Equal((over, unknown), (arm.OverLine, arm.SizeUnknown));
    }

    [Fact]
    public void The_next_review_is_the_first_before_the_next_attempt_and_one_a_check_sent_back_has_none()
    {
        var arm = Figures(new Log()
            .Start(0, arm: TrialArm.Kept).Finish(1).Review(2, 1, passed: false).LoopBack(3)
            // A check fails, so no review judges this one.
            .Start(4, attempt: 2, arm: TrialArm.Kept).Finish(5).LoopBack(6, from: "check")
            .Start(7, attempt: 3, arm: TrialArm.Kept).Finish(8).Review(9, 2, passed: true))
            .Arms[TrialArm.Kept];

        Assert.Equal((2, 1, 1), (arm.SentBack.Attempts, arm.Reviewed, arm.Passed));
    }

    [Fact]
    public void A_finding_repeats_one_of_the_review_before_by_its_title()
    {
        var arm = Figures(new Log()
            .Start(0, arm: TrialArm.Kept).Finish(1).Review(2, 1, passed: false, "No test", "Wrong name").LoopBack(3)
            .Start(4, attempt: 2, arm: TrialArm.Kept).Finish(5).Review(6, 2, passed: false, "No test", "No manual").LoopBack(7)
            .Start(8, attempt: 3, arm: TrialArm.Kept).Finish(9).Review(10, 3, passed: false, "Wrong name"))
            .Arms[TrialArm.Kept];

        // Of the second review's two and the third's one; "Wrong name" was not in the second.
        Assert.Equal((3, 1), (arm.Findings, arm.RepeatedFindings));
    }

    [Theory]
    [InlineData("review", "Loop limit of 2 used up", 1)]
    [InlineData("check", "Loop limit of 2 used up. This was while resolving its conflict.", 1)]
    [InlineData("review", "Cannot be done as asked: no", 0)]
    [InlineData("check", "The check could not be run", 0)]
    [InlineData("implement", "Stopped at its time 2 times in a row", 0)]
    [InlineData("approve", "Declined at the gate.", 0)]
    public void A_step_reached_its_loops_limit_only_where_the_loop_back_to_it_was_used_up(string from, string reason, int reached)
    {
        var arm = Figures(new Log().Start(0, arm: TrialArm.Fresh).Finish(1).Escalate(2, from, reason)).Arms[TrialArm.Fresh];

        Assert.Equal((reached, 1), (arm.ReachedLimit, arm.Steps));
    }

    [Fact]
    public void A_step_that_reached_its_loops_limit_twice_is_counted_once()
    {
        var arm = Figures(new Log()
            .Start(0, arm: TrialArm.Fresh).Finish(1).Escalate(2, "review", "Loop limit of 2 used up")
            .Start(3, attempt: 2, arm: TrialArm.Fresh).Finish(4).Escalate(5, "review", "Loop limit of 2 used up"))
            .Arms[TrialArm.Fresh];

        Assert.Equal((1, 1), (arm.ReachedLimit, arm.Steps));
    }

    [Theory]
    [InlineData(StepKind.Author, "build", null, "Implementer", true)]
    [InlineData(StepKind.Author, "build", "implement", null, true)]
    [InlineData(StepKind.Author, "build", "implement-contained", null, true)]
    [InlineData(StepKind.Author, "implement", null, null, true)]
    [InlineData(StepKind.Author, "implement", "write", "Writer", false)]
    [InlineData(StepKind.Author, "build", null, null, false)]
    [InlineData(StepKind.Verify, "implement", null, null, false)]
    public void An_implementer_is_known_by_its_title_or_library_step_and_in_older_workflows_by_its_id(
        StepKind kind, string id, string? library, string? title, bool implementer)
    {
        Assert.Equal(implementer, AttemptMeasure.Implements(new Step { Id = id, Kind = kind, Library = library, Title = title }));
    }
}
