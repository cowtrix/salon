---
task: 20261219-0107-reviewed
address: SAL-TK-577
workflow: reviewed
stopped: gate
started: 2026-12-18T14:07:14Z
ended: 2026-12-18T15:09:19Z
branch: sal/tk-577
base: c36ec890015bd8b49b4e90959d994930af5d74d3
tokens: 390032
by-model: claude-opus-5-5=36594, claude-sonnet-5-5=316844
budget: 0
---

# Task 20261219-0107-reviewed

## Task

> A driver waiting in the resource queue dies when the queue's lock is busy for 8 seconds
>
> What happened (2026-12-19, Nova's NOV-TK-24): its check step was waiting for the build check, 8th of 8 in the resource queue (`<data>/resource-queue.json`), with about seven drivers from two repositories polling it. The driver printed "Another salon is changing the resource queue at …\resource-queue.json. Try again." to driver.out and exited. It wrote no event, left the queue, and the task sat at check with nothing driving it until it was resumed by hand twenty minutes later.
>
> Why: `ResourceQueue.ClaimAsync` (src/Salon.Engine/ResourceQueue.cs) calls `Change` on every poll. `Change` takes the lock through `QueueFiles.Hold`, which throws `ResourceQueueException` after `ResourceQueue.LockWait` (8 s). In the wait loop that exception leaves the loop through the bare `catch`, which removes the waiter and rethrows, and nothing above catches it, so the driver ends. Each holder of the lock reads machine readings (`_readings.Memory()`, `HoldsMb` for each claim) and cleans out dead processes while holding it, so on a busy machine a holder can keep it for seconds.
>
> What is wanted:
> - A waiter that finds the lock busy on a poll keeps its place and tries again on the next poll. A busy lock is no reason to leave the line or to end the driver. The same goes for the first enqueue and for letting a claim go: retry, not die.
> - Only a queue file that truly cannot be read or written (not a busy lock) still ends the wait, and then the step ends with a reason recorded in the task's log, never a driver that exits silently.
> - Look at what is done while the lock is held, and keep it short: take the readings that need no file outside the lock where that is sound, so one holder does not keep the others out for seconds.
>
> Test it on the first tier: a waiter whose lock attempt times out once (the queue's lock wait and poll can be made small in a test, or the lock held by the test) is still waiting afterwards and is granted when the claim frees. No process test unless what you change starts a process.
>
> Concepts and manual: no concept or manual page names the resource queue's lock today. If you think one should say how a waiter behaves when the queue is busy, give the words in your last message under "Concepts"; do not write docs/salon/concepts/** or docs/salon/manual/**, which this workflow cannot write.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A busy queue lock no longer ends a driver. The build passes, the first-tier tests I selected pass, and all of `ResourceQueueTests` passes, including its process tests.  **What changed** - **Waiting:** a waiter that finds the lock busy keeps its place and tries again at the next poll. This also covers joining the line. The separate first enqueue is gone, so joining and the first admission check are now one locked change. - **Letting go:** releasing a claim, attaching its command and leaving the line now retry until the lock is free. - **Shorter lock:** process liveness, what each claim's command holds and the machine's free memory are now read before the lock is taken. A process that dies just after that reading is dropped one poll later. - **Unreadable queue file:** the check step now ends as a fault, with `check <name> could not be run: <reason>` in the task's log, and the task escalates. A step's `build` or `test` tool call already recorded this as a failed call. - **Check turns:** I also changed `CheckTurn.cs`, which you didn't ask for. It waits on the same lock and would have ended a driver in the same way.  I added tests for a busy lock while waiting, joining, releasing and waiting for a check turn, and one for an unreadable queue ending the check step.  **Left undone or not verified** - Plan branch checks don't catch an unreadable queue file, and I didn't trace what happens to the plan run then. - Any `IOException` on the lock file still counts as "busy", so a fault of another kind would now be retried instead of ending the wait. - A hung process holding the lock would delay a release or a cancel until it lets go. - I didn't try it with many drivers on a loaded machine.  **Concepts** No concept or manual page covers this today. If you want one to, I suggest:  > Where another salon is changing the resource queue, a waiter keeps its place and looks again at its next poll, and a claim is let go once the queue can be changed. Only a queue file that cannot be read or written ends a wait. A task's check step then fails as a fault, with the reason in the task's log. | 316844 | 61a2fe30 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: An unreadable queue in plan branch checks is untraced   The new catch in `Driver.RunChecks` covers a task's check step only. The author says the checks a plan runs on its branch don't catch `ResourceQueueException`. A queue file that truly cannot be read there may still end the plan run with no record. A busy lock no longer reaches that path, because waiting, releasing and attaching now retry. Worth tracing in its own task. - follow-up: Lock-file IOExceptions of every kind count as busy   `QueueFiles.Hold` turns every `IOException` on the lock file into `ResourceQueueBusyException`. A waiter now retries those for ever instead of ending. A lock file that can never be opened, such as one on a full or failing disk, would leave a check waiting with no reason recorded. Telling a sharing violation (HResult 0x20 / 0x21 on Windows) apart from other faults would close this. - follow-up: Release and Attach still clean dead processes under the lock   `Look()` moves the liveness checks and machine readings out of the lock, but only for the waiter's poll. `Release`, `Attach`, `Rename` and `CheckTurn.Change` still call `Clean` with no `looked` set, so they run `ProcessIdentity.IsAlive` for every entry while holding the lock. This is cheaper than the memory readings the change moved out, but it is the same kind of work the task asked to keep short. | 73188 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,621 tests passed

## Tool calls

- implement attempt 1: `read_file` 37, `search_files` 43, `test` 3, `build` 1, 4 refused
- review attempt 1: `read_file` 5, `search_files` 1

## Friction

- waited: 10 min in all to start or for the machine's resources
- refused: implement attempt 1: `read_file` refused once: "This file has 3 part(s)."
- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: An unreadable queue in plan branch checks is untraced   The new catch in `Driver.RunChecks` covers a task's check step only. The author says the checks a plan runs on its branch don't catch `ResourceQueueException`. A queue file that truly cannot be read there may still end the plan run with no record. A busy lock no longer reaches that path, because waiting, releasing and attaching now retry. Worth tracing in its own task. - follow-up: Lock-file IOExceptions of every kind count as busy   `QueueFiles.Hold` turns every `IOException` on the lock file into `ResourceQueueBusyException`. A waiter now retries those for ever instead of ending. A lock file that can never be opened, such as one on a full or failing disk, would leave a check waiting with no reason recorded. Telling a sharing violation (HResult 0x20 / 0x21 on Windows) apart from other faults would close this. - follow-up: Release and Attach still clean dead processes under the lock   `Look()` moves the liveness checks and machine readings out of the lock, but only for the waiter's poll. `Release`, `Attach`, `Rename` and `CheckTurn.Change` still call `Clean` with no `looked` set, so they run `ProcessIdentity.IsAlive` for every entry while holding the lock. This is cheaper than the memory readings the change moved out, but it is the same kind of work the task asked to keep short."

## Files reported changed

- `src/Salon.Core/Events.cs`
- `src/Salon.Engine/CheckTurn.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/MachineBudget.cs`
- `src/Salon.Engine/QueueFiles.cs`
- `src/Salon.Engine/ResourceQueue.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/CheckTurnTests.cs`
- `tests/Salon.Engine.Tests/ResourceQueueTests.cs`
