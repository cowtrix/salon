---
task: 20261219-0319-reviewed
address: SAL-TK-591
workflow: reviewed
steps: SAL-PL-53b
stopped: reviewed
started: 2026-12-18T16:19:12Z
ended: 2026-12-18T16:37:31Z
branch: sal/tk-591
base: 0644bf0a4b473af417a2674e04844d17a34ff8a2
tokens: 291163
by-model: claude-opus-5-5=54515, claude-sonnet-5-5=182133
budget: 0
---

# Task 20261219-0319-reviewed

## Task

> Add a second budget bound for a task of an approved plan: its step's. Step SAL-PL-53a has already merged `long? ExpectedCost` into `TaskStarted` (`src/Salon.Core/Events.cs`), `TaskState` (`src/Salon.Core/TaskState.cs`) and `TaskView` (`src/Salon.Core/TaskView.cs`, with `PastExpectedCost`). A task with an expected cost now also stops at twice that figure, and the person alone extends that stop. A task with no expected cost (null) behaves exactly as today.
>
> The two bounds:
> - The `salon.json` budget is `TaskState.Budget` (from `TaskStarted.Budget`, which may be 0 for none). It is unchanged.
> - The step's bound is `2 * ExpectedCost`, plus every `BudgetRaised` added to it. Keep it in `TaskState`, for example as `StepBound`.
> - `Planner.OverBudget` (`src/Salon.Core/Planner.cs:105`) stops before an agent step once the weighted tokens reach either bound. Where both are reached, the stop is the step's.
> - `BudgetExceeded` (Events.cs:691) gains a field saying the stop is the step's (e.g. `bool Step`, or `long? Estimate`, written only when set). Its `Used`/`Budget` are then the step's bound.
> - `BudgetRaised` adds only to the bound the task stopped at: record which bound, or fold it by the stop that preceded it. Raising a step stop never gives a task with no `salon.json` budget one, and raising a `salon.json` stop never moves the step's bound.
> - Old logs fold as before.
>
> Readers:
> - `TaskView.Budget` and `BudgetStop` (TaskView.cs:167, ~392, ~576) give the bound that stopped the task. A task that is not stopped gets the lowest bound that is set. Do this so that `salon budget` (`src/Salon.Cli/Program.cs:274`), the toolbar's "Add budget"/"Decline", and the suggested amount (that bound again, or what clears what is used, whichever is more) all work with no change to their logic.
> - `Driver.RaiseBudgetAsync` (`src/Salon.Engine/Driver.cs:910`) checks the bound that stopped the task, and refuses an amount that does not clear what is used against that bound.
> - The limit's and the plan's stops (`LimitUntil`, `PlanStop`) are untouched.
>
> Owner and escalation:
> - `Owner.Escalated` (`src/Salon.Core/Owner.cs:76`) must not count a step stop as an escalation of the plan. It now matches `BudgetStop { Until: null, Plan: null }`, so exclude the step's stop.
> - `OwnerRoom` (`src/Salon.Engine/OwnerRoom.cs:221`) refuses the owner's `add_budget` for a step stop, with a line saying it waits on the person.
> - Check that the Desk (`src/Salon.Core/Desk.cs`) does not pass it up either: it waits on the person from the start. `WaitRule` already counts a budget stop as waiting on the person.
> - A stop at a `salon.json` budget still goes to the owner, as today.
>
> The UI's `Stands.OverBudget` (`src/Salon.UI/Acts.cs:269`) must still match the step's stop, so it reads "Over budget" with "Add"/"Other amount"/"Decline". Change UI files only as far as needed to keep that and to compile. The page's showing of the estimate is a later step; do not add it.
>
> Wording: every place that names why a task stopped says "twice the step's estimate", or words to that effect, for this stop. Those places are `Desk.cs` (~524 and ~863), `src/Salon.Core/Friction.cs`, `src/Salon.Engine/SummaryWriter.cs`, and the command line (`Program.cs`, `src/Salon.Cli/TaskLauncher.cs`). Grep `BudgetExceeded`/`BudgetStop` across `src/` and handle every reader, including `SpecialistEvents.cs`, `SpecialistDispatch.cs`, `PlanCheck.cs`, `EvalCommand.cs`, `Format.cs` and `MockTask.cs`.
>
> Docs:
> - `docs/salon/concepts/SAL-CN-13-plan-budget.md`: the stop at twice the estimate, the two bounds raised apart, the step's stop taking precedence, and the suggested amount.
> - `docs/salon/concepts/SAL-CN-3-escalation.md`: the owner has no `add_budget` for this stop and it is not passed up; it waits on the person.
> - `docs/salon/manual/commands.md`: `salon budget` raises the bound the task stopped at, including the step's.
>
> Tests: first-tier tests on the simulated repository. Each must fail without the change:
> - a task with an expected cost that runs an agent step past twice the estimate;
> - an addition that leaves the task unable to go on (wrong bound raised, or refused when it clears what is used, or accepted when it does not);
> - an owner whose `add_budget` extends the step's stop, or a step stop counted by `Owner.Escalated`.
>
> Also cover:
> - a `salon.json` stop raised by the owner leaving the step's bound where it was;
> - both bounds reached giving the step's stop;
> - a task with no expected cost behaving as before.
>
> Done when: the build passes, all tests pass, and the three docs are updated.
>
> The step's line, as the user approved it: **Budget stop at twice the estimate.** A task with an expected cost stops before its next agent step once its weighted tokens reach twice the expected cost, plus what has since been added to that bound. `BudgetExceeded` records that the stop is the step's, and where the `salon.json` budget is reached too the stop is the step's. `BudgetRaised` adds only to the bound the task stopped at, and gives no `salon.json` budget to a task that had none. `TaskView.Budget` and `BudgetStop` give the bound that stopped the task, or else the lowest bound set, so `salon budget`, the toolbar's "Add budget" and "Decline" and the suggested amounts work unchanged; `Driver.RaiseBudgetAsync` refuses an amount that does not clear what is used. The plan's owner is refused `add_budget` for the step's stop, and the stop is no escalation of the plan (`Owner.Escalated`). Every place that names why a task stopped (`Desk`, `Friction`, `SummaryWriter`, the command line) says twice the step's estimate. The plan's and the limit's stops are as before. Update SAL-CN-13, SAL-CN-3 (no `add_budget` and no passing up for this stop) and `docs/salon/manual/commands.md` for `salon budget`. First-tier tests catch: a task that runs on past twice the estimate; an addition that does not let the task go on; an owner that extends the step's stop.
>
> This is step SAL-PL-53b of the plan in docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task with an expected cost now stops at twice that figure, and only the person can extend that stop. The build passes, the test classes I ran pass, and `SAL-PL-53b` is ticked. I didn't run the whole suite; salon's checks will.  **What changed** - **The two bounds:** `TaskState` keeps the step's bound apart from the `salon.json` budget. `BudgetExceeded` marks a step stop with `Step`, and `BudgetRaised` adds only to the bound the task stopped at. Old logs fold as before. - **What you see:** `TaskView.Budget` gives the bound that stopped the task, or else the lowest one set. `salon budget` and the toolbar work through it, and no UI file needed changing. - **Owner:** `add_budget` is refused for a step stop, and the stop is not an escalation of the plan. - **Wording:** the Desk, friction, task summary, specialist task list and command line now say "twice its step's estimate" for this stop. - **Docs:** `SAL-CN-13`, `SAL-CN-3` and `manual/commands.md` are updated.  **Choices the task didn't cover** - **Late owner additions:** the owner may ask to add to a `salon.json` stop, and the task may reach the step stop before the server acts on it. The server now drops that request, so the owner can't extend the step's bound that way. - **Expected cost of 0:** this sets no step bound, the same way a budget of 0 means none.  **Tests:** the new ones are in `PlanExpectedCostTests` and `PlanBudgetTests`. They cover stopping past twice the estimate, refused and accepted additions, both bounds reached, raising each bound apart, the owner's refusal and the late addition. Existing `TaskBudgetTests` cover a task with no expected cost.  **Not verified:** I didn't look at the toolbar on a step stop, because no mock scene has one. I also didn't run the process-tier tests. | 182133 | 1918ba4b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Owner's add_budget tool text does not name the step stop   The template `owner-tool-add-budget` (picked in `src/Salon.Core/Owner.cs:364`) still describes the tool for any budget stop of the task's own. `OwnerRoom` refuses it for a step stop with a clear line, and `SAL-PL-53c` will tell the owner of the stop. Still, a sentence in the tool's text would spare the owner a refused call. - follow-up: Owner-raised salon.json stop tested only through the person   The task asked for a test of a `salon.json` stop raised by the owner that leaves the step's bound where it was. `Where_both_bounds_are_reached_the_stop_is_the_steps_and_each_is_added_to_apart` raises the `salon.json` stop through `Driver.RaiseBudgetAsync` as the person. The owner's addition reaches that same call by `PlanRunner` → `AddBudgetAsync`, and `BudgetRaised` folds the same way whoever made it, so the behaviour is covered. Only the owner's path to it is untested. | 109030 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,648 tests passed

## Tool calls

- implement attempt 1: `search_files` 18, `read_file` 38, `list_files` 1, `build` 2, `test` 3, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 7, `search_files` 4, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Owner's add_budget tool text does not name the step stop   The template `owner-tool-add-budget` (picked in `src/Salon.Core/Owner.cs:364`) still describes the tool for any budget stop of the task's own. `OwnerRoom` refuses it for a step stop with a clear line, and `SAL-PL-53c` will tell the owner of the stop. Still, a sentence in the tool's text would spare the owner a refused call. - follow-up: Owner-raised salon.json stop tested only through the person   The task asked for a test of a `salon.json` stop raised by the owner that leaves the step's bound where it was. `Where_both_bounds_are_reached_the_stop_is_the_steps_and_each_is_added_to_apart` raises the `salon.json` stop through `Driver.RaiseBudgetAsync` as the person. The owner's addition reaches that same call by `PlanRunner` → `AddBudgetAsync`, and `BudgetRaised` folds the same way whoever made it, so the behaviour is covered. Only the owner's path to it is untested."

## Files reported changed

- `docs/salon/concepts/SAL-CN-13-plan-budget.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/commands.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/SpecialistDispatch.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanExpectedCostTests.cs`
