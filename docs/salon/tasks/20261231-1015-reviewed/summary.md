---
task: 20261231-1015-reviewed
address: SAL-TK-1187
workflow: reviewed
steps: SAL-PL-105f
stopped: reviewed
started: 2026-12-30T23:15:08Z
ended: 2026-12-31T00:02:34Z
branch: sal/tk-1187
base: 2ecda09aa7396d724ac70f8d355ecf7addd947b9
tokens: 725779
by-model: claude-opus-5-6=168098, claude-sonnet-5-6=389583
budget: 0
---

# Task 20261231-1015-reviewed

## Task

> The merge queue is built and used by tasks of no plan and by landings. This step has a plan's tasks use it for the plan's branch. In `docs/salon/plans/SAL-PL-105-merge-queues.md`, "Decided", "The queue's rules" and "The author's choices" are settled; `docs/salon/concepts/SAL-CN-20-merge-queue.md` says how the queue works now. What is said of the code below comes from reading it on the plan's branch; nothing was run. The files are a start, not a limit.
>
> ## Where to start
>
> - `src/Salon.Engine/Driver.cs`:
>   - `TurnToMerge`: lets every task of a plan through (`State.Plan is not null`). This is the main change. `WaitBehindAsync`, `TryLeave`, `LeaveQueuesAsync`, `WaitToMergeAsync` and `OwnPlaces` are not tied to tasks of no plan.
>   - `DriveAsync`: the `RunStep` cases with `MendsApproved` and `PlanTurn`, the `Finish` cases, and the `default` branch. `ConflictBegun` sets `MendsApproved` for a plan's task too, so a mend cut off already asks `TurnToMerge` first, and a mend at the head skips `AdmitAsync`.
>   - `TakeInConflict` and `MergeIntoPlan`: the conflict's mend and the merge. `ReopenForConflict` is for tasks of no plan only.
>   - `PlanTurn` and `HeadsPlan`: a mend of a plan's conflict takes the place of its *plan*, under the plan's address, in the repository's queue. Keep that. The mend's own place, under the task's id, is in the plan's branch's queue.
> - `src/Salon.Engine/PlanScheduler.cs`, `Read`: its local `TakeIn` is every taking in that can move the branch, for a gate and for a step. The earlier `TakeIn(log)` call, where a conflict is recorded and the branch is no longer behind, only records that and moves nothing: it must still run.
> - `src/Salon.Engine/PlanBranches.cs`, `TakeIn(PlanLog, bool)`: decides and moves the branch under the append to the plan's log.
> - `src/Salon.Engine/MergeQueue.cs`: `Join`, `Leave`, `Read`, and `ReadWaited`, which leaves out places whose process has gone.
>
> ## Settled
>
> - The holder is the task's id, and the branch is the plan's branch from the plan's log (`PlanState.Branch`). A plan's task never asks for the repository's branch in its own name.
> - Take no place where the merge would be held for another reason than a conflict, as `MergeTarget` does for a task of no plan: the plan is not approved, declined or rejected, no longer has the task, its branch is checked out, or `Unauthorised`. The merge then says why, as today. A task that already waits stays in its queue, as now.
> - No data folder means no queue, and merging as today.
> - Pauses, forks' holds, `salon merge`, `salon resume` and a restart behave as they do for a task of no plan.
>
> ## Easy to miss
>
> - **Leave before the branch's checks.** In `DriveAsync`, `CheckPlanBranchAsync` runs between the merge and `LeaveQueuesAsync`. It does nothing for a task of no plan, but for a plan's task it runs the checks of the plan's branch. The place ends with the merge, so give it up before those checks; otherwise every other task of the plan waits for them.
> - **The look and the move must not cross.** If the scheduler looks at the queue, a task then becomes the head and reads the branch's tip, and the taking in moves the branch after that, `MergeIntoPlan` finds a conflict that nothing reopens, and the merge is held for the person. So ask about the queue inside `PlanBranches.TakeIn`'s append, not only before it. The task's side needs the same care: joining under the plan's log lock, or another way that closes the gap. The queue's lock is never held while a log's lock is asked for, so log first, then queue, is a safe order.
> - **`PlanScheduler.Branches()` is made with `dataFolder: null`,** so `PlanBranches` has no queue there. Hand it what it needs.
> - **A dead head must not put a taking in off for good.** Nothing removes a dead place until another holder joins that branch, and a taking in never joins. Count only places of living processes. A queue that cannot be read is not empty: put the taking in off and ask at the next look.
> - **A taking in put off is never a settled reading.** Being at the head moves no log and no branch, so `Read` must return settled as false there, or the plan is not looked at again. It is no failure either: it sets no `_failed` entry and does not cost a plan at a gate its place in the repository's queue.
> - **Steps that may start on the branch as it stands** (`PlanSchedule.StartsAsItIs`) still start while a task holds the head.
> - **A mend's merge clears the conflict and carries an approval** (`PlanBranches.MovedUnderMend`, `BranchTookIn`). Its wait in the plan's branch's queue must keep both, and its plan keeps its place in the repository's queue meanwhile.
>
> ## The page
>
> `FolderTaskFeed.Marked` sets `TaskView.Queued` by the task's id, whatever the branch, so a waiting task of a plan should be shown already. Prove it with a test beside those in `tests/Salon.Host.Tests/MergeQueueFeedTests.cs`, and change the drawing only if the test shows a gap.
>
> ## Tests
>
> - Copy the fixture and helpers of `tests/Salon.Engine.Tests/TaskMergeQueueTests.cs` for the driver (`Occupy`, `Free`, `Holders`, `Seen`, the `Probe` that holds a mend), and of `tests/Salon.Engine.Tests/LandingQueueTests.cs` for the scheduler, gates and a plan's mend (`Reach`, `Mend`, `Look`, `Queues`).
> - `A_task_of_a_plan_merges_into_its_plans_branch_past_the_queue` in `TaskMergeQueueTests` holds the repository's branch, not the plan's. It should stay true, as the proof that a plan's task does not wait for the repository's queue. Give it a name that says so.
> - Besides the tests the step's line names, cover: a second task that merges while the first one's checks of the plan's branch still run; a taking in that goes on when the head's process is dead; and a taking in put off that is made at a later look with no log or branch moved in between.
>
> ## Documents
>
> `SAL-CN-20` says "A task of a plan takes none": that sentence and the rules after it that speak only of tasks of no plan or of the repository's branch need the plan's branch. In `SAL-CN-9`, see "Taking in", "A task's own conflict" and "Conflicts and mends". Where `SAL-CN-2` or `SAL-CN-5` would then say something untrue of a plan's task, correct that too.
>
> The step's line, as the user approved it: **Plan tasks queue for their branch.** A task of a plan, a mend among them, takes a place for the plan's branch as a task of no plan does for the repository's (`SAL-PL-105b`), and keeps the place until `MergeIntoPlan` has merged. While a task holds the head, a taking in into the plan's branch is put off, and takes no place. A ready step that would start only after the taking in waits, and a step that may start on the branch as the branch is still starts. A holder of a plan's branch never asks for the repository's branch, so a landing that waits at its head for its mend cannot block the mend. "Under a pause" under "The queue's rules" holds for a plan's task as for a task of no plan. The step updates the merge queue's concept, `SAL-CN-9`, `SAL-CN-8` under "How the server starts steps" and `workflows.md`. Tests catch two tasks of one plan that conflict, where the second mends before the first has merged or mends twice; a taking in that moves the branch under a mending task; a plan at the head for the repository's branch whose mend never merges; an escalated task that blocks the rest; and a waiting task of a plan that the page does not show as waiting.
>
> This is step SAL-PL-105f of the plan in docs/salon/plans/SAL-PL-105-merge-queues.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A plan's tasks, mends included, now queue for the plan's branch and look for conflicts only at the head. While a task holds a place there, nothing is taken into that branch: steps that need the taking in wait, and the others still start. I ticked `SAL-PL-105f`.  The build passes, and so do the first-tier Engine tests (4,095), the Core tests (3,020) and the merge queue page tests.  **The code change** - **Queueing:** `Driver.TurnToMerge` no longer lets plan tasks through. - **Releasing the place:** it is now given up before the plan branch's checks run. - **No crossing:** a task joins the queue under the plan log's lock, and the taking in asks about the queue under the same lock. - **Page:** a new test shows a waiting plan task as waiting, so the drawing is unchanged.  **Changed outside the plan's file list** - `PlanLog.cs`: a new `Between` method does work under the log's lock without appending anything. - `TaskMergeQueueTests.cs`: renamed the existing plan-task test so it says what it proves. - `MergeQueueFeedTests.cs`: added the page test. - `TestEngine.Scheduler.cs`: a test helper, so existing tests can take in with no queue without each being edited.  **Not verified:** nothing ran against real git or separate salon processes, the slow and process test tiers didn't run, and I didn't look at the page.  **One thing to follow up:** `SAL-CN-8` says a plan task that conflicts with the plan's branch escalates, but `SAL-CN-9` says the task resolves it itself in most cases. That mismatch was there before this step, and I left it. | 389583 | 40298661 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Two comments still say the queue is for tasks of no plan   This change makes both untrue. `src/Salon.Core/Events.cs:670`, on `MergeQueued`: "The task, of no plan, is not the head of the queue"; a plan's task now records the same event. `src/Salon.Engine/Driver.cs:216`, on `Driver.MergeQueues`: "Where tasks of no plan take turns to merge". Drop "of no plan" from each. No behaviour depends on them, so the change is not failed for them. - follow-up: No test fails if the join leaves the plan log's lock   The gap between the scheduler's look and the task's join is closed by two things: `PlanLog.Between` around `Join` in `Driver.TurnToMerge`, and `Queued` asked inside the append in `PlanBranches.TakeIn`. By reading, both are right, and the order is always log, then queue. But every test in `PlanBranchQueueTests` has the place taken well before the scheduler looks. Replacing `plan.Between(Join)` with `Join()`, or asking `Queued` before the append, would leave them all green. A first-tier test could wrap `IMergeQueues`: hold the taking in at its queue read, start a task's join meanwhile, and assert that the join returns only after the branch has moved. - follow-up: SAL-CN-8 says a conflicting plan task escalates   `docs/salon/concepts/SAL-CN-8-plan-step.md:33`: "Work that conflicts with the plan's branch escalates the task before it ends." `SAL-CN-9`, "A task's own conflict", and `TakeInConflict` have the task resolve the conflict, at most twice, and escalate only where it cannot. The sentence was wrong before this task and the author reported it. It now directly follows the sentence this change edited about merging in turn. - follow-up: commands.md and SAL-CN-7 name only tasks of no plan   `docs/salon/manual/commands.md:179` says that under a pause "a task of no plan waits for the head of its merge queue first", and that `salon resume` of it lifts its pause and leaves the driving process to go on. `Driver.ResumeWaitingToMerge` now does this for a plan's waiting task too. `docs/salon/concepts/SAL-CN-7-plan.md:147` likewise names only a task of no plan as merging under a pause. Neither is false, but a reader would take a plan's task to behave otherwise. - unverified: Queueing between separate salon processes and real git   The tests run several drivers and the scheduler inside one process on the simulated repository. The process tier was not run by the author, the check or me. This change also moves the lock loop of `PlanLog.Append` into `Hold`, which every process that writes a plan's log uses. Before an install, run `dotnet test -m:1 --filter "Tier=process"` and expect it to pass. | 336196 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,075 tests passed

## Tool calls

- implement attempt 1: `search_files` 44, `read_file` 41, `build` 3, `test` 6, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 24, `search_files` 13, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 22 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Two comments still say the queue is for tasks of no plan   This change makes both untrue. `src/Salon.Core/Events.cs:670`, on `MergeQueued`: "The task, of no plan, is not the head of the queue"; a plan's task now records the same event. `src/Salon.Engine/Driver.cs:216`, on `Driver.MergeQueues`: "Where tasks of no plan take turns to merge". Drop "of no plan" from each. No behaviour depends on them, so the change is not failed for them. - follow-up: No test fails if the join leaves the plan log's lock   The gap between the scheduler's look and the task's join is closed by two things: `PlanLog.Between` around `Join` in `Driver.TurnToMerge`, and `Queued` asked inside the append in `PlanBranches.TakeIn`. By reading, both are right, and the order is always log, then queue. But every test in `PlanBranchQueueTests` has the place taken well before the scheduler looks. Replacing `plan.Between(Join)` with `Join()`, or asking `Queued` before the append, would leave them all green. A first-tier test could wrap `IMergeQueues`: hold the taking in at its queue read, start a task's join meanwhile, and assert that the join returns only after the branch has moved. - follow-up: SAL-CN-8 says a conflicting plan task escalates   `docs/salon/concepts/SAL-CN-8-plan-step.md:33`: "Work that conflicts with the plan's branch escalates the task before it ends." `SAL-CN-9`, "A task's own conflict", and `TakeInConflict` have the task resolve the conflict, at most twice, and escalate only where it cannot. The sentence was wrong before this task and the author reported it. It now directly follows the sentence this change edited about merging in turn. - follow-up: commands.md and SAL-CN-7 name only tasks of no plan   `docs/salon/manual/commands.md:179` says that under a pause "a task of no plan waits for the head of its merge queue first", and that `salon resume` of it lifts its pause and leaves the driving process to go on. `Driver.ResumeWaitingToMerge` now does this for a plan's waiting task too. `docs/salon/concepts/SAL-CN-7-plan.md:147` likewise names only a task of no plan as merging under a pause. Neither is false, but a reader would take a plan's task to behave otherwise. - unverified: Queueing between separate salon processes and real git   The tests run several drivers and the scheduler inside one process on the simulated repository. The process tier was not run by the author, the check or me. This change also moves the lock loop of `PlanLog.Append` into `Hold`, which every process that writes a plan's log uses. Before an install, run `dotnet test -m:1 --filter "Tier=process"` and expect it to pass."

## Files reported changed

- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/concepts/SAL-CN-20-merge-queue.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `tests/Salon.Engine.Tests/PlanBranchQueueTests.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
- `tests/Salon.Engine.Tests/TaskMergeQueueTests.cs`
- `tests/Salon.Engine.Tests/TestEngine.Scheduler.cs`
- `tests/Salon.Host.Tests/MergeQueueFeedTests.cs`
