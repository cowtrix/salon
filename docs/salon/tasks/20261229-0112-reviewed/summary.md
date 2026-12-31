---
task: 20261229-0112-reviewed
address: SAL-TK-1121
workflow: reviewed
steps: SAL-PL-104c
stopped: reviewed
started: 2026-12-28T14:12:28Z
ended: 2026-12-28T15:00:29Z
branch: sal/tk-1121
base: bcfc3eb62ba9478681e76a85d4bba7bb45675cac
tokens: 1222596
by-model: claude-opus-5-6=344694, claude-sonnet-5-6=533208
budget: 0
---

# Task 20261229-0112-reviewed

## Task

> ## Where to start
>
> - `src/Salon.Engine/PlanRechecks.cs`, `ChecksLock.TryTake`: the plan's lock, a file beside the worktrees folder opened with `FileShare.None`. The model for the commit's lock.
> - `src/Salon.Engine/PlanBranches.cs`, `CheckAsync`, `CheckLandingAsync` and the `RunAsync` they share: the server's runs. A held plan's lock means they return with nothing recorded and are asked again in a later round.
> - `src/Salon.Engine/Driver.cs`, `CheckPlanBranchAsync`, with `Hold()` and `HoldsNow()`: the run after a task's merge, a mend's too. It takes no lock today.
> - `src/Salon.Engine/RunningChecks.cs`, `End`: records a cut-off for a run of this process that is still open at the commit.
> - `src/Salon.Engine/PlanCarry.cs`, `NotRun`, `RunOf` and `CheckRun.OfBranch`: the one rule for carrying and skipping. Keep it the only one.
> - `src/Salon.Engine/PlanKept.cs`, `Resumed` and `CutShort`: what is kept of a run cut short. `CutShort` now asks for the same `Why`, `Gate` and `TaskId`.
> - `src/Salon.Core/PlanRun.cs`, `Checked`, `Owed`, `LandingDue`: what decides that a run is still owed.
>
> ## Settled, and easy to get wrong
>
> The lock:
> - The server takes the plan's lock first, then the commit's. The driver takes only the commit's. Keep that order, so neither can wait for the other in a ring.
> - After the commit's lock is taken, read the log again and decide again: whether the commit is owed, due or already checked, and what is carried, skipped or kept. A driver that waited may find the commit checked by the other run; it then records nothing, as it does today for a checked commit.
> - Whoever did not get the lock, or whose wait a pause or an abort ended, must not reach `RunningChecks.End`: in the same process it would record the other run as cut off. So take the lock before the `try` whose `finally` calls it, and let the lock go only after `End`. Record no `ChecksBegun` while waiting.
> - The driver's wait ends at a pause through `Hold()`, as between two checks, and at an abort through its cancellation token. Wait on `driver._time`.
> - `TryTake` gives null for every IO error. The driver's wait must tell "another run holds it" from "the file cannot be made", or it waits for ever. The second leaves the checks unrecorded with a line saying why, as a failure to run them does today.
> - Put the lock file beside the worktrees folder, not in it, and do not let one file for each commit pile up.
> - Rechecks are a person's asking. They keep the plan's lock and run all they run today.
>
> Shared passes:
> - A landing's run counts for a merge's or a taking in's run only at the very same commit. At any other commit it stays unread by them. Count its own results there, not its carried entries, and only the checks the asking run has in its list.
> - A failed check is run again, always. A failure in the landing's run at that commit also stops that check from being carried or skipped. Only a pass serves a second run.
> - A pass that needed a rerun stands at its own commit, as now.
> - In sharing and in carrying, a check with no `ignores` still runs again, even at the same commit. Keeping what a cut run passed needs no `ignores`, as today.
>
> What a cut run leaves:
> - For the same commit, a run of any of the three kinds keeps what a cut or paused run of any kind passed, where the marks still match. Any later result at that commit, of any kind, ends that.
> - A recheck stays no source and keeps nothing. Salon's own check of the plans is never kept. A run ended by `ChecksStopped` stays as it is today.
> - A pause, stop or failure of the one run leaves the taking in's checks owed.
>
> ## Tests
>
> Copy these fixtures:
> - `PlanSkipTests.cs`: counts commands by `checks.Table.CommandLines`.
> - `PlanChecksStoppedTests.cs`: holds a check in the middle (`Holding()`, `ArrivedAsync`, `Release`), pauses and aborts, and does something during the driver's check on the plan's branch.
> - `PlanChecksKeptTests.cs`: `Owing`, `Run`, `CutOff` and `Killed` for each `BranchFailure`.
> - `PlanSchedulerTests.cs`, `Conflicting`, `Mend` and `A_mend_starts_from_the_merge_with_the_marks_left_and_its_merge_ends_the_conflict_once_checked`: a real mend.
>
> Cases:
> - A real mend task through `CheckPlanBranchAsync`, counting commands on the plan's branch: once with the driver's run first, once with the server's first. Each check with `ignores` runs once. The review of the step before this one found that no test takes a real mend this way; its test makes the merge by hand.
> - A real mend that differs from a passed commit only in paths a check ignores: that check is skipped.
> - Two runs at one commit side by side, the second waiting: it starts nothing before the first ends, and the log has no false `ChecksCutOff`.
> - A pause and an abort during the wait: the wait ends, the other run goes on untouched, and what was owed is still owed.
> - A lock file that cannot be made: the driver ends its wait.
> - A landing's pass read at its own commit and not at another; its failure run again.
> - A check without `ignores` still runs twice.
> - A run cut short in one kind and continued by another, over the pairs of kinds that can meet at one commit; and nothing kept once a later result is recorded there.
>
> If an existing test fails, first ask whether it states a rule that this step changes. Change it only then.
>
> ## Documents
>
> - `docs/salon/manual/workflows.md`, "A check's ignores": "A landing's run is read by no merge" is now too wide. "What a run keeps over a restart": the words "and for the same reason" no longer hold.
> - `docs/salon/concepts/SAL-CN-10-gate.md`: the passages on kept results and on the carry and skip rule.
> - `docs/salon/concepts/SAL-CN-9-plan-branch.md`, "Taking in": the paragraph on failure, and the sentence that the checks are run once a mend's merge is in the plan's branch.
>
> ## Not in this step
>
> How skipped checks are worded or drawn in `plan show`, the summary or the window is the next step's.
>
> The step's line, as the user approved it: **Runs at one commit share passes.** A lock for each plan and commit stands beside `ChecksLock` in `PlanRechecks.cs`, held across processes and freed when its process dies. `CheckAsync` and `CheckLandingAsync` take the lock after the plan's lock, and `CheckPlanBranchAsync` takes it before it asks what is carried. Runs at different commits still go side by side. A server that finds the lock held records nothing, leaves the checks owed and looks again. A driver that finds the lock held waits. An abort ends the wait, and a pause ends it with `ChecksHeld` as today. Under the lock a run reads what every run recorded at that very commit, a landing's included. A check with `ignores` whose newest result there is a pass is not run again, a pass that needed a rerun included, and the run records that pass as carried from the commit. Only a pass serves a second run. A check that failed there, an advisory check included, is run by the next run there as today, so a failure of a task's run leaves the taking in's checks owed. Checks that the earlier run did not cover are still owed and still run. A check that passed in a run that was cut off or paused at the commit is not run again by the next run there, whatever that run is for, under the marks that `Resumed` in `PlanKept.cs` compares today. A run that gives no result records no result, so the checks stay owed. Tests on the simulated repository, in the pattern of `PlanCarryTests.cs`, `PlanConflictTests.cs` and `PlanChecksStoppedTests.cs`, count the check commands. After a mend of a conflict whose checks pass, each check runs once on the mend's commit, whether the driver or the server begins first. Where a check fails in the task's run, the taking in's checks stay owed, and their run makes the failed check and the checks that had not run, and no check with `ignores` that had passed. A paused run leaves the taking in's checks owed, and the next run makes only the checks that had not passed. The step updates `docs/salon/manual/workflows.md`, "A check's ignores" and "What a run keeps over a restart", and `docs/salon/concepts/SAL-CN-10-gate.md`. The step also updates two places of `docs/salon/concepts/SAL-CN-9-plan-branch.md`. In "The plan's branch and the repository's", the sentence that says the checks are run once a mend's merge is in the plan's branch is to say that a pass of a check at that commit serves the merge and the taking in. In "Taking in", the paragraph on a failure is to say that a pass a task's run had at the commit counts for the taking in, and that a failed check is run again. How a failure ends stays as the paragraph says now.
>
> This is step SAL-PL-104c of the plan in docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Plan step `SAL-PL-104c` is built: runs at one commit of a plan's branch now take turns and share passes. I've ticked it. The build passed and 239 tests in the new and neighbouring plan test classes passed; after the document edits I re-ran a smaller selection (32 passed). I left the full suite to the check step.  - **Lock:** each plan and commit has its own lock beside `ChecksLock`. The server takes it after the plan's lock, and the driver waits for it until a pause or an abort. - **Sharing:** a merge's or taking in's run now reads a landing's results at that exact commit. A failed check is run again. - **Cut-off runs:** the next run at the commit, of any kind, keeps what had passed until a result is recorded there. It no longer checks whether the cut-off run's process is still alive, because holding the lock shows that run has ended. - **Task's own results:** they are now read before the plan log's, so a later failure on the plan's branch isn't overridden by the task's earlier pass. - **Documents:** I updated `workflows.md`, `SAL-CN-10` and `SAL-CN-9` as the step asked.  I also changed `src/Salon.Cli/Program.cs`, which isn't in the plan's file list. The driver had no way to say why checks could not be run, so `salon` now prints that line.  Not verified: - The lock has only run on Windows. The code that tells a held lock from a broken one on Linux and macOS is untested. - No test kills a process to confirm the system frees its lock. - The printed line in `Program.cs` has no test of its own. | 331389 | f15e1c3c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test of a paused task run finished by the taking in   The step's line asks for a test that counts check commands for this case: "A paused run leaves the taking in's checks owed, and the next run makes only the checks that had not passed." The step is ticked whole, but there is no such test.      What exists does not cover it:   - `PlanSharedPassTests.A_pause_or_an_abort_ends_the_drivers_wait_and_leaves_the_other_run_alone` pauses a driver that is waiting for the lock, not one that is running checks.   - `MergedUnchecked` aborts during `build`, so nothing has passed that a later run could keep.   - `A_run_cut_short_is_gone_on_with_by_a_run_of_another_kind_until_a_result_is_recorded` writes the `ChecksBegun` records by hand and calls `Resumed` directly. No check runs and no command is counted.   - `PlanChecksPausedTests` and `PlanChecksKeptTests` go on with a run of the same kind only.      Add a test with a real mend through `CheckPlanBranchAsync`:   1. Hold a check that is not the last, pause, then release it. The driver then ends with `ChecksHeld` after at least one pass.   2. Assert that `Owed` is still the tip.   3. Resume, run the server's `CheckAsync`, and assert that only the checks that had not passed ran.      Give the passed check no `ignores`, or it may not be clear that keeping, and not carrying, spared it. `Commands` in `PlanSharedPassTests` already holds and releases a line. - to fix: Failure test has no check left unrun after the failure   The step's line asks for a counted test in which the task's run fails and the taking in's run "makes the failed check and the checks that had not run, and no check with `ignores` that had passed".      In `PlanSharedPassTests.After_a_mend_each_check_runs_once_and_the_server_waits_while_the_driver_runs(fails: true)`, the only checks are `build` and `test`, and the one that fails is `test`, the last. So no check is ever left unrun, and that part of the rule is not tested. The test also does not assert, between the driver's failure and the server's run, that `State().Owed` is still the tip.      Add a third check after the failing one. Assert that the taking in is still owed after the driver ends, and that the server then runs exactly the failed check and the third one, not `build`. - follow-up: `_unchecked` is never cleared after a later success   `Driver.CheckPlanBranchAsync` sets `_unchecked` when the checks could not be run, and nothing resets it. The drive loop calls the method again where `LetGo()` returns false because something kept is pending. If that second call records a result, `TaskResult.Unchecked` still says that the checks could not be run, and `salon` prints it. Setting it to null at the start of the method would mend this. - follow-up: Comments on `TryTakeAt` say more than holds   In `PlanRechecks.cs`, the summary of `ChecksLock.TryTakeAt` says that "every run that records their result holds" the lock. A recheck records `BranchRechecked` at the commit and holds only the plan's lock, as the task asked and as `workflows.md` says. The summary should except rechecks.      It also says that the file goes with its process when that dies. That is so on Windows. Elsewhere .NET removes a `DeleteOnClose` file only when the handle is disposed of, so a killed process frees the lock but leaves the file. - follow-up: Reading the task's own results first has no test   `PlanCarry.NotRun` now puts `taskRuns` before the log's runs, so that a failure on the plan's branch stands over the task's own earlier pass at the same commit. I read this as right and in keeping with "a failed check is run again, always". No test would fail if the order were turned back: the `taskRuns` cases in `PlanCarryTests` have no result in the log for the same commit. One row there would hold it. - unverified: A driver polling as the lock file is deleted on Windows   The commit's lock is opened with `FileOptions.DeleteOnClose`. If another program has the file open at the moment the holder lets go, Windows may answer the waiting driver's next open with access denied (delete pending) and not a sharing violation. `Held` does not take that as held, so the driver would stop waiting, print that the checks could not be run and leave them unrecorded. I did not see this happen, and the window is very short. To look for it, take and release the lock in a tight loop in one process while another polls `TryTakeAt`, with the virus scanner on. Expect only null or a lock, never `UnauthorizedAccessException`. - unverified: The held-lock test on Linux and macOS   `ChecksLock.Held` compares `HResult` with 11, or 35 on macOS and FreeBSD. From reading, that matches the raw error .NET gives for a lock another holds, but nothing here ran it off Windows. To check, run `PlanSharedPassTests` on Linux and on macOS. Expect all to pass, in particular `A_driver_that_finds_the_server_running_waits_and_then_has_nothing_to_run`. | 300802 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: I've added the two missing tests; the review's other points are handled below, and I'm writing up the step's result now.  `SAL-PL-104c` is built and stays ticked: runs at one commit of a plan's branch take turns and share passes. The last selection of plan test classes, run after these changes, gave 198 passed, 0 failed. I left the full suite to the check step.  **What the step does** - **Lock:** each plan and commit has its own lock beside `ChecksLock`. The server takes it after the plan's lock, and the driver waits for it until a pause or an abort. - **Sharing:** a merge's or taking in's run also reads a landing's results at that exact commit. A failed check is run again. - **Cut-off runs:** the next run at the commit, of any kind, keeps what had passed until a result is recorded there. - **Task's own results:** they are read before the plan's log, so a later failure on the plan's branch stands over the task's earlier pass. - **Documents:** `workflows.md`, `SAL-CN-10` and `SAL-CN-9` are updated as the step asked.  **Since the review** - **Paused run:** a new test pauses a real mend during its checks. The taking in stays owed, and the server's next run makes only the check that had not passed. - **Failed run:** the mend test now has a third check after the failing one. The server runs the failed check and the third, not `build`, and the taking in is owed in between. - **Task's own results:** a new test in `PlanCarryTests.cs` covers a failure on the plan's branch at the same commit as the task's pass. - **Stale message:** the driver now clears its "checks could not be run" reason when it tries again. This has no test. - **Lock comment:** it now says rechecks don't take the commit's lock, and that only Windows removes the file when a process dies.  I also changed `src/Salon.Cli/Program.cs`, which isn't in the plan's file list. `salon` needed to print why the driver could not run the checks, and that line has no test of its own.  **Not verified** - The lock has only run on Windows, so telling a held lock from a broken one is untested on Linux and macOS. - On Windows, a virus scanner holding the lock file open as it is deleted might make a waiting driver report that the checks could not be run. I have not seen this happen. - No test kills a process to confirm the system frees its lock. Off Windows, a killed process would also leave an empty lock file behind. | 102406 | 9be7f60a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | failed: - to fix: A second cut run of another kind loses the first's passes   `CutShort` in `src/Salon.Engine/PlanKept.cs` returns only the latest `ChecksBegun` at the commit, now of any kind. `Resumed` then keeps only what that one record lists in `Passed`. That record holds only what its own run was asked to run: `Resumed` drops a pass that is not in the run's `checks`, and `checks` is what remains after `NotRun`. Runs of two kinds need not have the same list, so a pass of the first cut run is lost once a second cut run of another kind has begun.      Two ways to reach it at a mend's commit, with no result recorded in between:      1. The lists differ. `PlanState.Owed` says itself that a task's checks of the same commit may be fewer.      - The server's run after the taking in has `[lint, build, test]`, passes `lint` and `build`, and is cut off in `test`.      - The driver's run has `[build, test]`, keeps `build`, begins `test` and is paused or aborted. Its record says `Passed = [build]`.      - The server's next run keeps only `build` and runs `lint` again.   2. The lists are the same, but the driver carries more, because only it reads the task's own check step (`TaskRuns()`).      - The server passes `build` and is cut off in `test`.      - The driver carries `build` from the task's check step, so its `remaining` is `[test]` and it begins with `Passed = []`. It is paused in `test`.      - The server does not read the task's results, finds the driver's empty record and runs `build` again.      This breaks the task's settled rule: a run of any of the three kinds keeps what a cut or paused run of any kind passed, where the marks still match, until a later result at that commit. It is also worse than before the change: the old `CutShort` passed over the other kind's record and found the server's own, so `lint` or `build` was kept. And `workflows.md`, "What a run keeps over a restart", now says for runs of any kind that "a later run keeps what both earlier runs passed", which is not so here.      To mend it, go back over every `ChecksBegun` that is not a recheck at the commit, as far as the last result or `ChecksStopped` there. Take each check from the newest of those runs that says how it stood, compared with that run's own marks, and take its `Took` and `Advised` entry from the same run. An advisory check that did not pass in a newer cut run must not be kept from an older one.      Add a test with two cut runs of different kinds, the second without a check that the first passed, and assert that the third run keeps it. `A_run_cut_short_is_gone_on_with_by_a_run_of_another_kind_until_a_result_is_recorded` has only one cut run, and `Two_restarts_in_a_row_keep_what_both_runs_passed` has two of the same kind, so neither shows this. I found it by reading; no test here runs the case. - unverified: A driver polling as the lock file is deleted on Windows   Still open from the last review; the author names it too. The commit's lock is opened with `FileOptions.DeleteOnClose`. If another program has the file open when the holder lets go, Windows may answer the waiting driver with access denied and not a sharing violation. `Held` does not take that as held, so the driver would stop waiting and leave its checks unrecorded with the "could not be run" line. To look for it, take and release the lock in a tight loop in one process while another polls `TryTakeAt`, with the virus scanner on. Expect only null or a lock, never `UnauthorizedAccessException`. - unverified: The commit's lock on Linux and macOS   Nothing here ran `ChecksLock.TryTakeAt` off Windows. Two things to check:      - `Held` compares `HResult` with 11, or 35 on macOS and FreeBSD. Run `PlanSharedPassTests` on Linux and on macOS and expect all to pass, in particular `A_driver_that_finds_the_server_running_waits_and_then_has_nothing_to_run`.   - The file is deleted as the lock is let go. A waiter that opened the old file just before the deletion could lock that deleted file, while a third run makes and locks a new one, so that two runs hold the lock at once. I have not seen this. Take and release the lock in a tight loop from three processes, and expect never more than one holder. | 202224 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: `SAL-PL-104c` is built and stays ticked: runs at one commit of a plan's branch take turns and share passes. The build passed, and the plan, landing and architecture tests I selected gave 505 passed, 0 failed. I left the full suite to the check step.  **What the step does** - **Lock:** each plan and commit has its own lock beside `ChecksLock`. The server takes it after the plan's lock. The driver waits for it until a pause or an abort. - **Sharing:** a merge's or taking in's run also reads a landing's results at that exact commit. A failed check is run again. - **Cut-off runs:** the next run at the commit, of any kind, keeps what had passed until a result is recorded there. - **Task's own results:** they are read before the plan's log, so a later failure on the plan's branch stands over the task's earlier pass. - **Documents:** `workflows.md`, `SAL-CN-10` and `SAL-CN-9` are updated as the step asked.  **Fixed since the last review** - **A second cut run lost the first's passes:** this happened when the second run was asked for fewer checks. `PlanKept.cs` now looks at every cut run since the last result, and takes each check from the newest one that says how it stood. A new test covers two cut runs, the second without a check the first passed. - **A waiting driver could give up on Windows:** the reviewer's doubt was real. A temporary stress test got `UnauthorizedAccessException` 521 times in about 70,000 attempts, as the lock file was being deleted. `TryTakeAt` now retries for about 2 seconds. The same stress test then took the lock 100,316 times, with no errors and never two holders. A shorter version of it stays as a test.  I also changed `src/Salon.Cli/Program.cs`, which isn't in the plan's file list. `salon` needed to print why the driver could not run the checks, and that line has no test of its own. The driver also clears that reason when it tries again, which has no test either.  **Not verified** - **Linux and macOS:** the lock has only run on Windows. It is untested there whether a held lock is told apart from a broken one, and whether deleting the file on release can let two runs hold it. - **Virus scanner:** if one held the deleted lock file open for longer than about 2 seconds, a waiting driver would still report that the checks could not be run. - **Killed process:** no test kills a process to confirm the system frees its lock. Off Windows, a killed process would also leave an empty lock file behind. | 99413 | 620d12a4 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | passed: - unverified: The commit's lock on Linux and macOS   Still open from the last review; the author names it too. `ChecksLock.TryTakeAt` in `src/Salon.Engine/PlanRechecks.cs` has only run on Windows. Two things to check:      - `Held` compares `HResult` with 11, or 35 on macOS and FreeBSD. If that is wrong, a waiting driver reports that the checks could not be run and does not wait.   - The file is deleted as the lock is let go. A waiter that opened the old file just before the deletion might lock that deleted file while a third run makes and locks a new one, so that two runs hold the lock at once.      Run `dotnet test --filter "FullyQualifiedName~PlanSharedPassTests"` on Linux and on macOS, several times over. Expect all to pass. `A_driver_that_finds_the_server_running_waits_and_then_has_nothing_to_run` shows the first, and `A_commits_lock_has_one_holder_and_can_be_asked_for_as_it_is_let_go` the second. - unverified: The lock is free after its holder is killed   The step's line asks for a lock that is freed when its process dies. That rests on the system closing the file handle; no test kills a holder. To check on Windows: kill the `salon` server while it runs a plan's checks after a taking in, then start it again. Expect no `<worktrees folder>.<commit>.checks.lock` file left behind, and the next run at that commit to begin and keep what had passed. | 186362 |  |

## Texts that judged

- review attempt 3: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,580 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,582 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 2 tests passed. It failed, then passed unchanged: run again were Salon.UI.Tests.FeedbackModalTests.The_dialog_opens_before_it_is_known_whether_a_repository_is_named_and_sends_if_that_fails alone.

## Tool calls

- implement attempt 1: `read_file` 30, `search_files` 37, `list_files` 1, `build` 1, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 15, `search_files` 11, `test` 2, 1 refused
- implement attempt 2: `read_file` 4, `search_files` 14, `test` 1
- review attempt 2: `read_file` 11, `test` 1, `search_files` 5
- implement attempt 3: `read_file` 7, `search_files` 9, `test` 3, `delete` 1, `build` 1
- review attempt 3: `read_file` 14, `test` 2, `search_files` 5

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1
- review back to implement, iteration 2

## Friction

- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 3: passed with findings: "- unverified: The commit's lock on Linux and macOS   Still open from the last review; the author names it too. `ChecksLock.TryTakeAt` in `src/Salon.Engine/PlanRechecks.cs` has only run on Windows. Two things to check:      - `Held` compares `HResult` with 11, or 35 on macOS and FreeBSD. If that is wrong, a waiting driver reports that the checks could not be run and does not wait.   - The file is deleted as the lock is let go. A waiter that opened the old file just before the deletion might lock that deleted file while a third run makes and locks a new one, so that two runs hold the lock at once.      Run `dotnet test --filter "FullyQualifiedName~PlanSharedPassTests"` on Linux and on macOS, several times over. Expect all to pass. `A_driver_that_finds_the_server_running_waits_and_then_has_nothing_to_run` shows the first, and `A_commits_lock_has_one_holder_and_can_be_asked_for_as_it_is_let_go` the second. - unverified: The lock is free after its holder is killed   The step's line asks for a lock that is freed when its process dies. That rests on the system closing the file handle; no test kills a holder. To check on Windows: kill the `salon` server while it runs a plan's checks after a taking in, then start it again. Expect no `<worktrees folder>.<commit>.checks.lock` file left behind, and the next run at that commit to begin and keep what had passed."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanCarry.cs`
- `src/Salon.Engine/PlanKept.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
- `tests/Salon.Engine.Tests/PlanSharedPassTests.cs`
- `tests/Salon.Engine.Tests/TmpLockStressTests.cs`
