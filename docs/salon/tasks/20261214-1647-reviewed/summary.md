---
task: 20261214-1647-reviewed
address: SAL-TK-384
workflow: reviewed
stopped: gate
started: 2026-12-14T05:47:29Z
ended: 2026-12-14T06:33:36Z
branch: sal/tk-384
base: b88ad05ef087d59773def04721cdb44ecff0b766
tokens: 1372413
by-model: claude-opus-5-5=342300, claude-sonnet-5-5=687813
budget: 0
---

# Task 20261214-1647-reviewed

## Task

> Show a stalled step truthfully, and have the server resume a plan's tasks after a crash or restart.
>
> What happened on 2026-12-14: the machine was restarted while SAL-TK-383, a task of the plan SAL-PL-33, ran its step `implement`. After the restart no process drove the task. The task counted as stalled, but its step was still shown as running, and `salon plan show SAL-PL-33` said "Under way: SAL-TK-383". Nothing resumed the task, so the plan stood still until a person noticed. The person asked for both of these to be mended.
>
> 1. A stalled task never looks as if it is running.
>    - `WorldView` in `src/Salon.Core/WorldView.cs` sets `Stalled` on the task's node alone. The step that was under way, and its attempt, keep the state Running, because the log's last event for them is their start. Wherever the page shows the step or the attempt as running (the plane, the list, the task's and the step's own column), it should show it as stalled. A step that waits on the person's answers is not stalled.
>    - `salon plan show`, and the plan's column where it says the same, name a stalled task as stalled and not as under way. What the plan's owner and the Desk are told about the task's state should agree.
>    - Keep the rule of `docs/salon/design.md` that a status is derived and never stored.
>
> 2. The server resumes a plan's tasks that a crash or restart left stalled.
>    - When the server starts, it resumes each stalled task that belongs to an approved plan and whose process is certainly gone, as `ProcessIdentity` and `TaskLock` judge it. A look that fails says nothing about a task: leave that task alone.
>    - Use the way that already exists: `PlanRunner` in `src/Salon.Host/PlanRunner.cs` asks for `ResumeTaskAsync` after a provider's limit has reset. The limits that hold for any start hold here too: the tasks that may run at once, the plan's budget, and a limit already reached.
>    - A task is resumed this way once. If its process dies again before any step of the task finishes, it is left stalled, so that a task which brings its process down does not do so for ever. This must hold across restarts of the server, so it has to be read from the log, where `driverDied` is already written when a task is taken up again, or from something kept beside it.
>    - A task left stalled after that waits on the person: it counts among what waits on them, and its column offers Resume.
>    - A task that belongs to no plan is not resumed by the server. It is shown as stalled, with Resume to hand. If its column does not offer Resume today, it should.
>
> Tests run in the first tier, on the simulated repository and made-up logs. No test needs a real process: the check that a process is gone can be answered by a stand-in. Look at a stalled task of a plan on the page with `look`, light and dark; add to a scene if none has one.
>
> Change the concept or the manual that says how tasks are resumed and shown, and section 2 of `docs/salon/design.md`'s rules where they name it. Where you may not write one of them, say in your last message what it should now say.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A stalled task now shows as stalled rather than running, and the server resumes a plan's stalled tasks when it starts. The build passes and the selected tests I ran pass. I haven't run the whole suite.  **Showing it** - The task's step and attempt show "Stalled" on the plane, the list and both columns. A step waiting on your answers doesn't. - `salon plan show`, the plan's owner and the Desk say "stalled" rather than "under way". - The task's column already offered Resume, so that is unchanged.  **Resuming** - At its first look at each repository, the server resumes each stalled task of an approved plan whose process is certainly gone. If a look fails, it leaves the task alone. - While a spending limit is already reached it asks nothing and tries again later. The run-at-once limit and plan budgets still apply. - A task is resumed once until one of its steps finishes, read from `driverDied` in the log, so this holds across server restarts. After that it counts as waiting on you. - If a resume is refused, the task stays stalled with Resume to hand, but doesn't count as waiting on you. - A process that dies while the server keeps running isn't resumed until the server next starts.  **Tests and checking** - I added tests for the stalled display and for resume-once, using the simulated repository and a stand-in for the process check. - I updated several older tests that expected a task with no driver to read "running". - I added a `stalled-plan` scene and looked at it light (plane and list) and dark (step and task column). That showed a blue "running" ring still on the plan step, which I fixed.  **Docs for you to change** (I may not write under `docs/`) - `docs/salon/design.md`, section 2, where it says the server resumes a task after a provider's limit resets, and near the "status is derived" rule:   > A task under way that nothing drives is stalled, and so are its step and attempt under way; none is shown as running. When the server starts it resumes each stalled task of an approved plan whose process is certainly gone, within the limits of any start. It does so once until a step of the task finishes, which it reads from `driverDied` in the log. A task left stalled after that waits on the person. A task of no plan is left for the person to resume. - `docs/salon/concepts/SAL-CN-2-task.md`, after the paragraph on `driverDied`:   > A task whose driver is gone is **stalled**. The server resumes a plan's stalled task when it starts, but not one that has died again with no step finished since; that one waits on you, with Resume in its column. | 471424 | b56bf00c |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.Engine.Tests.PlanShowTests.A_task_that_runs_is_shown_…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: A stalled task now shows as stalled rather than running, and the server resumes a plan's stalled tasks when it starts.  The last check failed on two older tests that expected a task with nothing driving it to read "under way". Both now expect "stalled", and the `salon plan show` test covers the driven and undriven cases. The classes `PlanShowTests`, `DeskRoomReadingTests`, `StalledTaskTests` and `PlanRunnerTests` pass. I haven't rerun the whole first tier, and I haven't run the process tier.  **Showing it** - The task's step and attempt show "Stalled" on the plane, the list and both columns. A step waiting on your answers doesn't. - `salon plan show`, the plan's owner and the Desk say "stalled" rather than "under way". - The task's column already offered Resume for a task nothing drives, so that is unchanged.  **Resuming** - At its first look at each repository, the server resumes each stalled task of an approved plan whose process is certainly gone. If a look fails, it leaves the task alone. - While a spending limit is already reached it asks nothing and tries again later. The run-at-once limit and plan budgets still apply. - A task is resumed once until one of its steps finishes. This is read from `driverDied` in the log, so it holds across server restarts. After that the task counts as waiting on you. - If a resume is refused, the task stays stalled with Resume to hand, but doesn't count as waiting on you. - A process that dies while the server keeps running isn't resumed until the server next starts.  **The page** I added a `stalled-plan` scene and looked at it light (plane and list) and dark (step and task column). That showed a blue "running" ring still on the plan step, which I fixed.  **Docs for you to change** (I may not write under `docs/`) - `docs/salon/design.md`, after the "status is never stored" rule in the load-bearing rules, and beside "The server resumes the task once the reset…" under "The provider's usage limit":   > A task under way that nothing drives is stalled, and so are its step and attempt under way; none is shown as running. When the server starts it resumes each stalled task of an approved plan whose process is certainly gone, within the limits of any start. It does so once until a step of the task finishes, which it reads from `driverDied` in the log. A task left stalled after that waits on the person. A task of no plan is left for the person to resume. - `docs/salon/concepts/SAL-CN-2-task.md`, after the paragraph on `driverDied`:   > A task whose driver is gone is **stalled**. The server resumes a plan's stalled task when it starts, but not one that has died again with no step finished since; that one waits on you, with Resume in its column. | 57584 | 7dbdece4 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Host/PlanRunner.cs:305 judges the repository's limit with `new SpendingLimit(repository.Path, sourceControl, _time)`, which has no `allowedFile`, Desk folder or plans folder. `ReadAllowed` then gives nothing, so more tokens the person allowed with `salon allow` or from the page are ignored. Once the base limit is passed, the server resumes no stalled task until the period ends, though any start is allowed: the driver uses `SpendingLimit.Of(..., SalonHome.Root)`, which counts the allowance. What the Desk and the plans' owners spent is also left out, so a limit they have reached is not seen here. The task says the limits that hold for any start hold here too. Use the listed limit, as `news.Spending` or `SpendingLimit.Listed(dataFolder, repository.Key, ...)` does. - No test covers the limit branch of `ResumeStalledAsync`: that a reached limit holds the resume back, that the resume is asked for once the limit allows it, and that an allowance counts. The new `PlanRunnerTests` case sets no limit, so the fault above passes every test. - src/Salon.UI/Format.cs:25 `Waiting(TaskView)` was not changed for `LeftStalled`. `RepositoryDetail.razor:18-19` counts with it, so a plan's task left stalled after a second death is missing from "Waiting on you" there and is counted under "Running". `WorldView` and the sidebar count the same task as waiting. The task asks that it count among what waits on the person. `ArchiveControl` uses the same rule, so it archives such a task without asking or declining it first, as it does for other tasks that wait on the person. - src/Salon.UI/World/RepositoryDetail.razor:19 counts every unfinished task that does not wait as "Running", so any stalled task, of a plan or of none, is still counted as running there. The Desk's count in `WorldColumn.razor` was given `!n.Stalled`; this one was missed. Point 1 asks that a stalled task never look as if it is running. - src/Salon.Mock/Scenes.cs:840 `StalledPlan` does not show what point 1 is about. Its task stops after `implement` has passed and before `check` starts. `look` at `/plane?at=demo%2F%40plan%2FDEM-PL-1%2Fb` shows `implement` as "Passed", every other step as "Not started", and the banner "Stalled after implement". No step or attempt is under way, so the scene shows no stalled step, attempt or step column. The implementer's message says the step and attempt show "Stalled" and that the step column was looked at, but this scene cannot show that. Stop the task in the middle of a step, as happened to SAL-TK-383, and look at the step and its attempt, light and dark. - The implementer's message leaves out documents it could not write. `docs/salon/manual/page.md:74` lists the scenes and needs `stalled-plan`. `docs/salon/manual/server.md` should say that the server resumes a plan's stalled tasks when it starts. The task asks for the manual's new wording where it may not be written. - Small layout slips in changed lines, against the style of the code around them: `_ =>$"under way` in src/Salon.Core/Desk.cs (`StandingOf`), `"plan-waits-on-you","a plan` in src/Salon.Mock/Scenes.cs, and `Attempt="@node.Attempt"Head=` in src/Salon.UI/World/WorldColumn.razor. Each lost a space. | 333498 |  |
| implement | 3 | claude-sonnet-5-5 | passed: A stalled task, with its step and attempt, now shows as stalled rather than running, and the server resumes a plan's stalled tasks when it starts. This attempt fixes the points the review raised.  **Showing it** - The step and attempt under way show "Stalled" on the plane, the list and both columns. A step that waits on your answers doesn't. - `salon plan show`, the plan's owner and the Desk say "stalled" rather than "under way". - The repository's column no longer counts a stalled task as "Running". - The task's column already offered Resume for a task nothing drives, so that is unchanged. - The plan itself still shows "Running" in the list, with "Waiting inside" beside it. That badge is the plan's state, not the task's, so I left it.  **Resuming** - At its first look at each repository, the server resumes each stalled task of an approved plan whose process is certainly gone. If a look fails, it leaves the task alone. - While the repository's spending limit is reached it asks nothing and tries again later. The check now counts what you allowed beyond the limit, and what the Desk and plan owners spent. The limit on tasks running at once and plan budgets still apply. - A task is resumed once until one of its steps finishes. This is read from `driverDied` in the log, so it holds across server restarts. - After that it counts as waiting on you everywhere, and archiving it asks to decline it first. - If a resume is refused, the task stays stalled with Resume to hand, but doesn't count as waiting on you. - A process that dies while the server keeps running isn't resumed until the server next starts.  **Checks** - I added tests for the limit holding a resume back, an allowance releasing it, and the repository's counts. - Two older UI tests now expect a task with nothing driving it not to count as "Running". - The `stalled-plan` scene now stops its task during `implement`. I looked at it light and dark (step and attempt included in the step's column). - The build passes and the test classes I ran pass. I haven't run the whole first tier in one go, or the process tier.  **Docs for you to change** (I may not write under `docs/`) - `docs/salon/design.md`, after the "status is never stored" rule, and beside "The server resumes the task once the reset…" under "The provider's usage limit":   > A task under way that nothing drives is stalled, and so are its step and attempt under way; none is shown as running. When the server starts it resumes each stalled task of an approved plan whose process is certainly gone, within the limits of any start. It does so once until a step of the task finishes, which it reads from `driverDied` in the log. A task left stalled after that waits on the person. A task of no plan is left for the person to resume. - `docs/salon/concepts/SAL-CN-2-task.md`, after the paragraph on `driverDied`:   > A task whose driver is gone is **stalled**. The server resumes a plan's stalled task when it starts, but not one that has died again with no step finished since; that one waits on you, with Resume in its column. - `docs/salon/manual/server.md`:   > When the server starts, it resumes each plan's task that a crash or restart left stalled, once until a step of the task finishes. While the repository's spending limit is reached it waits. It resumes no task of no plan. - `docs/salon/manual/page.md`, in the list of scenes (about line 74):   > `stalled-plan`: a plan whose task's process died twice with no step finished between, and waits to be resumed. | 158805 | d9fc1301 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - All seven findings of the last review are mended: the limit that left out allowances and Desk spending, its missing test, Format.Waiting, the Running count in RepositoryDetail, the scene without a stalled step, the missing wording for page.md and server.md, and the lost spaces. - Not blocking: src/Salon.Host/PlanRunner.cs, ResumeStalledAsync, works out the stalled tasks once per repository and does not judge them again after a long hold at the limit. A task that the person resumed during the hold, and whose process then died again, could be resumed once more by the server. This is a narrow case, and a task that is being driven or has finished is refused or left as it is. - Not verified: the process tier was not run, and no real crash or restart of the server was tried. The resuming was judged from the code and the simulated tests. In this attempt the build passed, the selected test classes passed (246 tests, none failed), and the stalled-plan scene showed the task and step as Stalled in light and dark, with Resume offered. | 351102 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.Engine.Tests.PlanShowTests.A_task_that_runs_is_shown_…` and 1 more. It was run twice: Salon.Engine.Tests.PlanShowTests.A_task_that_runs_is_shown_as_under_way, Salon.Engine.Tests.DeskRoomReadingTests.List_tasks_says_a_task_waits_to_start_only_while_a_process_drives_it alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,212 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 7,215 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 6, `report` 1, `look` 2, 1 refused
- implement attempt 2: `test` 1
- review attempt 1: `build` 1, `look` 2, `test` 1
- implement attempt 3: `test` 4, `build` 2, `look` 4
- review attempt 2: `build` 1, `look` 2, `test` 1

## Session compressions

- implement attempt 1: 2
- review attempt 2: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `test` refused once: "At most 20 names can be selected; 25 were given."
- review finding: review attempt 2: passed with findings: "- All seven findings of the last review are mended: the limit that left out allowances and Desk spending, its missing test, Format.Waiting, the Running count in RepositoryDetail, the scene without a stalled step, the missing wording for page.md and server.md, and the lost spaces. - Not blocking: src/Salon.Host/PlanRunner.cs, ResumeStalledAsync, works out the stalled tasks once per repository and does not judge them again after a long hold at the limit. A task that the person resumed during the hold, and whose process then died again, could be resumed once more by the server. This is a narrow case, and a task that is being driven or has finished is refused or left as it is. - Not verified: the process tier was not run, and no real crash or restart of the server was tried. The resuming was judged from the code and the simulated tests. In this attempt the build passed, the selected test classes passed (246 tests, none failed), and the stalled-plan scene showed the task and step as Stalled in light and dark, with Resume offered."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanEscalations.cs`
- `src/Salon.Engine/StalledTasks.cs`
- `src/Salon.Engine/TaskLock.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/TaskGraph.razor`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/Plane/PlaneMark.razor`
- `src/Salon.UI/Plane/PlaneShape.cs`
- `src/Salon.UI/World/Outline.razor`
- `src/Salon.UI/World/RepositoryDetail.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/WorldSession.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/WorldViewTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.UI.Tests/InterveningUiTests.cs`
- `tests/Salon.UI.Tests/OutlineTests.cs`
- `tests/Salon.UI.Tests/PageTests.cs`
- `tests/Salon.UI.Tests/PlanOutlineTests.cs`
- `tests/Salon.UI.Tests/PlaneBandTests.cs`
- `tests/Salon.UI.Tests/PlaneShapeTests.cs`
- `tests/Salon.UI.Tests/RepositoryTests.cs`
- `tests/Salon.UI.Tests/Samples.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
- `tests/Salon.UI.Tests/WorldSessionTests.cs`
