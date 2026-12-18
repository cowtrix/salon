---
task: 20261219-0417-reviewed
address: SAL-TK-598
workflow: reviewed
steps: SAL-PL-52b
stopped: reviewed
started: 2026-12-18T17:17:50Z
ended: 2026-12-18T17:59:06Z
branch: sal/tk-598
base: 7b891a59d5dd5abd1aa6f85bd5ff153c89fd632e
tokens: 658805
by-model: claude-opus-5-5=113946, claude-sonnet-5-5=430913
budget: 0
---

# Task 20261219-0417-reviewed

## Task

> This is plan SAL-PL-52: pause, resume and abort. Read the plan first: `docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md`, especially "Decided" (choices 92–96) and "The author's choices".
>
> This step makes a task's driver obey a pause. Step SAL-PL-52a already built the rule and the store; this step uses them:
> - `src/Salon.Core/Pauses.cs`: `PauseNode`, `PauseSubject.Task(id, plan, specialist)`, `PauseHolds` with `Held`, `Own`, `Parents`, `Reasons` and `ResumeRefusal`.
> - `src/Salon.Engine/Pauses.cs`: `IPauses` and `PauseFile`. They are given through `PausesMaker` in `EngineServices.cs` and `Factories.cs`.
> - The concept is `docs/salon/concepts/SAL-CN-15-pause.md`.
>
> What is wanted:
>
> 1. **Driver (`src/Salon.Engine/Driver.cs`).** `Driver` already takes an `IPauses?`.
>    - Make it a required thing wherever the driver runs for real.
>    - Ask `IPauses.Look(repo, PauseSubject.Task(...))` before each agent step and each check step. `DriveAsync` already checks budgets there, before an agent step (`BudgetExceeded`); put the pause check beside that.
>    - Also ask while a task waits to start, waits for the machine (the resource queue), or waits for the provider's limit.
>    - Also ask before the checks a driver runs on a plan's branch.
>    - A step already under way runs to its end.
>    - When the task is held:
>      - record a log event saying it is paused;
>      - give it a state Paused in `Salon.Core`;
>      - keep its branch and worktree;
>      - let the driver go, as a budget stop does.
>    - A paused task does not count as running (SAL-CN-5).
>    - A pauses file that cannot be read stops new work with its reason, as a failure the person sees. Put this check outside the `catch (SalonSetupException)` blocks in `Driver.cs` (around lines 1153 and 1440) that swallow errors. It must not be read as "nothing is paused".
>
> 2. **Resume.**
>    - `ResumeAsync` drives a paused task on once nothing holds it.
>    - `salon resume <task-id>` (the `resume` path of `src/Salon.Cli`) first lifts the task's own pause.
>    - Where a parent holds the task, the resume is refused with `PauseHolds.ResumeRefusal`, which names the parent.
>    - The existing behaviour of `salon resume` on stalled tasks and tasks stopped at a budget or limit stays.
>
> 3. **Waits under a pause (Choice 93).**
>    - Approving a gate still merges.
>    - A retry, a send back, an answer or an added budget is recorded, but the next step does not run while the task is held. It runs after Resume.
>    - A paused task can be declined.
>    - Archiving a paused task is refused and asks the person to decline it first.
>
> 4. **Refusals.** `salon task` and a Specialist's dispatch are refused when a paused node holds the new task: the repository, the plan, or the dispatching Specialist. The refusal names the node.
>
> 5. **The Specialist's pause now holds its delegated tasks (Choice 95).** Remove every text that says running tasks go on, and say instead that its tasks stop at their next safe point. The texts are in:
>    - `src/Salon.Engine/SpecialistPictures.cs`
>    - `src/Salon.Host/SpecialistCommands.cs`
>    - `src/Salon.Mock/MockWorld.Specialists.cs`
>    - `src/Salon.Mock/Scenes.cs`
>    - `docs/salon/manual/server.md` ("Pause, resume, rescan and archive")
>
>    Grep `src` and `docs` for "Running tasks go on" to be sure none is left.
>
> 6. **Docs.**
>    - In `docs/salon/manual/commands.md`, update what `salon resume` now does and what `salon task` now refuses.
>    - Update `SAL-CN-2` (task: the Paused state) and `SAL-CN-3` (escalation: waits under a pause).
>    - Touch SAL-CN-15 only if it disagrees with what you built.
>
> Out of scope, done by later steps:
> - the server and `PlanRunner` holding ready steps and turns;
> - the `salon pause` and `salon abort` commands;
> - killing processes;
> - the page's views and toolbar.
>
> Do not change `src/Salon.Host/PlanRunner.cs`.
>
> `src/Salon.Engine/InMemoryPauses.cs` ships in the engine but is used only by tests. Use it in this step's first-tier tests. If it stays used only by tests, move it into a test helper under `tests/**`.
>
> Done when the solution builds, all existing tests pass, and new first-tier tests show each of these:
> - A task is paused before its next agent step and before its next check step, and also while it waits to start.
> - Its state is Paused and not stalled or running, and its worktree and branch are kept.
> - `salon resume <id>` lifts its own pause and drives it on.
> - The resume is refused, naming the parent, when the plan, the repository or the Specialist holds the task.
> - A gate's approval still merges.
> - A retry recorded while paused runs only after resume.
> - A paused task can be declined, and archiving one is refused.
> - `salon task` and a dispatch are refused under a paused node.
> - A corrupt `pauses.json` stops the driver with the file's reason.
>
> The step's line, as the user approved it: **Task driver stops at a pause.** `Driver` asks step SAL-PL-52a's rule before each agent step and check step, while a task waits to start or for the machine or the provider, and before the checks a driver runs on a plan's branch. A held task records that it is paused, shows the state Paused, keeps its branch and worktree, and its driver lets go. A paused task does not count as running (SAL-CN-5). `ResumeAsync` drives a paused task on once nothing holds it, and `salon resume <task-id>` lifts the task's own pause first; where a parent holds the task, the resume is refused and names the parent. Approving a gate still merges; a retry, send back, answer or added budget is recorded and the next step waits. A paused task can be declined, and archiving one asks to decline first. `salon task` and a Specialist's dispatch are refused under a paused node. A Specialist's pause now holds its delegated tasks, so no text of salon says any longer that running tasks go on: the step changes `docs/salon/manual/server.md`, `src/Salon.Engine/SpecialistPictures.cs`, `src/Salon.Host/SpecialistCommands.cs`, `src/Salon.Mock/MockWorld.Specialists.cs` and `src/Salon.Mock/Scenes.cs`. Changes `src/Salon.Core`, `src/Salon.Engine`, the `resume` path of `src/Salon.Cli`, and their tests; updates `docs/salon/manual/commands.md` for what `salon resume` now does and `salon task` now refuses, `SAL-CN-2` and `SAL-CN-3`.
>
> This is step SAL-PL-52b of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-52b is built and ticked in the plan: a task's driver now stops at a pause. The build and the selected first-tier tests pass. I left the full suite to the check step.  **What changed** - **Stopping:** the driver asks before each agent and check step, while a task waits to start, and before checks on a plan's branch. A step already under way finishes. The task then shows Paused and keeps its branch. - **Waiting for the machine:** a check step still queued for its first check is cancelled, and runs again after resume. An agent step's tool calls wait as before. - **Resume:** `salon resume <id>` lifts the task's own pause. It is refused, naming the parent, while the plan, repository or Specialist holds the task. - **Other actions:** a gate approval still merges, a retry waits for resume, and a paused task can be declined. Archiving one asks you to decline it first. `salon task` is refused under a pause. - **Texts and docs:** nothing in `src` or the manual says running tasks go on any more. I updated `commands.md`, `server.md`, SAL-CN-2 and SAL-CN-3. - **Tidying:** `InMemoryPauses` moved into the tests, its only users.  **Not verified** - No test covers a pause arriving while a check is queued for the machine. - No test runs a delegated task or a dispatch under a paused Specialist. The pause rule itself is tested for that case. - I added no separate test that the worktree is kept; the tests check the branch.  **Follow-up** A Specialist repeating a dispatch for a stalled task resumes it with `salon resume`, which would now lift that task's own pause. It can only happen once the `salon pause` command exists. It should be closed with SAL-PL-52d, since no agent is meant to resume anything. | 329827 | 6ec8a732 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test of a task held by its paused Specialist   The task's "Done when" list asks for first-tier tests showing that "the resume is refused, naming the parent, when the plan, the repository or the Specialist holds the task" and that "`salon task` and a dispatch are refused under a paused node". The plan case is covered in PlanSchedulerTests.A_paused_plan_holds_its_task_against_a_resume_and_takes_no_new_one, and the repository case in TaskPauseTests. No test covers the Specialist case. That is the one Choice 95 changes. The move also dropped `PausedSpecialists` from InMemoryPauses, so the test helper can no longer stand in for it. The author says so under "Not verified". The test can be written: PausesTests already pauses a Specialist through `SpecialistActivations` and `SpecialistControls` over a `PauseFile`. Use that with a driver to show two things. First, a task started with `TaskOptions.Specialist` is refused, naming the Specialist, while the Specialist is paused. Second, a task delegated by a Specialist that is then paused stops as Paused, and `ResumeAsync(liftPause: true)` is refused naming the Specialist. - to fix: RunCheckAsync's doc comment now sits on WatchWaitAsync   In `src/Salon.Engine/Driver.cs` (around line 2730), `WatchWaitAsync` was put between `RunCheckAsync` and its existing `<summary>` ("Runs one check in a folder… with none, nothing is recorded."). `WatchWaitAsync` now has two `<summary>` blocks, and `RunCheckAsync` has none. Move the old summary back onto `RunCheckAsync`, and document the new `release` parameter there. - to fix: The wait-for-the-machine watch is never awaited   In `RunCheckAsync`, `watch = WatchWaitAsync(release, waiting.Token)` is started and never awaited, and the `watch` variable is never read. `waiting` is cancelled only in the grant callback. The wait can end without a grant: the outer token is cancelled, or `CheckRuns` throws a `ResourceQueueException`. Then `waiting` is disposed by `using` without being cancelled, and the watch keeps reading the pauses file every `RunningPoll` for as long as the process lives. If a pause later comes, it calls `release.Cancel()` on a CTS that `RunChecks`' `using var release` has already disposed. That throws `ObjectDisposedException`, which the watch does not catch and nothing observes. Cancel `waiting` in a `finally` and await `watch`, or let the watch's life end with the call in some other way. - unverified: A check step cancelled while queued is not run again   `RunChecks` returns with the attempt left InProgress when a pause ends a wait for the machine, and the comment says a resume runs the step again. No test covers this path, as the author says. I did not trace how `ResumeAsync` treats that attempt: whether it reruns the attempt or records an interruption that counts against a loop. - unverified: Kept worktree is not asserted   The task asks for tests showing the worktree and branch are kept. The tests assert the branch only. `ResumeAsync` calls `RemoveWorkingCopiesUnder` before driving on, as it does after a budget stop. So "kept" holds only between the pause and the resume, and no test shows that. - follow-up: A Specialist's repeated dispatch could lift a person's pause   The author reports this. When a Specialist repeats a dispatch for a stalled task, `SpecialistDispatch` resumes it through `launching.Resume`. If that path reaches `salon resume`, it now passes `liftPause: true`, so an agent could lift a task's own pause. This can only happen once `salon pause` exists. It belongs with SAL-PL-52d. | 147590 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-52b is built and ticked in the plan: a task's driver now stops at a pause. The build passes, and so do the test classes I ran by name. I left the full first-tier suite to the check step.  **What holds now** - **Stopping:** the driver asks before each agent and check step, while a task waits to start, and before checks on a plan's branch. A step already under way finishes. The task then shows Paused, keeps its branch, and its driver lets go. - **Waiting for the machine:** a check step still queued for its first check is cancelled, and the same attempt runs again after resume, so it counts against no loop. An agent step's tool calls wait as before. - **Unreadable pauses file:** the driver stops with the file's reason. - **Resume:** `salon resume <id>` lifts the task's own pause. It is refused, naming the parent, while the plan, repository or Specialist holds the task. - **Other actions:** a gate approval still merges, a retry waits for resume, and a paused task can be declined. Archiving one asks you to decline it first. - **New tasks:** `salon task` and a Specialist's dispatch are refused under a pause. - **Texts and docs:** nothing in `src` or the manual says running tasks go on any more. `commands.md`, `server.md`, SAL-CN-2 and SAL-CN-3 are updated. - **Tidying:** `InMemoryPauses` moved into the tests, its only users.  **Since the review** - **Specialist tests:** a delegated task whose Specialist is paused stops as Paused, can't be resumed, and no new task can be dispatched. The dispatch is refused by the existing "Specialist … is paused" check. - **Queued check:** a new test covers a pause arriving while a check is queued for the machine. - **Code fixes:** the doc comment is back on `RunCheckAsync`, and the watch on the queue is now always cancelled and awaited. - **Flaky test:** the waiting-to-start pause test failed twice. The second time showed why: its polling blocked the second driver from writing its log. It now reads the log in shared mode and passed in the two runs after the fix.  **Kept worktree:** salon removes each step's working copy when the step ends, so a paused task has none to keep or to test for. The work is on its branch, which the tests check.  **Follow-up for SAL-PL-52d:** when a Specialist repeats a dispatch for a stalled task, salon resumes it with `salon resume`, which now lifts that task's own pause. This can only happen once `salon pause` exists, and no agent is meant to resume anything. | 101086 | e8f0d772 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: A pause that races a grant can cut a just-started check   In `RunCheckAsync` (`src/Salon.Engine/Driver.cs`), `WatchWaitAsync` can find a pause and call `release.Cancel()` just as the claim is granted. `release.Token` is also the token the check runs under, so the check that has just started would then be cancelled. `RunChecks` handles this the same way as a cancelled wait: `ran` is still false, so it returns with the attempt in progress, and a resume runs the attempt again. That looks consistent, but no test covers the race and I did not try to provoke it. - follow-up: A repeated Specialist dispatch could lift a task's own pause   Carried over, as the author reports. When a Specialist repeats a dispatch for a stalled task, salon resumes it through `salon resume`, which now passes `liftPause: true`. That could lift a pause the person set on the task. This can only happen once `salon pause` exists, so it belongs with SAL-PL-52d. | 80302 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,653 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,655 tests passed

## Tool calls

- implement attempt 1: `read_file` 63, `search_files` 45, `list_files` 2, `build` 1, `delete` 1, `test` 2, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 8, `search_files` 9, 2 refused
- implement attempt 2: `search_files` 14, `list_files` 1, `read_file` 11, `test` 7, `build` 1
- review attempt 2: `read_file` 5, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 4 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- repeated: implement attempt 1: `read_file` refused or broken off 3 times for the same selection: "src/Salon.Engine/Driver.cs"
- waited: 19 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: review attempt 2: `read_file` refused once: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- unverified: A pause that races a grant can cut a just-started check   In `RunCheckAsync` (`src/Salon.Engine/Driver.cs`), `WatchWaitAsync` can find a pause and call `release.Cancel()` just as the claim is granted. `release.Token` is also the token the check runs under, so the check that has just started would then be cancelled. `RunChecks` handles this the same way as a cancelled wait: `ran` is still false, so it returns with the attempt in progress, and a resume runs the attempt again. That looks consistent, but no test covers the race and I did not try to provoke it. - follow-up: A repeated Specialist dispatch could lift a task's own pause   Carried over, as the author reports. When a Specialist repeats a dispatch for a stalled task, salon resumes it through `salon resume`, which now passes `liftPause: true`. That could lift a pause the person set on the task. This can only happen once `salon pause` exists, so it belongs with SAL-PL-52d."

## Files reported changed

- `docs/salon/concepts/SAL-CN-2-task.md`
- `docs/salon/concepts/SAL-CN-3-escalation.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Planner.cs`
- `src/Salon.Core/SpecialistActivation.cs`
- `src/Salon.Core/SpecialistPicture.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Core/WorldView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/SpecialistDispatch.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Host/FreshCommands.cs`
- `src/Salon.Host/SpecialistCommands.cs`
- `src/Salon.Mock/MockWorld.Specialists.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/ITaskCommands.cs`
- `tests/Salon.Engine.Tests/DelegatedAuthorityTests.cs`
- `tests/Salon.Engine.Tests/InMemoryPauses.cs`
- `tests/Salon.Engine.Tests/PausesTests.cs`
- `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`
- `tests/Salon.Engine.Tests/TaskPauseTests.cs`
- `tests/Salon.UI.Tests/ArchiveTests.cs`
