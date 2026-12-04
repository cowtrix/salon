---
plan: SAL-PL-17
outcome: finished
approved: 2026-12-03T15:56:14Z
ended: 2026-12-04T07:48:17Z
branch: sal/pl-17
into: main
base: 4045d13aaabb6d99b75f3a7da34e2d883abedc9c
tokens: 3705817
budget: 4476880
---

# Plan SAL-PL-17

Finished: its last gate, j, landed in main.

## Steps

- **a** `Salon.Core` defines one function that keeps 4,000 characters of start and 8,000 of end of a failed check's output with the number removed between; `PlanBranches.RunInWorktreeAsync` and `Driver.CheckPlanBranchAsync` record that in place of the 4,000-character tail. A run stopped at its limit reads as BrokenOff, never Passed, with a reason giving the limit, how long the check's recent completed runs took (from `command-runs.json`, where any) and the test projects that gave a result. Tests: both cuts; a stopped run whose finished projects passed.
  Size: unmarked. SAL-TK-152 (231,343 tokens): merged.
- **b** `PlanScheduler.FixText`, `OwnerNews.Printed` and `PromptBuilder.SentBack` and the reviewer's check results give the report (failed tests by name with messages, errors, or why it broke off), then the start and the end of the output; a mend and an author get more of each than the owner, within stated limits. Where there is no reader, start and end alone. Tests read each text for a failed test's name and for a line from the start of a long output.
  Size: unmarked. SAL-TK-157 (936,168 tokens): merged.
- **c** `DotnetTestReader` reads a run ended by `--blame-hang` as BrokenOff, its reason saying a test hung and its `RunningTest` naming it; `ReportText.Line` and what b's texts show include that name. Tests on sample output of such a run. `small`
  Size: unmarked. SAL-TK-159 (125,028 tokens): merged.
- **d** `Salon.Core` defines whether a failed check is a fault, as under "What counts as a fault". A check on a plan's branch, for a landing or in a recheck that faults is run once more on the same commit; one that failed only named tests, within the limits under "What keeps a rerun from hiding a fault", has those alone run again with the `tools.test` selected command, a theory named without its arguments; where `tools.test.selected` is unset or refuses a name, they are not run again. A pass counts as passed and is recorded as failed then passed unchanged, with both outputs; a second failure is escalated, saying both runs. The plan's page and the owner's news say each. Tests with `TableCommandRunner`: each kind of fault, each limit, never a third run. `large`
  Size: unmarked. SAL-TK-160 (788,774 tokens): merged.
- **e** A task's check step uses d's judgement and rerun. A check that still faults does not send the work back to its author: the task stops escalated, saying it was a fault and what both runs said, and the user may have the check run again. A real failure is sent back as now. The task's log and page show a pass on the second run. Tests in the simulation. The task also reviews and corrects what d's merge by hand at a8e9fa2 left unreviewed: `OwnerNews.Printed` giving `FailedCheckText.ForOwner` with no output and then the end of each run where there was a rerun; `CheckFaults.CrashLineLimit`, 300, in place of `ReportText.FirstErrorLimit`; and `OwnerNews.End` cutting at `FailedCheckText.OwnerTailShown` in place of `PrintedKept`. It mends a finding of d's reviewer: `CheckFaults.Of` returns null where `ReportText.Of` does, before looking for a crash line, so a build that prints only a crash line is not judged a fault; `CheckFaultsTests` gets that case.
  Size: unmarked. SAL-TK-172 (474,686 tokens): merged.
- **f** Salon keeps in the machine's data folder each test that failed a check and passed unchanged, on d's or e's rerun or on `salon plan recheck`: the repository, check, test, commit and time. `/usage` lists them by test with the count and the last time, and `task_status` names those of its task. A store that cannot be read or written never fails a check. This is R6 of `desk_and_dogfooding_plan.md`.
  Size: unmarked. SAL-TK-175 (336,377 tokens): merged.
- **j** The whole is shown working: `docs/salon/design.md` says what is kept and told of a failed check, what a fault is, the one rerun and the list of flaky tests, and a process-tier test drives a check that faults once and passes through a plan's branch.
  Landed 2026-12-04T07:48:17Z.
- **k** Add to the `process` check's command in `docs/salon/salon.json`: `--blame-hang --blame-hang-timeout 5m --blame-hang-dump-type none`. It can be done at once; step c makes salon name the test. Check once that no test of the tier is silent for 5 minutes under load.
  Not done.

## Mends

- SAL-TK-169: merged.
- SAL-TK-177: merged.
- SAL-TK-183: merged.

## Landings

- 2026-12-04T07:48:14Z gate j: approved by cowtrix.
- 2026-12-04T07:48:17Z gate j: landed.

## Carried after taking in

- 2026-12-04T07:22:30Z checks at afefcb4c366f. No check was run there. Carried: 'build' passed at a6f41f05b84a (3 paths changed since); 'test' passed at a6f41f05b84a (3 paths changed since).

## Changes

- 2026-12-04T00:49:26Z change 1 proposed: You asked for the hand merge's three unreviewed changes and d's standing review finding to be corrected; salon refused a mend, so this folds them into step e.
  - Changed e, which was: - [ ] [[e]] {after d} A task's check step uses d's judgement and rerun. A check that still faults does not send the work back to its author: the task stops escalated, saying it was a fault and what both runs said, and the user may have the check run again. A real failure is sent back as now. The task's log and page show a pass on the second run. Tests in the simulation.
  - and would be: - [ ] [[e]] {after d} A task's check step uses d's judgement and rerun. A check that still faults does not send the work back to its author: the task stops escalated, saying it was a fault and what both runs said, and the user may have the check run again. A real failure is sent back as now. The task's log and page show a pass on the second run. Tests in the simulation. The task also reviews and corrects what d's merge by hand at a8e9fa2 left unreviewed: `OwnerNews.Printed` giving `FailedCheckText.ForOwner` with no output and then the end of each run where there was a rerun; `CheckFaults.CrashLineLimit`, 300, in place of `ReportText.FirstErrorLimit`; and `OwnerNews.End` cutting at `FailedCheckText.OwnerTailShown` in place of `PrintedKept`. It mends a finding of d's reviewer: `CheckFaults.Of` returns null where `ReportText.Of` does, before looking for a crash line, so a build that prints only a crash line is not judged a fault; `CheckFaultsTests` gets that case.
- 2026-12-04T00:49:40Z change 1: approved by cowtrix.

## Escalations

- Task `SAL-TK-157` (Failed checks give report, start and end): escalated. It stopped at step `implement`, which gave as its reason: "No loop to retry" Its last attempt said: "claude exited with code 1. You've hit your 5-hour limit · resets 5:50am (Australia/Sydney)" It changed 16 files, among them docs/salon/plans/SAL-PL-17-failed-checks-say-why.md, src/Salon.Core/FailedCheckText.cs, src/Salon.Core/PlanRun.cs, src/Salon.Core/PromptBuilder.cs, src/Salon.Core/ReportText.cs, src/Salon.Engine/Driver.cs. It used 628812 tokens.
  It went as far as the user.
  The plan's owner had no turn on it that ended well, so it went up by itself.
  The Desk had no turn on it that ended well, so it went up by itself.
- Task `SAL-TK-160` (Rerun faulted and few-test failed checks): escalated. It stopped at step `implement`, which gave as its reason: "No loop to retry" Its last attempt said: "claude exited with code 1. You've hit your 5-hour limit · resets 5:50am (Australia/Sydney)" It changed 18 files, among them docs/salon/plans/SAL-PL-17-failed-checks-say-why.md, src/Salon.Cli/PlanCheck.cs, src/Salon.Core/CheckFaults.cs, src/Salon.Core/DotnetTestReader.cs, src/Salon.Core/Owner.cs, src/Salon.Core/PlanRun.cs. It used 502622 tokens.
  It went as far as the user.
  The plan's owner had no turn on it that ended well, so it went up by itself.
  The Desk had no turn on it that ended well, so it went up by itself.
- Task `SAL-TK-157` (Failed checks give report, start and end): escalated. It stopped at step `review`, which gave as its reason: "Its work conflicts with sal/pl-17 in docs/salon/plans/SAL-PL-17-failed-checks-say-why.md." It changed 16 files, among them docs/salon/plans/SAL-PL-17-failed-checks-say-why.md, src/Salon.Core/FailedCheckText.cs, src/Salon.Core/PlanRun.cs, src/Salon.Core/PromptBuilder.cs, src/Salon.Core/ReportText.cs, src/Salon.Engine/Driver.cs. It used 788058 tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "Conflicts with sal/pl-17 in the plan's document, likely b's tick beside merged c's. I found no fix with my tools: update_task uses the same conflict test, and a retried author may not write that file. The 16-file work needs that conflict resolved, keeping both ticks."
  The Desk passed it up, saying: "Keep the work (788k tokens); merge by hand. In a spare worktree on sal/tk-157: `git merge --no-ff --no-commit sal/pl-17`, keep both ticks (b by SAL-TK-157, c by SAL-TK-159), add the file, commit with `git -c user.name=salon -c user.email=salon@localhost commit -m 'salon: bring SAL-TK-157 up to date'`. Remove the worktree, run `salon update SAL-TK-157`, then `salon retry SAL-TK-157`. Do it before SAL-TK-160 ends if you can."
- Task `SAL-TK-160` (Rerun faulted and few-test failed checks): escalated. It stopped at step `review`, which gave as its reason: "Its work conflicts with sal/pl-17 in docs/salon/plans/SAL-PL-17-failed-checks-say-why.md." It changed 18 files, among them docs/salon/plans/SAL-PL-17-failed-checks-say-why.md, src/Salon.Cli/PlanCheck.cs, src/Salon.Core/CheckFaults.cs, src/Salon.Core/DotnetTestReader.cs, src/Salon.Core/Owner.cs, src/Salon.Core/PlanRun.cs. It used 702355 tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "Same conflict as SAL-TK-157, in the plan's document, likely d's tick beside merged c's. My tools can't fix it: update_task uses the same conflict test, and a retried author may not write that file. Resolve it keeping both ticks; if 157 merges first, check b's tick too."
  The Desk passed it up, saying: "Keep it: its last review passed. Wait until SAL-TK-157 is merged into sal/pl-17, then merge by hand once: in a spare worktree on sal/tk-160, merge sal/pl-17, keep every tick, resolve any code conflicts keeping both b and d, build and test, commit as `git -c user.name=salon -c user.email=salon@localhost commit -m 'salon: bring SAL-TK-160 up to date'`. Then `salon update SAL-TK-160` and `salon retry SAL-TK-160`."
- Task `SAL-TK-157` (Failed checks give report, start and end): escalated. It stopped at step `review`, which gave as its reason: "Its work conflicts with sal/pl-17 in docs/salon/plans/SAL-PL-17-failed-checks-say-why.md." It changed 16 files, among them docs/salon/plans/SAL-PL-17-failed-checks-say-why.md, src/Salon.Core/FailedCheckText.cs, src/Salon.Core/PlanRun.cs, src/Salon.Core/PromptBuilder.cs, src/Salon.Core/ReportText.cs, src/Salon.Engine/Driver.cs. It used 878076 tokens.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "Same plan-document conflict again, now at 878,076 tokens (up 90,018 since last time). Another retry is unlikely to clear it. The document conflict in the task's branch has to be resolved keeping both ticks, or the task ended and step b redone from the current sal/pl-17."
- The landing's check `process` failed on the plan's branch at 8d3c0bf82887. No gate is shown until the checks pass, on the branch once it has moved or on that commit run again. Where it failed for nothing in the code, running it again on that commit is the user's to do, with `salon plan recheck SAL-PL-17`, and you have no tool for it. If a change to the plan's files would mend it, call `mend` with what the mend's task is to be told. You may do that only so often.
  It went as far as the user.
  The plan's owner ended its turn with nothing done about it and nothing said of it, so it went up by itself.
  The Desk passed it up, saying: "Don't recheck 8d3c0bf: sal/pl-17 has moved since, and SAL-TK-177 mended the 6 failed tests (their 4 classes passed 55/55 by name; full process tier not run). Let the new commit's checks finish. It may still hit 60 min: Engine tests alone took 32m37s in the failed run and Host tests didn't finish. If so, run the tier by hand on an idle machine with --blame-hang."
- The landing's check `process` failed on the plan's branch at 7d194dec0cd2. No gate is shown until the checks pass, on the branch once it has moved or on that commit run again. Where it failed for nothing in the code, running it again on that commit is the user's to do, with `salon plan recheck SAL-PL-17`, and you have no tool for it. If a change to the plan's files would mend it, call `mend` with what the mend's task is to be told. You may do that only so often.
  It went as far as the user.
  The plan's owner passed it up, saying: "Mend SAL-TK-177 used; another refused. At 7d194dec0cd2 one test fails: CommandReportWordingTests.A_crashed_build_..._reason_told line 97 calls SummaryWriter.Write(events, config); from the code it needs (events, config, config). Also stopped at 60 min in Host tests, twice: Engine took 26-33 min, against 9 min recorded 12-03. TK-177 saw load, found no hang, ran no Host tests. A recheck alone won't pass: the test needs the fix."
  The Desk passed it up, saying: "Recheck alone won't pass. On sal/pl-17 change the test's SummaryWriter.Write(events, config) to (events, config, config): main's signature now takes weights second, so this likely came with taking main in, after SAL-TK-177. No mend is left, so by hand. Also on main set checkTimeoutMinutes to 120 and add step k's --blame-hang: Engine tests alone take 26-33 min of the 60."

## Budget

3,705,817 of 4,476,880 tokens used: 3,144,399 by its tasks, 561,418 by its owner's turns.
- Approved with 2,476,880 by cowtrix.
- 1,500,000 added by cowtrix.
- 500,000 added by cowtrix.

## Friction

- The budget was added to.
- main conflicted with the plan's branch in src/Salon.Host/FolderTaskFeed.cs.
- The check 'process' failed for the landing at gate j.
- The checks for the landing at gate j were stopped: the branch moved from 1c36536a6efb to 7d194dec0cd2.
- The check 'process' failed for the landing at gate j.
- The budget was added to.
- The checks for the landing at gate j were stopped: the branch moved from dffb0da43aea to a6f41f05b84a.
- The checks for the landing at gate j were stopped: the branch moved from a6f41f05b84a to afefcb4c366f.
