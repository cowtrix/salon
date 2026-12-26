using Salon.Core;
using Salon.Engine;
using Salon.Providers;

namespace Salon.Engine.Tests;

/// <summary>Waits on a running plan that an approved change has altered on the plan's own branch.</summary>
public class ProposalWaitChangedPlanTests
{
    private static readonly Address Plan = new("TST", "PL", 1);
    private const string PlanFile = "docs/salon/plans/TST-PL-1-waited-on.md";

    private const string PlanText = "Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[c]] {after a; gate} Land.\n";

    private const string ChangedText = "Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[f]] {after a} Added.\n- [ ] [[c]] {after f; gate} Land.\n";

    /// <summary>A Desk beside approved plan TST-PL-1, which lands into "integration" and whose branch alone has step f.</summary>
    private static NoteDesk WithChangedPlan()
    {
        var desk = new NoteDesk();
        var repo = desk.Repo;
        repo.ConfigureUserName("test");
        repo.Write(PlanFile, PlanText);
        repo.Commit("Plan");
        repo.CreateBranch("integration");
        repo.CreateBranch(Plan.Branch);
        new PlanLog(repo.Root, Plan).Append(TimeProvider.System, _ => new PlanApproved
        {
            Plan = Plan.ToString(),
            Branch = Plan.Branch,
            Document = PlanFile,
            Base = repo.Head(),
            Into = "integration",
            Steps = [.. Plans.Read(Plan, PlanText).Steps.Select(ApprovedStep.Of)],
            Budget = 100_000,
            Territory = ["src/**"],
        });
        OnPlanBranch(repo, ChangedText);
        return desk;
    }

    private static void OnPlanBranch(SimulatedTestRepo repo, string text)
    {
        repo.Write(PlanFile, text);
        repo.Commit("Changed");
        repo.MoveBranch(Plan.Branch, repo.Head());
    }

    private static void Land(SimulatedTestRepo repo, string gate)
    {
        var before = repo.Head();
        repo.Write("src/landed.txt", gate);
        repo.Commit("Landed");
        new PlanLog(repo.Root, Plan).Append(TimeProvider.System, _ => new LandingMerged { Gate = gate, Commit = repo.Head(), From = before });
        repo.MoveBranch("integration", repo.Head());
    }

    private static ProposalWaits Waits(NoteDesk desk) => TestEngine.ProposalWaits(desk.Data, "atlas", desk.Repo.Root, desk.Repo.Source);

    private static IEnumerable<string> Due(NoteDesk desk) => Waits(desk).Due().Select(p => p.Asked.Id);

    [Fact]
    public async Task A_proposal_may_wait_on_a_step_only_the_plans_branch_has_and_is_due_once_its_gate_lands()
    {
        using var desk = WithChangedPlan();

        var result = await desk.Result(Desk.ProposeTask, [.. DeskFixture.Propose(), "", "", "", "", "", "TST-PL-1f"]);

        Assert.False(result.Refused, result.Text);
        desk.Host.Record(desk.Room.Settings, new ProposalDecided { Id = "TST-PR-1", Approved = true, Waiting = true });

        // Ticked on the plan's branch, as its merged task leaves it.
        OnPlanBranch(desk.Repo, ChangedText.Replace("- [ ] [[f]]", "- [x] [[f]]"));

        Assert.Equal(AwaitedStanding.NotDone, Waits(desk).StateOf("TST-PL-1f").Standing);
        Assert.Empty(Due(desk));

        Land(desk.Repo, "c");

        Assert.Equal(["TST-PR-1"], Due(desk));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_wait_on_a_running_plan_whose_document_cannot_be_read_on_its_branch_is_unknown_and_says_why(bool branchGone)
    {
        using var desk = WithChangedPlan();
        if (branchGone)
        {
            desk.Repo.DeleteBranch(Plan.Branch);
        }
        else
        {
            File.Delete(Path.Combine(desk.Repo.Root, PlanFile));
            desk.Repo.Commit("Gone");
            desk.Repo.MoveBranch(Plan.Branch, desk.Repo.Head());
        }

        // Step a is in the copy of the branch the plan lands into, which is not to stand in.
        var state = Waits(desk).StateOf("TST-PL-1a");

        Assert.Equal(AwaitedStanding.Unknown, state.Standing);
        Assert.Contains(Plan.Branch, state.Reason);
    }
}
