---
task: 20261204-0259-reviewed-2
address: SAL-TK-154
workflow: reviewed
steps: SAL-PL-11c
stopped: reviewed
started: 2026-12-03T15:59:55Z
ended: 2026-12-03T16:31:24Z
branch: sal/tk-154
base: b541492ff2175f0a3a0e55644209a6614bcf514e
tokens: 357421
budget: 0
---

# Task 20261204-0259-reviewed-2

## Task

> Build step SAL-PL-11c, "A task resolves its own conflict", of `docs/salon/plans/SAL-PL-11-steps-that-collide.md`. The step's line as approved is the whole scope; read the plan's "What is there already", "The author's choices" and "The words" too.
>
> Why: tasks of one plan that changed the same lines passed review, then escalated at their end because their work conflicted with the plan's branch. Nothing could bring them on, and work was thrown away.
>
> How it stands now (re-read the code, since line numbers may move; SAL-PL-11a has since added `TaskState.RetryNotes` and changed `PromptBuilder`):
> - `src/Salon.Engine/Driver.cs`: at `Finish { Outcome: Approved }`, `MarksLeft() ?? PlanConflicts()` makes it append `Escalated` at the workflow's last step. `MarksLeft` looks only where `State.Mend` is set, at the files in the plan log's `Marked`. `MergeIntoPlan`, `BringUpToDate`, `PlanDocumentIn`, `Ticked` and `RunStepAsync` are close by.
> - `src/Salon.Engine/PlanTasks.cs`, `ForMend`, and `PlanScheduler.Mendable` are the model: `Repo.Conflicts`, then `Repo.MergeMarked`. Note the order: `ForMend` has the plan's branch as `ours`. Here the text to the author says its side comes after `<<<<<<<`, so the task's head is `ours` and the plan branch's tip is `theirs`.
> - `src/Salon.Core/Planner.cs` decides what runs next from `TaskState`; loops are `workflow.Loops`, counted in `LoopCounts`.
> - `src/Salon.Core/TaskPlanChanges.cs`, `Plans.cs` and `PlanStepTool.cs` hold what a task may change of its plan's document, and how a tick and a split are written.
>
> What is wanted:
> 1. Where a task of a plan would end approved and its work conflicts with the plan's branch, salon merges that branch into the task's with the marks left, moves the task's branch to that commit, and records an event in the task's log with the commit that is its base from then on (the plan branch's tip that was merged) and the marked files. It then runs again the author that the last step's loop goes back to. Checks and review follow as before, loop counts from nothing.
> 2. Mind these: the author's prompt must not say the reviewer failed the work (`SentBackBy` and the "Why the last attempt was sent back" section would, if left as they are). An attempt cut off or a driver that dies between moving the branch and recording must not leave a task that cannot go on. The review's diff and the later `MergeIntoPlan` (including the parts it reads with `TaskPlanChanges.Split`) work from the new base.
> 3. The author is told what `step-conflict.md` holds and the reviewer what `review-conflict.md` holds: new files in `src/Salon.Core/Texts/`, filled as the other texts there are (`Texts.Fill`), with exactly the words under "The words" and the placeholders `{{branch}}`, `{{plan}}`, `{{files}}`. The task's log and its prompts record it; add nothing to the page or the task's summary.
> 4. `MarksLeft` holds these files as it does a mend's: an end with a mark still in one is refused. A mend task that resolves its own conflict keeps its mend's files held too. A file one side deleted has no marks.
> 5. A conflict in the plan's document is written by salon, not the author: the document as the plan's branch has it, with the task's ticks and splits made again. The author may not edit it. A task may have nothing but the document in conflict, as with ticks of adjacent steps; it must still come through to a merge, and an author with nothing to change must not strand it.
> 6. The task escalates as now, at the last step, the reason saying which of these it was: a conflicted file is one the author may not write (its write scope, the territory and the protected paths; the plan's document excepted); the document cannot be so written; the workflow's last step has no loop to an author; git cannot say; or the task has already resolved its own conflict twice (a bound for the task's whole life, with no setting; a third time escalates).
> 7. Not in this step: a conflict found only as salon merges an ended task is held as now. `salon update` taking a merge by hand, and any change to the escalation's text about it, are SAL-PL-11d.
>
> Where: `src/Salon.Core/Events.cs`, `TaskState.cs`, `TaskPlanChanges.cs`, `PromptBuilder.cs`, the two new texts, and `src/Salon.Engine/Driver.cs`. Another task of this plan (SAL-PL-11b) may run at the same time and changes `Owner.cs` and `OwnerNews.cs`; stay out of those. Source control has real, Git and simulated implementations; `MergeMarked` is already there.
>
> How to tell it is done: tests in `tests/Salon.Core.Tests` and `tests/Salon.Engine.Tests` show: two tasks of a plan that change the same lines both merge; two that tick adjacent steps in the document both merge; a mark left is refused; each way it escalates, with its reason; what the author and the reviewer are told. Existing tests that expect an escalation on such a conflict are brought into line with the new behaviour.
>
> The step's line, as the user approved it: **A task resolves its own conflict.** Where a task of a plan would end approved and its work conflicts with the plan's branch, salon begins the merge of that branch into the task's with the marks left, records it in the task's log with the commit that is its base from then on and the marked files, and runs again the author that the last step's loop goes back to, told which files to resolve and not to run git; the checks and review follow as before, with the loops counted from nothing. The author is told what `step-conflict.md` holds and the reviewer what `review-conflict.md` holds, both under "The words". `Driver.MarksLeft` holds these files as it does a mend's. A conflict in the plan's document is written by salon, as the plan's branch has it with the task's ticks and splits made again. The task escalates as now, saying which, where a conflicted file is one the author may not write, the document cannot be so written, the workflow's last step has no loop to an author, git cannot say, or it has done this twice. Changes `src/Salon.Core/Events.cs`, `TaskState.cs`, `TaskPlanChanges.cs`, `PromptBuilder.cs`, new `step-conflict.md` and `review-conflict.md` in `src/Salon.Core/Texts/`, and `src/Salon.Engine/Driver.cs`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests`: two tasks that change the same lines both merge; adjacent ticks in the document; a mark left; each way it escalates; what the author and the reviewer are told.
>
> This is step SAL-PL-11c of the plan in docs/salon/plans/SAL-PL-11-steps-that-collide.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-11c is built, and step `c` is ticked in the plan. A plan task that would end approved but conflicts with the plan's branch now has that branch merged into its own with the marks left, and its author runs again. The build passed, and the test classes I selected by name passed in the last runs. I did not run the whole suite or select any test of the real Git source control for this behaviour; the new engine tests use the simulation.  **What changed** - **Event and state:** a new `conflictBegun` event moves the task's base to the plan tip that was merged. It restarts loop counts, clears "sent back by", and keeps a lifetime count and the marked files. `TaskView` uses it only to set the work head and show the later steps as waiting again. - **Driver:** it resolves a conflict at most twice and otherwise escalates at the last step with a reason for each case. `MarksLeft` now covers these files as well as a mend's. - **Crash recovery:** if the driver dies after moving the branch but before recording it, resuming recognises salon's own merge commit and records it. - **Plan document:** `TaskPlanChanges.Redo` writes it as the plan branch has it, with the task's ticks and splits made again. It refuses if both sides changed the same step or part. - **Prompts:** the two new texts, `step-conflict.md` and `review-conflict.md`, hold the plan's words. - **Tests:** I added `PlanConflictTests` and `ConflictResolutionTests`. The old test that expected an escalation now expects both tasks to merge. No packages or project references were added.  **Choices I made that the plan didn't settle** - The author's `{{files}}` leaves out the plan's document, since it has no marks. If the document is the only conflict, it is named anyway, although the text's sentence about both sides being marked doesn't fit it. The reviewer is given every conflicted file. - Once a task has had a conflict, every later author and reviewer prompt keeps the conflict section, so a retry after a leftover mark is still told. After the first resolving attempt, "the merge of that branch into your work, begun" is somewhat out of date. - A task with no steps in the plan, such as a mend, gets the document exactly as the plan branch has it. Any other change its side had made to that document would be dropped.  **Not tested** - The case where source control answers "cannot say" without an error. The "git cannot say" test deletes the plan branch, so it covers only the error path. - A mend task resolving its own conflict, and a file one side deleted. - A split made again from end to end through the driver; it is tested only on `Redo` itself.  Conflicts found only while salon merges an ended task are still held as before. I did not touch `salon update`, `Owner.cs` or `OwnerNews.cs`. | 309474 | ab1adc34 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Notes only; none of these blocks the change. - src/Salon.Core/TaskView.cs is changed, though it is not among the files the step names. `case ConflictBegun` marks the author and the steps after it as waiting again, so the page does not show them as done while they run again. It adds nothing new to the page, and the page would be wrong without it. It is a small step outside the named files. - src/Salon.Core/PromptBuilder.cs: where only the plan's document conflicts, the author's `{{files}}` lists the document. `step-conflict.md` then tells the author to 'Change each file', but the author may not edit that document, and any edit beyond the task's own ticks is refused. The document has no marks, and the test shows that an author who changes nothing comes through to a merge. A real agent could still be led to try an edit, have it refused, and spend a loop on it. This is worth watching. - The step-conflict text names the merge as 'begun'. It is also shown to later attempts of the same author, after a reviewer sends the work back, by which time the marks are resolved. This is harmless but slightly stale. - Checked against the brief: - ConflictBegun sets BaseCommit to the plan tip that was merged. It clears SentBackBy, LoopCounts and TimeOuts, and counts how many times the task has set out to resolve its own conflict. - MergeIntoPlan and TaskPlanChanges.Split read the document at State.BaseCommit, so they work from the new base. - MarksLeft takes the mend's marked files together with ConflictMarked, and a file one side deleted reads as null, so it holds no marks. - If the attempt is cut off after the branch moves, the next run finds salon's own merge commit (with or without the commit that rewrites the document) and records it. - The document is rewritten by TaskPlanChanges.Redo. The author's later edits to it go through the existing refusals for the plan's document. - The task escalates at the last step in each of the five cases, saying which. - Both texts match 'The words' exactly. - Ran PlanConflictTests, ConflictResolutionTests and PlanTaskTests: 48 passed. The 'PromptBuilder' name in the same run matched no tests, so I ran none for the prompt. No test covers a mend task that resolves its own conflict keeping its mend's files held. Reading the code, the files are taken together; I did not see it run. | 47947 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,569 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 3, `plan_step` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskPlanChanges.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/Texts/review-conflict.md`
- `src/Salon.Core/Texts/step-conflict.md`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/ConflictResolutionTests.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskTests.cs`
