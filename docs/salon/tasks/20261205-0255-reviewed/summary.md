---
task: 20261205-0255-reviewed
address: SAL-TK-208
workflow: reviewed
steps: SAL-PL-18e
stopped: reviewed
started: 2026-12-04T15:55:14Z
ended: 2026-12-04T16:09:23Z
branch: sal/tk-208
base: 5e5e533bd7c145a44b5ab7d16f0a3257b62a7808
tokens: 348881
by-model: claude-opus-5-5=51065, claude-sonnet-5-5=246751
budget: 0
---

# Task 20261205-0255-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> THE FAULT. `Driver.TakeInConflict` (`src/Salon.Engine/Driver.cs` ~1310-1418) escalates with a plain `Escalated` (`src/Salon.Core/Events.cs` ~460) on the workflow's last step, whether git could not answer or the conflict is unresolved (`Escalates`, `Unresolved`). `RetryAsync` and `Retry` (~531-548) then send the task back to the author the failed step's loop goes to, although nothing was wrong with the work.
>
> WHERE TO LOOK.
> - The loop (~966-1015): `Finish { Approved }` goes through `MarksLeft()` (~1001, ~1472), then `TakeInConflict()`, then `TaskFinished`. The marks escalation is not one of the finish for this step: it goes back to the author as now.
> - `TaskState.cs`: `Escalated` ~294, `Retried` ~317-331 (sets `Phase = Ready`), `BroughtUpToDate` ~334, `ConflictBegun` ~336. `Planner.Next` (`Salon.Core/Planner.cs` ~32-70) yields `Finish(Approved)` from the last step `Succeeded`, so a retry of the finish alone needs the fold to leave the task there. Logs already written must still read as they did.
> - `BringUpToDate` and `RecordMerge` (~1737-1837) record `BroughtUpToDate`, for a merge by salon and for one made by hand and recorded with `salon update`. A task brought up to date after such an escalation retries from the checks: the check steps and those after them run, and no author. A check or review that then fails loops as the workflow says. See what a workflow with no check step before its later steps should do, and say what you chose.
> - A task branch that has moved with nothing recording it: read what `TakeInConflict` does where `tip != head` (~1340-1351), and do not let a retry of the finish end approved over work no step has seen. The line gives the no-step retry only where the branch has not moved since the last step passed.
> - Every way a retry is made goes through the same rule: a direct retry, and the one a wait on another task makes after bringing the task up to date (find the callers of `Retry`). A finish tried again may itself begin a conflict resolution or escalate again, by `TakeInConflict`'s own rules, including `ConflictsResolved`.
> - Other readers of `Retried` may assume a step runs after it: `PromptBuilder` (`SentBackBy`), `TaskView`, `SummaryWriter`, `Friction`, and the admission and budget checks in the loop. Check them.
> - The unresolved-conflict message (~1364) should say what a retry will now do after a hand merge and `salon update`, and that a retry with a note goes back to the author.
>
> DONE. `docs/salon/design.md` says the rule (the human's moves are near ~332-342; follow how the file records a change). Driver tests count the attempts of each step in each case: retry with no note and the branch unmoved (no new attempt); retry after the task was brought up to date (checks and later steps, no new author attempt); retry with a note (author, as now); retry of a merge-marks escalation (author, as now). `tests/Salon.Engine.Tests/PlanConflictTests.cs` is the model. Existing tests pass.
>
> The step's line, as the user approved it: **Retry only what failed at the end.** An escalation raised by `Driver.TakeInConflict` is recorded as one of the finish. A retry with no note of such a task tries the finish again and runs no step, where the task branch has not moved since the last step passed. Where the task was brought up to date since, the retry runs the checks and the steps after them, and no author. A retry with a note, and an escalation for merge marks left in files, go back to the author as now. The files are `Events.cs`, `TaskState.cs`, `Driver.cs`, the unresolved-conflict message and `design.md`. Driver tests count the attempts in each case.
>
> This is step SAL-PL-18e of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step `SAL-PL-18e` whole and ticked it. The build passes, and the last run of the selected test classes passed (327 tests, none failing). I didn't run the whole suite or try anything by hand.  ## What changed - **Recording:** an escalation raised by `Driver.TakeInConflict` now carries `Escalated.OfFinish`. Logs already written don't have the field, so they read as before. - **Retry with no note:** the finish is tried again and no step runs (`Retried.FinishOnly`). - **After the task was brought up to date:** the checks and the steps after them run, with no author. - **Unchanged:** a retry with a note, and an escalation for merge marks left in files, go back as before. - **Words:** the unresolved-conflict message now says what a retry will do after a hand merge and `salon update`. `design.md` records the rule. `TaskView`, `SummaryWriter` and `Friction` no longer treat a finish-only retry as running a step again.  Tests in `PlanConflictTests.cs` count the attempts of each step in each case. I also updated the existing message assertion for the new wording.  ## Choices for review - **No check after the last author:** the steps after that author run, so reviewers still see what was merged in. If nothing follows the last author, the retry works as for any other escalation. - **Branch moved with nothing recording it:** any retry of a finish escalation is now refused, with or without a note. Falling back to an ordinary retry wasn't safe: where the last step has no loop to an author, that step ran again and the log marked the task approved before failing on the moved branch. - **One rare case:** if salon was cut off just after putting its own conflict merge on the branch, and git then failed at the finish, this refusal also applies. I haven't tested that case.  ## Left as it was - The retry button's tip in `src/Salon.UI/Components/InterveneCommands.razor` still says "Run the failed step again", which is wrong for a finish-only retry. It's outside the files the step lists. | 246751 | e059e6af |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change builds the step as its line says. `TakeInConflict` records its escalations with `Escalated.OfFinish` (Driver.cs:1326). The marks escalation (Driver.cs:995) does not, so it still goes back to the author. - `Task.Retry` (Driver.cs:1418) is the only retry rule. Both `RetryAsync` (540) and the retry after a wait (650) call it, so a direct retry and a wait-made retry are handled alike. - With no note and no `BroughtUpToDate` since the escalation, `Retried.FinishOnly` leaves the last step `Succeeded` (TaskState.cs:327). `Planner.Next` then yields `Finish(Approved)`, which goes through `MarksLeft` and `TakeInConflict` again and runs no step. - Where the task was brought up to date since, the retry starts at the first check after the last author. In a workflow with no check there, it starts at the first step after that author. No author runs. Where the workflow ends with an author, or a note is given, the retry goes back to the author as before. `design.md` records this choice. - A task branch moved with nothing recording it is refused through `RequireBranchAtHead` before any retry of a finish escalation. This holds with a note too, which is stricter than the line asks but safe and documented. - Logs already written still read as they did: both new flags default to false and are left out when written (`WhenWritingDefault`). - Other readers of `Retried` were checked: `TaskView`, `Friction` (a finish-only retry is not counted as a send-back) and `SummaryWriter`. `PromptBuilder`'s `SentBackBy` section is only shown to authors, and a retry after bringing up to date runs no author, so it gives no misleading text. - The unresolved-conflict message now ends with what a retry will do after a hand merge and with a note (`AfterHandMerge`). - The driver tests count attempts in each case the brief names, in PlanConflictTests.cs: no note with the branch unmoved, (1,1,1); brought up to date, (1,2,2) and (1,0,2) for the no-check workflow; with a note, (4,4,4); merge marks, (3,3,3); and a moved branch, which is refused. - Ticking the plan step is correct: the step is built whole. - I ran PlanConflictTests, RetryWaitTests, UpToDateTests, TaskViewTests, SummaryWriterTests and FrictionTests: all 132 passed. The full first tier passed in salon's check. I did not run the process tier; the change touches no code that starts a process. | 102130 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,114 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 4, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
