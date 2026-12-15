---
task: 20261215-1018-reviewed
address: SAL-TK-405
workflow: reviewed
steps: SAL-PL-31b
stopped: reviewed
started: 2026-12-14T23:18:40Z
ended: 2026-12-14T23:37:43Z
branch: sal/tk-405
base: a6ff6ed008fce8599e45362eca7cd4d2709fc587
tokens: 635915
by-model: claude-opus-5-5=208579, claude-sonnet-5-5=218757
budget: 0
---

# Task 20261215-1018-reviewed

## Task

> **Why.** A `build` or `test` tool call that reaches its time limit can give the agent nothing it can use. `ToolProcess` keeps 20,000 characters and cuts the middle, and a tool call gets no footer saying what had finished. A check gets one, but the footer names only the projects that gave a result.
>
> **What to do.**
>
> 1. `src/Salon.Core/CheckOutput.cs`: the footer that `CheckOutput.Stopped` writes gains each finished test project's counts and each failed test's name, up to a bound, and says how many names were left out. `StoppedRun`, `CheckOutput.StopOf` and `src/Salon.Core/DotnetTestReader.cs` read the new lines into the report. A project or test that the report also reads from the remaining output is listed once.
> 2. `src/Salon.Engine/StepTools.cs` (`CallAsync`, `ReportOf`, `Describe`): a `build` or `test` call keeps the whole output, as a check does (see the check run in `PlanBranches.cs`, which passes `int.MaxValue` and then calls `Stopped`). Where the call was stopped at its time, salon reads what finished from the whole output, only then cuts the middle out with `CutText` of `ToolProcess.cs`, and appends the footer. A call that was not stopped at its time records and answers as today, with the output cut as today. A whole output must not end up in the event log. `look` is unchanged.
> 3. A failed test whose message was cut out is still listed by name. A project whose runner has no reader gets the start and end of the output, as today.
> 4. `docs/salon/manual/workflows.md`, section "Check reports" (including "Where there is no report"), says all this.
>
> **Watch for.**
>
> - The footer is shared with checks. A failed check's output is later cut by `CheckOutput.Kept`, which keeps only the last 8,000 characters as its tail. The bound has to keep the whole footer inside that, however long the test names are, or `StopOf` loses lines.
> - Test names can hold commas, brackets and quotes (theory arguments), so the footer's format has to survive them.
> - `StopOf` trusts salon's lines only at the end of the output. The same words printed by a test elsewhere must not be read as salon's. `CheckFaults.cs` also uses `StopOf`.
> - The footer's wording says "The check was stopped"; check that what a `test` call shows reads correctly.
> - SAL-PL-31a has just changed `StepTools.cs` (`everyTier` and the filtered-selection line in `Describe`). Keep that.
> - The plan was written before SAL-PL-30 landed, so read the code as it is now.
>
> **Done when** tests show that a finished project and a failed test are not lost when a lot of output follows their lines, both for a tool call and for a check; that the count of names left out is right; and that a call which finished in time behaves as before. Change nothing outside `src/**`, `tests/**`, `docs/salon/design.md`, `docs/salon/concepts/**` and `docs/salon/manual/**`.
>
> The step's line, as the user approved it: **Stopped test calls say what finished.** A `build` or `test` call stopped at its time ends with a footer that says what had finished. `CheckOutput.Stopped` in `src/Salon.Core/CheckOutput.cs` writes such a footer for a check today, but the footer names only the projects that gave a result: the footer has no failed tests and no counts. The step adds to the footer each finished project's counts and each failed test's name, up to a bound that says how many names were left out. `StoppedRun`, `CheckOutput.StopOf` and `DotnetTestReader.cs` read the new lines into the report. In `StepTools.cs`, a `build` or `test` call keeps the whole output, as a check does, reads what finished from the whole output, and only then cuts the middle out with `CutText` of `ToolProcess.cs` and appends the footer. A failed test whose message was cut out is still listed by name. A project whose runner has no reader gets the start and end of the output, as today. `docs/salon/manual/workflows.md`, section "Check reports", says this. A test catches a finished project or a failed test that is lost because a lot of output followed its lines.
>
> This is step SAL-PL-31b of the plan in docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A `build` or `test` call stopped at its time now ends with what had finished, and I've ticked `SAL-PL-31b`. The build passes, and the test classes I ran by name pass. I did not run the whole first tier or the process tier.  **What changed** - **Footer:** `CheckOutput` now writes each finished test project's counts and each failed test's name. It stays under 4,000 characters, so it survives both the 8,000-character tail of a failed check and the 4,000-character log end an agent is shown. A line says how many projects or names were left out. - **Report:** projects and failed tests from the footer and the remaining output are listed once. A failure whose message was cut out appears by name. The report now counts failures it couldn't name (`CommandReport.UnnamedFailures`). - **Tool calls:** salon keeps the whole output, reads what finished, then cuts the middle before anything is logged. Calls that finish in time, and `look`, behave as before. - **Wording:** a tool call's last line says "The call was stopped after N minutes", not "The check". - **Manual:** the "Check reports" section of `workflows.md` describes all this.  **Choices to check** - A tool call's footer does not give recent run times. The task asked only for what had finished. - The footer replaces the old "Test projects that gave a result" line, and the new code doesn't read that line. A check stopped before this change, whose summaries were also cut out, would no longer name its projects. - `report` still can't give the message or trace of a failure that was cut out, only its name in the report. | 143507 | 90c94101 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - The tool-call test does not catch the fault this step mends. `A_stopped_call_names_what_had_finished_though_much_output_followed_it` (tests/Salon.Engine.Tests/ReportToolTests.cs:132) runs over `TableCommandRunner`, which ignores `CommandRequest.OutputLimit` and always returns its whole output (TableCommandRunner.cs:130-163). If `int.MaxValue` at src/Salon.Engine/StepTools.cs:338 went back to `null`, the real runner would cut the middle before `Bounded` reads it, and the finished project and failed tests would be lost again, yet this test would still pass. The only assertion on the limit, CommandRunnerSeamTests.cs:108, covers checks and makes no tool call. Assert that the call's request has `OutputLimit` of `int.MaxValue` (from the first tier, as line 108 does), or have the table cut as the real runner does. - The page gives a false count of failed tests. `CommandReport.UnnamedFailures` is new, and `ReportText.Rendered` uses it, but src/Salon.UI/Components/ReportView.razor:9-28 does not. That view shows the reports of both checks and tool calls (StepDetail.razor:162 and 235). With 200 failures of which 40 are named, the page says "and 28 more" where 188 more failed. Where every name is too long for the footer and its block was cut out, the page lists no failed test and does not say that any failed. Count the unnamed failures there, and show the section when there are only unnamed ones. - The count of projects left out does not reach the report's project list. `DotnetTestReader.Finished` returns `projectsBeyond`, but it goes only into the text of `Reason` (DotnetTestReader.cs:227-238), and `CommandReport` has no field for it as it has for failures. `ReportText.Rendered` (ReportText.cs:155) then says "and N more projects" from the listed projects alone: with 40 finished and 22 listed it says 7 more, not 25. The "and N more" in the reason stands last, after every listed name, so the 600-character clip of the reason can remove it where names are long. docs/salon/manual/workflows.md says that the text says how many more projects there are, which is then untrue. Carry the number in the report as `UnnamedFailures` does. - No test covers projects beyond the bound. `Failed_tests_beyond_the_bound_are_counted_and_what_salon_adds_survives_the_cut` (tests/Salon.Core.Tests/CheckOutputTests.cs) has a single project, so `[Test projects not listed here: N.]`, its reading in `StopOf` and the `Beyond` arithmetic in `DotnetTestReader.Finished` are never exercised. The previous finding went unseen for that reason. Add a case with more finished projects than fit, and check the number the report gives. - Not blocking: what I checked and found right. The footer stays under 4,000 characters, so it survives `CheckOutput.Kept` and the 4,000-character log tail. Names with commas, brackets and quotes survive. The recorded output is cut before it is logged. `look` and SAL-PL-31a's filtered-selection line are kept. I ran CheckOutputTests, ReportToolTests, StoppedCheckTests, HungRunTests, CheckFaultsTests and TextRulesTests, and they pass. I did not run the process tier or look at the page in a browser; the findings on the page and on the test come from reading the code. | 254356 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A `build` or `test` call stopped at its time now ends with a footer saying what had finished, and the three faults from the last review are fixed. `SAL-PL-31b` is ticked in the plan.  **What the work does** - **Footer:** `CheckOutput` writes each finished test project's counts and each failed test's name, for checks and tool calls. It stays under 4,000 characters, so it survives both the tail kept of a failed check and the log end an agent is shown. A line says how many projects or names were left out. - **Report:** projects and failed tests from the footer and the remaining output are listed once. A failed test whose message was cut out appears by name. - **Tool calls:** salon keeps the whole output, reads what finished, then cuts the middle before anything is logged. Calls that finish in time, and `look`, behave as before. - **Wording:** a tool call's last line says "The call was stopped after N minutes", not "The check". - **Manual:** the "Check reports" section of `docs/salon/manual/workflows.md` describes this.  **Fixed since the review** - **Tool-call test:** it now asserts that the call asks for the whole output (`OutputLimit` of `int.MaxValue`). - **Failed tests on the page:** the page counts the failed tests it can't name, shows "N failed tests not named", and includes them in "and N more". - **Projects left out:** the report now carries the number (`CommandReport.UnlistedProjects`), so the text's "and N more projects" is right. - **Tests:** I added one for more finished projects than fit, and one for unnamed failures on the page.  **Choices to check** - A tool call's footer gives no recent run times, since the task asked only for what had finished. - The footer replaces the old "Test projects that gave a result" line, which is no longer read. A check stopped before this change, with its summaries also cut out, would no longer name its projects. - `report` still can't give the message or trace of a failure that was cut out; the report lists only its name.  **What was checked** - The build passes. - I ran the affected test classes by name. One failed because my new assertion also matched the workflow's check command. I fixed it, and `ReportToolTests` then passed. - I did not run the whole first tier or the process tier, or look at the page in a browser. The page change is covered only by the component test. | 75250 | 310375cc |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - All four findings of the last review are mended. (1) The tool-call test now asserts that the request's `OutputLimit` is `int.MaxValue` (tests/Salon.Engine.Tests/ReportToolTests.cs). (2) `ReportView.razor` counts `UnnamedFailures`, and shows them when no failed test is named; a UI test covers both cases. (3) `CommandReport.UnlistedProjects` carries the number of projects left out into the agent's text. (4) `Finished_projects_beyond_the_bound_are_counted_in_the_report` covers more finished projects than fit. - I read the whole change and found it correct and complete for SAL-PL-31b, so the tick in the plan is right. Salon's added lines stay under 4,000 characters, inside both the tail `CheckOutput.Kept` keeps and the log end an agent is shown. `StopOf` reads them only at the end of the output and only beneath their opening line. A tool call's output is cut before it is logged. `look` and SAL-PL-31a's filtered-selection line are kept. - Minor, not blocking: a check stopped before this change has the old line `[Test projects that gave a result: …]`, which `StopOf` (src/Salon.Core/CheckOutput.cs) no longer reads. That line stands between the recent run times and the stop line. A report read again from such an old log therefore loses the recent run times from its reason, and also loses any project whose summary was cut out. The author named only the lost projects. Only the display of past runs is affected. - Minor, not blocking: in docs/salon/manual/workflows.md, section "A run stopped at its time", the line starting "were than it lists" was not wrapped again and is much longer than its neighbours. - What I checked: I ran CheckOutputTests, ReportToolTests, StoppedCheckTests, HungRunTests, CheckFaultsTests and CommandReportUiTests, and all 72 tests passed. Salon's `build` and `test` checks also passed. I did not run the process tier, see a real `dotnet test` call reach its time limit, or look at the page in a browser. My judgement of the page rests on the component test and on reading the code. | 162802 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,431 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,434 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 2: `build` 1, `test` 2
- review attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- All four findings of the last review are mended. (1) The tool-call test now asserts that the request's `OutputLimit` is `int.MaxValue` (tests/Salon.Engine.Tests/ReportToolTests.cs). (2) `ReportView.razor` counts `UnnamedFailures`, and shows them when no failed test is named; a UI test covers both cases. (3) `CommandReport.UnlistedProjects` carries the number of projects left out into the agent's text. (4) `Finished_projects_beyond_the_bound_are_counted_in_the_report` covers more finished projects than fit. - I read the whole change and found it correct and complete for SAL-PL-31b, so the tick in the plan is right. Salon's added lines stay under 4,000 characters, inside both the tail `CheckOutput.Kept` keeps and the log end an agent is shown. `StopOf` reads them only at the end of the output and only beneath their opening line. A tool call's output is cut before it is logged. `look` and SAL-PL-31a's filtered-selection line are kept. - Minor, not blocking: a check stopped before this change has the old line `[Test projects that gave a result: …]`, which `StopOf` (src/Salon.Core/CheckOutput.cs) no longer reads. That line stands between the recent run times and the stop line. A report read again from such an old log therefore loses the recent run times from its reason, and also loses any project whose summary was cut out. The author named only the lost projects. Only the display of past runs is affected. - Minor, not blocking: in docs/salon/manual/workflows.md, section "A run stopped at its time", the line starting "were than it lists" was not wrapped again and is much longer than its neighbours. - What I checked: I ran CheckOutputTests, ReportToolTests, StoppedCheckTests, HungRunTests, CheckFaultsTests and CommandReportUiTests, and all 72 tests passed. Salon's `build` and `test` checks also passed. I did not run the process tier, see a real `dotnet test` call reach its time limit, or look at the page in a browser. My judgement of the page rests on the component test and on reading the code."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/CheckOutput.cs`
- `src/Salon.Core/CommandReport.cs`
- `src/Salon.Core/DotnetTestReader.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/ReportText.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.UI/Components/ReportView.razor`
- `tests/Salon.Core.Tests/CheckFaultsTests.cs`
- `tests/Salon.Core.Tests/CheckOutputTests.cs`
- `tests/Salon.Core.Tests/HungRunTests.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Engine.Tests/ReportToolTests.cs`
- `tests/Salon.Engine.Tests/StoppedCheckTests.cs`
- `tests/Salon.UI.Tests/CommandReportUiTests.cs`
