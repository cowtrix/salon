---
task: 20261215-1129-reviewed
address: SAL-TK-410
workflow: reviewed
steps: SAL-PL-31g
stopped: reviewed
started: 2026-12-15T00:29:34Z
ended: 2026-12-15T00:40:34Z
branch: sal/tk-410
base: 52de1d004ef00cc335b2928895e7c69e3e475951
tokens: 324332
by-model: claude-opus-5-5=69072, claude-sonnet-5-5=186188
budget: 0
---

# Task 20261215-1129-reviewed

## Task

> Plan SAL-PL-31, step SAL-PL-31g: name the base's failures as the base's, so a task is not charged for failures its base branch already has.
>
> THE STEP'S LINE (do all of it, nothing more):
> "When a task's check has failed, salon runs the same check in a temporary worktree at the commit of the base branch that the task's branch last took in. The base's run waits in the machine's queue like any check, and its failures are kept for that commit for one hour, for other tasks to use. A base result older than one hour is run again, because an outside advisory can appear on an unchanged commit. Failures are matched by the failed test's name, or by the build error's code, file and message without the line number. Where every failure of the task is also the base's, `Planner` escalates at once without a turn of a loop, the reason names the base commit, and a retry runs the check again. Where only some are the base's, the task goes back as today and the base's failures are named as such. A check with no named failures, or whose base run faults or cannot start, is handled as today. The step changes `src/Salon.Core`, `src/Salon.Engine` and, where a worktree at the base commit needs it, `src/Salon.SourceControl.*`. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say this. Tests on the simulated repository catch a task charged for the base's failure, and a task's own failure excused as the base's."
>
> Already decided: when all failures are the base's, the task stops at once and waits, with no further attempt and no loop turn used. The base is checked only after a failure, so a passing task pays nothing. Only checks whose reader names failures are compared. Checks of a plan's branch and at landing are NOT compared with a base.
>
> WHERE TO LOOK (the plan was written before SAL-PL-30 landed, so read the code, PromptBuilder.cs, McpToolServer.cs, src/Salon.Core/Texts, the page and design.md as they are now):
> - src/Salon.Engine/Driver.cs: RunChecks (~line 2499) runs step.Checks through CheckReruns.RunAsync, appends CheckResult, and on failure StepFinished with Faulted and a result text. RunCheckAsync (~2459) calls CheckRuns.RunAsync (in PlanBranches.cs), which does the queue events. CheckPlanBranchAsync (~2119) shows a temporary worktree: Repo.AddWorkingCopy / RemoveWorkingCopy.
> - The base commit last taken in: the latest BroughtUpToDate.Base, else TaskStarted.BaseCommit (src/Salon.Core/Events.cs). For a plan's task the base is the plan's branch.
> - src/Salon.Core/Planner.cs ~line 79 already escalates a Faulted step without a loop turn; Driver.cs also reads Faulted to choose where a retry goes (~1867) and what the escalation is (~1581). See TaskState.cs for Faulted. Check every reader of Faulted before reusing it, since its wording elsewhere is about machine faults.
> - src/Salon.Core/CheckFaults.cs: NamedFailures gives failed TEST names (theory arguments stripped) only; build errors are in CommandReport.Errors (BuildDiagnostic: File, Line, Code, Message). Also see CheckReruns.cs, src/Salon.Core ReportText (FailureReport, what the author sent back is given) and Desk.cs (failed checks and escalation reason, which is clipped).
> - Test builds run in the task's and the base's worktrees at different folders: matching must not depend on the worktree's path.
>
> WATCH FOR (the largest risk of this step is excusing a task's own failure):
> - "Every failure is the base's" must be shown, not assumed. A failure that is counted but not named, a report that lists only some names, a broken-off or stopped run, or a mix of build errors and test failures with any one unmatched, must not count as all matched.
> - A base run that passes, faults, is stopped or cannot start leaves the task handled as today. The temporary worktree is removed in every case.
> - The one-hour keep is per repository, check and base commit, and is shared by other tasks, including ones run by other processes.
> - The base run is not the task's own check result. Do not let it stand as one, or distort the recorded check times (SAL-PL-31e) or the unchanged-pass store.
> - With several checks in a step, compare the one that failed. Old event logs must still read.
> - Read what a retry does today: a retry must run the check again, and the reason must not promise more than that.
>
> TESTS: on the simulated repository (SimulatedTestRepo in tests/Salon.Engine.Tests; see CheckRerunTests.cs, CheckStepRerunTests.cs). At least: all failures the base's (escalates, no loop turn, reason names the base commit, retry runs the check again); some the base's (goes back, base's named as such); a task's own failure not excused; a base run that faults or a check with no named failures (as today); reuse within the hour and rerun after it.
>
> Change only within src/**, tests/**, docs/salon/design.md, docs/salon/concepts/** and docs/salon/manual/**.
>
> The step's line, as the user approved it: **Name the base's failures as the base's.** When a task's check has failed, salon runs the same check in a temporary worktree at the commit of the base branch that the task's branch last took in. The base's run waits in the machine's queue like any check, and its failures are kept for that commit for one hour, for other tasks to use. A base result older than one hour is run again, because an outside advisory can appear on an unchanged commit. Failures are matched by the failed test's name, or by the build error's code, file and message without the line number. Where every failure of the task is also the base's, `Planner` escalates at once without a turn of a loop, the reason names the base commit, and a retry runs the check again. Where only some are the base's, the task goes back as today and the base's failures are named as such. A check with no named failures, or whose base run faults or cannot start, is handled as today. The step changes `src/Salon.Core`, `src/Salon.Engine` and, where a worktree at the base commit needs it, `src/Salon.SourceControl.*`. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say this. Tests on the simulated repository catch a task charged for the base's failure, and a task's own failure excused as the base's.
>
> This is step SAL-PL-31g of the plan in docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-31g: a task is no longer charged for failures its base already has. The build passes, and the tests I ran by name passed, including the new ones and the neighbouring check, planner, desk and text-rule tests. I ticked the step in the plan.  **What it does** - When a task's check fails and names its failures, salon runs the same check in a temporary worktree at the base commit the task last took in. The result is kept for one hour in `base-results.json` in salon's data folder. - If every failure is also the base's, the task escalates without using a loop turn. The reason names the base commit, and a retry runs the check again. - If only some are, the task goes back as before, and the result lists which ones are the base's.  **Choices made to avoid excusing a task's own failure** - A theory test is matched with its arguments, so a different failing row counts as the task's own. - If the task has the same build error more times than the base, the extra one is the task's own. - A test run that counts more failures than it names is never treated as all the base's. - Build errors in a test run's output must match the base's too.  **Behaviour to know about** - **Sharing between tasks may be rarer than the plan expects.** In my test, a second task started on `main` got a different base commit from the first, probably because starting a task commits to `main`. The kept result was therefore not reused. Tasks of one plan that are on the same plan-branch commit would share it. - **Simultaneous failures:** two tasks that fail at the same moment each run the base once. - **Retry with a note:** it goes to the check step, as it does after a fault, so no author runs for the note. - **Updating the task:** a mended base only reaches the task after `salon update`. The manual says so; the escalation reason only says that a retry runs the check again. - **Changed test expectation:** `Named_tests_of_a_check_step_that_fail_again_send_the_work_back` now expects four runs instead of three, because of the extra base run.  **Not verified** - I ran neither the whole suite nor the process tier. - Path-independent matching is tested on made-up output, not on a real `dotnet` run in two worktrees. | 186188 | 42583dfe |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does SAL-PL-31g as its line asks. After a task's check fails and names its failures, `RunChecks` in `src/Salon.Engine/Driver.cs` calls `SharedWithBaseAsync`. That runs the same check through `RunCheckAsync`, so the run waits in the queue, in a temporary worktree at `State.BaseCommit`. That is the latest `BroughtUpToDate.Base`, or else `TaskStarted.BaseCommit`. The worktree is removed in a `finally`. The base run appends no `CheckResult`, passes no `CheckTiming`, and does not touch the unchanged-pass store. Only `RunChecks` uses it, so checks of a plan's branch and at landing are not compared. - Every failure has to be shown to be the base's. `BaseFailures.Of` returns null for a fault (a stop, a break-off or a crash) and for a run that names nothing. A test run is all-named only where the failures counted in the projects equal the tests named, and nothing is unnamed or unlisted. Build errors in a test run's output must match as well. A failure the task has more often than the base is the task's own. A theory test keeps its arguments, which is stricter than the plan's line, and the manual says so. Both the folder (test names, files and messages) and the line number are left out of the match. - `Planner` escalates on `BaseFailed` without a loop turn, as it does for `Faulted`. `SentBackTo` sends a retry to the check step, so a retry runs the check again. The reason starts with the check and the short base commit. `Driver.cs:1581` still sets `TaskResult.Fault` only for a real fault. The new `StepFinished.BaseFailed` is not written when false, so old logs still read. - `BaseResultStore` keeps results per repository, check, command and base commit for one hour. It lives in the shared data folder and is changed under `QueueFiles.Hold`, so other processes share it. A fault, or a run that could not be made, is not kept. A file that cannot be read means the base is run again. - The tests run on the simulated repository and cover what the brief asks for. Some cover the work being charged for the base's failure (all-base escalates, with a retry). Others cover a task's own failure being excused (some-base goes back named; the base passes, fails another test or another theory row, or times out). They also cover a check with no named failure, and reuse within the hour with a rerun after it. The Core tests cover a failure that is counted but not named, and a build error beside a base-shared test. I ran CheckBaseFailureTests, BaseFailuresTests and CheckStepRerunTests: 18 passed. The changed count in `Named_tests_of_a_check_step_that_fail_again_send_the_work_back` (3 → 4) follows from the extra base run. - Small style point, not blocking: `Driver.cs:1867` has `? failed :workflow`, with no space after the colon. - Not verified: whether real `dotnet test` output gives keys that match across two worktrees. Any `error` line a failed test run prints, such as a TestPlatform targets error, becomes a named failure. If its message holds something that changes from run to run, all-base would never happen in practice. That would miss the feature's benefit but never excuse a task's own failure. The author said the same and tested only on made-up output. I did not run the process tier or the whole suite; salon's checks passed (7,480 tests). - Left to the person: a retry with a note goes back to the check step, as a retry after a fault already does, so no author sees the note. A mended base reaches the task only after `salon update`. The manual says this, and the reason promises only that the check runs again. | 138144 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,480 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- The change does SAL-PL-31g as its line asks. After a task's check fails and names its failures, `RunChecks` in `src/Salon.Engine/Driver.cs` calls `SharedWithBaseAsync`. That runs the same check through `RunCheckAsync`, so the run waits in the queue, in a temporary worktree at `State.BaseCommit`. That is the latest `BroughtUpToDate.Base`, or else `TaskStarted.BaseCommit`. The worktree is removed in a `finally`. The base run appends no `CheckResult`, passes no `CheckTiming`, and does not touch the unchanged-pass store. Only `RunChecks` uses it, so checks of a plan's branch and at landing are not compared. - Every failure has to be shown to be the base's. `BaseFailures.Of` returns null for a fault (a stop, a break-off or a crash) and for a run that names nothing. A test run is all-named only where the failures counted in the projects equal the tests named, and nothing is unnamed or unlisted. Build errors in a test run's output must match as well. A failure the task has more often than the base is the task's own. A theory test keeps its arguments, which is stricter than the plan's line, and the manual says so. Both the folder (test names, files and messages) and the line number are left out of the match. - `Planner` escalates on `BaseFailed` without a loop turn, as it does for `Faulted`. `SentBackTo` sends a retry to the check step, so a retry runs the check again. The reason starts with the check and the short base commit. `Driver.cs:1581` still sets `TaskResult.Fault` only for a real fault. The new `StepFinished.BaseFailed` is not written when false, so old logs still read. - `BaseResultStore` keeps results per repository, check, command and base commit for one hour. It lives in the shared data folder and is changed under `QueueFiles.Hold`, so other processes share it. A fault, or a run that could not be made, is not kept. A file that cannot be read means the base is run again. - The tests run on the simulated repository and cover what the brief asks for. Some cover the work being charged for the base's failure (all-base escalates, with a retry). Others cover a task's own failure being excused (some-base goes back named; the base passes, fails another test or another theory row, or times out). They also cover a check with no named failure, and reuse within the hour with a rerun after it. The Core tests cover a failure that is counted but not named, and a build error beside a base-shared test. I ran CheckBaseFailureTests, BaseFailuresTests and CheckStepRerunTests: 18 passed. The changed count in `Named_tests_of_a_check_step_that_fail_again_send_the_work_back` (3 → 4) follows from the extra base run. - Small style point, not blocking: `Driver.cs:1867` has `? failed :workflow`, with no space after the colon. - Not verified: whether real `dotnet test` output gives keys that match across two worktrees. Any `error` line a failed test run prints, such as a TestPlatform targets error, becomes a named failure. If its message holds something that changes from run to run, all-base would never happen in practice. That would miss the feature's benefit but never excuse a task's own failure. The author said the same and tested only on made-up output. I did not run the process tier or the whole suite; salon's checks passed (7,480 tests). - Left to the person: a retry with a note goes back to the check step, as a retry after a fault already does, so no author sees the note. A mended base reaches the task only after `salon update`. The manual says this, and the reason promises only that the check runs again."

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/BaseFailures.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/FailedCheckText.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/BaseResultStore.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/BaseFailuresTests.cs`
- `tests/Salon.Engine.Tests/CheckBaseFailureTests.cs`
- `tests/Salon.Engine.Tests/CheckStepRerunTests.cs`
