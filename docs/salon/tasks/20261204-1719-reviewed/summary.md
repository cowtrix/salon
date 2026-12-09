---
task: 20261204-1719-reviewed
address: SAL-TK-181
workflow: reviewed
steps: SAL-PL-15a.2
stopped: escalated
started: 2026-12-04T06:19:08Z
ended: 2026-12-04T06:25:19Z
branch: sal/tk-181
base: d0523fa6da57ef5c1c6b3ccae23800807b07c0a4
tokens: 74717
budget: 0
---

# Task 20261204-1719-reviewed

## Task

> Documentation only: change `docs/salon/design.md` so that sections 8 and 14 say that salon writes `## Friction` in every task summary and what it counts. Change no code and no other document. This is part a.2 of step a of `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md`; part a.1, the code, is already merged into the branch you start from.
>
> Read first, and say nothing they do not bear out: `src/Salon.Core/Friction.cs` (the kinds, the thresholds and exactly what each counts), `FrictionLine` and the `## Friction` section in `src/Salon.Engine/SummaryWriter.cs` (the lines, what is quoted and cut, failed tests named through the check's report reader), and the plan's "What salon counts" and "The author's choices". Where the plan's wording and the code differ, say what the code does, and name the difference in your closing account.
>
> Where:
> - Section 8, "Task summary": the body of the summary holds `## Friction`, one line an item over the part of the log the summary covers, or "None the log has."; items are worked out from the log by salon with no agent; free text from the log stands only as quotation, which the section already requires.
> - Section 14, "Friction" (it now says each task summary gets a short section on what the process got in the way of, what it missed and what had to be worked around, reviewed when a plan closes): bring it into line with what is now so. Salon writes the section, and counts these kinds: refused, broke off, repeated, went round, nothing new, passed unchanged, waited, stopped, review finding, with the thresholds as constants in code. Keep it short, in the document's manner, and dated as its other decisions are where that fits. What salon cannot tell from the log is not counted; in particular the harness's own refusals are not.
>
> Claim nothing that later steps of the plan have yet to build: agents reporting friction, a list across tasks, friction in the plan summary, the Desk and the page. Do not edit `docs/salon/plans/desk_and_dogfooding_plan.md`. Tick a.2 in the plan's document with `plan_step`.
>
> Done when both sections agree with each other and with the code.
>
> The part's line: sections 8 and 14 of `docs/salon/design.md` say that salon writes `## Friction` in every task summary and what it counts.
>
> This is part SAL-PL-15a.2 of step SAL-PL-15a of the plan in docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md. The step's line, as the user approved it: **Salon counts friction.** SAL-PL-15a defines, in a new `src/Salon.Core/Friction.cs`, the friction item and a pure function from a task's log and workflow to its items, for every kind under "What salon counts" (`refused` from `ToolCallRefused`); `SummaryWriter` writes `## Friction` in every task summary, one line an item over the part `Process` covers, or "None the log has.", naming failed tests of `passed unchanged` through the check's report reader; sections 8 and 14 of `docs/salon/design.md` say so; tests in `Salon.Core.Tests` cover each kind and the log just short of each threshold, and in `Salon.Engine.Tests` the section.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: claude exited with code 1. You've hit your 5-hour limit · resets 5:20pm (Australia/Sydney) | 24241 |  |
| implement | 2 | claude-sonnet-5-5 | failed: scope violation: docs/salon/design.md | 50476 |  |

## Tool calls

- implement attempt 2: `plan_step` 1

## Scope violations

- implement attempt 2: `docs/salon/design.md`

## Escalations

- implement: No loop to retry
- implement: No loop to retry

## What the human did

- after implement escalated, had implement run again: The last attempt ended because the provider's 5-hour usage limit was reached, not because of anything in the work. It changed no files. Do the task as briefed.
- declined the task: SAL-PL-15a.2 changes only docs/salon/design.md, which the reviewed workflow's author may not write. A docs task takes the part instead.

## Files reported changed

- `docs/salon/design.md`
