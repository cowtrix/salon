using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary>A task of the plan workflow that rewrites a plan that is not approved, in place, under its address.</summary>
public class PlanRewritingTests
{
    private static readonly Workflow Planning = Templates.Load(Plans.Workflow);
    private static readonly Address Three = new("TST", "PL", 3);

    private const string Document = "docs/salon/plans/TST-PL-3-a-plan.md";
    private const string SecondDocument = "docs/salon/plans/TST-PL-4-another.md";
    private const string Text = "# A plan\n\nTerritory: src/**\n\n## Steps\n\n- [x] [[a]] Done.\n- [ ] [[b]] Two.\n  - [x] [[b.1]] Half.\n  - [ ] [[b.2]] The rest.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n";

    private static readonly string Rewritten = Text.Replace("Three.", "Three, otherwise.").Replace("The rest.", "What is left.");

    private static SimulatedTestRepo Written()
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.Commit("A plan");
        return repo;
    }

    private static SimulatedTestRepo WrittenTwo()
    {
        var repo = Written();
        repo.Write(SecondDocument, Text);
        repo.Commit("Another plan");
        return repo;
    }

    private static FakeProvider Writes(params string[] texts) =>
        new(new FakeScript { Steps = { ["plan"] = [.. texts.Select(text => new FakeAttempt { Files = { [Document] = text } })] } });

    private static FakeProvider WritesBoth(params (string First, string Second)[] attempts) =>
        new(new FakeScript { Steps = { ["plan"] = [.. attempts.Select(a => new FakeAttempt { Files = { [Document] = a.First, [SecondDocument] = a.Second } })] } });

    private static Task<TaskResult> Rewrite(SimulatedTestRepo repo, string id, FakeProvider provider, string plan = "TST-PL-3", Workflow? workflow = null) =>
        repo.DriverWithChecks(provider).StartAsync(workflow ?? Planning, new TaskOptions { TaskId = id, Rewrites = plan });

    private static string Catalogued(SimulatedTestRepo repo)
    {
        var path = Path.Combine(repo.Root, Catalogue.RelativePath);
        return File.Exists(path) ? File.ReadAllText(path) : "";
    }

    private static async Task Refused(SimulatedTestRepo repo, string plan, string said, Workflow? workflow = null)
    {
        var (catalogue, branches) = (Catalogued(repo), repo.SalonBranches());

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Rewrite(repo, "refused", Writes(Rewritten), plan, workflow));

        Assert.StartsWith(said, refused.Message, StringComparison.Ordinal);
        Assert.False(Directory.Exists(Path.Combine(repo.TasksDirectory, "refused")));
        Assert.Equal(branches, repo.SalonBranches());
        Assert.Equal(catalogue, Catalogued(repo));
    }

    [Fact]
    public async Task A_task_that_rewrites_a_plan_takes_its_address_mints_none_and_its_planner_is_told()
    {
        using var repo = Written();
        var provider = Writes(Rewritten);

        var result = await Rewrite(repo, "t", provider, "tst-pl-3");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var started = Assert.IsType<TaskStarted>(repo.Events("t")[0]);
        Assert.Equal(("TST-PL-3", Document), (started.WritesPlan, started.RewrittenDocument));
        Assert.Equal(Document, TaskState.Fold(repo.Events("t")).RewrittenDocument);
        Assert.Equal("TST-PL-3", Driver.ReadTaskInfo(repo.Root, "t", repo.Source).WritesPlan);
        Assert.DoesNotContain("\"PL\"", Catalogued(repo), StringComparison.Ordinal);
        var prompt = provider.Requests.Single(r => r.StepId == "plan").Prompt;
        Assert.Contains("`TST-PL-3`", prompt, StringComparison.Ordinal);
        Assert.Contains($"`{Document}`", prompt, StringComparison.Ordinal);
        Assert.Empty(repo.Events("t").OfType<ScopeViolation>());
        Assert.Equal(Rewritten.Trim(), repo.Show(result.TaskBranch, Document));
    }

    [Fact]
    public async Task The_plan_read_for_approval_of_a_rewrite_is_the_lead_one_and_none_where_the_commit_cannot_be_read()
    {
        using var repo = WrittenTwo();
        // The lead plan stands unchanged, so that it is not found as the plan file the task changed.
        await Rewrite(repo, "t", WritesBoth((Text, Rewritten)), "TST-PL-3, TST-PL-4");
        var view = TaskView.Build("t", Planning, repo.Events("t"));
        var archive = repo.Archive();

        var read = archive.Plan(view.RewrittenDocument, view.WritesPlan, view.BaseCommit!, view.WorkHead!);

        Assert.Equal((Document, Text.Trim()), (read!.Path, read.Text.Trim()));
        Assert.Null(archive.Plan(view.RewrittenDocument, view.WritesPlan, view.BaseCommit!, "0123456789abcdef"));
    }

    [Fact]
    public async Task A_task_that_rewrites_two_plans_takes_no_address_and_names_the_first_as_its_plan()
    {
        using var repo = WrittenTwo();

        var result = await Rewrite(repo, "t", WritesBoth((Rewritten, Rewritten)), "TST-PL-3, tst-pl-4");

        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
        var started = Assert.IsType<TaskStarted>(repo.Events("t")[0]);
        Assert.Equal(("TST-PL-3", Document), (started.WritesPlan, started.RewrittenDocument));
        Assert.Equal([("TST-PL-3", Document), ("TST-PL-4", SecondDocument)], TaskState.Fold(repo.Events("t")).RewrittenPlans.Select(p => (p.Plan, p.Document)));
        Assert.Equal("TST-PL-3", Driver.ReadTaskInfo(repo.Root, "t", repo.Source).WritesPlan);
        Assert.DoesNotContain("\"PL\"", Catalogued(repo), StringComparison.Ordinal);
        Assert.Equal(Rewritten.Trim(), repo.Show(result.TaskBranch, Document));
        Assert.Equal(Rewritten.Trim(), repo.Show(result.TaskBranch, SecondDocument));
    }

    [Fact]
    public async Task A_rewrite_of_two_plans_that_changes_a_ticked_step_of_the_second_goes_back_to_the_planner()
    {
        using var repo = WrittenTwo();

        await Rewrite(repo, "t", WritesBoth((Rewritten, Rewritten.Replace("Done.", "Done over.")), (Rewritten, Rewritten)), "TST-PL-3, TST-PL-4");

        var checks = repo.Events("t").OfType<CheckResult>().ToList();
        Assert.Equal([1, 0], checks.Select(c => c.ExitCode));
        Assert.StartsWith("TST-PL-4: Ticked step a is changed.", checks[0].Output, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("TST-PL-3, TST-PL-9", "There is not one document of plan TST-PL-9 in docs/salon/plans as committed.")]
    [InlineData("TST-PL-3, OTH-PL-4", "This repository has no plan OTH-PL-4.")]
    [InlineData("TST-PL-4, TST-PL-3", "Plan TST-PL-3 is approved, and an approved plan is not rewritten.")]
    public async Task A_batch_with_a_plan_that_may_not_be_rewritten_is_refused_whole_with_its_message(string plans, string said)
    {
        using var repo = WrittenTwo();
        if (said.Contains("approved", StringComparison.Ordinal))
        {
            PlanApprovals.Approve(repo.Root, repo.Source, Three, 1000, ["src/**"], TimeProvider.System);
        }

        await Refused(repo, plans, said);
    }

    [Fact]
    public async Task A_batch_with_a_plan_an_unfinished_task_rewrites_is_refused_whole_and_a_later_task_may_not_take_the_second_plan_alone()
    {
        using var repo = WrittenTwo();
        repo.Write("docs/salon/plans/TST-PL-5-third.md", Text);
        repo.Commit("A third plan");
        Assert.Equal(TaskOutcome.AwaitingGate, (await Rewrite(repo, "t", WritesBoth((Rewritten, Rewritten)), "TST-PL-3, TST-PL-4")).Outcome);

        await Refused(repo, "TST-PL-5, TST-PL-4", "Plan TST-PL-4 is being rewritten by TST-TK-1.");
        await Refused(repo, "TST-PL-4", "Plan TST-PL-4 is being rewritten by TST-TK-1.");
    }

    [Fact]
    public async Task A_rewrite_that_changes_a_ticked_step_is_refused_by_the_check_and_goes_back_to_the_planner()
    {
        using var repo = Written();

        var result = await Rewrite(repo, "t", Writes(Rewritten.Replace("Done.", "Done over."), Rewritten));

        var checks = repo.Events("t").OfType<CheckResult>().ToList();
        Assert.Equal([1, 0], checks.Select(c => c.ExitCode));
        Assert.StartsWith("TST-PL-3: Ticked step a is changed.", checks[0].Output, StringComparison.Ordinal);
        Assert.Equal(TaskOutcome.AwaitingGate, result.Outcome);
    }

    [Theory]
    [InlineData("TST-PL-9", "There is not one document of plan TST-PL-9 in docs/salon/plans as committed.")]
    [InlineData("OTH-PL-3", "This repository has no plan OTH-PL-3.")]
    [InlineData("TST-TK-3", "'TST-TK-3' is not the address of a plan.")]
    [InlineData("a plan", "'a plan' is not the address of a plan.")]
    public async Task What_is_no_plan_of_the_repository_is_not_rewritten_and_nothing_is_left(string plan, string said)
    {
        using var repo = Written();

        await Refused(repo, plan, said);
    }

    [Fact]
    public async Task A_task_of_another_workflow_rewrites_no_plan()
    {
        using var repo = Written();

        await Refused(repo, "TST-PL-3", "A plan is rewritten by a task of the `plan` workflow, and this one runs `direct`.", Templates.Load("direct"));
    }

    [Fact]
    public async Task An_approved_plan_is_not_rewritten()
    {
        using var repo = Written();
        PlanApprovals.Approve(repo.Root, repo.Source, Three, 1000, ["src/**"], TimeProvider.System);

        await Refused(repo, "TST-PL-3", "Plan TST-PL-3 is approved, and an approved plan is not rewritten.");
    }

    [Fact]
    public async Task A_plan_an_unfinished_task_rewrites_is_not_rewritten_by_another()
    {
        using var repo = Written();
        Assert.Equal(TaskOutcome.AwaitingGate, (await Rewrite(repo, "t", Writes(Rewritten))).Outcome);

        await Refused(repo, "TST-PL-3", "Plan TST-PL-3 is being rewritten by TST-TK-1.");
    }

    [Fact]
    public async Task A_plan_an_unfinished_task_writes_is_not_rewritten()
    {
        using var repo = Written();
        await repo.DriverWithChecks(Writes(Rewritten)).StartAsync(Planning, new TaskOptions { TaskId = "t" });
        repo.Write("docs/salon/plans/TST-PL-4-another.md", Text);
        repo.Commit("Another plan");

        await Refused(repo, "TST-PL-4", "Plan TST-PL-4 is being written by TST-TK-1.");
    }

    [Fact]
    public async Task A_plan_an_unfinished_task_builds_a_step_of_is_not_rewritten()
    {
        using var repo = Written();
        await repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Builds = ["TST-PL-3c"] });

        await Refused(repo, "TST-PL-3", "TST-PL-3c is being built by TST-TK-1.");
    }

    [Fact]
    public async Task A_declined_plan_is_not_rewritten_and_nothing_is_left()
    {
        using var repo = Written();
        repo.Write("docs/salon/plans/declined/TST-PL-6-turned-down.md", Text);
        repo.Commit("A declined plan");

        await Refused(repo, "TST-PL-6", "Plan TST-PL-6 was declined, and no task builds or rewrites a declined plan.");
    }

    [Fact]
    public async Task Unfinished_names_the_tasks_that_rewrite_or_build_a_plan_and_not_a_finished_one_or_another_plans()
    {
        using var repo = WrittenTwo();
        var direct = Templates.Load("direct");
        var provider = new FakeProvider(Script(Passing));
        await Rewrite(repo, "rewrites", Writes(Rewritten));
        await repo.DriverWithChecks(provider).StartAsync(direct, new TaskOptions { TaskId = "builds", Builds = ["TST-PL-3c"] });
        await repo.DriverWithChecks(provider).StartAsync(direct, new TaskOptions { TaskId = "given-up", Builds = ["TST-PL-3b.2"] });
        await repo.DriverWithChecks(provider).GiveUpAsync("given-up");
        await repo.DriverWithChecks(provider).StartAsync(direct, new TaskOptions { TaskId = "other", Builds = ["TST-PL-4c"] });

        var names = PlanTasks.Unfinished(repo.Archive(), Three);

        Assert.Equal(["TST-TK-1", "TST-TK-2"], names.Order());
    }

    [Fact]
    public async Task A_desk_proposes_a_rewrite_and_is_refused_where_a_start_would_be()
    {
        using var repo = Written();
        var config = DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } } };
        var data = Path.Combine(Path.GetTempPath(), "salon-tests", "rewrite-" + Guid.NewGuid().ToString("N")[..12]);
        try
        {
            var room = TestEngine.DeskRoom(data, "atlas", repo.Root, ["direct", Plans.Workflow], "model-a", repo.Source, config);
            var tools = room.Tools(TestEngine.Conversations());
            Task<ToolCallResult> Propose(string workflow, string steps, string plan) =>
                tools.CallAsync(Desk.ProposeTask, DeskFixture.Propose("Rewrite it", "Plan it again", workflow, writes: "docs/salon/plans/**", document: steps, rewrites: plan), CancellationToken.None);
            const string Assembled = """{ "steps": [ { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] }, { "id": "check", "step": "check" }, { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] }, { "id": "approve", "step": "approve" } ] }""";

            var other = await Propose("direct", "", "TST-PL-3");
            var assembled = await Propose("", Assembled, "TST-PL-3");
            var none = await Propose(Plans.Workflow, "", "TST-PL-9");
            var text = await Propose(Plans.Workflow, "", "that one");
            var put = await Propose(Plans.Workflow, "", " tst-pl-3 ");

            Assert.Contains("this one runs `direct`.", other.Text, StringComparison.Ordinal);
            Assert.Contains("this one runs `assembled`.", assembled.Text, StringComparison.Ordinal);
            Assert.Contains("There is not one document of plan TST-PL-9", none.Text, StringComparison.Ordinal);
            Assert.Contains("'that one' is not the address of a plan.", text.Text, StringComparison.Ordinal);
            Assert.Equal([true, true, true, true, false], new[] { other, assembled, none, text, put }.Select(r => r.Refused));
            Assert.Equal("TST-PL-3", Assert.Single(ConversationHost.Read(room.Settings.Directory).Proposals).Asked.Rewrites);

            PlanApprovals.Approve(repo.Root, repo.Source, Three, 1000, ["src/**"], TimeProvider.System);
            Assert.Contains("Plan TST-PL-3 is approved", (await Propose(Plans.Workflow, "", "TST-PL-3")).Text, StringComparison.Ordinal);
        }
        finally
        {
            if (Directory.Exists(data))
            {
                Directory.Delete(data, recursive: true);
            }
        }
    }

    private static async Task<(ToolCallResult Result, IReadOnlyList<Proposal> Proposals)> DeskProposes(SimulatedTestRepo repo, string rewrites)
    {
        var data = Path.Combine(Path.GetTempPath(), "salon-tests", "rewrite-" + Guid.NewGuid().ToString("N")[..12]);
        try
        {
            var room = TestEngine.DeskRoom(data, "atlas", repo.Root, [Plans.Workflow], "model-a", sourceControl: repo.Source);

            var result = await room.Tools(TestEngine.Conversations()).CallAsync(Desk.ProposeTask, DeskFixture.Propose("Rewrite them", "Plan them again", Plans.Workflow, writes: "docs/salon/plans/**", rewrites: rewrites), CancellationToken.None);

            return (result, ConversationHost.Read(room.Settings.Directory).Proposals);
        }
        finally
        {
            if (Directory.Exists(data))
            {
                Directory.Delete(data, recursive: true);
            }
        }
    }

    [Fact]
    public async Task A_desk_proposes_two_plans_to_rewrite_as_one_proposal_naming_both_in_order()
    {
        using var repo = WrittenTwo();

        var (result, proposals) = await DeskProposes(repo, "TST-PL-3, tst-pl-4");

        Assert.False(result.Refused, result.Text);
        Assert.Equal("TST-PL-3, TST-PL-4", Assert.Single(proposals).Asked.Rewrites);
    }

    [Fact]
    public async Task A_desk_is_refused_two_plans_where_the_second_is_approved()
    {
        using var repo = WrittenTwo();
        PlanApprovals.Approve(repo.Root, repo.Source, new Address("TST", "PL", 4), 1000, ["src/**"], TimeProvider.System);

        var (result, proposals) = await DeskProposes(repo, "TST-PL-3, TST-PL-4");

        Assert.Equal("Refused: Plan TST-PL-4 is approved, and an approved plan is not rewritten.", result.Text);
        Assert.Empty(proposals);
    }

    [Fact]
    public async Task A_desk_is_refused_two_plans_that_an_unfinished_task_rewrites()
    {
        using var repo = WrittenTwo();
        await Rewrite(repo, "t", WritesBoth((Rewritten, Rewritten)), "TST-PL-3, TST-PL-4");

        var (result, proposals) = await DeskProposes(repo, "TST-PL-3, TST-PL-4");

        Assert.Equal("Refused: Plan TST-PL-3 is being rewritten by TST-TK-1.", result.Text);
        Assert.Empty(proposals);
    }

    [Fact]
    public async Task A_desk_is_refused_two_plans_where_only_the_second_is_being_rewritten()
    {
        using var repo = WrittenTwo();
        repo.Write("docs/salon/plans/TST-PL-5-third.md", Text);
        repo.Commit("A third plan");
        await Rewrite(repo, "t", WritesBoth((Rewritten, Rewritten)), "TST-PL-3, TST-PL-4");

        var (result, proposals) = await DeskProposes(repo, "TST-PL-5, TST-PL-4");

        Assert.Equal("Refused: Plan TST-PL-4 is being rewritten by TST-TK-1.", result.Text);
        Assert.Empty(proposals);
    }

    [Fact]
    public async Task A_desk_is_refused_a_rewrite_of_a_plan_an_unfinished_task_rewrites()
    {
        using var repo = Written();
        await Rewrite(repo, "t", Writes(Rewritten));
        var data = Path.Combine(Path.GetTempPath(), "salon-tests", "rewrite-" + Guid.NewGuid().ToString("N")[..12]);
        try
        {
            var room = TestEngine.DeskRoom(data, "atlas", repo.Root, [Plans.Workflow], "model-a", sourceControl: repo.Source);

            var result = await room.Tools(TestEngine.Conversations()).CallAsync(Desk.ProposeTask, DeskFixture.Propose("Rewrite it", "Plan it again", Plans.Workflow, writes: "docs/salon/plans/**", rewrites: "TST-PL-3"), CancellationToken.None);

            Assert.Equal("Refused: Plan TST-PL-3 is being rewritten by TST-TK-1.", result.Text);
        }
        finally
        {
            if (Directory.Exists(data))
            {
                Directory.Delete(data, recursive: true);
            }
        }
    }
}
