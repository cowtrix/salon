---
task: 20261221-0117-direct
address: SAL-TK-640
workflow: direct
stopped: gate
started: 2026-12-20T14:17:26Z
ended: 2026-12-20T14:27:18Z
branch: sal/tk-640
base: 72f5b5652f28fe23909c54cca645117fc464b116
tokens: 132579
by-model: claude-opus-5-5=38832, claude-sonnet-5-5=54915
budget: 0
---

# Task 20261221-0117-direct

## Task

> Tell salon's planner to write the order between plans as an `after` wait, and tell the plan reviewer to look for it.
>
> Why: SAL-PL-58 and SAL-PL-59 were each to be built after an earlier plan. Each planner wrote a `human` step that the person ticks to confirm that the earlier plan had landed. Salon can enforce such an order itself, with a wait such as `{after SAL-PL-2c}`. `src/Salon.Core/Texts/plan.md` already lists a step of another plan among the things a step may wait on, but never says to use one in place of a hand-ticked step.
>
> ## `src/Salon.Core/Texts/plan.md`, under "Steps"
> Add, close to the list of what a step may wait on and the `human` mark, instructions that say:
> - Where work of this plan must come after work of another plan, write the order as a wait in `after`. Where the work needs the other plan to have landed, wait on the gate at which the other plan lands, such as `SAL-PL-2c`. A wait on a whole plan waits on what the person does after that gate too, if the code bears that out: read how `Plans.cs` and `PlanRun.cs` treat a wait on a whole plan, and leave this sentence out if it is not so.
> - Put the wait on the first steps only. The steps after them wait through them.
> - Never write a `human` step only to confirm that another plan or task has landed. A `human` step that has other work for the person may itself wait on the other plan.
> - Salon refuses a wait on a plan that is not in the repository. Where the other plan is not there yet, say in the closing message which step is to wait on which plan, and that the wait must be added before the plan is approved.
>
> ## `src/Salon.Core/Texts/review-plan.md`
> Add one point: a `human` step that only confirms that another plan or task has landed is a finding, and so is an order between plans that the plan states and no `after` holds. The second is not a finding where the other plan is not in the repository and the author says that the wait is still to be added.
>
> Keep to the style of both texts: short whole sentences, each naming its subject, and no repetition of what the text already says. Change nothing else in them.
>
> ## Tests
> Add no test of the wording. Existing tests read these texts, such as `tests/Salon.Core.Tests/PlanWorkflowTests.cs`; keep them passing, and change one only where it fails because of this change.
>
> ## Done when
> A planner reading `plan.md` is told to use `after` for order between plans and not a confirming `human` step, the reviewer is told to find the opposite, each statement about what salon does is true of the code, and the repository's checks pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The planner is now told to write the order between plans as an `after` wait, and the plan reviewer to look for it. `TextRulesTests`, `PlanWorkflowTests` and the `PromptBuilder` tests pass in the first tier.  **What changed** - `src/Salon.Core/Texts/plan.md`, under "Steps": four bullets after the one about a `human` step following the last gate. They cover the wait in `after`, where to put it, no `human` step that only confirms a landing, and a plan that is not in the repository yet. - `src/Salon.Core/Texts/review-plan.md`: one point, next to the point about what a step comes after.  **Left out: the sentence about waiting on a whole plan** The code doesn't bear it out. A wait on a whole plan is met when the landing of that plan's last gate is in the commit (`src/Salon.Engine/OutsideMet.cs`). It doesn't wait for `human` steps after that gate. `Plans.CheckTogether` also treats it as a wait on the last gate.  **Wording that differs from the task** - **Where the wait goes:** "first steps only" became "only on the first steps that need the other plan's work", so it isn't read as the plan's opening steps. - **Closing message:** the text says "your last message", as salon's other texts do. - **Sentence length:** I split or reworded sentences to keep them within the 25 words that `TextRulesTests` allows.  I added no tests and changed none. No concept or manual page needs a change, because salon behaves as before. | 54915 | 098908b2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 77664 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `69C1F07D949D5FB8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,382 tests passed

## Tool calls

- implement attempt 1: `read_file` 7, `search_files` 4, `test` 3
- review attempt 1: `read_file` 6, `search_files` 3, `test` 1

## Friction

None the log has.

## Files reported changed

- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
