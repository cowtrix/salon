using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class StepWritingTests : IDisposable
{
    private const string Name = "writer";
    private const string Definition = $"docs/salon/specialists/{Name}.json";
    // Within the plan's territory and outside every scope, which may not overlap a protected path.
    private const string Secret = "notes/secret.txt";

    private static readonly StepRight Web = new() { Name = Rights.WebRead, Hosts = ["docs.example.com"] };

    private readonly SimulatedTestRepo _repo = new();

    private readonly TempFolder _data = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    [Fact]
    public async Task A_writing_author_under_a_plan_is_accounted_for_as_the_driver_judged_it()
    {
        var config = DefaultConfig with
        {
            Scopes = new Dictionary<string, ScopeConfig> { ["code"] = new() { Paths = ["src/**"] } },
            Rights = new RightsConfig { WebRead = new WebReadConfig { Hosts = ["docs.example.com"], Fetches = 5 } },
        };
        _repo.WriteConfig(config);
        const string document = "docs/salon/plans/TST-PL-1-a-plan.md";
        _repo.ConfigureUserName("test");
        _repo.Write(document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.Commit("A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, new("TST", "PL", 1), 1000, ["src/lib/**", "notes/**"], TimeProvider.System);
        // A plan is not approved over a protected path, so this one is protected afterwards.
        _repo.WriteConfig(config with { ProtectedPaths = [Secret] });
        _repo.Commit("protect");
        var assembled = Assembly.Build(
            """
            { "id": "w", "steps": [
              { "id": "write", "step": "implement", "model": "strong", "territories": ["code"],
                "rights": [ { "name": "web-read", "hosts": ["docs.example.com"] } ] },
              { "id": "check", "step": "check" },
              { "id": "review", "step": "review", "model": "verifier", "verifies": ["write"] },
              { "id": "approve", "step": "approve" } ] }
            """,
            config,
            Assembly.Id).Workflow!;
        var attempt = new FakeAttempt { Files = { ["src/lib/ok.txt"] = "pass", ["src/beyond.txt"] = "no", [Secret] = "no" } };
        var script = new FakeScript { Steps = { ["write"] = [attempt, attempt, attempt] } };

        await _repo.DriverWithChecks(new FakeProvider(script)).StartAsync(assembled, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });

        var explanation = Explain("t", "write");
        var writing = explanation.Writing;
        Assert.Equal(["src/**"], writing.Scope);
        Assert.Equal(["code"], writing.Territories);
        Assert.Equal(["src/lib/**", "notes/**"], writing.PlanTerritory);
        Assert.Equal(("TST-PL-1", (string?)null), (writing.Plan, writing.Specialist));
        Assert.Equal(new FactSource("events.jsonl", nameof(TaskStarted), 1), writing.Task);

        var granted = _repo.Events("t").OfType<RightsGranted>().Last();
        var grant = Assert.Single(writing.Grants);
        Assert.Equivalent(Web, Assert.Single(grant.Rights), strict: true);
        Assert.True(grant.AsTheStepHolds);
        Assert.Equal(new FactSource("events.jsonl", nameof(RightsGranted), granted.Seq, granted.Attempt), grant.Source);
        Assert.Contains(Rights.Write, explanation.WritingToday.Baseline);
        Assert.DoesNotContain(Rights.WebRead, explanation.WritingToday.Baseline);

        var refused = _repo.Events("t").OfType<ScopeViolation>().Last().Paths;
        Assert.Equal([Secret, "src/beyond.txt"], refused.Order(StringComparer.Ordinal));
        Assert.Equal(
            refused.Order(StringComparer.Ordinal),
            explanation.WritingToday.Refused(["src/lib/ok.txt", "src/beyond.txt", Secret]).Order(StringComparer.Ordinal));
        Assert.Contains(explanation.Unknown, u => u.Fact == Fact.ProtectedPaths);
    }

    [Fact]
    public async Task A_read_only_reviewer_holds_nothing_extra_and_its_empty_scope_refuses_every_write()
    {
        var script = new FakeScript
        {
            Steps =
            {
                ["implement"] = [Passing],
                ["review"] = [new FakeAttempt { Result = "pass", Files = { ["src/meddled.txt"] = "no" } }],
            },
        };
        await _repo.DriverWithChecks(new FakeProvider(script)).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t" });

        var explanation = Explain("t", "review");

        Assert.Empty(explanation.Writing.Scope);
        Assert.All(explanation.Writing.Grants, grant => Assert.Empty(grant.Rights));
        Assert.NotEmpty(explanation.Writing.Grants);
        Assert.DoesNotContain(Rights.Write, explanation.WritingToday.Baseline);
        var refused = _repo.Events("t").OfType<ScopeViolation>().First(v => v.StepId == "review").Paths;
        Assert.Equal(refused, explanation.WritingToday.Refused(["src/meddled.txt"]));
    }

    [Fact]
    public async Task A_delegated_author_is_held_to_its_Specialists_narrower_territory()
    {
        Define("src/lib/**", "src/ok.txt");

        await Delegate("src/ok.txt", "src/beyond.txt");

        var explanation = Explain("t", "implement");
        Assert.Equal(Name, explanation.Writing.Specialist);
        Assert.Contains("src/**", explanation.Writing.Scope);
        Assert.Equal(["src/lib/**", "src/ok.txt"], explanation.WritingToday.SpecialistTerritory);
        Assert.True(explanation.WritingToday.TaskWithinDelegation);
        var putBack = _repo.Events("t").OfType<FilesPutBack>().SelectMany(e => e.Paths).Distinct().ToList();
        Assert.Equal(["src/beyond.txt"], putBack);
        Assert.Equal(putBack, explanation.WritingToday.Refused(["src/ok.txt", "src/beyond.txt"]));
    }

    [Fact]
    public async Task A_Specialist_changed_and_then_removed_changes_only_what_follows_today()
    {
        Define("src/**");
        await Delegate("src/ok.txt", "src/more.txt");
        var before = Explain("t", "implement");

        Define("src/lib/**", "src/ok.txt");
        var changed = Explain("t", "implement");
        File.Delete(Path.Combine(_repo.Root, Definition));
        _repo.WriteConfig(DefaultConfig);
        _repo.Commit("revoke");
        var removed = Explain("t", "implement");

        foreach (var after in new[] { changed, removed })
        {
            Assert.Equivalent(before.Writing, after.Writing, strict: true);
            Assert.Equal(before.Unknown, after.Unknown);
            Assert.Contains(after.Unknown, u => u.Fact == Fact.SpecialistAuthority);
        }

        string[] written = ["src/ok.txt", "src/more.txt"];
        Assert.Empty(before.WritingToday.Refused(written));
        Assert.Equal(["src/more.txt"], changed.WritingToday.Refused(written));
        Assert.Equal(written, removed.WritingToday.Refused(written));
        Assert.Equal((false, true), (changed.WritingToday.DelegationMissing, removed.WritingToday.DelegationMissing));
    }

    [Fact]
    public void A_log_with_no_grant_leaves_a_held_right_unknown_and_grants_nothing_to_a_step_that_holds_none()
    {
        var task = new SavedTask(
            "old",
            new Workflow
            {
                Id = "w",
                Steps =
                [
                    new Step { Id = "write", Kind = StepKind.Author, Rights = [Web] },
                    new Step { Id = "plain", Kind = StepKind.Author },
                ],
            },
            null,
            [
                new StepStarted { Seq = 2, StepId = "write", Attempt = 1, BaseCommit = "abc" },
                new StepStarted { Seq = 3, StepId = "plain", Attempt = 1, BaseCommit = "abc" },
            ]);

        var held = Explain(task, "write");
        var plain = Explain(task, "plain");

        Assert.Empty(held.Writing.Grants);
        Assert.Equal(2, Assert.Single(held.Unknown, u => u.Fact == Fact.Grant).Seq);
        Assert.Empty(Assert.Single(plain.Writing.Grants).Rights);
        Assert.DoesNotContain(plain.Unknown, u => u.Fact == Fact.Grant);
    }

    /// <summary>Commits the Specialist's territory, and activates it where it is new.</summary>
    private void Define(params string[] territory)
    {
        _repo.WriteConfig(DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = territory } } });
        if (!File.Exists(Path.Combine(_repo.Root, Definition)))
        {
            _repo.Write(Definition, $$"""
                { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
                  "workflows": ["direct"], "cap": 1000000 }
                """);
        }

        _repo.Commit($"define {string.Join(' ', territory)}");
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        var standing = activations.Look(repository, Name);
        if (!standing.Active)
        {
            Assert.Null(activations.Activate(repository, Name, standing.Difference!).Refusal);
        }
    }

    private SpendingLimit Spending() =>
        new(_repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, "writing-tests"));

    private Task<TaskResult> Delegate(params string[] paths)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing with { Files = paths.ToDictionary(path => path, _ => "pass\n") })));
        driver.Limit = Spending();
        return driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });
    }

    private StepExplanation Explain(string taskId, string stepId) => Explain(_repo.Saved(taskId), stepId);

    private StepExplanation Explain(SavedTask task, string stepId) =>
        StepExplanation.Of(
            task, StepSelection.Select(task, stepId, null, out _)!, [], TodaysWriting.Bounds(_repo.Root, task, Spending()),
            TodaysTools.Inputs(_repo.Root, provider: null, toolServer: false), withRole: false);
}
