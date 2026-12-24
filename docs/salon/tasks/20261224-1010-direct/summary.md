---
task: 20261224-1010-direct
address: SAL-TK-790
workflow: direct
stopped: escalated
started: 2026-12-23T23:10:49Z
ended: 2026-12-23T23:15:04Z
branch: sal/tk-790
base: 10ef5a8567dbafee4d627941b3859e668540ffba
tokens: 18766
by-model: claude-sonnet-5-5=18766
budget: 0
---

# Task 20261224-1010-direct

## Task

> Correct two passages of SAL-CN-7 (`docs/salon/concepts/SAL-CN-7-plan.md`). Change nothing else.
>
> 1. The rules for a wait written only in words and for `SharedFile` are described as never applying to an approved plan. Since SAL-TK-787 they also hold the steps that a change to an approved plan adds or rewrites; the plan's other steps are still not held to either. Say so where each rule is described. The behaviour is `TogetherAdded` in `src/Salon.Core/PlanChoices.cs`.
> 2. "A plan with no icon is shown as before" does not say how it is shown. Say that it is shown by its title alone.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: The only file to change is docs/salon/concepts/SAL-CN-7-plan.md. This step may write only under src/** and tests/**, so the file is outside its write scope. To do the work, the task needs a step that may write docs/salon/concepts/. The two corrections are: (1) where the wait-in-words and SharedFile rules are described, add that they also hold the steps a change to an approved plan adds or rewrites (TogetherAdded in src/Salon.Core/PlanChoices.cs), while the plan's other steps are still not held to either; (2) change "A plan with no icon is shown as before" to say it is shown by its title alone. | 18766 |  |

## Escalations

- implement: Cannot be done as asked: The only file to change is docs/salon/concepts/SAL-CN-7-plan.md. This step may write only under src/** and tests/**, so the file is outside its write scope. To do the work, the task needs a step that may write docs/salon/concepts/. The two corrections are: (1) where the wait-in-words and SharedFile rules are described, add that they also hold the steps a change to an approved plan adds or rewrites (TogetherAdded in src/Salon.Core/PlanChoices.cs), while the plan's other steps are still not held to either; (2) change "A plan with no icon is shown as before" to say it is shown by its title alone.

## What the human did

- declined the task: Started with a workflow that may not write docs; started again with one that may.

## Friction

- stopped: implement attempt 1: escalated: "Cannot be done as asked: The only file to change is docs/salon/concepts/SAL-CN-7-plan.md. This step may write only under src/** and tests/**, so the file is outside its write scope. To do the work, the task needs a step that may write docs/salon/concepts/. The two corrections are: (1) where the wait-in-words and SharedFile rules are described, add that they also hold the steps a change to an approved plan adds or rewrites (TogetherAdded in src/Salon.Core/PlanChoices.cs), while the plan's other steps are still not held to either; (2) change "A plan with no icon is shown as before" to say it is shown by its title alone."
- waited: implement attempt 1: the escalation stood 4 min until it was acted on
