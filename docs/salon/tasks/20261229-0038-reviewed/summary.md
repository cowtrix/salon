---
task: 20261229-0038-reviewed
address: SAL-TK-1117
workflow: reviewed
steps: SAL-PL-102b
stopped: reviewed
started: 2026-12-28T13:38:45Z
ended: 2026-12-28T14:10:19Z
branch: sal/tk-1117
base: f0cd6acd030545f4542d507c9fcd3a8020f99a2e
tokens: 1012829
by-model: claude-opus-5-6=292927, claude-sonnet-5-6=426975
budget: 0
---

# Task 20261229-0038-reviewed

## Task

> `look` now keeps its pictures under a task's folder, in `looks/`. This step takes them away once they are no longer needed. The plan's rules are in its section "The author's choices"; read them first.
>
> Where to start
> - `src/Salon.Engine/LookStore.cs`: owns `looks/`. Removing the whole folder belongs here. Its `Delete` swallows I/O errors, so a folder that could not be removed stays for a later sweep.
> - `src/Salon.Engine/TaskRecords.cs` and `src/Salon.Core/TaskRecord.cs`: how an ended task is read, with `IsMerged`, `EndedUnmerged` and `HasEnded`. `TaskRecords.Read` reads again once it holds the lock, "since a line may have been added meanwhile". The sweep needs the same: a task may be retried between the first look and the lock.
> - `src/Salon.Engine/TaskLock.cs`: use `TryTakeForRecord`, which names no driver and gives null where the lock is not free. `Take` would make the task look driven, and waits.
> - `Work.LetGo` in `src/Salon.Engine/Driver.cs` (about line 1521): where the driver lets an ended task go and writes its record with the lock held. A task's end is met here. The lock is already held, so do not take it again.
> - `src/Salon.Core/PlanRun.cs`: `PlanTask.Merged` is the commit of the plan's branch that holds the task's work; `Discarded` says a rejected gate set it back. The times are those of the events `LandingRejected` and `PlanDeclined`; the folded state does not keep them.
> - `src/Salon.Engine/LandedWork.cs`: shows how a squashed landing carries work.
> - `PlanLandings.Land` in `src/Salon.Engine/PlanLandings.cs`, and `AppendAfterLanding` in `src/Salon.Engine/PlanSquashes.cs`: the two places where a landing comes to be recorded. The second finishes one that was cut off. Both then call `posts.Landed`.
> - `AddServer` in `src/Salon.Host/HostApp.cs`: where hosted services are registered over `IRepositorySource`. `src/Salon.Host/ReachSignIn.cs` has a `PeriodicTimer` that takes the `TimeProvider`: copy that for the daily run. `Salon.Host` writes no file (`HostSourceTests`), so the sweep itself is a class of `Salon.Engine` and the host only calls it.
>
> Settled
> - A task of a plan merges into the plan's branch before the person sees the gate, so its being merged does not remove its pictures. They go once a landing of its plan holds `PlanTask.Merged`.
> - Judge that from the landing's own commit: what is behind `LandingMerged.Stretch`, or behind `Commit` where there is no `Stretch`. The squash commit on the repository's branch does not have the task's merge behind it. A task that merged after the landing's commit was fixed is not in it, and keeps its pictures.
> - A task that mends the plan's branch is a task of the plan too.
> - The 7 days are counted from the time of the event that ended the task or set it back, as its log has it, and never from a file's time. For a task of a plan whose work was merged, that is the time of `LandingRejected` or `PlanDeclined`. Now comes from the `TimeProvider` given.
> - A task that was retried within the 7 days has not ended and keeps its pictures. So does one that waits, is escalated, or whose merge is held.
> - Where something is not known (a log that cannot be read, a commit that is not there, a lock that is not free), the pictures stay until the next sweep.
> - The sweep appends to no log and touches nothing else in a task's folder: not `record.json`, not `sources/`. It opens no log of a task that has no `looks/`.
> - A sweep that fails for one task or one repository goes on with the others. It fails no task's end, no landing and no server start, and does not hold up the start. The server sweeps every repository it lists.
> - A salon process that runs inside a step removes nothing, as `RecordsWritable` has it for `record.json`.
>
> Tests
> - For plans and landings copy the fixture of `tests/Salon.Engine.Tests/PlanSquashLandingTests.cs` (`Shown`, `Show`, `Approve`); it lands squashed with `Squashing` and by a merge with `DefaultConfig`. For a task's record and lock see `TaskRecordTests.cs` beside it. For kept pictures see `LookToolTests.cs`.
> - `HandTime.cs` there moves the date by hand with `From`, but its timers serve no period, so test the 7 days by calling the sweep, not through a `PeriodicTimer`.
> - Cover: each case of the step's line; both kinds of landing; a landing that was cut off and finished later; a task of a later gate when an earlier gate lands; a rejected gate and a declined plan, just before and after 7 days; a task retried after it was declined; a merge that is held; a lock held by another; a folder that cannot be removed the first time and goes the next; and that the server sweeps when it starts.
>
> Documents
> - `AGENTS.md`, "Invariants": "Only the driver writes under `tasks/`" has one exception, `record.json`. Add this one, and name the test that holds it. Change no other invariant.
> - `docs/salon/manual/architecture.md`, "Project state": "Once a task has started, salon does not delete its folder or its records, apart from `record.json`" needs the same exception, and the paragraph on `looks/` needs to say when pictures go. Do not say that the page shows pictures: it does not yet.
>
> Done when accepted work leaves no `looks/`, work that waits on someone keeps it, everything else in the task's folder is as it was, and both documents say so.
>
> The step's line, as the user approved it: **Remove pictures once accepted.** A sweep in `src/Salon.Engine` removes the `looks/` folder of each task that is due, by the rules under "The author's choices": a task of no plan when approved and merged or finished with nothing to merge; a task of a plan when the plan's log holds a landed landing whose commit holds the task's merge (the squash commit on the repository's branch does not hold the merge); a declined or given-up task, and a task of a plan declined or set back, 7 days after. The sweep runs after a task ends, after a landing lands, and when `serve` starts and once a day after. A task that waits, escalates, or whose merge is held keeps its pictures. A folder that cannot be removed is tried again and fails nothing. The sweep removes a folder under the task's lock. The invariant of `AGENTS.md` that says "Only the driver writes under `tasks/`" gains the exception that salon's sweep removes a task's `looks/`, under the task's lock. In `docs/salon/manual/architecture.md` ("Project state"), the line saying that salon deletes nothing of a started task's folder apart from `record.json` gains the same exception for `looks/`, and the same document says when pictures go. Tests use a fixed `TimeProvider` and catch: pictures removed before a plan's landing, pictures removed from a task retried inside 7 days, and pictures never removed.
>
> This is step SAL-PL-102b of the plan in docs/salon/plans/SAL-PL-102-approval-summaries-and-kept-looks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-102b: salon now removes a task's `looks/` folder once its pictures are no longer needed. I ticked the step in the plan.  **What changed** - The rules are in a new class, `src/Salon.Engine/LookSweep.cs`. - The sweep runs when a task ends, after a landing (including one that was cut off and finished later), and in `serve` at start and once a day. - It removes only `looks/`, under the task's lock. It appends to no log and writes no record. - If a removal fails partway, `.gitignore` stays, so the remaining pictures stay out of git until a later sweep. - `AGENTS.md` and the manual's "Project state" section now describe the exception and say when pictures go.  **Checks** - The build passed. - The Core, Engine and Host tests passed with the check's filter, which leaves out the `process`, `slow`, `live` and `flaky` tiers. - The new test that the server sweeps when it starts is in the `process` tier, so the check step won't run it. I ran it separately and it passed.  **Not verified** - The once-a-day run has no test; only the sweep at start does. - I did not run most of the `process` tier or the other excluded tiers.  **For you to look at** - **One edge case:** if a task with no plan stops after its approved outcome is recorded but before its merge is recorded as done or held, it reads as "nothing to merge". The next sweep would remove its pictures even though it isn't merged. This follows how salon already decides that a task has ended. - **A file outside the step's list:** the plan lists only `HostApp.cs` for the host. I put the daily and start-up run in its own file, `src/Salon.Host/LookSweeps.cs`, and register it from `HostApp.cs`, so expect it to be reported at the gate. | 352351 | c601f3df |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Approved work with no merge recorded loses its pictures   src/Salon.Engine/LookSweep.cs, IsDue: for a task of no plan, `over` is true for Finished + Approved + `Merge == null` (only `Merge is { Done: false }` is kept out), EndedUnmerged is false for an approved task, and `state.Plan is null` then returns true. So the pictures go at once.      That state does not mean 'nothing to merge'. In Driver.cs, Settle calls MergeBack for an approved task, and MergeBack records `Merged` where there is nothing to merge and `MergeHeld` where it cannot merge. Approved with no merge event therefore means the finish was cut off: a crash, or Settle throwing before MergeBack ended. Driver.MergeAsync exists to finish it, and MergeSafetyTests stages it twice (An_approved_task_with_no_merge_in_its_log_is_not_merged_by_resuming_it_but_is_by_merge, and Merging_an_approved_task_whose_outcome_was_never_recorded_settles_it_first...). Its merge can still be held or reopened. Nobody holds the lock after a crash, so the sweep as the server starts, the very next thing to run, deletes the pictures for good.      The task says such pictures go once the task is approved and merged, and that they stay where something is not known. The author named this as an edge case that follows how salon decides a task has ended; that rule decides what is shown, this one deletes.      Fix: let an approved task of no plan be due only where a done merge is recorded (state.IsMerged). Add a first-tier test to LookSweepTests: approve a task, drop `outcomeRecorded` and `merged`/`mergeHeld` from its log as MergeSafetyTests.DropEvents does, sweep, and expect the pictures to be there; then merge, and expect them gone. Found by reading; not reproduced. - follow-up: Work set back after an earlier gate may keep its pictures   src/Salon.Core/PlanRun.cs sets LandedTasks = Tasks.Count when a landing merges, counting tasks dispatched but not yet merged, and LandingRejected marks Discarded only from that index on. A plan task dispatched before gate 1 landed, merged after that landing's commit was fixed, and then set back by a rejected gate 2 is therefore not Discarded. LookSweep.IsDueOfPlan finds no landing that holds its merge and no setBack time, so its pictures stay until the plan is declined or a later landing holds the merge. The cause is the existing fold, not this change, and it errs towards keeping. Inferred from reading, not reproduced. - unverified: The once-a-day sweep has no test   LookSweeps' second and later rounds (PeriodicTimer of one day in src/Salon.Host/LookSweeps.cs) are run by no test; the author says so too. Reading finds the loop right. To see it: leave `salon serve` running for over a day with a task given up a little under 7 days before it started, and expect that task's looks/ folder to be gone after the first daily round, with the rest of its folder unchanged. | 389966 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-102b: salon now removes a task's `looks/` folder once its pictures are no longer needed. The step is ticked in the plan.  **What changed** - The rules are in a new class, `src/Salon.Engine/LookSweep.cs`:   - A task of no plan loses its pictures once its merge is recorded as done, which includes having nothing to merge.   - A plan's task loses them once a landing that holds its merge has landed.   - A declined or given-up task, or a task of a plan declined or set back, loses them 7 days after.   - A task that is running, waiting, escalated or has its merge held keeps them. - The sweep runs when a task ends, after a landing (including one that was cut off and finished later), and in `serve` at start and once a day. - It removes only `looks/`, under the task's lock. It appends to no log and writes no record. - If a removal fails partway, `.gitignore` stays, so the remaining pictures stay out of git until a later sweep. - `AGENTS.md` and the manual's "Project state" section describe the exception and say when pictures go.  **The review's fault is fixed** A task of no plan that was approved, but cut off before its merge was recorded, would have lost its pictures at the next sweep. It now keeps them until it is merged. The new test for this fails without the fix and passes with it. The manual says so too.  **Checks** - The build passed. - I ran the sweep's tests, the related merge, look, record and landing tests, and the source and text rule tests, with no tier filter. All passed, including the `process` test that the server sweeps when it starts, which the check step won't run. - I did not rerun the full first tier after this fix; the check step does that.  **Not verified** - The once-a-day run has no test; only the sweep at start does.  **Left as it is** - The review's follow-up: a plan task merged after an earlier gate's landing commit was fixed, then set back by a later rejected gate, may keep its pictures too long. This comes from how `PlanRun.cs` already marks discarded work, and it errs towards keeping. I have not reproduced it.  **A file outside the step's list:** the plan lists only `HostApp.cs` for the host. The start-up and daily run is in its own file, `src/Salon.Host/LookSweeps.cs`, registered from `HostApp.cs`, so expect it to be reported at the gate. | 74624 | fe299525 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The once-a-day sweep has no test   The later rounds of LookSweeps (the PeriodicTimer of one day in src/Salon.Host/LookSweeps.cs) are run by no test, as the author says; only the sweep at start is. I read the loop and found no fault in it. To see it: leave `salon serve` running for over a day with a task that was given up a little under 7 days before the server started. Expect that task's looks/ folder to be gone after the first daily round, and the rest of its folder unchanged. - follow-up: Work set back after an earlier gate may keep its pictures   This stands from the first review and is not caused by this change. src/Salon.Core/PlanRun.cs sets LandedTasks = Tasks.Count when a landing merges, which counts tasks dispatched but not yet merged, and LandingRejected marks Discarded only from that index on. So a plan task dispatched before gate 1 landed, merged after that landing's commit was fixed, and then set back by a rejected gate 2 is not marked Discarded. LookSweep.IsDueOfPlan then finds neither a landing that holds its merge nor a time it was set back, and its pictures stay until the plan is declined or a later landing holds the merge. It errs towards keeping. Inferred from reading, not reproduced. | 195888 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,563 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,564 tests passed

## Tool calls

- implement attempt 1: `read_file` 45, `search_files` 50, `list_files` 1, `build` 2, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 15, `search_files` 19, `test` 1
- implement attempt 2: `read_file` 8, `search_files` 12, `list_files` 1, `build` 1, `test` 2
- review attempt 2: `read_file` 6, `search_files` 8, `test` 1

## Session compressions

- implement attempt 1: 1
- review attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- unverified: The once-a-day sweep has no test   The later rounds of LookSweeps (the PeriodicTimer of one day in src/Salon.Host/LookSweeps.cs) are run by no test, as the author says; only the sweep at start is. I read the loop and found no fault in it. To see it: leave `salon serve` running for over a day with a task that was given up a little under 7 days before the server started. Expect that task's looks/ folder to be gone after the first daily round, and the rest of its folder unchanged. - follow-up: Work set back after an earlier gate may keep its pictures   This stands from the first review and is not caused by this change. src/Salon.Core/PlanRun.cs sets LandedTasks = Tasks.Count when a landing merges, which counts tasks dispatched but not yet merged, and LandingRejected marks Discarded only from that index on. So a plan task dispatched before gate 1 landed, merged after that landing's commit was fixed, and then set back by a rejected gate 2 is not marked Discarded. LookSweep.IsDueOfPlan then finds neither a landing that holds its merge nor a time it was set back, and its pictures stay until the plan is declined or a later landing holds the merge. It errs towards keeping. Inferred from reading, not reproduced."

## Files reported changed

- `AGENTS.md`
- `docs/salon/manual/architecture.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/LookStore.cs`
- `src/Salon.Engine/LookSweep.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanDeclines.cs`
- `src/Salon.Engine/PlanLandings.cs`
- `src/Salon.Engine/PlanSquashes.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/LookSweeps.cs`
- `tests/Salon.Engine.Tests/LookSweepTests.cs`
- `tests/Salon.Host.Tests/LookSweepsTests.cs`
