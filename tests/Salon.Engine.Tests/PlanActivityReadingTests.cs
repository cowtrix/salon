using Salon.Core;
using Salon.Engine;

namespace Salon.Engine.Tests;

/// <summary>What the server finds to hold a plan, which the plan's log does not say.</summary>
public class PlanActivityReadingTests : IDisposable
{
    private const string Document = "docs/salon/plans/TST-PL-1-one.md";
    private const string Text = "Territory: src/**\n\n- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n";

    private static readonly Address One = new("TST", "PL", 1);

    private readonly SimulatedTestRepo _repo = new(SimulatedTestRepo.DefaultConfig with { Running = 1 });
    private readonly TempFolder _data = new();

    public PlanActivityReadingTests()
    {
        _repo.Write(Document, Text);
        _repo.Commit("Plan");
        _repo.CreateBranch(One.Branch);
    }

    public void Dispose()
    {
        _repo.Dispose();
        _data.Dispose();
    }

    private string? Said(string text = Text)
    {
        var document = Plans.Read(One, text);
        var state = PlanState.Fold(
        [
            new PlanApproved
            {
                Seq = 1,
                At = DateTimeOffset.UnixEpoch,
                Plan = One.ToString(),
                Branch = One.Branch,
                Document = Document,
                Base = _repo.Resolve(One.Branch),
                Into = "main",
                Steps = [.. Plans.Read(One, Text).Steps.Select(ApprovedStep.Of)],
                Budget = 1000,
                Territory = ["src/**"],
            },
        ]);
        static bool Met(After after) => false;
        return PlanActivityReading.Tell(PlanLandings.Open(_repo.Root, _repo.Source), _repo.Source, PlanView.Of(document, state, "", Met), document, state, Met,
            _repo.Resolve(One.Branch), _repo.Resolve("main"), _data.Path, "key").Doing?.What;
    }

    /// <summary>The repository's branch gets a commit the plan's lacks, and the plan's is checked out.</summary>
    private void CheckOutThePlanBehind()
    {
        _repo.Write("src/moved.txt", "moved");
        _repo.Commit("Moved");
        _repo.CheckOutBranch(One.Branch);
    }

    [Fact]
    public void A_step_the_owner_was_told_of_and_has_not_briefed_waits_for_the_brief()
    {
        Assert.Null(Said());

        var settings = new ConversationSettings(OwnerRoom.Folder(_data.Path, "key", One), _repo.Root, "", "");
        var line = TestEngine.Conversations().Say(settings, ConversationState.Salon, "Step a is ready.");
        TestEngine.Conversations().Record(settings, new OwnerTold { Key = Owner.ReadyKey("TST-PL-1a"), Line = line });

        Assert.Equal("Waiting for the owner's brief", Said());
    }

    [Fact]
    public void A_ready_step_waits_for_a_free_place_while_as_many_tasks_run_as_may()
    {
        var folder = Path.Combine(_repo.TasksDirectory, "other");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "workflow.json"), SalonJson.Serialize(Templates.Load("reviewed")));
        File.WriteAllLines(Path.Combine(folder, "events.jsonl"),
            [SalonJson.SerializeEvent(new TaskStarted { TaskId = "other", WorkflowId = "reviewed", BaseCommit = "c0", TaskBranch = "salon/other", Seq = 1, At = DateTimeOffset.UnixEpoch })]);

        using var driven = TaskLock.Take(folder, "other");

        Assert.Equal("Waiting for a free place", Said());
    }

    [Theory]
    [InlineData(Text)]
    // The same plan with its gate reached, where no step is ready.
    [InlineData("Territory: src/**\n\n- [x] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n")]
    public void A_checked_out_plan_branch_that_is_behind_is_what_holds_the_plan(string text)
    {
        CheckOutThePlanBehind();

        Assert.Equal("Plan's branch is checked out, main not taken in", Said(text));
    }
}
