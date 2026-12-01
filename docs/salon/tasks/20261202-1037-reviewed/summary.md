---
task: 20261202-1037-reviewed
address: SAL-TK-104
workflow: reviewed
stopped: gate
started: 2026-12-01T23:37:21Z
ended: 2026-12-01T23:52:44Z
branch: sal/tk-104
base: 16a434d6d1e13c4350d6c97f697705310aaccd27
tokens: 233545
budget: 0
---

# Task 20261202-1037-reviewed

## Task

> Build F2c of docs/salon/plans/ideation_and_suggestions_plan.md (read it, and F1 above it, for the wording): `salon retry <task> --after <address>` records that an escalated task waits on that address. It does not run the task: acting on it is F2d, the page is F2e, and neither is part of this.
>
> Wanted:
> 1. `salon retry <task> --after <address>` (and with `--note <text>` too, in either order of the options as `retry` takes its other options) is parsed in src/Salon.Cli/Program.cs, listed in its usage text, and carried to the same driver as `retry`, including the detached path in src/Salon.Cli/TaskLauncher.cs and the `Elsewhere` check. The task must be one `Driver.RetryAsync` would accept: it waits after escalating, is not finished and not given up; refuse otherwise as it does.
> 2. The address is held, before anything is recorded, to name another task of this repository that has not been rejected, declined or given up: resolve it as Program.cs resolves a task named by address (TaskArchive.TaskIdOf), and refuse, naming the address, one that names no task, the task itself, or one that ended without a merge. One already merged is accepted.
> 3. A new event in src/Salon.Core/Events.cs, registered like the others, records the wait: the task, the address waited on, the note if given, who. It leaves the task escalated and runs nothing; the failed step is not run again. TaskState folds it: the task's state holds what it waits on. A later `retry` of the task without `--after` runs it as `retry` does now and clears the recorded wait; `retry --after` with another address replaces it. Anything that already moves a task out of escalation (a retry, a budget raise, give up, the task finished) clears it too, so no state keeps a wait the task has left.
> 4. The task's standing says what it waits on: `task_status`/TaskView (src/Salon.Core/TaskView.cs) carries the address, and the sentence that says the task waits after escalating (see Desk.cs near `WaitsOnAnswers`, and what src/Salon.UI/Format.cs prints for an escalated task) says it waits on that address, in plain words and only when one is recorded. Do not otherwise change the page.
> 5. The summary of a task (src/Salon.Engine/SummaryWriter.cs, "What the human did") lists the wait.
>
> Not in this task, and to be left as they are: a proposal as the address (proposals have no task address until F1a to F1c are built, so only a task's address is accepted here, and the refusal for anything else says so); the plan owner's `retry_task` with `after` in src/Salon.Engine/OwnerRoom.cs and src/Salon.Host/PlanRunner.cs, which acts at once through the plan's branch and records nothing of this kind. Reuse what fits of its address checking only if it fits without changing it.
>
> Read first: src/Salon.Engine/Driver.cs (`RetryAsync`, `ActAsync`), src/Salon.Core/TaskState.cs and Events.cs, src/Salon.Cli/Program.cs and MachineCommands.cs, src/Salon.Mock/MockTask.cs (the mock builds events too, and must still build).
>
> Done when: tests show the command's parsing, each refusal, the event folded into state and cleared by a later retry, replaced by another address, and carried to the task's view and summary; a test that starts the real binary is marked `[Trait("Tier", "process")]`. Do not edit the plan document: the tick is made apart from this task.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon retry <task> --after <address>` now records the wait and runs nothing. The first-tier tests I ran pass. I wrote the process-tier tests but could not run them: I have no shell, and salon's `test` tool runs only the first tier. I did not run the full suite either, since salon runs it after this step.  - **Command:** `--after` is parsed in `src/Salon.Cli/Program.cs`, with `--note` in either order, and listed in the usage text. It is added to the `Elsewhere` hand-over list and goes to a new `Driver.RetryAfterAsync`. A new `TaskLauncher.RetryAfterAsync` sends it down the detached path and is done when the command exits 0. Nothing in the page calls it yet. - **Refusals:**   - Before anything is recorded, it refuses a task that is not waiting after escalating, in the same words as `retry`.   - It refuses an address that is not a task's, saying only a task's address can be waited on. A plan address, a step address and nonsense all fall under this.   - It refuses an address that names no task of the repository, naming it.   - It refuses the task's own address.   - It refuses a task that was given up, rejected, or finished without approval.   - A task that is already merged is accepted. - **Event and state:** the new `WaitSet` event (address, note, who) is registered in `src/Salon.Core/Events.cs`. `TaskState.WaitsOn` is set by it. The wait is cleared by `Retried`, `BudgetRaised`, `GivenUp`, `TaskFinished`, `GateOpened`, `GateDecided` and `GateSentBack`. A second `--after` replaces it. The address is stored in its canonical form, so `TST-TK-0002` is stored as `TST-TK-2`. - **View and Desk:** `TaskView.WaitsOn` carries the address. The Desk's state sentence for an escalated task adds "who has it wait for X to be merged before it is retried" only when a wait is recorded. - **Summary:** "What the human did" lists the wait, with the note if given.  **Page:** I made no page change. `Format.cs` prints no sentence for an escalated task, only the "Escalated" label, so the Desk sentence in `src/Salon.Core/Desk.cs` is the one that changed. The mock needed no change and still builds.  **Tests:** the first-tier tests are in `tests/Salon.Engine.Tests/RetryAfterTests.cs` and use the simulated repository. They cover: - recording the wait, and replacing it with another address; - clearing by a later retry, a give-up, and each other move out of escalation; - the task view, the Desk sentence and the summary; - each refusal.  `RetryAfterCliTests` in the same file is marked `[Trait("Tier", "process")]`. It runs the real binary on both option orders and on an address that names no task.  I added no package or project reference. | 154065 | 6c09f4ea |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Pass. Verified: RetryAfterTests and RetryAfterCliTests were run, 26 of 26 passed, including the 4 process-tier tests that start the real salon.dll. The build and the first test tier had already passed. - The command: `salon retry <task> --after <address>`, with or without `--note` and in either order of the options, is parsed in src/Salon.Cli/Program.cs:123-125. It is in the usage text and the Elsewhere check (Program.cs:351-352), and `Main` already lets `--detached retry` through. TaskLauncher.RetryAfterAsync adds the detached path. A task named by its address is resolved by the code that was already there. - Refusals: Driver.RetryAfterAsync (src/Salon.Engine/Driver.cs:503) refuses a task that is not waiting after escalating, with RetryAsync's message. It then refuses, naming the address, anything that is not a task's address (saying only a task's address can be waited on), an address that names no task, the task itself, and a task that was given up, rejected or finished other than approved. A merged task is accepted. All of this is checked before anything is recorded, and it reuses TaskArchive.TaskIdOf. OwnerRoom and PlanRunner were not touched. - The event: WaitSet is registered in Events.cs and folded into TaskState.WaitsOn. A retry, a budget raise, giving up, finishing, a gate opening, a gate decision and a send-back all clear it, and a later --after replaces it. - Where it shows: TaskView.WaitsOn carries the address. The Desk's sentence in Desk.cs names it only when a wait is recorded. SummaryWriter lists it under "What the human did". - Note, not a defect: TaskLauncher.RetryAfterAsync (src/Salon.Cli/TaskLauncher.cs:47) is called by nothing yet and no test covers it. The task asked for the detached path, and the page (F2e) will use it. - Note, not a defect: src/Salon.UI/Format.cs is unchanged, so the page still shows the label "Escalated" with no address. The task pointed at Format.cs but also said not to otherwise change the page, and a one-word label is not a sentence. - Note, not a defect: the Desk's sentence (Desk.cs:596) is a little roundabout: "escalated, waiting on the user, who has it wait for X to be merged before it is retried". It is accurate while nothing acts on the wait (that is F2d). - Note, not a defect: the CLI test copies the CliPath/Salon helper, as the other CLI test files (AddressEngineTests, ReviewFixTests, SummaryAndCliTests) already do. | 79480 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `tests/Salon.Engine.Tests/RetryAfterTests.cs`
