---
task: 20261228-1058-light
address: SAL-TK-1074
workflow: light
stopped: gate
started: 2026-12-27T23:58:09Z
ended: 2026-12-28T00:27:59Z
branch: sal/tk-1074
base: 81b259adb38e1a221bb609f70149d90c37bd552b
tokens: 42855
by-model: claude-haiku-5-5=39724, claude-sonnet-5-6=40868
budget: 0
---

# Task 20261228-1058-light

## Task

> The page can show a report that says a `build` or `test` call passed when the call's exit code was not 0. The review of SAL-TK-1054 found this by reading, and it was read again on `main` at acb629c4. Nobody has seen it happen in a real run.
>
> `TaskView.CallReport` in `src/Salon.Core/TaskView.cs` (861) gives a completed call whatever report its reader makes and never looks at `ToolCallFinished.ExitCode`. SAL-TK-1054 mended the same fault for the text the agent gets, in `ReportOf` of `src/Salon.Engine/StepTools.cs` (1418): a completed call whose exit code is not 0 has no report where the report reads as passed (`ReportEnd.Passed`).
>
> Give `CallReport` the same rule, and bring its summary comment up to date. The page then has no report for such a call. A failed call whose report says it failed or was broken off keeps its report, and so does a call that passed. A call that timed out or was stopped is treated as it is now.
>
> Add tests to `tests/Salon.Core.Tests/TaskViewReportTests.cs`, copied from those there. They are to catch: a completed call with exit code 1 whose output reads as passed and still has a passed report; and a failed call that loses a report which says it failed.
>
> Do not change `StepTools.cs` or what a check step's own result shows. It is done when the tests pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-haiku-5-5 | passed: The page no longer gives a report to a completed build or test call whose exit code is not 0 when its output reads as passed. The tests in `TaskViewReportTests` pass (9 of 9 in the first tier). The full solution build was not run.  **What changed**  - `src/Salon.Core/TaskView.cs`, `CallReport`: a completed call with a non-zero exit code now gets no report where the reader says passed. This is the same rule `ReportOf` applies in `StepTools.cs`, which I did not change. A failed call whose report says failed keeps it, and a passed call keeps its report. A call that timed out, was stopped or failed to start keeps the rule it had: a report only where the reader says it was broken off. The summary comment is brought up to date to match. - `tests/Salon.Core.Tests/TaskViewReportTests.cs`:   - The `Call` helper takes an `exitCode` parameter, defaulting to 0. It used to hard-code 1, which would have stopped the existing passing-call test from passing once the rule changed.   - `A_completed_build_or_test_call_that_exits_non_zero_has_no_passed_report`: exit code 1 with passing output gives no report.   - `A_failed_call_keeps_the_report_that_says_it_failed`: exit code 1 with failing output keeps a `Failed` report from `dotnet-test`.  **Not verified**  - The `build` call queued behind the machine's memory and processors and did not start within this step. The test run compiled `Salon.Core` and `Salon.Core.Tests`, so the change compiles there with warnings as errors. The whole-solution build is left to the workflow's `build` check. | 1987 | d36c181d |
| check | 1 | driver | passed: checks passed | 0 |  |
| confirm | 1 | claude-sonnet-5-6 (high) | passed: pass | 40868 |  |

## Texts that judged

- confirm attempt 1: role `633ED7594A27B64A`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,351 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 2, `test` 1, `build` 2, 1 refused
- confirm attempt 1: `read_file` 7, `search_files` 4

## Friction

- refused: implement attempt 1: `describe_change` refused once: "The text is 109 words. Say it in at most 100."
- waited: 13 min in all to start or for the machine's resources

## Files reported changed

- `src/Salon.Core/TaskView.cs`
- `tests/Salon.Core.Tests/TaskViewReportTests.cs`
