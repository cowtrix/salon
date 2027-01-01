using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using Salon.SourceControl;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class DelegatedAuthorityTests : IDisposable
{
    private const string Name = "writer";

    private static readonly string[] Broad = ["src/**", "notes/**"];

    private static readonly string[] Narrow = ["src/lib/**", "src/ok.txt"];

    private readonly SimulatedTestRepo _repo = new();

    private readonly TempFolder _data = new();

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private void Define(string[] territory, string workflow = "direct")
    {
        _repo.WriteConfig(DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = territory } } });
        var definition = $"docs/salon/specialists/{Name}.json";
        var message = $"define {string.Join(' ', territory)} {workflow}";
        if (File.Exists(Path.Combine(_repo.Root, definition)))
        {
            // Only the grant's scope changes.
            _repo.CommitPath(SalonConfig.RelativePath, message);
        }
        else
        {
            _repo.Write(definition, $$"""
                { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "given",
                  "workflows": ["{{workflow}}"], "cap": 1000000 }
                """);
            _repo.Commit(message);
        }

        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        var standing = activations.Look(repository, Name);
        // A narrowed grant holds as soon as it is committed.
        Assert.Empty(standing.Problems);
        if (!standing.Active)
        {
            Assert.Null(activations.Activate(repository, Name, standing.Difference!).Refusal);
        }
    }

    private SpendingLimit Spending() =>
        new(_repo.Root, _repo.Source, TimeProvider.System, null, Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null,
            new SpecialistFolders(_data.Path, "delegated-tests"));

    private Driver Driving(IAgentProvider provider)
    {
        var driver = _repo.Driver(provider);
        driver.Commands = new SimulatedChecks();
        driver.Limit = Spending();
        return driver;
    }

    private Driver DriverWriting(params string[] paths) =>
        Driving(new FakeProvider(Script(Passing with { Files = paths.ToDictionary(path => path, _ => "pass\n") })));

    private Task<TaskResult> Delegate(params string[] paths) =>
        DriverWriting(paths).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });

    private string[] PutBack() => [.. _repo.Events("t").OfType<FilesPutBack>().SelectMany(put => put.Paths).Order(StringComparer.Ordinal)];

    private sealed class ToolWriter : IAgentProvider
    {
        public string Name => "writer";

        public ProviderCapabilities Capabilities => ProviderCapabilities.CallsTools | ProviderCapabilities.NeedsFileTools;

        public async IAsyncEnumerable<AgentEvent> RunStepAsync(
            StepRequest request, [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken cancellationToken)
        {
            if (request.Kind == AgentStepKind.Author)
            {
                await request.Tools!.CallAsync("edit_file", ["src/beyond.txt", "", "pass"], cancellationToken);
                await request.Tools.CallAsync(DeleteFiles.Tool, ["src/old.txt"], cancellationToken);
                await request.Tools.CallAsync("edit_file", ["src/ok.txt", "", "pass"], cancellationToken);
            }

            yield return new AgentFinished("pass", true);
        }
    }

    [Fact]
    public async Task Salons_write_tools_refuse_a_delegated_task_what_the_grant_does_not_allow()
    {
        _repo.Write("src/old.txt", "old\n");
        Define(Narrow);

        await Driving(new ToolWriter()).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });

        Assert.Equal(["edit_file", DeleteFiles.Tool], _repo.Events("t").OfType<ToolCallRefused>().Select(call => call.Tool));
        Assert.True(_repo.BranchHas(_repo.Branch("t"), "src/old.txt"));
        Assert.False(_repo.BranchHas(_repo.Branch("t"), "src/beyond.txt"));
    }

    [Fact]
    public async Task Work_the_grant_no_longer_allows_is_stopped_before_it_is_reviewed()
    {
        Define(Broad);
        var provider = new FakeProvider(Script(Passing with { Files = new() { ["src/ok.txt"] = "pass\n", ["src/more.txt"] = "more\n" } }));
        var driver = Driving(provider);
        // A commit cannot be made while the task holds its log.
        driver.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "check";
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name }));
        Define(Narrow);

        var run = await Driving(provider).ResumeAsync("t");

        Assert.Equal(TaskOutcome.Escalated, run.Outcome);
        Assert.Contains("It has changed src/more.txt", _repo.Events("t").OfType<Escalated>().Single().Reason);
        Assert.DoesNotContain(provider.Requests, request => request.StepId == "review");
    }

    [Theory]
    [InlineData("check")]
    [InlineData("review")]
    public async Task A_step_the_grant_stopped_runs_on_a_retry_once_the_grant_allows_the_work_and_no_author_runs_again(string stopped)
    {
        Define(Broad);
        var provider = new FakeProvider(Script(Passing with { Files = new() { ["src/ok.txt"] = "pass\n", ["src/more.txt"] = "more\n" } }));
        var driver = Driving(provider);
        driver.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == stopped;
        // With the loops that send a failed check or review back to the author.
        var looping = Templates.Load("direct") with { Loops = Templates.Load("reviewed").Loops };
        await Assert.ThrowsAsync<DriverInterruptedException>(() => driver.StartAsync(looping, new TaskOptions { TaskId = "t", Specialist = Name }));
        Define(Narrow);
        await Driving(provider).ResumeAsync("t");

        await Driving(provider).RetryAsync("t");

        var stops = _repo.Events("t").OfType<Escalated>().ToList();
        Assert.Equal([stopped, stopped], stops.Select(s => s.StepId));
        Assert.Equal(stops[0].Reason, stops[1].Reason);

        // A widened grant holds only once the person accepts it.
        Define(Broad);
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var activations = new SpecialistActivations(_data.Path);
        Assert.Null(activations.Confirm(repository, Name, activations.Look(repository, Name).Difference!).Refusal);

        var run = await Driving(provider).RetryAsync("t");

        Assert.Equal(TaskOutcome.AwaitingGate, run.Outcome);
        Assert.Single(provider.Requests, request => request.StepId == "implement");
    }

    [Fact]
    public async Task A_task_refused_at_its_finish_is_retried_at_its_last_step_and_no_author_runs()
    {
        Define(Broad);
        // A plan's task, which runs without the gate at the end.
        Plan("src/**", "notes/**");
        var provider = new FakeProvider(Script(Passing with { Files = new() { ["src/ok.txt"] = "pass\n", ["src/more.txt"] = "more\n" } }));
        var driver = Driving(provider);
        driver.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterProvider && step == "review")
            {
                // The grant narrows with every step run. The task holds its log, so the checkout cannot be committed.
                var narrowed = SalonJson.Serialize(DefaultConfig with { Scopes = new Dictionary<string, ScopeConfig> { ["given"] = new() { Paths = Narrow } } });
                _repo.MoveBranch("main", _repo.MakeCommit(_repo.Rev("main"), new Dictionary<string, string?> { [SalonConfig.RelativePath] = narrowed }, "Narrow"));
            }

            return false;
        };
        await driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name, Steps = ["TST-PL-1a"] });
        var refused = Assert.Single(_repo.Events("t").OfType<Escalated>());
        Assert.Equal((false, false), (refused.BeforeRun, refused.OfFinish));
        Assert.Contains("It has changed src/more.txt", refused.Reason);

        await Driving(provider).RetryAsync("t");

        Assert.Equal("review", Assert.Single(_repo.Events("t").OfType<Retried>()).StepId);
        Assert.Single(provider.Requests, request => request.StepId == "implement");
    }

    [Fact]
    public async Task A_retried_task_writes_only_what_the_grant_allows_by_then()
    {
        Define(Broad);
        var failing = new FakeProvider(Script(new FakeAttempt { Succeeded = false }));
        await Driving(failing).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name });
        Define(Narrow);

        await DriverWriting("src/ok.txt", "src/more.txt").RetryAsync("t");

        Assert.Equal(["src/more.txt"], PutBack());
    }

    [Fact]
    public async Task A_resumed_task_writes_only_what_the_grant_allows_by_then()
    {
        Define(Broad);
        var interrupted = DriverWriting();
        interrupted.Probe = (point, step, _) => point == DriverPoint.AfterStepStarted && step == "implement";
        await Assert.ThrowsAsync<DriverInterruptedException>(
            () => interrupted.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name }));
        Define(Narrow);

        await DriverWriting("src/ok.txt", "src/more.txt").ResumeAsync("t");

        Assert.Equal(["src/more.txt"], PutBack());
    }

    [Fact]
    public async Task A_paused_specialist_stops_its_task_holds_it_against_a_resume_and_is_given_no_new_one()
    {
        Define(Broad);
        var pauses = new PauseFile(_data.Path);
        var repository = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var provider = new FakeProvider(Script(Passing));
        Driver Paused()
        {
            var driver = Driving(provider);
            driver.Pauses = pauses;
            return driver;
        }

        Task<TaskResult> Delegated(Driver driver, string taskId) =>
            driver.StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = taskId, Specialist = Name });

        var first = Paused();
        first.Probe = (point, step, _) =>
        {
            if (point == DriverPoint.AfterStepStarted && step == "implement")
            {
                Assert.Null(new SpecialistControls(_data.Path, "delegated-tests", TestEngine.Of<LandedWork>(_repo.Source)).Pause(repository, Name).Refusal);
            }

            return false;
        };

        Assert.Equal(TaskOutcome.Paused, (await Delegated(first, "t")).Outcome);
        Assert.Equal(["implement"], _repo.Events("t").OfType<StepStarted>().Select(s => s.StepId));
        var resumed = await Assert.ThrowsAsync<SalonSetupException>(() => Paused().ResumeAsync("t", liftPause: true));
        Assert.Contains($"the Specialist {Name}", resumed.Message, StringComparison.Ordinal);
        var dispatched = await Assert.ThrowsAsync<SalonSetupException>(() => Delegated(Paused(), "u"));
        Assert.Contains($"Specialist {Name} is paused", dispatched.Message, StringComparison.Ordinal);
        Assert.Single(_repo.SalonBranches());
    }

    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";

    private static readonly Address One = new("TST", "PL", 1);

    private void Plan(params string[] territory)
    {
        _repo.ConfigureUserName("test");
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, territory, TimeProvider.System);
    }

    private Task<TaskResult> DelegateInPlan(params string[] paths) =>
        DriverWriting(paths).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name, Steps = ["TST-PL-1a"] });

    [Fact]
    public async Task A_delegated_task_of_a_plan_writes_only_what_the_grant_the_workflow_and_the_territory_all_allow()
    {
        Define(Broad);
        Plan("src/lib/**", "src/ok.txt", "notes/**", "tests/**");

        await DelegateInPlan("src/ok.txt", "src/territory.txt", "notes/workflow.txt", "tests/grant.txt");

        Assert.Equal(["notes/workflow.txt", "src/territory.txt", "tests/grant.txt"], PutBack());
    }

    [Fact]
    public async Task A_delegated_task_continued_takes_the_plans_narrowed_territory_into_its_bounds()
    {
        Define(Broad);
        Plan("src/**", "notes/**");
        var blocked = new FakeProvider(Script(new FakeAttempt { ToolCalls = [new() { Tool = "cannot_do", Select = ["not yet"] }] }));
        Assert.Equal(TaskOutcome.Escalated, (await Driving(blocked).StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Specialist = Name, Steps = ["TST-PL-1a"] })).Outcome);
        var source = _repo.Source.Open(_repo.Root, new("test", "test@localhost"));
        var (change, refusals) = PlanChanges.Propose(source, One, "- [ ] [[d]] {after a} Extra.\n", ["src/**"], 0, "It is needed.", TimeProvider.System);
        Assert.Empty(refusals);
        PlanChanges.Approve(source, One, change!.Number, TimeProvider.System);

        await DriverWriting("src/ok.txt", "notes/workflow.txt").RetryAsync("t");

        Assert.Equal(["notes/workflow.txt"], PutBack());
        Assert.Equal(["src/**"], Assert.Single(_repo.Events("t").OfType<TerritoryTaken>()).Territory);
    }

    [Fact]
    public async Task Work_the_grant_no_longer_allows_is_not_merged_into_its_plans_branch()
    {
        Define(Broad);
        Plan("src/**", "tests/**");
        var main = _repo.CheckedOutBranch()!;
        // A plan's branch that is checked out takes no merge, so the task waits to be merged.
        _repo.CheckOutBranch("tst/pl-1");
        await DelegateInPlan("src/ok.txt", "src/more.txt");
        _repo.CheckOutBranch(main);
        Define(Narrow);

        var held = await DriverWriting().MergeAsync("t");

        Assert.False(held.Merge!.Done);
        Assert.Contains("It has changed src/more.txt", held.Merge.Problem);
        Assert.False(_repo.BranchHas("tst/pl-1", "src/more.txt"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_plan_does_not_land_work_the_grant_no_longer_allows(bool revoked)
    {
        Define(Broad);
        Plan("src/**", "tests/**");
        await DelegateInPlan("src/ok.txt", "src/more.txt");
        if (revoked)
        {
            File.Delete(Path.Combine(_repo.Root, "docs", "salon", "specialists", $"{Name}.json"));
            _repo.Commit("revoke");
        }
        else
        {
            Define(Narrow);
        }

        var scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks());
        var noon = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        for (var turn = 0; turn < 3 && new PlanLog(_repo.Root, One).State().Landing is null; turn++)
        {
            scheduler.Next(noon);
            await scheduler.CheckAsync(One);
        }

        var landed = PlanLandings.Approve(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), One, TimeProvider.System, _repo.Source, Spending());

        Assert.Contains(revoked ? "writer cannot run" : "It has changed src/more.txt", landed.Held);
        Assert.False(_repo.BranchHas("main", "src/more.txt"));
        var withdrawn = Assert.Single(new PlanLog(_repo.Root, One).Read().OfType<LandingWithdrawn>());
        Assert.Equal("The plan holds work that its Specialist may no longer land.", withdrawn.Why);
    }

    /// <summary>A gate that waits, after one whose squash landed delegated work that the grant no longer allows.</summary>
    /// <param name="more">Work of the person's own that the waiting gate carries.</param>
    private async Task ShownAfterASquashedGate(bool more)
    {
        Define(Broad);
        _repo.ConfigureUserName("test");
        _repo.Write(Document, "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n"
            + (more ? "- [ ] [[d]] Two.\n- [ ] [[c]] {after a, d; gate} Land more.\n" : "- [ ] [[c]] {after a; gate} Land more.\n"));
        _repo.CommitPath(Document, "A plan");
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
        await DelegateInPlan("src/ok.txt", "src/more.txt");
        var ticked = _repo.Show("tst/pl-1", Document).Replace("- [ ] [[b]]", "- [x] [[b]]");
        var stretch = _repo.MakeCommit("tst/pl-1", new Dictionary<string, string?> { [Document] = ticked }, "gate b");
        SquashedLanding.Of(_repo, One, "b", stretch);
        Define(Narrow);
        if (more)
        {
            await DriverWriting("src/own.txt").StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "u", Steps = ["TST-PL-1d"] });
        }

        var scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks());
        var noon = new DateTimeOffset(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);
        for (var turn = 0; turn < 3 && new PlanLog(_repo.Root, One).State().Landing is null; turn++)
        {
            scheduler.Next(noon);
            await scheduler.CheckAsync(One);
        }
    }

    [Fact]
    public async Task Work_landed_at_an_earlier_squashed_gate_does_not_refuse_the_next_gate()
    {
        await ShownAfterASquashedGate(more: false);

        var landed = PlanLandings.Approve(_repo.Source.Open(_repo.Root, new("test", "test@localhost")), One, TimeProvider.System, _repo.Source, Spending());

        Assert.Null(landed.Held);
        Assert.NotNull(landed.Commit);
    }

    /// <summary>The first <c>Behind</c> is of the plan's tip; the rest and <c>Present</c> are of what has landed.</summary>
    [Theory]
    [InlineData(nameof(IRepository.Behind), 1)]
    [InlineData(nameof(IRepository.Behind), 2)]
    [InlineData(nameof(IRepository.Present), 1)]
    [InlineData(nameof(IRepository.Behind), 3)]
    [InlineData(nameof(IRepository.Behind), 4)]
    public async Task A_question_that_fails_leaves_the_approval_and_merges_nothing_until_git_answers(string call, int nth)
    {
        await ShownAfterASquashedGate(more: true);
        var log = new PlanLog(_repo.Root, One);
        var source = new RecordingSourceControl(_repo.Source);
        var repository = source.Open(_repo.Root, new("test", "test@localhost"));
        var asked = 0;
        source.Before = name =>
        {
            if (name == call && ++asked == nth)
            {
                throw new SourceControlException("No.");
            }
        };
        var stood = (_repo.Rev("main"), _repo.Rev("tst/pl-1"));

        Assert.Throws<SourceControlException>(() => PlanLandings.Approve(repository, One, TimeProvider.System, source, Spending()));

        Assert.Empty(log.Read().OfType<LandingWithdrawn>());
        Assert.Empty(log.Read().OfType<LandingSquashed>());
        Assert.Single(log.Read().OfType<LandingMerged>());
        Assert.Equal(stood, (_repo.Rev("main"), _repo.Rev("tst/pl-1")));
        Assert.NotNull(log.State().Approving);

        var landed = PlanLandings.Land(repository, log, TimeProvider.System, source, Spending());

        Assert.NotNull(landed.Commit);
        Assert.Equal(2, log.Read().OfType<LandingMerged>().Count());
    }

    [Fact]
    public async Task A_delegated_task_is_given_a_concept_address_only_where_it_may_write_a_concept()
    {
        Define(["docs/salon/manual/**"], "docs");
        var docs = Templates.Load("docs");

        var refused = await Assert.ThrowsAsync<SalonSetupException>(
            () => DriverWriting().StartAsync(docs, new TaskOptions { TaskId = "t", Specialist = Name, NewAddress = "CN" }));

        Assert.Contains("No CN address is given", refused.Message);

        var asking = new FakeAttempt
        {
            ToolCalls = [new FakeToolCall { Tool = AddressRequests.Tool, Select = ["CN"] }],
            Files = { ["docs/salon/manual/x.md"] = "A page." },
        };
        await Driving(new FakeProvider(new FakeScript { Steps = { ["write"] = [asking] } }))
            .StartAsync(docs, new TaskOptions { TaskId = "t", Specialist = Name });

        Assert.Equal(AddressRequests.Tool, Assert.Single(_repo.Events("t").OfType<ToolCallRefused>()).Tool);
        Assert.False(CatalogueFixtures.NextIn(CatalogueFixtures.FileOf(_repo.Root)).ContainsKey("CN"));
    }

    [Fact]
    public async Task A_broad_grant_does_not_widen_a_narrow_workflow()
    {
        Define(Broad);

        await Delegate("src/ok.txt", "notes/beyond.txt");

        Assert.Equal(["notes/beyond.txt"], _repo.Events("t").OfType<FilesPutBack>().Single().Paths);
        Assert.False(_repo.BranchHas(_repo.Branch("t"), "notes/beyond.txt"));
    }

    [Fact]
    public async Task A_narrow_grant_does_not_widen_to_a_broad_workflow()
    {
        Define(Narrow);

        await Delegate("src/ok.txt", "src/beyond.txt");

        Assert.Equal(["src/beyond.txt"], _repo.Events("t").OfType<FilesPutBack>().Single().Paths);
        Assert.False(_repo.BranchHas(_repo.Branch("t"), "src/beyond.txt"));
    }

    [Theory]
    [InlineData("notes/**", "direct", "could write nothing")]
    [InlineData("src/**", "docs", "may not run the workflow 'direct'")]
    public async Task A_task_with_no_authority_for_its_work_is_refused_before_anything_is_made(string territory, string workflow, string why)
    {
        Define([territory], workflow);

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => Delegate("src/ok.txt"));

        Assert.Contains(why, refused.Message);
        Assert.False(Directory.Exists(Path.Combine(_repo.TasksDirectory, "t")));
        Assert.False(File.Exists(Path.Combine(_repo.Root, "docs", "salon", "catalogue.json")));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Authority_narrowed_or_revoked_before_landing_refuses_it_and_says_why(bool revoked)
    {
        Define(Broad);
        Assert.Equal(TaskOutcome.AwaitingGate, (await Delegate("src/ok.txt", "src/more.txt")).Outcome);
        if (revoked)
        {
            File.Delete(Path.Combine(_repo.Root, "docs", "salon", "specialists", $"{Name}.json"));
            _repo.Commit("revoke");
        }
        else
        {
            Define(Narrow);
        }

        var refused = await Assert.ThrowsAsync<SalonSetupException>(() => DriverWriting().DecideAsync("t", approve: true));

        Assert.Contains(revoked ? "writer cannot run" : "It has changed src/more.txt", refused.Message);
        Assert.False(_repo.BranchHas("main", "src/more.txt"));
        // The gate stays open, so the work can still be rejected.
        Assert.Equal(TaskOutcome.Rejected, (await DriverWriting().DecideAsync("t", approve: false)).Outcome);
    }
}
