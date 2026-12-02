---
task: 20261202-2354-reviewed
address: SAL-TK-109
workflow: reviewed
steps: SAL-PL-6b
stopped: reviewed
started: 2026-12-02T12:54:01Z
ended: 2026-12-02T13:03:50Z
branch: sal/tk-109
base: 7c3a39c06f295d49ae4391e79a1bf678747e82f1
tokens: 143228
budget: 0
---

# Task 20261202-2354-reviewed

## Task

> Wanted: the page offers a retry that waits on a task. The plan is docs/salon/plans/SAL-PL-6-retry-after.md.
>
> What exists: `salon retry <task> --after <address> [--note ...]` records the wait (`Driver.RetryAfterAsync`) and refuses bad requests with a message. `TaskLauncher.RetryAfterAsync(taskId, after, note)` (Cli/TaskLauncher.cs) launches it and nothing calls it yet. `TaskView.WaitsOn` (Core/TaskView.cs) holds the address.
>
> Where to work:
> - UI/Components/InterveneCommands.razor: the escalated branch, with its note field and Retry button. For a task of no plan that waits after escalating, Retry may name a task to wait for (by its address, such as SAL-TK-7). With none named, Retry behaves as now. A task of a plan is not offered this.
> - UI/ITaskCommands.cs: add what is needed to send it, and implement it in Cli/MachineCommands.cs through `TaskLauncher.RetryAfterAsync`, in Host/FreshCommands.cs (so the page refreshes), and in Salon.Mock as far as the mock needs to behave. The note typed is sent with it.
> - A refusal is shown as the command gave it (`CommandOutcome.Message`). Success should not say "Retrying": nothing runs yet.
> - A task that waits so shows what it waits for, on the page. It is still escalated: the person can retry at once, change the wait or decline.
>
> Another task is building the server side at the same time (step a: acting on the wait, and clearing it when the awaited task ends unmerged). Do not build that, and do not depend on it.
>
> Done when tests in tests/Salon.UI.Tests cover: naming a task sends it with the note; no name retries as before; a refusal is shown verbatim; a plan's task is not offered it; a waiting task shows what it waits for. All tests pass.
>
> The step's line, as the user approved it: The page offers it. Retry on a task of no plan that waits after escalating may name a task to wait for, sent through `TaskLauncher.RetryAfterAsync`, and a refusal is shown as the command gave it. A task that waits so shows what it waits for. Tests in `Salon.UI.Tests`.
>
> This is step SAL-PL-6b of the plan in docs/salon/plans/SAL-PL-6-retry-after.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: On the page, Retry on an escalated task of no plan can now name a task to wait for, and a waiting task shows what it waits for. The build passed, and so did `Salon.UI.Tests` (3228 tests, run together with `ArchiveHostTests` in the selection, though only the UI project reported results). I ticked step b in the plan.  **What changed** - **The controls** (`InterveneCommands.razor`): a second field, "After task, if any", sits beside the note, with the tip "Such as SAL-TK-7". A task of a plan doesn't get it. - **Retry with a task named** sends the address and the note through the new `ITaskCommands.RetryAfterAsync`. With the field empty or only spaces, Retry behaves as before, and Decline ignores the field. - **After success** the page doesn't say "Retrying". Both fields clear and Retry and Decline stay, so you can retry at once, change the wait or decline. - **A refusal** is shown exactly as the command gave it, and what you typed stays in the fields. - **A waiting task** shows "Waits for SAL-TK-7" in its escalated banner, with or without commands. - **Wiring:** `MachineCommands` goes through `TaskLauncher.RetryAfterAsync`, and `FreshCommands` refreshes the page afterwards. The mock records the wait on an escalated task, but doesn't check that the named task exists. - **Tests:** I added tests for the new behaviour. One existing test now expects two text fields on an escalated task instead of one.  No packages or project references were added.  **Not verified** - No test covers the new methods in `MachineCommands` and `FreshCommands`, and I didn't run the process tier, so the path from the page to a real `salon retry --after` hasn't been run end to end. - I looked at the new field on an escalated task in the mock, and the layout fits. I didn't take a picture of the "Waits for" line; only tests cover it.  **Left out** - Nothing here acts on the wait; that is step a. - Without commands, the page's "what to type" list doesn't suggest `salon retry … --after`, as the task didn't ask for it. | 117036 | ae14f894 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. On an escalated task of no plan, InterveneCommands.razor shows a field for a task to wait for. When the field has an address, Retry sends it with the note through ITaskCommands.RetryAfterAsync. When the field is empty or only spaces, Retry calls InterveneAsync as before. A refusal is shown as CommandOutcome.Message in the failed banner, and what was typed stays in the field. A success does not say 'Retrying': the fields are cleared and the controls stay. - MachineCommands calls TaskLauncher.RetryAfterAsync. FreshCommands refreshes the page after the call. MockWorld and MockTask record a WaitSet event and refuse a bad address or a task that is not waiting after escalating. - TaskDetail.razor shows 'Waits for <address>' in the escalated banner, and the Retry and Decline controls stay. - Tests in InterveningUiTests.cs and MockInterveneTests.cs cover each case the task names. Ran InterveneCommandsTests, InterveneInTheTaskPageTests and MockInterveneTests: 85 passed. - Minor, not blocking: the terminal hint shown when the page has no commands still gives only 'salon retry <task> --note'. It does not mention --after. The task did not ask for that. - The plan's step b is ticked, and the change builds all of it. Step a's server side is not touched, and nothing depends on it. | 26192 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,222 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `look` 2, `plan_step` 1, 2 refused
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Host/FreshCommands.cs`
- `src/Salon.Mock/MockTask.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/Components/InterveneCommands.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/ITaskCommands.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/CommandTests.cs`
- `tests/Salon.UI.Tests/InterveningUiTests.cs`
- `tests/Salon.UI.Tests/MockInterveneTests.cs`
