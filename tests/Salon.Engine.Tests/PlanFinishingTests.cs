using Salon.Cli;
using Salon.Core;
using Salon.Providers.Fake;
using static Salon.Engine.Tests.SimulatedTestRepo;

namespace Salon.Engine.Tests;

public sealed class PlanFinishingTests : IDisposable
{
    private const string First = "docs/salon/plans/TST-PL-1-first.md";
    private const string Second = "docs/salon/plans/TST-PL-2-second.md";
    private const string Done = "docs/salon/plans/done/";
    private const string Finished = "# A plan\n\n## Steps\n\n- [x] [[a]] Build it.\n- [ ] [[b]] {after a; dropped} Not wanted.\n";
    private const string Unfinished = "# A plan\n\n## Steps\n\n- [x] [[a]] Build it.\n- [ ] [[b]] {after a} Say it.\n";
    private const string Staged = "# A plan\n\n- [ ] [[a]] Work.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static readonly Address One = new("TST", Addresses.Plan, 1);

    private readonly SimulatedTestRepo _repo = new();

    public void Dispose() => _repo.Dispose();

    private (int Code, string Said) Finish(params string[] addresses)
    {
        var output = new StringWriter();
        var code = TestEngine.PlanCheck(_repo.Root, output, _repo.Source).Finish(addresses);
        return (code, output.ToString());
    }

    private void Committed(string path, string text)
    {
        _repo.Write(path, text);
        _repo.Commit($"Add {path}");
    }

    private void Log(PlanEvent @event) => new PlanLog(_repo.Root, new Address("TST", Addresses.Plan, 1)).Append(TimeProvider.System, _ => @event);

    [Fact]
    public void Finished_plans_move_to_done_in_one_commit_that_names_each_and_are_still_read()
    {
        Committed(First, Finished);
        Committed(Second, Finished);

        var (code, said) = Finish("TST-PL-1", "TST-PL-2");

        Assert.True(code == Program.Ok, said);
        Assert.False(File.Exists(Path.Combine(_repo.Root, First)));
        Assert.True(_repo.BranchHas("main", Done + "TST-PL-1-first.md"));
        Assert.True(_repo.BranchHas("main", Done + "TST-PL-2-second.md"));
        Assert.False(_repo.BranchHas("main", Second));
        Assert.Equal(["TST-PL-1", "TST-PL-2"], CurrentPlans.Read(_repo.Root, () => PlanLandings.Open(_repo.Root, _repo.Source)).Plans.Select(p => p.Document.Address.ToString()));
        Assert.Equal(2, PlanFiles.HighestNumber(_repo.Root, "TST"));
        // A plan that waits on one of these reads it at a commit by the path it was approved at.
        var repository = PlanLandings.Open(_repo.Root, _repo.Source);
        Assert.NotNull(PlanFiles.ReadAt(repository, repository.Head(), First));
    }

    [Fact]
    public void A_declined_plan_is_read_as_declined_and_its_address_is_not_given_again()
    {
        Committed("docs/salon/plans/declined/TST-PL-3-third.md", Unfinished);

        Assert.Equal(["docs/salon/plans/declined/TST-PL-3-third.md"], PlanFiles.PathsOf(_repo.Root, new Address("TST", Addresses.Plan, 3)));
        var plan = Assert.Single(PlanFiles.Read(_repo.Root));
        Assert.True(plan.Declined);
        Assert.False(plan.Finished);
        Assert.Equal(3, PlanFiles.HighestNumber(_repo.Root, "TST"));
    }

    [Fact]
    public void A_plan_landed_by_a_squash_whose_branch_is_at_the_join_is_finished()
    {
        _repo.ConfigureUserName("test");
        Committed(First, Finished);
        Log(new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = First, Base = _repo.Head(), Into = "main", Steps = [], Budget = 1000, Territory = [] });
        _repo.CreateBranchAt("tst/pl-1", _repo.MakeCommit(_repo.Head(), new Dictionary<string, string?> { ["src/new.txt"] = "new" }, "Work"));
        SquashedLanding.Of(_repo, new Address("TST", Addresses.Plan, 1), "b");

        var (code, said) = Finish("TST-PL-1");

        Assert.True(code == Program.Ok, said);
    }

    [Fact]
    public async Task A_plan_is_moved_to_done_by_the_landing_that_leaves_it_no_step()
    {
        Approved(Staged);

        var landed = await LandAsync();

        Assert.Empty(landed.NotFinished);
        Assert.False(_repo.BranchHas("main", First));
        Assert.True(_repo.BranchHas("main", Done + "TST-PL-1-first.md"));
    }

    [Fact]
    public async Task A_plan_with_a_human_step_left_stays_until_that_step_is_marked_done()
    {
        // Before the gate, so no follow-up: the landing leaves it to the person.
        Approved(Staged + "- [ ] [[c]] {after a; human} Look.\n");
        await LandAsync();
        Assert.True(_repo.BranchHas("main", First));

        var output = new StringWriter();
        var code = TestEngine.PlanCheck(_repo.Root, output, _repo.Source).Done("TST-PL-1c", "");

        Assert.True(code == Program.Ok, output.ToString());
        Assert.False(_repo.BranchHas("main", First));
        Assert.True(_repo.BranchHas("main", Done + "TST-PL-1-first.md"));
    }

    [Fact]
    public async Task A_plan_that_cannot_be_moved_at_its_last_landing_stays_landed_and_is_finished_later()
    {
        Approved(Staged);

        var landed = await LandAsync(before: () => _repo.StartBranch("other"));

        Assert.StartsWith("TST-PL-1 is finished, and was not moved to plans/done: main is not checked out.", Assert.Single(landed.NotFinished));
        Assert.Equal("b", Assert.Single(new PlanLog(_repo.Root, One).State().Landed).Gate);
        Assert.True(_repo.BranchHas("main", First));
        _repo.CheckOutBranch("main");
        var (code, said) = Finish("TST-PL-1");
        Assert.True(code == Program.Ok, said);
    }

    [Fact]
    public async Task A_change_that_drops_the_last_open_steps_brings_the_document_across_and_moves_the_plan()
    {
        Approved(Staged + "- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n");
        await LandAsync();
        var repository = PlanLandings.Open(_repo.Root, _repo.Source);
        var (_, refusals) = PlanChanges.Propose(repository, One, "- [ ] [[c]] {dropped} Three.\n- [ ] [[d]] {after c; dropped; gate} Land.\n", null, 0, "Not wanted.", TimeProvider.System);
        Assert.Empty(refusals);

        PlanChanges.Approve(repository, One, 1, TimeProvider.System);

        Assert.False(_repo.BranchHas("main", First));
        var document = Plans.Read(One, _repo.Show("main", Done + "TST-PL-1-first.md"));
        Assert.True(document.Find("c") is { Dropped: true } && document.Find("d") is { Dropped: true }, _repo.Show("main", Done + "TST-PL-1-first.md"));
        Assert.True(repository.IsAncestor(repository.ResolveBranch("tst/pl-1"), _repo.Head()));
    }

    [Fact]
    public async Task A_change_that_finishes_a_plan_whose_branch_holds_other_work_says_why_and_leaves_it()
    {
        Approved(Staged + "- [ ] [[c]] Three.\n- [ ] [[d]] {after c; gate} Land.\n");
        await LandAsync();
        var repository = PlanLandings.Open(_repo.Root, _repo.Source);
        var tip = repository.ResolveBranch("tst/pl-1");
        repository.AdvanceBranch("tst/pl-1", _repo.MakeCommit(tip, new Dictionary<string, string?> { ["src/new.txt"] = "new" }, "Work"), tip);
        PlanChanges.Propose(repository, One, "- [ ] [[c]] {dropped} Three.\n- [ ] [[d]] {after c; dropped; gate} Land.\n", null, 0, "Not wanted.", TimeProvider.System);

        TestEngine.Of<PlanChanges>(_repo.Source).Approve(repository, One, 1, out var notFinished);

        Assert.StartsWith("TST-PL-1 is finished, and was not moved to plans/done: tst/pl-1 holds work that is not on main", Assert.Single(notFinished));
        Assert.Null(new PlanLog(_repo.Root, One).State().Change);
        Assert.True(_repo.BranchHas("main", First));
        Assert.False(_repo.BranchHas("main", "src/new.txt"));
    }

    private void Approved(string text)
    {
        _repo.ConfigureUserName("test");
        Committed(First, text);
        PlanApprovals.Approve(_repo.Root, _repo.Source, One, 1000, ["src/**", "tests/**"], TimeProvider.System);
    }

    /// <summary>Builds step a in a task, checks the plan's branch and approves the landing at gate b.</summary>
    private async Task<Landed> LandAsync(Action? before = null)
    {
        await _repo.DriverWithChecks(new FakeProvider(Script(Passing)))
            .StartAsync(Templates.Load("direct"), new TaskOptions { TaskId = "t", Steps = ["TST-PL-1a"] });
        var scheduler = TestEngine.PlanScheduler(_repo.Root, _repo.Source, new SimulatedChecks());
        scheduler.Next(DateTimeOffset.UtcNow);
        Assert.Null(await scheduler.CheckAsync(One));
        before?.Invoke();
        var landed = PlanLandings.Approve(PlanLandings.Open(_repo.Root, _repo.Source), One, TimeProvider.System, _repo.Source);
        Assert.NotNull(landed.Commit);
        return landed;
    }

    [Theory]
    [InlineData("TST-PL-1: no document in docs/salon/plans/ has this address.")]
    [InlineData("it is finished already", Done + "TST-PL-1-first.md")]
    [InlineData("it was declined: docs/salon/plans/declined/TST-PL-1-first.md. Leave it out.", "docs/salon/plans/declined/TST-PL-1-first.md")]
    [InlineData("both have its address", First, "docs/salon/plans/TST-PL-1-again.md")]
    public void A_plan_without_just_one_document_to_move_is_refused(string says, params string[] documents)
    {
        foreach (var document in documents)
        {
            Committed(document, Finished);
        }

        var (code, said) = Finish("TST-PL-1");

        Assert.Equal(Program.Invalid, code);
        Assert.Contains(says, said);
    }

    [Fact]
    public void A_step_left_open_refuses_every_plan_named()
    {
        Committed(First, Finished);
        Committed(Second, Unfinished);
        var head = _repo.Head();

        var (code, said) = Finish("TST-PL-1", "TST-PL-2");

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("TST-PL-2: step b is neither ticked nor dropped", said);
        Assert.Equal(head, _repo.Head());
        Assert.True(File.Exists(Path.Combine(_repo.Root, First)));
    }

    [Fact]
    public void A_box_that_is_not_read_as_a_step_is_refused_for_it_may_be_one_left_to_do()
    {
        Committed(First, "# A plan\n\n- [ ] **a. Build it.**\n");

        var (code, said) = Finish("TST-PL-1");

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("not every step of", said);
    }

    [Fact]
    public void A_document_with_changes_not_committed_is_refused()
    {
        Committed(First, Finished);
        _repo.Write(First, Finished + "\nOne more word.\n");

        var (code, said) = Finish("TST-PL-1");

        Assert.Equal(Program.Invalid, code);
        Assert.Contains("has changes that are not committed", said);
    }

    [Theory]
    [InlineData("task", "is under way")]
    [InlineData("change", "change 1 waits on you")]
    [InlineData("landing", "a landing waits at gate c")]
    [InlineData("branch", "holds work that is not on main")]
    public void An_approved_plan_that_still_holds_something_is_refused(string holds, string says)
    {
        Committed(First, Finished);
        Log(new PlanApproved { Plan = "TST-PL-1", Branch = "tst/pl-1", Document = First, Base = _repo.Head(), Into = "main", Steps = [], Budget = 1000, Territory = [] });
        switch (holds)
        {
            case "task":
                Log(new TaskDispatched { TaskId = "20261212-0001-reviewed", Address = "TST-TK-1", Steps = ["a"] });
                break;
            case "change":
                Log(new ChangeProposed { Change = 1, Lines = "A step more" });
                break;
            case "landing":
                Log(new LandingChecked { Gate = "c", Commit = _repo.Head() });
                break;
            default:
                _repo.CreateBranchAt("tst/pl-1", _repo.MakeCommit(_repo.Head(), new Dictionary<string, string?> { ["src/new.txt"] = "new" }, "Work"));
                break;
        }

        var (code, said) = Finish("TST-PL-1");

        Assert.Equal(Program.Invalid, code);
        Assert.Contains(says, said);
    }
}
