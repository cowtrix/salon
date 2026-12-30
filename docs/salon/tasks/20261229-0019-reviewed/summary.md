---
task: 20261229-0019-reviewed
address: SAL-TK-1113
workflow: reviewed
steps: SAL-PL-105a
stopped: reviewed
started: 2026-12-28T13:19:22Z
ended: 2026-12-28T13:45:06Z
branch: sal/tk-1113
base: 6c756217fd88ed096bed5e6f42073de6b698684b
tokens: 418945
by-model: claude-opus-5-6=116964, claude-sonnet-5-6=185017
budget: 0
---

# Task 20261229-0019-reviewed

## Task

> Build the store of the merge queues, its registration and its tests. No merge, landing or driver code asks for a place in this step, so do not pass the queue through the constructors of `Driver`, `PlanBranches` or `PlanScheduler`. Later steps do that: tasks wait for a place by asking again and again from the process that drives them, a server asks once a round for each plan, and the page and `salon status` read the queues.
>
> Read first:
> - `docs/salon/plans/SAL-PL-105-merge-queues.md`, "The queue's rules" and "The author's choices": what the later steps need from the store.
> - `src/Salon.Engine/Pauses.cs`, `PauseFile`: the pattern to follow for one JSON file in the data folder, with a lock file of its own (`Hold`), a changing method under the lock (`Change`), and the comparison of repository folders (`Root`, `PathComparison`). `PausesMaker` is the pattern for making the store for a data folder.
> - `src/Salon.Engine/CheckTurn.cs`: the nearest existing first-come queue, with entries that name a process and its start. It differs in two ways: it drops gone processes at every change, and it refuses a damaged file.
> - `src/Salon.Engine/QueueFiles.cs`: use `Replace` and `Read`. `Hold` there takes the resource queue's lock, which is not this queue's lock. Its loop also shows the `UnauthorizedAccessException` that Windows gives for a moment, which `PauseFile.Hold` does not catch.
> - `src/Salon.Engine/ProcessIdentity.cs`: `StartOf` and `IsAlive`.
> - `src/Salon.Engine/EngineServices.cs`: `PausesMaker` is registered here, in `AddSalonEngine`, and `QueueMaker` in `src/Salon.Cli/Composition.cs`. Register the merge queue once, in whichever of the two lets the engine's factories take it in the next step.
>
> Settled:
> - Key a queue by the repository's main folder (`IRepository.MainRootFolder`, as a full path) and the branch's name. Keep the folder readable in the file, not as a hash, because the page shows queues by repository. Compare folders as `PauseFile` does, and branch names exactly.
> - A holder is a task's id or a plan's address. A plan has at most one place in a queue: the gate, and whether it is approved, are facts of the place and not part of what tells holders apart. Otherwise a plan could wait on itself.
> - Joining and asking again are one safe act. A holder that has a place keeps it, is told its place and whether it is the head, and the place then names the process that asked last. That is how a restarted process takes its place up again.
> - A holder's own place is never removed by its own asking, even where the process named in it has gone. Any other holder's asking for the same branch removes every place there whose process has gone, wherever it stands. A waiting holder that asks again counts as another asking, so a dead head is found by those behind it. Asking about one branch changes no other queue.
> - Reading the queues, for display, changes nothing in the file.
> - Dropping a place whose holder has ended is an act for the caller, who has read the holder's log. The store reads no log.
> - A leave must not be lost because the lock is busy for a moment.
> - A file whose content cannot be understood counts as empty, and the next join writes a good file. Only the order is lost. This differs from `pauses.json` on purpose. A file that could not be opened or read, or a lock that stays busy, is not damage: it must not be taken as an empty queue, because two holders could then both be told they are the head. Report that as an error the caller can tell apart and try again after.
> - Give the model in `Salon.Core` and the store in `Salon.Engine` different type names, as code that uses both namespaces would find one name ambiguous.
>
> Tests, in `tests/Salon.Engine.Tests/MergeQueueTests.cs`: copy the fixture of `PausesTests` (`TempFolder.Make`, and a new store at each use that stands in for a new process). For a process that has gone, copy `A_turn_whose_holders_process_is_gone_is_passed_over` in `CheckTurnTests` (process id `int.MaxValue`). `LostQueueFileTests` shows the file of only zero bytes, which is one form of damage to cover. For two askers at once, have many holders join in parallel through separate stores, and assert exactly one head and distinct places.
>
> Done when the five faults that the step's line names each have a test that would fail with the fault present, and `salon` behaves as before.
>
> The step's line, as the user approved it: **A queue for each target branch.** A new `src/Salon.Engine/MergeQueue.cs` keeps the queues in `merge-queues.json` in the data folder, under a lock, with its model in `src/Salon.Core/MergeQueue.cs`. A queue is of one repository and one branch. A holder joins once, at the back, is told its place and whether it is the head, and leaves. A place names its holder (a task's id, or a plan's address with the gate and whether it is approved) and the process that works on it. A place whose process has gone (`ProcessIdentity`) is removed when another asks for the branch, and not before. A caller drops a place whose holder has ended. The class is required where it is used, and null only for a caller that wants no queue. Nothing asks for a place until `SAL-PL-105b`. Tests on a temporary data folder catch two askers both told they are the head, a later joiner served first, a dead holder that still blocks, a place lost over a restart that nobody came between, and a damaged file that blocks for good.
>
> This is step SAL-PL-105a of the plan in docs/salon/plans/SAL-PL-105-merge-queues.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built the merge queue store (`SAL-PL-105a`). The build passes, and the selected tests pass, including the new `MergeQueueTests` and the architecture and source-scan tests. Nothing asks for a place yet, so `salon` should behave as before.  **What's there** - **Model** (`src/Salon.Core/MergeQueue.cs`): `MergeGate`, `MergePlace`, `MergeQueue` and `MergeTurn`. A place's turn couldn't be called `MergeStanding`, because that name already means a task's merge outcome. - **Store** (`src/Salon.Engine/MergeQueue.cs`): `IMergeQueues`, `MergeQueueFile` and `MergeQueuesMaker`, with `Join`, `Leave` and `Read`.     - A holder is a plain string (a task's id or a plan's address). A plan passes its gate when it joins, and a task passes null.     - Dropping an ended holder is also done with `Leave`.     - A damaged file counts as empty. An unreadable file or a lock that stays busy throws `MergeQueueUnavailableException`. `Leave` waits for a busy lock instead. - **Registration:** in `AddSalonEngine` (`src/Salon.Engine/EngineServices.cs`), so the engine's factories can take it in the next step. That file isn't on the plan's list for this step. `Factories.cs` and `Composition.cs` are on it but needed no change. - **Tests** (`tests/Salon.Engine.Tests/MergeQueueTests.cs`): they cover all five faults the step names, plus one place per plan, an error instead of an empty queue, and a `Leave` that waits.  **For `SAL-PL-105c`:** after a server restart, the first plan to claim its place removes every other dead place on that branch, as the plan's rules say. The others then rejoin at the back, so the order survives only if the server reads the queue first and rejoins in that order. I put this in the report and on the board for the plan's owner.  **Not verified:** I ran only selected first-tier tests; the workflow's `check` step runs the whole tier. I didn't run the process tier, since nothing that starts git, `salon` or a server changed. I ran the tests on Windows only.  I ticked `SAL-PL-105a` in the plan. There are no manual or concept changes, because `SAL-PL-105b` writes the merge queue's concept. | 134206 | 4e415f0c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Restart test passes when a holder loses its own place   `A_holder_takes_its_place_up_again_after_a_restart_that_nobody_came_between` in `tests/Salon.Engine.Tests/MergeQueueTests.cs` does not catch the main form of the fault it is named for: a holder's own asking removing its place because the process named there has gone.      Take `&& !Held(p, holder)` out of the `RemoveAll` in `MergeQueueFile.Join` (`src/Salon.Engine/MergeQueue.cs`). The test starts from `a` and `b`, both gone. `Join("a")` would then remove both, add `a` at the back of an empty queue, and still answer 1, with one place that names this process. Every assertion holds. No other test has a holder with a dead place of its own ask again, so the whole class stays green. I found this by reading, as I may not change files to run it.      The assertions before that do catch dropping dead places on a read or when another branch is asked about, so keep them.      The task is done only when each of the five faults has a test that fails with the fault present, and it settles that a holder's own place is never removed by its own asking. The loss shows only where a live place stands behind the dead one. For example, with `Left(("a", Gone), ("b", Environment.ProcessId))`, `Join("a")` must be 1 and `Holders()` must be `["a", "b"]`. With the fault they are 2 and `["b", "a"]`. The code itself is right; only the test needs mending. - to fix: No test keeps two repositories' queues apart   A queue is of one repository and one branch, and one data folder serves every repository on the machine, most of them with a `main`. Every test in `MergeQueueTests` uses the one `_repo`. If `Of` or `Read` in `src/Salon.Engine/MergeQueue.cs` stopped comparing `Repository`, the tests would all pass, while one repository's merge would wait behind another's and `Read` would show the other's holders. The branch half of the key is tested (`Main` against `main`).      The code is right today. Add one test in which a second repository joins `main` over the same data folder, is told 1, and each repository reads only its own holder. - follow-up: SAL-PL-105c: a restarted server can reorder its plans   All of a server's plans have places that name the one server process. After a restart, the first plan to ask removes the other plans' dead places on that branch, as the approved rule says, and those plans then join at the back in the order they happen to ask. `SAL-PL-105c` says the server's first round claims the places before anything else asks. To keep the order, that round must `Read` the queue first and `Join` in the order read. The store allows this, and the step's author reported it too. - follow-up: SAL-PL-105b and c: a Leave that throws must be retried   `Leave` waits without limit for a lock that another holds, as asked. It still throws `MergeQueueUnavailableException` where `merge-queues.json` itself cannot be read or replaced, or where the lock file is refused with `UnauthorizedAccessException` for over ten seconds. The place then stays, and others cannot remove it while its process lives, which for a server is a long time. The callers in the later steps must call `Leave` again after that exception and not swallow it. | 129550 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The merge queue store (`SAL-PL-105a`) is built, and the review's two test gaps are now closed. The build passes, and the selected tests pass, including `MergeQueueTests` and the architecture and source-scan tests. Nothing asks for a place yet, so `salon` should behave as before.  **What's there** - **Model** (`src/Salon.Core/MergeQueue.cs`): `MergeGate`, `MergePlace`, `MergeQueue` and `MergeTurn`. A place's turn isn't called `MergeStanding`, because that name already means a task's merge outcome. - **Store** (`src/Salon.Engine/MergeQueue.cs`): `IMergeQueues`, `MergeQueueFile` and `MergeQueuesMaker`, with `Join`, `Leave` and `Read`.     - A holder is a plain string (a task's id or a plan's address). A plan passes its gate when it joins, and a task passes null.     - Dropping an ended holder is also done with `Leave`.     - A damaged file counts as empty. An unreadable file or a lock that stays busy throws `MergeQueueUnavailableException`. `Leave` waits for a busy lock instead. - **Registration:** it is in `AddSalonEngine` (`src/Salon.Engine/EngineServices.cs`), so the engine's factories can take it in the next step. That file isn't on the plan's list for this step. `Factories.cs` and `Composition.cs` are on the list but needed no change. - **Tests** (`tests/Salon.Engine.Tests/MergeQueueTests.cs`): they cover the five faults the step names, one place per plan, separate queues for each repository, an error instead of an empty queue, and a `Leave` that waits.  **Changed since the review** (tests only) - **Restart test:** it now has a live holder behind the returning one, so it fails if a holder's own asking removes its place. - **Two repositories:** a new test checks that two repositories with a `main` branch each have their own queue.  I put both faults into the store temporarily (no holder check, no repository comparison). Each test failed as expected, and passed again once the code was restored.  **For later steps** - **`SAL-PL-105c`:** after a server restart, the first plan to claim its place removes the other dead places on that branch, as the plan's rules say. The others then rejoin at the back, so the server has to read the queue first and rejoin in that order. I posted this on the board for the plan's owner in the last attempt. - **`SAL-PL-105b` and `SAL-PL-105c`:** `Leave` can still throw if the queue file can't be read or replaced, or the lock file is refused for over ten seconds. Callers need to call it again, or the place stays while their process lives.  **Not verified:** I ran only selected first-tier tests; the workflow's `check` step runs the whole tier. I didn't run the process tier, since nothing that starts git, `salon` or a server changed. I ran the tests on Windows only.  `SAL-PL-105a` is ticked in the plan. There are no manual or concept changes, because `SAL-PL-105b` writes the merge queue's concept. | 50811 | 7941375a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: SAL-PL-105c: a restarted server can reorder its plans   All places of a server's plans name the one server process. After a restart, the first plan that calls `Join` removes the other plans' dead places on that branch, as the approved rule says. Those plans then join at the back, in the order they happen to ask. To keep the order, the server's first round in `SAL-PL-105c` must call `Read` first and then `Join` in the order read. The store allows this. - follow-up: SAL-PL-105b and c: a Leave that throws must be retried   `MergeQueueFile.Leave` waits without limit for a lock that another process holds. It still throws `MergeQueueUnavailableException` where `merge-queues.json` cannot be read or replaced, or where the lock file is refused with `UnauthorizedAccessException` for over ten seconds. The place then stays, and no other holder can remove it while its process lives. The callers in `SAL-PL-105b` and `SAL-PL-105c` must call `Leave` again after that exception, and not swallow it. | 104378 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,560 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,561 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 12, `list_files` 1, `build` 2, `test` 1, `plan_step` 1, `post` 1
- review attempt 1: `read_file` 7, `search_files` 3, `test` 1
- implement attempt 2: `search_files` 3, `read_file` 2, `build` 2, `test` 2
- review attempt 2: `read_file` 6, `test` 1, `search_files` 2

## Loops

- review back to implement, iteration 1

## Friction

- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-105c: a restarted server can reorder its plans   All places of a server's plans name the one server process. After a restart, the first plan that calls `Join` removes the other plans' dead places on that branch, as the approved rule says. Those plans then join at the back, in the order they happen to ask. To keep the order, the server's first round in `SAL-PL-105c` must call `Read` first and then `Join` in the order read. The store allows this. - follow-up: SAL-PL-105b and c: a Leave that throws must be retried   `MergeQueueFile.Leave` waits without limit for a lock that another process holds. It still throws `MergeQueueUnavailableException` where `merge-queues.json` cannot be read or replaced, or where the lock file is refused with `UnauthorizedAccessException` for over ten seconds. The place then stays, and no other holder can remove it while its process lives. The callers in `SAL-PL-105b` and `SAL-PL-105c` must call `Leave` again after that exception, and not swallow it."

## Files reported changed

- `src/Salon.Core/MergeQueue.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/MergeQueue.cs`
- `tests/Salon.Engine.Tests/MergeQueueTests.cs`
