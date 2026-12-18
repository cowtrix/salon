---
task: 20261219-0302-reviewed
address: SAL-TK-588
workflow: reviewed
steps: SAL-PL-53a
stopped: reviewed
started: 2026-12-18T16:02:19Z
ended: 2026-12-18T16:16:03Z
branch: sal/tk-588
base: dbf4ed39252c7b9dd0f235f55b831886650b52ab
tokens: 230922
by-model: claude-opus-5-5=32775, claude-sonnet-5-5=165372
budget: 0
---

# Task 20261219-0302-reviewed

## Task

> Give a task of an approved plan an expected cost, in weighted tokens, fixed when the task starts and recorded in its log. This step only records and shows the figure. It does not warn, stop or tell the owner: later steps of the plan do that.
>
> The rule, which goes in `src/Salon.Core/` next to `PlanBudget` (`src/Salon.Core/PlanBudget.cs`), as a pure function of a `PlanDocument`, the step addresses the task builds, and the `PlanBudget` / `SizeFigure`s worked out from the plans and the `PastTask`s:
> - A whole step: the `SizeFigure.Tokens` of its size (`PlanBudget.Of(size)`). This is the size's figure alone, without `OwnerShare`. You need the figures even where `PlanBudget.Refusal` is set, and `Sizes` is filled in that case too.
> - A part, or several parts, of one split step (a step whose `Of` names its parent): the parent step's figure, counted once no matter how many of its parts the task builds.
> - Several steps: the figures summed, with each split step counted once as above.
> - No expected cost (null) where any step the task builds has no figure (`FigureRule.None`), or where the task builds no step. A mend (`options.Mend`, or `plan.Mend`/`plan.Fix` in `Driver`) builds no step.
> - A `--builds` task (`options.Builds`, a plan that is not approved) has no expected cost.
>
> Recording it: in `src/Salon.Engine/Driver.cs`, at the start of a task (the `plan` from `PlanTasks.ForStart` at line ~280, and `new TaskStarted` at line ~461), work the expected cost out for a task of an approved plan with `PlanPricing.Read(_repo)` (`src/Salon.Engine/PlanPricing.cs`) for the past tasks. Take the sizes of the steps from the plan's document as the task's base commit (`head`) has it, read with `_repo.ReadFileAt(head, <document path>)` and `PlanDocument.Read`. Do not take them from the main checkout's copy in `PlanPricing.Plans`, because that copy may lag behind the plan's branch. `PlanPricing.Plans` still supplies the other plans, which say what size the steps of past tasks carried. Add a nullable property to `TaskStarted` (`src/Salon.Core/Events.cs`), such as `long? ExpectedCost`, written only when it is not null (`JsonIgnore WhenWritingNull`, as the properties beside it are). If reading pricing fails (`SalonSetupException`, IO), record no expected cost and do not refuse the start. A log with no such record has no expected cost. Nothing recomputes the figure later, so a later change to the past tasks or to a step's size leaves the recorded figure as it is. A review that fails inside the task, and a retry, are the same task and keep the one figure. `salon task --steps` starting a step again makes a new task, which gets a figure of its own.
>
> Carry it: `TaskState` folds `TaskStarted.ExpectedCost`. `TaskView` (`src/Salon.Core/TaskView.cs`) carries the expected cost and how much the task's weighted tokens are past it (`WeightedTokens - ExpectedCost` when that is above zero, otherwise null). Use the weighted figure that `TaskView`/`Planner.OverBudget` already use for the budget. Change nothing on the page, in `Planner.OverBudget`, in `BudgetExceeded` or in the owner's news.
>
> Docs: update `docs/salon/concepts/SAL-CN-13-plan-budget.md` with the task's expected cost and its rules for a part, several steps, no figure and a revision. Those rules are: a mend after a merged task or a sent-back landing builds no step and has no expected cost, because the plan's log does not tie a mend to one task; a failed review and a retry count against the task's one figure; a task that splits its step while it runs keeps the figure it started with. Write in the concept's existing style.
>
> Tests: first-tier tests on the simulated repository (look at the existing driver/plan-task tests under `tests/` for how they set up a plan with committed past tasks). Start plan tasks and assert the `ExpectedCost` recorded in `TaskStarted` for: a sized step (it equals that size's figure); a part of a split step (the whole parent's figure, once, also when two parts are built); several steps (the sum); a step whose size has no figure (null); a mend (null). Add one more test: a log whose `TaskStarted` has no `ExpectedCost` reads back as no expected cost in `TaskView`. Unit-test the Core rule directly too.
>
> Done when: the build passes, all tests pass, the new tests fail without the change, and SAL-CN-13 states the rules.
>
> The step's line, as the user approved it: **Expected cost fixed at task start.** `Salon.Core` defines a task's expected cost from the plan's document, the steps the task builds and the past tasks, using the figures of `PlanBudget`: the step's size figure; the whole step's figure, once, for any parts of one split step; the sum for several steps; none where any built step has no figure, and none for a task that builds no step, such as a mend. The driver in `src/Salon.Engine/` works the expected cost out with `PlanPricing` when a task of an approved plan starts, reading the sizes from the plan's document as the task's base has it, and records it in `TaskStarted`. `TaskState` and `TaskView` carry the expected cost, and `TaskView` says by how much the task's weighted tokens are past it, or nothing. A log without the record has no expected cost, and a later change of past tasks or of the step's size does not move a recorded one. Update SAL-CN-13 with the rules under "The author's choices" for a part, several steps, no figure and a revision. First-tier tests on the simulated repository start plan tasks and check the recorded figure for a sized step, a part, a step with no figure and a mend.
>
> This is step SAL-PL-53a of the plan in docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-53a` is built. A task of an approved plan now gets an expected cost in weighted tokens when it starts, recorded in its log. The build passes, and the test classes I selected pass (232 tests). I didn't run the whole suite.  **What changed** - **The rule:** `PlanBudget.ExpectedCost` adds up the size figures of the steps the task builds, without the owner's share. Parts of a split step count as the whole step, once. It gives nothing if the task builds no step or any step has no figure. - **Recording:** `Driver` reads step sizes from the plan's document at the task's base commit, including choices the plan's owner added at gates, and records `TaskStarted.ExpectedCost`. If past tasks can't be read, the task still starts, with no figure. - **Showing it:** `TaskState` carries the figure. `TaskView` has `ExpectedCost` and `PastExpectedCost`, the amount over it. Nothing on the page, in the budget stop or in the owner's news changed. - **Docs:** `SAL-CN-13` has a new section with the rules. - **Tests:** the new ones are in `PlanExpectedCostTests.cs`, `PlanBudgetTests.cs` and `TaskViewTests.cs`. - **Plan:** `SAL-PL-53a` is ticked.  **One ordering detail:** the figure is worked out before the driver locks the new task's folder. With the lock held, the simulated repository fails to read that folder, and every figure silently came out empty. Real git shouldn't be affected. A later step that reads past tasks while a task is running would hit the same failure in tests.  **Not verified** - Nothing was run against real git, and I ran no process-tier tests. - I didn't run the new tests against the old code. They use members that didn't exist before, so they wouldn't compile there. | 165372 | 8e44f3b9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Pricing read fails in the simulation while a lock is held   Driver.cs works the expected cost out before TaskLock.Take. The comment says this is because the simulated repository cannot read a task folder while the new task's lock is held. In that case PlanPricing.Read quietly returns no past tasks. Other running tasks hold locks too, so tests in later steps that read pricing while a task runs (SAL-PL-53c, the owner told at the server's next look) may get empty figures without any sign. The simulation's UncommittedPaths could be made to skip held lock files the way git does. This change does not need to do that. - unverified: New tests not run against the old code   The new tests use ExpectedCost members, which the old code does not have, so they cannot compile there. Each test still separates the cases: the base-commit test expects 100 where the main checkout says large (300), the split-step rows expect 300 rather than 600, and the mend test checks that a mend that did start records null. Nothing was run against real git or in the process tier. | 65550 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,644 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 17, `test` 8, `build` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 3, `search_files` 1, `test` 1, 2 refused

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: Pricing read fails in the simulation while a lock is held   Driver.cs works the expected cost out before TaskLock.Take. The comment says this is because the simulated repository cannot read a task folder while the new task's lock is held. In that case PlanPricing.Read quietly returns no past tasks. Other running tasks hold locks too, so tests in later steps that read pricing while a task runs (SAL-PL-53c, the owner told at the server's next look) may get empty figures without any sign. The simulation's UncommittedPaths could be made to skip held lock files the way git does. This change does not need to do that. - unverified: New tests not run against the old code   The new tests use ExpectedCost members, which the old code does not have, so they cannot compile there. Each test still separates the cases: the base-commit test expects 100 where the main checkout says large (300), the split-step rows expect 300 rather than 600, and the mend test checks that a mend that did start records null. Nothing was run against real git or in the process tier."

Said by agents, in their own words:

- implement attempt 1:
  > SimulatedRepository.UncommittedPaths opens every file, so it throws IOException while a driver holds a task.lock; git would not. PlanPricing.Read called mid-start failed, was caught, and every figure read null: about six test runs to find. The simulation skipping files it cannot open, or task.lock as git sees it, would have spared this.

## Files reported changed

- `docs/salon/concepts/SAL-CN-13-plan-budget.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/PlanBudget.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `tests/Salon.Core.Tests/PlanBudgetTests.cs`
- `tests/Salon.Core.Tests/TaskViewTests.cs`
- `tests/Salon.Engine.Tests/PlanExpectedCostTests.cs`
