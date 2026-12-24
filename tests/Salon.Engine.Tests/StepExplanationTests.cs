using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class StepExplanationTests : IDisposable
{
    private const string Mine = "docs/salon/workflows/mine.json";
    private const string MyRole = "Write it my way.";

    /// <summary>What bears on writing, which these tests ask nothing of.</summary>
    private static readonly TodaysBounds Unread = new(Policy.BuiltInProtectedPaths, TodaysInput.Build, null);

    private static readonly TodaysToolInputs NoTools = new(null, null, null, Salon.Cli.ProviderRegistrations.Shipped.ForCore);

    private readonly CommandedRepo _commanded = new();

    private SimulatedTestRepo Repo => _commanded.Repo;

    public void Dispose() => _commanded.Dispose();

    [Fact]
    public async Task A_built_in_a_repository_workflow_and_an_assembly_each_keep_what_they_keep_and_report_the_rest_unknown()
    {
        await Start("docs", "built-in");
        WriteMine("own");
        await Start(Mine, "own");
        var config = DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } } };
        Repo.WriteConfig(config);
        var assembled = Assembly.Build(
            """
            { "id": "w", "steps": [
              { "id": "write", "step": "implement", "model": "strong", "territories": ["code"] },
              { "id": "check", "step": "check" },
              { "id": "review", "step": "review", "model": "verifier", "verifies": ["write"] },
              { "id": "approve", "step": "approve" } ] }
            """,
            config,
            Assembly.Id).Workflow!;
        await Repo.DriverWithChecks(new FakeProvider(Script(Passing))).StartAsync(assembled, new TaskOptions { TaskId = "desk" });

        var builtIn = Explain("built-in", "write");
        var own = Explain("own", "write");
        var desk = Explain("desk", "write");

        Assert.Equal(("docs", "write"), (Value(builtIn, Fact.WorkflowId), Value(builtIn, Fact.Library)));
        Assert.Equal([Fact.SourceWorkflow, Fact.Assembled], Gaps(builtIn, Fact.SourceWorkflow, Fact.Assembled, Fact.Library, Fact.Role));
        Assert.Equal("own", Value(own, Fact.WorkflowId));
        Assert.Equal([Fact.SourceWorkflow, Fact.Assembled, Fact.Library], Gaps(own, Fact.SourceWorkflow, Fact.Assembled, Fact.Library, Fact.Role));
        Assert.Equal((Assembly.Id, "implement"), (Value(desk, Fact.WorkflowId), Value(desk, Fact.Library)));
        Assert.Contains(desk.Recorded, f => f.Fact == Fact.Assembled);
        Assert.Equal([Fact.SourceWorkflow], Gaps(desk, Fact.SourceWorkflow, Fact.Assembled, Fact.Library, Fact.Role));
        Assert.Empty(desk.Today);

        var started = Repo.Events("desk").OfType<StepStarted>().First(s => s.StepId == "write");
        Assert.Equal(
            new RecordedFact(Fact.RoleMark, started.RoleMark, new("events.jsonl", nameof(StepStarted), started.Seq, 1)),
            desk.Recorded.First(f => f.Fact == Fact.RoleMark));
        Assert.Equal(new FactSource("workflow.json"), desk.Recorded.First(f => f.Fact == Fact.Library).Source);
    }

    [Fact]
    public async Task A_name_selects_the_built_in_and_a_path_the_file_of_the_same_id_and_the_id_proves_neither()
    {
        WriteMine("docs");
        await Start("docs", "named");
        await Start(Mine, "pathed");

        var named = Explain("named", "write", withRole: true);
        var pathed = Explain("pathed", "write", withRole: true);

        Assert.Equal(Templates.Load("docs").FindStep("write")!.Role, named.Role);
        Assert.Equal(MyRole, pathed.Role);
        Assert.Null(Explain("pathed", "write").Role);
        foreach (var explanation in new[] { named, pathed })
        {
            Assert.Contains(explanation.Unknown, f => f.Fact == Fact.SourceWorkflow);
            Assert.DoesNotContain(explanation.Recorded, f => f.Fact is Fact.SourceWorkflow or Fact.Resolves);
            Assert.Equal(
                [("docs", TodaysInput.Build), (Mine, TodaysInput.Repository)],
                explanation.Today.Where(f => f.Fact == Fact.Resolves).Select(f => (f.Value, f.From)));
        }
    }

    [Fact]
    public async Task A_source_changed_or_deleted_after_the_start_changes_only_what_follows_today()
    {
        WriteMine("own");
        await Start(Mine, "own");
        var before = Explain("own", "write", withRole: true);

        WriteMine("own", role: "Write it another way.");
        var changed = Explain("own", "write", withRole: true);
        File.Delete(Path.Combine(Repo.Root, Mine));
        var deleted = Explain("own", "write", withRole: true);

        Assert.Equal(TextMarks.OfRole(MyRole), Value(before, Fact.RoleMark));
        foreach (var after in new[] { changed, deleted })
        {
            Assert.Equal(MyRole, after.Role);
            Assert.Equal(before.Recorded, after.Recorded);
            Assert.Equal(before.Unknown, after.Unknown);
        }

        Assert.Equal(TextMarks.OfRole(MyRole), before.Today.Single(f => f.Fact == Fact.ResolvedRole).Value);
        Assert.Equal(TextMarks.OfRole("Write it another way."), changed.Today.Single(f => f.Fact == Fact.ResolvedRole).Value);
        Assert.Empty(deleted.Today);
    }

    [Fact]
    public async Task A_model_a_provider_reported_is_kept_apart_from_the_one_asked_for_and_an_older_log_has_neither()
    {
        var script = new FakeScript { Steps = { ["write"] = [Writes("docs/salon/manual/x.md", "x") with { Models = ["model-z"], ProviderVersion = "2.1.356" }] } };
        await Start("docs", "reported", script);
        var old = new SavedTask(
            "old",
            new Workflow { Id = "w", Steps = [new Step { Id = "write", Kind = StepKind.Author }] },
            null,
            [new StepStarted { Seq = 2, StepId = "write", Attempt = 1, BaseCommit = "abc" }]);

        var reported = Explain("reported", "write");
        var older = StepExplanation.Of(old, StepSelection.Select(old, "write", null, out _)!, [], Unread, NoTools, withRole: true);

        Assert.Equal(("model-b", "model-z"), (Value(reported, Fact.RequestedModel), Value(reported, Fact.ReportedModel)));
        Assert.Equal("2.1.356", Value(reported, Fact.ProviderVersion));
        Fact[] gaps = [Fact.Library, Fact.Role, Fact.RoleMark, Fact.TextsMark, Fact.BuildVersion, Fact.RequestedModel, Fact.ReportedModel, Fact.ProviderVersion];
        Assert.Equal(gaps, Gaps(older, gaps));
        Assert.DoesNotContain(older.Recorded, f => gaps.Contains(f.Fact));
        Assert.Null(older.Role);
    }

    [Theory]
    [InlineData("strong:high", "high", "high, chosen by a task's stepModels")]
    [InlineData("strong", "high", "high, chosen by the model entry")]
    [InlineData(null, null, "the provider's default")]
    public void A_requested_effort_is_explained_by_where_it_was_chosen_and_none_is_the_providers_default(string? chosen, string? effort, string said)
    {
        var task = new SavedTask(
            "t",
            new Workflow
            {
                Id = "w",
                Steps = [new Step { Id = "write", Kind = StepKind.Author }],
                StepModels = chosen is null ? null : new Dictionary<string, string> { ["write"] = chosen },
            },
            null,
            [new StepStarted { Seq = 2, StepId = "write", Attempt = 1, BaseCommit = "abc", Effort = effort }]);

        var explanation = StepExplanation.Of(task, StepSelection.Select(task, "write", null, out _)!, [], Unread, NoTools, withRole: false);

        Assert.Equal(said, Value(explanation, Fact.Effort));
    }

    [Fact]
    public void A_step_with_no_start_in_the_log_has_no_known_effort()
    {
        var task = new SavedTask("t", new Workflow { Id = "w", Steps = [new Step { Id = "write", Kind = StepKind.Author }] }, null, []);

        var explanation = StepExplanation.Of(task, StepSelection.Select(task, "write", null, out _)!, [], Unread, NoTools, withRole: false);

        Assert.Equal([Fact.Effort], Gaps(explanation, Fact.Effort));
    }

    [Fact]
    public async Task A_review_a_check_and_a_gate_sent_back_each_lead_with_their_purpose()
    {
        var driver = Repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        await driver.StartAsync(Templates.Resolve("reviewed"), new TaskOptions { TaskId = "t" });
        await driver.SendBackAsync("t", "Once more.");

        var review = Explain("t", "review").Purpose;
        var check = Explain("t", "check").Purpose;
        var gate = Explain("t", "approve");

        Assert.Equal((StepKind.Verify, 3, 4), (review.Kind, review.Place, review.Steps));
        Assert.Equal(["implement"], review.Judges);
        Assert.Equal(StepKind.Check, check.Kind);
        Assert.Equal(["build", "test"], check.Checks);
        Assert.Equal((StepKind.HumanGate, (bool?)false), (gate.Purpose.Kind, gate.Purpose.DeskGetsATurn));
        Assert.Contains(Assert.IsType<GateRecord>(gate.Record).Moves, m => m is GateSentBack);
    }

    [Fact]
    public void A_gate_that_goes_to_the_Desk_says_the_Desk_gets_a_turn()
    {
        var task = new SavedTask(
            "t", new Workflow { Id = "w", Steps = [new Step { Id = "look", Kind = StepKind.HumanGate, GoesTo = GateTo.Desk }] }, null, []);

        var explanation = StepExplanation.Of(task, StepSelection.Select(task, "look", null, out _)!, [], Unread, NoTools, withRole: false);

        Assert.True(explanation.Purpose.DeskGetsATurn);
    }

    private void WriteMine(string id, string role = MyRole)
    {
        var docs = Templates.Load("docs");
        Repo.Write(Mine, SalonJson.Serialize(docs with
        {
            Id = id,
            Steps = [.. docs.Steps.Select(s => s.Id == "write" ? s with { Library = null, Role = role } : s)],
        }));
        Repo.Commit("workflow");
    }

    private async Task Start(string nameOrPath, string taskId, FakeScript? script = null)
    {
        script ??= new FakeScript { Steps = { ["write"] = [Writes("docs/salon/manual/x.md", "x")] } };
        var (_, output) = await _commanded.Salon(
            "task", nameOrPath, "--provider", "fake", "--script", _commanded.Script(script), "--task-id", taskId);
        Assert.True(Repo.Events(taskId).OfType<StepStarted>().Any(), output);
    }

    private StepExplanation Explain(string taskId, string stepId, bool withRole = false)
    {
        var task = Repo.Saved(taskId);
        var selection = StepSelection.Select(task, stepId, null, out _)!;
        return StepExplanation.Of(task, selection, Templates.Today(Repo.Root, task.Workflow.Id, stepId), Unread, NoTools, withRole);
    }

    private static string Value(StepExplanation explanation, Fact fact) => explanation.Recorded.First(f => f.Fact == fact).Value;

    /// <summary>Those of <paramref name="of"/> reported unknown, in the order given.</summary>
    private static Fact[] Gaps(StepExplanation explanation, params Fact[] of) =>
        [.. of.Where(fact => explanation.Unknown.Any(u => u.Fact == fact))];
}
