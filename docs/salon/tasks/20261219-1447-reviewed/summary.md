---
task: 20261219-1447-reviewed
address: SAL-TK-614
workflow: reviewed
steps: SAL-PL-52j
stopped: reviewed
started: 2026-12-19T03:47:40Z
ended: 2026-12-19T04:13:52Z
branch: sal/tk-614
base: 7ada9e641fa9fd5dda7cb72f8aae80ed6f0d7025
tokens: 617717
by-model: claude-opus-5-5=147411, claude-sonnet-5-5=322895
budget: 0
---

# Task 20261219-1447-reviewed

## Task

> This is plan SAL-PL-52: pause, resume and abort. Read the plan first: `docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md`, especially "Decided" and "The author's choices". The concept is `docs/salon/concepts/SAL-CN-15-pause.md`. `salon pause`, `salon resume` and `salon abort` are built. This step mends the faults that their reviews found.
>
> Where the code is:
> - `src/Salon.Engine/PauseMoves.cs`: `Resolve`, `Pause`, `Abort`, `Record(id, cut)`, `ResumeAsync`, `Under`.
> - `src/Salon.Engine/ProcessEnder.cs`: `IProcessEnder.End`, which ends a process and what it started.
> - `src/Salon.Cli/Program.cs`: `Pause`, `Abort` and `ResumeNodeAsync` (near line 434).
> - `src/Salon.Host/SpecialistCommands.cs`: the page's pause and resume of a Specialist, through `PauseMoves`.
> - `src/Salon.Engine/PlanScheduler.cs` (`CheckAsync`) and `PlanBranches.cs` (`RunInWorktreeAsync` and `Aborts`, near lines 437 to 475): the checks of a plan's branch or landing.
>
> What is wanted:
>
> 1. **`salon resume` gives the true reason.** `ResumeNodeAsync` catches every exception where one word is given, and passes the command on as the resume of a task. With an unreadable `specialists.json`, `salon resume repository` then speaks of a task called `repository`. Give the reason, as `salon pause` does. Keep what `salon resume <task-id>` does today for a task, including its own refusals.
>
> 2. **A refusal is told by its kind.** `ResumeNodeAsync` tells refusals apart by how their text begins (`StartsWith`, near line 458). Have `Resolve` say which refusal it is, as a type, and use that.
>
> 3. **An unreadable task is named.** Where a task's own `events.jsonl` cannot be read, `TaskStates.Read` gives null and `Under` leaves the task out, so `salon pause repository` and `salon resume repository` say nothing of it and exit 0. Name each such task, still see to the others, and let the exit code say that one failed, as it does for other tasks that could not be seen to. Such a task's plan and Specialist cannot be known, so this is for the repository only.
>
> 4. **A Specialist's pause or resume can be repeated.** `SpecialistControls` refuses with "is already paused" or "is not paused" before any task is looked at. Pausing or resuming a Specialist again must go through its tasks again, as it does for a plan, from the command and from the page. Other refusals of a Specialist, such as one that is archived, stay. `Abort` already gets past "already paused".
>
> 5. **An abort that leaves something running.** `End` returns false where the driver is gone but something it started is not. `Abort` then skips `Record(id, cut: true)`, so the driving mark stays, and a second abort records `DriverDied` and succeeds while the leftover may still run. Wanted instead:
>    - Once the driver is gone the task is recorded as stopped by the abort, never as `driverDied`, also when that happens only at a second abort.
>    - What is left is named, and the command fails.
>    - A second abort tries again to end what is left, and names it and fails while it runs. The driver is gone by then, so what is left has to be remembered with its process id and start time. Never end a process by its id alone, since an id is reused.
>    - Processes that are spared, such as the server and work outside the node, are not counted as left.
>    - See to the same fault for the turn of a Desk, an owner or a Specialist.
>
> 6. **An abort just as a check begins.** `PlanScheduler.CheckAsync` asks whether the plan is paused, and `RunInWorktreeAsync` reads the abort stamp it compares with only later. An abort between the two becomes the starting value and is missed. Read the stamp before asking about the pause, and hand it down. The same holds for every other caller of `RunInWorktreeAsync`. A plain pause still lets a running check finish.
>
> Out of scope: the page's views, `src/Salon.UI` and `src/Salon.Mock`, which step SAL-PL-52k is changing at the same time, the toolbar (step SAL-PL-52g), and `src/Salon.Cli/StatusCommand.cs`.
>
> Done when the solution builds, all existing tests pass, `docs/salon/manual/commands.md` says what the commands now do, and new tests show each of the six points above, and also:
> - a check that the server runs, started through `PlanRunner`, cancelled by an abort and run again after Resume;
> - `salon plan recheck` cancelled by an abort;
> - a task that a Specialist's first resume could not start, started by a second resume.
>
> The task's own checks run only the first tier of tests. Run the process tier for what you touch too, including the tests of `salon resume`, `salon resume --keep-pause`, `salon merge` and `ProcessEnderTests`, and say in your account what ran and how it went.
>
> The step's line, as the user approved it: **Pause, resume and abort failures mended.** `salon resume <target>` gives the reason where a target cannot be resolved, such as an unreadable `specialists.json`, as `salon pause` does, and no longer takes the target for a task's id. Which refusal it was is told by its kind and not by how its text begins. `salon pause` and `salon resume` of a repository name each task whose own log cannot be read, and still see to the others. Pausing or resuming a Specialist again goes through its tasks again, as it does for a plan, so a task that its resume could not start is tried again. Where an abort ends a task's driver but not everything the driver started, the task is still recorded as stopped by an abort and never as `driverDied`, and a second abort tries again to end what is left and names it while it runs. An abort recorded just as a check of a plan's branch or landing begins cancels that check too. Tests cover each, and the cancelling of a check through the server and of `salon plan recheck`. Changes `src/Salon.Cli`, `src/Salon.Engine`, `src/Salon.Host` and tests; updates `docs/salon/manual/commands.md`.
>
> This is step SAL-PL-52j of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All six faults are fixed, and SAL-PL-52j is ticked. The solution builds and the first-tier tests pass.  **What changed** 1. **Resume's reason:** `salon resume` now gives the same reason as `salon pause` when it can't look up a target. A word that is certainly a task is still resumed as a task. 2. **Refusals by kind:** `Resolve` returns a typed refusal, so `ResumeNodeAsync` no longer matches on how the text begins. 3. **Unreadable tasks:** `pause repository` and `resume repository` name them, still see to the others, and exit with a failure. 4. **Repeating for a Specialist:** pausing or resuming again goes through its tasks again. A second resume starts a task the first one couldn't. 5. **Abort leftovers:** once the driver is gone, the task or turn is recorded as cut, never as `driverDied`. Anything still running is remembered with its process id and start time. Each later abort tries it again, and fails while it runs. 6. **Abort as a check begins:** the abort stamp is now read before asking about the pause, including by `salon plan recheck`.  `docs/salon/manual/commands.md` describes the new behaviour.  **Tests run** - **New tests:** they cover the six points and the three extra cases you listed. The server-check and `plan recheck` abort tests are marked process tier, because they wait on the real 2-second timer. - **Full first tier:** all passed. - **Process tier:** I ran these classes, and all passed on the final code or since their last change:   - `InterveneLauncherTests` (including `salon merge`)   - `PauseCommandLaunchTests` (including `resume --keep-pause`)   - `ProcessEnderTests`   - `AddressEngineTests`, `SummaryAndCliTests`, `TaskLockTests` and `HandOffTests` (including `salon resume`)   - `PlanRecheckTests`, `PlanChecksStoppedTests`, `PauseAbortTests`, `PauseMovesTests` and `PauseHoldTests`  **Not verified or left open** - The retry of leftover processes is only tested with a stand-in. No test makes the real `ProcessEnder` fail to end a child. - I didn't run the rest of the process tier. - An abort of the repository still says nothing about a task whose log can't be read, and doesn't end its driver. You asked for naming only on pause and resume, so I left it as a follow-up. | 322895 | 88b4760e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Abort of a repository is silent on an unreadable task log   `PauseMoves.Abort` does not call `NameUnreadable`. With a task whose `events.jsonl` cannot be read, `salon abort repository` names nothing of it and exits 0. That task's driver is also put in `others` (PauseMoves.cs:236-247), so it is spared and runs on. The task asked for the naming on pause and resume only, and commands.md says so, so this change is complete without it. The abort is where silence costs most, because a person believes everything has stopped. - follow-up: A child that cannot be opened is not counted as left   In `ProcessEnder.Gather`, a child for which `Held(id)` is null is skipped. `Held` gives null both where the process is gone and where the system refuses a handle to it (`Win32Exception`), so a live child salon may not open is neither ended, named nor remembered, and the abort succeeds. `Held` was like this before the change. `End` already asks `IsAlive` again for the root in the same case; `Gather` could do the same for a child. - follow-up: A damaged abort.left stops a running driver being ended   `PauseMoves.End` reads `abort.left` before it ends the holder, and `AbortLeft.Write` writes the file in place. If a write is cut off, each later abort of that task or turn says `not ended: <JSON error>` and leaves the live driver running until someone deletes the file, which the message does not name. Ending the holder first, or naming the file in the message, would mend it. - follow-up: No test opens a task or turn after an unrecorded abort   Two new branches have no test: `Driver.Open` appending `TaskPaused { Aborted = true }` in place of `DriverDied` where the `task.aborting` mark is there (Driver.cs, near line 1237), and `ConversationHost.RunTurnAsync` closing an open turn as aborted (near line 157). They cover an abort that failed to end the driver, which then goes, followed by a resume or a new turn instead of a second abort. Read through, both look right: `ResumeAsync` then records `TaskResumed` and goes on. The second-abort path is tested. - unverified: Real ProcessEnder with a child that survives the kill   The retry of leftovers is shown only with `FakeEnder`. `ProcessEnderTests` passes here with real processes, but covers only children that end, a spared child, a reused id and the asking process itself. That the real ender returns a surviving child with its start time was checked by reading only. | 294822 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,962 tests passed

## Tool calls

- implement attempt 1: `read_file` 31, `search_files` 39, `build` 5, `test` 4, `report` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 17, `build` 1, `search_files` 12, `test` 1, 6 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 6 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 3 times: "This file has 4 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Abort of a repository is silent on an unreadable task log   `PauseMoves.Abort` does not call `NameUnreadable`. With a task whose `events.jsonl` cannot be read, `salon abort repository` names nothing of it and exits 0. That task's driver is also put in `others` (PauseMoves.cs:236-247), so it is spared and runs on. The task asked for the naming on pause and resume only, and commands.md says so, so this change is complete without it. The abort is where silence costs most, because a person believes everything has stopped. - follow-up: A child that cannot be opened is not counted as left   In `ProcessEnder.Gather`, a child for which `Held(id)` is null is skipped. `Held` gives null both where the process is gone and where the system refuses a handle to it (`Win32Exception`), so a live child salon may not open is neither ended, named nor remembered, and the abort succeeds. `Held` was like this before the change. `End` already asks `IsAlive` again for the root in the same case; `Gather` could do the same for a child. - follow-up: A damaged abort.left stops a running driver being ended   `PauseMoves.End` reads `abort.left` before it ends the holder, and `AbortLeft.Write` writes the file in place. If a write is cut off, each later abort of that task or turn says `not ended: <JSON error>` and leaves the live driver running until someone deletes the file, which the message does not name. Ending the holder first, or naming the file in the message, would mend it. - follow-up: No test opens a task or turn after an unrecorded abort   Two new branches have no test: `Driver.Open` appending `TaskPaused { Aborted = true }` in place of `DriverDied` where the `task.aborting` mark is there (Driver.cs, near line 1237), and `ConversationHost.RunTurnAsync` closing an open turn as aborted (near line 157). They cover an abort that failed to end the driver, which then goes, followed by a resume or a new turn instead of a second abort. Read through, both look right: `ResumeAsync` then records `TaskResumed` and goes on. The second-abort path is tested. - unverified: Real ProcessEnder with a child that survives the kill   The retry of leftovers is shown only with `FakeEnder`. `ProcessEnderTests` passes here with real processes, but covers only children that end, a spared child, a reused id and the asking process itself. That the real ender returns a surviving child with its start time was checked by reading only."

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PauseMoves.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/ProcessEnder.cs`
- `src/Salon.Engine/TaskLock.cs`
- `tests/Salon.Engine.Tests/PauseAbortTests.cs`
- `tests/Salon.Engine.Tests/PauseMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksStoppedTests.cs`
- `tests/Salon.Engine.Tests/PlanRecheckTests.cs`
- `tests/Salon.Engine.Tests/ProcessEnderTests.cs`
- `tests/Salon.Host.Tests/PauseHoldTests.cs`
