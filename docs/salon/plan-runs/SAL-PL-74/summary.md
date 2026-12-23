---
plan: SAL-PL-74
outcome: finished
approved: 2026-12-23T12:17:50Z
ended: 2026-12-23T13:32:07Z
branch: sal/pl-74
into: main
base: e08090f476fdd49e2edb7be07bea7dec160fe29c
tokens: 483763
budget: 497586
---

# Plan SAL-PL-74

Finished: its last gate, b, landed in main.

## Steps

- **a** **Driver takes the plan's territory.** Defines `TerritoryTaken` in `src/Salon.Core/Events.cs` (the new territory and the previous one) and does not mark it passable; its doc comment says why. `TaskState` in `src/Salon.Core/TaskState.cs` folds it into `Territory`. In `Driver.Open` in `src/Salon.Engine/Driver.cs`, for a task with `state.Plan`, the plan's territory is read as it stands, and where it differs from `state.Territory` the event is appended before `Work` is built; for a task with no `state.Specialist` the workflow is bound with `WithinTerritory` of the plan's territory, and for a delegated task the folded `State.Territory` reaches `Driver.Delegation` at its existing calls. The comment at line 1202 is kept and says it is for models only. `StepExplanation.Writes` in `src/Salon.Core/StepExplanation.cs` reads the territory of each attempt from the last `TerritoryTaken` before that attempt's start, else from `TaskStarted`, and cites that event as the fact's source. The same change updates the table under "Where each fact comes from" in `docs/salon/manual/architecture.md`, adding `TerritoryTaken` as the record of the territory a continue ran under, and updates `docs/salon/concepts/SAL-CN-8-plan-step.md`, lines 36 to 42: a task takes the plan's territory as it stands each time it is continued, a delegated task too (still narrowed by the Specialist's grant), and records it in its log; a change approved while an attempt runs applies from the next continue. Tests in `tests/Salon.Engine.Tests/`, copying the existing driver tests on the simulated repository and the fake provider that continue an escalated task: a task whose step's write is refused escalates; after the plan's log holds a `ChangeApproved` that adds the path, a retry writes it and the step passes; a narrowed territory refuses a path the task could write before; a continue with an unchanged territory appends no `TerritoryTaken`; a change approved while an attempt runs does not alter that attempt's write checks; a delegated task's continue takes a narrowed territory into its bounds; `salon explain` of a step of a retried task reports the territory of the continue it ran under and cites `TerritoryTaken`; a log without the event reads as the start's territory; and a log with the event is refused with a problem by a reader that does not know it (through `EventStore`, as the tests of an unknown type do). The fault a test is to catch is a retried task refused a path the person approved.
  Size: large. SAL-TK-763 (375,505 weighted tokens): merged.
- **a.1** Driver takes the plan's territory: TerritoryTaken, its fold, Driver.Open, StepExplanation.Writes and the two docs
  Done, and by no task of the plan.
- **a.2** Tests of a change approved during an attempt, a delegated task's narrowed bounds, salon explain citing TerritoryTaken, and the older-reader refusal
  Done, and by no task of the plan.
- **b** **Retry under current territory landed.** A retry or resume of a task of a plan runs under the plan's territory as the latest approved change left it, wider or narrower, and the task's log records the territory of each continue.
  Landed 2026-12-23T13:32:07Z.

## Landings

- 2026-12-23T13:31:34Z gate b: choice c answered by cowtrix: option a, "Keep as built: every action on a task uses the current territory"
- 2026-12-23T13:32:04Z gate b: approved by cowtrix.
- 2026-12-23T13:32:07Z gate b: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

483,763 of 497,586 weighted tokens used: 375,505 by its tasks, 108,258 by its owner's turns.
- Approved with 497,586 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-763: refused 5, waited 1, review finding 1.
