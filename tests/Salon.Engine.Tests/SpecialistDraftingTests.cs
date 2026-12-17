using Salon.Core;
using Salon.Engine;
using Salon.Providers.Fake;

namespace Salon.Engine.Tests;

public sealed class SpecialistDraftingTests
{
    private const string Writer = "docs/salon/specialists/writer.json";
    private const string Other = "docs/salon/specialists/other.json";

    private static readonly SalonConfig Config = SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
    };

    private static string Definition(string name = "writer", string goal = "Keep the code.", string workflow = "direct") =>
        $$"""
        { "name": "{{name}}", "parent": "desk", "goal": "{{goal}}", "progress": "Tests pass.", "territory": "code", "workflows": ["{{workflow}}"], "cap": 800 }
        """;

    private static FakeAttempt Writes(params (string Path, string Text)[] files) => new() { Files = files.ToDictionary(f => f.Path, f => f.Text) };

    private static Driver Drafter(SimulatedTestRepo repo, List<FakeAttempt> write, List<FakeAttempt>? review = null) =>
        repo.Driver(new FakeProvider(new FakeScript { Steps = { ["write"] = write, ["review"] = review ?? [new FakeAttempt()] } }));

    private static Task<TaskResult> Draft(Driver driver) =>
        driver.StartAsync(Templates.Load(SpecialistDrafting.Workflow), new TaskOptions { TaskId = "t", Description = "Draft the writer.", DispatchedBy = Desk.Dispatcher });

    [Fact]
    public async Task An_approved_draft_lands_the_definition_as_the_Desks_request_and_starts_nothing()
    {
        using var repo = new SimulatedTestRepo(Config);
        var driver = Drafter(repo, [Writes((Writer, Definition()))]);

        var drafted = await Draft(driver);
        Assert.Equal(TaskOutcome.AwaitingGate, drafted.Outcome);
        Assert.False(repo.BranchHas("main", Writer));

        await driver.DecideAsync("t", approve: true);

        Assert.True(repo.BranchHas("main", Writer));
        Assert.Equal(Desk.Dispatcher, repo.Events("t").OfType<TaskStarted>().Single().DispatchedBy);
        Assert.Single(Directory.GetDirectories(repo.TasksDirectory));
    }

    [Fact]
    public async Task A_draft_whose_name_differs_from_its_files_only_in_case_lands()
    {
        using var repo = new SimulatedTestRepo(Config);
        var driver = Drafter(repo, [Writes((Writer, Definition(name: "Writer")))]);

        await Draft(driver);
        await driver.DecideAsync("t", approve: true);

        Assert.True(repo.BranchHas("main", Writer));
    }

    [Fact]
    public async Task A_draft_is_revised_after_a_failed_review_and_after_being_sent_back()
    {
        using var repo = new SimulatedTestRepo(Config);
        var driver = Drafter(
            repo,
            [Writes((Writer, Definition(goal: "One."))), Writes((Writer, Definition(goal: "Two."))), Writes((Writer, Definition(goal: "Three.")))],
            [new FakeAttempt { Succeeded = false }, new FakeAttempt()]);

        await Draft(driver);
        var again = await driver.SendBackAsync("t", "Say more.");
        Assert.Equal(TaskOutcome.AwaitingGate, again.Outcome);
        await driver.DecideAsync("t", approve: true);

        Assert.Contains("Three.", repo.Show("main", Writer));
    }

    [Fact]
    public async Task A_draft_of_two_definitions_keeps_neither()
    {
        using var repo = new SimulatedTestRepo(Config);

        await Draft(Drafter(repo, [Writes((Writer, Definition()), (Other, Definition("other")))]));

        Assert.Contains(repo.Events("t").OfType<ScopeViolation>(), v => v.Paths.Contains(Other));
        Assert.False(repo.BranchHas(repo.Branch("t"), Other));
    }

    [Fact]
    public async Task A_second_definition_written_at_a_revision_is_refused()
    {
        using var repo = new SimulatedTestRepo(Config);

        await Draft(Drafter(
            repo,
            [Writes((Writer, Definition())), Writes((Other, Definition("other")))],
            [new FakeAttempt { Succeeded = false }, new FakeAttempt()]));

        Assert.Contains(repo.Events("t").OfType<ScopeViolation>(), v => v.Paths.Contains(Other));
        Assert.False(repo.BranchHas(repo.Branch("t"), Other));
    }

    [Fact]
    public async Task A_workflow_of_any_other_shape_may_not_be_given_the_definitions_to_write()
    {
        using var repo = new SimulatedTestRepo(Config);
        var drafting = Templates.Load(SpecialistDrafting.Workflow);
        var ordinary = drafting with { Id = "ordinary" };

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Drafter(repo, []).StartAsync(ordinary, new TaskOptions { TaskId = "t" }));

        Assert.Contains(refused.Violations, v => v.Code == Validator.ScopeOverlapsProtectedPath);
        Assert.NotEmpty(Validator.Validate(drafting, inPlan: true));
    }

    [Fact]
    public async Task A_plans_task_cannot_write_a_definition_its_territory_covers()
    {
        // Recorded as approved, as a plan approved before the definitions were protected is.
        const string Document = "docs/salon/plans/TST-PL-1-team.md";
        const string Text = "Territory: src/**, docs/salon/specialists/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";
        var plan = new Address("TST", "PL", 1);
        using var repo = new SimulatedTestRepo(Config);
        repo.ConfigureUserName("test");
        repo.Write(Document, Text);
        repo.Commit("plan");
        repo.CreateBranch(plan.Branch);
        new PlanLog(repo.Root, plan).Append(TimeProvider.System, _ => new PlanApproved
        {
            Plan = plan.ToString(),
            Branch = plan.Branch,
            Document = Document,
            Base = repo.Head(),
            Into = repo.CheckedOutBranch()!,
            Steps = [.. Plans.Read(plan, Text).Steps.Select(ApprovedStep.Of)],
            Budget = 100_000,
            Territory = ["src/**", "docs/salon/specialists/**"],
        });
        var provider = new FakeProvider(SimulatedTestRepo.Script(Writes((Writer, Definition()))));

        await repo.DriverWithChecks(provider).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        Assert.Contains(repo.Events("t").OfType<ScopeViolation>(), v => v.Paths.Contains(Writer));
        Assert.False(repo.BranchHas(repo.Branch("t"), Writer));
    }

    [Fact]
    public async Task A_grant_narrowed_after_drafting_is_refused_at_landing_and_leaves_the_gate_open()
    {
        using var repo = new SimulatedTestRepo(Config);
        var driver = Drafter(repo, [Writes((Writer, Definition()))]);
        await Draft(driver);
        repo.WriteConfig(SimulatedTestRepo.DefaultConfig);
        repo.Commit("narrow the scopes");

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync("t", approve: true));

        Assert.Contains("'code' is not a scope", refused.Message);
        Assert.Empty(repo.Events("t").OfType<GateDecided>());
        Assert.False(repo.BranchHas("main", Writer));
    }

    [Fact]
    public async Task The_drafting_workflow_cannot_be_granted_to_a_Specialist()
    {
        using var repo = new SimulatedTestRepo(Config);
        var driver = Drafter(repo, [Writes((Writer, Definition(workflow: SpecialistDrafting.Workflow)))]);
        await Draft(driver);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => driver.DecideAsync("t", approve: true));

        Assert.Contains("is not granted to a Specialist", refused.Message);
    }

    [Fact]
    public async Task The_Desk_starts_a_draft_without_asking_and_the_records_show_it()
    {
        using var desk = new DeskFixture();
        var asked = new List<string>();
        var room = TestEngine.DeskRoom(desk.Data, DeskFixture.Key, desk.Repo.Root, ["direct", SpecialistDrafting.Workflow], "model-a", desk.Repo.Source, startDraft: (description, _) =>
        {
            asked.Add(description);
            return Task.FromResult<(string?, string)>(("t", ""));
        });
        var tools = room.Tools(desk.Host);

        await tools.CallAsync(Desk.ProposeTask, DeskFixture.Propose(workflow: "direct"), CancellationToken.None);
        var budgeted = await tools.CallAsync(Desk.ProposeTask, DeskFixture.Propose(workflow: SpecialistDrafting.Workflow, budget: "5000000"), CancellationToken.None);
        await tools.CallAsync(Desk.ProposeTask, DeskFixture.Propose(description: "Draft the writer.", workflow: SpecialistDrafting.Workflow), CancellationToken.None);

        Assert.True(budgeted.Refused);
        Assert.Equal(["Draft the writer."], asked);
        var proposals = ConversationHost.Read(room.Settings.Directory).Proposals;
        Assert.Equal([true, false], proposals.Select(p => p.Open));
        Assert.Equal("t", proposals[1].Decided!.TaskId);
    }

    [Fact]
    public async Task A_draft_that_cannot_be_started_is_left_for_the_person()
    {
        using var desk = new DeskFixture();
        var room = TestEngine.DeskRoom(desk.Data, DeskFixture.Key, desk.Repo.Root, [SpecialistDrafting.Workflow], "model-a", desk.Repo.Source,
            startDraft: (_, _) => Task.FromResult<(string?, string)>((null, "The limit is reached.")));

        var said = await room.Tools(desk.Host).CallAsync(Desk.ProposeTask, DeskFixture.Propose(workflow: SpecialistDrafting.Workflow), CancellationToken.None);

        Assert.Contains("The limit is reached.", said.Text);
        Assert.True(Assert.Single(ConversationHost.Read(room.Settings.Directory).Proposals).Open);
    }
}
