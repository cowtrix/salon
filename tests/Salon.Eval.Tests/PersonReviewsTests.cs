using Salon.Core;
using Salon.Engine;
using Salon.SourceControl;
using Salon.SourceControl.Simulated;

namespace Salon.Eval.Tests;

public sealed class PersonReviewsTests : IDisposable
{
    private static readonly DateTimeOffset Noon = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    private readonly string _root = Directory.CreateTempSubdirectory("salon-person-reviews-").FullName;
    private readonly SimulatedSourceControl _source;

    public PersonReviewsTests() =>
        _source = SimulatedSourceControl.Create(_root, new Dictionary<string, string> { ["README.md"] = "readme\n" }, new Signature("test", "test@localhost"));

    public void Dispose()
    {
        _source.Dispose();
        Directory.Delete(_root, recursive: true);
    }

    private string Folder(string id) => Path.Combine(_root, "docs", "salon", "tasks", id);

    private void Task(string id, Workflow workflow, params TaskEvent[] events)
    {
        Directory.CreateDirectory(Folder(id));
        File.WriteAllText(Path.Combine(Folder(id), "workflow.json"), SalonJson.Serialize(workflow));
        var log = new EventStore(Path.Combine(Folder(id), "events.jsonl"));
        var seq = 0;
        foreach (var e in events.Prepend(new TaskStarted { TaskId = id, WorkflowId = workflow.Id, BaseCommit = "1111111111", TaskBranch = $"salon/{id}", Address = $"EXA-TK-{id}" }))
        {
            log.Append(e with { Seq = ++seq, At = Noon.AddMinutes(seq) });
        }
    }

    private void Reviewed(string id, params TaskEvent[] events) => Task(id, Templates.Load("reviewed"), events);

    private ReviewsRead Read()
    {
        // Over the simulation no process starts, which keeps this in the first tier.
        TaskArchive archive = new(_root, _source);
        return PersonReviews.All(archive);
    }

    private ReviewTally Tally() => Assert.Single(Read().Tallies);

    private static TaskEvent[] Review(int attempt = 1, bool passed = true, string step = "review", bool noAnswer = false, string mark = "role", string model = "model", string? effort = null) =>
    [
        new StepStarted { StepId = step, Attempt = attempt, BaseCommit = "1111111111", Model = model, Effort = effort, RoleMark = mark, TextsMark = "texts" },
        new StepFinished { StepId = step, Attempt = attempt, Succeeded = passed, NoAnswer = noAnswer },
    ];

    private static GateDecided Approve(string gate = "approve") => new() { StepId = gate, Approved = true, By = "someone" };

    private static GateDecided Reject(string reason, string gate = "approve") => new() { StepId = gate, Approved = false, By = "someone", Reason = reason };

    private static GateSentBack SendBack(string note, string to = "implement", string gate = "approve") => new() { StepId = gate, BackTo = to, Note = note, By = "someone" };

    private static (int Approved, int Overruled, int Undecided, int NoAnswer) Counts(ReviewTally tally) =>
        (tally.Approved, tally.Overruled.Count, tally.Undecided, tally.NoAnswer);

    [Fact]
    public void A_passing_review_approved_at_a_gate_is_counted_by_its_marks_role_and_model()
    {
        Reviewed("1", [.. Review(), Approve()]);
        Reviewed("2", [.. Review(mark: "other"), Approve()]);
        Reviewed("3", [.. Review(model: "dearer"), Approve()]);

        var tallies = Read().Tallies;

        Assert.Equal(3, tallies.Count);
        Assert.All(tallies, tally => Assert.Equal((1, 0, 0, 0), Counts(tally)));
        Assert.Contains(tallies, tally => tally.Group == new ReviewGroup("other", "texts", "review", "model", null));
    }

    [Fact]
    public void A_review_at_an_effort_is_not_counted_with_one_at_none_and_a_log_from_before_groups_as_none()
    {
        Reviewed("1", [.. Review(effort: "high"), Approve()]);
        Reviewed("2", [.. Review(), Approve()]);
        Reviewed("3", [.. Review(), Approve()]);
        Reviewed("4");
        File.AppendAllText(Path.Combine(Folder("4"), "events.jsonl"), """
            {"type":"stepStarted","stepId":"review","attempt":1,"baseCommit":"1111111111","model":"model","roleMark":"role","textsMark":"texts","seq":2,"at":"2026-12-01T12:00:00+00:00"}
            {"type":"stepFinished","stepId":"review","attempt":1,"succeeded":true,"seq":3,"at":"2026-12-01T12:01:00+00:00"}
            {"type":"gateDecided","stepId":"approve","approved":true,"seq":4,"at":"2026-12-01T12:02:00+00:00"}

            """.ReplaceLineEndings("\n"));

        var tallies = Read().Tallies;

        Assert.Equal(2, tallies.Count);
        Assert.Equal(1, tallies.Single(t => t.Group.Effort == "high").Approved);
        Assert.Equal(3, tallies.Single(t => t.Group.Effort is null).Approved);
    }

    [Fact]
    public void A_passing_review_then_rejected_is_listed_with_its_task_and_the_persons_reason()
    {
        Reviewed("1", [.. Review(), Reject("It misses the point.")]);

        var one = Assert.Single(Tally().Overruled);

        Assert.Equal(("1", "EXA-TK-1", "review", 1, "approve", (string?)null, "someone", "It misses the point."),
            (one.TaskId, one.Address, one.StepId, one.Attempt, one.Gate, one.BackTo, one.By, one.Reason));
    }

    [Fact]
    public void Each_decision_speaks_of_the_pass_then_before_the_person_and_not_of_one_decided_before()
    {
        Reviewed("1",
        [
            .. Review(1, passed: false), new LoopIteration { From = "review", BackTo = "implement", Count = 1 },
            .. Review(2), SendBack("Again."),
            .. Review(3), Approve(),
        ]);

        var tally = Tally();

        Assert.Equal((1, 1, 0, 0), Counts(tally));
        Assert.Equal((2, "implement", "Again."), (tally.Overruled[0].Attempt, tally.Overruled[0].BackTo, tally.Overruled[0].Reason));
    }

    [Fact]
    public void A_pass_whose_work_ran_again_before_a_person_saw_it_is_neither_approved_nor_rejected()
    {
        var workflow = Templates.Load("reviewed") with
        {
            Steps = [.. Templates.Load("reviewed").Steps.SelectMany(s => s.Id == "approve" ? [Templates.Load("reviewed").FindStep("review")! with { Id = "second" }, s] : new[] { s })],
        };
        Task("1", workflow,
        [
            .. Review(1), .. Review(1, passed: false, step: "second"), new LoopIteration { From = "second", BackTo = "implement", Count = 1 },
            .. Review(2), .. Review(2, step: "second"), Reject("No."),
        ]);

        var tally = Tally();

        Assert.Equal(["review 2", "second 2"], tally.Overruled.Select(o => $"{o.StepId} {o.Attempt}").Order());
        Assert.Equal(1, tally.Undecided);
    }

    [Fact]
    public void A_send_back_to_a_step_after_a_review_leaves_it_for_a_later_decision()
    {
        var reviewed = Templates.Load("reviewed");
        var workflow = reviewed with { Steps = [.. reviewed.Steps.SelectMany(s => s.Id == "approve" ? [reviewed.FindStep("implement")! with { Id = "document" }, s] : new[] { s })] };
        Task("1", workflow, [.. Review(), SendBack("The words.", to: "document"), Approve()]);

        Assert.Equal((1, 0, 0, 0), Counts(Tally()));
    }

    [Fact]
    public void Of_two_gates_the_first_decides_the_reviews_before_it_and_the_second_those_since()
    {
        var reviewed = Templates.Load("reviewed");
        var review = reviewed.FindStep("review")!;
        var gate = reviewed.FindStep("approve")!;
        var workflow = reviewed with { Steps = [reviewed.FindStep("implement")!, review with { Id = "first" }, gate with { Id = "early" }, review, gate] };
        Task("1", workflow, [.. Review(step: "first"), Approve("early"), .. Review(), Reject("Late.")]);

        var tally = Tally();

        Assert.Equal((1, 1, 0, 0), Counts(tally));
        Assert.Equal("review", tally.Overruled[0].StepId);
    }

    [Fact]
    public void A_send_back_salon_makes_for_replies_judges_no_review()
    {
        var note = Questions.SendBackOpening + " Bring the plan up to date with each.";
        Reviewed("1", [.. Review(1), SendBack(note), .. Review(2), Approve()]);

        Assert.Equal((1, 0, 1, 0), Counts(Tally()));
    }

    [Fact]
    public void A_pass_that_waits_or_was_accepted_by_review_alone_or_was_retried_or_given_up_is_undecided()
    {
        Reviewed("1", [.. Review(), new GateOpened { StepId = "approve" }]);
        Reviewed("2", [.. Review(), new TaskFinished { Outcome = TaskOutcome.Approved }]);
        Reviewed("3",
        [
            .. Review(), new Escalated { StepId = "review", Reason = "The finish failed." }, new Retried { StepId = "implement", From = "review" },
            new Escalated { StepId = "implement", Reason = "Failed." }, new GivenUp { By = "someone" },
        ]);

        Assert.Equal((0, 0, 3, 0), Counts(Tally()));
    }

    [Fact]
    public void A_review_with_no_answer_is_counted_apart_and_a_failed_one_not_at_all()
    {
        Reviewed("1",
        [
            .. Review(1, passed: false, noAnswer: true), new Retried { StepId = "review", From = "review" },
            .. Review(2, passed: false), new Retried { StepId = "review", From = "review" },
            .. Review(3), Approve(),
        ]);

        Assert.Equal((1, 0, 0, 1), Counts(Tally()));
    }

    [Fact]
    public void A_resumed_attempt_is_counted_once_under_what_it_last_started_with()
    {
        var first = Review(mark: "old");
        Reviewed("1", [first[0], .. Review(mark: "new"), Approve()]);

        var tally = Tally();

        Assert.Equal((1, 0, 0, 0), Counts(tally));
        Assert.Equal("new", tally.Group.RoleMark);
    }

    [Fact]
    public void A_log_from_before_marks_and_no_answer_is_read_with_its_marks_missing()
    {
        Reviewed("1");
        File.AppendAllText(Path.Combine(Folder("1"), "events.jsonl"), """
            {"type":"stepStarted","stepId":"review","attempt":1,"baseCommit":"1111111111","seq":2,"at":"2026-12-01T12:00:00+00:00"}
            {"type":"stepFinished","stepId":"review","attempt":1,"succeeded":true,"seq":3,"at":"2026-12-01T12:01:00+00:00"}
            {"type":"gateDecided","stepId":"approve","approved":true,"seq":4,"at":"2026-12-01T12:02:00+00:00"}

            """.ReplaceLineEndings("\n"));

        var tally = Tally();

        Assert.Equal(new ReviewGroup("", "", "review", "", null), tally.Group);
        Assert.Equal((1, 0, 0, 0), Counts(tally));
    }

    [Theory]
    [InlineData("events.jsonl", "not a line of a log\n")]
    [InlineData("events.jsonl", "")]
    [InlineData("workflow.json", "not a workflow")]
    public void A_task_whose_log_or_workflow_cannot_be_read_is_skipped_and_named(string file, string text)
    {
        Reviewed("1", [.. Review(), Approve()]);
        Reviewed("2", [.. Review(), Approve()]);
        File.WriteAllText(Path.Combine(Folder("2"), file), text);

        var read = Read();

        Assert.Equal(1, Assert.Single(read.Tallies).Approved);
        var skipped = Assert.Single(read.Skipped);
        Assert.Equal("2", skipped.TaskId);
        Assert.NotEmpty(skipped.Why);
    }
}
