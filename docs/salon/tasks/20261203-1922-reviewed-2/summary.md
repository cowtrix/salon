---
task: 20261203-1922-reviewed-2
address: SAL-TK-123
workflow: reviewed
steps: SAL-PL-8d
stopped: reviewed
started: 2026-12-03T08:22:57Z
ended: 2026-12-03T09:12:25Z
branch: sal/tk-123
base: 6db6bd6f32e9cf963ff633d246887b42604231cc
tokens: 56641
budget: 0
---

# Task 20261203-1922-reviewed-2

## Task

> Have the planner size its steps. This is step d of plan SAL-PL-8 (docs/salon/plans/SAL-PL-8-budget-from-steps.md), in which salon works a plan's budget out from the sizes of its steps. Step a is merged: `small` and `large` are marks in a step's braces (`{after b; small}`), a step with neither is the size between, and `Plans.Check` (src/Salon.Core/Plans.cs) refuses a size on a gate, a `human`, `plan` or `dropped` step or a part, and both on one step.
>
> Wanted, in src/Salon.Core/Texts:
> - plan.md: tell the planner to mark a step `small` or `large` against the other steps, leaving the size between unmarked, and on which steps a size may not be written; and to write no budget. It now tells the planner to write a `Budget:` line (under "What a plan is here") and to put the budget it reckons under "The author's choices" (under "What is the person's to decide"); both go. It should still not ask the person about the budget, since salon works it out from the steps.
> - review-plan.md: a step whose size its text does not bear out is a finding.
>
> Check whether any other text the planner or its reviewer is given tells them to write or expect a budget, and bring it in line. Existing `Budget:` lines are still read as before; do not change how.
>
> Not in this task: working out the budget (step b), the approval and `salon plan check` using it (step c), a plan's summary (step e).
>
> Done when: both texts say the above; tests in `PlanWorkflowTests` (there is one in tests/Salon.Core.Tests and one in tests/Salon.Engine.Tests) cover what the planner and its reviewer are told; the project builds and its tests pass. Write only within `src/**` and `tests/**`, apart from ticking or splitting this task's own step in the plan's document. CLAUDE.md is outside that: leave it as it is.
>
> The step's line, as the user approved it: The planner sizes its steps. `plan.md` tells it to mark a step `small` or `large` against the others, and to write no budget; `review-plan.md` makes a finding of a step whose size its text does not bear out. Tests in `PlanWorkflowTests`.
>
> This is step SAL-PL-8d of the plan in docs/salon/plans/SAL-PL-8-budget-from-steps.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The planner is now told to size its steps and write no budget, and its reviewer makes a finding of a size the step's text doesn't bear out. The build passed. I ran selected tests, including both `PlanWorkflowTests` classes, and none failed. I didn't run the whole suite; salon's check does that.  **Changes** - `src/Salon.Core/Texts/plan.md`:   - The `Budget:` line is gone from "What a plan is here", which now asks only for the `Territory:` line.   - A new bullet under "Steps" says to mark a step a task does `small` or `large` against the plan's other steps, as in `{after b; small}`, and to leave the size between unmarked. It says gates, `human`, `plan` and `dropped` steps and parts take no size, no step takes both, and the planner writes no budget.   - "Do not ask about the budget" now ends "salon works it out from the steps". The instruction to put a reckoned budget under "The author's choices" is gone. - `src/Salon.Core/Texts/review-plan.md`: a new bullet makes a finding of a size, including leaving a step unmarked, that the step's text doesn't bear out against the others. It leaves out ticked steps, because a rewrite can't change them. - **Tests:** I added one test to each `PlanWorkflowTests` and updated the existing assertion about the budget wording. - **Plan:** step d is ticked.  I found no other text given to the planner or its reviewer that tells them to write or expect a budget. How existing `Budget:` lines are read is unchanged.  **Until steps b and c are merged**, a plan written from these texts has no `Budget:` line and salon can't yet work one out, so approving it needs `--budget`. This only matters if this change is used before the rest of SAL-PL-8 lands.  `CLAUDE.md` is outside what this step may write, so I left it as it is. | 37767 | c1e8ebfb |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 18874 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,310 tests passed

## Tool calls

- implement attempt 1: `test` 1, `plan_step` 1, `build` 4
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
