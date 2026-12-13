---
task: 20261213-1517-reviewed
address: SAL-TK-353
workflow: reviewed
steps: SAL-PL-29c
stopped: reviewed
started: 2026-12-13T04:17:20Z
ended: 2026-12-13T05:03:07Z
branch: sal/tk-353
base: fe9a01eb613d34dec2a2ffaec642f5f468effb7b
tokens: 441397
by-model: claude-opus-5-5=127482, claude-sonnet-5-5=186433
budget: 0
---

# Task 20261213-1517-reviewed

## Task

> A declined task's `summary.md` is to be committed in the main checkout.
>
> Today `Settle` in `src/Salon.Engine/Driver.cs` (about line 2820) only writes the file in the task folder for a declined task (`State.GivenUp`). Where the summary was already recorded it writes nothing: for a task declined at its final gate, the summary was committed on the task's branch, which is never merged.
>
> - When a task is declined, write `summary.md` in the main checkout and commit that one file there. This includes a task declined at its final gate, and consider one declined after it was approved and not merged.
> - Commit nothing where the main checkout is on a task's or a plan's branch, or in the middle of a merge or a like operation. Leave the file written. `Commit` and `IsOfAnAddress` in `src/Salon.Engine/Catalogue.cs` (about lines 113 and 145) already decide this and use `CommitMainFile`; share that rule where you can.
> - A rejected task is left as it is: a person commits its records (`docs/salon/design.md` section 8).
> - `Settle` runs again and again over the same task, so it must not commit twice or fail when there is nothing new. A commit that fails must not break the decline.
> - `docs/salon/design.md` section 8 and `docs/salon/concepts/SAL-CN-2-task.md` say all this. `SAL-CN-2-task.md` was changed by the step that records a dead driver, so keep what it says.
> - Tests run on the simulated repository (`Salon.SourceControl.Simulated`). They must catch a summary left uncommitted, and a commit made while a task's branch is checked out in the main checkout.
>
> Done when the build succeeds and the tests pass.
>
> The step's line, as the user approved it: **A declined task's summary is committed.** When a task is declined, `Driver.Settle` in `src/Salon.Engine/Driver.cs` writes `summary.md` in the main checkout and commits that one file there, including for a task declined at its final gate. Salon commits nothing where the main checkout is on a task's or a plan's branch or in the middle of a merge or a like operation, as `Catalogue` does, and leaves the file written. A rejected task is left as it is. `docs/salon/design.md` section 8 and `docs/salon/concepts/SAL-CN-2-task.md` say so. The tests run on the simulated repository and catch a summary left uncommitted and a commit made on a task's branch checked out in the main checkout.
>
> This is step SAL-PL-29c of the plan in docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A declined task's `summary.md` is now written in the main checkout and committed there, that one file only. This covers a task declined where it escalated or stopped for budget, at its final gate, or after approval but before merging. I ticked `SAL-PL-29c`.  **What changed** - **Commit rule:** `Catalogue.MayCommitIn` now holds the rule, and both the catalogue and the driver use it. Nothing is committed with no branch checked out, on a task's or plan's branch, or mid-merge. A failed commit leaves the file written and the decline stands. - **Approved, then declined:** the summary is now rewritten and includes who declined it. Before, it was only on the never-merged task branch. - **Page:** `SummaryRecorded` has a new `MainCommit` field, so the page shows the commit rather than "Not committed". The mock does the same kind of recording. - **Docs:** `design.md` and `SAL-CN-2-task.md` say the new behaviour, keeping the dead-driver text.  **One effect to know about:** the new commit moves the main branch, so each approved plan's branch takes it in and reruns its checks before starting its next step. In `PlanSchedulerTests.A_step_whose_task_was_declined_is_not_started_again` I detach HEAD before declining, so no commit is made and the test stays about not restarting the step.  **Not done** - A summary left uncommitted because of the branch state is not retried later; a person commits it. - A linked worktree used as salon's root is treated like the catalogue treats it: the file is written and not committed.  **Verification** - The build succeeded. - These test groups passed after my last code change to them: `DeclineAndTagTests`, `RecordsTests`, `InterveningTests`, `PlanSchedulerTests`, `EscalationTests`, `HumanMovesSummaryTests`, the plan decline, summary, gate and moves tests, `OwnerNewsTests`, `DeskRoomTests` and `MergeSafetyTests`. `DeclineAndTagTests`, `RecordsTests` and `InterveningTests` passed apart from the one scheduler test run with them, which I then fixed and reran. - **Not verified:** two wider test runs hit the 10-minute limit, probably because selecting by name also pulls in the slow process tests. So I have no result for `ReadingTests`, `QuestionAnswerTests`, `PlanBudgetTests`, the catalogue tests, most of the core and mock tests, and a few small groups. Salon's checks will cover those in the first tier. - I did not run it against real git or look at the page. | 149764 | ad677e6e |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.ReviewFixTests.Declining_a_held_merge_mo…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A declined task's `summary.md` is now written in the main checkout and committed there, that one file only. This covers a task declined where it escalated or stopped for budget, at its final gate, or after approval but before merging. `SAL-PL-29c` is ticked in the plan.  **This attempt:** the check failed on one old test in `ReviewFixTests`. It expected no summary when an approved task with a held merge was declined, which this task changes. I rewrote and renamed it: it now checks that the task's branch doesn't move and that the summary is committed in the main checkout. I changed no product code.  **What changed** - **Commit rule:** `Catalogue.MayCommitIn` now holds the rule, and both the catalogue and the driver use it. Nothing is committed with no branch checked out, on a task's or plan's branch, or mid-merge. A failed commit leaves the file written and the decline stands. - **Approved, then declined:** the summary is rewritten and says who declined it. Before, the only summary was on the never-merged task branch. - **Page:** `SummaryRecorded` has a new `MainCommit` field, so the page shows the commit rather than "Not committed". The mock records it the same way. - **Docs:** `design.md` and `SAL-CN-2-task.md` describe the new behaviour and keep the dead-driver text.  **One effect to know about:** the new commit moves the main branch, so each approved plan's branch takes it in and reruns its checks before starting its next step. In `PlanSchedulerTests.A_step_whose_task_was_declined_is_not_started_again` I detach HEAD before declining. No commit is made, so the test stays about not restarting the step.  **Not done** - A summary left uncommitted because of the branch state isn't retried later; a person commits it. - Where salon's root is a linked worktree, it follows the catalogue: the file is written and not committed.  **Verification** - `ReviewFixTests` and `DeclineAndTagTests` pass now (19 tests). - In the last `check` run, the rewritten test was the only failure in the first tier. - I didn't run this against real git or look at the page. | 36669 | ebc54d93 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking fault found. `Settle` in src/Salon.Engine/Driver.cs writes a declined task's summary.md in the main checkout and commits that one file. This covers a task declined where it escalated, at its final gate, or approved with its merge held. `Catalogue.MayCommitIn` is the one shared rule for when salon may commit. A failed commit is caught and the decline stands. The `SummaryRecorded` event stops a second commit. The path for a rejected task is unchanged. design.md section 8 and SAL-CN-2-task.md say all this, the dead-driver text is kept, and the tick of SAL-PL-29c is right. - The tests check what was asked. DeclineAndTagTests catches a summary left uncommitted, any other path in the commit, a second commit on resume, and a commit made on a task's branch, on a plan's branch or during a merge. I ran DeclineAndTagTests, ReviewFixTests, RecordsTests, PlanSchedulerTests and CatalogueSimulatedTests: 83 passed. - Not blocking, for the person to know: `BearingOnChecks` in src/Salon.Engine/PlanHolds.cs leaves out only the catalogue. Each declined summary committed on the branch a plan lands in therefore puts that plan's branch behind. The plan takes the commit in, and its checks may run again, before its next step starts. A landing already approved may have to be shown again. The author said the first part, and avoids it in `PlanSchedulerTests.A_step_whose_task_was_declined_is_not_started_again` by detaching HEAD. The step did not ask for this to change. A later step could treat a task's summary.md as the catalogue is treated. - Not blocking: if the driver is killed between the commit and its `SummaryRecorded` event, the next driver first appends `driverDied`. The summary's `ended` line then differs, so a second commit of summary.md is made. The window is small and only that file is affected. No test covers it. - Not verified: the commit against real git (I read `CommitMainFile` in GitSourceControl.cs but did not run the process tier), and how the page shows the commit (I took no picture). | 254964 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.ReviewFixTests.Declining_a_held_merge_mo…`. It was run twice: Salon.Engine.Tests.ReviewFixTests.Declining_a_held_merge_moves_nothing_and_writes_no_summary_commit alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,061 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 4, `plan_step` 1, 1 refused
- implement attempt 2: `test` 1
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 30 were given."
- broke off: implement attempt 1: `test` was stopped at a call's time
- broke off: implement attempt 1: `test` was stopped at a call's time
- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- No blocking fault found. `Settle` in src/Salon.Engine/Driver.cs writes a declined task's summary.md in the main checkout and commits that one file. This covers a task declined where it escalated, at its final gate, or approved with its merge held. `Catalogue.MayCommitIn` is the one shared rule for when salon may commit. A failed commit is caught and the decline stands. The `SummaryRecorded` event stops a second commit. The path for a rejected task is unchanged. design.md section 8 and SAL-CN-2-task.md say all this, the dead-driver text is kept, and the tick of SAL-PL-29c is right. - The tests check what was asked. DeclineAndTagTests catches a summary left uncommitted, any other path in the commit, a second commit on resume, and a commit made on a task's branch, on a plan's branch or during a merge. I ran DeclineAndTagTests, ReviewFixTests, RecordsTests, PlanSchedulerTests and CatalogueSimulatedTests: 83 passed. - Not blocking, for the person to know: `BearingOnChecks` in src/Salon.Engine/PlanHolds.cs leaves out only the catalogue. Each declined summary committed on the branch a plan lands in therefore puts that plan's branch behind. The plan takes the commit in, and its checks may run again, before its next step starts. A landing already approved may have to be shown again. The author said the first part, and avoids it in `PlanSchedulerTests.A_step_whose_task_was_declined_is_not_started_again` by detaching HEAD. The step did not ask for this to change. A later step could treat a task's summary.md as the catalogue is treated. - Not blocking: if the driver is killed between the commit and its `SummaryRecorded` event, the next driver first appends `driverDied`. The summary's `ended` line then differs, so a second commit of summary.md is made. The window is small and only that file is affected. No test covers it. - Not verified: the commit against real git (I read `CommitMainFile` in GitSourceControl.cs but did not run the process tier), and how the page shows the commit (I took no picture)."

## Files reported changed

- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/design.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Catalogue.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Mock/MockTask.cs`
- `tests/Salon.Engine.Tests/DeclineAndTagTests.cs`
- `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`
- `tests/Salon.Engine.Tests/RecordsTests.cs`
- `tests/Salon.Engine.Tests/ReviewFixTests.cs`
