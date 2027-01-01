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

    /// <param name="repo">Where the running plans' branches are; null for a check that reads none.</param>
    /// <param name="writes">The plans the task writes.</param>
    private static async Task<(int ExitCode, string Output)> PlansCheck(string worktree, string root, SimulatedTestRepo? repo = null, params Address[] writes)
    {
        var (exit, output, _) = await CheckRuns.RunAsync(
            new SalonConfig(), Plans.CheckName, worktree, root, () => repo is null ? null : Source(repo), new SimulatedChecks(), null, null, null, "t", "check", () => false, null, null, CancellationToken.None,
            writes: writes);
        return (exit, output);
    }

    /// <summary>A task's worktree, which has the plans' documents as given and none of their logs.</summary>
    private static TempFolder Worktree(string first, string second)
    {
        var worktree = new TempFolder();
        Directory.CreateDirectory(Path.Combine(worktree.Path, Plans.Folder));
        File.WriteAllText(Path.Combine(worktree.Path, Old), first);
        File.WriteAllText(Path.Combine(worktree.Path, Later), second);
        return worktree;
    }

    private const string Running = "Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private const string WaitsOnTwo = "Territory: src/**\n\n- [ ] [[a]] {after TST-PL-2b} One.\n- [ ] [[b]] {after a; gate} Land.\n";

    /// <summary>Moves the running plan's branch to a commit with this document, which no worktree here has.</summary>
    private static void ChangeOnBranch(SimulatedTestRepo repo, string text)
    {
        repo.DeleteBranch(One.Branch);
        repo.Write(Old, text);
        repo.Commit("A change to the running plan");
        repo.CreateBranch(One.Branch);
    }

    [Fact]
    public async Task A_task_is_refused_for_a_circle_that_only_the_running_plans_branch_shows()
    {
        using var repo = ApprovedBeforeTheRule(Running);
        ChangeOnBranch(repo, WaitsOnTwo);
        using var worktree = Worktree(Running, LaterText);

        var (exit, output) = await PlansCheck(worktree.Path, repo.Root, repo, Two);

        Assert.Equal(1, exit);
        Assert.StartsWith("TST-PL-1: These steps come after one another in a circle through more than one plan", output);
    }

    [Fact]
    public async Task A_task_reads_the_plan_it_writes_from_its_worktree_though_the_plan_is_running()
    {
        using var repo = ApprovedBeforeTheRule(Running);
        ChangeOnBranch(repo, WaitsOnTwo);
        using var worktree = Worktree(Running, LaterText);

        Assert.Equal((0, "2 plans read, nothing refused."), await PlansCheck(worktree.Path, repo.Root, repo, One));
    }

    [Fact]
    public async Task A_running_plan_whose_branch_cannot_be_read_is_read_from_the_worktree_and_named()
    {
        using var repo = ApprovedBeforeTheRule(Running);
        repo.DeleteBranch(One.Branch);
        using var worktree = Worktree(Running, LaterText);

        var (exit, output) = await PlansCheck(worktree.Path, repo.Root, repo, Two);

        Assert.Equal(0, exit);
        Assert.StartsWith("TST-PL-1 cannot be read as its branch has it, and is read as the worktree has it: ", output);
        Assert.EndsWith("2 plans read, nothing refused.", output);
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
    public void A_change_is_refused_for_a_follow_up_it_adds_without_tell_and_not_for_one_it_makes_of_an_old_step()
    {
        using var repo = ApprovedBeforeTheRule("Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b; human} Try it.\n"
            + "- [ ] [[d]] {after b} Two.\n- [ ] [[e]] {after d; gate} Land the rest.\n");
        // With the later gate dropped, c comes after the last gate and nothing waits on it.
        const string Dropping = "- [ ] [[d]] {after b; dropped} Two.\n- [ ] [[e]] {after d; gate, dropped} Land the rest.";

        var (refused, refusals) = PlanChanges.Propose(Source(repo), One, $"{Dropping}\n- [ ] [[f]] {{after b; human}} Say so.", null, 0, "Less.", TimeProvider.System);
        Assert.Null(refused);
        Assert.StartsWith("Step f on line", Assert.Single(refusals));

        var (change, none) = PlanChanges.Propose(Source(repo), One, Dropping, null, 0, "Less.", TimeProvider.System);
        Assert.Empty(none);
        Assert.NotNull(change);
    }

    [Fact]
    public void A_change_is_refused_for_a_follow_up_it_makes_by_the_human_mark_alone_without_tell()
    {
        using var repo = ApprovedBeforeTheRule("Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] {after b} Try it.\n");

        var (refused, refusals) = PlanChanges.Propose(Source(repo), One, "- [ ] [[c]] {after b; human} Try it.", null, 0, "Yours.", TimeProvider.System);

        Assert.Null(refused);
        Assert.StartsWith("Step c on line", Assert.Single(refusals));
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
        // A draft that waits on a declined plan is refused for that.
        repo.Write(Later, LaterText.Replace(" {after TST-PL-1a}", ""));
        repo.CommitPath(Later, "Without the wait");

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
