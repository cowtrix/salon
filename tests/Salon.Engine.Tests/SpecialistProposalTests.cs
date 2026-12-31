using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;

namespace Salon.Engine.Tests;

/// <summary>A task of the plan workflow that a Specialist proposes, and how the person's decision reaches it.</summary>
public sealed class SpecialistProposalTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**"] } },
    });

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

    private Task<ToolCallResult> Propose(string workflow = "") =>
        Room().Tools(TestEngine.Conversations()).CallAsync(SpecialistAgent.ProposePlan, ["Move the concepts", "Move every concept document to the new index.", "Eight concepts need one plan.", workflow, ""], CancellationToken.None);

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
        Assert.False(State.Asked);
    }

    private static SalonConfig Models(string reviewer) => SalonJson.ParseConfig($$"""
        {
          "prefix": "TST", "provider": "one",
          "models": { "ordinary": "usual", "fable": "reviewer" },
          "roleModels": { "plan": "ordinary", "review-plan": "{{reviewer}}" }
        }
        """);

    private Task<ToolCallResult> ProposeWith(SalonConfig config) =>
        TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source, config: config).Tools(TestEngine.Conversations())
            .CallAsync(SpecialistAgent.ProposePlan, ["Move the concepts", "Move every concept document.", "", "", ""], CancellationToken.None);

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

    [Fact]
    public async Task A_proposal_of_another_workflow_is_refused_and_recorded_nowhere()
    {
        var refused = await Propose("docs");

        Assert.True(refused.Refused);
        Assert.Contains("plan", refused.Text, StringComparison.Ordinal);
        Assert.Empty(State.Proposals);
    }

    [Fact]
    public async Task An_approved_proposal_starts_the_plan_task_with_the_line_and_the_specialist_is_told()
    {
        await Propose();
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
