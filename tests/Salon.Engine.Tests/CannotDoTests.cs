using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public class CannotDoTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Workflow Reviewed = Templates.Load("reviewed");

    private static Workflow WithPrep(int limit)
    {
        var prep = Reviewed.Steps.Single(s => s.Id == "implement") with { Id = "prep" };
        var steps = Reviewed.Steps.Select(s => s.Kind == StepKind.Verify ? s with { Verifies = ["prep", .. s.Verifies] } : s);
        return Reviewed with { Steps = [prep, .. steps], Loops = [.. Reviewed.Loops, new Loop("implement", "prep", limit)] };
    }

    private static FakeScript WithPrepScript(FakeScript script)
    {
        script.Steps["prep"] = [Writes("src/prep.txt", "one"), Writes("src/prep.txt", "two"), Writes("src/prep.txt", "three")];
        return script;
    }

    private static FakeToolCall Cannot(string reason) => new() { Tool = "cannot_do", Select = [reason] };

    private static FakeAttempt Refusing(string reason, FakeAttempt? attempt = null) =>
        (attempt ?? new FakeAttempt()) with { ToolCalls = [Cannot(reason)] };

    private static StepFinished Finished(SimulatedTestRepo repo,string taskId, string step, int attempt = 1) =>
        repo.Events(taskId).OfType<StepFinished>().Single(f => f.StepId == step && f.Attempt == attempt);

    private static bool Started(SimulatedTestRepo repo,string taskId, string step) =>
        repo.Events(taskId).OfType<StepStarted>().Any(s => s.StepId == step);

    [Fact]
    public async Task An_author_step_that_ends_well_and_changes_nothing_has_failed_and_says_so()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(new FakeAttempt { Result = "it belongs outside src" }));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        var finished = Finished(repo, "t", "implement");
        Assert.False(finished.Succeeded);
        Assert.False(finished.Blocked);
        Assert.Null(finished.Commit);
        Assert.StartsWith("The step changed nothing", finished.Result);
        Assert.Contains("it belongs outside src", finished.Result);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
    }

    [Fact]
    public async Task No_check_or_review_runs_after_an_author_step_that_changed_nothing()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(new FakeAttempt()));

        await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions { TaskId = "t" });

        Assert.Empty(repo.Events("t").OfType<CheckResult>());
        Assert.False(Started(repo, "t", "check"));
        Assert.DoesNotContain(provider.Requests, r => r.StepId == "review");
    }

    [Fact]
    public async Task An_author_step_that_changes_nothing_succeeds_where_an_earlier_step_has_changed_files()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(WithPrepScript(Script(new FakeAttempt { Result = "prep did it all" })));

        await repo.DriverWithChecks(provider).StartAsync(WithPrep(2), new TaskOptions { TaskId = "t" });

        var finished = Finished(repo, "t", "implement");
        Assert.True(finished.Succeeded);
        Assert.Null(finished.Commit);
        Assert.Equal("prep did it all", finished.Result);
        Assert.True(Started(repo, "t", "check"));
    }

    [Fact]
    public async Task An_author_sent_back_by_a_failed_check_may_change_nothing_and_the_check_runs_again()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Failing, new FakeAttempt { Result = "the failure is not mine" }));

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions { TaskId = "t" });

        var second = Finished(repo, "t", "implement", 2);
        Assert.True(second.Succeeded);
        Assert.Null(second.Commit);
        Assert.Equal("the failure is not mine", second.Result);
        Assert.False(Finished(repo, "t", "check", 2).Succeeded);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Equal("check", repo.Events("t").OfType<Escalated>().Single().StepId);
    }

    [Fact]
    public async Task An_author_step_that_writes_something_still_succeeds_and_is_committed()
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        var finished = Finished(repo, "t", "implement");
        Assert.True(finished.Succeeded);
        Assert.NotNull(finished.Commit);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_verify_step_that_changes_nothing_is_not_failed_for_it()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [new FakeAttempt { Result = "looks right" }];

        var result = await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Reviewed, new TaskOptions { TaskId = "t" });

        Assert.True(Finished(repo, "t", "review").Succeeded);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task An_author_step_with_no_write_scope_that_changes_nothing_still_succeeds()
    {
        using var repo = new SimulatedTestRepo();
        var workflow = Direct with { Steps = [.. Direct.Steps.Select(s => s.Id == "implement" ? s with { WriteScope = [] } : s)] };

        await repo.DriverWithChecks(new FakeProvider(Script(new FakeAttempt()))).StartAsync(workflow, new TaskOptions { TaskId = "t" });

        var finished = Finished(repo, "t", "implement");
        Assert.True(finished.Succeeded);
        Assert.Null(finished.Commit);
    }

    [Fact]
    public async Task The_tool_is_offered_to_an_author_step_and_not_to_a_verify_step()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Passing));

        await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions { TaskId = "t" });

        var implement = provider.Requests.First(r => r.StepId == "implement");
        var review = provider.Requests.First(r => r.StepId == "review");
        Assert.Contains("cannot_do", implement.Tools!.Names);
        Assert.DoesNotContain("cannot_do", review.Tools!.Names);
        Assert.Contains("## If the work cannot be done", implement.Prompt);
        Assert.DoesNotContain("## If the work cannot be done", review.Prompt);
        Assert.DoesNotContain("- `cannot_do`", implement.Prompt);
    }

    [Fact]
    public async Task An_author_that_says_it_cannot_ends_the_step_failed_and_blocked_with_the_reason()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Refusing("src is not where this belongs")));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        var finished = Finished(repo, "t", "implement");
        Assert.False(finished.Succeeded);
        Assert.True(finished.Blocked);
        Assert.Equal("src is not where this belongs", finished.Result);
        Assert.Null(finished.Commit);
        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Contains(repo.Events("t").OfType<AgentOutput>(), o => o.Text.StartsWith("fake: cannot_do said: Taken.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task The_reason_is_trimmed_and_the_longest_allowed_is_taken_whole()
    {
        using var repo = new SimulatedTestRepo();
        var longest = new string('r', 2000);

        await repo.DriverWithChecks(new FakeProvider(Script(Refusing("  " + longest + "\n")))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        Assert.Equal(longest, Finished(repo, "t", "implement").Result);
    }

    [Fact]
    public async Task What_a_blocked_step_wrote_is_not_committed_even_inside_its_scope()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Refusing("cannot", Passing)));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        Assert.Null(Finished(repo, "t", "implement").Commit);
        Assert.False(repo.BranchHas(result.TaskBranch, "src/ok.txt"));
        Assert.Equal(repo.Tree("HEAD"), repo.Tree(result.TaskBranch));
    }

    [Fact]
    public async Task A_blocked_step_that_also_wrote_outside_its_scope_is_blocked_with_the_reason_and_not_a_violation()
    {
        using var repo = new SimulatedTestRepo();
        var wrote = new FakeAttempt { Files = { ["README.md"] = "changed" } };

        await repo.DriverWithChecks(new FakeProvider(Script(Refusing("cannot", wrote)))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        Assert.True(Finished(repo, "t", "implement").Blocked);
        Assert.Equal("cannot", Finished(repo, "t", "implement").Result);
        Assert.Empty(repo.Events("t").OfType<ScopeViolation>());
    }

    [Fact]
    public async Task No_check_runs_after_a_blocked_step()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Refusing("cannot")));

        await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        Assert.Empty(repo.Events("t").OfType<CheckResult>());
        Assert.False(Started(repo, "t", "check"));
    }

    [Fact]
    public async Task A_blocked_step_escalates_at_once_instead_of_looping_back_with_iterations_left()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(WithPrepScript(Script(Refusing("cannot"))));

        var result = await repo.DriverWithChecks(provider).StartAsync(WithPrep(3), new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.Escalated, result.Outcome);
        Assert.Single(provider.Requests, r => r.StepId == "implement");
        Assert.Empty(repo.Events("t").OfType<LoopIteration>());
        var escalated = Assert.Single(repo.Events("t").OfType<Escalated>());
        Assert.Equal("implement", escalated.StepId);
        Assert.Equal("Cannot be done as asked: cannot", escalated.Reason);
    }

    [Fact]
    public async Task A_failed_check_still_loops_back_in_the_reviewed_workflow()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Failing, Passing));

        var result = await repo.DriverWithChecks(provider).StartAsync(Reviewed, new TaskOptions { TaskId = "t" });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Single(repo.Events("t").OfType<LoopIteration>());
    }

    [Fact]
    public async Task A_retry_after_a_blocked_escalation_runs_the_step_again_with_nothing_kept_of_the_first_attempt()
    {
        using var repo = new SimulatedTestRepo();
        var provider = new FakeProvider(Script(Refusing("cannot", Failing), Passing));
        var driver = repo.DriverWithChecks(provider);
        await driver.StartAsync(Reviewed, new TaskOptions { TaskId = "t" });

        var result = await driver.RetryAsync("t", "try it as asked");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Equal([1, 2], provider.Requests.Where(r => r.StepId == "implement").Select(r => r.Attempt));
        Assert.True(Finished(repo, "t", "implement", 2).Succeeded);
        Assert.False(Finished(repo, "t", "implement", 2).Blocked);
        Assert.Equal("pass", repo.Show(result.TaskBranch, "src/ok.txt"));
        Assert.Contains("try it as asked", provider.Requests.Last(r => r.StepId == "implement").Prompt);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task An_empty_reason_is_refused_and_the_step_goes_on_as_it_would(string reason)
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Refusing(reason, Passing)))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        var refused = Assert.Single(repo.Events("t").OfType<ToolCallRefused>());
        Assert.Equal(("implement", "cannot_do"), (refused.StepId, refused.Tool));
        Assert.Contains("Give the reason", refused.Reason);
        Assert.True(Finished(repo, "t", "implement").Succeeded);
        Assert.False(Finished(repo, "t", "implement").Blocked);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_call_with_no_reason_at_all_is_refused()
    {
        using var repo = new SimulatedTestRepo();
        var attempt = Passing with { ToolCalls = [new FakeToolCall { Tool = "cannot_do" }] };

        await repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        Assert.Single(repo.Events("t").OfType<ToolCallRefused>());
        Assert.False(Finished(repo, "t", "implement").Blocked);
    }

    [Fact]
    public async Task A_reason_over_the_longest_is_refused_and_the_step_goes_on_as_it_would()
    {
        using var repo = new SimulatedTestRepo();

        var result = await repo.DriverWithChecks(new FakeProvider(Script(Refusing(new string('r', 2001), Passing)))).StartAsync(Direct, new TaskOptions { TaskId = "t" });

        var refused = Assert.Single(repo.Events("t").OfType<ToolCallRefused>());
        Assert.Contains("2000", refused.Reason);
        Assert.False(Finished(repo, "t", "implement").Blocked);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Fact]
    public async Task A_verify_step_that_calls_it_is_refused_and_still_gives_its_verdict()
    {
        using var repo = new SimulatedTestRepo();
        var script = Script(Passing);
        script.Steps["review"] = [new FakeAttempt { ToolCalls = [Cannot("not my kind of work")] }];

        var result = await repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Reviewed, new TaskOptions { TaskId = "t" });

        var refused = Assert.Single(repo.Events("t").OfType<ToolCallRefused>());
        Assert.Equal(("review", "cannot_do"), (refused.StepId, refused.Tool));
        Assert.Contains("verdict", refused.Reason);
        Assert.True(Finished(repo, "t", "review").Succeeded);
        Assert.False(Finished(repo, "t", "review").Blocked);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }
}
