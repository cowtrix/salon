using System.Text.Json;
using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>A task that a Specialist proposes, and how the person's decision reaches it.</summary>
public sealed class SpecialistProposalTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";
    private const string Plans = "docs/salon/plans/**";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig>
        {
            ["concepts"] = new() { Paths = ["notes/concepts/**"] },
            ["code"] = new() { Paths = ["src/**", "tests/**"] },
        },
    });

    private const string Steps = """
        { "steps": [
          { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
          { "id": "check", "step": "check" },
          { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
          { "id": "approve", "step": "approve" } ] }
        """;

    private readonly TempFolder _data = new();
    private readonly TempFolder _sessions = new();
    private readonly FakeProvider _provider;

    public SpecialistProposalTests()
    {
        _provider = new(new FakeScript { Sessions = _sessions.Path });
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs"], "cap": 800 }
            """);
        _repo.Commit("define");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Activate(repository, Name, activations.Look(repository, Name).Difference!).Refusal);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
        _sessions.Dispose();
    }

    private SpecialistRoom Room() => TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source);

    private BoardPosts Posts => new(_data.Path, _repo.Source, TimeProvider.System);

    private ConversationState State => ConversationHost.Read(Room().Settings.Directory);

    private static string[] Select(string workflow = "", string writes = Plans) =>
        DeskFixture.Propose("Move the concepts", "Move every concept document to the new index.", workflow, null, "Eight concepts need one plan.", writes);

    private static string[] Ordinary => DeskFixture.Propose("Mend the index", "Mend the index.", "direct", "5000", "It is broken.", "src/index.cs");

    private Task<ToolCallResult> Call(string[] select, SalonConfig? config = null, IReadOnlyList<string>? workflows = null) =>
        TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, config: config, workflows: workflows).Tools(TestEngine.Conversations())
            .CallAsync(Desk.ProposeTask, select, CancellationToken.None);

    private Task<ToolCallResult> Propose(string workflow = "", string writes = Plans) => Call(Select(workflow, writes));

    private List<TaskEvent> Log => new EventStore(Path.Combine(Room().Settings.Directory, ConversationHost.LogFile)).ReadAll().ToList();

    private async Task<string> Told()
    {
        Assert.True(await Room().RunTurnAsync(TestEngine.Conversations(_provider)));
        return _provider.Turns[^1].Message;
    }

    private static Task<ProposalStarted> Started(string description, TaskProposed asked, List<(string Description, string Workflow)> starts)
    {
        starts.Add((description, asked.Workflow));
        return Task.FromResult(new ProposalStarted(true, "", "20261217-0001-plan", "SAL-TK-9"));
    }

    [Fact]
    public async Task A_plan_is_proposed_to_the_person_with_the_specialists_line_and_starts_nothing()
    {
        var proposed = await Propose();

        Assert.False(proposed.Refused, proposed.Text);
        var proposal = Assert.Single(State.Proposals);
        Assert.True(proposal.Open);
        Assert.Equal("plan", proposal.Asked.Workflow);
        Assert.True(SpecialistAgent.Holds(proposal.Asked.Description, Name));
        Assert.Equal([Plans], proposal.Asked.Writes);
        Assert.False(State.Asked);
    }

    [Fact]
    public async Task A_task_of_a_workflow_outside_the_grant_is_proposed_as_asked_without_the_plans_line()
    {
        var proposed = await Call(Ordinary);

        Assert.False(proposed.Refused, proposed.Text);
        var asked = Assert.Single(State.Proposals).Asked;
        Assert.Equal(("direct", "Mend the index.", 5000L), (asked.Workflow, asked.Description, asked.Budget));
        Assert.Equal(["src/index.cs"], asked.Writes);
    }

    [Theory]
    [InlineData(null, "Mend the index.")]
    [InlineData("Mend only the first entry.", "Mend only the first entry.")]
    public async Task An_approved_task_starts_in_the_workflow_shown_without_the_plans_line(string? edit, string brief)
    {
        await Call(Ordinary);
        List<(string Description, string Workflow)> starts = [];

        var (done, message) = await ProposalAnswers.DecideAsync(TestEngine.Conversations(), Room().Settings, Name, State.Proposals[0].Asked.Id, approve: true, edit, (d, a) => Started(d, a, starts), Posts);

        Assert.True(done, message);
        Assert.Equal([(brief, "direct")], starts);
    }

    private Task<ToolCallResult> Assemble(string steps, string workflow = "", string writes = "src/index.cs") =>
        Call(DeskFixture.Propose("Mend the index", "Mend the index.", workflow, null, "No workflow fits.", writes, document: steps), ConfigLoader.Load(_repo.Root));

    [Fact]
    public async Task A_task_with_a_workflow_assembled_for_it_is_proposed_with_its_bound_steps()
    {
        var proposed = await Assemble(Steps);

        Assert.False(proposed.Refused, proposed.Text);
        var asked = Assert.Single(State.Proposals).Asked;
        Assert.Equal(("TST-PR-1", Assembly.Id, "Mend the index."), (asked.Id, asked.Workflow, asked.Description));
        var implement = asked.Assembled!.FindStep("implement")!;
        Assert.Equal(["src/**", "tests/**"], implement.WriteScope);
        Assert.Equal("model-b", implement.Assignment!.Id);
    }

    [Theory]
    [InlineData("""{ "steps": [ { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] } ] }""", "", "cannot be run")]
    [InlineData("""{ "steps": [ { "id": "implement", "step": "implement", "model": "strong", "territories": ["pages"] } ] }""", "", "'pages'")]
    [InlineData(Steps, "direct", "not both")]
    public async Task Steps_that_make_no_workflow_record_no_proposal_and_spend_no_address(string steps, string workflow, string why)
    {
        var refused = await Assemble(steps, workflow);

        Assert.True(refused.Refused);
        Assert.Contains(why, refused.Text, StringComparison.Ordinal);
        Assert.Empty(State.Proposals);
        Assert.Contains("TST-PR-1", (await Propose()).Text, StringComparison.Ordinal);
    }

    private const string GateToDesk = """
        { "steps": [
          { "id": "implement", "step": "implement", "model": "strong", "territories": ["code"] },
          { "id": "look-over", "step": "approve", "goesTo": "desk" },
          { "id": "check", "step": "check" },
          { "id": "review", "step": "review", "model": "verifier", "verifies": ["implement"] },
          { "id": "approve", "step": "approve" } ] }
        """;

    [Fact]
    public async Task Assembled_steps_with_a_gate_for_the_Desk_are_refused_and_taken_without_it()
    {
        var refused = await Assemble(GateToDesk);

        Assert.True(refused.Refused, refused.Text);
        Assert.Contains("`look-over`", refused.Text, StringComparison.Ordinal);
        Assert.Contains("Leave `goesTo` out", refused.Text, StringComparison.Ordinal);
        Assert.Empty(State.Proposals);

        var taken = await Assemble(GateToDesk.Replace(", \"goesTo\": \"desk\"", "", StringComparison.Ordinal));

        Assert.False(taken.Refused, taken.Text);
        // The refusal spent no address.
        Assert.Equal("TST-PR-1", Assert.Single(State.Proposals).Asked.Id);
    }

    [Fact]
    public async Task A_named_workflow_with_a_gate_for_the_Desk_is_refused_and_spends_no_address()
    {
        var reviewed = Templates.Load("reviewed");
        _repo.Write("docs/salon/workflows/desk-looks.json", SalonJson.Serialize(reviewed with
        {
            Id = "desk-looks",
            Steps = [reviewed.Steps[0], new Step { Id = "look-over", Kind = StepKind.HumanGate, GoesTo = GateTo.Desk }, .. reviewed.Steps.Skip(1)],
        }));
        _repo.Commit("workflow");

        var refused = await Call(Select("desk-looks.json", "src/index.cs"), ConfigLoader.Load(_repo.Root), [.. Templates.Names, "desk-looks.json"]);

        Assert.True(refused.Refused, refused.Text);
        Assert.Contains("`look-over`", refused.Text, StringComparison.Ordinal);
        Assert.Contains("Choose another workflow", refused.Text, StringComparison.Ordinal);
        Assert.Empty(State.Proposals);
        Assert.Contains("TST-PR-1", (await Propose()).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_path_that_no_territory_of_the_steps_covers_is_refused()
    {
        var refused = await Assemble(Steps, writes: "notes/index.md");

        Assert.True(refused.Refused);
        Assert.Equal(["notes/index.md"], Assert.Single(Log.OfType<ProposalRefused>()).Outside);
        Assert.Empty(State.Proposals);
    }

    [Fact]
    public void The_standing_text_gives_the_workflows_and_territories_and_promises_no_turn_at_a_gate()
    {
        var standing = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, config: ConfigLoader.Load(_repo.Root)).Settings.Standing;

        Assert.Contains("`direct` (writes", standing, StringComparison.Ordinal);
        Assert.Contains("`reviewed` (writes", standing, StringComparison.Ordinal);
        Assert.Contains("`code` (`src/**`, `tests/**`)", standing, StringComparison.Ordinal);
        Assert.DoesNotContain("you get a turn when the task arrives", standing, StringComparison.Ordinal);
    }

    /// <summary>Every argument of the tool but those a Specialist may give, so that one added later is refused it or is named here.</summary>
    public static TheoryData<string> DesksAlone()
    {
        string[] allowed =
        [
            nameof(ProposalArguments.Name), nameof(ProposalArguments.Description), nameof(ProposalArguments.Workflow), nameof(ProposalArguments.Budget),
            nameof(ProposalArguments.Why), nameof(ProposalArguments.Writes), nameof(ProposalArguments.Steps), nameof(ProposalArguments.Loops),
        ];
        var data = new TheoryData<string>();
        foreach (var field in typeof(ProposalArguments).GetProperties().Select(p => p.Name).Except(allowed))
        {
            data.Add(field);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(DesksAlone))]
    public async Task What_only_the_Desk_may_give_is_refused_by_name_and_records_nothing(string field)
    {
        var asked = ProposalArguments.Read(Ordinary)!;
        typeof(ProposalArguments).GetProperty(field)!.SetValue(asked, "TST-PL-1");

        var refused = await Call([asked.ToJson()]);

        Assert.True(refused.Refused);
        Assert.Contains($"`{JsonNamingPolicy.CamelCase.ConvertName(field)}`", refused.Text, StringComparison.Ordinal);
        Assert.Empty(State.Proposals);
        // No address was spent on it.
        Assert.Contains("TST-PR-1", (await Propose()).Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_workflow_the_repository_lacks_is_refused_with_the_ones_there_are()
    {
        var refused = await Propose("grand");

        Assert.True(refused.Refused);
        Assert.Contains("'grand'", refused.Text, StringComparison.Ordinal);
        Assert.Contains("direct", refused.Text, StringComparison.Ordinal);
        Assert.Empty(State.Proposals);
    }

    [Theory]
    [InlineData("")]
    [InlineData("**")]
    public async Task A_list_of_paths_left_out_or_badly_given_records_no_proposal(string writes)
    {
        var refused = await Propose(writes: writes);

        Assert.True(refused.Refused);
        Assert.Empty(State.Proposals);
    }

    [Fact]
    public async Task A_path_the_workflow_cannot_write_is_refused_and_recorded_and_spends_no_address()
    {
        var refused = await Propose(writes: "src/fix.cs");

        Assert.True(refused.Refused);
        Assert.Contains("`src/fix.cs` is outside", refused.Text, StringComparison.Ordinal);
        Assert.Equal(["src/fix.cs"], Assert.Single(Log.OfType<ProposalRefused>()).Outside);
        Assert.Empty(State.Proposals);
        Assert.Contains("TST-PR-1", (await Propose()).Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_proposal_recorded_without_a_list_of_paths_is_still_answered(bool approve)
    {
        TestEngine.Conversations().Record(Room().Settings, new TaskProposed { Id = "TST-PR-1", Name = "Old", Description = "Move the concepts.", Workflow = "plan" });
        List<(string Description, string Workflow)> starts = [];

        var (done, message) = await ProposalAnswers.DecideAsync(TestEngine.Conversations(), Room().Settings, Name, "TST-PR-1", approve, null, (d, a) => Started(d, a, starts), Posts);

        Assert.True(done, message);
        Assert.Equal(approve ? 1 : 0, starts.Count);
        var proposal = Assert.Single(State.Proposals);
        Assert.False(proposal.Open);
        Assert.Null(proposal.Asked.Writes);
    }

    private static SalonConfig Models(string reviewer) => SalonJson.ParseConfig($$"""
        {
          "prefix": "TST", "provider": "one",
          "models": { "ordinary": "usual", "fable": "reviewer" },
          "roleModels": { "plan": "ordinary", "review-plan": "{{reviewer}}" }
        }
        """) with { Registered = ConfigLoader.Registered };

    private Task<ToolCallResult> ProposeWith(SalonConfig config) => Call(Select(), config);

    [Fact]
    public async Task A_turn_of_a_codex_specialist_whose_model_is_a_claude_id_is_refused_and_the_message_is_kept()
    {
        var config = SalonJson.ParseConfig("""
            { "prefix": "TST", "provider": "codex", "models": { "strong": "claude-opus-4" }, "roleModels": { "specialist": "strong" } }
            """) with { Registered = ConfigLoader.Registered };
        var room = TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "claude-opus-4", _repo.Source, config: config);
        var host = TestEngine.Conversations(_provider);
        host.Say(room.Settings, ConversationState.Human, "hello");

        await room.RunTurnAsync(host);

        Assert.Empty(_provider.Turns);
        var log = new EventStore(Path.Combine(room.Settings.Directory, ConversationHost.LogFile)).ReadAll();
        Assert.DoesNotContain(log, e => e is TurnStarted);
        var problem = Assert.Single(log.OfType<TurnRefused>()).Problem;
        Assert.Contains("claude-opus-4", problem);
        Assert.Contains("'codex'", problem);
        Assert.Contains("'claude-code'", problem);
        Assert.Equal(["hello"], ConversationHost.Read(room.Settings.Directory).Pending.Select(l => l.Text));
    }

    [Fact]
    public async Task A_proposal_holds_the_bound_models_of_the_plan_workflow_as_the_desks_does()
    {
        var result = await ProposeWith(Models("fable"));

        Assert.False(result.Refused, result.Text);
        var named = Assert.Single(State.Proposals).Asked.Named!;
        Assert.Equal("reviewer", named.FindStep("review")!.Assignment!.Id);
    }

    [Fact]
    public async Task A_proposal_whose_models_the_configuration_refuses_is_not_recorded()
    {
        var result = await ProposeWith(Models("ordinary"));

        Assert.True(result.Refused);
        Assert.Empty(State.Proposals);
    }

    [Theory]
    [InlineData("")]
    [InlineData("plan")]
    public async Task An_approved_proposal_starts_the_plan_task_with_the_line_and_the_specialist_is_told(string workflow)
    {
        await Propose(workflow);
        var id = State.Proposals[0].Asked.Id;
        List<(string Description, string Workflow)> starts = [];

        // The person changes the brief and, in doing so, takes the line out.
        var (done, message) = await ProposalAnswers.DecideAsync(TestEngine.Conversations(), Room().Settings, Name, id, approve: true, "Move only the oldest four.", (d, a) => Started(d, a, starts), Posts);

        Assert.True(done, message);
        var start = Assert.Single(starts);
        Assert.Equal("plan", start.Workflow);
        Assert.StartsWith("Move only the oldest four.", start.Description, StringComparison.Ordinal);
        Assert.True(SpecialistAgent.Holds(start.Description, Name));
        Assert.Equal("20261217-0001-plan", State.Proposals[0].Decided?.TaskId);
        Assert.True(State.Asked);
        // It gives a turn as the person's line, and is shown as the words salon put there.
        var line = Assert.Single(State.Lines, l => l.Text.Contains("approved proposal", StringComparison.Ordinal));
        Assert.Equal((ConversationState.Human, ConversationState.Salon), (line.From, line.WordedBy));
        var told = await Told();
        Assert.Contains($"approved proposal {id}, after changing what it asks", told, StringComparison.Ordinal);
        Assert.Contains("SAL-TK-9", told, StringComparison.Ordinal);
        Assert.False((await ProposalAnswers.DecideAsync(TestEngine.Conversations(), Room().Settings, Name, id, true, null, (d, a) => Started(d, a, starts), Posts)).Done);
        Assert.Single(starts);
    }

    [Fact]
    public async Task A_declined_proposal_starts_nothing_and_the_specialist_is_told_with_the_reason()
    {
        await Propose();
        var id = State.Proposals[0].Asked.Id;
        List<(string Description, string Workflow)> starts = [];

        var (done, message) = await ProposalAnswers.DecideAsync(TestEngine.Conversations(), Room().Settings, Name, id, approve: false, "Not now.", (d, a) => Started(d, a, starts), Posts);

        Assert.True(done, message);
        Assert.Empty(starts);
        Assert.False(State.Proposals[0].Open);
        var told = await Told();
        Assert.Contains($"turned down proposal {id}", told, StringComparison.Ordinal);
        Assert.Contains("Not now.", told, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_claimed_proposal_is_not_turned_down_and_the_approval_recorded_afterwards_stands()
    {
        await Propose();
        var id = State.Proposals[0].Asked.Id;
        Assert.True(ProposalAnswers.ClaimOpen(TestEngine.Conversations(), Room().Settings, id));
        var log = Path.Combine(Room().Settings.Directory, ConversationHost.LogFile);
        var written = File.ReadAllBytes(log);

        var (done, message) = await ProposalAnswers.DecideAsync(TestEngine.Conversations(), Room().Settings, Name, id, approve: false, "Not now.", (d, a) => Started(d, a, []), Posts);

        Assert.False(done);
        Assert.Contains("task is starting", message, StringComparison.Ordinal);
        Assert.Equal(written, File.ReadAllBytes(log));
        TestEngine.Conversations().Record(Room().Settings, new ProposalDecided { Id = id, Approved = true, TaskId = "started" });
        Assert.Equal((true, "started"), (State.Proposals[0].Decided!.Approved, State.Proposals[0].Decided!.TaskId));
    }

    [Fact]
    public async Task A_plan_that_carries_the_line_is_told_to_the_specialist_as_its_own()
    {
        _repo.Write("docs/salon/plans/SAL-PL-3-moving-concepts.md", $"# Moving concepts\n\n{SpecialistAgent.PlanLine} Migration\n");
        _repo.Commit("plan");

        Assert.Contains("docs/salon/plans/SAL-PL-3-moving-concepts.md", Room().Settings.Standing, StringComparison.Ordinal);
    }
}
