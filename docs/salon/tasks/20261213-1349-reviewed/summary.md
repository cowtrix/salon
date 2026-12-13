---
task: 20261213-1349-reviewed
address: SAL-TK-348
workflow: reviewed
steps: SAL-PL-29a
stopped: reviewed
started: 2026-12-13T02:49:15Z
ended: 2026-12-13T03:16:37Z
branch: sal/tk-348
base: 95a5e5338dfad3f9846bce239eed3fa57ad9d5df
tokens: 161560
by-model: claude-opus-5-5=49086, claude-sonnet-5-5=63388
budget: 0
---

# Task 20261213-1349-reviewed

## Task

> Three small mends and one test.
>
> 1. `plan_note` (`PlanNote` in `src/Salon.Engine/StepTools.cs`, about line 888) refuses an approved plan but not a finished one. Make it also refuse a plan whose document is in `plans/done/` (`PlanFiles.IsFinished` in `PlanFiles.cs`), as `PlanTasks.Committed` does (`PlanTasks.cs`, about line 235). The refusal says that the plan is finished. A test in `PlanNoteTests` catches a note written for a finished plan.
> 2. In `docs/salon/concepts/SAL-CN-12-plan-owner.md`, under "Its note", add that a finished plan's note is refused.
> 3. In `src/Salon.Host/FolderTaskFeed.cs`, correct the summary comment on `RefreshUnapproved` (about line 659) to say that finished plans are left out, as the code already does. Change no code there.
> 4. `report` given a test's name already takes the latest call that has a report (`StepTools.cs`). No test covers a later call without one. Add a test in `ReportToolTests`: a call with a report followed by a call without one, then `report` with the test's name. It must fail if `report` answers from the last call. Do not change `report`'s behaviour unless the test shows it is wrong.
>
> Done when the build succeeds and these tests pass.
>
> The step's line, as the user approved it: **Finished plans take no note.** `plan_note` in `src/Salon.Engine/StepTools.cs` refuses a plan in `plans/done/` (`PlanFiles.IsFinished`), as `PlanTasks.Committed` does, and says that the plan is finished. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, under "Its note", adds that a finished plan's note is refused. A test in `PlanNoteTests` catches a note written for a finished plan. The summary comment on `RefreshUnapproved` in `src/Salon.Host/FolderTaskFeed.cs` is corrected to say that finished plans are left out. A test in `ReportToolTests` has a call with a report followed by a call without one, and catches `report` answering from the last call when it is given a test's name.
>
> This is step SAL-PL-29a of the plan in docs/salon/plans/SAL-PL-29-small-mends-and-source-control-seam.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made the three mends and added the tests. The build passes, and `PlanNoteTests` and `ReportToolTests` pass (21 of 21).  - **Finished plans take no note:** `plan_note` in `src/Salon.Engine/StepTools.cs` now refuses a plan whose document is in `plans/done/`. It says: "Plan … is finished, and a finished plan takes no note." `The_note_of_a_finished_plan_is_refused` covers this. - **Concept:** `SAL-CN-12-plan-owner.md`, under "Its note", now says a finished plan's note is refused. - **Comment:** the `RefreshUnapproved` summary in `src/Salon.Host/FolderTaskFeed.cs` now says finished plans are left out. No code changed there. - **`report` test:** `Report_with_a_name_answers_from_the_latest_call_that_has_a_report` passes with the current code, so I didn't change `report`. - **Plan:** I ticked SAL-PL-29a.  I did not run either new test against broken code. That each would catch the fault comes from reading the code. Without the new check, the unapproved finished plan's note would be written. If `report` answered from the last call, which has no report, it would refuse. | 63388 | 5bbdddf5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No fault found. `PlanNote` (src/Salon.Engine/StepTools.cs:911) refuses a plan with a document in `plans/done/`, and the refusal says the plan is finished. The check comes before the approval check, so an approved and finished plan is also told that it is finished. - `The_note_of_a_finished_plan_is_refused` (PlanNoteTests.cs) uses a finished plan with no approval log, so the approval check cannot refuse it first. From reading the code, without the new check the note would be written and both assertions would fail. - `Report_with_a_name_answers_from_the_latest_call_that_has_a_report` (ReportToolTests.cs) makes a second call whose output gives no report. From reading the code, if `report` took the last call it would refuse with "has no report", and the test would fail. The existing code at StepTools.cs:582 is right, and it was left unchanged. - The text under "Its note" in SAL-CN-12 and the summary comment on `RefreshUnapproved` both match the code (the `!r.Document.Finished` filter at FolderTaskFeed.cs:691). Only the comment changed in that file. SAL-PL-29a is ticked, and all of it is built. - Not verified: I ran no tests myself. Two calls to `test` for these two classes waited 10 minutes in the machine's line and never started. I rely on salon's `check` step, which passed the build and 7,047 tests. I did not run either new test against broken code, and neither did the author. | 98172 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,047 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 2

## Friction

- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- No fault found. `PlanNote` (src/Salon.Engine/StepTools.cs:911) refuses a plan with a document in `plans/done/`, and the refusal says the plan is finished. The check comes before the approval check, so an approved and finished plan is also told that it is finished. - `The_note_of_a_finished_plan_is_refused` (PlanNoteTests.cs) uses a finished plan with no approval log, so the approval check cannot refuse it first. From reading the code, without the new check the note would be written and both assertions would fail. - `Report_with_a_name_answers_from_the_latest_call_that_has_a_report` (ReportToolTests.cs) makes a second call whose output gives no report. From reading the code, if `report` took the last call it would refuse with "has no report", and the test would fail. The existing code at StepTools.cs:582 is right, and it was left unchanged. - The text under "Its note" in SAL-CN-12 and the summary comment on `RefreshUnapproved` both match the code (the `!r.Document.Finished` filter at FolderTaskFeed.cs:691). Only the comment changed in that file. SAL-PL-29a is ticked, and all of it is built. - Not verified: I ran no tests myself. Two calls to `test` for these two classes waited 10 minutes in the machine's line and never started. I rely on salon's `check` step, which passed the build and 7,047 tests. I did not run either new test against broken code, and neither did the author."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Engine.Tests/PlanNoteTests.cs`
- `tests/Salon.Engine.Tests/ReportToolTests.cs`
