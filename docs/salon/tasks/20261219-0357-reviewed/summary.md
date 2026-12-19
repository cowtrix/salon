---
task: 20261219-0357-reviewed
address: SAL-TK-595
workflow: reviewed
steps: SAL-PL-53c
stopped: reviewed
started: 2026-12-18T16:57:44Z
ended: 2026-12-18T17:16:09Z
branch: sal/tk-595
base: b0f9551b3f6b13e4c54465ec4990e9ba88c26c13
tokens: 171464
by-model: claude-opus-5-5=29904, claude-sonnet-5-5=111656
budget: 0
---

# Task 20261219-0357-reviewed

## Task

> Tell a plan's owner when one of its tasks goes over its step's estimate, and when a task stops at twice the estimate. Already merged on the plan's branch:
> - From SAL-PL-53a: `TaskView.ExpectedCost`, and `TaskView.PastExpectedCost`, which is the weighted tokens past it, or null (`src/Salon.Core/TaskView.cs`).
> - From SAL-PL-53b: the stop at twice the estimate, `TaskState.StepStop` and the step flag on `BudgetStop`. `Owner.Escalated` (`src/Salon.Core/Owner.cs:76`) leaves that stop out, `OwnerRoom` refuses `add_budget` for it, and `OwnerNews.Asks` settles such an ask as refused (`src/Salon.Engine/OwnerNews.cs:262`).
>
> What to build:
> 1. **Over estimate, told once per task.** The owner is told once for each task of the plan whose weighted tokens pass its expected cost. The message names the task, its step(s) (as `Owner.All` names them), the weighted tokens used, the expected cost and how much it is over. It says it asks for nothing: the work goes on. It is no escalation, so its `About` is null and it never goes to the Desk.
>    - It is told at the server's next look (`OwnerNews.Due`, which runs `Owner.Events`) while the task runs or waits.
>    - Where the task ended between two looks, it is told with the task's end. Either append it to the merged/ended message (`Owner.All`, around lines 220-237), or tell it under its own key in the same look. Either way the owner learns of it, once.
>    - Use a key of its own per task, for example `over-estimate:{taskId}`, recorded in `conversation.Told` as the other keys are. Then a task told while running is not told again at its end, and the end message does not repeat it.
>    - `Owner.Events`/`All` today gets `waiting` (only tasks that wait escalated or stopped, from `PlanEscalations.Waiting`) and the `PlanState`. You need the `TaskView` of the plan's running and just-ended tasks too. Pass their over-estimate figures in from `OwnerNews`, which reads them from the `TaskArchive`.
>    - Skip reading the log of a task already told, as `Untold` does for `EndKey`, so that ended tasks are not read again on every look.
>    - Keep `Owner` (Core) pure: it takes the figures; Engine reads the logs.
>    - Make sure `OwnerNews.Begun` still records the keys of what has already happened as told, without saying it.
> 2. **Stop at twice the estimate.** A task that waits after that stop already reaches `Owner.All` through `waiting` (line 239), with `Desk.Report(task)` and About null, because `Escalated` is false. Add to that message that the stop waits on the user, and that the owner has no tool to extend it, `add_budget` included. Do not make it an escalation. A `salon.json` budget stop stays as today.
> 3. Write any new passage the way `src/Salon.Core/` already writes the owner's news: inline in `Owner.cs`, or as a template filled with `Texts.Fill` where the surrounding text does that.
> 4. Update `docs/salon/concepts/SAL-CN-12-plan-owner.md` with both messages: when each is told, that the first asks for nothing, and that the owner cannot extend the stop.
>
> Change only `src/Salon.Core/Owner.cs`, `src/Salon.Engine/OwnerNews.cs` (plus any Core helper or text resource they need), the concept, and tests. Do not touch the page, which belongs to other steps.
>
> Tests: first-tier, on the simulated repository, in the style of the existing OwnerNews / owner tests under `tests/`. Each must fail without the change:
> - an owner told twice of the same task over its estimate (two looks while it runs, and a look while running followed by its end);
> - an owner never told of a task that passed its estimate and ended (merged, or ended unmerged) between two looks;
> - an owner told of a task within its estimate;
> - a task with no expected cost producing no message;
> - the message for a stop at twice the estimate saying it waits on the user and that the owner has no tool for it, with no escalation passed to the Desk.
>
> Done when: the build passes, all tests pass, and SAL-CN-12 is updated.
>
> The step's line, as the user approved it: **Owner told of a step over estimate.** The plan's owner is told once for each task whose weighted tokens pass the task's expected cost, with the step, what was used, the expected cost and by how much the task is over: at the server's next look while the task runs or waits, and with the task's end where the task ended first. The message asks for nothing and is no escalation. The plan's owner is also told when a task stops at twice the expected cost, that the stop waits on the person and that the owner has no tool to extend it. The change is in `src/Salon.Core/Owner.cs` and `src/Salon.Engine/OwnerNews.cs`, with any new passage written as `src/Salon.Core/` writes the owner's news. Update SAL-CN-12. First-tier tests catch an owner told twice, an owner never told of a task that passed the figure and ended between two looks, and an owner told of a task within its figure.
>
> This is step SAL-PL-53c of the plan in docs/salon/plans/SAL-PL-53-step-budgets-warn-and-stop.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built SAL-PL-53c: a plan's owner is now told when a task goes over its expected cost, and that it can't extend a stop at twice that cost. The build passes, and the tests I selected (owner, budget, plan and text-rule classes) pass. I didn't run the full suite, which salon's checks will do.  **What changed** - **Over estimate:** the owner is told once per task, under the key `over-estimate:{taskId}`. It comes at the server's next look while the task runs or waits, or with the task's end if it ended first. It asks for nothing and is no escalation. - **Stop at twice the estimate:** the existing message now adds that the stop waits on the user and that the owner has no tool to extend it, `add_budget` included. - **Files:** the change is in `src/Salon.Core/Owner.cs`, `src/Salon.Engine/OwnerNews.cs` and SAL-CN-12, with tests in `PlanBudgetTests.cs`. I ticked SAL-PL-53c in the plan.  **Where it differs from the brief** - The message ends "This asks for nothing: the work goes on" only while the task is still running. For a task that has ended, or is waiting stopped or escalated, it says only "This asks for nothing", because the work isn't going on.  **About the tests** - I didn't run the new tests against the old code. The ones that expect a message would fail there, since the wording didn't exist. - The test for a task with no expected cost would also pass without the change, because it checks that nothing is said. The "within estimate" case shares a test with an over-estimate task, so that one does depend on the change. | 111656 | 0a765db2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: No-expected-cost test passes without the change   `PlanBudgetTests.The_owner_is_told_nothing_of_the_cost_of_a_task_that_has_no_expected_cost` checks that nothing is said. It passes on the old code too. The brief asked for this case, and it does guard against a later change that reports tasks with a null `ExpectedCost`, so I left it. The author pointed this out too. - unverified: OwnerNews.Begun's over-estimate keys have no test   `Begun` now gives `Owner.Events` a cost reader (`Costed`), so an over-estimate that happened before the owner's first turn is recorded as told and not said. I checked this by reading the code. No test covers it. | 59808 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,652 tests passed

## Tool calls

- implement attempt 1: `read_file` 11, `search_files` 6, `build` 1, `test` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 2, `search_files` 2, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: No-expected-cost test passes without the change   `PlanBudgetTests.The_owner_is_told_nothing_of_the_cost_of_a_task_that_has_no_expected_cost` checks that nothing is said. It passes on the old code too. The brief asked for this case, and it does guard against a later change that reports tasks with a null `ExpectedCost`, so I left it. The author pointed this out too. - unverified: OwnerNews.Begun's over-estimate keys have no test   `Begun` now gives `Owner.Events` a cost reader (`Costed`), so an over-estimate that happened before the owner's first turn is recorded as told and not said. I checked this by reading the code. No test covers it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
