using Salon.Cli;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

public class PlanApprovalTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly string[] Territory = ["src/**", "tests/**"];

    private const string Steps = "# A plan\n\n- [x] [[a]] One.\n- [ ] [[b]] {after a; human} Ask.\n- [ ] [[c]] {dropped} No.\n- [ ] [[d]] {after a; gate} Land.\n";

    private static SimulatedTestRepo Repo(string text = Steps, bool commit = true)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write("docs/salon/plans/TST-PL-1-first.md", text);
        if (commit)
        {
            repo.Commit("A plan");
        }

        return repo;
    }

    private static PlanApproved Approve(SimulatedTestRepo repo, long budget = 1000, string[]? territory = null, Address? plan = null) =>
        PlanApprovals.Approve(repo.Root, repo.Source, plan ?? One, budget, territory ?? Territory, TimeProvider.System);

    private static string Refused(SimulatedTestRepo repo, long budget = 1000, string[]? territory = null, Address? plan = null)
    {
        var refused = Assert.Throws<SalonSetupException>(() => Approve(repo, budget, territory, plan));
        Assert.Empty(new PlanLog(repo.Root, plan ?? One).Read());
        Assert.False(Directory.Exists(new PlanLog(repo.Root, plan ?? One).Directory));
        return refused.Message;
    }

    [Fact]
    public void Approving_records_the_steps_the_budget_and_the_territory_and_cuts_the_plans_branch()
    {
        using var repo = Repo();
        var head = repo.Head();

        var approved = Approve(repo);

        var state = new PlanLog(repo.Root, One).State();
        Assert.True(state.Approved);
        Assert.Equal(("TST-PL-1", "tst/pl-1", head, repo.CheckedOutBranch(), 1000L, "test"), (state.Plan, state.Branch, state.Base, state.Into, state.Budget, state.ApprovedBy));
        Assert.Equal(Territory, state.Territory);
        Assert.Equal(head, repo.Rev("tst/pl-1"));
        Assert.Equal(head, repo.Head());
        Assert.Equal(1, approved.Seq);
        Assert.Equal(approved.At, state.ApprovedAt);
        Assert.InRange(approved.At, DateTimeOffset.UtcNow.AddMinutes(-1), DateTimeOffset.UtcNow);
        Assert.Equal(["a", "b", "c", "d"], state.Steps.Select(s => s.Letter));
        var (a, b, c, d) = (state.Steps[0], state.Steps[1], state.Steps[2], state.Steps[3]);
        Assert.Equal("One.", a.Text);
        Assert.Empty(a.After);
        Assert.True(b.Human);
        Assert.Equal(["TST-PL-1a"], b.After);
        Assert.Equal((true, false, true), (c.Dropped, c.Ticked, a.Ticked));
        Assert.True(d.Gate);
        Assert.Equal(["TST-PL-1a"], d.After);
    }

    [Fact]
    public void The_log_is_in_the_plans_own_folder_and_an_agent_may_not_write_there()
    {
        using var repo = Repo();

        Approve(repo);

        Assert.True(File.Exists(Path.Combine(repo.Root, "docs", "salon", "plan-runs", "TST-PL-1", "events.jsonl")));
        Assert.True(Policy.IsProtected(Policy.BuiltInProtectedPaths, "docs/salon/plan-runs/TST-PL-1/events.jsonl"));
        Assert.True(Policy.IsProtected(Policy.BuiltInProtectedPaths, "docs/salon/plan-runs/TST-PL-1/summary.md"));
    }

    [Fact]
    public void A_declined_plan_is_not_approved_and_nothing_is_changed()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write("docs/salon/plans/declined/TST-PL-1-first.md", Steps);
        repo.Commit("A declined plan");
        var head = repo.Head();

        var said = Refused(repo);

        Assert.Equal("Plan TST-PL-1 was declined, and a declined plan is not approved. Its document is docs/salon/plans/declined/TST-PL-1-first.md.", said);
        Assert.Equal(head, repo.Head());
    }

    [Fact]
    public void A_plan_is_approved_once()
    {
        using var repo = Repo();
        Approve(repo);

        var refused = Assert.Throws<SalonSetupException>(() => Approve(repo, budget: 5));

        Assert.Contains("approved already", refused.Message);
        Assert.Equal(1000, Assert.Single(new PlanLog(repo.Root, One).Read().OfType<PlanApproved>()).Budget);
    }

    [Theory]
    [InlineData("- [ ] [[a]] One.\n", "must be a gate")]
    [InlineData("- [ ] [[a]] {after k} One.\n- [ ] [[b]] {gate} Land.\n", "comes after k")]
    [InlineData("- [ ] [[a]] {after TST-PL-9a} One.\n- [ ] [[b]] {gate} Land.\n", "no plan TST-PL-9")]
    [InlineData("- [x] [[a]] One.\n- [x] [[b]] {gate} Land.\n", "no step left to run")]
    public void A_plan_its_check_refuses_is_not_approved(string text, string why)
    {
        using var repo = Repo(text);

        Assert.Contains(why, Refused(repo));
        Assert.Throws<Salon.SourceControl.SourceControlException>(() => repo.Rev("tst/pl-1"));
    }

    [Fact]
    public void A_plan_that_comes_after_a_plan_no_gate_lands_is_not_approved()
    {
        using var repo = Repo("- [ ] [[a]] {after TST-PL-2a} One.\n- [ ] [[b]] {gate} Land.\n", commit: false);
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "- [ ] [[b]] {gate} Land.\n- [ ] [[a]] {human} Ask.\n");
        repo.Commit("Two plans");

        Assert.Contains("no gate that waits on it", Refused(repo));
    }

    [Theory]
    [InlineData("- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n- [ ] [[c]] {bogus} Two.\n", "TST-PL-2: ")]
    [InlineData("- [ ] [[a]] {after TST-PL-3a} One.\n- [ ] [[b]] {gate} Land.\n", "TST-PL-3: ")]
    public void A_plan_is_not_approved_while_any_plan_it_waits_on_is_refused_however_far_down(string second, string why)
    {
        using var repo = Repo("- [ ] [[a]] {after TST-PL-2a} One.\n- [ ] [[b]] {gate} Land.\n", commit: false);
        repo.Write("docs/salon/plans/TST-PL-2-second.md", second);
        repo.Write("docs/salon/plans/TST-PL-3-third.md", "- [ ] [[b]] {gate} Land.\n- [ ] [[a]] {human} Ask.\n");
        repo.Write("docs/salon/plans/TST-PL-4-apart.md", "- [ ] [[a]] {bogus} Nothing waits on this.\n");
        repo.Commit("Plans");

        Assert.Contains(why, Refused(repo));
    }

    [Fact]
    public void A_refused_plan_that_nothing_of_this_one_waits_on_does_not_stop_it()
    {
        using var repo = Repo(commit: false);
        repo.Write("docs/salon/plans/TST-PL-4-apart.md", "- [ ] [[a]] {bogus} Nothing waits on this.\n");
        repo.Commit("Plans");

        Approve(repo);
    }

    [Fact]
    public void A_plan_it_waits_on_is_read_as_committed_too()
    {
        using var repo = Repo("- [ ] [[a]] {after TST-PL-2a} One.\n- [ ] [[b]] {gate} Land.\n", commit: false);
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "- [ ] [[b]] {gate} Land.\n- [ ] [[a]] {human} Ask.\n");
        repo.Commit("Plans");
        repo.Write("docs/salon/plans/TST-PL-2-second.md", "- [ ] [[a]] One.\n- [ ] [[b]] {gate} Land.\n");

        Assert.Contains("TST-PL-2-second.md has changes that are not committed", Refused(repo));
    }

    private const string Needing = "- [ ] [[a]] {after TST-PL-2c} One.\n- [ ] [[b]] {after a; gate} Land.\n";
    private const string Needed = "docs/salon/plans/TST-PL-2-second.md";
    private static readonly Address Two = new("TST", "PL", 2);

    /// <summary>The first plan needs a step of the second, which is approved and has that step on its branch alone.</summary>
    private static SimulatedTestRepo NeedingABranch()
    {
        var repo = Repo(Needing, commit: false);
        repo.Write(Needed, "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.Commit("Plans");
        Approve(repo, plan: Two);
        var source = PlanLandings.Open(repo.Root, repo.Source);
        var (change, refusals) = PlanChanges.Propose(source, Two, "- [ ] [[c]] Three.\n- [ ] [[b]] {after a, c; gate} Land.", null, 0, "One more.", TimeProvider.System);
        Assert.Empty(refusals);
        PlanChanges.Approve(source, Two, change!.Number, TimeProvider.System);
        Assert.DoesNotContain("[[c]]", File.ReadAllText(Path.Combine(repo.Root, Needed)));
        return repo;
    }

    [Fact]
    public void Changes_not_committed_to_the_checkouts_copy_of_a_plan_read_from_its_branch_do_not_stop_an_approval()
    {
        using var repo = NeedingABranch();
        repo.Write(Needed, "- [ ] [[a]] {bogus} Not what is read.\n");

        Approve(repo);
    }

    [Fact]
    public void A_needed_plan_that_has_ended_is_read_from_the_checkout()
    {
        using var repo = NeedingABranch();
        new PlanLog(repo.Root, Two).Append(TimeProvider.System, _ => new PlanDeclined { Commit = "c", Tag = "t" });

        Assert.Contains("comes after TST-PL-2c, which is not a step of TST-PL-2", Refused(repo));

        repo.Write(Needed, "- [ ] [[c]] Three.\n- [ ] [[b]] {after c; gate} Land.\n");
        Assert.Contains("TST-PL-2-second.md has changes that are not committed", Refused(repo));
    }

    [Fact]
    public void A_plan_is_not_approved_while_a_plan_it_needs_cannot_be_read_from_its_branch()
    {
        using var repo = NeedingABranch();
        var source = PlanLandings.Open(repo.Root, repo.Source);
        source.DeleteBranch("tst/pl-2", source.ResolveBranch("tst/pl-2"));

        Assert.Contains("TST-PL-2, which this plan needs, cannot be read as its branch has it", Refused(repo));

        var said = new StringWriter();
        TestEngine.PlanCheck(repo.Root, said, repo.Source).Run();
        Assert.Contains("TST-PL-2 is left out of what runs side by side, and read as the checkout has it", said.ToString());
    }

    [Fact]
    public void The_check_reads_an_approved_plan_from_its_branch()
    {
        using var repo = NeedingABranch();
        repo.Write(Needed, "- [ ] [[a]] {bogus} Not what is read.\n");
        var said = new StringWriter();

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).Run());

        Assert.Contains("2 plans read, nothing refused.", said.ToString());
    }

    [Fact]
    public void A_change_to_a_plan_reads_the_other_approved_plans_from_their_branches()
    {
        using var repo = NeedingABranch();
        repo.Write("docs/salon/plans/TST-PL-3-third.md", "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n");
        repo.CommitPath("docs/salon/plans/TST-PL-3-third.md", "A third plan");
        var three = new Address("TST", "PL", 3);
        Approve(repo, plan: three);

        var (_, refusals) = PlanChanges.Propose(PlanLandings.Open(repo.Root, repo.Source), three, "- [ ] [[a]] {after TST-PL-2c} One.", null, 0, "After that.", TimeProvider.System);

        Assert.Empty(refusals);
    }

    [Fact]
    public void The_marks_of_a_step_are_recorded()
    {
        using var repo = Repo("- [ ] [[a]] {plan; spends} Plan it.\n- [ ] [[b]] {gate} Land.\n");

        var a = Approve(repo).Steps[0];

        Assert.Equal((true, true, false, false, false), (a.Planning, a.Spends, a.Gate, a.Human, a.Dropped));
    }

    [Fact]
    public void A_plan_is_approved_only_as_it_is_committed()
    {
        using var repo = Repo(commit: false);
        Assert.Contains("not committed", Refused(repo));

        repo.Commit("A plan");
        repo.Write("docs/salon/plans/TST-PL-1-first.md", Steps + "- [ ] [[e]] More.\n");
        Assert.Contains("not committed", Refused(repo));
    }

    [Fact]
    public void A_plan_needs_a_budget_a_territory_and_a_branch_to_land_in()
    {
        using var repo = Repo();

        Assert.Contains("budget", Refused(repo, budget: 0));
        Assert.Contains("territory", Refused(repo, territory: []));
        Assert.Contains("protected path", Refused(repo, territory: ["docs/**"]));
        Assert.Contains("no plan TST-PL-7", Refused(repo, plan: new Address("TST", "PL", 7)));

        repo.DetachHead();
        Assert.Contains("no branch", Refused(repo));
    }

    [Fact]
    public void A_branch_of_the_plans_name_that_stands_elsewhere_stops_the_approval_and_one_left_here_is_taken()
    {
        using var repo = Repo();
        var before = repo.Before("HEAD");
        repo.CreateBranch("tst/pl-1");
        repo.MoveBranch("tst/pl-1", before);

        Assert.Contains("tst/pl-1", Refused(repo));

        repo.MoveBranch("tst/pl-1", repo.Head());
        Approve(repo);

        Assert.True(new PlanLog(repo.Root, One).State().Approved);
    }

    [Fact]
    public void Writes_to_a_plans_log_are_numbered_in_turn_and_a_line_cut_short_is_cut_off_with_the_whole_lines_untouched()
    {
        using var repo = Repo();
        Approve(repo);
        var log = new PlanLog(repo.Root, One);
        var whole = File.ReadAllText(log.File).TrimEnd('\n').Replace("\"seq\"", "\"later\":7,\"seq\"") + "\n";
        File.WriteAllText(log.File, whole + "{\"type\":\"planApp");

        Assert.Single(log.Read());
        Assert.Null(log.Append(TimeProvider.System, _ => null));
        var made = log.Append(TimeProvider.System, state => new PlanApproved { Plan = state.Plan!, Branch = "x", Document = "d", Base = "y", Into = "z", Steps = [], Budget = 1, Territory = [] });

        Assert.Equal(2, made!.Seq);
        Assert.Equal([1L, 2L], log.Read().Select(e => e.Seq));
        var text = File.ReadAllText(log.File);
        Assert.StartsWith(whole, text);
        Assert.Equal(2, text.Count(c => c == '\n'));
        Assert.EndsWith("\n", text);
    }

    [Fact]
    public void A_whole_line_that_cannot_be_read_is_an_error_and_not_a_line_to_drop()
    {
        using var repo = Repo();
        Approve(repo);
        var log = new PlanLog(repo.Root, One);
        File.AppendAllText(log.File, "{\"type\":\"somethingLater\",\"seq\":2}\n");
        var before = File.ReadAllText(log.File);

        Assert.ThrowsAny<System.Text.Json.JsonException>(() => log.Read());
        Assert.ThrowsAny<System.Text.Json.JsonException>(() => log.Append(TimeProvider.System, _ => null));
        Assert.Equal(before, File.ReadAllText(log.File));
    }

    [Fact]
    public async Task Two_approvals_at_once_leave_one()
    {
        using var repo = Repo();

        var tries = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Task.Run(() =>
        {
            try
            {
                Approve(repo);
                return true;
            }
            catch (SalonSetupException)
            {
                return false;
            }
        })));

        Assert.Single(tries, done => done);
        Assert.Single(new PlanLog(repo.Root, One).Read());
    }
}
