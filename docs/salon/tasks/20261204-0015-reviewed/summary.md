---
task: 20261204-0015-reviewed
address: SAL-TK-135
workflow: reviewed
steps: SAL-PL-11a
stopped: reviewed
started: 2026-12-03T13:15:25Z
ended: 2026-12-03T13:27:48Z
branch: sal/tk-135
base: aae5ca7e7d06213fad6ebd6aeb7a7d73a8f67402
tokens: 138162
budget: 0
---

# Task 20261204-0015-reviewed

## Task

> Build step SAL-PL-11a, "The reviewer judges what is now asked", of `docs/salon/plans/SAL-PL-11-steps-that-collide.md`. The step's line as approved is the whole scope.
>
> Why: a plan's owner retried a task with a note that withdrew part of its brief (an edit outside the plan's territory). The note reached the author and not the reviewer, so the reviewer failed the task again on the same finding.
>
> How it stands now (re-read the code, since line numbers may move):
> - `src/Salon.Core/TaskState.cs`: `Notes` holds one `StepNote` per step that is to run again, set through `Noted` by `Retried` and `GateSentBack`, and removed at that step's `StepFinished`.
> - `src/Salon.Core/PromptBuilder.cs`, `Build`: shows `state.Notes[step.Id]` under "A note on why this step runs again". An author's "Where you may write" gives the step's write scope, `state.Territory`, the rule on the plan's own document and the protected paths. A Verify step's gives only that it may write nothing.
> - `Retried` (`Events.cs`) has `StepId` (the step run again), `From` (the failed step), `Note` and `By`. `Driver.Retry` picks `StepId` as the `BackTo` of the loop from the failed step, or else the failed step itself.
>
> What is wanted:
> 1. `TaskState` keeps every note a task was retried with, with its date and the step it was first given to, for the life of the task: it is not dropped when a step finishes an attempt, on a loop back, or at a later retry. An empty note adds nothing. The notes asked about here are retry notes. How `Notes` behaves for the step that runs again, a gate's send-back note included, stays as it is.
> 2. `PromptBuilder` shows those retry notes, each with its date, to every Verify step, and to each later attempt of the author they were first given to. The text there says that the notes may withdraw or correct what the task asked, and that a plan's step line as approved still stands: a note amends the brief and the task's description, never a step line. Do not claim the person wrote a note: a plan's owner writes them too and the record does not tell them apart. Note text is outside text and goes in a fence (`Fenced`), as now. Avoid printing the same note twice in one prompt.
> 3. For a task that has a territory (`state.Territory` not null), a Verify step is also told the paths the author could write, that it is not to fail the change for leaving out what lay outside them, and that it is to say so in its findings. "The paths the author could write" should agree with what the author itself was told: the author step's write scope (the `workflow` passed to `Build` has the steps), limited to the territory, with the same exceptions where they apply (the plan's own document, changed only through `plan_step`, and the protected paths). A task with no territory is told of none. Ticks and splits in the plan's document made through `plan_step` are still part of the diff the reviewer judges, as the "The plan" section already says; do not word the new text so that it contradicts that.
>
> Where: `src/Salon.Core/TaskState.cs` and `src/Salon.Core/PromptBuilder.cs`. Do not change the plan's other steps' ground (`Owner.cs`, `Driver.cs`, new `Texts/` files for conflicts).
>
> How to tell it is done: tests in `tests/Salon.Core.Tests` show that a retry note outlives the author's attempt that follows it and a loop back; that it reaches the reviewer's prompt; and that a task of no plan is told of no territory. It is also worth covering that a task with a territory has its Verify prompt list the paths. Existing tests that touch `Notes` or prompts (for example `InterveningTests.cs`, `QuestionsTests.cs`) still pass.
>
> The step's line, as the user approved it: **The reviewer judges what is now asked.** `TaskState` keeps every note a task was retried with, with its date, for the life of the task. `PromptBuilder` shows them to each Verify step, and to each later attempt of the author they were first given to, saying that they may withdraw or correct what the task asked and that a plan's step line as approved still stands. For a task that has a territory, a Verify step is also told the paths the author could write, not to fail the change for leaving out what lay outside them, and to say so in its findings. Changes `src/Salon.Core/TaskState.cs` and `src/Salon.Core/PromptBuilder.cs`. Tests in `Salon.Core.Tests`: a note outlives the author's attempt and a loop back, reaches the reviewer, and a task of no plan is told of no territory.
>
> This is step SAL-PL-11a of the plan in docs/salon/plans/SAL-PL-11-steps-that-collide.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-11a and ticked it in the plan. The reviewer now sees every note a task was retried with, and, for a task with a territory, where the author could write.  ## What changed  - **`TaskState.cs`:** a new `RetryNotes` list keeps each non-empty retry note, with its date and the step the retry ran again. Nothing removes from it. `Notes` behaves as before, including a gate's send-back note. - **`PromptBuilder.cs`, retry notes:** they appear under "Notes the task was retried with", for every Verify step and for the author step they were first given to.     - The text says such a note may withdraw or correct what the task asked, and that a plan's step line as approved still stands. It doesn't say who wrote the note.     - A note already printed under "A note on why this step runs again" isn't printed again; the new section only says it is one of them.     - If the same words were given twice, they are printed once, at the later date. - **`PromptBuilder.cs`, territory:** a Verify step of a task with a territory gets "Where the author could write". It lists the write scope of each author it verifies, the territory, the rule on the plan's own document and the protected paths. It is told not to fail the change for leaving out what lay outside those paths, and to say so in its findings.     - The Verify prompt isn't told which tools the author had. Whether the author could use `plan_step` is therefore worked out by the same conditions the driver uses: the task has an address and builds steps of that plan. If the driver's rule changes, this line needs to change with it.  ## Tests  I added tests in `Salon.Core.Tests` for notes surviving a later attempt and a loop back, reaching the reviewer, and not being printed twice. Others cover the territory section, and that a task of no plan is told of no territory.  Three existing tests changed:  - `The_step_that_runs_again_is_given_the_note_and_no_other_step_is` is now `Only_the_step_that_runs_again_is_told_the_note_is_why_it_does`, because the reviewer now sees retry notes too. - `The_note_is_gone_once_the_step_has_finished_an_attempt` now uses a gate's note, since a retry note is meant to stay. - In `Salon.Engine.Tests`, `The_note_reaches_only_the_attempt_that_follows_it` expected the old behaviour. It is now `A_retry_note_reaches_every_later_attempt_and_is_why_only_the_next_one_runs`. That file is outside the two source files the step names, but inside what I may write.  ## Results  - The build passed. - All 2020 tests in `Salon.Core.Tests` passed. - A selected run of 136 tests in `Salon.Engine.Tests`, including the intervening, prompt, owner and plan-task tests, passed. - I didn't run the rest of the suite; salon's checks do that next. | 104775 | f428f61a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - src/Salon.Core/PromptBuilder.cs: the `Tools(StringBuilder sb,IReadOnlyList<string> tools, ...)` signature lost the space after its first comma. That line didn't need changing and now doesn't match the code around it. It is cosmetic and should be put back. | 33387 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,413 tests passed

## Tool calls

- implement attempt 1: `test` 3, `build` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskState.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.Core.Tests/StepRulesTests.cs`
- `tests/Salon.Engine.Tests/InterveningTests.cs`
