---
plan: SAL-PL-27
outcome: finished
approved: 2026-12-11T13:05:15Z
ended: 2026-12-12T00:38:37Z
branch: sal/pl-27
into: main
base: 0bbdc27ca2ce32f97132ce8ef9007cc73d0628b7
tokens: 370164
budget: 797270
---

# Plan SAL-PL-27

Finished: its last gate, c, landed in main.

## Steps

- **a** **A new part that is taken is renumbered.** Where a part that the task added is not in the branch's document as written, and its number is taken there by a different part, `TaskPlanChanges` in `src/Salon.Core/TaskPlanChanges.cs` writes the task's part under the next number free in the branch's document. An `after` of the task's document that names the old number names the new one. A part that is ticked on both sides, or that is changed on both sides, still escalates. A test on `SimulatedTestRepo` in the first tier gives two tasks that each split a part of one step, from one commit, into new parts of one number, and both merge without escalating.
  Size: small. SAL-TK-328 (274,928 weighted tokens): merged.
- **b** **The concept says so.** `docs/salon/concepts/SAL-CN-8-plan-step.md` says that a part's number may change when it is merged, where another task has taken that number.
  Size: small. SAL-TK-333 (46,942 weighted tokens): merged.
- **c** **Land the renumbering.** The plan's branch builds and passes its tests. The person reads the test of SAL-PL-27a.
  Landed 2026-12-12T00:38:37Z.

## Landings

- 2026-12-12T00:28:14Z gate c: approved by cowtrix.
- 2026-12-12T00:38:37Z gate c: landed.

## Carried after taking in

- 2026-12-11T13:46:15Z checks at f16b19a176fd. No check was run there. Carried: 'build' passed at da9a5189bba7 (3 paths changed since); 'test' passed at da9a5189bba7 (3 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

370,164 of 797,270 weighted tokens used: 321,870 by its tasks, 48,294 by its owner's turns.
- Approved with 797,270 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-328: review finding 1.
- SAL-TK-333: review finding 1.
