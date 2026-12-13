using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class KeptReplyTests
{
    private const string Id = "asking";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Options = """[{"label":"One","leadsTo":"here","costToUndo":"little"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""";

    private static FakeProvider Asking(string step = "plan")
    {
        var choice = new FakeToolCall { Tool = Questions.Choose, Select = ["Which", Options, "a", "smaller", ""] };
        var bare = new FakeAttempt { Files = { [Document] = "# A plan\n" } };
        foreach (var (path, text) in SimulatedTestRepo.Passing.Files)
        {
            bare.Files[path] = text;
        }

        return new FakeProvider(new FakeScript { Steps = { [step] =[bare with { ToolCalls = [choice] }, bare] } });
    }

    private static Task<TaskResult> StartAsync(Driver driver) => driver.StartAsync(Templates.Load(Plans.Workflow), new TaskOptions { TaskId = Id });

    /// <summary>A planning task with no check, so that it reaches its gate.</summary>
    private static Task<TaskResult> StartGatedAsync(Driver driver) =>
        driver.StartAsync(Templates.Load("direct") with { Id = Plans.Workflow }, new TaskOptions { TaskId = Id });

    [Theory]
    [InlineData(DriverPoint.AfterProvider, false)]
    [InlineData(DriverPoint.AfterProvider, true)]
    [InlineData(DriverPoint.BeforeLetGo, false)]
    internal async Task A_move_made_while_a_task_is_driven_is_kept_and_recorded_once(DriverPoint at, bool withdraw)
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var provider = Asking();
        var driver = repo.DriverWithChecks(provider);
        TaskResult? kept = null;
        SalonSetupException? second = null;
        driver.Probe = (point, _, _) =>
        {
            if (point == at && kept is null && repo.Events(Id).OfType<QuestionPut>().FirstOrDefault() is { } put)
            {
                var other = repo.DriverWithChecks(provider);
                Task<TaskResult> MoveAsync() => other.AnswerAsync(Id, put.Seq, "", option: withdraw ? null : "b", withdraw: withdraw);
                kept = MoveAsync().GetAwaiter().GetResult();
                second = Assert.Throws<SalonSetupException>(() => MoveAsync().GetAwaiter().GetResult());
            }

            return false;
        };

        await StartAsync(driver);

        Assert.NotNull(kept?.KeptFor);
        Assert.Equal(SetupError.NothingToActOn, second!.Error);
        Assert.Single(repo.Events(Id).OfType<QuestionMove>());
        Assert.Empty(new KeptReplies(kept!.TaskDirectory).Pending(TaskState.Fold(repo.Events(Id))));
    }

    [Fact]
    public async Task A_reply_in_words_made_while_a_task_is_driven_is_recorded_once_before_its_gate_opens()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var provider = Asking("implement");
        var driver = repo.DriverWithChecks(provider);
        var made = false;
        driver.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.AfterProvider && !made && repo.Events(Id).OfType<QuestionPut>().FirstOrDefault() is { } put)
            {
                made = true;
                repo.DriverWithChecks(provider).AnswerAsync(Id, put.Seq, "Either will do").GetAwaiter().GetResult();
            }

            return false;
        };

        await StartGatedAsync(driver);

        var reply = Assert.Single(repo.Events(Id).OfType<QuestionReplied>());
        Assert.Equal(("Either will do", "test"), (reply.Text, reply.By));
        Assert.NotEmpty(repo.Events(Id).OfType<GateOpened>());
        Assert.All(repo.Events(Id).OfType<GateOpened>(), opened => Assert.True(opened.Seq > reply.Seq));
    }

    [Fact]
    public async Task A_gate_is_not_decided_past_a_reply_kept_an_instant_before()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var provider = Asking("implement");
        await StartGatedAsync(repo.DriverWithChecks(provider));
        repo.WentOnPastItsChoices(Id);
        var started = await repo.DriverWithChecks(provider).ResumeAsync(Id);
        Assert.Equal(TaskOutcome.AwaitingGate, started.Outcome);
        var put = repo.Events(Id).OfType<QuestionPut>().Single();
        new KeptReplies(started.TaskDirectory).Keep(new QuestionReplied { Question = put.Seq, Option = "b", By = "test", At = DateTimeOffset.UnixEpoch, KeptAs = "kept" });

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => repo.DriverWithChecks(provider).DecideAsync(Id, approve: true));

        Assert.Contains($"question {put.Seq} has a reply that is not in the plan", refused.Message, StringComparison.Ordinal);
        Assert.Contains($"salon decide {Id} revise", refused.Message, StringComparison.Ordinal);
        var reply = Assert.Single(repo.Events(Id).OfType<QuestionReplied>());
        Assert.Equal(DateTimeOffset.UnixEpoch, reply.At);
        Assert.All(repo.Events(Id).OfType<GateDecided>(), decided => Assert.True(decided.Seq > reply.Seq));
    }

    [Fact]
    public async Task A_reply_made_as_the_process_lets_a_waiting_task_go_has_that_process_drive_it_on()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var ask = new FakeToolCall { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] };
        var done = SimulatedTestRepo.Passing;
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [done with { ToolCalls = [ask] }, done] } });
        var driver = repo.DriverWithChecks(provider);
        var made = false;
        driver.Probe = (point, _, _) =>
        {
            if (point == DriverPoint.BeforeLetGo && !made)
            {
                made = true;
                var put = repo.Events(Id).OfType<QuestionAsked>().Single();
                repo.DriverWithChecks(provider).AnswerAsync(Id, put.Seq, "The team.").GetAwaiter().GetResult();
            }

            return false;
        };

        var result = await StartGatedAsync(driver);

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Single(repo.Events(Id).OfType<QuestionReplied>());
    }

    [Fact]
    public async Task A_refused_move_records_a_kept_reply_and_is_heard_without_the_task_being_driven_on()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var ask = new FakeToolCall { Tool = Questions.Ask, Select = ["Who reads it?", "", "Step b"] };
        var done = SimulatedTestRepo.Passing;
        var provider = new FakeProvider(new FakeScript { Steps = { ["implement"] = [done with { ToolCalls = [ask] }, done] } });
        var started = await StartGatedAsync(repo.DriverWithChecks(provider));
        var put = repo.Events(Id).OfType<QuestionAsked>().Single();
        new KeptReplies(started.TaskDirectory).Keep(new QuestionReplied { Question = put.Seq, Text = "The team.", By = "test", At = DateTimeOffset.UnixEpoch, KeptAs = "kept" });
        var attempts = repo.Events(Id).OfType<StepStarted>().Count();

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => repo.DriverWithChecks(provider).DecideAsync(Id, approve: true));

        Assert.Equal(SetupError.NoOpenGate, refused.Error);
        Assert.Single(repo.Events(Id).OfType<QuestionReplied>());
        Assert.Equal(attempts, repo.Events(Id).OfType<StepStarted>().Count());

        var resumed = await repo.DriverWithChecks(provider).ResumeAsync(Id);

        Assert.Equal(TaskOutcome.AwaitingGate, resumed.Outcome);
        Assert.Single(repo.Events(Id).OfType<QuestionReplied>());
    }

    [Fact]
    public async Task A_reply_kept_by_a_process_that_is_gone_is_recorded_once_by_the_next_to_hold_the_task()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var provider = Asking();
        var driver = repo.DriverWithChecks(provider);
        driver.Probe = (point, _, _) =>
        {
            if (point != DriverPoint.AfterProvider)
            {
                return false;
            }

            var put = repo.Events(Id).OfType<QuestionPut>().Single();
            repo.DriverWithChecks(provider).AnswerAsync(Id, put.Seq, "", option: "b").GetAwaiter().GetResult();
            return true;
        };
        await Assert.ThrowsAsync<DriverInterruptedException>(() => StartAsync(driver));
        Assert.Empty(repo.Events(Id).OfType<QuestionMove>());

        await repo.DriverWithChecks(provider).ResumeAsync(Id);

        Assert.Equal("b", Assert.Single(repo.Events(Id).OfType<QuestionReplied>()).Option);
    }
}
