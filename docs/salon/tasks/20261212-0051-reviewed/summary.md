---
task: 20261212-0051-reviewed
address: SAL-TK-333
workflow: reviewed
steps: SAL-PL-27b
stopped: reviewed
started: 2026-12-11T13:52:05Z
ended: 2026-12-11T13:57:52Z
branch: sal/tk-333
base: f16b19a176fda1c5be5a17d33d162211ff781559
tokens: 46942
by-model: claude-opus-5-5=11766, claude-sonnet-5-5=23410
budget: 0
---

# Task 20261212-0051-reviewed

## Task

> Do what your step's line says, in `docs/salon/concepts/SAL-CN-8-plan-step.md`. It is a change to the concept's text only. The section "Kept in step with the code", which tells of `split` and its parts, is the likely place; write it in that document's own style, a sentence or two.
>
> What the code now does, merged into the plan's branch by step a, so that what you write is true of it:
> - Two tasks that split parts at the same time can each give a new part the same number, as each sees only its own copy of the plan's document. Where a number a task gave a new part is another part's on the branch, salon writes the task's part under a new number (`TaskPlanChanges.Redo` and `Renumbered` in src/Salon.Core/TaskPlanChanges.cs), and an `after` the task wrote that names the old number names the new one.
> - This happens where salon brings the task's work and the plan's branch together, which can be before the task ends or its merge, not only at the merge into the plan's branch (see `NumberedTwice` and `DocumentAgain` in src/Salon.Engine/Driver.cs). Word it so it does not claim a narrower moment than that.
>
> The step's line, as the user approved it: **The concept says so.** `docs/salon/concepts/SAL-CN-8-plan-step.md` says that a part's number may change when it is merged, where another task has taken that number.
>
> This is step SAL-PL-27b of the plan in docs/salon/plans/SAL-PL-27-split-parts-share-a-number.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added a short paragraph to "Kept in step with the code" in `docs/salon/concepts/SAL-CN-8-plan-step.md` and ticked step `SAL-PL-27b`:  > A part's number may change. Two tasks that split at the same time can number a new part alike, as each sees only its own copy of the document. Where another part on the plan's branch has taken the number, salon writes the task's part under a new one when it brings the task's work and that branch together, and an `after` the task wrote that named the old number names the new one.  The step's line says the number changes "when it is merged". As you asked, the text instead says it happens when salon brings the task's work and the plan's branch together, which can be before the merge. I checked this against `TaskPlanChanges.Redo` and `Renumbered`.  This is a text-only change, so I did not run a build or tests. | 23410 | 23b53c17 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - None blocking. The new paragraph at docs/salon/concepts/SAL-CN-8-plan-step.md:58-62 in the section "Kept in step with the code" matches what the code does. It says two tasks splitting at once can number a part alike, and that salon writes the task's part under a new number where another part on the plan's branch holds it. That is the job of TaskPlanChanges.Redo and Renumbered in src/Salon.Core/TaskPlanChanges.cs. It also says an `after` that named the old number names the new one. It places this 'when it brings the task's work and that branch together', so it claims no narrower moment than the merge alone. The wording follows the document's own style: plain short sentences, no British-spelling problems. - The plan's document ticks step b with `by SAL-TK-333`, through plan_step. The step is built whole, so the tick is right. - Not checked by running anything: this is a change to documentation only. Build and test passed in the check step. | 23532 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,848 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- None blocking. The new paragraph at docs/salon/concepts/SAL-CN-8-plan-step.md:58-62 in the section "Kept in step with the code" matches what the code does. It says two tasks splitting at once can number a part alike, and that salon writes the task's part under a new number where another part on the plan's branch holds it. That is the job of TaskPlanChanges.Redo and Renumbered in src/Salon.Core/TaskPlanChanges.cs. It also says an `after` that named the old number names the new one. It places this 'when it brings the task's work and that branch together', so it claims no narrower moment than the merge alone. The wording follows the document's own style: plain short sentences, no British-spelling problems. - The plan's document ticks step b with `by SAL-TK-333`, through plan_step. The step is built whole, so the tick is right. - Not checked by running anything: this is a change to documentation only. Build and test passed in the check step."

## Files reported changed

- `docs/salon/concepts/SAL-CN-8-plan-step.md`
