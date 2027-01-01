---
plan: SAL-PL-119
outcome: landed
approved: 2027-01-01T02:04:56Z
ended: 2027-01-01T06:29:14Z
branch: sal/pl-119
into: main
base: fd03e673677b9f69e8fa92f13dfb6d774b3224a3
tokens: 2907805
budget: 3058830
---

# Plan SAL-PL-119

Landed: its last gate, f, landed in main. At that landing these waited on the person to be marked done: SAL-PL-119g.

## Steps

- **a** **Ask in bulk what has landed.** In `PlanLandings.Land`, the tasks whose merge the plan's tip holds and the repository's branch does not are found once, for `Unauthorised` and `Squashed` both: what is behind the plan's tip with one question in place of `IsAncestor` for each task, and what has landed with one call of `LandedWork.Judge` in place of `LandedWork.In` for each. Where `Judge` does not know of one of them, the landing ends as it does today when git fails: nothing is merged, withdrawn or recorded, and it is tried again. What a landing carries, refuses and names in its commit stays the same. Tests on the simulated repository count the questions a landing asks, and catch a count that grows with the tasks of the plan or with the squashes recorded, a task landed by an earlier gate named again, a task's work carried by a squash taken for not landed, and an approval withdrawn or a landing merged where the question failed.
  Size: unmarked. SAL-TK-1263 (414,569 weighted tokens): merged.
- **b** **Record slow landings and rounds.** `Salon.Engine` adds a line to `slow-work.jsonl` in salon's data folder for each landing (`PlanLandings.Land`, wherever it is called from), taking in and reading of a plan by `PlanScheduler`, and round of `PlanRunner`, that takes more than 30 seconds: when it began, how long it took, the repository, and the plan where there is one. A landing's line also gives the time up to the gate's tick and after it, and a round's line the part of the round that took longest. The file keeps the newest 200 lines. A file that cannot be written stops nothing. `docs/salon/manual/server.md` names the file and what it is for. Tests with a made clock catch a slow landing with no line, also one made outside a round, quick work with one, the wrong plan or part named, a file that grows past its limit, and work stopped by a file that cannot be written.
  Size: unmarked. SAL-TK-1264 (457,084 weighted tokens): merged.
- **c** **Land quick merges and their record.** Judge from the accounts whether a landing still asks git more the more tasks or squashes there are, whether a landing could now let through what it refused before, and whether a failed question could withdraw an approval.
  Landed 2027-01-01T04:25:25Z.
- **d** **Advisory checks hold no place.** `PlanScheduler.Wanted` wants no place for a gate not approved where every check of the landing that is not advisory has, at the plan's tip, passed in the run, been kept, been carried or been skipped, whether the run is still to begin, under way or cut off, nor for a gate held for its owner's turn. Where the repository's branch has moved and no check of the landing has begun at the tip, the plan takes its place as today and takes the branch in first. `PlanScheduler.Read` takes nothing in while only advisory checks are left of a run begun, and gives the gate though the plan is not at the head, only where the place was given up for this reason alone: every other reason of `Wanted` to want no place, a fork's hold among them, still starts no run. The gate is shown as today once the run ends and its owner has had its turn. A commit on the plan's branch, by a task's merge or by hand, ends this, and the gate takes a place again. An advisory check that runs off the head asks for the machine and for its turn as no head's command. SAL-CN-20 changes where it says that a plan holds its place until the gate is shown, that a gate waiting for its owner keeps the place and that a plan behind the head has no landing checks run. SAL-CN-10 adds, where it says that an advisory check can delay a gate, that the plan holds no place meanwhile and that the delay has no bound while heads ask for the machine. Tests copy `tests/Salon.Engine.Tests/PlanSchedulerTests.cs` and catch a place kept while only `process` is left, both where `build` and `test` passed in the run and where they were carried or skipped, a place given up while `test` is left, the repository's branch taken in under the advisory run, a run started under a fork's hold or a pause, a gate never shown after a restart during the run, a gate shown before the advisory check has ended, and a gate shown for a commit that is no longer the tip.
  Size: unmarked. SAL-TK-1274 (680,005 weighted tokens): merged.
- **e** **A begun mend goes next.** `MergeGate` in `src/Salon.Core/MergeQueue.cs` gains whether the approved landing has a mend begun and not merged, left out of the file where false, and `PlanPlace.AtHeadAsLogged` fills it from the plan's log. `MergeQueueFile` orders such places directly behind the head, first come, first served among them, before the other approved work. The head is never displaced. A salon of an older build still reads the file. SAL-CN-20 says the order. Tests copy `tests/Salon.Engine.Tests/MergeQueueTests.cs` and `PlanSchedulerTests.cs`, and catch a mend stopped at its budget that rejoins behind other approved landings, a head displaced, a landing with no mend begun put first, a place that keeps its rank once the mend has merged or the approval is withdrawn, and a file without the new member refused.
  Size: small. SAL-TK-1276 (435,793 weighted tokens): merged.
- **f** **Land the shorter holds on the queue.** Judge from the accounts whether a gate can be shown on a commit its checks did not pass on, whether a check can start under a fork's hold or a pause, whether a gate can wait for ever once its advisory check has begun, and whether any landing but one whose mend has begun can pass other approved work.
  Landed 2027-01-01T06:29:14Z.
- **g** **See the next landings merge.** Install a build that holds the landing, start the server again, and look at the next five or so landings: each merges within about 30 seconds of having its approval, its passed checks and the head of the queue, and no plan is at the head while only `process` runs. `slow-work.jsonl` has a line for each landing that took longer, with the time before and after its tick.
  Not done.

## Landings

- 2027-01-01T03:37:12Z gate c: checks at 30a63881ba6a. The advisory check 'process' timed out, which did not hold the gate. Carried, not run there: 'build' passed at 30a63881ba6a (0 paths changed since); 'test' passed at 30a63881ba6a (0 paths changed since).
- 2027-01-01T04:08:56Z gate c: approved by cowtrix.
- 2027-01-01T04:24:07Z gate c: checks at ee0c603d4026. No check was run there. Carried: 'build' passed at ee0c603d4026 (0 paths changed since); 'test' passed at ee0c603d4026 (0 paths changed since).
- 2027-01-01T04:25:25Z gate c: landed.
- 2027-01-01T05:56:09Z gate f: checks at 78f63cfe0cb0. The advisory check 'process' timed out, which did not hold the gate. Carried, not run there: 'build' passed at 78f63cfe0cb0 (0 paths changed since); 'test' passed at 78f63cfe0cb0 (0 paths changed since).
- 2027-01-01T06:22:09Z gate f: approved by cowtrix.
- 2027-01-01T06:28:22Z gate f: checks at f579b42a5870. No check was run there. Carried: 'build' passed at f579b42a5870 (0 paths changed since); 'test' passed at f579b42a5870 (0 paths changed since).
- 2027-01-01T06:29:14Z gate f: landed.

## Carried after a task's merge

- 2027-01-01T02:36:05Z checks of task 20270101-1307-reviewed's merge at 37ece046257e. No check was run there. Carried: 'build' passed at 35cf98484bc2 in task 20270101-1307-reviewed's check step (2 paths changed since); 'test' passed at 35cf98484bc2 in task 20270101-1307-reviewed's check step (2 paths changed since).
- 2027-01-01T05:16:11Z checks of task 20270101-1528-reviewed's merge at 5ba93fc0f787. No check was run there. Carried: 'build' passed at 6352d5f2ed7e in task 20270101-1528-reviewed's check step (2 paths changed since); 'test' passed at 6352d5f2ed7e in task 20270101-1528-reviewed's check step (2 paths changed since).
- 2027-01-01T05:30:06Z checks of task 20270101-1617-reviewed's merge at 53c30e760fa2. No check was run there. Carried: 'build' passed at cb6c361a197e in task 20270101-1617-reviewed's check step (2 paths changed since); 'test' passed at cb6c361a197e in task 20270101-1617-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

2,907,805 of 3,058,830 weighted tokens used: 1,987,451 by its tasks, 920,354 by its owner's turns.
- Approved with 3,058,830 weighted tokens by cowtrix.

## Friction

- The advisory check 'process' timed out for the landing at gate c, which did not hold the gate.
- The advisory check 'process' timed out for the landing at gate f, which did not hold the gate.

By task, as each task's log shows it:

- SAL-TK-1263: refused 1, waited 1, review finding 1.
- SAL-TK-1264: refused 2, review finding 1.
- SAL-TK-1274: refused 1, waited 1, review finding 1, compressed 1.
- SAL-TK-1276: review finding 1.
