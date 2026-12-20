namespace Salon.Core.Tests;

public class AttemptEvidenceTests
{
    private const string Secret = "hunter2-secret";

    private static readonly Workflow Reviewed = new()
    {
        Id = "w",
        Steps =
        [
            new Step { Id = "implement", Kind = StepKind.Author },
            new Step { Id = "check", Kind = StepKind.Check, Checks = ["test"] },
            new Step { Id = "review", Kind = StepKind.Verify },
            new Step { Id = "approve", Kind = StepKind.HumanGate },
        ],
    };

    private static readonly SalonConfig Config =
        SalonJson.ParseConfig("""{ "checks": { "test": { "run": "dotnet test", "reads": "dotnet-test" } } }""");

    [Fact]
    public void A_passing_check_stands_beside_the_authors_claim_that_nothing_checked()
    {
        var text = Whole(Read(
        [
            Started("implement", 1, "base"),
            new ChangeDescribed { StepId = "implement", Attempt = 1, Text = "Adds a thing." },
            Finished("implement", 1, true, "aaa", "Nothing checked this."),
            Started("check", 1, "aaa"),
            Check("test", 0),
            Finished("check", 1, true),
        ]));

        Assert.Contains("`test`: passed, exit code 0", Section(text, "Check results"));
        Assert.Contains("the attempt's commit", Section(text, "Check results"));
        Assert.Contains("These are claims", Section(text, "Author's claims"));
        Assert.Contains("| Nothing checked this.", Section(text, "Author's claims"));
        Assert.Contains("This attempt has none", Section(text, "Reviewers' verdicts"));
    }

    [Fact]
    public void Each_start_of_an_interrupted_attempt_is_cited_by_its_own_record_with_its_own_evidence()
    {
        var text = Whole(Read(
        [
            Started("implement", 1, "base"),
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "build" },
            Started("implement", 1, "base"),
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test" },
            Finished("implement", 1, true, "aaa"),
        ]));

        Assert.Contains("- Start TST-TK-1#2: began from commit base; no end is recorded.", text);
        Assert.Contains("- Start TST-TK-1#4: began from commit base; passed, commit aaa (record TST-TK-1#6).", text);
        var tools = Section(text, "Recorded tool use").Split("Of start ");
        Assert.Contains("`build`: 1 call(s): 1 with no end recorded", tools[1]);
        Assert.DoesNotContain("`test`", tools[1]);
        Assert.Contains("`test`: 1 call(s)", tools[2]);
    }

    [Fact]
    public void A_review_of_an_earlier_attempt_is_never_offered_for_a_later_one()
    {
        TaskEvent[] events =
        [
            Started("implement", 1, "base"),
            Finished("implement", 1, true, "aaa"),
            Started("review", 1, "aaa"),
            new ReportSent { StepId = "review", Attempt = 1, Findings = [new Finding(FindingKind.ToFix, "Broken", "Line one")] },
            Finished("review", 1, false),
            Started("implement", 2, "aaa"),
            Finished("implement", 2, true, "bbb"),
        ];

        var later = Section(Whole(Read(events)), "Reviewers' verdicts");
        var earlier = Section(Whole(Read(events, attempt: 1)), "Reviewers' verdicts");

        Assert.Contains("This attempt has none", later);
        Assert.DoesNotContain("Broken", later);
        Assert.Contains(": failed (record", earlier);
        Assert.Contains("| Broken", earlier);
    }

    // Each row is what a run of the check left: exit code, the faults, and how many tests were run again alone.
    [Theory]
    [InlineData(0, false, false, 1, "passed on a second run, exit code 0; the first run failed; salon ran 1 test(s) alone, not the whole check, again; report of the second run: 1 test passed")]
    [InlineData(1, false, false, 1, "failed, exit code 1; the first run failed; salon ran 1 test(s) alone, not the whole check, again, which did not pass; report of the first run: ")]
    [InlineData(0, true, false, 0, "passed on a second run, exit code 0; the first run was a fault; salon ran the whole check again; report of the second run: ")]
    [InlineData(1, true, true, 0, "failed, exit code 1; the first run was a fault; salon ran the whole check again, which was a fault too")]
    public void A_check_run_twice_says_how_each_run_went_and_which_the_report_is_of(int exit, bool fault, bool again, int tests, string said)
    {
        var output = $"Passed!  - Failed:     0, Passed:     1, Skipped:     0, Total:     1, Duration: 1 s - A.dll (net9.0)\n";
        if (exit != 0)
        {
            output = "Failed!  - Failed:     1, Passed:     2, Skipped:     0, Total:     3, Duration: 1 s - A.dll (net9.0)\n";
        }

        var rerun = new CheckRerun
        {
            Check = "test",
            Fault = fault ? Secret : null,
            FaultAgain = again ? Secret : null,
            Tests = [.. Enumerable.Repeat(Secret, tests)],
            First = Secret,
            Second = Secret,
        };

        var text = Whole(Read(
        [
            Started("implement", 1, "base"),
            Finished("implement", 1, true, "aaa"),
            Started("check", 1, "aaa"),
            Check("test", exit, output) with { Rerun = rerun },
            Finished("check", 1, exit == 0),
        ]));

        Assert.Contains(said, Section(text, "Check results"));
        Assert.DoesNotContain(Secret, text);
    }

    [Fact]
    public void A_review_that_sent_no_report_is_said_to_have_no_findings_recorded()
    {
        var text = Whole(Read(
        [
            Started("implement", 1, "base"),
            Finished("implement", 1, true, "aaa"),
            Started("review", 1, "aaa"),
            Finished("review", 1, true, result: "pass"),
        ]));

        Assert.Contains("Findings: none recorded.", Section(text, "Reviewers' verdicts"));
    }

    [Fact]
    public void An_unread_configuration_is_said_to_leave_out_the_reports()
    {
        var text = Whole(Read(
        [
            Started("implement", 1, "base"),
            Finished("implement", 1, true, "aaa"),
            Started("check", 1, "aaa"),
            Check("test", 0),
            Finished("check", 1, true),
        ], configured: false));

        Assert.Contains("configuration could not be read", Section(text, "Unknown or in conflict"));
    }

    [Theory]
    [InlineData("aaa", "other", "DIFFERS from the attempt's commit")]
    [InlineData(null, "other", "cannot be compared")]
    public void A_check_that_began_from_another_commit_is_marked(string? commit, string began, string said)
    {
        var text = Whole(Read(
        [
            Started("implement", 1, "base"),
            Finished("implement", 1, true, commit),
            Started("check", 1, began),
            Check("test", 0),
            Finished("check", 1, true),
        ]));

        Assert.Contains(said, Section(text, "Check results"));
    }

    [Theory]
    [InlineData($"  Failed {Secret} [1 ms]\n  Error Message:\n   {Secret}\nFailed!  - Failed:     1, Passed:     2, Skipped:     0, Total:     3, Duration: 1 s - A.dll (net9.0)\n")]
    [InlineData($"MSBUILD : error MSB1003: {Secret}\n")]
    [InlineData(Secret)]
    public void Nothing_a_call_was_given_or_a_command_printed_is_in_any_part(string output)
    {
        var parts = AttemptEvidenceText.Parts(Read(
        [
            Started("implement", 1, "base"),
            new ToolCallStarted { StepId = "implement", Attempt = 1, Tool = "test", Select = [Secret] },
            new ToolCallFinished { StepId = "implement", Attempt = 1, Call = 3, ExitCode = 1, Output = Secret, End = ToolCallFinished.Completed },
            new ToolCallRefused { StepId = "implement", Attempt = 1, Tool = "edit_file", Select = [Secret], Reason = Secret },
            Finished("implement", 1, true, "aaa"),
            Started("check", 1, "aaa"),
            Check("test", 1, output),
            Finished("check", 1, false, result: $"check failed: test: {Secret}"),
        ]));

        Assert.Contains("failed, exit code 1", Whole(parts));
        Assert.DoesNotContain(Secret, Whole(parts));
    }

    [Fact]
    public void A_long_answer_comes_in_parts_within_the_limit_that_together_hold_everything()
    {
        string[] lines = [.. Enumerable.Range(0, 1500).Select(i => $"line {i:D4} of the closing words")];
        var evidence = Read(
        [
            Started("implement", 1, "base"),
            new ChangeDescribed { StepId = "implement", Attempt = 1, Text = new string('§', 30_000) },
            Finished("implement", 1, true, "aaa", string.Join('\n', lines)),
        ]);

        var parts = AttemptEvidenceText.Parts(evidence);

        Assert.True(parts.Count > 3);
        Assert.All(parts, part => Assert.True(part.Length <= AttemptEvidenceText.PartLimit, $"{part.Length} characters"));
        Assert.All(parts.Select((part, at) => (part, at)), p => Assert.Contains($"Part {p.at + 1} of {parts.Count}.", p.part));
        Assert.All(lines, line => Assert.Single(parts, part => part.Contains(line)));
        Assert.Equal(30_000, Whole(parts).Count(c => c == '§'));
        Assert.Contains("## Recorded tool use", parts[^1]);
        Assert.Equal(parts, AttemptEvidenceText.Parts(evidence));
    }

    [Fact]
    public void A_blank_line_at_the_end_of_a_part_is_not_lost()
    {
        const int blank = 6000;
        var words = "first\n" + new string('\n', blank) + "last";

        var parts = AttemptEvidenceText.Parts(Read(
        [
            Started("implement", 1, "base"),
            Finished("implement", 1, true, "aaa", words),
        ]));

        Assert.True(parts.Count > 2);
        Assert.Equal(blank, parts.Sum(part => part.Split('\n').Count(line => line == "    | ")));
    }

    [Fact]
    public void Records_that_disagree_or_say_nothing_are_said_to()
    {
        var disagreeing = Whole(Read(
        [
            Started("implement", 1, "base"),
            Finished("implement", 1, true, "aaa"),
            Started("check", 1, "aaa"),
            Check("test", 1),
            Finished("check", 1, true),
        ]));
        var silent = Whole(Read(
        [
            Started("implement", 1, "base"),
            Finished("implement", 1, true, "aaa"),
            Started("check", 1, "aaa"),
        ]));

        Assert.Contains("is recorded as passed (TST-TK-1#", Section(disagreeing, "Unknown or in conflict"));
        Assert.Contains("and check `test` as exit code 1", disagreeing);
        Assert.Contains("`test`: no result is recorded", silent);
        Assert.Contains("No end is recorded.", silent);
    }

    [Theory]
    [InlineData("approve", "A gate is decided by a person and has no attempts")]
    [InlineData("review", "This step has not run")]
    public void A_gate_and_a_step_that_never_ran_are_said_plainly(string step, string said) =>
        Assert.Contains(said, Whole(Read([Started("implement", 1, "base")], step)));

    private static StepStarted Started(string step, int attempt, string commit) =>
        new() { StepId = step, Attempt = attempt, BaseCommit = commit };

    private static StepFinished Finished(string step, int attempt, bool succeeded, string? commit = null, string result = "") =>
        new() { StepId = step, Attempt = attempt, Succeeded = succeeded, Commit = commit, Result = result };

    private static CheckResult Check(string name, int exit, string output = "") =>
        new() { StepId = "check", Attempt = 1, Name = name, ExitCode = exit, Output = output };

    // The task's start is record 1, and the events given are numbered from 2.
    private static AttemptEvidence Read(TaskEvent[] events, string step = "implement", int? attempt = null, bool configured = true)
    {
        TaskEvent[] log =
        [
            new TaskStarted { TaskId = "t1", WorkflowId = "w", BaseCommit = "base", TaskBranch = "salon/t1", Address = "TST-TK-1" },
            .. events,
        ];
        var task = new SavedTask("t1", Reviewed, null, [.. log.Select((e, at) => e with { Seq = at + 1 })]);
        var evidence = AttemptEvidence.Read(task, "log", step, attempt, configured ? Config : null, out var refusal);
        Assert.Null(refusal);
        return evidence!;
    }

    private static string Whole(AttemptEvidence evidence) => Whole(AttemptEvidenceText.Parts(evidence));

    private static string Whole(IReadOnlyList<string> parts) => string.Join('\n', parts);

    private static string Section(string text, string heading)
    {
        var from = text.IndexOf($"## {heading}", StringComparison.Ordinal);
        Assert.True(from >= 0, $"No section {heading} in:\n{text}");
        var to = text.IndexOf("\n## ", from + 1, StringComparison.Ordinal);
        return to < 0 ? text[from..] : text[from..to];
    }
}
