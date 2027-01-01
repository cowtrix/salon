# Landings merge in seconds, and gates and stopped mends hold the merge queue less

An approved landing merges within seconds of its checks passing, a gate lets the merge queue go while
only an advisory check is left, and an approved landing whose mend was stopped is next in the queue once
it goes on. The person's words, 2027-01-01, on an offer to draft a plan for what SAL-PL-118 does not
cover: "Yes please".

Display title: Quicker landings

Icon: ⏩

Territory: `src/**`, `tests/**`, `docs/salon/concepts/**`, `docs/salon/manual/**`

## What was measured

The logs of this repository, 29 December 2026 to 1 January 2027. The merge queue (SAL-CN-20) went
live on 31 December at 12:29.

- **From checks passed, or a later approval, to merged:** 0.8 to 11.5 minutes in 16 landings. Landings
  made before the queue was live are as slow, so the queue is not the cause.
- **Where the time goes:** from the gate's tick to the landing's commit took 20 to 277 seconds, and it
  grows with the tasks the plan has merged so far (correlation 0.81, about 10 to 20 seconds a task).
  From the checks or the approval to the tick took 25 to 477 seconds. The same question is asked there
  once more, which explains most of it. In SAL-PL-102 on 30 December and in SAL-PL-109 about 250 seconds
  stay unexplained, so step a alone may not make every landing quick.
- **The advisory check:** in 8 gates prepared on 31 December, `process` ran for 123 minutes in all,
  nearly all with its plan at the head of the queue.
- **A stopped mend:** SAL-PL-103 was approved, had the head and was mending when its budget ran out.
  The budget was raised after 4 minutes, and the mend waited 189 minutes for the head. That was before
  approved work went ahead of gates (SAL-PL-105j). About 17 of those minutes went to a gate not
  approved, and the rest to landings that were approved too, which that order does not change.

## What is there already

- `PlanLandings.Land` (`src/Salon.Engine/PlanLandings.cs`) asks for each task of the plan whether the
  repository's branch holds its work: once in `Unauthorised`, before the gate is ticked, and once in
  `Squashed`, after it. Both use `LandedWork.In`.
- `LandedWork.In` (`src/Salon.Engine/LandedWork.cs`) asks git once or more for every squash any log
  recorded, until one holds the commit. There are about 155, and `IsAncestor` in the git adapter
  starts up to three git processes of about 20 ms each. `LandedWork.Judge` answers for many commits from whole
  histories, with a fixed number of questions: git lists the history behind 103 of them in 0.04 s.
- `Land` runs inside the server's round (`PlanRunner.RunOnceAsync` in `src/Salon.Host/PlanRunner.cs`)
  and under the lock of the plan's log. While it runs no other plan, owner, Desk or Specialist is served.
- Both passes also ask `IsAncestor` once for each task, whether the plan's tip holds its merge.
- Where git fails, `LandedWork.In` throws, and the landing is tried again with nothing recorded.
  `Judge` throws nothing: it says that it does not know.
- The server lands an approved plan in its round. An approval from the page or a command calls `Land`
  outside any round.
- `PlanBranches.CheckLandingAsync` runs a landing's checks as one run, in the order `landing` names
  them, and records `LandingChecked` after the last. The log's record of the run names what has
  passed so far, and a run cut off is gone on with from there. In 22 of the 23 runs with an advisory
  check since 30 December, `build` and `test` were carried and only `process` was run.
- `PlanScheduler.Wanted` keeps a plan's place until its gate is shown. `PlanScheduler.Read` takes the
  repository's branch in where it has moved and the gate is not shown yet.
- `MergeQueueFile` (`src/Salon.Engine/MergeQueue.cs`) orders the places behind the head in two groups:
  approved landings and tasks, then plans whose gate is not approved.

## The author's choices

Landing in bulk:

- **Where `Judge` does not know, the landing does what it does today when git fails.** Nothing is merged,
  withdrawn or recorded, and it is tried again. Taking the task for not landed could withdraw the
  person's approval over one failed question.
- **Only the landing is changed.** `PlanFinishing` and `SpecialistEvents` ask `LandedWork.In` too, and
  neither was seen to be slow. The record of step b shows whether they are.

The advisory check:

- **The gate is still shown only after the advisory check ends.** The person goes on deciding with its
  result in view. The other way, showing the gate at once and adding the result later, would save the
  person the wait too, but asks for a decision without the result.
- **The gate can be shown later than today.** Off the head, a `process` run that still waits for the
  machine is passed by every command of a head, with no bound (SAL-CN-6, "Heads go first"). Once it
  runs, nothing passes it.
- **The place is given up once no check that can hold the gate is left to run on the commit,** each one
  passed, kept, carried or skipped. Where all are carried, that is as soon as the gate is due. The order
  of the checks stays that of `landing`, so an advisory check named before another one is still run
  with the place held.
- **Nothing is taken in while only advisory checks are left,** or a branch that moves often would start
  the gate's checks over for ever. A gate shown stands though the repository's branch moves, and this
  is the same case some minutes sooner.
- **The advisory run is then not a head's command,** and waits behind those of the head (SAL-PL-118).
- **A gate held for its owner's turn takes no place either.** Nothing is left that needs the queue, and
  nothing is taken in under it today.
- **Only this reason lets a plan off the head have its gate checked.** A fork, a pause, a person awaited
  and every other reason to have no place still start no run.

The stopped mend:

- **The place is not kept while the mend stands still.** That would hold every other landing up for as
  long as the person is away.
- **A landing approved and conflicted, whose mend has begun, goes directly behind the head when it takes
  a place again.** Only the head starts a mend after an approval, so such a landing has had the head once.
  The plan's log says all of this, and nothing new is remembered.
- **Tasks of no plan are left as they are.** None was seen to lose its place this way.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-1263} **Ask in bulk what has landed.** In `PlanLandings.Land`, the tasks whose merge the plan's tip holds and the repository's branch does not are found once, for `Unauthorised` and `Squashed` both: what is behind the plan's tip with one question in place of `IsAncestor` for each task, and what has landed with one call of `LandedWork.Judge` in place of `LandedWork.In` for each. Where `Judge` does not know of one of them, the landing ends as it does today when git fails: nothing is merged, withdrawn or recorded, and it is tried again. What a landing carries, refuses and names in its commit stays the same. Tests on the simulated repository count the questions a landing asks, and catch a count that grows with the tasks of the plan or with the squashes recorded, a task landed by an earlier gate named again, a task's work carried by a squash taken for not landed, and an approval withdrawn or a landing merged where the question failed.
  - Files: `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Engine/LandedWork.cs`, `tests/Salon.Engine.Tests/**`
  - Same file: the open steps of other plans that list these files change other behaviour, none how it is asked what has landed. Whichever lands second keeps the other's behaviour.
- [x] [[b]] {by SAL-TK-1264} **Record slow landings and rounds.** `Salon.Engine` adds a line to `slow-work.jsonl` in salon's data folder for each landing (`PlanLandings.Land`, wherever it is called from), taking in and reading of a plan by `PlanScheduler`, and round of `PlanRunner`, that takes more than 30 seconds: when it began, how long it took, the repository, and the plan where there is one. A landing's line also gives the time up to the gate's tick and after it, and a round's line the part of the round that took longest. The file keeps the newest 200 lines. A file that cannot be written stops nothing. `docs/salon/manual/server.md` names the file and what it is for. Tests with a made clock catch a slow landing with no line, also one made outside a round, quick work with one, the wrong plan or part named, a file that grows past its limit, and work stopped by a file that cannot be written.
  - Files: `src/Salon.Host/PlanRunner.cs`, `src/Salon.Engine/SlowWork.cs`, `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Engine/PlanScheduler.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/server.md`
  - Same file: the open steps of other plans that list these files change other behaviour, none the timing of this work. `SAL-PL-119a` changes what a landing asks, and this step only times the landing. Whichever lands second keeps the other's behaviour.
- [x] [[c]] {after a, b; gate} **Land quick merges and their record.** Judge from the accounts whether a landing still asks git more the more tasks or squashes there are, whether a landing could now let through what it refused before, and whether a failed question could withdraw an approval.
  - Read: account of SAL-PL-119a
  - Read: account of SAL-PL-119b
- [x] [[d]] {after c, SAL-PL-118d; by SAL-TK-1274} **Advisory checks hold no place.** `PlanScheduler.Wanted` wants no place for a gate not approved where every check of the landing that is not advisory has, at the plan's tip, passed in the run, been kept, been carried or been skipped, whether the run is still to begin, under way or cut off, nor for a gate held for its owner's turn. Where the repository's branch has moved and no check of the landing has begun at the tip, the plan takes its place as today and takes the branch in first. `PlanScheduler.Read` takes nothing in while only advisory checks are left of a run begun, and gives the gate though the plan is not at the head, only where the place was given up for this reason alone: every other reason of `Wanted` to want no place, a fork's hold among them, still starts no run. The gate is shown as today once the run ends and its owner has had its turn. A commit on the plan's branch, by a task's merge or by hand, ends this, and the gate takes a place again. An advisory check that runs off the head asks for the machine and for its turn as no head's command. SAL-CN-20 changes where it says that a plan holds its place until the gate is shown, that a gate waiting for its owner keeps the place and that a plan behind the head has no landing checks run. SAL-CN-10 adds, where it says that an advisory check can delay a gate, that the plan holds no place meanwhile and that the delay has no bound while heads ask for the machine. Tests copy `tests/Salon.Engine.Tests/PlanSchedulerTests.cs` and catch a place kept while only `process` is left, both where `build` and `test` passed in the run and where they were carried or skipped, a place given up while `test` is left, the repository's branch taken in under the advisory run, a run started under a fork's hold or a pause, a gate never shown after a restart during the run, a gate shown before the advisory check has ended, and a gate shown for a commit that is no longer the tip.
  - Files: `src/Salon.Engine/PlanScheduler.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Core/PlanRun.cs`, `tests/Salon.Engine.Tests/**`, `tests/Salon.Core.Tests/**`, `docs/salon/concepts/SAL-CN-10-gate.md`, `docs/salon/concepts/SAL-CN-20-merge-queue.md`
  - Same file: the open steps of other plans that list these files change other behaviour, none when a gate gives its place up. Whichever lands second keeps the other's behaviour.
- [x] [[e]] {after d; by SAL-TK-1276; small} **A begun mend goes next.** `MergeGate` in `src/Salon.Core/MergeQueue.cs` gains whether the approved landing has a mend begun and not merged, left out of the file where false, and `PlanPlace.AtHeadAsLogged` fills it from the plan's log. `MergeQueueFile` orders such places directly behind the head, first come, first served among them, before the other approved work. The head is never displaced. A salon of an older build still reads the file. SAL-CN-20 says the order. Tests copy `tests/Salon.Engine.Tests/MergeQueueTests.cs` and `PlanSchedulerTests.cs`, and catch a mend stopped at its budget that rejoins behind other approved landings, a head displaced, a landing with no mend begun put first, a place that keeps its rank once the mend has merged or the approval is withdrawn, and a file without the new member refused.
  - Files: `src/Salon.Core/MergeQueue.cs`, `src/Salon.Engine/MergeQueue.cs`, `src/Salon.Engine/PlanScheduler.cs`, `tests/Salon.Engine.Tests/**`, `docs/salon/concepts/SAL-CN-20-merge-queue.md`
  - Same file: the open steps of other plans that list these files change other behaviour, none the order of places. Whichever lands second keeps the other's behaviour.
- [x] [[f]] {after e; gate} **Land the shorter holds on the queue.** Judge from the accounts whether a gate can be shown on a commit its checks did not pass on, whether a check can start under a fork's hold or a pause, whether a gate can wait for ever once its advisory check has begun, and whether any landing but one whose mend has begun can pass other approved work.
  - Read: account of SAL-PL-119d
  - Read: account of SAL-PL-119e
  - Read: `docs/salon/concepts/SAL-CN-20-merge-queue.md`, "Rules"
- [ ] [[g]] {after f; human} **See the next landings merge.** Install a build that holds the landing, start the server again, and look at the next five or so landings: each merges within about 30 seconds of having its approval, its passed checks and the head of the queue, and no plan is at the head while only `process` runs. `slow-work.jsonl` has a line for each landing that took longer, with the time before and after its tick.
