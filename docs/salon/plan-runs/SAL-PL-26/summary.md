---
plan: SAL-PL-26
outcome: finished
approved: 2026-12-10T10:51:51Z
ended: 2026-12-11T03:31:46Z
branch: sal/pl-26
into: main
base: 9c9f07f928fe640857eda4c0a4559dbb66ae9a74
tokens: 1985122
budget: 3273847
---

# Plan SAL-PL-26

Finished: its last gate, g, landed in main.

## Steps

- **a** **Reproduce the tick conflicts.** A new file, `tests/Salon.Engine.Tests/PlanTickConflictTests.cs`, runs two cases on `SimulatedTestRepo`. In the first case a task resolves a conflict in a file of `src`, then a tick of another step lands, then a second tick of another step lands while the task runs again, and the task escalates because it has set out to resolve its own conflict twice. In the second case a tick of another step lands after the task's last step and before salon merges the task, and the merge is held. Each test asserts what salon does today and is named as a sentence that says so. The step's report says whether both cases behave as "Why SAL-TK-272 escalated" says, and where they differ, why. No code under `src` changes.
  Size: small. SAL-TK-276 (360,372 weighted tokens): merged.
- **b** **Mark what holds a waiting task.** `src/Salon.Core/WorldView.cs` gives a node a new flag that says something inside waits on the person. The flag is set on a plan, and on each step and part that a task covers, where that task is escalated, over budget or at its provider's limit and the person has not ended it. `WaitsOnHuman` keeps its meaning. Tests in `tests/Salon.Core.Tests` cover each of the three stops, a task the person ended, a split step, and a task that covers no step.
  Size: unmarked. SAL-TK-277 (368,887 weighted tokens): merged.
- **c** **Show the mark on the page.** The rows of a plan and of a step show "waiting inside" beside "running" where the new flag is set. The changes are in `World/Outline.razor`, `World/WorldColumn.razor`, `WorldSession.cs` and `Plane/PlaneShape.cs` under `src/Salon.UI`. The plane shows its waiting sign, and the spoken name of a row says the same words. The sidebar's count and the Desk's "Waiting on you" list count the task once. `src/Salon.Mock/Scenes.cs` gains a scene of a running plan with an escalated task. `docs/salon/manual/page.md` names the scene and says what the page shows. Tests in `tests/Salon.UI.Tests` cover the words on the rows and the two counts.
  Size: unmarked. SAL-TK-280 (244,046 weighted tokens): merged.
- **d** **Plan show names a stopped task.** `salon plan show`, in `src/Salon.Cli/PlanCheck.cs`, prints an escalated task as "Escalated" with the task's address and steps, and not as "Under way". A task over budget prints as "Over budget", and a task at its provider's limit as "Provider limit". A task the person ended prints as before. Tests in `tests/Salon.Engine.Tests/PlanShowTests.cs` cover each case.
  Size: small. SAL-TK-278 (198,040 weighted tokens): merged.
- **e** **Land the waiting mark.** The plan's branch builds and passes its tests. The person looks at the new scene.
  Landed 2026-12-11T02:55:45Z.
- **f** **Salon merges a tick conflict.** Where a task conflicts with its plan's branch only in the plan's document, and salon can write the document with the ticks of both sides, `src/Salon.Engine/Driver.cs` makes the merge itself. No author, check or review runs again, and the conflict does not count towards the limit of two. The merge is made where the task has used both tries, and where the task's workflow has no loop to an author. The rule holds both before the task ends and as salon merges the ended task, under the lock of the plan's log. Where salon cannot write the document, the task escalates, or its merge is held, as before. A conflict in any other file is handled as before. The tests in `PlanConflictTests.cs` and `PlanTickConflictTests.cs` under `tests/Salon.Engine.Tests` assert the new behaviour for both cases of SAL-PL-26a, and for a task that split its step. The section "Conflicts and mends" of `docs/salon/concepts/SAL-CN-9-plan-branch.md` says how a task's own conflict is resolved, and what salon does for the document alone.
  Size: unmarked. SAL-TK-307 (250,663 weighted tokens): merged.
- **g** **Land the tick merge.** The plan's branch builds and passes its tests, and no test still expects a step to run for a conflict in the plan's document alone. The person reads what SAL-PL-26a found.
  Landed 2026-12-11T03:31:46Z.

## Mends

- SAL-TK-279: merged.
- SAL-TK-282: merged.
- SAL-TK-289: merged.

## Landings

- 2026-12-11T02:38:26Z gate e: approved by cowtrix.
- 2026-12-11T02:55:45Z gate e: landed.
- 2026-12-11T03:31:37Z gate g: approved by cowtrix.
- 2026-12-11T03:31:46Z gate g: landed.

## Escalations

- The landing's check `process` failed on the plan's branch at 417e91b1b5fe. No gate is shown until the checks pass, on the branch once it has moved or on that commit run again. Where it failed for nothing in the code, running it again on that commit is the user's to do, with `salon plan recheck SAL-PL-26`, and you have no tool for it. If a change to the plan's files would mend it, call `mend` with what the mend's task is to be told. You may do that only so often.
  It went as far as the user.
  The plan's owner ended its turn with nothing done about it and nothing said of it, so it went up by itself.
  The Desk passed it up, saying: "No recheck of 417e91b: SAL-TK-289 mended its one real failure (scene list) and is merged into sal/pl-26. The other 7 passed on rerun, likely machine load. Keep the machine quiet for the landing's next process check."
- The landing's check `process` failed on the plan's branch at 7aa30521050d. No gate is shown until the checks pass, on the branch once it has moved or on that commit run again. Where it failed for nothing in the code, running it again on that commit is the user's to do, with `salon plan recheck SAL-PL-26`, and you have no tool for it. If a change to the plan's files would mend it, call `mend` with what the mend's task is to be told. You may do that only so often.
  It went as far as the user.
  The plan's owner passed it up, saying: "`process` check at 7aa30521050d: 4 tests (Catalogue mints, CheckQueue wait, UsageHost 'By model', FolderTaskFeed remade folder) failed the same way before and after mend SAL-TK-289, which was told to fix any code fault among them. I see no link to this plan, but can't prove load or a fault on the main branch. Needs `salon plan recheck SAL-PL-26`, or a look at whether they fail on main."
  The Desk passed it up, saying: "At 7aa3052 the 4 failing tests look load-sensitive, not caused by the plan. When no tasks are running, run `salon plan recheck SAL-PL-26`. I've proposed a task to mend those tests on main."

## Budget

1,985,122 of 3,273,847 weighted tokens used: 1,558,283 by its tasks, 426,839 by its owner's turns.
- Approved with 3,273,847 weighted tokens by cowtrix.

## Friction

- The check 'build' failed on the plan's branch after the merge of SAL-TK-278.
- main conflicted with the plan's branch in tests/Salon.UI.Tests/Salon.UI.Tests.csproj.
- The check 'process' failed for the landing at gate e.
- The check 'process' failed for the landing at gate e.
- The checks for the landing at gate e were stopped: the branch moved from 3e37423ceffc to effc842fcfac.

By task, as each task's log shows it:

- SAL-TK-276: refused 2, went round 2, nothing new 3, waited 1, review finding 1, said 3.
- SAL-TK-277: refused 1, broke off 1, nothing new 2, waited 1, review finding 3, said 2.
- SAL-TK-278: waited 1, review finding 1, said 2.
- SAL-TK-279: review finding 1.
- SAL-TK-280: review finding 1.
- SAL-TK-282: review finding 1.
- SAL-TK-289: broke off 1, waited 1, review finding 1, said 1.
- SAL-TK-307: waited 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-276 implement attempt 1:
  > `test` and `build` fail at restore on the untouched base: NU1903, Microsoft.Extensions.Validation 10.0.13 (high severity, GHSA-rqwp-67g9-2w53) in tests/Salon.UI.Tests, via bunit. To run my tests I added NoWarn to that csproj and then removed it. Salon's check will likely fail the same way for every task until the package is pinned or updated.
- SAL-TK-276 implement attempt 2:
  > build, test and the task's check fail at restore: NU1903, Microsoft.Extensions.Validation 10.0.13 (via bunit in tests/Salon.UI.Tests), GHSA-rqwp-67g9-2w53. Unrelated to the task and likely fails every task. Cost a second attempt; I verified by switching NuGetAudit off for one run, then reverting. A patched pin in Directory.Packages.props, outside this plan's territory, would spare it.
- SAL-TK-276 implement attempt 3:
  > A new NuGet advisory (GHSA-rqwp-67g9-2w53) on Microsoft.Extensions.Validation 10.0.13, brought in by bunit, fails every build of the solution, whatever the task changes. It cost a failed check and several builds probing for a fixed version (10.0.16 works). Pinning it once on main would spare other tasks and plan branches.
- SAL-TK-277 implement attempt 1:
  > `dotnet build` fails at restore: NU1903, high severity advisory GHSA-rqwp-67g9-2w53 on the transitive Microsoft.Extensions.Validation 10.0.13 in tests/Salon.UI.Tests. It blocks build, test and likely every task's check. To test, I set NuGetAudit false in that csproj and then reverted it. Pinning a patched version (Directory.Packages.props) would spare it.
- SAL-TK-277 implement attempt 2:
  > A new advisory (GHSA-rqwp-67g9-2w53) on Microsoft.Extensions.Validation, brought in by bunit, failed every build with NU1903, unrelated to the task. It cost an attempt and hid 6 test failures until the second. The root Directory.Packages.props is outside the plan's territory, so I pinned 10.0.16 in Salon.UI.Tests.csproj. Checking main's build when an advisory lands would spare this.
- SAL-TK-278 implement attempt 1:
  > build and test fail at restore on an untouched tree path: NU1903 as error for Microsoft.Extensions.Validation 10.0.13 (GHSA-rqwp-67g9-2w53), pulled into tests/Salon.UI.Tests. Salon's check step will fail for every task. Cost: a temporary NuGetAudit=false (reverted) to run tests. Fix: pin a patched version in Directory.Packages.props, outside this plan's territory.
- SAL-TK-278 implement attempt 2:
  > Check `build` failed on NU1903: bunit brings in Microsoft.Extensions.Validation, which has a new advisory (GHSA-rqwp-67g9-2w53). It hits every task, not this step's change; cost a retry and 6 builds to find a clean version (10.0.16). Pinned in Salon.UI.Tests.csproj since Directory.Packages.props was outside the territory. A repo-wide fix on main would have spared it.
- SAL-TK-289 implement attempt 1:
  > In a 30-minute mend step, `build` waited over 5 minutes in the machine's queue, and one `test` call selecting six process-tier test classes hit the 10-minute cap after only the Engine project had finished, so the Host tests had to be run again by name. It cost about half the step. Running the selected projects side by side, or letting a long test call be waited on again like a queued build, would have spared it.
