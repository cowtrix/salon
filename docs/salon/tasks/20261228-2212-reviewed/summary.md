---
task: 20261228-2212-reviewed
address: SAL-TK-1107
workflow: reviewed
steps: SAL-PL-99c
stopped: reviewed
started: 2026-12-28T11:12:49Z
ended: 2026-12-28T11:30:56Z
branch: sal/tk-1107
base: b76f4b1f8b6992bf8d6a5e5fef1b473e9789127a
tokens: 774974
by-model: claude-opus-5-6=180751, claude-sonnet-5-6=413472
budget: 0
---

# Task 20261228-2212-reviewed

## Task

> Your step's line says what is wanted. This says where it goes in the code, what SAL-PL-99a and SAL-PL-99b left to build on, and the traps found by reading the branch. It adds no work. No build or test was run to write it. Line numbers are of the branch as this was written.
>
> ## What is there to build on
>
> - `src/Salon.Engine/Driver.cs`: `RunChecks` (about 3418) is the pattern: it looks at the pause with `HoldsNow` before each check, lets a wait be given up only for a check's first run (`pausable: runs++ == 0`), and catches `WaitReleasedException`. `WatchWaitAsync` (about 3328) and `RunCheckAsync` (about 3356) do the giving up.
> - `Driver.CheckPlanBranchAsync` (about 2871) checks the branch after a task's merge. Today it returns at about 2880 under a pause and records nothing; it calls `RunCheckAsync` with `pausable` false.
> - `src/Salon.Engine/PlanBranches.cs`: `CheckRuns.RunAsync` already takes `starting` and `waiting`; `waiting` cancels only the waits for a turn or a claim. `RunChecksAsync` (about 579) does not pass it yet. The class already has `pauses` and `WatchEvery`. `CheckAsync`, `CheckLandingAsync`, `RunAsync`, `RunInWorktreeAsync`, `RecordStopped` and `AbortStamp` are the rest of the path.
> - `src/Salon.Engine/PlanRechecks.cs`: `BeginRecheck`, `BeginRecheckAll`, `RecheckAsync`, `PlanRecheck`.
> - `src/Salon.Engine/RunningChecks.cs` (`Begin`, `End`) and `src/Salon.Engine/PlanKept.cs` (`Resumed`, `CutShort`): passes are kept where the last run that is not a recheck was followed by `ChecksCutOff`. This works over several pauses as it stands.
> - `src/Salon.Engine/Pauses.cs`: `PauseHold.At` never throws; pauses that cannot be read count as held, with the reason in `Why`.
> - `src/Salon.Core/PlanRun.cs` (event types at the top, `LandingDue`, `Owed`, `Apply`), `src/Salon.Core/PlanChecks.cs` (`ChecksCutOff`, the event to copy), `src/Salon.Core/PlanSummary.cs` (about 240, the words for events), `src/Salon.Core/PlanDoing.cs` (about 275, 'Checks due' for `Owed`).
> - `src/Salon.Engine/PlanScheduler.cs`: `Owed` (about 141, with `_failed` and `Patience`), `CheckAsync` (149), and about 267, where a plan is added as owed.
> - `src/Salon.Host/PlanRunner.cs`: the owed loop in `RunOnceAsync` (about 217), `PausedTask` (150), and `ResumeAsync` (516), the pattern for asking once and then waiting `Patience`.
> - `src/Salon.Cli/TaskLauncher.cs`: `InterveneAsync` already maps `Intervention.Merge` to a detached `merge` of the task, which reaches `Driver.MergeAsync`. `src/Salon.Cli/MachineCommands.cs` shows how an `IPlanCommands` method calls it (`RetryTaskAsync`). If you add a method to `IPlanCommands`, `tests/Salon.Engine.Tests/OwnerNewsTests.cs` (about 619) asserts the exact list of its methods.
>
> ## Traps: stopping a run
>
> - Look at the pause before `Begin()`, and before a worktree is made. Otherwise a `ChecksBegun` says that a check ran, or waits its turn, which never started. Look before every check, also one that claims no resource.
> - `RunInWorktreeAsync` and `RunAsync` give null for an abort or a branch that moved, and the callers then call `RecordStopped`. A stop by a pause needs an end that can be told from those and does not reach `RecordStopped`.
> - Tell the pause's release from the cancellation of the caller, of an abort and of an overtaken run. An abort also pauses the node, so look at the cancellation first and the pause second. An abort stays as it is today.
> - Never cancel a command that runs. The second run of a check's failed tests belongs to the running check and is not given up.
> - A stop by a pause must not leave `PlanScheduler.CheckAsync` as an exception: that would mark the plan failed, log a warning and hold it for `Patience` after the resume.
> - If the last check ends, or a check fails, while the pause holds, nothing is left to start: the result is recorded as today.
>
> ## Traps: `ChecksHeld`
>
> - `DriveAsync` can call `CheckPlanBranchAsync` again in its loop. Append no second record while one stands for the commit.
> - Append it before `RunningChecks.End`, so that a process that dies between the two does not lose that the checks are due.
> - More than one merge can be held under one pause. Keep them by commit: a `BranchChecked` of a later commit does not clear an earlier one.
> - `Apply` ignores a `BranchChecked` with a task while `Rejected` stands (about 1708), and `LandingRejected` marks the tasks since the last landing `Discarded`. A hold recorded for such a task would never be cleared, and would be run in every round. Record none there.
> - `PausedBy()` throws where the pauses cannot be read. Use the look that counts them as held.
> - A log without the event reads as before.
>
> ## Traps: running them after the resume
>
> - `MergeAsync` can return with nothing recorded, since `CheckPlanBranchAsync` swallows some exceptions, and a detached start can succeed while the run fails later. Judge success by the record being gone, and otherwise wait `Patience` before the next try.
> - Ask whether the merged task itself is held (`PausedTask`), not only its plan and repository.
> - The run must not hold up the server's round, and must not be started twice while one is under way.
> - `PlanSchedule.Ready` does not change: held checks hold the landing only, not the next steps. A landing the person already approved still merges under a pause.
> - In `PlanDoing`, put it with the `Owed` case under the same condition.
>
> ## Traps: a recheck
>
> - Refuse before the checks' lock is taken. The refusal of `BeginRecheck` and `BeginRecheckAll` reaches the page through `src/Salon.Host/PlanMoves.cs` `RunChecksAsync`, as the exception's message.
> - `src/Salon.Cli/PlanCheck.cs` `RecheckAsync` (about 868) says "Not every run was recorded: it was aborted, or what it was for no longer stands." where a run gives nothing. `PlanRecheck` has to say that a pause ended it, so that the command can say so instead.
> - `RecheckAsync` goes through several failures one after another: look between them too.
>
> ## Tests to copy from
>
> - `tests/Salon.Engine.Tests/PlanChecksKeptTests.cs`: `Owing`, `Run` and the `Checks` runner cover all three reasons for a run, and record what ran on the plan's branch.
> - `tests/Salon.Engine.Tests/CheckStepPauseTests.cs`: `InMemoryPauses`, `CheckQueueTests.FakeQueue`, `PausedWhileRunning`, and the tests of a wait for a place, a wait for a turn and a pause that comes as a claim is granted.
> - `tests/Salon.Host.Tests/PauseHoldTests.cs`: the server's rounds under a pause and after it, for a repository and a plan (`The_checks_of_a_plans_branch_wait_through_a_pause_and_run_once_after_resume`, and the landing's test). Its `Asked` is a stand-in for `IPlanCommands`. The abort test there must go on passing.
>
> ## Docs
>
> - `docs/salon/concepts/SAL-CN-15-pause.md`, 'Rules': the safe point is now said to be "before the checks of a plan's branch or landing"; it becomes between them as well.
> - `docs/salon/manual/workflows.md`, 'What a run keeps over a restart': SAL-PL-99b put two paragraphs on a task's check step before "The result says which checks were kept from before the restart", which is about a plan's branch. Keep that sentence with the text on the branch's checks when you add the pause. Records and `plan show` say "Kept from before the restart" for a kept pass; leave those words, and let the manual say that a pause is meant too.
> - `docs/salon/manual/server.md`: 'A repository, plan, Desk or owner that is paused' says that no checks of the branch or landing run. 'Pause, resume, rescan and archive' (about 920) and 'How to stop' (about 1410) name only an agent's waiting job as what stops sooner than the next step; a check step does so too since SAL-PL-99b, so correct them while you are there.
> - `docs/salon/manual/commands.md`: about 116 (what a pause stops) and 'plan recheck' (about 718). `docs/salon/manual/page.md`: about 660 to 675.
>
> The step's line, as the user approved it: **Branch checks stop waiting on pause.** Under a pause that holds a plan, the checks of the plan's branch or landing that are not yet running do not start: a wait for a turn or a place ends, and no further check begins. The hold on branch checks covers `CheckPlanBranchAsync` in `src/Salon.Engine/Driver.cs`, which keeps looking at the pause of its own task, and the runs that `CheckAsync` and `CheckLandingAsync` of `src/Salon.Engine/PlanBranches.cs` make, which look at the pause of the plan and of the repository. A running check finishes. A run that a pause ends records no `BranchChecked`, `LandingChecked` or `ChecksStopped`, so that `RunningChecks.End` records `ChecksCutOff` and `Resumed` keeps the passed checks. Nobody is told of a run that a pause ended as of a failure. After a resume, the scheduler runs what is left of the checks after a taking in and of a landing's checks, as the scheduler does today. The checks of a task's merge need a record of their own. Where a pause holds those checks, before the first check or between two checks, `CheckPlanBranchAsync` records a new `ChecksHeld` event in the plan's log, with the commit and the task. `PlanState` keeps the record until a `BranchChecked` for the commit or a `LandingRejected`, and `PlanState.LandingDue` is false while a record stands. `PlanScheduler` counts a plan with such a record among the plans that are owed checks. `src/Salon.Core/PlanDoing.cs` says "Checks due" for a plan with such a record, as for other checks still to be run. Once no pause holds the merged task, the server (`src/Salon.Host/PlanRunner.cs`) runs the task's branch checks by the path of `salon merge` (`Driver.MergeAsync`), with nothing more from the person. The run is recorded with the reason `AfterTask` and the task's id, so that `Resumed` matches the run that the pause cut and runs only what had not passed. A run that cannot be made is tried again no sooner than other checks of a plan are. `BeginRecheck` and `BeginRecheckAll` in `src/Salon.Engine/PlanRechecks.cs` refuse under a pause that holds the plan, and say that the plan is paused. A recheck that waits when the pause comes gives up its place, records no `BranchRechecked` for the checks it did not run, and is not run by a resume. A recheck whose running check fails, or is the last check, records its result as today. `salon plan recheck` (`src/Salon.Cli/PlanCheck.cs`) says that the plan is paused, both when refused and when stopped while waiting. On the page, the refusal is answered below the toolbar as every move on a plan is (`docs/salon/styles/layout.md`, "A plan's move is answered in parts"), and a stopped run is drawn as a cut run is drawn today, so nothing new is drawn on the page. Tests in the pattern of `tests/Salon.Engine.Tests/PlanChecksKeptTests.cs` show that a running branch check finishes, that the waiting check leaves the queue without starting, that a resume runs only what had not passed, and that a recheck under a pause queues nothing. A test pauses a task's merge while the second check waits, and shows that after a resume the second check runs with nothing from the person, that the passed first check does not run again, and that no gate is shown before the checks have run. The step updates `SAL-CN-15`, `SAL-CN-6`, `docs/salon/concepts/SAL-CN-7-plan.md` under "Pause", `docs/salon/concepts/SAL-CN-10-gate.md` under "Rules" (a landing's checks also wait for the held checks of a task's merge), `docs/salon/manual/workflows.md` under "What a run keeps over a restart", and the rest of the manual where the manual speaks of checks of a branch or a recheck under a pause.
>
> This is step SAL-PL-99c of the plan in docs/salon/plans/SAL-PL-99-pause-releases-queued-jobs.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-99c` is built: a pause that holds a plan now stops the checks of its branch or landing that aren't running yet. The build passes, the selected tests pass, and the plan step is ticked.  **What changed** - **Waiting checks:** a running check finishes, a wait for a turn or a place ends, and no further check starts. A stopped run records no result, and a resume runs only what hadn't passed. - **Checks of a task's merge:** if a pause holds them, the new `ChecksHeld` event records it and no landing is due. After the resume, the server runs them the way `salon merge` does. - **Recheck:** it is refused under a pause, and one that is waiting gives up its place. - **Docs:** the concepts and the manual are updated. All changed files are within the plan's paths, apart from the plan document that `plan_step` ticked.  **One thing that behaves differently from what you might expect:** between two checks, the log records that the next check began before looking at the pause. Without that, the pass of the check that just finished was lost and it ran again after the resume. So a run stopped there names a check that never started. I didn't check how the page or `salon plan show` draws it.  **Tests** - I added `PlanChecksPausedTests`. - I changed two existing tests. `PlanChecksStoppedTests` now expects no landing result until a resume and a second run. `OwnerNewsTests` lists the new `MergeTaskAsync` method.  **Not verified** - The server's real start of `salon merge` for held checks was built but not run; the test uses a stand-in. - The `salon plan recheck` message and the refusal on the page weren't exercised. - I didn't run the full suite, or the process, slow, live or flaky tiers. | 413472 | f9579205 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Server's real `salon merge` for held checks not run   PlanChecksPausedTests stands in for the server's detached `salon merge` (its `Merging` class), so the real process start through TaskLauncher and MachineCommands was only read. To check it: with the server running, pause a plan while the second branch check after a task's merge waits for its turn, then resume. Expect the second check to run with nothing from you, the first to be shown as kept, and any gate to be put to you only after the result. - unverified: Recheck's pause words not seen at the CLI or page   I found no test that exercises the wording, only the code. To check it: run `salon plan recheck <plan>` on a paused plan with a failed check, and expect a refusal that names the pause. Then pause a plan while its recheck waits, and expect the message that the plan is paused, so what had not run was not run. On the page, expect the refusal below the toolbar. - follow-up: commands.md: kept checks also come from a pause   docs/salon/manual/commands.md:740 still explains "kept from before the restart" only by a run the server's end cut short. After this change a pause gives the same words, as workflows.md and page.md already say. | 361502 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,521 tests passed

## Tool calls

- implement attempt 1: `read_file` 61, `search_files` 45, `build` 2, `test` 5, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 31, `search_files` 9, `test` 1, 4 refused

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 167992, 168082
- refused: review attempt 1: `read_file` refused 4 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: Server's real `salon merge` for held checks not run   PlanChecksPausedTests stands in for the server's detached `salon merge` (its `Merging` class), so the real process start through TaskLauncher and MachineCommands was only read. To check it: with the server running, pause a plan while the second branch check after a task's merge waits for its turn, then resume. Expect the second check to run with nothing from you, the first to be shown as kept, and any gate to be put to you only after the result. - unverified: Recheck's pause words not seen at the CLI or page   I found no test that exercises the wording, only the code. To check it: run `salon plan recheck <plan>` on a paused plan with a failed check, and expect a refusal that names the pause. Then pause a plan while its recheck waits, and expect the message that the plan is paused, so what had not run was not run. On the page, expect the refusal below the toolbar. - follow-up: commands.md: kept checks also come from a pause   docs/salon/manual/commands.md:740 still explains "kept from before the restart" only by a run the server's end cut short. After this change a pause gives the same words, as workflows.md and page.md already say."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-15-pause.md`
- `docs/salon/concepts/SAL-CN-6-claim.md`
- `docs/salon/concepts/SAL-CN-7-plan.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksPausedTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksStoppedTests.cs`
