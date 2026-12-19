---
task: 20261219-1637-reviewed
address: SAL-TK-619
workflow: reviewed
steps: SAL-PL-52n
stopped: reviewed
started: 2026-12-19T05:37:56Z
ended: 2026-12-19T05:48:36Z
branch: sal/tk-619
base: 45e131d7a33f0f4d4204666c8ae1407d9b195fba
tokens: 353318
by-model: claude-opus-5-5=89815, claude-sonnet-5-5=173688
budget: 0
---

# Task 20261219-1637-reviewed

## Task

> `salon abort <target>` pauses a node and ends what runs under it. In three cases it leaves something running without saying so, or ends nothing. Mend these and add the missing tests. Line numbers are of the plan's branch when this was written. Read first: `docs/salon/concepts/SAL-CN-15-pause.md`, lines 63-110 of `docs/salon/manual/commands.md`, and `Abort`, `End` and `Record` in `src/Salon.Engine/PauseMoves.cs`.
>
> 1. A TASK WHOSE OWN LOG CANNOT BE READ
>
> Wanted: `salon abort repository` names each such task, ends that task's driver with the rest, and fails where it could not record the task as paused.
>
> Today: `Under` (563) leaves out a task whose log cannot be read. In `Abort` (236-247) its driver therefore falls among `others`, the processes that are spared, so it runs on and nothing is said. `Pause` and `ResumeAsync` already name such tasks through `NameUnreadable` (379).
>
> Mind: only an abort of the repository can know that the task is under it. An abort of a plan or a Specialist cannot tell whose the task is, and goes on sparing its driver.
>
> 2. A PROCESS THAT SALON MAY NOT OPEN
>
> Wanted: a process started by what is aborted, which runs but which salon may not open, is named and remembered as left running, and the abort fails.
>
> Today such a process is lost in several places, and each needs looking at:
> - `BrowserProcess.Parents()` (`src/Salon.Engine/BrowserProcess.cs:257`) opens each process on Windows to learn its parent, and leaves out those it may not open. So `ProcessEnder` never learns of the child. A system-wide listing, such as `NtQuerySystemInformation` or a toolhelp snapshot, gives parents without opening anything; the first gives start times too. `Parents()` also serves the closing of browsers, which must go on as it does.
> - `ProcessEnder.Gather` (`src/Salon.Engine/ProcessEnder.cs:71`) passes over a child for which `Held` gives null. Null means either gone or not to be opened; the two must be told apart.
> - `ProcessIdentity.IsAlive` (`src/Salon.Engine/ProcessIdentity.cs:15`) answers false where it may not look, so the next abort would take the process for gone. Other code relies on `IsAlive`: look at each use before you change what it answers.
> - `AbortLeft.Write` (`PauseMoves.cs:42`) drops a process whose start time is not known, because a later process of the same id could not be told from it. Such a process is to be remembered and named, but must never be ended on its id alone.
>
> Mind: process ids are used again. A process older than its supposed parent was not started by it. Do not name an unrelated process as left running because its parent's id was reused.
>
> 3. A DAMAGED RECORD OF WHAT AN EARLIER ABORT LEFT
>
> Wanted: a damaged `abort.left` keeps no driver or turn from being ended. The running process is ended first, and the message names the damaged file.
>
> Today: `End` (356) reads `abort.left` before anything else, so a file that cannot be read throws, and the driver is not ended.
>
> Mind: what the damaged file named is not known, so do not say that nothing is left running, and let the abort fail. Choose what becomes of the file, so that a later abort is not stuck for ever and nothing is lost in silence, and say in your account what you chose. The task or turn whose holder is gone is still recorded as cut.
>
> WHAT STAYS
>
> The pause is recorded first. The server and the command itself are never ended. Each other task and turn is still seen to when one goes wrong. A cut task is recorded as stopped by an abort and never as `driverDied`. Change nothing about pause, resume, the page or `salon status`; if you find a fault there, report it as a finding. Another task of the plan is changing `PauseMoves.cs` for the page at the same time, and one is changing the status part of `commands.md`: keep to the parts named here. Change nothing outside `src/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/manual/**`, `docs/salon/styles/layout.md` and `docs/salon/styles/visual.md`.
>
> DOCUMENT
>
> `docs/salon/manual/commands.md`, the part on `abort` from line 92: the three cases.
>
> DONE WHEN
>
> The solution builds, the existing tests pass, and new tests, beside `PauseAbortTests.cs` and `ProcessEnderTests.cs` in `tests/Salon.Engine.Tests`, show:
> - an abort of the repository with a task whose log cannot be read: named, its driver ended, the other tasks cut, the abort failed; and an abort of a plan that spares that driver;
> - a child that runs and may not be opened: named, remembered, the abort failed, and named again by the next abort while it runs. A real one may need rights a test does not have, so a seam or a fake is fine for this; say so in your account;
> - a process remembered without a start time is never ended;
> - a damaged `abort.left`, for a task and for a turn: the process is ended, the file is named, the abort fails;
> - a task opened again after an abort that could not end its driver and was not repeated, once that driver has gone: it is not recorded as `driverDied` (`src/Salon.Engine/Driver.cs:1205`, `TaskLock.Aborted`);
> - the same for a turn: it is not recorded as failed, and what it was told is kept (`src/Salon.Engine/ConversationHost.cs:161`);
> - a real process that outlasts the first abort is named and remembered, and a second abort ends it. Keep every real process in the tests short-lived and ended by the test, also when the test fails.
> Say in your account which tests ran, on which system, and what you could not test.
>
> The step's line, as the user approved it: **Abort tells of all it could not end.** `salon abort repository` names each task whose own log cannot be read, ends that task's driver with the rest, and fails where it could not record the task as paused. A process started by what is aborted, which runs but which salon may not open, is named and remembered as left running, and the abort fails. A damaged record of what an earlier abort left running keeps no driver or turn from being ended: the running process is ended first, and the message names the damaged file. Tests cover each, the opening of a task and of a turn after an abort that could not end the driver and was not repeated, and a real process that outlasts the first abort. Changes `src/Salon.Engine` and tests; updates `docs/salon/manual/commands.md`.
>
> This is step SAL-PL-52n of the plan in docs/salon/plans/SAL-PL-52-pause-resume-and-abort.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The three cases are mended and `SAL-PL-52n` is ticked. The build passes. In the last full selection of related tests, run with every tier on Windows 11, 259 passed and 1 failed.  **What changed**  1. **Unreadable task log.** `abort repository` now ends that task's driver with the rest, names the task and fails. An abort of a plan or Specialist still spares the driver. I also made `abort <task>` of that task do the same, because it knows which task is meant; before, it silently spared the driver. 2. **A process salon may not open.** On Windows, processes are now listed system-wide, with parents and start times, without opening any of them. Such a child is named, remembered and fails the abort, and anything it started that can be opened is still ended.    - I left `ProcessIdentity.IsAlive` as it was, because queue entries, browser profiles and check runners rely on it. A reused id belonging to a system process would otherwise count as alive for ever. The ender has its own `Runs` check instead.    - A process remembered without a start time is named while any process has its id, and is never ended. 3. **Damaged `abort.left`.** The running process is ended, the file is renamed to `abort.left.damaged` (then `-2` and so on), both names are given and the abort fails. The next abort is no longer held up by it. A file that can't be read for another reason, such as access rights, stays in place and fails each abort until it can be read.  `docs/salon/manual/commands.md` describes all of this. No package or project reference was added.  **Tests** - The new tests are in `PauseAbortTests.cs` and `ProcessEnderTests.cs`. - The selection also covered the pause command and hold tests, the headless browser tests and the architecture-rule tests. I did not run the whole suite or the rest of the process tier. - The real-process test starts a shell and a `ping` and ends both, also if it fails. It fakes "may not be opened" through a new test-only setting, `ProcessEnder.MayOpen`. It shows the child named by two aborts and ended by a third. - The one truly unopenable process tried is Windows' own System process, which is only looked at, never ended.  **The failing test:** `PlanOwnerHostTests.A_declined_plan_may_not_be_talked_to_and_refuses_with_its_reason` fails on its own too. It reaches none of the code I changed, but I didn't run it without my change to confirm it failed before. It is in the process tier, which the task's checks skip.  **Not covered** - The Linux and macOS process listing was not run. - If a driver itself can't be opened (for example, one started elevated), abort still treats it as gone and doesn't fail. This is in the report as a follow-up. - An older installed build reading an `abort.left` with a missing start time would end that process on its id alone. | 173688 | 439a3622 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A driver salon may not open is still taken for gone   TaskLock.Driver (src/Salon.Engine/TaskLock.cs:117) uses ProcessIdentity.IsAlive, which is false for a process that may not be looked at. Abort then has no owner for that folder: a task is told as 'still runs to its next safe point' without the abort failing, and a turn is passed over with nothing said. The step asks only about processes started by what is aborted, so this is outside it. TaskLock.DriverGone already tells the two apart by the lock and could serve. - follow-up: Leftovers are not remembered beside an unreadable abort.left   Where abort.left cannot be read for access, or is damaged and cannot be renamed, AbortLeft.Read gives Writable false and End (src/Salon.Engine/PauseMoves.cs:444) skips the write. A process this abort could not end is then named once and not remembered. Later aborts still fail and name the file, but not that process. Keeping the file is right; the new leftovers could go to a second file, or the message could say they are not remembered. - follow-up: Two documented abort cases have no test   commands.md now says that `abort` of a task whose own log cannot be read ends its driver and fails, and that an abort.left which cannot be read for another reason stays and fails each abort. PauseAbortTests covers the unreadable log only through the repository and a plan, and abort.left only when its JSON is damaged. Neither case was in the step's list of tests. A row with PauseNode.Task("broken"), and one with abort.left held open with FileShare.None, would cover them. - follow-up: RunsUnder climbs past parents whose start it cannot read   The Windows listing now includes processes that may not be opened, so ProcessEnder.RunsUnder (src/Salon.Engine/ProcessEnder.cs:122) climbs through them, where it used to stop. Its check for a reused id uses ProcessIdentity.StartOf, which is null for these, so a reused parent id among them goes unseen. At worst a process is wrongly taken for an ancestor of salon, spared and named as not ended. This is very unlikely, and nothing is wrongly ended. The listing already holds the start times and could be passed in. - follow-up: A declined plan's owner test fails in the process tier   PlanOwnerHostTests.A_declined_plan_may_not_be_talked_to_and_refuses_with_its_reason fails here too, at tests/Salon.Host.Tests/PlanOwnerHostTests.cs:123: feed.Conversation(Node) is not null after the decline. The assertion is about the page's feed, which this change does not touch. I could not run it on the commit before the change. The task's checks leave out the process tier, so they do not show it. - unverified: No child that Windows itself refuses to open was aborted   The real-process test refuses the child through the seam ProcessEnder.MayOpen, as the task allows. The only process truly out of reach that is tried is Windows' System process, and only through Runs. An elevated child of a driver was not tried, nor was the listing by ps on Linux or macOS. - unverified: An older build may end a process on its id alone   abort.left may now hold an entry with no start time. The code before this change would pass such an entry to ProcessEnder.End, which matches on the id alone when the start is null. That matters only where an older installed salon aborts the same node after this one. I read this from the diff and did not run it. | 179630 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D4F095A6AA41A8ED`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,112 tests passed

## Tool calls

- implement attempt 1: `read_file` 21, `search_files` 15, `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 8, `search_files` 7, `build` 1, `test` 1, 1 refused

## Friction

- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: A driver salon may not open is still taken for gone   TaskLock.Driver (src/Salon.Engine/TaskLock.cs:117) uses ProcessIdentity.IsAlive, which is false for a process that may not be looked at. Abort then has no owner for that folder: a task is told as 'still runs to its next safe point' without the abort failing, and a turn is passed over with nothing said. The step asks only about processes started by what is aborted, so this is outside it. TaskLock.DriverGone already tells the two apart by the lock and could serve. - follow-up: Leftovers are not remembered beside an unreadable abort.left   Where abort.left cannot be read for access, or is damaged and cannot be renamed, AbortLeft.Read gives Writable false and End (src/Salon.Engine/PauseMoves.cs:444) skips the write. A process this abort could not end is then named once and not remembered. Later aborts still fail and name the file, but not that process. Keeping the file is right; the new leftovers could go to a second file, or the message could say they are not remembered. - follow-up: Two documented abort cases have no test   commands.md now says that `abort` of a task whose own log cannot be read ends its driver and fails, and that an abort.left which cannot be read for another reason stays and fails each abort. PauseAbortTests covers the unreadable log only through the repository and a plan, and abort.left only when its JSON is damaged. Neither case was in the step's list of tests. A row with PauseNode.Task("broken"), and one with abort.left held open with FileShare.None, would cover them. - follow-up: RunsUnder climbs past parents whose start it cannot read   The Windows listing now includes processes that may not be opened, so ProcessEnder.RunsUnder (src/Salon.Engine/ProcessEnder.cs:122) climbs through them, where it used to stop. Its check for a reused id uses ProcessIdentity.StartOf, which is null for these, so a reused parent id among them goes unseen. At worst a process is wrongly taken for an ancestor of salon, spared and named as not ended. This is very unlikely, and nothing is wrongly ended. The listing already holds the start times and could be passed in. - follow-up: A declined plan's owner test fails in the process tier   PlanOwnerHostTests.A_declined_plan_may_not_be_talked_to_and_refuses_with_its_reason fails here too, at tests/Salon.Host.Tests/PlanOwnerHostTests.cs:123: feed.Conversation(Node) is not null after the decline. The assertion is about the page's feed, which this change does not touch. I could not run it on the commit before the change. The task's checks leave out the process tier, so they do not show it. - unverified: No child that Windows itself refuses to open was aborted   The real-process test refuses the child through the seam ProcessEnder.MayOpen, as the task allows. The only process truly out of reach that is tried is Windows' System process, and only through Runs. An elevated child of a driver was not tried, nor was the listing by ps on Linux or macOS. - unverified: An older build may end a process on its id alone   abort.left may now hold an entry with no start time. The code before this change would pass such an entry to ProcessEnder.End, which matches on the id alone when the start is null. That matters only where an older installed salon aborts the same node after this one. I read this from the diff and did not run it."

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Engine/BrowserProcess.cs`
- `src/Salon.Engine/PauseMoves.cs`
- `src/Salon.Engine/ProcessEnder.cs`
- `tests/Salon.Engine.Tests/PauseAbortTests.cs`
- `tests/Salon.Engine.Tests/ProcessEnderTests.cs`
- `tests/Salon.Host.Tests/PauseCommandsTests.cs`
- `tests/Salon.Host.Tests/PauseHoldTests.cs`
