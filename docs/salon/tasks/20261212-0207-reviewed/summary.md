---
task: 20261212-0207-reviewed
address: SAL-TK-338
workflow: reviewed
steps: SAL-PL-28c
stopped: reviewed
started: 2026-12-11T15:08:02Z
ended: 2026-12-11T15:19:18Z
branch: sal/tk-338
base: 50410e11dae56cab5cc06d4c97d7fb8b54d8839d
tokens: 124312
by-model: claude-opus-5-5=36048, claude-sonnet-5-5=52216
budget: 0
---

# Task 20261212-0207-reviewed

## Task

> This is step c of plan SAL-PL-28 (`docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md`): a reviewer who runs again is to see what was asked for in earlier rounds. Steps a and b are merged.
>
> What is there now: `TaskState.AttemptHistory` (`src/Salon.Core/TaskState.cs`) keeps each step's finished attempts in order as `FinishedAttempt(Number, Result, Passed, NoAccount, Asking, BaseCommit)`, built from the log. `PromptBuilder.LastAccount` (`src/Salon.Core/PromptBuilder.cs`) already uses it for authors. No new record or event should be needed. A Verify step's `Result` is its review.
>
> Wanted: on a Verify step's second or later review, `PromptBuilder` shows every earlier review the same step gave in the task, oldest first, each marked as passed or failed, in the same fenced form as other agent text.
> - An attempt gave a review only where `NoAccount` is null and `Asking` is false. Others (no answer, which includes a missing or malformed verdict; stopped at its time; a scope violation, whose result is salon's words; a blocking question; cannot be done) are not shown. Where no earlier attempt gave a review, nothing is added, whatever the attempt number.
> - All earlier reviews count: those that passed too (for instance before a person sent the work back at a gate), and those from before a retry or a mended conflict.
> - Words from a new template in `src/Salon.Core/Texts/` tell the reviewer to judge the work as it is now, to treat an earlier finding as something to check and not as a verdict, and not to hold to a finding where the work has moved on.
> - The reviewer is still given the author's result as today. An author's prompt does not change.
>
> Tests build the prompt from a `TaskState` for a reviewer's second and third rounds: order, the pass/fail marks, and that an attempt with no review is left out.
>
> `docs/salon/manual/workflows.md` and `docs/salon/design.md` (under "A step's prompt") say what a reviewer is shown.
>
> Out of scope, as step d does it: the file of changes since the last review, and any words telling the reviewer to check each finding of the last review first or to read the whole change before passing it.
>
> Done when the project builds, the tests pass and both documents say it.
>
> The step's line, as the user approved it: **A reviewer is shown the earlier reviews.** On a Verify step's second or later review, `src/Salon.Core/PromptBuilder.cs` shows every earlier review the same step gave in the task, oldest first, each marked as passed or failed, from the attempts that `TaskState` keeps. Words in a template of `src/Salon.Core/Texts/` tell the reviewer to judge the work as the work is now, to treat an earlier finding as something to check and not as a verdict, and not to hold to a finding where the work has moved on. An attempt that gave no review is not shown. Tests build the prompt of a reviewer's second and third rounds from a `TaskState`. `docs/salon/manual/workflows.md` and `docs/salon/design.md` say what a reviewer is shown.
>
> This is step SAL-PL-28c of the plan in docs/salon/plans/SAL-PL-28-what-a-review-loop-is-told.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A reviewer on a second or later round is now shown every earlier review that its step gave in the task, oldest first, each marked as passed or failed. The build passes, and so do the selected tests (the prompt, text-rule and architecture tests). I didn't run the whole first tier or the process tier.  - **The change:** `src/Salon.Core/PromptBuilder.cs` adds an "Earlier reviews" section to a Verify step's prompt, just before "Your verdict". It uses the attempts `TaskState` already keeps, so there is no new event. The author's result is still given as before, and an author's prompt is unchanged. - **The words:** they are in a new template, `src/Salon.Core/Texts/earlier-reviews.md`. - **Left out:** attempts that gave no review are not shown, and with no earlier review the section doesn't appear. - **Tests:** they cover the second and third rounds (order and pass/fail marks) and each kind of attempt that gave no review. - **Documents:** `docs/salon/manual/workflows.md` and "A step's prompt" in `docs/salon/design.md` now say what a reviewer is shown.  I ticked step c in the plan. The file of changes since the last review, and the instruction to check the last findings first, are left for step d. | 52216 | 57fdfe33 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 72096 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,877 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Friction

None the log has.

## Files reported changed

- `docs/salon/design.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Texts/earlier-reviews.md`
- `tests/Salon.Core.Tests/PromptTests.cs`
