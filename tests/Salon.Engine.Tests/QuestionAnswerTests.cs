using System.Globalization;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class QuestionAnswerTests
{
    private static readonly Workflow Planning = Templates.Load("direct") with { Id = Plans.Workflow };

    private const string Options = """[{"label":"One","leadsTo":"here","costToUndo":"little"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""";

    private static FakeToolCall Ask => new() { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] };

    private static FakeToolCall Blocking => new() { Tool = Questions.Choose, Select = ["Which", Options, "a", "smaller", "", ""] };

    private static FakeToolCall Meanwhile => new() { Tool = Questions.Choose, Select = ["Which", Options, "a", "smaller", "", "true"] };

    /// <summary>A planning task whose first attempt asks what is given and whose later attempts pass.</summary>
    private static async Task<(SimulatedTestRepo Repo, TaskResult Result, FakeProvider Provider, IReadOnlyList<long> Questions)> Asked(params FakeToolCall[] calls)
    {
        var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing with { ToolCalls = [.. calls] }, SimulatedTestRepo.Passing));
        var result = await repo.DriverWithChecks(provider).StartAsync(Planning, new TaskOptions { TaskId = "asking" });
        return (repo, result, provider, [.. repo.Events(result.TaskId).OfType<QuestionPut>().Select(q => q.Seq)]);
    }

    private static int AuthorRuns(FakeProvider provider) => provider.Requests.Count(r => r.Kind == AgentStepKind.Author);

    private sealed class ZonedTime(DateTimeOffset now, int hours) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone { get; } = TimeZoneInfo.CreateCustomTimeZone("test", TimeSpan.FromHours(hours), "test", "test");
    }

    private static Driver DriverAt(SimulatedTestRepo repo, FakeProvider provider, TimeProvider time) =>
        new(repo.Root, provider, time, sourceControl: repo.Source) { Commands = new SimulatedChecks() };

    private static void RecordedAt(DateTimeOffset utc, int hours, params TaskEvent[] events) =>
        Assert.All(events, e => Assert.Equal((utc, TimeSpan.FromHours(hours)), (e.At, e.At.Offset)));

    [Theory]
    [InlineData("2026-12-02T22:30:00Z", 10, "2026-12-03")]
    [InlineData("2026-12-03T02:30:00Z", -8, "2026-12-02")]
    public async Task A_request_a_reply_and_a_withdrawal_are_recorded_with_the_local_offset_and_the_planner_is_given_the_local_date(string utc, int hours, string date)
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("sean");
        var now = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);
        var provider = new FakeProvider(SimulatedTestRepo.Script(SimulatedTestRepo.Passing with { ToolCalls = [Ask, Blocking] }, SimulatedTestRepo.Passing));
        var driver = DriverAt(repo, provider, new ZonedTime(now, hours));
        var result = await driver.StartAsync(Planning, new TaskOptions { TaskId = "asking", Description = "Plan it." });
        var questions = repo.Events(result.TaskId).OfType<QuestionPut>().Select(q => q.Seq).ToList();

        await driver.AnswerAsync(result.TaskId, questions[0], "The team.");
        await driver.AnswerAsync(result.TaskId, questions[0], "And the auditors.");
        await driver.AnswerAsync(result.TaskId, questions[1], "", withdraw: true);

        var events = repo.Events(result.TaskId);
        RecordedAt(now, hours, [Assert.Single(events.OfType<TaskStarted>()), .. events.OfType<QuestionMove>()]);
        var prompt = provider.Requests.Last(r => r.Kind == AgentStepKind.Author).Prompt;
        Assert.Contains($"{date}:\n\n> Plan it.\n", prompt, StringComparison.Ordinal);
        Assert.Contains($"sean, {date}, said:\n~~~\nThe team.\n~~~", prompt, StringComparison.Ordinal);
        Assert.Contains($"sean, {date}, said:\n~~~\nAnd the auditors.\n~~~", prompt, StringComparison.Ordinal);
        Assert.Contains($"sean withdrew it, {date}.", prompt, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("2026-12-02T22:30:00Z", 10, "2026-12-03")]
    [InlineData("2026-12-03T02:30:00Z", -8, "2026-12-02")]
    public async Task A_note_to_retry_and_one_sending_work_back_are_recorded_with_the_local_offset_and_the_planner_is_given_the_local_date(string utc, int hours, string date)
    {
        using var repo = new SimulatedTestRepo();
        var now = DateTimeOffset.Parse(utc, CultureInfo.InvariantCulture);
        var provider = new FakeProvider(SimulatedTestRepo.Script(new FakeAttempt { Result = "nothing written" }, SimulatedTestRepo.Passing));
        var driver = DriverAt(repo, provider, new ZonedTime(now, hours));
        var result = await driver.StartAsync(Planning, new TaskOptions { TaskId = "asking" });
        string Latest() => provider.Requests.Last(r => r.Kind == AgentStepKind.Author).Prompt;

        await driver.RetryAsync(result.TaskId, "Try again.");

        Assert.Contains($"{date}:\n\n~~~\nTry again.\n~~~", Latest(), StringComparison.Ordinal);

        await driver.SendBackAsync(result.TaskId, "Make it smaller.");

        Assert.Contains($"{date}:\n\n~~~\nMake it smaller.\n~~~", Latest(), StringComparison.Ordinal);
        var events = repo.Events(result.TaskId);
        RecordedAt(now, hours, Assert.Single(events.OfType<Retried>()), Assert.Single(events.OfType<GateSentBack>()));
    }

    [Fact]
    public async Task A_reply_to_the_last_question_that_blocks_is_recorded_with_its_time_and_the_step_that_asked_runs_again()
    {
        var (repo, result, provider, questions) = await Asked(Ask);
        using var _ = repo;

        var answered = await repo.DriverWithChecks(provider).AnswerAsync(result.TaskId, questions[0], "  The team.\r\nAnd me.  ");

        var events = repo.Events(result.TaskId);
        var reply = Assert.Single(events.OfType<QuestionReplied>());
        Assert.Equal((questions[0], "The team.\nAnd me.", (string?)null, repo.UserName()), (reply.Question, reply.Text, reply.Option, reply.By));
        Assert.NotEqual(default, reply.At);
        Assert.Equal(2, AuthorRuns(provider));
        Assert.Contains(events.OfType<StepStarted>(), s => s is { StepId: "implement", Attempt: 2 });
        Assert.Equal(TaskOutcome.AwaitingGate, answered.Outcome);
        Assert.Empty(TaskState.Fold(events).Unanswered);
    }

    [Fact]
    public async Task Taking_an_option_answers_a_choice_and_the_step_runs_again()
    {
        var (repo, result, provider, questions) = await Asked(Blocking);
        using var _ = repo;

        await repo.DriverWithChecks(provider).AnswerAsync(result.TaskId, questions[0], "", option: "b");

        Assert.Equal("b", Assert.Single(repo.Events(result.TaskId).OfType<QuestionReplied>()).Option);
        Assert.Equal(2, AuthorRuns(provider));
    }

    [Fact]
    public async Task Words_that_take_no_option_answer_a_choice_like_any_reply()
    {
        var (repo, result, provider, questions) = await Asked(Blocking);
        using var _ = repo;

        await repo.DriverWithChecks(provider).AnswerAsync(result.TaskId, questions[0], "Neither: keep both.");

        var thread = Assert.Single(TaskState.Fold(repo.Events(result.TaskId)).Threads);
        Assert.False(thread.Open);
        Assert.Null(thread.Taken);
        Assert.Equal(2, AuthorRuns(provider));
    }

    [Fact]
    public async Task Withdrawing_the_last_question_that_blocks_has_the_step_run_again()
    {
        var (repo, result, provider, questions) = await Asked(Ask);
        using var _ = repo;

        await repo.DriverWithChecks(provider).AnswerAsync(result.TaskId, questions[0], "", withdraw: true);

        var withdrawn = Assert.Single(repo.Events(result.TaskId).OfType<QuestionWithdrawn>());
        Assert.Equal((questions[0], repo.UserName()), (withdrawn.Question, withdrawn.By));
        Assert.Equal(2, AuthorRuns(provider));
    }

    [Fact]
    public async Task While_another_question_blocks_a_reply_is_recorded_and_the_task_goes_on_waiting()
    {
        var (repo, result, provider, questions) = await Asked(Ask, Blocking);
        using var _ = repo;

        var first = await repo.DriverWithChecks(provider).AnswerAsync(result.TaskId, questions[0], "The team.");

        Assert.Equal(TaskOutcome.Running, first.Outcome);
        Assert.Equal(1, AuthorRuns(provider));
        var state = TaskState.Fold(repo.Events(result.TaskId));
        Assert.True(state.WaitsOnAnswers);
        Assert.Equal([questions[1]], state.Unanswered.Select(q => q.Seq));

        await repo.DriverWithChecks(provider).AnswerAsync(result.TaskId, questions[1], "", option: "a");
        Assert.Equal(2, AuthorRuns(provider));
    }

    [Fact]
    public async Task A_further_reply_at_the_gate_follows_up_an_answered_question_and_sends_the_work_back()
    {
        var (repo, result, provider, questions) = await Asked(Ask);
        using var _ = repo;
        var driver = repo.DriverWithChecks(provider);
        await driver.AnswerAsync(result.TaskId, questions[0], "The team.");

        var followed = await driver.AnswerAsync(result.TaskId, questions[0], "And the auditors.");

        Assert.Equal(TaskOutcome.AwaitingGate, followed.Outcome);
        Assert.Equal(3, AuthorRuns(provider));
        var state = TaskState.Fold(repo.Events(result.TaskId));
        Assert.Equal(["The team.", "And the auditors."], Assert.Single(state.Threads).Replies.Select(r => r.Text));
        Assert.Empty(state.NotInPlan);
    }

    [Fact]
    public async Task Taking_another_option_of_a_fork_the_plan_went_on_past_sends_the_work_back_from_the_gate()
    {
        var (repo, result, provider, questions) = await Asked(Meanwhile);
        using var _ = repo;
        var before = AuthorRuns(provider);

        var answered = await repo.DriverWithChecks(provider).AnswerAsync(result.TaskId, questions[0], "", option: "b");

        Assert.Equal(TaskOutcome.AwaitingGate, answered.Outcome);
        Assert.Equal(before + 1, AuthorRuns(provider));
        var back = Assert.Single(repo.Events(result.TaskId).OfType<GateSentBack>());
        Assert.Equal(("implement", repo.UserName()), (back.BackTo, back.By));
        Assert.Contains($"- Choice {questions[0]}: Which\n  Took option b, \"Two\".", back.Note, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(99, "words", null, false, "no question 99")]
    [InlineData(-1, "", null, false, "Reply in words")]
    [InlineData(-1, "", "a", false, "has no options")]
    public async Task A_reply_the_rules_refuse_records_nothing_and_says_why(long number, string text, string? option, bool withdraw, string why)
    {
        var (repo, result, provider, questions) = await Asked(Ask);
        using var _ = repo;
        var before = repo.Events(result.TaskId).Count;

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() =>
            repo.DriverWithChecks(provider).AnswerAsync(result.TaskId, number < 0 ? questions[0] : number, text, option, withdraw));

        Assert.Contains(why, refused.Message, StringComparison.Ordinal);
        Assert.Equal(before, repo.Events(result.TaskId).Count);
        Assert.Equal(1, AuthorRuns(provider));
    }

    [Fact]
    public async Task The_step_runs_again_from_its_draft_told_the_answers_and_after_two_rounds_is_refused_more_and_told_so()
    {
        var repo = new SimulatedTestRepo();
        using var _ = repo;
        var asking = SimulatedTestRepo.Passing with { ToolCalls = [Ask] };
        var provider = new FakeProvider(SimulatedTestRepo.Script(asking, asking, asking));
        var driver = repo.DriverWithChecks(provider);
        var result = await driver.StartAsync(Planning, new TaskOptions { TaskId = "asking" });

        long Open() => TaskState.Fold(repo.Events(result.TaskId)).Unanswered.Single().Seq;
        await driver.AnswerAsync(result.TaskId, Open(), "The team.");
        var second = await driver.AnswerAsync(result.TaskId, Open(), "", withdraw: true);

        var authors = provider.Requests.Where(r => r.Kind == AgentStepKind.Author).ToList();
        Assert.Equal(3, authors.Count);
<<<<<<< c0b7520c09f9242fa6829f139fe50e18d43b2d7a
        Assert.Contains("this attempt is round 1.", authors[0].Prompt, StringComparison.Ordinal);
        Assert.DoesNotContain("## What you asked", authors[0].Prompt, StringComparison.Ordinal);
        Assert.Contains("this attempt is round 2.", authors[1].Prompt, StringComparison.Ordinal);
=======
        Assert.DoesNotContain("what the person said", authors[0].Prompt, StringComparison.Ordinal);
>>>>>>> da11826de4bef06257d4efbd3ec230dfbe02f37e
        Assert.Contains($", said:\n~~~\nThe team.\n~~~", authors[1].Prompt, StringComparison.Ordinal);
        Assert.Contains("## No more questions", authors[2].Prompt, StringComparison.Ordinal);
        Assert.Contains("withdrew it", authors[2].Prompt, StringComparison.Ordinal);

        var events = repo.Events(result.TaskId);
        var refused = Assert.Single(events.OfType<ToolCallRefused>());
        Assert.Equal((Questions.Ask, 3), (refused.Tool, refused.Attempt));
        Assert.Contains("asked in 2 rounds", refused.Reason, StringComparison.Ordinal);
        Assert.Equal(2, events.OfType<QuestionAsked>().Count());
        Assert.Equal(TaskOutcome.AwaitingGate, second.Outcome);

        var first = events.OfType<StepFinished>().First(f => f is { StepId: "implement", Attempt: 1 });
        Assert.Equal(first.Commit, events.OfType<StepStarted>().Single(s => s is { StepId: "implement", Attempt: 2 }).BaseCommit);
    }

    [Fact]
    public async Task The_questions_of_a_declined_task_are_closed()
    {
        var (repo, result, provider, questions) = await Asked(Ask);
        using var _ = repo;
        var driver = repo.DriverWithChecks(provider);
        await driver.GiveUpAsync(result.TaskId);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.AnswerAsync(result.TaskId, questions[0], "Late."));

        Assert.Contains("has ended", refused.Message, StringComparison.Ordinal);
        Assert.Empty(repo.Events(result.TaskId).OfType<QuestionReplied>());
    }
}
