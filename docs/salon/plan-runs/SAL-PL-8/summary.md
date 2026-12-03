---
plan: SAL-PL-8
outcome: finished
approved: 2026-12-03T07:20:43Z
ended: 2026-12-03T11:15:50Z
branch: sal/pl-8
into: main
base: 137ff0edf4bacc659b0ad5a5570c34d9a8ef43f2
tokens: 1149716
budget: 2100000
---

# Plan SAL-PL-8

Finished: its last gate, f, landed in main.

## Steps

- **a** A step has a size. `small` and `large` are marks of a step that a task does; `Plans.Read` reads them, and the check refuses one on a gate, a `human`, `plan` or dropped step, or a part, and both on one step. Tests.
  SAL-TK-121: merged.
- **b** Salon works out a plan's budget. Given the plan and the repository's past tasks, a figure for each size, as decided above, summed over the steps a task does, and the owner's share added; with how each figure was reached. Tests over made-up tasks.
  SAL-TK-122: merged.
- **c** The approval uses it. `salon plan approve` and the page's Approve take the worked-out budget where neither `--budget` nor the document gives one, and say it and how it was reached, beside the one used where one is given; `salon plan check` says it for a plan not approved. Tests.
  SAL-TK-125: merged.
- **d** The planner sizes its steps. `plan.md` tells it to mark a step `small` or `large` against the others, and to write no budget; `review-plan.md` makes a finding of a step whose size its text does not bear out. Tests in `PlanWorkflowTests`.
  SAL-TK-123: merged.
- **e** A plan's summary gives each step's size beside what its task used. Tests.
  SAL-TK-126: merged.
- **f** What the plan built lands.
  Landed 2026-12-03T11:15:50Z.

## Mends

- SAL-TK-129: merged.

## Landings

- 2026-12-03T11:15:46Z gate f: approved by cowtrix.
- 2026-12-03T11:15:50Z gate f: landed.

## Escalations

- Task `SAL-TK-121` (Give plan steps a size): escalated. It stopped at step `implement`, which gave as its reason: "Cannot be done as asked: The only thing left is an edit to CLAUDE.md at the repository's root, and this step may not make it. It may write only `src/**` and `tests/**`, which is also the plan's territory, and any other change discards the whole attempt. The repository has no other CLAUDE.md. The re…" It changed 10 files, among them docs/salon/plans/SAL-PL-8-budget-from-steps.md, src/Salon.Core/PlanChanges.cs, src/Salon.Core/PlanRun.cs, src/Salon.Core/PlanStepTool.cs, src/Salon.Core/Plans.cs, src/Salon.Core/TaskPlanChanges.cs. It used 233484 tokens. Its agent said the work cannot be done as asked. You may write its brief again: give `retry_task` the new brief as `note`, at most 8000 characters, and the task runs again with it.
  It went as far as the user.
  The plan's owner passed it up, saying: "Stuck on CLAUDE.md, outside the plan's territory (src/**, tests/**). My first brief wrongly asked to update it; I retried once telling the task to leave it, and it stopped again on the same edit. Needs the user: add CLAUDE.md to the territory (I can propose it) and retry, or have the review accept the work without that edit and update CLAUDE.md separately."
  The Desk passed it up, saying: "Don't just retry or widen the territory: `reviewed` can't write CLAUDE.md, and a retry note never reaches the reviewer, who still judges by the original brief. Instead: add `small` and `large` to CLAUDE.md's list of step marks yourself, commit on main; once sal/pl-8 has taken main in, run `salon update SAL-TK-121`, then `salon retry SAL-TK-121 --note 'CLAUDE.md now has the edit; change nothing for it.'` Don't decline: the reviewer found no problem in the code."

## Budget

1,149,716 of 2,100,000 tokens used: 896,090 by its tasks, 253,626 by its owner's turns.
- Approved with 2,100,000 by cowtrix.

## Friction

- The check 'process' failed for the landing at gate f.
