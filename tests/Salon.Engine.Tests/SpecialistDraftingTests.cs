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

    [Theory]
    [InlineData(Other)]
    [InlineData("README.md")]
    public async Task A_draft_that_reaches_beyond_its_one_file_keeps_nothing_beyond_it(string beyond)
    {
        using var repo = new SimulatedTestRepo(Config);

        await Draft(Drafter(repo, [Writes((Writer, Definition()), (beyond, Definition("other")))]));

        var events = repo.Events("t");
        Assert.Contains(
            events.OfType<ScopeViolation>().SelectMany(v => v.Paths).Concat(events.OfType<FilesPutBack>().SelectMany(p => p.Paths)),
            path => path == beyond);
        Assert.False(repo.BranchHas("main", Writer));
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
    public async Task An_unrelated_task_cannot_write_a_definition()
    {
        using var repo = new SimulatedTestRepo(Config);
        var provider = new FakeProvider(new FakeScript
        {
            Steps = { ["write"] = [Writes((Writer, Definition()), ("docs/salon/design.md", "design\n"))], ["review"] = [new FakeAttempt()] },
        });

        await repo.Driver(provider).StartAsync(Templates.Load("docs"), new TaskOptions { TaskId = "t", Description = "Write the design." });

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
        var room = TestEngine.DeskRoom(desk.Data, DeskFixture.Key, desk.Repo.Root, ["direct", SpecialistDrafting.Workflow], "model-a", desk.Repo.Source);
        var asked = new List<string>();
        room.StartDraft = (description, _) =>
        {
            asked.Add(description);
            return Task.FromResult<(string?, string)>(("t", ""));
        };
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
        var room = TestEngine.DeskRoom(desk.Data, DeskFixture.Key, desk.Repo.Root, [SpecialistDrafting.Workflow], "model-a", desk.Repo.Source);
        room.StartDraft = (_, _) => Task.FromResult<(string?, string)>((null, "The limit is reached."));

        var said = await room.Tools(desk.Host).CallAsync(Desk.ProposeTask, DeskFixture.Propose(workflow: SpecialistDrafting.Workflow), CancellationToken.None);

        Assert.Contains("The limit is reached.", said.Text);
        Assert.True(Assert.Single(ConversationHost.Read(room.Settings.Directory).Proposals).Open);
    }
}
