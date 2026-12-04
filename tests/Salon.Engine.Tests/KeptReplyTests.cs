using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class KeptReplyTests
{
    private const string Id = "asking";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Options = """[{"label":"One","leadsTo":"here","costToUndo":"little"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""";

    private static FakeProvider Asking()
    {
        var choice = new FakeToolCall { Tool = Questions.Choose, Select = ["Which", Options, "a", "smaller", "", "true"] };
        var bare = new FakeAttempt { Files = { [Document] = "# A plan\n" } };
        return new FakeProvider(new FakeScript { Steps = { ["plan"] = [bare with { ToolCalls = [choice] }, bare] } });
    }

    private static Task<TaskResult> StartAsync(Driver driver) => driver.StartAsync(Templates.Load(Plans.Workflow), new TaskOptions { TaskId = Id });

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
