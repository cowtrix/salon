---
plan: SAL-PL-99
outcome: landed
approved: 2026-12-28T09:40:23Z
ended: 2026-12-28T11:52:29Z
branch: sal/pl-99
into: main
base: af9a3dc126073a4a7c00fec08f1bf582a0f6b258
tokens: 4255697
budget: 5531092
---

# Plan SAL-PL-99

Landed: its last gate, d, landed in main. At that landing these waited on the person to be marked done: SAL-PL-99e.

## Steps

- **a** **An agent's waiting job stops on pause.** Under a pause that holds the task, `StepTools` gives up every wait and place of the step that has run no command: a call under way, a place that `WaitingPlaces` keeps from an earlier call, and a wait for a check's turn. `StepTools` looks for the pause at least every `Driver.RunningPoll` for as long as the step's agent runs, not only while a call is under way. A call that asks for a place under the pause is not queued. A command already running finishes, and its result is recorded and answered. Once a pause has made a job give up or be refused and no command of the step still runs, the driver ends the agent's run without waiting for the agent. The driver then applies the put-back and scope rules, commits an author's work to the task's branch with ` (paused)` after the commit message, and records a new `StepHeld` event in `src/Salon.Core/Events.cs` in place of `StepFinished`. `TaskState` reads `StepHeld` as a step that waits to start from the new head, so the loop records `TaskPaused` and a resume runs the same attempt number again with no loop count. `PromptBuilder` tells the resumed author that a pause stopped the last attempt and that the working copy holds what was written. The task view shows the attempt as stopped by a pause, not as running, in the Step tab of the attempt and in the step's state in the Workflow tab. Nothing new is drawn there, and the rules of `docs/salon/styles/layout.md` under "A task's body" are kept. `StepSelection` counts a `StepHeld` event among the events of the attempt that the event names, `AttemptEvidence` tells of the start as held by a pause, and neither counts the attempt as passed or failed. `CitedLogs.Of` gains a case for `StepHeld`, so that `read_log` says that the attempt was stopped by a pause and not judged. An abort behaves as today. Tests on the simulated repository, in the pattern of `tests/Salon.Engine.Tests/ToolQueueTests.cs` and `TaskPauseTests.cs`, show that a running command finishes, that a waiting call leaves the queue and its command never starts, that a place kept after a waiting answer is given up, that uncommitted edits are in the working copy after a resume, and that a pause of one repository leaves another repository's places in a shared queue. The step updates `SAL-CN-15`, `SAL-CN-6` and `SAL-CN-2` in `docs/salon/concepts`, and `commands.md`, `server.md` and `page.md` in `docs/salon/manual` where those files describe pausing.
  Size: large. SAL-TK-1098 (1,656,608 weighted tokens): merged.
- **b** **A check step stops waiting on pause.** `RunChecks` in `src/Salon.Engine/Driver.cs` lets a pause end a wait for a turn or a place before every check of an attempt, and before the run of a failed check on the base commit (`SharedWithBaseAsync`). The token that a pause cancels covers waiting only and never a running command, so `CheckRuns.RunAsync` in `src/Salon.Engine/PlanBranches.cs` takes a token for the wait apart from the token for the command. A check already running finishes and its result is recorded, with the second run of its failed tests. Where checks are left to run, the driver records `StepHeld` in place of `StepFinished`, and where none is left the step finishes as today. A resumed attempt takes a result recorded before the pause as the result stands where the commit is the same and the check's command and settings are unchanged (as `PlanBranches.Marks` tells), runs only the checks with no such result, and runs the base comparison for a kept failure. The Step tab of the resumed attempt shows the kept results with the other checks. Nothing new is drawn there, and the rules of `docs/salon/styles/layout.md` under "A task's body" are kept. An attempt cut off in any other way runs all its checks again, as today. Tests in the pattern of `tests/Salon.Engine.Tests/TaskPauseTests.cs` and `CheckQueueTests.cs` show that a running check finishes, that a waiting second check leaves the queue without starting, that the resumed attempt does not run the passed check again, and that a pause at the moment a turn is granted does not kill the command. The step updates the documents in `docs/salon/concepts` and `docs/salon/manual` where the behaviour of a check step under a pause is described. The step also updates `docs/salon/manual/workflows.md`, "What a run keeps over a restart", which says that a task's own check step keeps nothing: a check step keeps what had passed before a pause.
  Size: large. SAL-TK-1105 (610,847 weighted tokens): merged.
- **c** **Branch checks stop waiting on pause.** Under a pause that holds a plan, the checks of the plan's branch or landing that are not yet running do not start: a wait for a turn or a place ends, and no further check begins. The hold on branch checks covers `CheckPlanBranchAsync` in `src/Salon.Engine/Driver.cs`, which keeps looking at the pause of its own task, and the runs that `CheckAsync` and `CheckLandingAsync` of `src/Salon.Engine/PlanBranches.cs` make, which look at the pause of the plan and of the repository. A running check finishes. A run that a pause ends records no `BranchChecked`, `LandingChecked` or `ChecksStopped`, so that `RunningChecks.End` records `ChecksCutOff` and `Resumed` keeps the passed checks. Nobody is told of a run that a pause ended as of a failure. After a resume, the scheduler runs what is left of the checks after a taking in and of a landing's checks, as the scheduler does today. The checks of a task's merge need a record of their own. Where a pause holds those checks, before the first check or between two checks, `CheckPlanBranchAsync` records a new `ChecksHeld` event in the plan's log, with the commit and the task. `PlanState` keeps the record until a `BranchChecked` for the commit or a `LandingRejected`, and `PlanState.LandingDue` is false while a record stands. `PlanScheduler` counts a plan with such a record among the plans that are owed checks. `src/Salon.Core/PlanDoing.cs` says "Checks due" for a plan with such a record, as for other checks still to be run. Once no pause holds the merged task, the server (`src/Salon.Host/PlanRunner.cs`) runs the task's branch checks by the path of `salon merge` (`Driver.MergeAsync`), with nothing more from the person. The run is recorded with the reason `AfterTask` and the task's id, so that `Resumed` matches the run that the pause cut and runs only what had not passed. A run that cannot be made is tried again no sooner than other checks of a plan are. `BeginRecheck` and `BeginRecheckAll` in `src/Salon.Engine/PlanRechecks.cs` refuse under a pause that holds the plan, and say that the plan is paused. A recheck that waits when the pause comes gives up its place, records no `BranchRechecked` for the checks it did not run, and is not run by a resume. A recheck whose running check fails, or is the last check, records its result as today. `salon plan recheck` (`src/Salon.Cli/PlanCheck.cs`) says that the plan is paused, both when refused and when stopped while waiting. On the page, the refusal is answered below the toolbar as every move on a plan is (`docs/salon/styles/layout.md`, "A plan's move is answered in parts"), and a stopped run is drawn as a cut run is drawn today, so nothing new is drawn on the page. Tests in the pattern of `tests/Salon.Engine.Tests/PlanChecksKeptTests.cs` show that a running branch check finishes, that the waiting check leaves the queue without starting, that a resume runs only what had not passed, and that a recheck under a pause queues nothing. A test pauses a task's merge while the second check waits, and shows that after a resume the second check runs with nothing from the person, that the passed first check does not run again, and that no gate is shown before the checks have run. The step updates `SAL-CN-15`, `SAL-CN-6`, `docs/salon/concepts/SAL-CN-7-plan.md` under "Pause", `docs/salon/concepts/SAL-CN-10-gate.md` under "Rules" (a landing's checks also wait for the held checks of a task's merge), `docs/salon/manual/workflows.md` under "What a run keeps over a restart", and the rest of the manual where the manual speaks of checks of a branch or a recheck under a pause.
  Size: large. SAL-TK-1107 (774,974 weighted tokens): merged.
- **d** **Land pause releasing queued jobs.** Judge from the three accounts whether a running job always finishes, whether a waiting job always leaves the queue without starting, and whether nothing an author wrote can be lost by a pause.
  Landed 2026-12-28T11:52:29Z.
- **e** **Pause a busy repository.** With salon built from the landed work, run two tasks whose builds wait for each other, and pause the repository while one build runs and the other waits. See that the running build finishes, that the waiting build leaves the queue, that both tasks come to read Paused with no agent process left running, and that both go on after a resume. See that the edits that each agent made before the pause are in the task's branch.
  Not done.

## Mends

- SAL-TK-1108: merged.

## Landings

- 2026-12-28T11:51:22Z gate d: checks at e38690b05178. The advisory check 'process' failed, which did not hold the gate. It failed twice: the second run ran Salon.Host.Tests.TaskLockTests.A_second_driver_is_refused_with_the_holder_named_and_changes_nothing alone. Carried, not run there: 'build' passed at e38690b05178 (0 paths changed since); 'test' passed at e38690b05178 (0 paths changed since).
- 2026-12-28T11:51:57Z gate d: approved by cowtrix.
- 2026-12-28T11:52:29Z gate d: landed.

## Carried after a task's merge

- 2026-12-28T10:44:41Z checks of task 20261228-2041-reviewed's merge at 42098d3ed3c2. No check was run there. Carried: 'build' passed at 8585af645884 in task 20261228-2041-reviewed's check step (2 paths changed since); 'test' passed at 8585af645884 in task 20261228-2041-reviewed's check step (2 paths changed since).
- 2026-12-28T11:12:21Z checks of task 20261228-2146-reviewed-3's merge at b76f4b1f8b69. Carried, not run there: 'build' passed at d0962a07c197 in task 20261228-2146-reviewed-3's check step (2 paths changed since).
- 2026-12-28T11:31:05Z checks of task 20261228-2212-reviewed's merge at 5cc60e129b13. No check was run there. Carried: 'build' passed at f95792053b5a in task 20261228-2212-reviewed's check step (2 paths changed since); 'test' passed at f95792053b5a in task 20261228-2212-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

4,255,697 of 5,531,092 weighted tokens used: 3,161,667 by its tasks, 1,094,030 by its owner's turns.
- Approved with 5,531,092 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in docs/salon/concepts/SAL-CN-6-claim.md.
- The advisory check 'process' failed for the landing at gate d, which did not hold the gate. It failed twice: the second run ran Salon.Host.Tests.TaskLockTests.A_second_driver_is_refused_with_the_holder_named_and_changes_nothing alone.

By task, as each task's log shows it:

- SAL-TK-1098: refused 4, waited 1, review finding 1.
- SAL-TK-1105: refused 2, review finding 1.
- SAL-TK-1107: refused 2, review finding 1, compressed 1.
- SAL-TK-1108: none.
