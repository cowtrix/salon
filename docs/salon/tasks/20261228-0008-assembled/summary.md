---
task: 20261228-0008-assembled
address: SAL-TK-1054
workflow: assembled
stopped: gate
started: 2026-12-27T13:08:51Z
ended: 2026-12-27T13:39:45Z
branch: sal/tk-1054
base: 604679dc0ea4bcfe93f51a17c52bc59985da2f7c
tokens: 263647
by-model: claude-opus-5-6=74866, claude-sonnet-5-6=113915
budget: 0
---

# Task 20261228-0008-assembled

## Task

> ## What is wrong
>
> An agent that calls `build` or `test` is given the report salon reads from the output, in place of the output. `Describe` in `src/Salon.Engine/StepTools.cs` adds the end of the log only where the run was cut short or broke off for no reason given. So where the reader recognises none of the errors, the agent is told that the run failed and not why, unless it asks `report` for the log. The review of SAL-TK-1047 found this for a test run. Reading the code shows three cases; none was run:
>
> 1. **A test run where nothing ran.** The output has "Build FAILED" and an error that `DotnetBuildReader.IsBuildError` does not take, such as an error line with no project in brackets at its end. The report has the reason "the build failed, so no tests ran" and no errors.
> 2. **A build.** The output has "Build FAILED" and no line that the pattern `DiagnosticLine` in `src/Salon.Core/DotnetBuildReader.cs` takes as an error. The report says "The run failed (dotnet-build)." and has no errors, at most warnings.
> 3. **A test run where other projects ran and passed.** The output has "Build FAILED" and only errors that `IsBuildError` does not take. In `ReadText` of `src/Salon.Core/DotnetTestReader.cs`, `failed` is then false, so the agent reads "test exited with code 1" and then "The run passed (dotnet-test)." `NoTestsRan` is false here, so a rule that goes by `NoTestsRan` misses it.
>
> ## What is wanted
>
> An agent whose `build` or `test` call failed is always shown the cause, or the output where salon could not read the cause.
>
> - **The report says the run failed, and has no errors and no failed tests** (`End` is `Failed`, `Errors` and `FailedTests` are empty): the answer keeps the report and adds the end of the log, in the form `Describe` already uses ("The end of the log:", at most `PromptBuilder.CheckOutputLimit` characters). This covers cases 1 and 2, and a run that counts failed tests but names none.
> - **The call completed with an exit code other than 0, and the report says it passed:** the report says nothing true of the failure, so treat the call as one with no report. The agent then gets the output, bounded as it is today. `FailureReport.Of` in `src/Salon.Core/ReportText.cs` already drops such a report for the same reason. This covers case 3. `ReportOf` in `StepTools.cs` looks like the place, since the call kept for the `report` tool then has no report either. Correct its comment, which says that its rule is the same as the task's view, if that stops being true.
>
> Every other answer reads as it does now, to the letter: a run whose errors or failed tests are recognised gets no log, a run that passed gets no log, and a run that was stopped or broke off is as before.
>
> Change `StepTools.cs` and not the readers. What a reader says of the end of a run also decides whether a check is a fault, whether its tests are run again and whether its failures are the base's (`CheckFaults.cs`, `BaseFailures.cs`). None of that is to change here. Do not widen `IsBuildError` either: it is narrow so that an error which a test only quotes is not taken as real.
>
> ## An author who is sent back
>
> By reading, the gap does not hold there. `PromptBuilder.Failure` uses `FailedCheckText.OfStep` in `src/Salon.Core/FailedCheckText.cs`, which gives the report and always also the first 2,000 and the last 4,000 characters of what the check printed. It gives no report where the report reads as passed. A reviewer is told by the same method. `ForMend` and `ForOwner`, for a check that failed on a plan's branch, also give the start and the end of the output.
>
> Do not change these. Hold it with a test, so that a later change cannot take the output away where the report has no errors. If you find a path on which an author is told of a failed check without either its errors or its output, mend it and say so in your account.
>
> ## Tests
>
> In `tests/Salon.Engine.Tests/ReportToolTests.cs`, copy `A_test_call_with_a_failed_test_returns_the_report_and_not_the_log` with its helpers `Repo`, `Printing` and `Run`. The helpers set up only the `test` tool and exit code 0, so extend them for `build` and for another exit code.
>
> - Each of the three cases: the agent's answer has the text of the unrecognised error. Case 3 also does not say that the run passed. These must fail before the change.
> - A test run that could not be built and a build, each with an error that is recognised: the error is in the answer, and "The end of the log" is not. One of each is enough.
>
> In `tests/Salon.Core.Tests/PromptTests.cs`, by the tests that look for "What its output said" and "What it printed" (about lines 188 to 293): an author sent back by a failed check whose report has no errors is given the error's line from the output. This one passes before the change too; say so in your account.
>
> ## The manual
>
> In `docs/salon/manual/workflows.md`, "Check reports", say in a sentence or two what an agent's own call gives where the report shows no cause, and where the command failed though the report reads as passed. Keep to that section.
>
> ## Done when
>
> The tests above pass, and no answer changes for a run whose errors or failed tests are recognised. Say in your account whether you saw any of the three cases in real output or only in hand-written output. The end of the log is expected to hold the errors, since `dotnet build` prints them again after "Build FAILED"; if you see real output where it does not, say so.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A failed `build` or `test` call now shows the agent its cause, or the output where salon couldn't read the cause.  **What changed** - **No cause in the report:** where the report says the run failed but has no errors and no failed tests, the end of the log now follows it. This covers cases 1 and 2. - **Failed but reads as passed:** where the command exited with a code other than 0 and the report says it passed, the report is dropped and the agent gets the output. This covers case 3. I corrected the comment on `ReportOf` in `StepTools.cs`, since its rule is no longer the same as the task view's. - **Manual:** I added two sentences to "Check reports" in `docs/salon/manual/workflows.md`.  Every other answer is as before. No reader changed.  **Tests** - With my change temporarily taken out, the tests for all three cases failed. With it back, all 18 in `ReportToolTests` passed. - The prompt test for a sent-back author passes without the change too, as expected. - `PromptTests`, `StoppedCheckTests` and `TextRulesTests` also passed. I left the full suite and build to the `check` step.  **Sent-back authors:** from reading the code, I found no path where an author is told of a failed check without its errors or output, so I changed nothing there.  **Not verified:** I saw the three cases only in hand-written output. I also haven't seen real output showing that the end of the log holds the errors after "Build FAILED".  **Worth a follow-up** - **Task view:** `TaskView.CallReport` ignores the exit code, so by reading, the page can still show "The run passed" for a call that failed. - **A second, unread error:** if a run has a recognised error or failed test and also an error salon doesn't recognise, the agent gets no log, as the task asked. The second error only shows through `report` with `log`. | 113915 | 366c4a3d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The three cases were not seen in real output   The tests use hand-written output, and the author says so. Nobody has seen that the last 4,000 characters of a real failed run hold an error the reader does not take. My tools change no file, so I could not cause one. To see it: hold a built `App.dll` open in another program so that the compiler prints an error with no project in brackets, then have an agent call `build` and `test`. Expect the error's line in the answer, under "The end of the log:" where the report says the run failed, or in the output itself where the report would have read as passed. If many warnings are printed after "Build FAILED", check that they do not push the error out of the last 4,000 characters. - follow-up: The page can still say a failed call passed   `TaskView.CallReport` in `src/Salon.Core/TaskView.cs` (about line 861) does not look at the exit code. For case 3 the agent now gets the output and no report, but by reading, the page still derives a report that says the run passed for the same call. The rule of `StepTools.ReportOf` (no report where the exit code is not 0 and the report reads as passed) would fit there too. The task limited this change to `StepTools.cs`, so it is not a fault of it. | 149732 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,002 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 12, `test` 4, 1 refused
- review attempt 1: `read_file` 12, `search_files` 5, `test` 1

## Friction

- waited: 20 min in all to start or for the machine's resources
- refused: implement attempt 1: `name_task` refused once: "The name is 41 characters long, and the most is 40. Use a few plain words, not a sentence."
- review finding: review attempt 1: passed with findings: "- unverified: The three cases were not seen in real output   The tests use hand-written output, and the author says so. Nobody has seen that the last 4,000 characters of a real failed run hold an error the reader does not take. My tools change no file, so I could not cause one. To see it: hold a built `App.dll` open in another program so that the compiler prints an error with no project in brackets, then have an agent call `build` and `test`. Expect the error's line in the answer, under "The end of the log:" where the report says the run failed, or in the output itself where the report would have read as passed. If many warnings are printed after "Build FAILED", check that they do not push the error out of the last 4,000 characters. - follow-up: The page can still say a failed call passed   `TaskView.CallReport` in `src/Salon.Core/TaskView.cs` (about line 861) does not look at the exit code. For case 3 the agent now gets the output and no report, but by reading, the page still derives a report that says the run passed for the same call. The rule of `StepTools.ReportOf` (no report where the exit code is not 0 and the report reads as passed) would fit there too. The task limited this change to `StepTools.cs`, so it is not a fault of it."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Engine.Tests/ReportToolTests.cs`
