using Salon.Cli;
using Salon.Core;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public class PlanBehindLogTests
{
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Options = """[{"label":"One","leadsTo":"here","costToUndo":"little"},{"label":"Two","leadsTo":"there","costToUndo":"much"}]""";
    private static readonly Address One = new("TST", "PL", 1);

    private static string Plan(string section, string entry) =>
        $"# A plan\n\nTerritory: src/**\nBudget: 5\n\n## {section}\n\n{entry}\n\n## Steps\n\n- [ ] [[a]] Do a thing.\n- [ ] [[b]] {{after a; gate}} It lands.\n";

    private sealed record Asking(SimulatedTestRepo Repo, FakeProvider Provider, List<FakeAttempt> Attempts, string TaskId, Address Task, long Number) : IDisposable
    {
        public string Open => Plan("Open", $"- **Choice {Number} of {Task}: Which.** Written on option a. It holds up a.");

        public string Decided => Plan("Decided", $"- **Choice {Number} of {Task}: Which.** Option b: \"Two\".");

        public Task<TaskResult> TakeAsync(string option) => Repo.DriverWithChecks(Provider).AnswerAsync(TaskId, Number, "", option: option);

        public void Dispose() => Repo.Dispose();
    }

    /// <summary>
    /// A planning task whose first attempt puts a choice and writes a plan that lists nothing. A choice that blocks
    /// leaves it waiting; one the plan goes on past leaves it escalated by the check.
    /// </summary>
    private static async Task<Asking> AskedAsync(bool meanwhile)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        var bare = new FakeAttempt { Files = { [Document] = "# A plan\n" } };
        var call = new FakeToolCall { Tool = Questions.Choose, Select = ["Which", Options, "a", "smaller", ""] };
        List<FakeAttempt> attempts = [bare with { ToolCalls = [call] }];
        if (meanwhile)
        {
            attempts.Add(bare);
        }

        var provider = new FakeProvider(new FakeScript { Steps = { ["plan"] = attempts } });
        await repo.DriverWithChecks(provider).StartAsync(Templates.Load(Plans.Workflow), new TaskOptions { TaskId = "asking" });
        if (meanwhile)
        {
            repo.WentOnPastItsChoices("asking");
            await repo.DriverWithChecks(provider).ResumeAsync("asking");
        }

        var events = repo.Events("asking");
        return new Asking(repo, provider, attempts, "asking", Addresses.Parse(TaskState.Fold(events).Address)!.Value, events.OfType<QuestionPut>().Single().Seq);
    }

    private static void CommitPlan(SimulatedTestRepo repo, string text)
    {
        repo.Write(Document, text);
        repo.CommitPath(Document, "A plan");
    }

    [Fact]
    public async Task The_check_of_a_planning_task_that_leaves_an_answered_question_open_sends_the_planner_back()
    {
        using var asking = await AskedAsync(meanwhile: false);
        asking.Attempts.Add(new FakeAttempt { Files = { [Document] = asking.Open + "\n" } });
        asking.Attempts.Add(new FakeAttempt { Files = { [Document] = asking.Decided } });

        var answered = await asking.TakeAsync("b");

        var checks = asking.Repo.Events(asking.TaskId).OfType<CheckResult>().ToList();
        Assert.Equal([1, 0], checks.Select(c => c.ExitCode));
        Assert.Contains($"TST-PL-1: Question {asking.Number} of {asking.Task} is answered and has an entry under \"Open\".", checks[0].Output, StringComparison.Ordinal);
        Assert.Contains($"TST-PL-1: Question {asking.Number} of {asking.Task} is answered and has no entry under \"Decided\".", checks[0].Output, StringComparison.Ordinal);
        Assert.Equal(TaskOutcome.AwaitingGate, answered.Outcome);
    }

    [Fact]
    public async Task A_plan_that_lists_an_answered_question_as_open_is_refused_by_the_check_and_the_approval_with_nothing_changed()
    {
        using var asking = await AskedAsync(meanwhile: true);
        await asking.TakeAsync("b");
        CommitPlan(asking.Repo, asking.Open);
        var said = new StringWriter();
        var named = $"TST-PL-1 lists question {asking.Number} of {asking.Task} under \"Open\"";

        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(asking.Repo.Root, said, asking.Repo.Source).Run());

        Assert.Contains(named, said.ToString(), StringComparison.Ordinal);
        Assert.Contains("1 plan read, 1 refused.", said.ToString(), StringComparison.Ordinal);
        var refused = Assert.Throws<SalonSetupException>(() => TestEngine.PlanCheck(asking.Repo.Root, new StringWriter(), asking.Repo.Source).Approve("TST-PL-1", []));
        Assert.Contains(named, refused.Message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(new PlanLog(asking.Repo.Root, One).Directory));
        Assert.False(asking.Repo.Source.Open(asking.Repo.Root, new("test", "test@localhost")).BranchExists(One.Branch));
    }

    [Fact]
    public async Task A_task_that_rewrites_a_plan_is_refused_for_an_earlier_tasks_answered_question_still_listed_as_open()
    {
        using var asking = await AskedAsync(meanwhile: true);
        await asking.TakeAsync("b");
        // The asking task is ended, as a plan that another task is writing is not rewritten. Its log stays.
        await asking.Repo.DriverWithChecks(asking.Provider).GiveUpAsync(asking.TaskId);
        CommitPlan(asking.Repo, asking.Open);
        var rewriter = new FakeProvider(new FakeScript
        {
            Steps = { ["plan"] = [new FakeAttempt { Files = { [Document] = asking.Open + "\n" } }, new FakeAttempt { Files = { [Document] = asking.Decided } }] },
        });

        await asking.Repo.DriverWithChecks(rewriter).StartAsync(Templates.Load(Plans.Workflow), new TaskOptions { TaskId = "rewriting", Rewrites = "TST-PL-1" });

        var checks = asking.Repo.Events("rewriting").OfType<CheckResult>().ToList();
        Assert.Equal([1, 0], checks.Select(c => c.ExitCode));
        Assert.Contains($"TST-PL-1 lists question {asking.Number} of {asking.Task} under \"Open\"", checks[0].Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_plan_that_lists_an_unanswered_choice_as_open_is_approved()
    {
        using var asking = await AskedAsync(meanwhile: true);
        Assert.Contains("\"Open\" has no entry saying the plan is written on option a", asking.Repo.Events(asking.TaskId).OfType<CheckResult>().First().Output, StringComparison.Ordinal);
        CommitPlan(asking.Repo, asking.Open);

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(asking.Repo.Root, new StringWriter(), asking.Repo.Source).Run());
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(asking.Repo.Root, new StringWriter(), asking.Repo.Source).Approve("TST-PL-1", []));

        Assert.True(new PlanLog(asking.Repo.Root, One).State().Approved);
    }

    [Fact]
    public async Task A_plan_whose_open_entry_names_a_task_whose_log_is_gone_is_approved()
    {
        using var asking = await AskedAsync(meanwhile: true);
        await asking.TakeAsync("b");
        CommitPlan(asking.Repo, asking.Open);
        File.Delete(Path.Combine(asking.Repo.TasksDirectory, asking.TaskId, "events.jsonl"));

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(asking.Repo.Root, new StringWriter(), asking.Repo.Source).Run());
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(asking.Repo.Root, new StringWriter(), asking.Repo.Source).Approve("TST-PL-1", []));

        Assert.True(new PlanLog(asking.Repo.Root, One).State().Approved);
    }
}
