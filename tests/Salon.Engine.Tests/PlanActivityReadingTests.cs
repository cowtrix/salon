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

    private string? Said(string text = Text) => Told(text).Doing?.What;

    private PlanView Told(string text, params PlanEvent[] since)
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
            .. since,
        ]);
        static bool Met(After after) => false;
        return PlanActivityReading.Tell(PlanLandings.Open(_repo.Root, _repo.Source), _repo.Source, PlanView.Of(document, state, "", Met), document, state, Met,
            _repo.Resolve(One.Branch), _repo.Resolve("main"), _data.Path, "key");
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
    public void An_owner_whose_turn_failed_at_the_limit_is_said_to_wait_for_it_until_a_turn_succeeds()
    {
        var settings = new ConversationSettings(OwnerRoom.Folder(_data.Path, "key", One), _repo.Root, "", "");
        var line = TestEngine.Conversations().Say(settings, ConversationState.Salon, "Step a is ready.");
        TestEngine.Conversations().Record(settings, new OwnerTold { Key = Owner.ReadyKey("TST-PL-1a"), Line = line });
        // Only a turn writes its own events, so they are put in the log as one would leave it.
        var log = new EventStore(Path.Combine(OwnerRoom.Folder(_data.Path, "key", One), ConversationHost.LogFile));
        void Turn(params TaskEvent[] events)
        {
            foreach (var e in events)
            {
                log.Append(e with { Seq = log.ReadAll().Count + 1, At = DateTimeOffset.UnixEpoch });
            }
        }

        Turn(new TurnStarted { Turn = 1, SessionId = "s", UpTo = line },
            new TurnFinished { Turn = 1, Succeeded = false, AtLimit = true, Until = TimeProvider.System.GetUtcNow() + TimeSpan.FromHours(1) });

        Assert.Equal("The owner waits for the usage limit", Said());

        // A turn that leaves the step unbriefed.
        Turn(new TurnStarted { Turn = 2, SessionId = "s" }, new TurnFinished { Turn = 2, Succeeded = true });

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

    [Fact]
    public void A_waiting_change_that_can_no_longer_be_approved_has_its_reasons_in_the_view()
    {
        var view = Told(Text,
            new ChangeProposed { Seq = 2, At = DateTimeOffset.UnixEpoch, Change = 1, Lines = "- [ ] [[a]] One, again." },
            new TaskDispatched { Seq = 3, At = DateTimeOffset.UnixEpoch, TaskId = "t", Address = "TST-TK-1", Steps = ["a"] });

        Assert.Contains("TST-TK-1 is doing it", Assert.Single(view.Change!.Refusals));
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

    [Fact]
    public void A_checked_out_plan_branch_holds_no_step_that_starts_without_taking_main_in()
    {
        CheckOutThePlanBehind();
        var now = TimeProvider.System.GetUtcNow();
        var took = new BranchTookIn { Seq = 2, At = now, From = "m", Commit = "c" };
        var owedLongAgo = took with { At = DateTimeOffset.UnixEpoch };

        // Taken in less than the interval ago, and with checks still owed however long ago it was.
        Assert.DoesNotContain("main not taken in", Told(Text, took, new BranchChecked { Seq = 3, At = now, Commit = "c" }).Doing?.What ?? "");
        Assert.DoesNotContain("main not taken in", Told(Text, owedLongAgo).Doing?.What ?? "");
    }
}
