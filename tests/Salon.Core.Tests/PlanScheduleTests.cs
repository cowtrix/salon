using Salon.Core;

namespace Salon.Core.Tests;

public class PlanScheduleTests
{
    private static readonly Address One = new("TST", "PL", 1);
    private static readonly DateTimeOffset Noon = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

    private const string Text = """
        - [x] [[a]] One.
        - [ ] [[b]] Two.
        - [ ] [[c]] {after b} Three.
        - [ ] [[d]] {after a} Four.
        - [ ] [[e]] {human} The person's.
        - [ ] [[f]] {plan} Writes a plan.
        - [ ] [[g]] {dropped} Not wanted.
        - [ ] [[h]] {gate} Land.
        """;

    private static PlanDocument Read(string text) => Plans.Read(One, text);

    private static PlanApproved Approval(string text) => new()
    {
        Seq = 1,
        At = Noon,
        Plan = One.ToString(),
        Branch = One.Branch,
        Document = "docs/salon/plans/TST-PL-1.md",
        Base = "c0",
        Into = "main",
        Steps = [.. Read(text).Steps.Select(ApprovedStep.Of)],
        Budget = 1000,
        Territory = ["src/**"],
    };

    private static PlanState Approved(string text, params PlanEvent[] then) => PlanState.Fold([Approval(text), .. then]);

    private static string[] Ready(PlanState state, string text, Func<After, bool>? met = null) =>
        [.. PlanSchedule.Ready(state, Read(text), met ?? (_ => false)).Select(s => s.Letter)];

    [Fact]
    public void A_step_after_what_only_the_repositorys_branch_holds_does_not_start_without_taking_it_in()
    {
        var text = "- [ ] [[a]] {after TST-TK-7} Build.\n- [ ] [[b]] {gate} Land.\n";
        var state = Approved(text, new BranchTookIn { Seq = 2, At = Noon, From = "m1", Commit = "c1" }, new BranchChecked { Seq = 3, Commit = "c1" });
        var ready = PlanSchedule.Ready(state, Read(text), _ => true);
        bool AsItIs(bool onTip) => PlanSchedule.StartsAsItIs(state, Read(text), ready, _ => onTip, TimeSpan.FromMinutes(30), Noon.AddMinutes(5));

        Assert.True(AsItIs(true));
        Assert.False(AsItIs(false));
    }

    [Fact]
    public void A_step_is_ready_when_it_is_unticked_a_tasks_to_do_and_what_it_comes_after_is_ticked()
    {
        Assert.Equal(["b", "d"], Ready(Approved(Text), Text));
    }

    [Fact]
    public void A_step_comes_ready_when_the_step_before_it_is_ticked_on_the_branch()
    {
        var later = Text.Replace("- [ ] [[b]]", "- [x] [[b]]");

        Assert.Equal(["c", "d"], Ready(Approved(Text), later));
    }

    [Fact]
    public void A_step_is_started_once_however_its_task_ended_unless_that_task_never_began()
    {
        var taken = Approved(Text, new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["b"] });
        var declined = taken.Apply(new TaskDropped { Seq = 3, TaskId = "t", Reason = "It was declined." });
        var cutOff = taken.Apply(new TaskDropped { Seq = 3, TaskId = "t", NeverBegan = true });
        var merged = taken.Apply(new TaskMerged { Seq = 3, TaskId = "t", Commit = "c1" });

        Assert.Equal(["d"], Ready(taken, Text));
        Assert.Equal(["d"], Ready(declined, Text));
        Assert.Null(declined.TaskOf("b"));
        Assert.Equal(["b", "d"], Ready(cutOff, Text));
        Assert.Equal(["d"], Ready(merged, Text));
    }

    [Fact]
    public void Nothing_is_ready_while_the_branch_has_an_escalation()
    {
        var failed = Approved(Text, new BranchChecked { Seq = 2, Commit = "c1", TaskId = "t", Failed = "test" });
        var mended = failed.Apply(new BranchChecked { Seq = 3, Commit = "c2", TaskId = "u" });

        Assert.Empty(Ready(failed, Text));
        Assert.Equal(["b", "d"], Ready(mended, Text));
    }

    [Fact]
    public void The_checks_of_taking_the_repositorys_branch_in_hold_no_step_until_they_fail()
    {
        var took = Approved(Text, new BranchTookIn { Seq = 2, From = "m1", Commit = "c1" });
        var other = took.Apply(new BranchChecked { Seq = 3, Commit = "c0", TaskId = "t" });
        var passed = other.Apply(new BranchChecked { Seq = 4, Commit = "c1" });
        var failed = other.Apply(new BranchChecked { Seq = 4, Commit = "c1", Failed = "test", Output = "no" });

        Assert.Equal("c1", took.Owed);
        Assert.Equal(["b", "d"], Ready(took, Text));
        Assert.Equal("c1", other.Owed);
        Assert.Equal(["b", "d"], Ready(other, Text));
        Assert.Null(passed.Owed);
        Assert.Equal(["b", "d"], Ready(passed, Text));
        Assert.Null(failed.Owed);
        Assert.Equal(new BranchEscalation("c1", "", "test", "no"), failed.Escalation);
        Assert.Empty(Ready(failed, Text));

        var byTask = took.Apply(new BranchChecked { Seq = 3, Commit = "c1", TaskId = "t" });
        Assert.Equal("c1", byTask.Owed);
        Assert.Equal(["b", "d"], Ready(byTask, Text));
    }

    [Fact]
    public void The_interval_counts_from_the_latest_of_the_plans_approval_its_landing_and_its_taking_in()
    {
        var approved = Approved(Text);
        var landed = approved.Apply(new LandingMerged { Seq = 2, At = Noon.AddHours(1), Gate = "h", Commit = "c1", From = "m1" });
        var took = landed.Apply(new BranchTookIn { Seq = 3, At = Noon.AddHours(2), From = "m2", Commit = "c2" })
            .Apply(new BranchChecked { Seq = 4, Commit = "c2" });
        bool AsItIs(PlanState state, double hours) => PlanSchedule.StartsAsItIs(
            state, Read(Text), PlanSchedule.Ready(state, Read(Text), _ => false), _ => true, TimeSpan.FromMinutes(30), Noon.AddHours(hours));

        Assert.True(AsItIs(approved, 0.25));
        Assert.False(AsItIs(approved, 1.25));
        Assert.True(AsItIs(landed, 1.25));
        Assert.False(AsItIs(landed, 2.25));
        Assert.True(AsItIs(took, 2.25));
    }

    [Fact]
    public void An_escalation_left_by_taking_in_is_ended_by_the_checks_of_taking_in_and_not_by_a_tasks()
    {
        var failed = Approved(
            Text,
            new BranchTookIn { Seq = 2, From = "m1", Commit = "c1" },
            new BranchChecked { Seq = 3, Commit = "c1", Failed = "lint", Output = "no" });
        var taskPassed = failed.Apply(new BranchChecked { Seq = 4, Commit = "c2", TaskId = "t" });
        var taskFailed = failed.Apply(new BranchChecked { Seq = 4, Commit = "c2", TaskId = "t", Failed = "test" });
        var tookInAgain = taskPassed
            .Apply(new BranchTookIn { Seq = 5, From = "m2", Commit = "c3" })
            .Apply(new BranchChecked { Seq = 6, Commit = "c3" });

        Assert.Equal(new BranchEscalation("c1", "", "lint", "no"), taskPassed.Escalation);
        Assert.Equal(["c1", "c2"], taskPassed.Checked);
        Assert.Empty(Ready(taskPassed, Text));
        Assert.Equal(new BranchEscalation("c1", "", "lint", "no"), taskFailed.Escalation);
        Assert.Null(tookInAgain.Escalation);
        Assert.Equal(["b", "d"], Ready(tookInAgain, Text));

        // A task merged after the second taking in, and checked first, does not keep the first one's escalation standing.
        var overtaken = taskPassed
            .Apply(new BranchTookIn { Seq = 5, From = "m2", Commit = "c3" })
            .Apply(new BranchChecked { Seq = 6, Commit = "c4", TaskId = "u" })
            .Apply(new BranchChecked { Seq = 7, Commit = "c3", Overtaken = true });
        Assert.Null(overtaken.Owed);
        Assert.Null(overtaken.Escalation);

        // Nor is that task's failure lost when the second taking in passes after it.
        var failedAfter = taskPassed
            .Apply(new BranchTookIn { Seq = 5, From = "m2", Commit = "c3" })
            .Apply(new BranchChecked { Seq = 6, Commit = "c4", TaskId = "u", Failed = "test", Output = "broke" });
        Assert.Equal(new BranchEscalation("c1", "", "lint", "no"), failedAfter.Escalation);
        var thenPassed = failedAfter.Apply(new BranchChecked { Seq = 7, Commit = "c3", Overtaken = true });
        Assert.Equal(new BranchEscalation("c4", "u", "test", "broke"), thenPassed.Escalation);
        Assert.Empty(Ready(thenPassed, Text));
        var thenFailed = failedAfter.Apply(new BranchChecked { Seq = 7, Commit = "c3", Failed = "lint", Overtaken = true });
        Assert.Equal("c3", thenFailed.Escalation?.Commit);
        Assert.Equal("u", thenFailed.TaskEscalation?.TaskId);
    }

    [Fact]
    public void Checks_of_taking_in_that_pass_end_the_escalation_of_a_task_merged_before_it()
    {
        var state = Approved(
            Text,
            new BranchChecked { Seq = 2, Commit = "c0", TaskId = "t", Failed = "test" },
            new BranchTookIn { Seq = 3, From = "m1", Commit = "c1" },
            new BranchChecked { Seq = 4, Commit = "c1" });

        Assert.Null(state.Escalation);
        Assert.Equal(["b", "d"], Ready(state, Text));
    }

    [Fact]
    public void Checks_of_taking_in_that_pass_and_are_overtaken_leave_a_later_tasks_escalation()
    {
        var state = Approved(
            Text,
            new BranchTookIn { Seq = 2, From = "m1", Commit = "c1" },
            new BranchChecked { Seq = 3, Commit = "c2", TaskId = "t", Failed = "test" },
            new BranchChecked { Seq = 4, Commit = "c1", Overtaken = true });

        Assert.Null(state.Owed);
        Assert.Equal("t", state.Escalation?.TaskId);
    }

    [Fact]
    public void Taking_the_repositorys_branch_in_is_written_to_the_log_and_read_back()
    {
        var took = new BranchTookIn { Seq = 2, At = Noon, From = "m1", Commit = "c1" };

        var line = SalonJson.SerializePlanEvent(took);

        Assert.Contains("\"type\":\"branchTookIn\"", line);
        Assert.Equal(took, SalonJson.ParsePlanEvent(line));
    }

    [Fact]
    public void A_conflict_with_the_repositorys_branch_holds_every_step_until_the_branch_has_taken_it_in()
    {
        var conflicted = Approved(Text, new BranchConflicted { Seq = 2, Tip = "c0", From = "m1", Paths = ["src/a.txt"] });
        var mending = conflicted.Apply(new TaskDispatched { Seq = 3, TaskId = "m", Address = "TST-TK-1", Steps = [], Mend = "m1", Marked = ["src/a.txt"] });
        var merged = mending.Apply(new TaskMerged { Seq = 4, TaskId = "m", Commit = "c2" });
        var tookIn = merged.Apply(new BranchTookIn { Seq = 5, From = "m1", Commit = "c2" });

        Assert.Equal(("c0", "m1"), (conflicted.Conflict?.Tip, conflicted.Conflict?.From));
        Assert.Equal(["src/a.txt"], conflicted.Conflict!.Paths);
        Assert.Null(conflicted.Mending);
        Assert.Empty(Ready(conflicted, Text));
        Assert.Equal(("m", null), (mending.Mending?.TaskId, mending.Mending?.Merged));
        Assert.Equal(["src/a.txt"], mending.Mending!.Marked);
        Assert.Empty(Ready(mending, Text));
        Assert.Equal("c2", merged.Mending?.Merged);
        Assert.Empty(Ready(merged, Text));
        Assert.Null(tookIn.Conflict);
        Assert.Equal("c2", tookIn.Owed);
        Assert.Equal(["b", "d"], Ready(tookIn.Apply(new BranchChecked { Seq = 6, Commit = "c2" }), Text));
    }

    [Fact]
    public void A_mend_that_was_dropped_or_is_of_another_commit_mends_nothing()
    {
        var conflicted = Approved(Text, new BranchConflicted { Seq = 2, Tip = "c0", From = "m1", Paths = ["src/a.txt"] });
        var dropped = conflicted
            .Apply(new TaskDispatched { Seq = 3, TaskId = "m", Address = "TST-TK-1", Steps = [], Mend = "m1" })
            .Apply(new TaskDropped { Seq = 4, TaskId = "m" });
        var again = dropped.Apply(new BranchConflicted { Seq = 5, Tip = "c0", From = "m2", Paths = ["src/b.txt"] });

        Assert.Null(dropped.Mending);
        Assert.NotNull(dropped.Conflict);
        Assert.Equal("m2", again.Conflict?.From);
        Assert.Null(again.Mending);
        Assert.Null(again.Apply(new TaskDispatched { Seq = 6, TaskId = "s", Address = "TST-TK-2", Steps = ["b"] }).Mending);
    }

    [Fact]
    public void A_conflict_and_a_mend_are_written_to_the_log_and_read_back()
    {
        var conflicted = SalonJson.SerializePlanEvent(new BranchConflicted { Seq = 2, At = Noon, Tip = "c0", From = "m1", Paths = ["src/a.txt"] });
        var mend = SalonJson.SerializePlanEvent(new TaskDispatched { Seq = 3, At = Noon, TaskId = "m", Address = "TST-TK-1", Steps = [], Mend = "m1", Marked = ["src/a.txt"] });
        var steps = SalonJson.SerializePlanEvent(new TaskDispatched { Seq = 4, At = Noon, TaskId = "s", Address = "TST-TK-2", Steps = ["b"] });

        Assert.Contains("\"type\":\"branchConflicted\"", conflicted);
        var read = Assert.IsType<BranchConflicted>(SalonJson.ParsePlanEvent(conflicted));
        Assert.Equal(("c0", "m1"), (read.Tip, read.From));
        Assert.Equal(["src/a.txt"], read.Paths);
        var readMend = Assert.IsType<TaskDispatched>(SalonJson.ParsePlanEvent(mend));
        Assert.Equal("m1", readMend.Mend);
        Assert.Equal(["src/a.txt"], readMend.Marked);
        Assert.DoesNotContain("mend", steps);
        Assert.DoesNotContain("marked", steps);
    }

    [Fact]
    public void Nothing_is_ready_in_a_plan_that_is_not_approved()
    {
        Assert.Empty(Ready(PlanState.Initial, Text));
    }

    [Fact]
    public void A_step_the_plan_was_not_approved_with_is_not_ready()
    {
        var added = Text.Replace("- [ ] [[h]]", "- [ ] [[j]] Slipped in.\n- [ ] [[h]]");
        var undropped = Text.Replace("[[g]] {dropped}", "[[g]]");

        Assert.Equal(["b", "d"], Ready(Approved(Text), added));
        Assert.Equal(["b", "d"], Ready(Approved(Text), undropped));
    }

    [Fact]
    public void A_step_after_the_persons_step_waits_until_that_is_ticked()
    {
        var text = "- [ ] [[a]] {human} Decide.\n- [ ] [[b]] {after a} Build.\n- [ ] [[c]] {gate} Land.\n";

        Assert.Empty(Ready(Approved(text), text));
        Assert.Equal(["b"], Ready(Approved(text), text.Replace("- [ ] [[a]]", "- [x] [[a]]")));
    }

    [Fact]
    public void A_step_after_something_outside_its_plan_is_ready_when_that_is_said_to_be_met()
    {
        var text = "- [ ] [[a]] {after TST-PL-2b, TST-TK-7} Build.\n- [ ] [[b]] {gate} Land.\n";
        var asked = new List<string>();

        Assert.Empty(Ready(Approved(text), text, after => after.Thing.Kind == Addresses.Task));
        Assert.Equal(["a"], Ready(Approved(text), text, after =>
        {
            asked.Add(after.ToString());
            return true;
        }));
        Assert.Equal(["TST-PL-2b", "TST-TK-7"], asked);
    }

    [Fact]
    public void The_last_gate_is_never_ready_for_a_task()
    {
        var done = "- [x] [[a]] One.\n- [ ] [[b]] {gate} Land.\n";

        Assert.Empty(Ready(Approved(done), done));
    }

    private const string Split = """
        - [x] [[a]] One.
        - [ ] [[b]] {after a} Two.
          - [x] [[b.1]] {by TST-TK-1} The half built.
          - [ ] [[b.2]] {after c} The half left.
          - [ ] [[b.3]] The rest.
        - [ ] [[c]] Three.
        - [ ] [[d]] {after b} Four.
        - [ ] [[h]] {gate} Land.
        """;

    [Fact]
    public void A_split_step_is_started_by_its_parts_each_once_what_it_and_its_step_come_after_is_met()
    {
        // The plan was approved before b was split: its parts are approved with it.
        var approved = Approved(Text.Replace("[[c]] {after b}", "[[c]]"));

        Assert.Equal(["b.3", "c"], Ready(approved, Split));
        Assert.Equal(["b.2", "b.3"], Ready(approved, Split.Replace("- [ ] [[c]]", "- [x] [[c]]")));
        Assert.DoesNotContain(Ready(approved, Split.Replace("- [x] [[a]]", "- [ ] [[a]]").Replace("- [ ] [[c]]", "- [x] [[c]]")), s => s.StartsWith('b'));

        var begun = approved.Apply(new TaskDispatched { Seq = 2, TaskId = "u", Address = "TST-TK-2", Steps = ["b.3"] });
        Assert.Equal(["c"], Ready(begun, Split));
        Assert.Equal(["c"], Ready(begun.Apply(new TaskDropped { Seq = 3, TaskId = "u" }), Split));
    }

    [Fact]
    public void A_part_waits_while_a_task_of_its_step_is_under_way_and_not_once_that_is_merged()
    {
        var approved = Approved(Text.Replace("[[c]] {after b}", "[[c]]"));
        var whole = approved.Apply(new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["b"] });

        Assert.Equal(["c"], Ready(whole, Split));
        Assert.Equal(["b.3", "c"], Ready(whole.Apply(new TaskMerged { Seq = 3, TaskId = "t", Commit = "c1", Parts = ["  - [ ] [[b.3]] The rest."] }), Split));
        Assert.Equal(["b.3", "c"], Ready(whole.Apply(new TaskDropped { Seq = 3, TaskId = "t" }), Split));
    }

    [Fact]
    public void A_part_of_a_step_that_is_dropped_or_that_a_waiting_change_touches_is_not_ready()
    {
        var approved = Approved(Text.Replace("[[c]] {after b}", "[[c]]").Replace("[[b]] Two.", "[[b]] {dropped} Two."));
        var touched = Approved(Text.Replace("[[c]] {after b}", "[[c]]"), new ChangeProposed { Seq = 2, Change = 1, Lines = "", Touches = ["b"] });

        Assert.Equal(["c"], Ready(approved, Split));
        Assert.Equal(["c"], Ready(touched, Split));
    }

    [Fact]
    public void A_part_waits_on_what_its_step_comes_after_outside_the_plan_and_no_part_of_the_persons_step_is_ready()
    {
        var text = "- [ ] [[a]] {after TST-PL-2b} Build.\n  - [x] [[a.1]] Half.\n  - [ ] [[a.2]] {after TST-TK-7} Rest.\n- [ ] [[b]] {human} Decide.\n  - [ ] [[b.1]] One.\n  - [ ] [[b.2]] Two.\n- [ ] [[c]] {gate} Land.\n";
        var approved = Approved(text);

        Assert.Empty(Ready(approved, text, after => after.Thing.Kind == Addresses.Task));
        Assert.Empty(Ready(approved, text, after => after.Thing.Kind == Addresses.Plan));
        Assert.Equal(["a.2"], Ready(approved, text, _ => true));
    }

    [Fact]
    public void The_owner_is_told_a_part_is_ready_with_its_steps_line_and_its_brief_names_the_parts_line()
    {
        var ready = Owner.ReadyText("TST-PL-1b.2", "The rest.", ["src/**"], "Two.");
        var briefed = Owner.Briefed("Do it so.", "The rest.", "The rest.\n\nThis is part TST-PL-1b.2.", part: true);

        Assert.Contains("TST-PL-1b.2", ready);
        Assert.Contains("\"The rest.\"", ready);
        Assert.Contains("\"Two.\"", ready);
        // The brief begins with what the owner gave, and then names the line before the task's own description.
        Assert.StartsWith("Do it so.\n\n", briefed);
        Assert.Contains(": The rest.\n\nThis is part TST-PL-1b.2.", briefed);
        Assert.Contains("TST-PL-1b", Owner.ReadyText("TST-PL-1b", "Two.", ["src/**"]));
    }

    [Fact]
    public void The_owner_is_told_the_plans_territory_with_a_ready_step_and_a_ready_part()
    {
        string[] territory = ["src/**", "tests/**"];

        Assert.Contains("`src/**`, `tests/**`", Owner.ReadyText("TST-PL-1b", "Two.", territory));
        Assert.Contains("`src/**`, `tests/**`", Owner.ReadyText("TST-PL-1b.2", "The rest.", territory, "Two."));
    }

    [Fact]
    public void The_owner_is_told_which_listed_files_of_a_ready_step_or_part_have_changed()
    {
        var document = Read("- [ ] [[a]] Build.\n  - Files: `src/a.cs`, `tests/**`\n  - [ ] [[a.1]] Half.\n    - Files: `src/b.cs`\n- [ ] [[b]] Rest.\n");
        string[] changed = ["src/a.cs", "src/b.cs", "src/other.cs", "tests/t.cs"];

        Assert.Equal(["src/a.cs", "tests/t.cs"], Owner.ChangedFiles(document, "a", changed));
        Assert.Equal(["src/a.cs", "src/b.cs", "tests/t.cs"], Owner.ChangedFiles(document, "a.1", changed));
        Assert.Empty(Owner.ChangedFiles(document, "a", ["src/other.cs"])!);
        Assert.Null(Owner.ChangedFiles(document, "b", changed));
        Assert.Contains("`src/a.cs`, `tests/t.cs`", Owner.ReadyText("TST-PL-1a", "Build.", ["src/**"], changed: ["src/a.cs", "tests/t.cs"]));
    }

    [Fact]
    public void A_step_after_a_split_step_waits_until_every_part_is_ticked()
    {
        var approved = Approved(Text.Replace("[[c]] {after b}", "[[c]]"));
        var done = Split.Replace("- [ ] [[b.2]]", "- [x] [[b.2]]").Replace("- [ ] [[b.3]]", "- [x] [[b.3]]").Replace("- [ ] [[b]]", "- [x] [[b]]");

        Assert.DoesNotContain("d", Ready(approved, Split));
        Assert.Equal(["c", "d"], Ready(approved, done));
    }

    [Fact]
    public void A_task_merged_with_the_parts_it_split_carries_them_in_the_log()
    {
        var merged = new TaskMerged { Seq = 3, At = Noon, TaskId = "t", Commit = "c1", Parts = ["  - [ ] [[b.2]] Left."] };
        var plain = new TaskMerged { Seq = 3, At = Noon, TaskId = "t", Commit = "c1" };

        var read = Assert.IsType<TaskMerged>(SalonJson.ParsePlanEvent(SalonJson.SerializePlanEvent(merged)));
        Assert.Equal(merged.Parts, read.Parts);
        Assert.DoesNotContain("parts", SalonJson.SerializePlanEvent(plain));
        var state = Approved(Text, new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["b"] }, merged);
        Assert.Equal(merged.Parts, state.Tasks.Single().Parts);
    }

    private const string Gated = "- [ ] [[a]] One.\n- [ ] [[b]] {after a; gate} Land.\n- [ ] [[c]] Three.\n- [ ] [[d]] {after TST-PL-2a; gate} Other.\n- [ ] [[e]] {gate} Land.\n";

    private static string? Reached(PlanState state, string text, Func<After, bool>? met = null) =>
        PlanSchedule.Reached(state, Read(text), met ?? (_ => false))?.Letter;

    [Fact]
    public void A_gate_is_reached_when_everything_it_waits_on_is_done_and_then_no_step_is_ready()
    {
        var done = Gated.Replace("- [ ] [[a]]", "- [x] [[a]]");

        Assert.Null(Reached(Approved(Gated), Gated));
        Assert.Equal(["a", "c"], Ready(Approved(Gated), Gated));
        Assert.Equal("b", Reached(Approved(Gated), done));
        Assert.Empty(Ready(Approved(Gated), done));
        Assert.Null(Reached(PlanState.Initial, done));
    }

    [Fact]
    public void The_gate_reached_is_the_first_written_that_is_unticked_approved_and_met_outside_its_plan()
    {
        var landed = Gated.Replace("- [ ] [[a]]", "- [x] [[a]]").Replace("- [ ] [[b]]", "- [x] [[b]]");
        var all = landed.Replace("- [ ] [[c]]", "- [x] [[c]]");

        Assert.Null(Reached(Approved(Gated), landed));
        Assert.Equal(["c"], Ready(Approved(Gated), landed));
        Assert.Equal("d", Reached(Approved(Gated), landed, _ => true));
        Assert.Equal("e", Reached(Approved(Gated), all.Replace("- [ ] [[d]]", "- [x] [[d]]")));
        Assert.Equal("e", Reached(Approved(Gated), all.Replace("[[d]] {after TST-PL-2a; gate}", "[[d]] {after TST-PL-2a; gate; dropped}")));
        Assert.Null(Reached(Approved(landed.Replace("[[d]] {after TST-PL-2a; gate}", "[[d]] {dropped; gate}")), landed, _ => true));
    }

    [Fact]
    public void A_landing_whose_checks_pass_is_shown_until_the_branch_moves_and_one_that_fails_is_an_escalation()
    {
        var passed = Approved(Gated, new LandingChecked { Seq = 2, Gate = "b", Commit = "c1" });
        var failed = passed.Apply(new LandingChecked { Seq = 3, Gate = "b", Commit = "c2", Failed = "process", Output = "boom" });

        Assert.Equal(new PlanLanding("b", "c1"), passed.Landing);
        Assert.Null(passed.Escalation);
        Assert.Null(failed.Landing);
        Assert.Equal(new BranchEscalation("c2", "", "process", "boom"), failed.Escalation);
        Assert.Null(failed.Apply(new LandingChecked { Seq = 4, Gate = "b", Commit = "c3" }).Escalation);
        Assert.Null(passed.Apply(new BranchTookIn { Seq = 3, From = "m1", Commit = "c2" }).Landing);
        var merged = passed
            .Apply(new TaskDispatched { Seq = 3, TaskId = "t", Address = "TST-TK-1", Steps = ["c"] })
            .Apply(new TaskMerged { Seq = 4, TaskId = "t", Commit = "c2" });
        Assert.Null(merged.Landing);
        Assert.NotNull(failed.Apply(new BranchTookIn { Seq = 4, From = "m1", Commit = "c3" }).LandingEscalation);
        Assert.Null(passed.Apply(new BranchChecked { Seq = 3, Commit = "c1", TaskId = "t", Failed = "test" }).Landing);
        Assert.NotNull(passed.Apply(new BranchChecked { Seq = 3, Commit = "c1", TaskId = "t" }).Landing);
        Assert.NotNull(passed.Apply(new BranchChecked { Seq = 3, Commit = "c0", TaskId = "t", Failed = "test", Overtaken = true }).Landing);
    }

    [Fact]
    public void A_landings_failed_checks_hold_no_step_of_a_plan_that_is_at_no_gate()
    {
        var failed = Approved(Gated, new LandingChecked { Seq = 2, Gate = "b", Commit = "c1", Failed = "process" });

        Assert.NotNull(failed.Escalation);
        Assert.Equal(["a", "c"], Ready(failed, Gated));
        Assert.Empty(Ready(failed, Gated.Replace("- [ ] [[a]]", "- [x] [[a]]")));
    }

    [Fact]
    public void A_landings_checks_are_due_once_for_a_commit_and_not_while_the_branch_waits_on_anything_else()
    {
        var plain = Approved(Gated);
        var task = new TaskDispatched { Seq = 2, TaskId = "t", Address = "TST-TK-1", Steps = ["a"] };

        Assert.True(plain.LandingDue("b", "c1"));
        Assert.False(PlanState.Initial.LandingDue("b", "c1"));
        Assert.False(plain.Apply(new LandingChecked { Seq = 2, Gate = "b", Commit = "c1" }).LandingDue("b", "c1"));
        Assert.True(plain.Apply(new LandingChecked { Seq = 2, Gate = "b", Commit = "c1" }).LandingDue("b", "c2"));
        Assert.True(plain.Apply(new LandingChecked { Seq = 2, Gate = "b", Commit = "c1" }).LandingDue("e", "c1"));
        Assert.False(plain.Apply(new LandingChecked { Seq = 2, Gate = "b", Commit = "c1", Failed = "test" }).LandingDue("b", "c1"));
        Assert.True(plain.Apply(new LandingChecked { Seq = 2, Gate = "b", Commit = "c1", Failed = "test" }).LandingDue("b", "c2"));
        Assert.False(plain.Apply(new BranchTookIn { Seq = 2, From = "m1", Commit = "c1" }).LandingDue("b", "c1"));
        Assert.False(plain.Apply(new BranchConflicted { Seq = 2, Tip = "c1", From = "m1", Paths = ["src/a.txt"] }).LandingDue("b", "c1"));
        Assert.False(plain.Apply(new BranchChecked { Seq = 2, Commit = "c1", Failed = "test" }).LandingDue("b", "c1"));
        Assert.False(plain.Apply(task).LandingDue("b", "c1"));
        Assert.False(plain.Apply(task).Apply(new BranchChecked { Seq = 3, Commit = "c1", TaskId = "t", Failed = "test" }).Apply(new TaskMerged { Seq = 4, TaskId = "t", Commit = "c1" }).LandingDue("b", "c1"));
        Assert.True(plain.Apply(task).Apply(new TaskMerged { Seq = 3, TaskId = "t", Commit = "c1" }).LandingDue("b", "c1"));
        Assert.True(plain.Apply(task).Apply(new TaskDropped { Seq = 3, TaskId = "t" }).LandingDue("b", "c1"));
    }

    [Fact]
    public void An_approval_of_a_landing_stands_through_a_taking_in_and_ends_when_it_is_merged_or_anything_fails()
    {
        var approved = Approved(Gated, new LandingChecked { Seq = 2, Gate = "b", Commit = "c1" }, new LandingApproved { Seq = 3, Gate = "b", Commit = "c1" });
        var tookIn = approved.Apply(new BranchTookIn { Seq = 4, From = "m1", Commit = "c2" });
        Assert.Equal(5, approved.Apply(new LandingWithdrawn { Seq = 5, Gate = "b", Shown = true }).LandingSince);
        Assert.Equal(approved.LandingSince, approved.Apply(new BranchChecked { Seq = 5, Commit = "c1" }).LandingSince);

        Assert.Equal(new PlanLanding("b", "c1"), approved.Approving);
        Assert.Equal("c0", approved.Holds);
        Assert.Equal((new PlanLanding("b", "c2"), "m1", null), (tookIn.Approving, tookIn.Holds, tookIn.Landing));
        Assert.Equal(new PlanLanding("b", "c2"), tookIn.Apply(new BranchChecked { Seq = 5, Commit = "c2" }).Apply(new LandingChecked { Seq = 6, Gate = "b", Commit = "c2" }).Approving);
        var withdrawn = approved.Apply(new LandingWithdrawn { Seq = 4, Gate = "b" });
        Assert.Equal((null, null), (withdrawn.Approving, withdrawn.Landing));
        Assert.Null(tookIn.Apply(new BranchChecked { Seq = 5, Commit = "c2", Failed = "test" }).Approving);
        Assert.Null(tookIn.Apply(new LandingChecked { Seq = 5, Gate = "b", Commit = "c2", Failed = "process" }).Approving);
        var conflicted = approved.Apply(new BranchConflicted { Seq = 4, Tip = "c1", From = "m1", Paths = ["src/a.txt"] });
        Assert.Equal((null, null), (conflicted.Approving, conflicted.Landing));
        Assert.Null(approved.Apply(new BranchChecked { Seq = 4, Commit = "c1", TaskId = "t", Failed = "test" }).Approving);
        Assert.Null(approved
            .Apply(new TaskDispatched { Seq = 4, TaskId = "t", Address = "TST-TK-1", Steps = ["c"] })
            .Apply(new TaskMerged { Seq = 5, TaskId = "t", Commit = "c2" }).Approving);

        var merged = approved.Apply(new LandingMerged { Seq = 4, Gate = "b", Commit = "c2", From = "c0" });
        Assert.Equal((null, null, "c2"), (merged.Approving, merged.Landing, merged.Holds));
        Assert.Equal([new PlanLanding("b", "c2")], merged.Landed);
    }

    private static PlanState ApprovedAtNoon() => Approved(
        Gated, new LandingChecked { Seq = 2, Gate = "b", Commit = "c1" }, new LandingApproved { Seq = 3, At = Noon, Gate = "b", Commit = "c1" });

    [Fact]
    public void Each_way_of_clearing_an_approval_says_why_the_gate_asks_again()
    {
        var approved = ApprovedAtNoon();
        var mending = approved.Apply(new TaskDispatched { Seq = 4, TaskId = "t", Address = "TST-TK-1", Steps = ["c"] });
        void Says(string why, PlanEvent cleared, PlanState? from = null) =>
            Assert.Equal(new WithdrawnApproval("b", Noon, why), (from ?? approved).Apply(cleared).AsksAgain);

        Assert.Null(approved.AsksAgain);
        Says("The landing's checks failed.", new LandingChecked { Seq = 5, At = Noon.AddHours(1), Gate = "b", Commit = "c1", Failed = "test" });
        Says("A check failed after a task was merged into the plan's branch.", new BranchChecked { Seq = 5, Commit = "c1", TaskId = "t", Failed = "test" });
        Says("A check failed after the repository's branch was taken in.", new BranchChecked { Seq = 5, Commit = "c1", Failed = "test" });
        foreach (var of in new[] { BranchFailure.AfterTask, BranchFailure.AfterTakingIn, BranchFailure.ForLanding })
        {
            Says("All the checks were run again, and one failed.", new BranchRechecked { Seq = 5, All = true, Of = of, Commit = "c1", Checks = ["test"], Failed = "test" });
        }

        Says("A task was merged into the plan's branch.", new TaskMerged { Seq = 5, TaskId = "t", Commit = "c2" }, mending);
        Says("A step was marked done on the plan's branch.", new StepMarkedDone { Seq = 5, Step = "e", Branch = One.Branch, From = "c1", Commit = "c2" });
        Says("A step was dropped on the plan's branch.", new StepDropped { Seq = 5, Step = "e", Branch = One.Branch, From = "c1", Commit = "c2" });
        Says("A change to the plan that touches the gate was proposed.", new ChangeProposed { Seq = 5, Change = 1, Lines = "- [ ] [[b]] {gate} Land it all.", Touches = ["b"] });
        Says("The repository's branch conflicted with the plan's branch.", new BranchConflicted { Seq = 5, Tip = "c1", From = "m1", Paths = ["src/a.txt"] });
        Says("The gate was ticked on the plan's branch, and not by its landing.", new LandingWithdrawn { Seq = 5, Gate = "b", Why = AsksAgainWhy.Ticked });

        Assert.Equal(
            $"Gate b was approved 12:00, and that approval was withdrawn. {AsksAgainWhy.LandingFailed}",
            approved.Apply(new LandingChecked { Seq = 5, Gate = "b", Commit = "c1", Failed = "test" }).AsksAgain!.Said(at => $"{at:HH:mm}"));
    }

    [Fact]
    public void A_plan_on_its_way_back_to_a_gate_says_why_and_a_declined_one_does_not()
    {
        var back = ApprovedAtNoon().Apply(new BranchConflicted { Seq = 4, Tip = "c1", From = "m1", Paths = ["src/a.txt"] });
        var view = PlanView.Of(Read(Gated), back, "", tip: "c1");

        Assert.Null(view.Landing);
        Assert.Equal(new WithdrawnApproval("b", Noon, AsksAgainWhy.Conflicted), view.AsksAgain);
        Assert.Null(PlanView.Of(Read(Gated), back.Apply(new PlanDeclined { Seq = 5, Commit = "c1", Tag = "t" }), "").AsksAgain);
    }

    [Theory]
    [InlineData("A choice has no answer: TST-PL-1c (Which colour). Answer each with `salon plan answer <choice address> <letter or words>`.", true, "A choice at the gate had no answer.")]
    [InlineData("Choices have no answer: TST-PL-1c (Which colour), TST-PL-1d (Which files). Answer each with `salon plan answer <choice address> <letter or words>`. A choice of ticks takes the letters of what is done, or `none`.", true, "A choice at the gate had no answer.")]
    [InlineData("tst/pl-1 is at 867d7771a2b3, and what was approved is 0f3e9a1c44d2.", false, "The plan's branch was changed by hand after the approval.")]
    [InlineData("Gate b is ticked on tst/pl-1 at 867d7771a2b3, which main does not hold.", false, "The gate was ticked on the plan's branch, and not by its landing.")]
    [InlineData("The mend of the conflict with main, m1, was given up.", false, "The mend of the conflict with main, m1, was given up.")]
    [InlineData("Task TST-TK-7: It has changed src/a.txt, which Specialist writer may not have it write now.", true, "The plan holds work that its Specialist may no longer land.")]
    [InlineData("Something salon no longer writes, at 867d7771a2b3.", false, "Salon withdrew the approval.")]
    public void An_older_logs_withdrawal_is_said_in_a_plain_sentence(string reason, bool shown, string said)
    {
        var line = SalonJson.SerializePlanEvent(new LandingWithdrawn { Seq = 4, At = Noon, Gate = "b", Reason = reason, Shown = shown });

        Assert.DoesNotContain("\"why\"", line);
        Assert.Equal(said, ApprovedAtNoon().Apply(SalonJson.ParsePlanEvent(line)).AsksAgain?.Why);
    }

    [Fact]
    public void An_older_logs_conflict_that_does_not_say_the_approval_stands_withdraws_it()
    {
        var line = SalonJson.SerializePlanEvent(new BranchConflicted { Seq = 4, At = Noon, Tip = "c1", From = "m1", Paths = ["src/a.txt"] })
            .Replace(",\"approvalStands\":false", "");

        Assert.DoesNotContain("approvalStands", line);
        Assert.Equal(AsksAgainWhy.Conflicted, ApprovedAtNoon().Apply(SalonJson.ParsePlanEvent(line)).AsksAgain?.Why);
    }

    [Fact]
    public void Why_a_gate_asks_again_is_what_cleared_it_first_until_a_new_approval_a_landing_or_the_persons_own_act()
    {
        var withdrawn = ApprovedAtNoon().Apply(new BranchConflicted { Seq = 4, Tip = "c1", From = "m1", Paths = ["src/a.txt"] });
        var later = withdrawn
            .Apply(new BranchTookIn { Seq = 5, At = Noon.AddHours(1), From = "m2", Commit = "c2" })
            .Apply(new BranchChecked { Seq = 6, At = Noon.AddHours(2), Commit = "c2", Failed = "test" })
            .Apply(new LandingChecked { Seq = 7, At = Noon.AddHours(3), Gate = "b", Commit = "c2" });
        var carried = ApprovedAtNoon()
            .Apply(new BranchTookIn { Seq = 4, At = Noon.AddHours(1), From = "m1", Commit = "c2" })
            .Apply(new LandingChecked { Seq = 5, At = Noon.AddHours(2), Gate = "b", Commit = "c2", Failed = "test" });
        PlanEvent[] ending =
        [
            new LandingApproved { Seq = 8, Gate = "b", Commit = "c2" },
            new LandingMerged { Seq = 8, Gate = "b", Commit = "c2", From = "c0" },
            new LandingRevised { Seq = 8, Gate = "b", Commit = "c2", Note = "Not yet." },
            new LandingRejected { Seq = 8, Gate = "b", Commit = "c2", Tag = "t", To = "c0" },
            new PlanDeclined { Seq = 8, Commit = "c2", Tag = "t" },
        ];

        Assert.Equal(new WithdrawnApproval("b", Noon, AsksAgainWhy.Conflicted), later.AsksAgain);
        Assert.Equal(new WithdrawnApproval("b", Noon, AsksAgainWhy.LandingFailed), carried.AsksAgain);
        Assert.All(ending, e => Assert.Null(later.Apply(e).AsksAgain));
        Assert.All(ending, e => Assert.Null(ApprovedAtNoon().Apply(e).AsksAgain));
        Assert.Null(Approved(Gated, new LandingChecked { Seq = 2, Gate = "b", Commit = "c1" }).AsksAgain);
    }
}
