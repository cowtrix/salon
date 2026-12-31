---
plan: SAL-PL-104
outcome: finished
approved: 2026-12-28T13:18:43Z
ended: 2026-12-31T08:05:12Z
branch: sal/pl-104
into: main
base: 6c756217fd88ed096bed5e6f42073de6b698684b
tokens: 6565048
budget: 7029449
---

# Plan SAL-PL-104

Finished: its last gate, e, landed in main.

## Steps

- **a** **A recorded carry counts as a pass.** `Carried` in `src/Salon.Engine/PlanCarry.cs` reads the carried checks that a `BranchChecked` record holds, and for a landing those that a `LandingChecked` record holds. Each is a pass of that check at the commit `CarriedCheck.From`, by the task `CarriedCheck.Task`. Changed paths are therefore compared from the commit where the check really ran, and a later carry names that commit and task. A carried entry is no run, so a carried entry never replaces what a run at the source commit said. A failure recorded at the source commit or at a later one, a `recheck --all` failure included, still ends the carry. Which records a merge, a taking in and a landing read stays as today. A pass that a run of the plan's branch got only on a rerun, as `CheckPassedUnchanged` records, is no longer a source for another commit, and a later run that passes the check there without a rerun is a source. Tests in `tests/Salon.Engine.Tests/PlanCarryTests.cs` count the check commands. A landing on a commit whose merge carried checks from the task's check step runs none of those checks. A merge of documents after a code task's merge runs none. A failure recorded after a carry, a code path changed since the source commit, or a pass that needed a rerun at the source commit has the check run. The step updates "A check's ignores" in `docs/salon/manual/workflows.md` and the rule in `docs/salon/concepts/SAL-CN-10-gate.md`.
  Size: unmarked. SAL-TK-1114 (414,288 weighted tokens): merged.
- **b** **A plan's branch skips unread checks.** A check of a plan's branch is skipped where three things hold: no pass is carried to the commit, the newest run of the check behind the commit did not fail, and every path that differs between the repository's commit and the commit checked is in the check's `ignores`. Salon's catalogue is left out of those paths, as `BearingOnChecks` in `src/Salon.Engine/PlanHolds.cs` leaves it out. The repository's commit is `PlanState.Conflict.From` where the commit checked descends from it, so that a mend's merge is judged before its taking in is recorded, and otherwise `PlanState.Holds`. Where that commit is unknown or the paths cannot be read, the check runs. The rule stands in `PlanCarry.cs` beside the carry. `BranchChecked`, `LandingChecked` and `ChecksBegun` record the names of skipped checks apart from `Passed` and `Carried`, and no skip is ever a source of a carry. The rule applies after a task's merge (`CheckPlanBranchAsync`), after a taking in and at a landing (`PlanBranches.RunAsync`), to advisory checks too. A run with every check carried or skipped makes no working copy, and its gate is shown and can be approved. `salon plan recheck --all` still runs every check, and `Unpassed` in `PlanRechecks.cs` treats a skipped check as it treats a carried one. Tests in the pattern of `PlanCarryTests.cs` count the check commands. A plan of documents only merges its tasks and lands with none run. A code task taken into such a plan from the repository's branch has none run. A code path of the plan's own has the check run. A failure at an earlier commit has the check run although only documents differ. A change of `docs/salon/salon.json` on the plan's branch has the checks run. A check with no `ignores` runs. The step updates "A check's ignores" in `docs/salon/manual/workflows.md`, the rule in `docs/salon/concepts/SAL-CN-10-gate.md`, and in `docs/salon/concepts/SAL-CN-9-plan-branch.md`, "Taking in", the sentence "Every check a task runs is then run on the commit that left", which is to say that a carried or skipped check is not run.
  Size: large. SAL-TK-1119 (718,502 weighted tokens): merged.
- **c** **Runs at one commit share passes.** A lock for each plan and commit stands beside `ChecksLock` in `PlanRechecks.cs`, held across processes and freed when its process dies. `CheckAsync` and `CheckLandingAsync` take the lock after the plan's lock, and `CheckPlanBranchAsync` takes it before it asks what is carried. Runs at different commits still go side by side. A server that finds the lock held records nothing, leaves the checks owed and looks again. A driver that finds the lock held waits. An abort ends the wait, and a pause ends it with `ChecksHeld` as today. Under the lock a run reads what every run recorded at that very commit, a landing's included. A check with `ignores` whose newest result there is a pass is not run again, a pass that needed a rerun included, and the run records that pass as carried from the commit. Only a pass serves a second run. A check that failed there, an advisory check included, is run by the next run there as today, so a failure of a task's run leaves the taking in's checks owed. Checks that the earlier run did not cover are still owed and still run. A check that passed in a run that was cut off or paused at the commit is not run again by the next run there, whatever that run is for, under the marks that `Resumed` in `PlanKept.cs` compares today. A run that gives no result records no result, so the checks stay owed. Tests on the simulated repository, in the pattern of `PlanCarryTests.cs`, `PlanConflictTests.cs` and `PlanChecksStoppedTests.cs`, count the check commands. After a mend of a conflict whose checks pass, each check runs once on the mend's commit, whether the driver or the server begins first. Where a check fails in the task's run, the taking in's checks stay owed, and their run makes the failed check and the checks that had not run, and no check with `ignores` that had passed. A paused run leaves the taking in's checks owed, and the next run makes only the checks that had not passed. The step updates `docs/salon/manual/workflows.md`, "A check's ignores" and "What a run keeps over a restart", and `docs/salon/concepts/SAL-CN-10-gate.md`. The step also updates two places of `docs/salon/concepts/SAL-CN-9-plan-branch.md`. In "The plan's branch and the repository's", the sentence that says the checks are run once a mend's merge is in the plan's branch is to say that a pass of a check at that commit serves the merge and the taking in. In "Taking in", the paragraph on a failure is to say that a pass a task's run had at the commit counts for the taking in, and that a failed check is run again. How a failure ends stays as the paragraph says now.
  Size: large. SAL-TK-1121 (1,222,596 weighted tokens): merged.
- **d** **Show which checks were skipped.** A skipped check is shown as skipped, with the reason in the words of `CheckSkipped.Why`, and never as passed. This holds for `salon plan show` (`WriteChecks` and the line of a waiting landing in `src/Salon.Cli/PlanCheck.cs`), for the plan's summary (`src/Salon.Core/PlanSummary.cs`), for `read_log` (`src/Salon.Core/CitedLogs.cs`) and for the plan's page. On the page, `PlanCheckState` in `src/Salon.Core/PlanChecksRun.cs` gains a skipped state, drawn by `PlanChecksSection.razor` and listed by `PlanCommands.razor` beside the carried checks. The rule of `docs/salon/styles/layout.md` is kept: "A plan's checks and a gate's checks are drawn as a task's checks are." A run in which no check ran says so and why, and names carried and skipped checks apart. A scene in `src/Salon.Mock` shows a landing with a skipped check, so that the reviewer can look at the page. Tests from a log with skipped checks show that the rows, the summary and the output of `salon plan show` do not report a pass. The step updates `docs/salon/manual/page.md` and `commands.md` where they describe a plan's checks, and `docs/salon/concepts/SAL-CN-10-gate.md`.
  Size: unmarked. SAL-TK-1125 (571,330 weighted tokens): merged.
- **f** **Recheck always runs the failed check.** `Unpassed` in `src/Salon.Engine/PlanRechecks.cs` removes from a plain `salon plan recheck` every check that the last `BranchChecked` or `LandingChecked` at the commit carried or skipped. Where such a check has since run there in `recheck --all` and failed, the plain recheck leaves it out, passes, and ends the failure without the check having run. The check whose failure stands is now always run, whatever an earlier run at the commit carried or skipped. The other carried and skipped checks stay out of a plain recheck, as today. Tests in `tests/Salon.Engine.Tests/PlanRecheckTests.cs` count the check commands. After a landing that skipped a check, one that carried it, a task's merge and a taking in, a `recheck --all` in which the check fails is followed by a plain recheck that runs the check. Where the check fails again the failure stands and no gate is shown, and where the check passes the failure ends.
  Size: unmarked. SAL-TK-1140 (157,296 weighted tokens): merged.
- **g** **Say when a landing ran no check.** Where an approved landing left an advisory check out and every other check was carried or skipped, no check ran, but the page says "Passed", `salon plan show` says that the branch "passed the landing's checks", with "that were run" where one was skipped, and `read_log` says "none failed". Each now says that no check was run, and names the carried, the skipped and the left out checks apart. `NoneRan` of `CarriedRun` in `src/Salon.Core/PlanRun.cs` and of the run in `src/Salon.Core/PlanChecksRun.cs` give the one answer that all of them read. A landing in which an advisory check ran is shown as today. Tests cover the page, `salon plan show` and `read_log` for such a landing, and replace `A_run_that_left_an_advisory_check_out_does_not_say_that_none_ran` in `tests/Salon.Core.Tests/PlanChecksRunTests.cs`. Two tests that the review of `SAL-PL-104d` found missing are added: `PlanLandingView.Same` tells apart two landings that differ only in `Skipped`, and a carried check is no longer listed as carried at a commit once `recheck --all` has run it there. The step updates `docs/salon/manual/commands.md`, `docs/salon/manual/page.md` and `docs/salon/concepts/SAL-CN-10-gate.md` where they say when a run is said to have run no check.
  Size: unmarked. SAL-TK-1141 (396,960 weighted tokens): merged.
- **e** **Land no repeat checks for documents.** Judge from the six accounts whether a check that passed at a commit can be run there again without the person asking, whether a plan of documents only lands with no check run, whether a changed code path or a newer failure still has the check run, and whether a failed check can be cleared without being run.
  Landed 2026-12-31T08:05:12Z.

## Mends

- SAL-TK-1132: merged.
- SAL-TK-1163: merged.
- SAL-TK-1165: merged.
- SAL-TK-1192: merged.
- SAL-TK-1198: merged.
- SAL-TK-1219: merged.

## Landings

- 2026-12-29T01:34:33Z gate e: checks at da949a61e90f. Carried, not run there: 'build' passed at da949a61e90f (0 paths changed since); 'test' passed at da949a61e90f (0 paths changed since).
- 2026-12-30T10:53:14Z gate e: approved by cowtrix.
- 2026-12-30T16:25:06Z gate e: checks at 788e08a82e30. Carried, not run there: 'build' passed at 788e08a82e30 (0 paths changed since); 'test' passed at 788e08a82e30 (0 paths changed since).
- 2026-12-30T23:56:14Z gate e: approved by cowtrix.
- 2026-12-31T04:30:51Z gate e: checks at 1535028763a7. Carried, not run there: 'build' passed at 1535028763a7 (0 paths changed since); 'test' passed at 1535028763a7 (0 paths changed since).
- 2026-12-31T04:51:29Z gate e: approved by cowtrix.
- 2026-12-31T08:01:43Z gate e: checks at 171a7b455aa3. Carried, not run there: 'build' passed at 171a7b455aa3 (0 paths changed since); 'test' passed at 171a7b455aa3 (0 paths changed since).
- 2026-12-31T08:05:12Z gate e: landed.

## Carried after taking in

- 2026-12-28T23:00:47Z checks at 7499b28475eb. No check was run there. Carried: 'build' passed at d12ac5fc6655 (3 paths changed since); 'test' passed at d12ac5fc6655 (3 paths changed since).

## Carried after a task's merge

- 2026-12-28T13:46:44Z checks of task 20261229-0020-reviewed's merge at b9236db8cdf6. No check was run there. Carried: 'build' passed at 6781fdfd41f5 in task 20261229-0020-reviewed's check step (2 paths changed since); 'test' passed at 6781fdfd41f5 in task 20261229-0020-reviewed's check step (2 paths changed since).
- 2026-12-28T14:09:14Z checks of task 20261229-0048-reviewed's merge at bcfc3eb62ba9. No check was run there. Carried: 'build' passed at 861736e4dab6 in task 20261229-0048-reviewed's check step (2 paths changed since); 'test' passed at 861736e4dab6 in task 20261229-0048-reviewed's check step (2 paths changed since).
- 2026-12-28T15:03:59Z checks of task 20261229-0112-reviewed's merge at 316af88d5021. Carried, not run there: 'build' passed at 620d12a42b9e in task 20261229-0112-reviewed's check step (2 paths changed since).
- 2026-12-28T15:18:56Z checks of task 20261229-0202-reviewed's merge at ff63c06b9886. No check was run there. Carried: 'build' passed at 3221d71f84a9 in task 20261229-0202-reviewed's check step (2 paths changed since); 'test' passed at 3221d71f84a9 in task 20261229-0202-reviewed's check step (2 paths changed since).
- 2026-12-29T01:00:56Z checks of task 20261229-1147-reviewed's merge at c36725a4c6e6. No check was run there. Carried: 'build' passed at b060c807f7e0 in task 20261229-1147-reviewed's check step (2 paths changed since); 'test' passed at b060c807f7e0 in task 20261229-1147-reviewed's check step (2 paths changed since).
- 2026-12-31T00:33:53Z checks of task 20261231-1058-reviewed's merge at 110283f9fb47. No check was run there. Carried: 'build' passed at 4b1c32dfc2d1 in task 20261231-1058-reviewed's check step (2 paths changed since); 'test' passed at 4b1c32dfc2d1 in task 20261231-1058-reviewed's check step (2 paths changed since).

## Kept over a restart

- 2026-12-30T14:50:21Z checks of task 20261231-0016-reviewed's merge at a868309466b7. Kept from before the restart, not run again: 'build'.

## Changes

- 2026-12-28T15:20:46Z change 1 proposed: A check that failed in a full recheck can be cleared by a plain recheck that never runs it, which lets a failing plan land; and a landing that ran no check can still read as passed.
  - Added: - [ ] [[f]] {after d} **Recheck always runs the failed check.** `Unpassed` in `src/Salon.Engine/PlanRechecks.cs` removes from a plain `salon plan recheck` every check that the last `BranchChecked` or `LandingChecked` at the commit carried or skipped. Where such a check has since run there in `recheck --all` and failed, the plain recheck leaves it out, passes, and ends the failure without the check having run. The check whose failure stands is now always run, whatever an earlier run at the commit carried or skipped. The other carried and skipped checks stay out of a plain recheck, as today. Tests in `tests/Salon.Engine.Tests/PlanRecheckTests.cs` count the check commands. After a landing that skipped a check, one that carried it, a task's merge and a taking in, a `recheck --all` in which the check fails is followed by a plain recheck that runs the check. Where the check fails again the failure stands and no gate is shown, and where the check passes the failure ends. - Files: `src/Salon.Engine/PlanRechecks.cs`, `tests/Salon.Engine.Tests/PlanRecheckTests.cs` - Same file: the open steps of `SAL-PL-98`, `SAL-PL-102` and `SAL-PL-103` that list `src/Salon.Engine/**` or `tests/**` change forks that hold work, kept pictures, approval summaries and the Desk's offers. None changes which checks a recheck runs.
  - Added: - [ ] [[g]] {after d} **Say when a landing ran no check.** Where an approved landing left an advisory check out and every other check was carried or skipped, no check ran, but the page says "Passed", `salon plan show` says that the branch "passed the landing's checks", with "that were run" where one was skipped, and `read_log` says "none failed". Each now says that no check was run, and names the carried, the skipped and the left out checks apart. `NoneRan` of `CarriedRun` in `src/Salon.Core/PlanRun.cs` and of the run in `src/Salon.Core/PlanChecksRun.cs` give the one answer that all of them read. A landing in which an advisory check ran is shown as today. Tests cover the page, `salon plan show` and `read_log` for such a landing, and replace `A_run_that_left_an_advisory_check_out_does_not_say_that_none_ran` in `tests/Salon.Core.Tests/PlanChecksRunTests.cs`. Two tests that the review of `SAL-PL-104d` found missing are added: `PlanLandingView.Same` tells apart two landings that differ only in `Skipped`, and a carried check is no longer listed as carried at a commit once `recheck --all` has run it there. The step updates `docs/salon/manual/commands.md`, `docs/salon/manual/page.md` and `docs/salon/concepts/SAL-CN-10-gate.md` where they say when a run is said to have run no check. - Files: `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/PlanChecksRun.cs`, `src/Salon.Core/CitedLogs.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.UI/Components/PlanChecksSection.razor`, `src/Salon.UI/Components/PlanCommands.razor`, `tests/Salon.Core.Tests/PlanChecksRunTests.cs`, `tests/Salon.Core.Tests/PlanCarriedTests.cs`, `tests/Salon.Engine.Tests/PlanShowTests.cs`, `tests/Salon.Engine.Tests/PlanSummaryTests.cs`, `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`, `tests/Salon.UI.Tests/PlanColumnTests.cs`, `docs/salon/manual/commands.md`, `docs/salon/manual/page.md`, `docs/salon/concepts/SAL-CN-10-gate.md` - Same file: `SAL-PL-102j` also adds to a landing's section in `PlanCommands.razor`, so whichever of the two steps is built second keeps the lists of carried, skipped and left out checks. `SAL-PL-105c` changes when a landing merges and `SAL-PL-105d` draws the merge queues. `SAL-PL-103b` draws the Desk's offers. The other open steps of `SAL-PL-85`, `SAL-PL-86`, `SAL-PL-98`, `SAL-PL-100`, `SAL-PL-101` and `SAL-PL-102` that list these files change authors' sessions, waits, forks that hold work, a guard on construction, submodule libraries, kept pictures and approval summaries. None changes how a run of checks is described.
  - Changed e, which was: - [ ] [[e]] {after d; gate} **Land no repeat checks for documents.** Judge from the four accounts whether a check that passed at a commit can be run there again without the person asking, whether a plan of documents only lands with no check run, and whether a changed code path or a newer failure still has the check run. - Read: account of SAL-PL-104a - Read: account of SAL-PL-104b - Read: account of SAL-PL-104c - Read: account of SAL-PL-104d - Read: `docs/salon/manual/workflows.md`, "A check's ignores"
  - and would be: - [ ] [[e]] {after f, g; gate} **Land no repeat checks for documents.** Judge from the six accounts whether a check that passed at a commit can be run there again without the person asking, whether a plan of documents only lands with no check run, whether a changed code path or a newer failure still has the check run, and whether a failed check can be cleared without being run. - Read: account of SAL-PL-104a - Read: account of SAL-PL-104b - Read: account of SAL-PL-104c - Read: account of SAL-PL-104d - Read: account of SAL-PL-104f - Read: account of SAL-PL-104g - Read: `docs/salon/manual/workflows.md`, "A check's ignores"
- 2026-12-29T00:46:19Z change 1: approved by cowtrix.

## Escalations

- The repository's branch conflicts with the plan's branch in: docs/salon/manual/page.md. No step of the plan starts until a mend of it is merged.
  It went as far as the user.
  The plan's owner passed it up, saying: "SAL-TK-1163 mended this line of docs/salon/manual/page.md; the repository's branch then changed it again, and salon refused me another mend (limit reached). It is a text clash with nothing to decide. Likely cause, read on sal/pl-102, not main: SAL-PL-102 added the scene `looks` after `transcript` in the one-line scene list; this plan adds `landing-skipped` after `landing-refused`. Mend: keep both sides' additions, reword nothing, change no code. Gate SAL-PL-104e's landing checks must then pass on the new commit."
  The Desk passed it up, saying: "You probably need do nothing. The cause is as the owner says: SAL-PL-102 landed and added the scene `looks` to the one-line list that SAL-PL-104 also changed. Both additions stay. Only the owner's own mends are used up: by the code, salon starts one itself for each new commit of main that conflicts, once a place is free. Six tasks are under way and the limit is six, so I expect it to be waiting for one of them to end. If a place is free and no mend of SAL-PL-104 starts, tell me."
- The repository's branch conflicts with the plan's branch in: docs/salon/manual/page.md. No step of the plan starts until a mend of it is merged.
  It went as far as the user.
  The plan's owner passed it up, saying: "Salon told me of this conflict again; I tried the mend a second time and was refused again, as the plan's branch has not moved since SAL-TK-1163. I can start no mend until it does, so one must be started from above. What to do is unchanged: in the one-line scene list of docs/salon/manual/page.md keep both sides' additions (`landing-skipped` from this plan; most likely `looks` from SAL-PL-102, read on its branch, not main), reword nothing, change no code. Nothing in it needs a decision on content."
  The Desk passed it up, saying: "Nothing new to decide. This is the same clash, raised again only because main moved by a commit. The same six tasks are still under way and the limit is six, so by the code salon's own mend has had no free place to start in. The owner says a mend must be started from above; I read the code otherwise: salon starts its own once a place is free, and the owner's limit does not bind it. If a task ends and no mend of SAL-PL-104 follows, tell me. SAL-PR-173 would stop these needless repeats."
- The repository's branch conflicts with the plan's branch in: docs/salon/manual/page.md. No step of the plan starts until a mend of it is merged.
  It went as far as the user.
  The plan's owner passed it up, saying: "Third notice of this conflict, and my third mend request since SAL-TK-1163 was refused. sal/pl-104 stands at 60685b30fe17 and I can start no mend until it moves, so telling me again cannot settle it. Desk: please take this to the person unless you can have a mend started yourself. Needed: merge the repository's branch into sal/pl-104, and in docs/salon/manual/page.md keep both sides' text (`landing-skipped` from this plan; most likely `looks` from SAL-PL-102). No code change, no decision on content."
  The Desk passed it up, saying: "Nothing to decide: the mend keeps both scene names. No mend has started, and the same six tasks still fill all six places. From the code, I expect salon to start the mend itself once a place is free; no record confirms that. If one of the six ends and no mend of SAL-PL-104 follows, start it by hand with `salon task reviewed --mend SAL-PL-104`. SAL-PR-173, waiting for your approval, would stop these repeat notices."

## Budget

6,565,048 of 7,029,449 weighted tokens used: 4,195,632 by its tasks, 2,369,416 by its owner's turns.
- Approved with 7,029,449 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in docs/salon/manual/page.md.
- main conflicted with the plan's branch in docs/salon/manual/page.md.
- main conflicted with the plan's branch in docs/salon/manual/page.md.
- main conflicted with the plan's branch in docs/salon/manual/page.md.
- main conflicted with the plan's branch in docs/salon/manual/page.md.
- main conflicted with the plan's branch in docs/salon/manual/page.md.
- The checks on the plan's branch after it took in main were stopped: the branch moved from 5e107f4a4bbb to 03c9571c27e4.
- main conflicted with the plan's branch in docs/salon/manual/page.md.
- The check 'process' failed, then passed unchanged, at 1535028: run again were Salon.Engine.Tests.ToolProcessTests.A_command_is_measured_with_what_a_process_it_started_took_on_windows_and_not_elsewhere alone.
- main conflicted with the plan's branch in docs/salon/manual/page.md.

By task, as each task's log shows it:

- SAL-TK-1114: broke off 1, review finding 1, said 1.
- SAL-TK-1119: refused 2, review finding 1.
- SAL-TK-1121: refused 2, waited 1, review finding 1.
- SAL-TK-1125: refused 1, review finding 1.
- SAL-TK-1132: review finding 1.
- SAL-TK-1140: none.
- SAL-TK-1141: review finding 1.
- SAL-TK-1163: waited 1, review finding 1.
- SAL-TK-1165: waited 1, review finding 1.
- SAL-TK-1192: refused 1, waited 1, review finding 1.
- SAL-TK-1198: waited 1, review finding 1.
- SAL-TK-1219: none.

Said by agents, in their own words:

- SAL-TK-1114 implement attempt 1:
  > In engine tests, SimulatedChecks answers PassingTest itself, so it is never in Table.CommandLines and Table.Holds cannot hold it. A new test waiting for that line spun until the 10-minute limit stopped the test call, which named no hanging test. A summary line on SimulatedChecks saying so, or recording that command in the table too, would have spared it.
