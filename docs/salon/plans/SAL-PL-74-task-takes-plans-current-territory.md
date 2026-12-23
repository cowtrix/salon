# Task driver: a continued task takes up its plan's current territory, and records it

On 2026-12-23 the fault was put to the person: a task of a plan keeps the territory it started with, even after the person approves a change to the plan that changes the territory. SAL-PL-70 change 1 added `src/Salon.Core/PlanDoing.cs` and SAL-PL-68 change 2 added `src/Salon.Core/Conversation.cs`, so that SAL-TK-745 and SAL-TK-748 could be retried; the retry was refused with "This path is outside where the step may write, or protected." and the person had to decline both tasks. This plan makes a retry or resume run under the plan's territory as it stands, and records the territory in the task's log.

Display title: Task takes plan's current territory

Territory: src/Salon.Core/Events.cs, src/Salon.Core/TaskState.cs, src/Salon.Engine/Driver.cs, tests/**, docs/salon/concepts/SAL-CN-8-plan-step.md, docs/salon/plans/SAL-PL-74-task-takes-plans-current-territory.md

## What is there already

- `Driver.StartAsync` (`src/Salon.Engine/Driver.cs`, line 331) builds the task's workflow with `workflow.WithinTerritory(plan?.State.Territory)` and records `Territory = plan?.State.Territory` on `TaskStarted` (line 482). `TaskState` (`src/Salon.Core/TaskState.cs`, line 355) folds `TaskStarted.Territory` into `State.Territory`; nothing else sets it.
- `Driver.Open` (line 1212) continues a task with `state.Specialist is null ? workflow.WithinTerritory(state.Territory) : workflow`, so a retry or resume uses the task's own territory. The comment at line 1202 says models are pinned at start on purpose; that rule is for models and stays.
- Writes are judged against `State.Territory` in `Driver.cs` (lines 1456, 3541). `PromptBuilder` (lines 130, 201), `TaskView` (lines 431, 729) and `ToolAccount` (line 87) read `state.Territory` for what the step is told, what the page shows and what a tool may write.
- `PlanChanges.Approve` (`src/Salon.Engine/PlanChanges.cs`, line 152) appends `ChangeApproved` with the new `Territory` to the plan's log only (`PlanLog`). No task's log hears of it.
- `docs/salon/concepts/SAL-CN-8-plan-step.md`, lines 36 to 42, says "A task keeps the territory as it was when it started", and that a task a Specialist delegated is the exception: the plan's territory only narrows its steps' scopes, with the Specialist's grant. `DelegatedWork` and `Driver.Delegation` read the plan's territory for such a task.
- `TaskEvent` types are in `src/Salon.Core/Events.cs`; an event a build does not know is a fault when the log is read. SAL-PL-69b (not started) adds a `passable` mark an event may set to be skipped by an older build; without the mark an unknown type is still refused.

## Decided

- **Choice 44 of SAL-TK-758: When a task takes up the plan's territory.** Option a (cowtrix, 2026-12-23): "On every continue (retry or resume), and nothing under way changes." A change approved while an attempt runs does not touch that attempt. The person added: "each attempt's permissions will be recorded as a new kind of event. SAL-PL-69 lets older builds skip events they don't know, but only if they're marked as safe to skip. This one mustn't be, because an older build would then enforce the wrong permissions without saying so."
- **Choice 45 of SAL-TK-758: Narrowing.** Option a (cowtrix, 2026-12-23): "Yes: a continued task always runs under the plan's current territory, wider or narrower."
- **Choice 46 of SAL-TK-758: Order against SAL-PL-73b.** Option a (cowtrix, 2026-12-23): "73b has not started: put this plan's code step before it; you arrange 73b to wait on this plan's step." The person added: "the planner couldn't find SAL-PL-69d because it isn't on main yet. It has been built, and it changes two other small parts of Driver.cs, so there's no need to wait for it."
- **Choice 47 of SAL-TK-758: What an owner is told.** Option b (cowtrix, 2026-12-23): "Owner told nothing new; the advice is already right after the fix." No text of `src/Salon.Core/Texts` changes.

## The author's choices

- **One step of code, then a gate.** The event, its fold and the driver's read are one change that no part of can be tried without the others, and the tests need all three. `SAL-PL-74a` does it; `SAL-PL-74b` is the gate.
- **The event is a new type that is not passable.** `TerritoryTaken` is defined in `src/Salon.Core/Events.cs` and does not set the passable mark of SAL-PL-69b, whether or not that step has landed: a build that does not know it must refuse the log. It carries the territory the task continues under and the territory it had. It is appended in `Driver.Open` before the first attempt of the continue, so that every `StepStarted` after it ran under that territory; `TaskState` folds it into `State.Territory`, so every reader of `State.Territory` (lines named above) judges an attempt, a review and a gate against the territory of the latest continue.
- **Appended only where the territory differs.** A continue whose plan territory equals the task's records nothing, so logs of plans whose territory never changed stay as they are. An old log with no such event reads as the start's territory.
- **Which tasks.** A task with a plan address and no Specialist. A delegated task keeps the rule in SAL-CN-8: the plan's territory only narrows, and `Driver.Delegation` reads the plan's current territory already. A task of no plan is untouched.
- **A plan whose territory cannot be read.** Where the plan's log or document is not there, the continue keeps the task's own territory and says nothing new, as it does today.
- **A path already written and now outside.** The task is not rolled back. It meets the refusal at its next write check and at review, as any change outside the territory does, and the owner is told in the refusal (choice 45).
- **No change to `PlanChanges.Approve`.** The approval writes to the plan's log only, so no lock of a task is taken from the plan's side (choice 44, option a).
- **The owner's advice stays.** Choice 47 settled that.

## Open

- Where the driver reads the plan's current state. `Driver.StartAsync` gets `plan` from `PlanTasks`; `SAL-PL-74a` finds the call a continue should use for a plan the task names in `State.Plan`, reusing it, and says in its last message which. It is a fact about the code, not a decision.
- Whether SAL-PL-69b has landed when `SAL-PL-74a` starts. Both change `src/Salon.Core/Events.cs`. `SAL-PL-74a` does not wait on it, as the person chose; the step that runs second merges onto the other.

## Steps

- [ ] [[a]] {large} **Continue takes the plan's current territory.** Defines `TerritoryTaken` in `src/Salon.Core/Events.cs` (the new territory and the previous one) and does not mark it passable; its doc comment says why. `TaskState` in `src/Salon.Core/TaskState.cs` folds it into `Territory`. In `Driver.Open` in `src/Salon.Engine/Driver.cs`, for a task with `state.Plan` and no `state.Specialist`, the plan's territory is read as it stands, and where it differs from `state.Territory` the event is appended before `Work` is built and the workflow is bound with `WithinTerritory` of the plan's territory. The comment at line 1202 is kept and says it is for models only. It updates `docs/salon/concepts/SAL-CN-8-plan-step.md`, lines 36 to 42, in this same change: a task takes the plan's territory as it stands each time it is continued, and records it in its log; a change approved while an attempt runs applies from the next continue; the delegated task exception is unchanged. Tests in `tests/Salon.Engine.Tests/`, copying the existing driver tests on the simulated repository and the fake provider that continue an escalated task: a task whose step's write is refused escalates; after the plan's log holds a `ChangeApproved` that adds the path, a retry writes it and the step passes; a narrowed territory refuses a path the task could write before; a continue with an unchanged territory appends no `TerritoryTaken`; a change approved while an attempt runs does not alter that attempt's write checks; a delegated task's authority does not change; a log without the event reads as the start's territory; and a log with the event is refused with a problem by a reader that does not know it (through `EventStore`, as the tests of an unknown type do). The fault a test is to catch is a retried task refused a path the person approved.
- [ ] [[b]] {after a; gate} **Retry runs under the plan's current territory.** A retry or resume of a task of a plan runs under the plan's territory as the latest approved change left it, wider or narrower, and the task's log records the territory of each continue.
  - Read: account of SAL-PL-74a
  - Read: `docs/salon/concepts/SAL-CN-8-plan-step.md`, "Tasks of a plan"
