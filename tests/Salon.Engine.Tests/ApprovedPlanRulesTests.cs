using Salon.Cli;
using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>A plan approved before a rule was added is not held to it, and what is approved or changed since is.</summary>
public class ApprovedPlanRulesTests
{
    private const string Old = "docs/salon/plans/TST-PL-1-old.md";
    private const string Later = "docs/salon/plans/TST-PL-2-later.md";
    private const string LongTitle = "**A title that runs far past the forty characters.**";
    private const string OldText = $"Territory: src/**\n\n- [ ] [[a]] {LongTitle} One.\n- [ ] [[b]] {{after a; gate}} Land.\n";
    private const string LaterText = "Territory: src/**\n\n- [ ] [[a]] {after TST-PL-1a} Two.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static readonly Address One = new("TST", "PL", 1);
    private static readonly Address Two = new("TST", "PL", 2);

    /// <summary>The first plan is recorded as approved with a title that an approval now refuses.</summary>
    private static SimulatedTestRepo ApprovedBeforeTheRule(string text = OldText)
    {
        var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Old, text);
        repo.Write(Later, LaterText);
        repo.Commit("Plans");
        repo.CreateBranch(One.Branch);
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new PlanApproved
        {
            Plan = One.ToString(),
            Branch = One.Branch,
            Document = Old,
            Base = repo.Head(),
            Into = repo.CheckedOutBranch()!,
            Steps = [.. Plans.Read(One, text).Steps.Select(ApprovedStep.Of)],
            Budget = 100_000,
            Territory = ["src/**"],
        });
        return repo;
    }

    private static Salon.SourceControl.IRepository Source(SimulatedTestRepo repo) => PlanLandings.Open(repo.Root, repo.Source);

    private static void Approve(SimulatedTestRepo repo, Address plan) =>
        PlanApprovals.Approve(repo.Root, repo.Source, plan, 1000, ["src/**"], TimeProvider.System);

    private static async Task<(int ExitCode, string Output)> PlansCheck(string worktree, string root)
    {
        var (exit, output, _) = await CheckRuns.RunAsync(
            new SalonConfig(), Plans.CheckName, worktree, root, () => null, new SimulatedChecks(), null, null, null, "t", "check", null, null, CancellationToken.None);
        return (exit, output);
    }

    [Fact]
    public async Task An_approved_plan_is_not_refused_for_a_title_that_is_now_too_long()
    {
        using var repo = ApprovedBeforeTheRule();
        using var worktree = new TempFolder();
        Directory.CreateDirectory(Path.Combine(worktree.Path, Plans.Folder));
        File.WriteAllText(Path.Combine(worktree.Path, Old), OldText);

        var said = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).Run());
        Assert.Contains("2 plans read, nothing refused.", said.ToString());
        Assert.Equal((0, "1 plan read, nothing refused."), await PlansCheck(worktree.Path, repo.Root));
    }

    private const string RedundantText = "Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a} Two.\n- [ ] [[c]] {after a, b} Three.\n- [ ] [[d]] {after c; gate} Land.\n";

    [Fact]
    public async Task An_approved_plan_is_not_refused_for_a_wait_that_is_now_redundant()
    {
        using var repo = ApprovedBeforeTheRule(RedundantText);
        using var worktree = new TempFolder();
        Directory.CreateDirectory(Path.Combine(worktree.Path, Plans.Folder));
        File.WriteAllText(Path.Combine(worktree.Path, Old), RedundantText);

        var said = new StringWriter();
        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, said, repo.Source).Run());
        Assert.Contains("2 plans read, nothing refused.", said.ToString());
        Assert.Equal((0, "1 plan read, nothing refused."), await PlansCheck(worktree.Path, repo.Root));
    }

    [Fact]
    public void A_change_is_refused_for_a_redundant_wait_it_adds_and_not_for_one_that_was_there()
    {
        using var repo = ApprovedBeforeTheRule(RedundantText);

        var (refused, refusals) = PlanChanges.Propose(Source(repo), One, "- [ ] [[e]] {after a, b} Four.", null, 0, "More.", TimeProvider.System);
        Assert.Null(refused);
        Assert.StartsWith("Step e on line 6 comes after a, and also after b", Assert.Single(refusals));

        var (change, none) = PlanChanges.Propose(Source(repo), One, "- [ ] [[e]] {after c} Four.", null, 0, "More.", TimeProvider.System);
        Assert.Empty(none);
        PlanChanges.Approve(Source(repo), One, change!.Number, TimeProvider.System);
        Assert.Contains("[[e]]", repo.Show(One.Branch, Old));
    }

    [Fact]
    public async Task A_plan_not_approved_is_refused_for_its_long_title_as_ever()
    {
        using var repo = new SimulatedTestRepo();
        repo.ConfigureUserName("test");
        repo.Write(Old, OldText);
        repo.Commit("A plan");

        var said = new StringWriter();
        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(repo.Root, said, repo.Source).Run());
        Assert.Contains("title is", said.ToString());
        Assert.Equal(1, (await PlansCheck(repo.Root, repo.Root)).ExitCode);
        Assert.Contains("title is", Assert.Throws<SalonSetupException>(() => Approve(repo, One)).Message);
    }

    [Fact]
    public void A_later_plan_is_approved_after_an_older_one_that_a_new_rule_would_refuse()
    {
        using var repo = ApprovedBeforeTheRule();

        Approve(repo, Two);

        Assert.True(new PlanLog(repo.Root, Two).State().Approved);
    }

    [Fact]
    public void An_approved_plan_that_has_ended_is_not_held_to_the_rule_either()
    {
        using var repo = ApprovedBeforeTheRule();
        new PlanLog(repo.Root, One).Append(TimeProvider.System, _ => new PlanDeclined { Commit = "c", Tag = "t" });

        Assert.Equal(Program.Ok, TestEngine.PlanCheck(repo.Root, new StringWriter(), repo.Source).Run());
        Approve(repo, Two);
    }

    [Fact]
    public void A_circle_through_an_approved_plan_is_still_refused()
    {
        using var repo = ApprovedBeforeTheRule("- [ ] [[a]] {after TST-PL-2b} One.\n- [ ] [[b]] {after a; gate} Land.\n");

        var said = new StringWriter();
        Assert.Equal(Program.Invalid, TestEngine.PlanCheck(repo.Root, said, repo.Source).Run());
        Assert.Contains("circle through more than one plan", said.ToString());
        Assert.Contains("circle through more than one plan", Assert.Throws<SalonSetupException>(() => Approve(repo, Two)).Message);
    }

    [Fact]
    public void A_change_is_refused_for_a_long_title_it_adds_and_not_for_one_that_was_there()
    {
        using var repo = ApprovedBeforeTheRule();

        var (refused, refusals) = PlanChanges.Propose(Source(repo), One, $"- [ ] [[c]] {{after a}} {LongTitle} Three.", null, 0, "More.", TimeProvider.System);
        Assert.Null(refused);
        Assert.StartsWith("Step c's title is", Assert.Single(refusals));

        var (change, none) = PlanChanges.Propose(Source(repo), One, "- [ ] [[c]] {after a} Three.", null, 0, "More.", TimeProvider.System);
        Assert.Empty(none);
        PlanChanges.Approve(Source(repo), One, change!.Number, TimeProvider.System);
        Assert.Contains("[[c]]", repo.Show(One.Branch, Old));
    }
}
