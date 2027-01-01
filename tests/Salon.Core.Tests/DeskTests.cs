using Salon.Core;

namespace Salon.Core.Tests;

public class DispatchedByTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_log_written_before_the_field_existed_folds_to_the_human_in_state_and_view()
    {
        const string Old = """{"type":"taskStarted","seq":1,"at":"2026-11-26T09:00:00+00:00","taskId":"r","workflowId":"test","baseCommit":"c0","taskBranch":"salon/r","description":"do it","models":{},"budget":0}""";

        var started = Assert.IsType<TaskStarted>(SalonJson.ParseEvent(Old));
        var view = TaskView.Build("r", Workflows.WithLoops(), [started]);

        Assert.Equal("", started.DispatchedBy);
        Assert.Equal("", TaskState.Fold([started]).DispatchedBy);
        Assert.Equal("", view.DispatchedBy);
    }

    [Fact]
    public void A_task_the_desk_dispatched_says_so_in_state_and_view()
    {
        var started = new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r", DispatchedBy = Desk.Dispatcher, Seq = 1, At = At };

        // Logs already written carry this word for the desk.
        Assert.Contains("\"dispatchedBy\":\"desk\"", SalonJson.SerializeEvent(started));
        Assert.Equal("desk", TaskState.Fold([started]).DispatchedBy);
        Assert.Equal("desk", TaskView.Build("r", Workflows.WithLoops(), [started]).DispatchedBy);
    }
}

public class DeskFailedCheckTests
{
    private static readonly DateTimeOffset At = new(2026, 11, 26, 9, 0, 0, TimeSpan.Zero);
    private const string Failed = "Failed!  - Failed:     1, Passed:     3, Skipped:     0, Total:     4, Duration: 1 s - X.dll";
    private const string Passed = "Passed!  - Failed:     0, Passed:     4, Skipped:     0, Total:     4, Duration: 1 s - X.dll";

    private static TaskView Build(string escalatedAt, int lastExit)
    {
        var config = SalonJson.ParseConfig("""{ "checks": { "test": { "run": "dotnet test", "reads": "dotnet-test" } } }""");
        var seq = 0;
        TaskEvent[] events =
        [
            new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r", DispatchedBy = Desk.Dispatcher, Seq = ++seq, At = At },
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0", Seq = ++seq, At = At },
            new CheckResult { StepId = "check", Attempt = 1, Name = "test", ExitCode = 1, Output = Failed, Seq = ++seq, At = At },
            new StepFinished { StepId = "check", Attempt = 1, Succeeded = false, Seq = ++seq, At = At },
            new StepStarted { StepId = "check", Attempt = 2, BaseCommit = "c0", Seq = ++seq, At = At },
            new CheckResult { StepId = "check", Attempt = 2, Name = "test", ExitCode = lastExit, Output = lastExit == 0 ? Passed : Failed, Seq = ++seq, At = At },
            new StepFinished { StepId = "check", Attempt = 2, Succeeded = lastExit == 0, Seq = ++seq, At = At },
            new Escalated { StepId = escalatedAt, Reason = "limit", Seq = ++seq, At = At },
        ];
        return TaskView.Build("r", Workflows.WithLoops(), events, config);
    }

    [Fact]
    public void A_check_that_passed_on_the_next_attempt_is_not_why_the_task_escalated_elsewhere()
    {
        var view = Build("review", 0);

        Assert.DoesNotContain("failed: 1 test failed", Desk.Report(view));
        Assert.DoesNotContain("check `test`", Desk.Line(view));
    }

    [Fact]
    public void A_check_that_failed_in_its_last_attempt_at_the_escalated_step_is_named()
    {
        var view = Build("check", 1);

        Assert.Contains("Its check `test` failed: 1 test failed.", Desk.Report(view));
        Assert.Contains("| check `test` failed: 1 test failed", Desk.Line(view));
    }

    [Fact]
    public void A_check_that_failed_at_another_step_than_the_escalated_one_is_not_named()
    {
        var view = Build("review", 1);

        Assert.DoesNotContain("1 test failed", Desk.Report(view));
    }
}

public class DeskStandingTests
{
    private static readonly string[] Names = ["mid-step", "at the gate", "approved", "rejected", "escalated", "over budget", "escalated, waiting", "over budget, waiting"];

    public static TheoryData<string, string?> Truth() => new()
    {
        { "mid-step", null },
        { "at the gate", null },
        { "approved", "approved" },
        { "rejected", "declined" },
        { "escalated, waiting", "escalated" },
        { "over budget, waiting", "stopped for budget" },
        { "escalated", "declined by the user after escalating" },
        { "over budget", "declined by the user after stopping for budget" },
    };

    [Theory]
    [MemberData(nameof(Truth))]
    public void How_a_task_stands_is_told_only_once_it_has_completed_or_broken(string log, string? standing) =>
        Assert.Equal(standing, Desk.StandingOf(TaskViewTests.View(log)));

    [Fact]
    public void Every_way_a_log_of_the_checks_can_end_is_covered_by_the_table()
    {
        Assert.Equal(Names.Order(), Truth().Select(t => (string)t[0]).Order());
    }

    [Fact]
    public void A_gate_that_refused_but_has_not_yet_finished_the_task_is_not_told_yet()
    {
        var view = TaskViewTests.ViewOf([.. TaskViewTests.ToTheGate, new GateDecided { StepId = "approve", Approved = false }]);

        Assert.Equal(TaskOutcome.Rejected, view.Outcome);
        Assert.Null(Desk.StandingOf(view));
    }

    // Conversations' and plans' logs hold these numbers: a task told of under one is told again under another.
    [Fact]
    public void Only_an_escalation_repeated_with_no_new_attempt_adds_to_the_number_a_task_is_told_by()
    {
        static TaskEvent[] Failed(int attempt) =>
        [
            new StepStarted { StepId = "implement", Attempt = attempt, BaseCommit = "c0" },
            new StepFinished { StepId = "implement", Attempt = attempt, Succeeded = false },
            new Escalated { StepId = "implement", Reason = "r" },
        ];
        TaskEvent[] first = [TaskViewTests.ToTheGate[0], .. Failed(1)];
        TaskEvent[] again = [new Retried { StepId = "implement", From = "implement" }, .. Failed(2)];
        TaskEvent[] barred =
        [
            new Retried { StepId = "implement", From = "implement", BeforeRun = true },
            new Escalated { StepId = "implement", Reason = "r", BeforeRun = true },
        ];
        TaskEvent[] declined = [new GivenUp { By = "person" }, new TaskFinished { Outcome = TaskOutcome.Escalated }];
        static int Number(params TaskEvent[] events) => Desk.Attempts(TaskViewTests.ViewOf(events));

        Assert.Equal(1, Number(first));
        Assert.Equal(2, Number([.. first, .. again]));
        Assert.Equal(2, Number([.. first, .. barred]));
        Assert.Equal(3, Number([.. first, .. barred, .. barred]));
        Assert.Equal(4, Number([.. first, .. barred, .. barred, .. again]));
        // Only a waiting escalation is counted so: any other standing keeps the number it was told under.
        Assert.Equal(1, Number([.. first, .. barred, .. declined]));
    }

    [Fact]
    public void The_desk_has_exactly_its_tools_and_none_starts_a_task_by_itself()
    {
        // The Desk's agent calls these by name, and one more here is one more thing it may do.
        Assert.Equal(["list_tasks", "task_status", "step_evidence", "task_changes", "list_friction", "propose_task", "withdraw_proposal", "choose", "withdraw", "hand_over", "note", "repository_state", "pass_up", "add_plan_budget", "plan_changes", "draft_act", "withdraw_draft", "read_waiting", "recommend", "withdraw_recommendation", "no_action_needed", "listeners", "send_report", "post", "read_board", "withdraw_post", "branch_files", "branch_read", "branch_search"], Desk.Tools);
        Assert.DoesNotContain(Desk.Tools, t => t.Contains("start", StringComparison.Ordinal));
    }

    [Fact]
    public void The_standing_names_the_repository_its_folder_and_the_tools()
    {
        var standing = Desk.Standing("atlas", @"C:\work\atlas", ["direct", "reviewed"]);

        Assert.Contains("`atlas`", standing);
        Assert.Contains(@"`C:\work\atlas`", standing);
        Assert.All(Desk.Tools, tool => Assert.Contains($"`{tool}`", standing));
    }

    [Fact]
    public void With_the_configuration_the_standing_gives_the_limits_and_the_checks_with_their_commands()
    {
        var config = SalonJson.ParseConfig("""{ "models": { "strong": "m" }, "checks": { "build": "make", "test": "make test" }, "stepTimeoutMinutes": 45, "toolTimeoutMinutes": 7 }""");

        var standing = Desk.Standing("a", "f", [], null, config);

        var checks = Texts.Fill("desk-conditions-checks", new Dictionary<string, string> { ["checks"] = "`build` (`make`), `test` (`make test`)", ["minutes"] = "60" });
        Assert.Contains(Texts.Fill("desk-conditions", new Dictionary<string, string> { ["stepMinutes"] = "45", ["toolMinutes"] = "7", ["checks"] = "\n" + checks }), standing);
        Assert.DoesNotContain("minutes", Desk.Standing("a", "f", []));
        var unchecked_ = Desk.Standing("a", "f", [], null, SalonJson.ParseConfig("""{ "models": { "strong": "m" } }"""));
        Assert.DoesNotContain(Texts.Template("desk-conditions-checks").Split("{{")[0], unchecked_);
    }

    [Fact]
    public void A_workflows_shape_is_its_steps_with_their_levels_and_its_loops()
    {
        Assert.Equal(
            "`implement` by `strong`, `check`, `review` by `verifier`, `approve`. If `check` fails, the task returns to `implement`, at most 2 times. If `review` fails, the task returns to `implement`, at most 1 time",
            Desk.Shape(new Workflow
            {
                Id = "w",
                Steps =
                [
                    new Step { Id = "implement", Kind = StepKind.Author, Model = "strong" },
                    new Step { Id = "check", Kind = StepKind.Check },
                    new Step { Id = "review", Kind = StepKind.Verify, Model = "verifier" },
                    new Step { Id = "approve", Kind = StepKind.HumanGate },
                ],
                Loops = [new Loop("check", "implement", 2), new Loop("review", "implement", 1)],
            }));
    }

    [Fact]
    public void The_standing_gives_the_shape_of_each_workflow_it_was_given_one_for_and_the_levels_models()
    {
        var config = SalonJson.ParseConfig("""{ "provider": "claude-code", "models": { "cheap": "m-small", "strong": "m-mid" } }""");
        var shapes = new Dictionary<string, string> { ["direct"] = "`implement` by `strong`, `approve`" };

        var standing = Desk.Standing("a", "f", ["direct", "mystery"], null, config, shapes).ReplaceLineEndings("\n");

        Assert.Contains("\n- `direct`: `implement` by `strong`, `approve`.\n", standing);
        Assert.DoesNotContain("- `mystery`", standing);
        Assert.Contains(Texts.Fill("desk-levels", new Dictionary<string, string> { ["levels"] = "`cheap` (m-small), `strong` (m-mid)" }), standing);
        var assembling = SalonJson.ParseConfig("""{ "provider": "claude-code", "models": { "cheap": "m-small" }, "scopes": { "code": { "paths": ["src/**"] } } }""");
        Assert.Single(System.Text.RegularExpressions.Regex.Matches(Desk.Standing("a", "f", ["direct"], null, assembling, shapes), @"`cheap` \(m-small\)"));
        Assert.DoesNotContain("\n- `direct`:", Desk.Standing("a", "f", ["direct"], null, config).ReplaceLineEndings("\n"));
    }

    // The Desk passes this command to the user, and src/Salon.Cli reads it as typed.
    [Fact]
    public void The_standing_gives_the_command_that_retries_a_task_after_another() =>
        Assert.Contains("`salon retry <task> --after <address>`", Flat(Desk.Standing("a", "f", [])));

    private static string Flat(string text) => System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");
}

public class DeskReportTests
{
    private static TaskView Named(string log, string? name = "Fix the login") => TaskViewTests.View(log) with { Name = name };

    [Fact]
    public void A_report_holds_the_id_the_name_how_it_stands_the_files_and_the_tokens()
    {
        var report = Desk.Report(Named("approved"));

        Assert.StartsWith("Task `r` (Fix the login): approved.", report);
        Assert.Contains("It changed src/a.cs.", report);
        Assert.Contains("It used 215 weighted tokens.", report);
        Assert.DoesNotContain('\n', report);
    }

    [Fact]
    public void A_report_and_a_status_of_a_task_with_no_weighted_use_give_no_used_figure()
    {
        var view = Named("approved") with { WeightedTokens = null };

        var report = Desk.Report(view);
        var status = Desk.Status(view, null);

        Assert.DoesNotContain("It used", report);
        Assert.EndsWith("It changed src/a.cs.", report);
        Assert.Contains("Workflow `test`.\n", status);
        Assert.DoesNotContain("Used ", status);
    }

    [Fact]
    public void A_report_of_a_task_that_escalated_says_where_it_stopped_and_why()
    {
        var report = Desk.Report(Named("escalated, waiting"));

        Assert.Contains(": escalated.", report);
        Assert.Contains("It stopped at step `check`, which gave as its reason: \"the loop limit is used up", report);
    }

    [Fact]
    public void An_escalation_reason_is_quoted_as_one_line_and_cut_inside_the_quotes()
    {
        var events = new TaskEvent[]
        {
            new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r" },
            new Escalated { StepId = "check", Reason = "line one\nline two " + new string('x', 400) },
            new TaskFinished { Outcome = TaskOutcome.Escalated },
        };

        var report = Desk.Report(TaskViewTests.ViewOf(events));

        Assert.DoesNotContain('\n', report);
        Assert.Contains("which gave as its reason: \"line one line two x", report);
        Assert.Matches("which gave as its reason: \"[^\"]*…\"", report);
        Assert.True(report.Length < 600);
    }

    [Fact]
    public void A_report_of_a_task_that_changed_nothing_says_so_and_of_one_that_changed_many_counts_them()
    {
        var none = Desk.Report(TaskViewTests.ViewOf(new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r" }, new TaskFinished { Outcome = TaskOutcome.Rejected }));
        Assert.Contains("It changed no files.", none);

        var files = Enumerable.Range(1, 9).Select(i => new FileChanged { StepId = "implement", Attempt = 1, Path = $"src/f{i}.cs" }).ToArray<TaskEvent>();
        var many = Desk.Report(TaskViewTests.ViewOf([
            new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r" },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
            .. files,
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true },
            new TaskFinished { Outcome = TaskOutcome.Approved }]));

        Assert.Contains("It changed 9 files, among them src/f1.cs, src/f2.cs, src/f3.cs, src/f4.cs, src/f5.cs, src/f6.cs.", many);
        Assert.DoesNotContain("src/f7.cs", many);
    }

    [Fact]
    public void A_report_lists_the_files_the_attempts_commit_recorded_though_no_file_tool_named_them()
    {
        var report = Desk.Report(TaskViewTests.ViewOf([
            new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r" },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "c1", Files = ["src/a.cs", "src/b.cs"] },
            new TaskFinished { Outcome = TaskOutcome.Approved }]));

        Assert.DoesNotContain("changed no files", report);
        Assert.Contains("src/a.cs", report);
        Assert.Contains("src/b.cs", report);
    }

    private static readonly TaskStarted Begun = new() { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r", Models = new Dictionary<string, string> { ["strong"] = "model-s" } };

    private static TaskView Weighed(params TaskEvent[] events) => TaskViewTests.ViewOf([Begun, .. events]) with { WeightedTokens = TaskState.Fold([Begun, .. events]).TokensByModel.Values.Sum() };

    private static TaskEvent[] Attempt(int number, string? commit, string file, long? tokens, bool atLeast = false) =>
    [
        new StepStarted { StepId = "implement", Attempt = number, BaseCommit = "c0", Model = "model-s" },
        new FileChanged { StepId = "implement", Attempt = number, Path = file },
        .. tokens is { } used ? new TaskEvent[] { new UsageReported { StepId = "implement", Attempt = number, InputTokens = used, AtLeast = atLeast } } : [],
        new StepFinished { StepId = "implement", Attempt = number, Succeeded = false, Commit = commit, Files = commit is null ? [] : [file] },
    ];

    [Fact]
    public void A_stopped_attempt_followed_by_a_short_failed_one_reports_the_first_ones_files_commit_and_tokens()
    {
        var view = Weighed([
            .. Attempt(1, "0123456789abcdef", "src/kept.cs", 700, atLeast: true),
            .. Attempt(2, null, "src/lost.cs", null),
            new Escalated { StepId = "implement", Reason = "stopped" }]);

        var report = Desk.Report(view);
        var status = Desk.Status(view, null);

        Assert.Contains("It changed src/kept.cs. Work was left by attempts that did not pass: `implement` attempt 1 in commit `0123456789ab`. It used at least 700 weighted tokens.", report);
        Assert.Contains("Work was left by attempts that did not pass: `implement` attempt 1 in commit `0123456789ab`.\n", status);
        Assert.Contains("Used at least 700 weighted tokens.", status);
        Assert.Contains("Files changed so far: src/kept.cs\n", status);
        Assert.DoesNotContain("src/lost.cs", report + status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(true)]
    [InlineData(false)]
    public void What_a_pause_committed_is_left_by_a_failed_attempt_only_where_the_run_after_it_failed(bool? passed)
    {
        TaskEvent[] after = passed is { } succeeded
            ?
            [
                new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "0123456789abcdef", Model = "model-s" },
                new StepFinished { StepId = "implement", Attempt = 1, Succeeded = succeeded },
            ]
            : [];
        var view = Weighed([
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0", Model = "model-s" },
            new StepHeld { StepId = "implement", Attempt = 1, Commit = "0123456789abcdef", Files = ["src/kept.cs"] },
            .. after]);

        var status = Desk.Status(view, null);

        Assert.Equal(passed == false, status.Contains("did not pass: `implement` attempt 1 in commit `0123456789ab`"));
    }

    [Fact]
    public void A_task_whose_attempts_reported_no_tokens_has_unknown_use_and_not_none()
    {
        var view = Weighed(Attempt(1, null, "src/lost.cs", null));

        var report = Desk.Report(view);
        var status = Desk.Status(view, null);

        Assert.Contains("It changed no files. How many tokens it used is unknown.", report.Replace("weighted tokens", "tokens"));
        Assert.Contains("How many weighted tokens it used is unknown.", status);
        Assert.DoesNotContain("used 0", report + status);
    }

    [Theory]
    [InlineData(5L, false, "It used 12 weighted tokens.")]
    [InlineData(5L, true, "It used at least 12 weighted tokens.")]
    [InlineData(null, false, "It used at least 7 weighted tokens.")]
    public void A_total_is_a_lower_bound_where_any_agents_attempt_is_not_wholly_known(long? second, bool atLeast, string said)
    {
        var view = Weighed([
            .. Attempt(1, null, "a", 7),
            .. Attempt(2, null, "a", second, atLeast),
            new StepStarted { StepId = "check", Attempt = 1, BaseCommit = "c0" },
            new StepFinished { StepId = "check", Attempt = 1, Succeeded = true }]);

        Assert.Contains(said, Desk.Report(view));
    }

    [Fact]
    public void Only_the_latest_few_attempts_that_left_work_are_named_in_a_report()
    {
        var view = Weighed([.. Enumerable.Range(1, 9).SelectMany(i => Attempt(i, $"commit{i}", "a", 1))]);

        var report = Desk.Report(view);

        Assert.Contains("attempt 9 in commit `commit9`, and 6 earlier.", report);
        Assert.DoesNotContain("`commit6`", report);
    }

    [Fact]
    public void A_status_gives_what_the_attempt_under_way_wrote_apart_from_what_is_kept()
    {
        var view = Weighed(
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
            new FileChanged { StepId = "implement", Attempt = 1, Path = "src/new.cs" });

        var status = Desk.Status(view, null);

        Assert.Contains("not committed and so not yet kept: src/new.cs", status);
        Assert.DoesNotContain("Files changed so far", status);
    }

    [Fact]
    public void A_name_and_a_reason_over_several_lines_stay_in_one_line_of_the_report()
    {
        var view = Named("escalated, waiting", "two\nlines") with { EscalationReason = "first\r\nsecond" };

        var report = Desk.Report(view);

        Assert.Contains("(two lines)", report);
        Assert.Contains("first second", report);
        Assert.DoesNotContain('\n', report);
    }

    [Theory]
    [InlineData("it said \"stop\" and then \"go\"")]
    [InlineData("\"")]
    [InlineData("\"\"\" x \"")]
    [InlineData("ends with a quote\"")]
    public void A_quotation_mark_in_a_reason_cannot_end_the_quotation_of_it(string reason)
    {
        var report = Desk.Report(Named("escalated, waiting") with { EscalationReason = reason });

        var opened = report.IndexOf("as its reason: \"", StringComparison.Ordinal) + "as its reason: \"".Length;
        Assert.True(opened > "as its reason: \"".Length);
        var sentence = report[opened..].Split(" Its last attempt said:")[0];
        Assert.Equal(1, sentence.Count(c => c == '"'));
        Assert.Equal(reason.Replace('"', '\''),sentence[..sentence.IndexOf('"')]);
    }

    [Fact]
    public void A_long_reason_of_quotation_marks_is_still_quoted_once()
    {
        var report = Desk.Report(Named("escalated, waiting") with { EscalationReason = new string('"', 400) });

        var opened = report.IndexOf("as its reason: \"", StringComparison.Ordinal) + "as its reason: \"".Length;
        Assert.Equal(1, report[opened..].Split(" Its last attempt said:")[0].Count(c => c == '"'));
    }

    [Fact]
    public void A_long_reason_is_cut_and_marked()
    {
        var report = Desk.Report(Named("escalated, waiting") with { EscalationReason = new string('x', 400) });

        Assert.Contains(new string('x', 299) + "…", report);
        Assert.DoesNotContain(new string('x', 300), report);
    }
}

public class DeskStatusTests
{
    private static readonly Workflow Flow = Workflows.WithLoops();

    [Fact]
    public void A_line_for_a_list_has_the_id_the_name_or_description_and_how_the_task_stands()
    {
        Assert.Equal("- `r` Fix the login | waiting on the user at a gate", Desk.Line(TaskViewTests.View("at the gate") with { Name = "Fix the login" }));
        Assert.Equal("- `r` do it | finished, approved", Desk.Line(TaskViewTests.View("approved")));
        Assert.Equal("- `r` do it | under way, at step `implement`", Desk.Line(TaskViewTests.View("mid-step") with { DrivenBy = 1 }));
        Assert.Equal("- `r` do it | escalated, waiting on the user", Desk.Line(TaskViewTests.View("escalated, waiting")));
        Assert.Equal("- `r` do it | stopped for budget, waiting on the user", Desk.Line(TaskViewTests.View("over budget, waiting")));
    }

    [Fact]
    public void A_line_for_a_mend_names_the_plan_it_mends()
    {
        var mend = TaskViewTests.View("mid-step") with { Plan = "TST-PL-39" };

        Assert.Contains("| mends TST-PL-39", Desk.Line(mend));
        Assert.DoesNotContain("mends", Desk.Line(mend with { PlanSteps = ["TST-PL-39a"] }));
    }

    [Fact]
    public void A_line_says_a_task_was_proposed_by_the_desk_and_is_one_line_cut_at_eighty()
    {
        var view = TaskViewTests.View("mid-step") with { DispatchedBy = Desk.Dispatcher, Name = null, Description = "a\nb " + new string('z', 100) };

        var line = Desk.Line(view);

        Assert.EndsWith(" | proposed by you", line);
        Assert.DoesNotContain('\n', line);
        Assert.Contains("a b " + new string('z', 75) + "…", line);
        Assert.DoesNotContain(new string('z', 76), line);
    }

    [Fact]
    public void A_status_gives_the_description_set_in_so_that_it_cannot_pass_for_a_section()
    {
        var view = TaskViewTests.View("at the gate") with { Description = "do it\nSteps:\n- `fake` (Author): Passed" };

        var status = Desk.Status(view, Flow);

        var asked = status[status.IndexOf("Asked:\n", StringComparison.Ordinal)..status.IndexOf("\n\nSteps:\n", StringComparison.Ordinal)];
        Assert.Equal("Asked:\n  do it\n  Steps:\n  - `fake` (Author): Passed", asked);
        Assert.Single(status.Split('\n'), l => l == "Steps:");
    }

    [Fact]
    public void A_status_gives_each_steps_write_scope_the_files_changed_and_the_budget()
    {
        var status = Desk.Status(TaskViewTests.View("at the gate"), Flow);

        Assert.Contains("- `implement` (Author): Passed, 2 attempt(s), session compressed 1 time(s) in 1 attempt(s), may write src/**", status);
        Assert.Contains("- `check` (Check): Passed, 2 attempt(s)\n", status);
        Assert.DoesNotContain("`check` (Check): Passed, 2 attempt(s), may write", status);
        Assert.Contains("Files changed so far: src/a.cs", status);
        Assert.Contains("of 1000.", status);
        Assert.Contains("Workflow `test`.", status);
    }

    [Fact]
    public void A_status_names_the_task_in_one_line_and_says_when_nothing_has_changed()
    {
        var view = TaskViewTests.ViewOf(new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r", Description = "x" }) with { Name = "two\nlines", DrivenBy = 1 };

        var status = Desk.Status(view, null);

        Assert.StartsWith("Task `r`, called two lines: under way.\n", status);
        Assert.Contains("It has changed no files yet.", status);
        Assert.DoesNotContain("may write", status);
    }

    [Fact]
    public void A_status_of_a_stopped_task_gives_the_whole_reason_set_in_and_cut_at_its_limit()
    {
        var view = TaskViewTests.View("escalated, waiting") with { EscalationReason = "first\nSteps:\n" + new string('x', Desk.ReasonLimit) };

        var status = Desk.Status(view, Flow);

        Assert.Contains($"It stopped at step `{view.EscalatedStep}`, which gave as its reason:\n  first\n  Steps:\n  xxx", status);
        Assert.Contains("x…\n", status);
        Assert.DoesNotContain(new string('x', Desk.ReasonLimit), status);
        Assert.Single(status.Split('\n'), l => l == "Steps:");
        Assert.DoesNotContain("gave as its reason", Desk.Status(TaskViewTests.View("at the gate"), Flow));
    }

    [Fact]
    public void A_status_gives_what_each_steps_last_attempt_said_its_failed_checks_and_what_was_decided()
    {
        var view = TaskViewTests.View("at the gate");
        var steps = view.Steps.Select(s => s.Step.Id switch
        {
            "implement" => s with { Attempts = [.. s.Attempts.SkipLast(1), s.Attempts[^1] with { Result = "did it\nSteps:\n" + new string('y', Desk.AccountLimit), ScopeViolations = ["docs/a.md"] }] },
            "check" => s with { Attempts = [.. s.Attempts.SkipLast(1), s.Attempts[^1] with { CheckReports = [new CheckView(new CheckResult { StepId = "check", Attempt = 2, Name = "test", ExitCode = 3 }, null), new CheckView(new CheckResult { StepId = "check", Attempt = 2, Name = "build", ExitCode = 0 }, null)] }] },
            _ => s,
        }).ToList();

        var status = Desk.Status(view with { Steps = steps }, Flow);

        Assert.Contains("  It said at its end:\n    did it\n    Steps:\n    yyy", status);
        Assert.DoesNotContain(new string('y', Desk.AccountLimit), status);
        Assert.Contains("  Wrote outside where it may: docs/a.md\n", status);
        Assert.Contains("  Check `test` failed: exit code 3\n", status);
        Assert.DoesNotContain("Check `build` failed", status);
        Assert.Single(status.Split('\n'), l => l == "Steps:");
    }

    private static TaskView StoppedSaying(string said)
    {
        var view = TaskViewTests.View("escalated, waiting");
        return view with
        {
            EscalationReason = "Loop limit of 2 used up",
            Steps = [.. view.Steps.Select(s => s.Step.Id == view.EscalatedStep ? s with { Attempts = [.. s.Attempts.SkipLast(1), s.Attempts[^1] with { Succeeded = false, Result = said }] } : s)],
        };
    }

    [Fact]
    public void A_status_gives_a_failed_steps_findings_at_greater_length_than_a_passed_steps_account()
    {
        var status = Desk.Status(StoppedSaying(new string('f', Desk.FindingsLimit + 5)), Flow);

        Assert.True(Desk.FindingsLimit > Desk.AccountLimit);
        Assert.Contains(new string('f', Desk.FindingsLimit) + "…", status);
        Assert.DoesNotContain(new string('f', Desk.FindingsLimit + 1), status);
    }

    [Fact]
    public void A_report_of_a_task_stopped_at_a_loops_limit_gives_what_the_failed_step_last_said()
    {
        var report = Desk.Report(StoppedSaying("the plan \"contradicts\"\nitself " + new string('z', 400)));

        Assert.Contains("which gave as its reason: \"Loop limit of 2 used up\"", report);
        Assert.Contains(" Its last attempt said: \"the plan 'contradicts' itself zzz", report);
        Assert.Contains("…\" `task_status` gives more of it.", report);
        Assert.DoesNotContain(new string('z', 300), report);
        Assert.DoesNotContain('\n', report);
        Assert.DoesNotContain("Its last attempt said", Desk.Report(StoppedSaying("Loop limit of 2 used up")));
        Assert.Contains(" Its last attempt said: \"short\" It changed", Desk.Report(StoppedSaying("short")));
        Assert.DoesNotContain("Its last attempt said", Desk.Report(StoppedSaying("no way") with { EscalationReason = "Cannot be done as asked: no way" }));
        Assert.DoesNotContain("Its last attempt said", Desk.Report(TaskViewTests.View("approved")));
    }

    [Fact]
    public void Paths_are_each_one_line_and_cut_and_the_list_is_cut()
    {
        var paths = Enumerable.Range(0, Desk.PathsShown + 3).Select(i => $"src/{i}.cs").ToList();

        Assert.Equal("a b, " + new string('p', Desk.PathLimit - 1) + "…", Desk.Paths(["a\nb", new string('p', Desk.PathLimit + 10)]));
        Assert.EndsWith($"src/{Desk.PathsShown - 1}.cs and 3 more", Desk.Paths(paths));
    }

    [Fact]
    public void A_file_a_command_left_is_not_said_to_be_written_outside_where_the_attempt_may()
    {
        var view = TaskViewTests.View("at the gate");
        var steps = view.Steps.Select(s => s.Step.Id == "implement"
            ? s with { Attempts = [.. s.Attempts.SkipLast(1), s.Attempts[^1] with { PutBack = ["notes.txt", "made.txt"], PutBackByCommand = ["made.txt"] }] }
            : s).ToList();

        var lines = Desk.Status(view with { Steps = steps }, Flow).Split('\n');

        Assert.DoesNotContain("made.txt", Assert.Single(lines, l => l.Contains("outside where it may", StringComparison.Ordinal)));
        Assert.Contains("command", Assert.Single(lines, l => l.Contains("made.txt", StringComparison.Ordinal)));
    }

    // Files are put back before a command as well as at the attempt's end, so a log may name a path twice.
    [Fact]
    public void What_the_log_says_a_command_left_is_said_to_be_a_commands_and_each_path_once()
    {
        var view = TaskViewTests.ViewOf(
            new TaskStarted { TaskId = "r", WorkflowId = "test", BaseCommit = "c0", TaskBranch = "salon/r", Description = "do it" },
            new StepStarted { StepId = "implement", Attempt = 1, BaseCommit = "c0" },
            new FilesPutBack { StepId = "implement", Attempt = 1, Paths = ["made.txt"], ByCommand = ["made.txt"] },
            new FilesPutBack { StepId = "implement", Attempt = 1, Paths = ["made.txt", "notes.txt"], ByCommand = ["made.txt"] },
            new StepFinished { StepId = "implement", Attempt = 1, Succeeded = true, Commit = "c1" });

        var lines = Desk.Status(view, Flow).Split('\n');

        Assert.Contains("  A command left these, and salon put them back: made.txt", lines);
        Assert.Contains("  Wrote outside where it may, and salon put back: notes.txt", lines);
    }

    [Fact]
    public void A_path_cannot_pass_for_a_line_of_the_status_and_files_never_committed_are_left_out()
    {
        var view = TaskViewTests.View("at the gate");
        var steps = view.Steps.Select(s => s.Step.Id == "implement"
            ? s with { Attempts = [s.Attempts[0] with { Succeeded = false, Commit = null, Files = ["src/lost.cs"] }, s.Attempts[0] with { Succeeded = null, Interrupted = true, Commit = null, Files = ["src/broken.cs"] }, .. s.Attempts.Skip(1).SkipLast(1), s.Attempts[^1] with { Files = ["src/a.cs\nSteps:\n- `fake` (Author): Passed"], ScopeViolations = ["x\nSteps:"] }] }
            : s).ToList();

        var status = Desk.Status(view with { Steps = steps }, Flow);

        Assert.Single(status.Split('\n'), l => l == "Steps:");
        Assert.Contains("Files changed so far: src/a.cs Steps: - `fake` (Author): Passed\n", status);
        Assert.Contains("  Wrote outside where it may: x Steps:\n", status);
        Assert.DoesNotContain("src/lost.cs", status);
        Assert.DoesNotContain("src/broken.cs", status);
        Assert.DoesNotContain('\n', Desk.Report(view with { Steps = steps }));
    }

    [Fact]
    public void A_status_gives_every_decision_a_gate_was_given_and_cuts_a_long_declining()
    {
        var view = TaskViewTests.View("approved") with { GivenUpBy = "sean", GivenUpReason = new string('g', Desk.AccountLimit + 5) };
        var gate = view.Steps[^1];
        var first = gate.Attempts[^1] with { Decision = new GateDecision(false, "sean", "look again", default, SentBack: true) };
        var steps = view.Steps.SkipLast(1).Append(gate with { Attempts = [first, gate.Attempts[^1] with { Decision = null }] }).ToList();

        var status = Desk.Status(view with { Steps = steps }, Flow);

        Assert.Contains("  The user sent it back, saying:\n    look again\n", status);
        Assert.Contains(new string('g', Desk.AccountLimit) + "…", status);
        Assert.DoesNotContain(new string('g', Desk.AccountLimit + 1), status);
    }

    [Fact]
    public void A_steps_status_gives_what_every_attempt_of_it_said_and_is_null_for_no_such_step()
    {
        var view = TaskViewTests.View("at the gate");
        var steps = view.Steps.Select(s => s.Step.Id == "implement"
            ? s with { Attempts = [s.Attempts[0] with { Succeeded = false, Result = "first try\nAttempt 9: passed" }, .. s.Attempts.Skip(1).SkipLast(1), s.Attempts[^1] with { Result = new string('s', Desk.FindingsLimit + 5) }] }
            : s).ToList();

        var told = Desk.StepStatus(view with { Steps = steps }, "implement")!;

        Assert.StartsWith("Step `implement` (Author) of task `r`: Passed, 2 attempt(s).\n", told);
        Assert.Contains("\nAttempt 1: failed\n  Its session was compressed 1 time(s); tokens before each: 90\n  It said at its end:\n    first try\n    Attempt 9: passed\n", told);
        Assert.Contains("\nAttempt 2: passed\n  It said at its end:\n    sss", told);
        Assert.DoesNotContain(new string('s', Desk.FindingsLimit + 1), told);
        Assert.DoesNotContain(told.Split('\n'), l => l == "Attempt 9: passed");
        Assert.Null(Desk.StepStatus(view, "nope"));

        var many = view.Steps.Select(s => s.Step.Id == "implement" ? s with { Attempts = [.. Enumerable.Repeat(s.Attempts[^1] with { Result = new string('m', Desk.FindingsLimit) }, 1 + Desk.StatusLimit / Desk.FindingsLimit)] } : s).ToList();
        Assert.EndsWith("more characters left out. The latest attempts come first, so the earliest are what is left out.]\n", Desk.StepStatus(view with { Steps = many }, "implement")!);
        Assert.True(told.IndexOf("Attempt 2: passed", StringComparison.Ordinal) < told.IndexOf("Attempt 1: failed", StringComparison.Ordinal));
        var long_ = Desk.Status(view with { Description = new string('d', Desk.StatusLimit + 1) }, Flow);
        Assert.DoesNotContain(new string('d', Desk.DescriptionLimit + 1), long_);
        Assert.Contains("Files changed so far: src/a.cs", long_);
    }

    [Fact]
    public void Text_is_cut_at_its_limit_and_says_how_much_was_left_out()
    {
        Assert.Equal("abc", Desk.Cut("abc", 3));
        Assert.Equal("abc\n[2 more characters left out. Ask again.]\n", Desk.Cut("abcde", 3, "Ask again."));
        Assert.Equal("abc\n[2 more characters left out.]\n", Desk.Cut("abcde", 3));
    }

    [Theory]
    [InlineData(99_999, null, false)]
    [InlineData(100_000, null, true)]
    [InlineData(0, 1L, false)]
    [InlineData(1, 1L, true)]
    [InlineData(100_000, 400_000L, true)]
    [InlineData(99_999, 400_000L, false)]
    [InlineData(74_999, 150_000L, false)]
    [InlineData(75_000, 150_000L, true)]
    public void The_desk_is_told_its_sessions_size_from_a_hundred_thousand_tokens_or_half_of_what_it_is_compressed_at(long tokens, long? compressAt, bool told)
    {
        Assert.Equal(told, Desk.SizeTold(tokens, compressAt) is not null);
    }

    [Fact]
    public void What_the_desk_is_told_of_its_size_gives_the_figure_and_names_the_tool()
    {
        var told = Desk.SizeTold(1_234_567, null);

        Assert.Contains("1,234,567", told);
        Assert.Contains($"`{Desk.HandOver}`", told);
    }

    [Fact]
    public void A_status_says_why_a_task_was_declined_why_it_is_not_merged_and_what_a_gate_was_told()
    {
        var view = TaskViewTests.View("approved") with { GivenUpBy = "sean", GivenUpReason = "wrong scope", Merge = new MergeStanding("main", null, "It conflicts with main in src/a.cs.") };
        var gate = view.Steps[^1];
        var steps = view.Steps.SkipLast(1).Append(gate with { Attempts = [.. gate.Attempts.SkipLast(1), gate.Attempts[^1] with { Decision = new GateDecision(false, "sean", "look again", default, SentBack: true) }] }).ToList();

        var status = Desk.Status(view with { Steps = steps }, Flow);

        Assert.Contains("The user declined it, saying:\n  wrong scope\n", status);
        Assert.Contains("Not merged:\n  It conflicts with main in src/a.cs.\n", status);
        Assert.Contains("  The user sent it back, saying:\n    look again\n", status);
    }
}

public class ProposalFoldTests
{
    private static ConversationState Fold(params TaskEvent[] events) =>
        ConversationState.Fold(events.Select((e, i) => e with { Seq = i + 1, At = new DateTimeOffset(2026, 11, 26, 9, 0, 0, TimeSpan.Zero).AddSeconds(i) }));

    private static TaskProposed Proposed(string id = "P1") => new() { Id = id, Name = "n", Description = "d", Workflow = "direct", Budget = 5 };

    public static TheoryData<TaskEvent, string> Events() => new()
    {
        { new TaskProposed { Id = "P1", Name = "n\u00e9", Description = "line\none \"two\"", Workflow = "direct", Budget = 9, Where = "after:t1", Why = "because" }, "taskProposed" },
        { new ProposalDecided { Id = "P1", Approved = true, TaskId = "t-1", Description = "changed" }, "proposalDecided" },
        { new ProposalDecided { Id = "P1", Approved = false, Note = "no" }, "proposalDecided" },
        { new TaskReported { TaskId = "t-1", Standing = "approved" }, "taskReported" },
        { new ProposalDecided { Id = "P1", Approved = true, Waiting = true }, "proposalDecided" },
        { new WaitingProposalStarted { Id = "P1", TaskId = "t-1", Anyway = true }, "waitingProposalStarted" },
        { new ProposalHeld { Id = "P1", Awaited = "SAL-TK-4", Why = "declined" }, "proposalHeld" },
        { new ProposalDropped { Id = "P1" }, "proposalDropped" },
    };

    [Fact]
    public void A_proposals_after_list_comes_back_from_its_line()
    {
        var line = SalonJson.SerializeEvent(Proposed() with { After = ["SAL-TK-4", "SAL-PL-2a"], Seq = 1, At = DateTimeOffset.UnixEpoch });

        Assert.Equal(["SAL-TK-4", "SAL-PL-2a"], ((TaskProposed)SalonJson.ParseEvent(line)).After);
    }

    private static readonly ProposalDecided Wait = new() { Id = "P1", Approved = true, Waiting = true };

    [Fact]
    public void A_proposal_approved_to_wait_is_waiting_and_not_open()
    {
        var one = Assert.Single(Fold(Proposed(), Wait).Proposals);

        Assert.Equal((true, false, false, false), (one.Waiting, one.Open, one.Held, one.Dropped));
    }

    [Fact]
    public void A_waiting_proposal_that_starts_has_its_task_and_no_claim()
    {
        var one = Assert.Single(Fold(Proposed(), Wait, new ProposalClaimed { Id = "P1" }, new WaitingProposalStarted { Id = "P1", TaskId = "t-2" }).Proposals);

        Assert.Equal(("t-2", false, false), (one.Decided!.TaskId, one.Waiting, one.Claimed));
        Assert.True(one.Decided.Waiting);
    }

    [Fact]
    public void A_held_proposal_keeps_waiting()
    {
        var one = Assert.Single(Fold(Proposed(), Wait, new ProposalHeld { Id = "P1", Awaited = "SAL-TK-4", Why = "declined" }).Proposals);

        Assert.Equal((true, true), (one.Waiting, one.Held));
    }

    [Fact]
    public void A_held_proposal_waits_on_the_person_and_one_that_waits_unheld_does_not()
    {
        var held = new ProposalHeld { Id = "P1", Awaited = "SAL-TK-4", Why = "SAL-TK-4 was declined" };

        Assert.Equal(1, WaitRule.OpenItems(Fold(Proposed(), Wait, held), []));
        Assert.Equal(0, WaitRule.OpenItems(Fold(Proposed(), Wait), []));
        Assert.Equal(0, WaitRule.OpenItems(Fold(Proposed(), Wait, held, new ProposalDropped { Id = "P1" }), []));
    }

    [Fact]
    public void An_open_fork_from_an_old_log_waits_on_the_person_and_advice_does_not()
    {
        var old = new ForkPut { Id = "F1", Fork = "Which?", Options = [] };

        Assert.Equal(1, WaitRule.OpenItems(Fold(old), []));
        Assert.Equal(0, WaitRule.OpenItems(Fold(old with { Advice = true }), []));
    }

    [Fact]
    public void A_dropped_proposal_stops_waiting_and_loses_its_claim()
    {
        var one = Assert.Single(Fold(Proposed(), Wait, new ProposalClaimed { Id = "P1" }, new ProposalDropped { Id = "P1" }).Proposals);

        Assert.Equal((false, true, false), (one.Waiting, one.Dropped, one.Claimed));
    }

    [Fact]
    public void A_proposal_approved_to_wait_loses_the_claim_of_its_approval_and_can_be_claimed_again()
    {
        var one = Assert.Single(Fold(Proposed(), new ProposalClaimed { Id = "P1" }, Wait).Proposals);
        Assert.False(one.Claimed);

        var claimed = Assert.Single(Fold(Proposed(), Wait, new ProposalClaimed { Id = "P1" }).Proposals);
        Assert.True(claimed.Claimed);
    }

    [Fact]
    public void A_waiting_proposal_is_not_withdrawn_and_the_new_events_change_nothing_for_other_proposals()
    {
        var state = Fold(Proposed(), Wait, new ProposalWithdrawn { Id = "P1" },
            new ProposalHeld { Id = "P9", Awaited = "a", Why = "w" }, new ProposalDropped { Id = "P9" }, new WaitingProposalStarted { Id = "P9", TaskId = "t" });

        var one = Assert.Single(state.Proposals);
        Assert.Equal((true, false, false), (one.Waiting, one.Withdrawn, one.Dropped));
    }

    [Fact]
    public void A_start_or_drop_of_an_open_proposal_changes_nothing()
    {
        var one = Assert.Single(Fold(Proposed(), new WaitingProposalStarted { Id = "P1", TaskId = "t" }, new ProposalDropped { Id = "P1" }, new ProposalHeld { Id = "P1", Awaited = "a", Why = "w" }).Proposals);

        Assert.Equal((true, false, false, null), (one.Open, one.Held, one.Dropped, one.Decided));
    }

    [Fact]
    public void An_older_proposal_and_decision_without_after_or_waiting_read_as_before()
    {
        var asked = (TaskProposed)SalonJson.ParseEvent("""{"type":"taskProposed","seq":1,"at":"2026-01-01T00:00:00+00:00","id":"P1","name":"n","description":"d","workflow":"direct"}""");
        var decided = (ProposalDecided)SalonJson.ParseEvent("""{"type":"proposalDecided","seq":2,"at":"2026-01-01T00:00:00+00:00","id":"P1","approved":true,"taskId":"t"}""");

        Assert.Null(asked.After);
        Assert.DoesNotContain("\"after\"", SalonJson.SerializeEvent(asked));
        Assert.False(decided.Waiting);
        Assert.False(Assert.Single(Fold(asked, decided).Proposals).Waiting);
    }

    [Theory]
    [MemberData(nameof(Events))]
    public void Each_new_event_is_one_line_with_its_discriminator_and_comes_back_whole(TaskEvent e, string discriminator)
    {
        var line = SalonJson.SerializeEvent(e with { Seq = 3, At = DateTimeOffset.UnixEpoch });

        var parsed = SalonJson.ParseEvent(line);

        Assert.DoesNotContain('\n', line);
        Assert.Contains($"\"{discriminator}\"", line);
        Assert.Equal(e, parsed with { Seq = 0, At = default });
    }

    [Fact]
    public void A_proposal_is_open_until_it_is_decided_and_then_holds_the_decision()
    {
        var open = Fold(Proposed());
        Assert.True(Assert.Single(open.Proposals).Open);

        var decided = Fold(Proposed(), new ProposalDecided { Id = "P1", Approved = true, TaskId = "t" });
        var one = Assert.Single(decided.Proposals);
        Assert.False(one.Open);
        Assert.Equal("t", one.Decided!.TaskId);
    }

    [Fact]
    public void A_decision_for_no_open_proposal_changes_nothing()
    {
        var state = Fold(Proposed(), new ProposalDecided { Id = "P9", Approved = false }, new ProposalDecided { Id = "P1", Approved = false, Note = "first" }, new ProposalDecided { Id = "P1", Approved = true, TaskId = "late" });

        var one = Assert.Single(state.Proposals);
        Assert.False(one.Decided!.Approved);
        Assert.Equal("first", one.Decided.Note);
        Assert.Null(one.Decided.TaskId);
    }

    [Fact]
    public void Proposals_are_kept_in_the_order_they_were_made_and_a_report_is_remembered_by_task_and_standing()
    {
        var state = Fold(Proposed("P1"), Proposed("P2"), new TaskReported { TaskId = "a", Standing = "escalated" }, new TaskReported { TaskId = "a", Standing = "approved" }, new TaskReported { TaskId = "a", Standing = "approved" });

        Assert.Equal(["P1", "P2"], state.Proposals.Select(p => p.Asked.Id));
        Assert.Equal(2, state.Reported.Count);
        Assert.Contains(("a", "escalated", 0), state.Reported);
        Assert.Contains(("a", "approved", 0), state.Reported);
    }

    [Fact]
    public void A_proposal_defaults_to_running_alongside()
    {
        Assert.Equal("alongside", Proposed().Where);
        Assert.Equal("", Proposed().Why);
    }
}
