---
plan: SAL-PL-1
outcome: finished
approved: 2026-11-30T12:50:16Z
ended: 2026-11-30T15:43:47Z
branch: sal/pl-1
into: main
base: 322c22054928e866e1f6b6ffd7518ede2ab2e63a
tokens: 1219807
budget: 4000000
---

# Plan SAL-PL-1

Finished: its last gate, e, landed in main.

## Steps

- **a** `Salon.Core` has a `PlanView`: a plan's address, title and whether it runs, has finished or was declined, and its steps, each with its letter, text, marks, the task ids that cover it and a state (done, running, ready, waiting, at a gate, dropped), made by a pure function from a `PlanDocument` and a `PlanState`, with tests for each state.
  SAL-TK-86: merged.
- **b** `ITaskFeed` has `Plans`, the `PlanView` of each approved plan of each repository, naming its repository; the machine's feed in `Salon.Host` reads them from each repository's plan logs and the plan's document on the plan's branch, the mock and test feeds give none, and a test reads one from a real repository.
  SAL-TK-87: merged.
- **c** `WorldView.Of` takes plans too: `NodeKind` has `Plan` and `PlanStep`, a plan is a node under its repository's Desk with a node for each step in its state, and a task of the plan is beneath the first step it covers; a world given no plan is mapped as before, the plane does not fail on one with a plan, and tests cover each.
  SAL-TK-88: merged.
- **d** The pages give the feed's plans to `WorldView.Of`, and the list (`World/Outline.razor`) draws a plan and its steps with their states and the tasks beneath them, with a test of the rendered list.
  SAL-TK-90: merged.
- **e** The plan in the world lands.
  Landed 2026-11-30T15:43:47Z.

## Mends

- SAL-TK-89: merged.
- SAL-TK-91: merged.
- SAL-TK-92: merged.

## Landings

- 2026-11-30T14:27:30Z gate e: sent back by cowtrix: Three things before this lands. 1: a step that comes after another plan's step always shows as waiting, because the feed gives PlanView.Of nothing for what is met outside the plan; show it as salon plan show would. 2: a plan the feed cannot read is dropped from the page with only a debug log; log it as a warning. 3: Outline.razor uses the classes 'ended' and 'letter' but no stylesheet defines them; style them, and rename the helper Plans_Read while there.
- 2026-11-30T15:43:45Z gate e: approved by cowtrix.
- 2026-11-30T15:43:47Z gate e: landed.

## Escalations

- The check `build` failed on the plan's branch at 384397fcdaf0, after task `20261130-2354-reviewed` was merged into it. No step of the plan starts while that stands. If a change to the plan's files would mend it, call `mend` with what the mend's task is to be told. You may do that only so often.
  It went as far as the user.
  The plan's owner ended its turn with nothing done about it and nothing said of it, so it went up by itself.
  The Desk passed it up, saying: "Build broke when steps b and c merged: both defined RepositoryPlan(Repository, PlanView) (Core and UI). Mend SAL-TK-89 deleted the UI copy, passed review and merged; nothing more to do unless the branch check fails again. Cause is the plan's shape: b and c are both 'after a' and share a type."

## Budget

1,219,807 of 4,000,000 tokens used: 1,061,294 by its tasks, 158,513 by its owner's turns.
- Approved with 4,000,000 by cowtrix.

## Friction

- The check 'build' failed on the plan's branch after the merge of SAL-TK-87.
- The landing at gate e was sent back.
- The check 'process' failed for the landing at gate e.
