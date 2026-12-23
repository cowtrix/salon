using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A task that builds steps of a plan that is not approved: it runs as any task does, and ticks them itself.</summary>
public class PlanBuildingTests
{
    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address Three = new("TST", "PL", 3);

    private const string Document = "docs/salon/plans/TST-PL-3-a-plan.md";
    private const string Text = "# A plan\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n  - [x] [[b.1]] Half.\n  - [ ] [[b.2]] The rest.\n- [ ] [[c]] Three.\n- [ ] [[e]] {human} Decide.\n- [ ] [[d]] {gate} Land.\n";

    private static SimulatedTestRepo Written()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.Commit("A plan");
        return repo;
    }

    private static Task<TaskResult> Start(SimulatedTestRepo repo, string id, FakeAttempt attempt, params string[] builds) =>
        repo.DriverWithChecks(new FakeProvider(Script(attempt))).StartAsync(Direct, new TaskOptions { TaskId = id, Builds = builds });

    private static Salon.SourceControl.IRepository Open(SimulatedTestRepo repo) => SourceRepositories.Open(repo.Source, repo.Root);

    /// <summary>The tasks of a repository whose git is simulated.</summary>
    private static TaskArchive Archive(SimulatedTestRepo repo)
    {
        TaskArchive archive = new(repo.Root, repo.Source);
        return archive;
    }

    private static FakeToolCall Tick(string step) => new() { Tool = PlanStepTool.Tool, Select = [PlanStepTool.Tick, step, ""] };

    [Fact]
    public void The_steps_a_task_builds_are_read_against_the_plans_document_as_committed()
    {
        using var repo = Written();

        Assert.Equal(["TST-PL-3c", "TST-PL-3b.2"], PlanTasks.ForBuilding(Open(repo), ["tst-pl-3c", "TST-PL-3b.2", "TST-PL-3c"], "TST", repo.Head(), Archive(repo)));
    }

    [Theory]
    [InlineData("TST-PL-3a", "TST-PL-3a is done already.")]
    [InlineData("TST-PL-3b", "TST-PL-3b is split into parts, and a task is for its parts.")]
    [InlineData("TST-PL-3e", "TST-PL-3e is the person's to do.")]
    [InlineData("TST-PL-3d", "TST-PL-3d is a gate, which no task does.")]
    [InlineData("TST-PL-3z", "TST-PL-3z is not a step of TST-PL-3.")]
    [InlineData("TST-PL-4a", "There is not one document of plan TST-PL-4 in docs/salon/plans as committed.")]
    [InlineData("b", "'b' is not a step of a plan.")]
    public void A_step_a_task_may_not_build_is_refused_and_said(string given, string said)
    {
        using var repo = Written();

        var refused = Assert.Throws<SalonSetupException>(() => PlanTasks.ForBuilding(Open(repo), [given], "TST", repo.Head(), Archive(repo)));

        Assert.StartsWith(said, refused.Message);
    }

    [Fact]
    public void A_plan_written_but_not_committed_has_no_steps_to_build()
    {
        using var repo = Written();
        repo.Write("docs/salon/plans/TST-PL-4-other.md", "- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");

        Assert.Contains("There is not one document of plan TST-PL-4", Assert.Throws<SalonSetupException>(() => PlanTasks.ForBuilding(Open(repo), ["TST-PL-4a"], "TST", repo.Head(), Archive(repo))).Message);
    }

    [Fact]
    public void A_finished_plan_has_no_steps_to_build()
    {
        using var repo = Written();
        repo.Write("docs/salon/plans/done/TST-PL-4-by-hand.md", "- [ ] [[a]] {gate} Land.\n");
        repo.Commit("A finished plan");

        var refused = Assert.Throws<SalonSetupException>(() => PlanTasks.ForBuilding(Open(repo), ["TST-PL-4a"], "TST", repo.Head(), Archive(repo)));

        Assert.StartsWith("Plan TST-PL-4 is finished", refused.Message);
    }

    [Fact]
    public void A_declined_plan_has_no_steps_to_build()
    {
        using var repo = Written();
        repo.Write("docs/salon/plans/declined/TST-PL-4-turned-down.md", "- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");
        repo.Commit("A declined plan");
        var head = repo.Head();

        var refused = Assert.Throws<SalonSetupException>(() => PlanTasks.ForBuilding(Open(repo), ["TST-PL-4a"], "TST", head, Archive(repo)));

        Assert.Equal("Plan TST-PL-4 was declined, and no task builds or rewrites a declined plan.", refused.Message);
        Assert.Equal(head, repo.Head());
    }

    [Fact]
    public void Steps_of_an_approved_plan_are_not_built_apart_from_it()
    {
        using var repo = Written();
        PlanApprovals.Approve(repo.Root, repo.Source, Three, 1000, ["src/**"], TimeProvider.System);

        var refused = Assert.Throws<SalonSetupException>(() => PlanTasks.ForBuilding(Open(repo), ["TST-PL-3c"], "TST", repo.Head(), Archive(repo)));

        Assert.StartsWith("Plan TST-PL-3 is approved.", refused.Message);
    }

    [Fact]
    public async Task A_task_that_builds_steps_runs_as_a_task_of_no_plan_and_ticks_them_with_the_tool()
    {
        using var repo = Written();
        var head = repo.Head();

        var provider = new FakeProvider(Script(new FakeAttempt { Files = { ["src/ok.txt"] = "pass" }, ToolCalls = [Tick("c")] }));

        var result = await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions { TaskId = "t", Builds = ["TST-PL-3c"] });

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var started = Assert.IsType<TaskStarted>(repo.Events("t")[0]);
        Assert.Equal([head], repo.Parents(started.BaseCommit!));
        Assert.Equal((null, null), (started.Plan, started.Territory));
        Assert.Equal(["TST-PL-3c"], started.Steps);
        var finished = Assert.Single(repo.Events("t").OfType<ToolCallFinished>());
        Assert.Equal((0, "Step c is ticked, by TST-TK-1."), (finished.ExitCode, finished.Output));
        Assert.Equal(Text.Replace("- [ ] [[c]]", "- [x] [[c]] {by TST-TK-1}"), repo.Show("tst/tk-1", Document) + "\n");
        Assert.Empty(repo.Events("t").OfType<ScopeViolation>());
        Assert.Contains(Texts.Fill("step-place-builds", new Dictionary<string, string> { ["steps"] = "step `TST-PL-3c`", ["plan"] = "TST-PL-3" }).TrimEnd(), provider.Requests[0].Prompt);
    }

    [Fact]
    public async Task A_task_is_told_the_files_its_step_lists_and_its_result_names_a_changed_file_that_is_not_listed()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text.Replace("- [ ] [[c]] Three.", "- [ ] [[c]] Three.\n  - Files: src/ok.txt, src/lib/**"));
        repo.Commit("A plan that lists files");
        var provider = new FakeProvider(Script(new FakeAttempt { Files = { ["src/ok.txt"] = "pass", ["src/lib/deep/a.txt"] = "listed", ["src/extra.txt"] = "not listed" } }));

        await repo.DriverWithChecks(provider).StartAsync(Direct, new TaskOptions { TaskId = "t", Builds = ["TST-PL-3c"] });

        Assert.Contains("`src/ok.txt`, `src/lib/**`", provider.Requests[0].Prompt);
        var finished = repo.Events("t").OfType<StepFinished>().Single(f => f.StepId == "implement");
        Assert.Equal(["src/extra.txt", "src/lib/deep/a.txt", "src/ok.txt"], finished.Files);
        Assert.Contains("src/extra.txt", finished.Result);
        Assert.DoesNotContain("src/ok.txt", finished.Result);
        Assert.DoesNotContain("deep", finished.Result);
    }

    [Fact]
    public async Task A_task_that_builds_a_step_with_no_files_item_is_reported_nothing()
    {
        using var repo = Written();

        await Start(repo, "t", new FakeAttempt { Files = { ["src/ok.txt"] = "pass" } }, "TST-PL-3c");

        Assert.DoesNotContain("does not list", repo.Events("t").OfType<StepFinished>().Single(f => f.StepId == "implement").Result);
    }

    [Fact]
    public async Task A_task_that_builds_steps_keeps_no_other_change_to_the_plan()
    {
        using var repo = Written();

        var result = await Start(repo, "t", new FakeAttempt { Files = { ["src/ok.txt"] = "pass", [Document] = Text.Replace("Three.", "Three, reworded.") } }, "TST-PL-3c");

        Assert.NotEqual(TaskOutcome.AwaitingGate, result.Outcome);
        Assert.Contains(Document, Assert.Single(repo.Events("t").OfType<ScopeViolation>()).Paths);
    }

    [Fact]
    public async Task A_step_another_unfinished_task_builds_is_refused_and_so_is_a_part_of_it_or_its_step()
    {
        using var repo = Written();
        Assert.Equal(TaskOutcome.AwaitingGate, (await Start(repo, "t", Passing, "TST-PL-3b.2")).Outcome);

        var again = await Assert.ThrowsAsync<SalonSetupException>(() => Start(repo, "u", Passing, "TST-PL-3b.2"));
        var whole = PlanTasks.Building(Archive(repo), ["TST-PL-3b"]);

        Assert.Equal("TST-PL-3b.2 is being built by TST-TK-1.", again.Message);
        Assert.Equal("TST-PL-3b.2 is being built by TST-TK-1.", whole);
        Assert.Null(PlanTasks.Building(Archive(repo), ["TST-PL-3c", "TST-PL-3bc"]));
        Assert.Equal(TaskOutcome.AwaitingGate, (await Start(repo, "v", Passing, "TST-PL-3c")).Outcome);
    }

    [Fact]
    public async Task A_task_that_builds_a_step_in_part_splits_it_and_ticks_the_part_it_built()
    {
        using var repo = Written();
        var split = new FakeToolCall { Tool = PlanStepTool.Tool, Select = [PlanStepTool.Split, "c", """[{ "text": "Built.", "built": true }, { "text": "Left." }]"""] };

        var result = await Start(repo, "t", new FakeAttempt { Files = { ["src/ok.txt"] = "pass" }, ToolCalls = [split] }, "TST-PL-3c");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var plan = Plans.Read(Three, repo.Show("tst/tk-1", Document));
        Assert.Empty(Plans.Check(plan));
        Assert.Equal([("c.1", true), ("c.2", false)], plan.PartsOf("c").Select(p => (p.Letter, p.Ticked)));
        Assert.Empty(repo.Events("t").OfType<ScopeViolation>());
    }

    [Fact]
    public async Task A_task_is_for_steps_of_an_approved_plan_or_builds_those_of_one_not_approved_and_not_both()
    {
        using var repo = Written();

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"], Builds = ["TST-PL-3c"] }));

        Assert.Contains("not both", refused.Message);
    }
}
