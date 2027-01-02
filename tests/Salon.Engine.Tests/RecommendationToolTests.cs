using Salon.Core;
using Salon.Engine;
using Salon.Providers;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

/// <summary><c>read_waiting</c>, <c>recommend</c> and <c>withdraw_recommendation</c>, in the Desk's room and a Specialist's.</summary>
public sealed class RecommendationToolTests : IDisposable
{
    private const string Key = "atlas";
    private const string Name = "migration";
    private const string Document = "docs/salon/plans/TST-PL-1-a-plan.md";
    private const string Text = "# A plan\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n\nSpecialist: migration\n";

    private static readonly Workflow Direct = Templates.Load("direct");
    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with
    {
        Scopes = new Dictionary<string, ScopeConfig> { ["concepts"] = new() { Paths = ["notes/concepts/**", "src/**"] } },
    });

    private readonly TempFolder _data = new();

    public RecommendationToolTests()
    {
        _repo.Write($"docs/salon/specialists/{Name}.json", $$"""
            { "name": "{{Name}}", "parent": "desk", "goal": "Document.", "progress": "Covered.", "territory": "concepts",
              "workflows": ["docs", "direct"], "cap": 800 }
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
    }

    private DeskRoom DeskRoom() => TestEngine.DeskRoom(_data.Path, Key, _repo.Root, ["direct"], "model-a", sourceControl: _repo.Source);

    private SpecialistRoom Room() => TestEngine.SpecialistRoom(_data.Path, Key, _repo.Root, Name, "model-a", _repo.Source);

    private Task<ToolCallResult> Desk_(string tool, params string[] select) =>
        DeskRoom().Tools(TestEngine.Conversations()).CallAsync(tool, select, CancellationToken.None);

    private Task<ToolCallResult> Specialist(string tool, params string[] select) =>
        Room().Tools(TestEngine.Conversations()).CallAsync(tool, select, CancellationToken.None);

    private ConversationState DeskState => ConversationHost.Read(DeskRoom().Settings.Directory);

    private static string Mark(ToolCallResult read)
    {
        Assert.False(read.Refused, read.Text);
        var lines = read.Text.Split('\n');
        return lines[Array.FindIndex(lines, l => l.StartsWith("Mark, to give", StringComparison.Ordinal)) + 1];
    }

    private async Task<string> DeskMark(string target) => Mark(await Desk_(Recommendable.Read, target));

    private async Task GateTask(string dispatchedBy = "", string? specialist = null, string? proposal = null)
    {
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing, Writes("src/more.txt", "more"))));
        // A Specialist's task is counted against it, which takes salon's data folder.
        driver.Limit = new SpendingLimit(_repo.Root, _repo.Source, TimeProvider.System, null,
            Path.Combine(_data.Path, SpendingLimit.AllowedFileName), plansFolder: null, new SpecialistFolders(_data.Path, Key));
        var options = new TaskOptions { TaskId = "t", DispatchedBy = dispatchedBy, Specialist = specialist, Proposal = proposal };
        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.StartAsync(Direct, options)).Outcome);
    }

    private void Plan(string text)
    {
        _repo.Write(Document, text);
        _repo.CommitPath(Document, "A plan");
    }

    [Fact]
    public async Task A_recommendation_of_a_waiting_task_is_recorded_and_withdrawn_and_changes_nothing_of_the_task()
    {
        await GateTask();
        var before = _repo.Events("t").Count;

        var mark = await DeskMark("TST-TK-1");
        var made = await Desk_(Recommendable.Recommend, "TST-TK-1", mark, "The checks pass.");
        var held = Assert.Single(DeskState.Recommendations);
        var withdrawn = await Desk_(Recommendable.Withdraw, "TST-TK-1");

        Assert.False(made.Refused, made.Text);
        Assert.False(withdrawn.Refused, withdrawn.Text);
        Assert.Equal(("TST-TK-1", "The checks pass."), (held.Target, held.Reason));
        Assert.Empty(DeskState.Recommendations);
        Assert.Equal(before, _repo.Events("t").Count);
    }

    [Fact]
    public async Task A_mark_read_before_the_gate_opened_again_is_refused()
    {
        await GateTask();
        var mark = await DeskMark("TST-TK-1");
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Writes("src/more.txt", "more"))));
        Assert.Equal(TaskOutcome.AwaitingGate, (await driver.SendBackAsync("t", "Add more.")).Outcome);

        var result = await Desk_(Recommendable.Recommend, "TST-TK-1", mark, "Fine.");

        Assert.True(result.Refused, result.Text);
        Assert.Contains("not the mark of what waits", result.Text, StringComparison.Ordinal);
        Assert.Empty(DeskState.Recommendations);
    }

    [Fact]
    public async Task The_desk_does_not_recommend_a_task_it_started()
    {
        await GateTask(Desk.Dispatcher);

        var result = await Desk_(Recommendable.Recommend, "TST-TK-1", await DeskMark("TST-TK-1"), "Fine.");

        Assert.True(result.Refused, result.Text);
        Assert.Contains("you started this task", result.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public async Task No_one_recommends_a_task_that_it_proposed_or_that_runs_as_its_own(bool byDesk, bool proposed)
    {
        const string proposal = "TST-PR-1";
        if (proposed)
        {
            var settings = byDesk ? DeskRoom().Settings : Room().Settings;
            TestEngine.Conversations().Record(settings, new TaskProposed { Id = proposal, Name = "More", Description = "Add more.", Workflow = "direct" });
        }

        await GateTask(specialist: proposed ? null : Name, proposal: proposed ? proposal : null);
        Func<string, string[], Task<ToolCallResult>> call = byDesk ? Desk_ : Specialist;

        var result = await call(Recommendable.Recommend, ["TST-TK-1", Mark(await call(Recommendable.Read, ["TST-TK-1"])), "Fine."]);

        Assert.True(result.Refused, result.Text);
        Assert.Contains("you started this task", result.Text, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_task_whose_branch_was_moved_by_hand_does_not_wait()
    {
        await GateTask();
        var mark = await DeskMark("TST-TK-1");
        var branch = _repo.Branch("t");
        _repo.MoveBranch(branch, _repo.MakeCommit(branch, new Dictionary<string, string?> { ["src/notes.md"] = "By hand." }, "By hand"));

        var read = await Desk_(Recommendable.Read, "TST-TK-1");
        var made = await Desk_(Recommendable.Recommend, "TST-TK-1", mark, "Fine.");

        Assert.True(read.Refused, read.Text);
        Assert.Contains("moved outside salon", read.Text, StringComparison.Ordinal);
        Assert.True(made.Refused, made.Text);
        Assert.Contains("moved outside salon", made.Text, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(Name, true)]
    [InlineData("writer", false)]
    public async Task A_change_is_not_recommended_by_the_specialist_that_asked_for_it(string asker, bool refused)
    {
        _repo.ConfigureUserName("test");
        Plan(Text);
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var log = new PlanLog(_repo.Root, One);
        log.Append(TimeProvider.System, _ => new ChangeAsked { Request = 1, Specialist = asker, Words = "Add the index." });
        log.Append(TimeProvider.System, _ => new ChangeProposed { Change = 1, Lines = "- [ ] [[a]] One, and the index.", Requests = [1] });
        var before = log.Read().Count;

        var specialists = await Specialist(Recommendable.Recommend, "TST-PL-1", Mark(await Specialist(Recommendable.Read, "TST-PL-1")), "Fine.");
        var desks = await Desk_(Recommendable.Recommend, "TST-PL-1", await DeskMark("TST-PL-1"), "Fine.");

        Assert.Equal(refused, specialists.Refused);
        Assert.Equal(refused, specialists.Text.Contains("you asked for this change", StringComparison.Ordinal));
        Assert.False(desks.Refused, desks.Text);
        Assert.Equal(before, log.Read().Count);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(120, true)]
    [InlineData(121, false)]
    public async Task A_reason_is_taken_from_one_to_120_characters(int length, bool taken)
    {
        await GateTask();

        var result = await Desk_(Recommendable.Recommend, "TST-TK-1", await DeskMark("TST-TK-1"), new string('x', length));

        Assert.Equal(taken, !result.Refused);
    }

    [Fact]
    public async Task A_specialists_proposal_is_recommended_by_the_desk_and_not_by_itself()
    {
        var proposed = await Specialist(Desk.ProposeTask, DeskFixture.Propose("Move the concepts", "Move every concept document.", "", "", "Eight concepts need one plan.", "docs/salon/plans/**"));
        Assert.False(proposed.Refused, proposed.Text);
        var id = Assert.Single(ConversationHost.Read(Room().Settings.Directory).Proposals).Asked.Id;

        var read = await Specialist(Recommendable.Read, id);
        var own = await Specialist(Recommendable.Recommend, id, Mark(read), "Fine.");
        var desks = await Desk_(Recommendable.Recommend, id, await DeskMark(id), "Worth doing.");

        Assert.Contains("Budget: the repository's own", read.Text, StringComparison.Ordinal);

        Assert.True(own.Refused, own.Text);
        Assert.Contains("your own proposal", own.Text, StringComparison.Ordinal);
        Assert.False(desks.Refused, desks.Text);
        Assert.True(Assert.Single(ConversationHost.Read(Room().Settings.Directory).Proposals).Open);
    }

    [Fact]
    public async Task A_specialist_does_not_recommend_the_approval_of_its_own_plan_and_a_changed_document_refuses_the_old_mark()
    {
        Plan(Text);

        var mark = await DeskMark("TST-PL-1");
        var own = await Specialist(Recommendable.Recommend, "TST-PL-1", Mark(await Specialist(Recommendable.Read, "TST-PL-1")), "Fine.");
        _repo.Write(Document, Text.ReplaceLineEndings("\r\n"));
        var rewritten = await DeskMark("TST-PL-1");
        _repo.Write(Document, Text.Replace("One.", "Another.", StringComparison.Ordinal));
        var changed = await Desk_(Recommendable.Recommend, "TST-PL-1", mark, "Fine.");

        Assert.True(own.Refused, own.Text);
        Assert.Contains("your own plan", own.Text, StringComparison.Ordinal);
        Assert.Equal(mark, rewritten);
        Assert.True(changed.Refused, changed.Text);
    }

    [Fact]
    public async Task A_waiting_landing_is_recommended_by_its_gates_address_and_not_by_the_plans()
    {
        _repo.ConfigureUserName("test");
        Plan(Text);
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 100_000, ["src/**", "tests/**"], TimeProvider.System);
        var driver = _repo.DriverWithChecks(new FakeProvider(Script(Passing)));
        Assert.Equal(TaskOutcome.Approved, (await driver.StartAsync(Direct, new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] })).Outcome);
        var log = new PlanLog(_repo.Root, One);
        var tip = _repo.Source.Open(_repo.Root, new("test", "test@localhost")).ResolveBranch("tst/pl-1");
        log.Append(TimeProvider.System, _ => new LandingChecked { Gate = "b", Commit = tip });
        var before = log.Read().Count;

        var byPlan = await Desk_(Recommendable.Read, "TST-PL-1");
        var read = await Specialist(Recommendable.Read, "TST-PL-1b");
        var made = await Specialist(Recommendable.Recommend, "TST-PL-1b", Mark(read), "The work is as planned.");
        var notWaiting = await Desk_(Recommendable.Read, "TST-TK-1");
        var recommended = await Desk_(Recommendable.Recommend, "TST-TK-1", Mark(read), "Fine.");

        Assert.Contains("does not wait", recommended.Text, StringComparison.Ordinal);
        Assert.True(recommended.Refused, recommended.Text);
        Assert.True(byPlan.Refused);
        Assert.Contains("TST-PL-1b", byPlan.Text, StringComparison.Ordinal);
        Assert.Contains("> Land.", read.Text, StringComparison.Ordinal);
        Assert.False(made.Refused, made.Text);
        Assert.True(notWaiting.Refused, notWaiting.Text);
        Assert.Equal(before, log.Read().Count);
    }
}
