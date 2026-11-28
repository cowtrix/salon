---
task: 20261128-1354-reviewed-3
address: SAL-TK-15
workflow: reviewed
stopped: gate
started: 2026-11-28T02:54:33Z
ended: 2026-11-28T03:41:39Z
branch: sal/tk-15
base: 332ec664dc3272b2fa0876c9f6c2f89f5b4b0d0f
tokens: 1966697
budget: 0
---

# Task 20261128-1354-reviewed-3

## Task

> Build section A (steps A1 to A6) of docs/salon/plans/resource_queue_plan.md. Read the whole plan first, and especially "What the code shows", "Proposed shape", "Crash safety" and Open (a) to (k). You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md or salon.json, and do not tick steps. Do only section A. Do NOT use the queue anywhere yet: no change to Driver.cs, StepTools.cs, ToolProcess.cs, ToolCommands.cs, SalonConfig.cs or SalonJson.cs (sections B and C, later; other tasks are changing Driver.cs, PromptBuilder, StepDetail and the mock world at the same time).
>
> Build, with the plan's author-proposed answers to the open points (strict first-in-first-out, memory in whole megabytes and processors as whole counts, a claim larger than the whole budget refused with a clear message, one lock file any driver can use, claims as a map so a name can be added later):
> - A1: `ResourceBudget` in Salon.Core with no I/O: a size (memory MB, processors), a claim as a map of name to amount, and a pure function from the budget, the claims held and the waiters in order to who may start now (first in line and it fits; a claim behind a large one waits). A claim larger than the whole budget is refused with a message naming both numbers.
> - A2: `ResourceQueue` in Salon.Engine, a file in the machine's data folder beside `archived.json` (the folder is passed in; see how ArchivedTasks and SpendingLimit are given it and keep the same style; do not read SalonHome from Engine). Written under a short `FileShare.None` lock with a retry whose length is a constant of its own, replaced by write and move. It holds claims (owner, task, step, process id, process start time, size, time) and waiters in order. `Claim` waits (async, with a CancellationToken, polling at a short interval) and returns a disposable; `Dispose` releases and is safe to call twice. A file that cannot be understood raises a message naming it, as ArchivedTasks does.
> - A3: move the process-id-plus-start-time liveness check (the liveness part of `TaskLock.Driver` and its private `StartOf`, src/Salon.Engine/TaskLock.cs ~72-100) to a type both use. TaskLock still reads `task.owner` itself; its existing tests pass unchanged. Test the new type with an exited process, a live one, and an id with a different start time.
> - A4 and A4a: crash cleanup with real child processes: a claimer killed hands its place to the next; a waiter killed leaves the line; a claim whose process id is now another process (different start time) is dropped; `Attach` records the command's own process id and start time once it starts, and a held claim is dropped only when its owner is gone and its command, if recorded, is gone too. Where the platform decides the outcome (on Windows a job object ends the command with the driver), state in the test which it expects for each platform.
> - A5: two child processes each claim more than half the budget and each holds for a time; their holding intervals never overlap and the first to ask holds first. A waiter cancelled by its token leaves the line.
> - A6: the budget's size is read from a budget file in the data folder, else three quarters of the memory and processors the machine reports (`GC.GetGCMemoryInfo().TotalAvailableMemoryBytes`, `Environment.ProcessorCount`). A test gives a file that overrides each figure, and one that is malformed and is refused with a message naming it.
>
> Tests that start real processes must be reliable on Windows and not leave processes running if they fail; use short timeouts and clean up in finally blocks. Keep the whole test suite's time sensible: say how long the new tests take.
>
> Done when build and the whole test suite pass. In your summary, list the new public types and where the lock and retry lengths are named, and say which Open points your code takes a side on.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Section A is built and the build passes with no warnings. I could not get one passing run of the whole suite, because the test tool aborts any run that is silent for 300 seconds. The full suite and the Engine tests as a whole both hit that limit twice.  Instead I ran the suite in parts, and all of these passed: - **New tests:** all 41 passed (9 budget tests in Core, 32 in Engine). In the last run the Engine ones took 3 s of test time and about 8 s wall, including the build. - **Existing `TaskLockTests` and `TaskLockNameTests`:** 16 passed unchanged, in 54 s, which is their normal time. - **`Salon.Core.Tests` and `Salon.UI.Tests`:** 903 and 2762 passed. - **Not run in one piece:** the rest of `Salon.Engine.Tests` and the Host, ClaudeCode and Mcp test projects.  I touched only `src/**` and `tests/**`. None of `Driver.cs`, `StepTools.cs`, `ToolProcess.cs`, `ToolCommands.cs`, `SalonConfig.cs` or `SalonJson.cs` changed, and nothing uses the queue yet.  ## New public types - **`Salon.Core`:** `ResourceNames` (`memoryMb`, `cpus`) and `ResourceBudget`. `ResourceBudget` has `Of(memoryMb, processors)`, `Refusal(claim)`, `Fits(held, claim)` and `Admitted(held, waiters)`, which is the pure function returning who may start now. - **`Salon.Engine`:**   - `ResourceQueue`, `ResourceRequest`, `QueueEntry`, `ResourceQueueState` and `ResourceClaim` (`Attach(Process)`, `Attach(id, start)`, `Dispose`).   - `MachineBudget.Read(dataFolder)`, which reads `budget.json` and also takes the reported memory and processors as arguments so tests can supply their own.   - `ResourceQueueException`, and `ProcessIdentity` (`IsAlive`, `StartOf`), which `TaskLock` now uses for its liveness check.  ## Where the lengths are named - **`ResourceQueue.LockWait`:** 8 s, how long a change waits for the lock file. - **`ResourceQueue.LockRetry`:** 25 ms between lock attempts. - **`ResourceQueue.DefaultPoll`:** 100 ms between a waiter's checks. It is a constructor argument, and the probe uses 20 ms. - **`ProcessIdentity.StartTolerance`:** 1 s. - **Files:** `resource-queue.json` and `resource-queue.lock`, beside `archived.json`, plus `budget.json`.  ## Test helper The real-process tests use a new helper program, `tests/QueueProbe`, referenced from `Salon.Engine.Tests`. It ends itself after 60 s, and the tests kill their processes in `Dispose`. The probe carries its own small copy of the Windows job-object code, because `ChildProcesses` is internal to `Salon.Cli`.  ## Platform expectations in the tests - A driver with no job object that is killed leaves its command running and keeps the claim on every platform, until the command ends. - With a job object, Windows ends the command with the driver, so the claim is dropped. Elsewhere there is no job, so the claim is kept until the command ends.  ## Open points my code takes a side on - **(a):** memory and processors only, with claims stored as a map. A resource the budget does not hold is refused. - **(b):** one lock file any driver can use. - **(d):** strict first-in-first-out. A claim that could never fit is skipped in `Admitted` so it cannot block the line. - **(i):** whole megabytes and whole processor counts. - **(j):** the reported figures are taken as they come, and `budget.json` overrides each of them. Three quarters is rounded down, with a minimum of 1. - **(k):** a held claim is dropped only when its owner is gone and its recorded command, if any, is gone too. - **Refusal:** a claim larger than the whole budget is refused with a message naming both numbers.  Two choices of mine you may want to change: the method is named `ClaimAsync`, and a waiter that finds itself dropped from the file re-queues at the back. | 1650625 (1510599 cached) | 2578c2f5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Scope is respected: the change adds src/Salon.Core/ResourceBudget.cs, src/Salon.Engine/{ResourceQueue,ProcessIdentity,MachineBudget}.cs, tests/QueueProbe and the new tests. It only edits TaskLock.cs and Salon.Engine.Tests.csproj. It does not touch Driver.cs, StepTools.cs, ToolProcess.cs, ToolCommands.cs, SalonConfig.cs, SalonJson.cs or docs/**. - A1 is met: ResourceBudget does no I/O and stores a claim as a map keyed by ResourceNames. `Admitted` (ResourceBudget.cs) is strict first in, first out and stops at the first waiter that does not fit. `Refusal` names both numbers, and the tests cover fits, does not fit, strict order and refusal. - A2 is met: ResourceQueue's file is resource-queue.json in the data folder that is passed in. It is changed under a FileShare.None lock on resource-queue.lock, and the lock wait (`LockWait` = 8 s) and retry interval (`LockRetry` = 25 ms) are constants of its own. The file is replaced by write and move. ClaimAsync is async, takes a token and polls. ResourceClaim.Dispose can be called twice safely (Interlocked). A file that cannot be understood raises ResourceQueueException naming the file path. - A3 is met: the liveness check moved to ProcessIdentity.IsAlive/StartOf with the same 1 s tolerance. TaskLock.Driver still reads task.owner itself and its existing tests pass. ProcessIdentityTests cover an exited process, a live one and a different start time. - A4 and A4a are met with real child processes (queue-probe): a killed claimer hands over to the next, a killed waiter leaves the line, and a recycled id is dropped. Attach records the command's process id and start time. A held claim stays while the command lives after its owner is killed and is dropped once both are gone. The job-object test states its expected outcome for Windows and for other platforms. - A5 is met: two probes each claim 600 of 1000 MB, the holding intervals do not overlap (firstReleased <= secondGranted), and the first to ask holds first. A cancelled waiter leaves the line. - A6 is met: MachineBudget.Read reads budget.json, else three quarters of GC TotalAvailableMemoryBytes and ProcessorCount (at least 1). Tests cover overriding each figure and several malformed files, each refused with a message naming the file. - Observed: the selected new tests and TaskLockTests passed (9 Core and 32 Engine, about 2 s of test time). The full build and test checks also passed. - Minor, not blocking: the move retry in ResourceQueue.Write uses bare literals (40 attempts, 25 ms) rather than named constants. The lock retry blocks with Thread.Sleep inside the async ClaimAsync. tests/QueueProbe is not listed in Salon.slnx (StubClaude is); it still builds through the ProjectReference. If a test fails before LetGo, the orphaned grandchild command from the nojob driver test is not tracked by QueueProbes.Dispose and runs until its own 60 s self-timeout. | 316072 (245993 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 7
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/ResourceBudget.cs`
- `src/Salon.Engine/MachineBudget.cs`
- `src/Salon.Engine/ProcessIdentity.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `src/Salon.Engine/TaskLock.cs`
- `tests/QueueProbe/Program.cs`
- `tests/QueueProbe/QueueProbe.csproj`
- `tests/Salon.Core.Tests/ResourceBudgetTests.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
- `tests/Salon.Engine.Tests/Salon.Engine.Tests.csproj`
