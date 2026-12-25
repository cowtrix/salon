---
task: 20261226-0132-assembled
address: SAL-TK-907
workflow: assembled
stopped: gate
started: 2026-12-25T14:32:22Z
ended: 2026-12-25T14:56:49Z
branch: sal/tk-907
base: 956c46338759eced2395935022928d095706231a
tokens: 409223
by-model: claude-opus-5-6=124674, claude-sonnet-5-6=159875
budget: 0
---

# Task 20261226-0132-assembled

## Task

> When salon's server starts, it is to resume the stalled tasks that belong to no plan, as it already does those of an approved plan.
>
> Why: on 26 December 2026 the computer went down without a clean shutdown. After the server was started again, only the tasks of a plan went on. The others stayed Stalled until the user resumed each by hand.
>
> ## How it works today, read in the code
>
> - `src/Salon.Engine/StalledTasks.cs`: `Due()` lists what is to be resumed. It takes a task only where it has a plan (`Plan: { } plan`), that plan is approved and not declined, and the plan still waits for the task. Its summary says that a task of no plan is left to the person. That was a choice, and this task changes it.
> - `src/Salon.Host/PlanRunner.cs`: `ResumeStalledAsync` reads `Due()` at the first look at each listed repository after the server starts, and asks for each task once. It waits while the repository's spending limit is reached, and passes over a task that a pause holds. It resumes through `commands.ResumeTaskAsync`, which runs `salon resume <task> --keep-pause`.
> - The limit on repeated deaths exists: a driver that takes up a task whose last driver died records `DriverDied`, which sets `TaskState.DiedSinceStep`. `StepFinished` clears it. `Due()` leaves a task where it is set.
> - A task so left waits on the person only where it has a plan: `TaskView.LeftStalled` in `src/Salon.Core/TaskView.cs`, used by `WaitRule.Task` and by the state's words in `src/Salon.Core/Desk.cs`, and a copy of the rule for `TaskState` in `src/Salon.Engine/PauseMoves.cs` (`LeftStalled`, used in recording a pause and in `ResumeAsync`).
>
> ## What is wanted
>
> 1. `StalledTasks.Due()` also gives a stalled task of no plan. Every other condition stays: outcome Running, not finished, not given up, not waiting on answers, `DiedSinceStep` false, and its driver certainly gone. For a task that has a plan nothing changes, also where its plan is not approved, is declined, or no longer waits for it.
> 2. A task of no plan that died again with no step finished since is left, and then waits on the person, as a plan's task does. Both `LeftStalled` rules lose their condition on the plan. As a result `salon resume repository`, or of a Specialist, leaves such a task and says so, and `salon pause` does not record it as paused. `salon resume <the task itself>` still starts it.
>
> ## Settled
>
> - How the task was started makes no difference: by the user from a terminal, on the page, from a Desk's proposal or by a Specialist. A task started with `--wait` and ended by Ctrl+C or by closing the window leaves the same record as a crash, so it is resumed too. The way to stop a task and keep it stopped is `salon pause` or `salon abort`. Say this in the manual.
> - There is no limit on how long ago the task stalled.
> - When it happens stays as it is: at the first look at a repository after the server starts, each task once. What stalls while the server runs waits for the person or for the next server.
> - A task that is paused, at a gate, escalated, asking, stopped for its budget or at the provider's limit is not to be resumed by this. All but a paused parent are kept out by the outcome or by `WaitsOnAnswers`; the parent by `PausedTask`. Add no new rule for them, but test them.
> - A Specialist's dispatch may resume the same task itself. The task's lock lets one driver in and refuses the other, so nothing is needed there.
>
> Not part of this: starting the server with the computer (SAL-PL-79h has built it), a new setting, or a change to the page beyond what follows from the wait rule.
>
> ## Tests
>
> - `tests/Salon.Host.Tests/PlanRunnerTests.cs`: `A_new_server_resumes_a_plans_stalled_task_once_until_a_step_of_it_finishes` pins today's behaviour: its task `planless` is not resumed. Change it so that both are, and so that each is left after a second death with no step finished, and taken up again once a step has finished. `DiesAt`, with `ofPlan: false`, and `ResumedByANewServer` are the helpers.
> - For tasks of no plan, show that none of these is resumed by a new server: paused by itself, under a paused repository, at its gate, escalated, waiting on an answer, stopped for its budget, given up, and one whose driver is not certainly gone. `tests/Salon.Host.Tests/PauseHoldTests.cs` has the shape for pauses. Also show that a task of a plan that is declined is still left.
> - `tests/Salon.Core.Tests/WorldViewTests.cs`: `Nothing_of_a_stalled_task_is_left_running_and_a_plans_task_that_died_again_waits_on_the_person` pins that a task of no plan that died again does not wait on the person. It is to wait now; a task that died once still does not.
> - `tests/Salon.Engine.Tests/PauseMovesTests.cs`: `Resuming_a_plan_starts_its_paused_and_stalled_tasks_and_no_other` has the case `left` for a plan. Cover the same for a task of no plan under the repository, for pause and for resume.
> - Search the tests for others that rest on the old rule, and change only what this task changes.
>
> ## Texts
>
> - The summaries of `StalledTasks`, `PlanRunner`, `TaskView.LeftStalled` and the comment in `WaitRule.cs`, where they speak of a plan's task only.
> - `docs/salon/manual/server.md`: nothing there says that the server resumes stalled tasks when it starts. Add it in a few lines near the top list: which tasks, once each, which are left, what happens to one that dies again, and how to keep a task stopped. SAL-PL-79h, not yet in `main`, adds a section "Starting at logon" straight after that list, so keep the addition inside the list to avoid a conflict.
> - `docs/salon/manual/commands.md`, on `resume`, already says that a stalled task that waits on you stays stalled. Change it only if it is no longer right.
>
> Done when the tests above pass with the existing ones, and `build` and `test` pass. Say in the last message which tiers of tests were run.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A starting server now resumes stalled tasks that belong to no plan, as it already does for an approved plan's tasks. The build passed and the tests I selected passed.  **What changed** - `StalledTasks.Due()` now also lists stalled tasks of no plan. A plan's task is treated as before. - Both `LeftStalled` rules (`TaskView.cs` and `PauseMoves.cs`) no longer require a plan. A task of no plan that died twice with no step finished now waits on you. `salon resume repository` leaves it and says so, and `salon pause` does not record it as paused. - `salon resume <task>` still starts it, because that command does not go through either rule. I confirmed this by reading the code; no new test covers it. - `docs/salon/manual/server.md` has a new bullet in the top list, clear of where SAL-PL-79h adds its section. `commands.md` was still right, so I left it. - I updated the summaries of `StalledTasks`, `PlanRunner` and `TaskView.LeftStalled`. The `WaitRule.cs` comment did not mention plans, so it is unchanged.  **Tests** - I changed or added the tests the task listed. - One UI test in `InterveningUiTests.cs` also relied on the old rule. It now expects the twice-dead task to count as waiting on you, and `Samples.StalledTwice` no longer takes a plan. - The made-up `Toolbars` scene has a task of no plan that died once. It is marked as died, so it now shows as waiting on you, as a real one would. I left the scene as it is and did not look at the page.  **Which tiers ran** - I ran selected classes in the first tier. - I also ran `PlanRunnerTests`, which is in the `process` tier, with `PauseHoldTests` and `InterveningUiTests` with the filter off. No UI tests matched that name; I then ran those classes by their real names. - I did not run the whole first tier, which the `check` step does next, or the rest of the `process` tier.  **Before installing:** there is no age limit, so the first server start on this build will resume every old stalled task of no plan, unless it has died twice or is held. That spends tokens. `salon status` shows what is Stalled, and you can pause or decline any you don't want to go on. | 159875 | facb692f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No real server restart after a crash was run   The resumption of tasks of no plan was checked with a simulated repository and stand-in commands (PlanRunnerSimulatedTests, PauseHoldTests). I did not kill a real driver, start a real `salon serve` and watch `salon resume <task> --keep-pause` take the task up. That path is the one plans' tasks already use and this change does not touch it. | 249348 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,030 tests passed

## Tool calls

- implement attempt 1: `read_file` 26, `search_files` 27, `build` 1, `test` 4, 3 refused
- review attempt 1: `read_file` 14, `search_files` 21, `test` 2, `look` 2, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 5 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: No real server restart after a crash was run   The resumption of tasks of no plan was checked with a simulated repository and stand-in commands (PlanRunnerSimulatedTests, PauseHoldTests). I did not kill a real driver, start a real `salon serve` and watch `salon resume <task> --keep-pause` take the task up. That path is the one plans' tasks already use and this change does not touch it."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/PauseMoves.cs`
- `src/Salon.Engine/StalledTasks.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.Engine.Tests/PauseMovesTests.cs`
- `tests/Salon.Host.Tests/PauseHoldTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.UI.Tests/InterveningUiTests.cs`
- `tests/Salon.UI.Tests/Samples.cs`
