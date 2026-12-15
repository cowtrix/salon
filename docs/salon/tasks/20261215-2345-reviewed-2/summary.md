---
task: 20261215-2345-reviewed-2
address: SAL-TK-455
workflow: reviewed
steps: SAL-PL-38c
stopped: reviewed
started: 2026-12-15T12:45:53Z
ended: 2026-12-15T12:52:04Z
branch: sal/tk-455
base: 3e2e89ccb410a6286d7c2e640505936e9fe090c3
tokens: 61435
by-model: claude-opus-5-5=20699, claude-sonnet-5-5=20037
budget: 0
---

# Task 20261215-2345-reviewed-2

## Task

> Teach the planner not to write redundant waits. `Plans.Check` now refuses a step written `after` a step it already comes after through another written wait (code `RedundantWait`, in src/Salon.Core/Plans.cs; wording: "Step C comes after A, and also after B, which comes after A. Remove C's wait on A."). Gates, choices, dropped steps, other plans are exempt.
> Edit src/Salon.Core/Texts/plan.md: add one line under "Steps" saying a step does not come after a step that it already comes after through another, that the plan check refuses it, and that the earlier step is left out. Example: C after A and B, B after A; C writes `after b`. State it once.
> Read in full src/Salon.Core/Texts/owner.md, review-plan.md and desk-plan-rewrite.md; change each only where it tells an agent how to write or judge a step's `after`, otherwise leave it alone. Every changed template must pass tests/Salon.Core.Tests/TextRulesTests.cs and follow docs/salon/styles/language.md; write no test for wording. Run those tests before you finish. Stay inside the territory (src/Salon.Core/**, tests, docs/salon design/manual/concepts).
>
> The step's line, as the user approved it: **Planner texts: no redundant waits.** In `src/Salon.Core/Texts/plan.md`, one line under "Steps" says that a step does not come after a step that it already comes after through another, names the check's refusal of it, and says to leave the earlier step out; the example is the note's: C after A and B, B after A, C writes `after b`. `review-plan.md`, `owner.md` and `desk-plan-rewrite.md` are changed only where they tell an agent how to write or judge `after`. Each changed template passes `tests/Salon.Core.Tests/TextRulesTests.cs` and `docs/salon/styles/language.md`; no test is written for wording.
>
> This is step SAL-PL-38c of the plan in docs/salon/plans/SAL-PL-38-redundant-waits-in-plan-check.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-38c` is done. I added the redundant-wait rule to `plan.md` and a matching review point to `review-plan.md`. `TextRulesTests` passes (14 tests).  - **`plan.md`:** one new line under "Steps", before the marks. It says a step does not wait on a step it already waits on through another, and that the plan check refuses it. It tells the planner to leave the earlier step out. The example is `c` after `a` and `b`, with `b` after `a`, so `c` writes `{after b}`. - **`review-plan.md`:** a sentence after the existing "names what the step comes after" point. It makes a step that comes after a step it already comes after through another a finding. - **`owner.md`:** left alone. It never tells an agent how to write or judge `after`. - **`desk-plan-rewrite.md`:** left alone for the same reason.  I ran only `TextRulesTests`, as asked. I wrote no test for wording and didn't run the full suite.  I ticked the step with `plan_step`, after my first call to it failed with "No such tool available". I had called it by its bare name. The prefixed name worked. | 20037 | 8a0024ca |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: plan.md line matches the approved step   src/Salon.Core/Texts/plan.md:31 adds one line under "Steps", right after the list of what `after` may name. It states the rule once, says the plan check refuses such a wait, says to leave the earlier step out, and gives the note's example (`c` after `a` and `b`, `b` after `a`, `c` writes `{after b}`). It says "waits on" where the step said "comes after". That fits the neighbouring line 26, which also says "waits on". - note: review-plan.md change is within the step's allowance   src/Salon.Core/Texts/review-plan.md:15 adds one sentence to the bullet that tells a reviewer how to judge a step's `after`. That is exactly the kind of place the step allows a change. owner.md and desk-plan-rewrite.md were left alone. owner.md only says the owner does not change what a step comes after, and desk-plan-rewrite.md never mentions `after`. Neither tells an agent how to write or judge `after`, so leaving them alone is correct. - note: The rule's exemptions are not in the texts   Neither line mentions that waits through gates, choices or dropped steps are exempt. A planner who follows the text as written will at worst leave out a wait the check would have allowed. Since the step asked for the rule to be stated once and briefly, I don't count this as a fault. - note: Tick and tests verified   SAL-PL-38c is ticked whole with `by SAL-TK-455`, which is right because the step was built whole. I ran TextRulesTests and all 14 passed. No test was written for wording. | 41398 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,744 tests passed

## Tool calls

- implement attempt 1: `test` 1, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: plan.md line matches the approved step   src/Salon.Core/Texts/plan.md:31 adds one line under "Steps", right after the list of what `after` may name. It states the rule once, says the plan check refuses such a wait, says to leave the earlier step out, and gives the note's example (`c` after `a` and `b`, `b` after `a`, `c` writes `{after b}`). It says "waits on" where the step said "comes after". That fits the neighbouring line 26, which also says "waits on". - note: review-plan.md change is within the step's allowance   src/Salon.Core/Texts/review-plan.md:15 adds one sentence to the bullet that tells a reviewer how to judge a step's `after`. That is exactly the kind of place the step allows a change. owner.md and desk-plan-rewrite.md were left alone. owner.md only says the owner does not change what a step comes after, and desk-plan-rewrite.md never mentions `after`. Neither tells an agent how to write or judge `after`, so leaving them alone is correct. - note: The rule's exemptions are not in the texts   Neither line mentions that waits through gates, choices or dropped steps are exempt. A planner who follows the text as written will at worst leave out a wait the check would have allowed. Since the step asked for the rule to be stated once and briefly, I don't count this as a fault. - note: Tick and tests verified   SAL-PL-38c is ticked whole with `by SAL-TK-455`, which is right because the step was built whole. I ran TextRulesTests and all 14 passed. No test was written for wording."

## Files reported changed

- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
