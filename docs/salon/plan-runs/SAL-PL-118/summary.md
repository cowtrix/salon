---
plan: SAL-PL-118
outcome: finished
approved: 2026-12-31T09:03:10Z
ended: 2027-01-01T01:17:21Z
branch: sal/pl-118
into: main
base: 575ba2f86fc604918ebe305094399a86e49c714c
tokens: 3035476
budget: 5282538
---

# Plan SAL-PL-118

Finished: its last gate, d, landed in main.

## Steps

- **a** **Head commands first in machine queue.** `ResourceRequest` gains a required member that answers whether the asker works for a head now, `QueueEntry` gains `head`, left out of the file where false, and `QueueOrder.Sort` puts heads first. `ResourceQueue` asks the member again at each look, never more than a second stale, and writes its own entry when the answer changes. `MergeQueueReading` in `src/Salon.Engine/MergeQueue.cs` gains the question whether a holder is at the head, false where the queues cannot be read. A pure member in `src/Salon.Core/TaskState.cs` says which holder a task works for, and the callers in `PlanBranches.cs`, `StepTools.cs` and `Driver.cs` name the holder as "The author's choices" says. SAL-CN-6 states the rule and what is still promised under a new heading "Heads go first", SAL-CN-20 says the rule in a sentence that cites SAL-CN-6, and `docs/salon/manual/architecture.md` changes where the queue's order is described. Tests copy `tests/Salon.Core.Tests/QueueOrderTests.cs` and `tests/Salon.Engine.Tests/ResourceQueueTests.cs`, and catch a head's command taken after a waiter that asked earlier, a holder that becomes the head while its command waits and stays behind, a former head that stays ahead, a running claim disturbed, another order where no head waits, a plan task that is no mend going first, a mend or a plan's branch check of the head not going first, a forecast or a told place in the old order, and an entry whose `head` an older rewrite dropped and that is not written back.
  Size: large. SAL-TK-1235 (617,472 weighted tokens): merged.
- **b** **Heads first in a check's turn line.** `CheckTurn.TakeAsync` takes the same question as `ResourceRequest` does after SAL-PL-118a. Among the runs waiting for a check's turn, a head's run is next, and the run holding the turn keeps the turn. A run that is no longer at the head waits behind the runs that asked before the run did. An older salon reading `check-turns.json` still takes the first entry as the holder. The callers in `Driver.cs`, `PlanBranches.cs` and `StepTools.cs` pass the question. SAL-CN-6 says the rule under "Heads go first", and `docs/salon/manual/architecture.md`, "Sharing the machine", changes where the order of check turns is described. Tests copy `tests/Salon.Engine.Tests/CheckTurnTests.cs` and catch a head served after an earlier waiter, a held turn taken from the holder, a former head served first, and two runs that both take the turn.
  Size: small. SAL-TK-1242 (369,993 weighted tokens): merged.
- **c** **A gate says why it asks again.** `PlanState.Apply` in `src/Salon.Core/PlanRun.cs` keeps, for an approval that is cleared as "The author's choices" says, the gate, the time of the `LandingApproved` and one plain sentence. `PlanView` gains the three as a member of its own, set whether or not the gate is shown, and `FolderTaskFeed.cs` compares the member. `LandingWithdrawn` gains the plain sentence, written by each writer in `PlanLandings.cs`, `PlanBranches.cs` and `PlanScheduler.cs`. A `LandingWithdrawn` without the sentence is given one in `PlanRun.cs` by the form of its `Reason`, as "The author's choices" says. `PlanCommands.razor` shows the note where the landing of the gate stands, in the column of the plan and of the gate, and `salon plan show` prints the same words. The step adds the place to `docs/salon/styles/layout.md`, "The right-hand column": never folded and never only in a hint. A new heading "Why a gate asks again" in SAL-CN-10 lists each cause with the sentence salon writes. The step updates `docs/salon/manual/page.md` and `commands.md`. A scene in `src/Salon.Mock/Scenes.cs` shows a gate that asks again and a plan on the way back to a gate, and the author looks at both at 390 and 1280 wide. Tests copy the folds in `tests/Salon.Core.Tests/PlanScheduleTests.cs` and catch a wrong or missing reason for each way of clearing an approval, no reason from a log of an older build with `BranchConflicted` without `approvalStands` or `LandingWithdrawn` without the new sentence, a commit's hash or a command in the note from any form of an older `Reason`, a note at a first showing, a note left after a new approval or a landing, a note missing while the gate is not shown, and `salon plan show` or the page leaving the note out.
  Size: large. SAL-TK-1236 (884,806 weighted tokens): merged.
- **e** **Check turns never give way for ever.** In `CheckTurn.TakeAsync` a waiting run whose entry is missing from `check-turns.json` joins again at the back under a new id, so that no other waiting run still counts it among the runs that asked before. Today it joins under its old id, and two runs that have both been heads can then each give the first place up to the other without end, which holds every run of that check. A test in `tests/Salon.Engine.Tests/CheckTurnTests.cs` lets two runs be heads and stop, takes the entry of the one that asked first out of the file, lets it join again, and catches that either run never has the turn once the holder leaves, that the run that joined again goes first, and that two runs hold the turn at once. `AsksForItsTurnAsAHead` in `tests/Salon.Engine.Tests/HeadCommandTests.cs` waits for a whole task to start as long as that file's `Hung` says, in place of 30 seconds.
  Size: small. SAL-TK-1249 (190,356 weighted tokens): merged.
- **d** **Land head priority and gate reasons.** Judge from the four accounts whether a head's command can still wait behind a command of no head, whether a command of no head can go first by mistake, whether runs that wait for a check's turn always get it, and whether every way of withdrawing an approval says why in a sentence the person can read.
  Landed 2027-01-01T01:17:21Z.

## Mends

- SAL-TK-1244: merged.

## Landings

- 2026-12-31T14:42:04Z gate d: checks at 671fbd2b4dc9. Carried, not run there: 'build' passed at 671fbd2b4dc9 (0 paths changed since); 'test' passed at 671fbd2b4dc9 (0 paths changed since).
- 2027-01-01T01:12:16Z gate d: approved by cowtrix.
- 2027-01-01T01:16:03Z gate d: checks at e727a9446c4a. No check was run there. Carried: 'build' passed at e727a9446c4a (0 paths changed since); 'test' passed at e727a9446c4a (0 paths changed since).
- 2027-01-01T01:17:21Z gate d: landed.

## Carried after a task's merge

- 2026-12-31T10:36:46Z checks of task 20261231-2050-reviewed's merge at 664a3e94bdf6. No check was run there. Carried: 'build' passed at ab1452bb226b in task 20261231-2050-reviewed's check step (2 paths changed since); 'test' passed at ab1452bb226b in task 20261231-2050-reviewed's check step (2 paths changed since).
- 2026-12-31T13:51:01Z checks of task 20270101-0035-reviewed's merge at 8842ed1e856d. No check was run there. Carried: 'build' passed at b0cc69ba2cbc in task 20270101-0035-reviewed's check step (2 paths changed since); 'test' passed at b0cc69ba2cbc in task 20270101-0035-reviewed's check step (2 paths changed since).

## Changes

- 2026-12-31T11:40:59Z change 1 proposed: Two waiting runs of one check can, rarely, give way to each other for ever and block that check; a small step mends it before the gate lands it.
  - Added: - [ ] [[e]] {after b, c; small} **Check turns never give way for ever.** In `CheckTurn.TakeAsync` a waiting run whose entry is missing from `check-turns.json` joins again at the back under a new id, so that no other waiting run still counts it among the runs that asked before. Today it joins under its old id, and two runs that have both been heads can then each give the first place up to the other without end, which holds every run of that check. A test in `tests/Salon.Engine.Tests/CheckTurnTests.cs` lets two runs be heads and stop, takes the entry of the one that asked first out of the file, lets it join again, and catches that either run never has the turn once the holder leaves, that the run that joined again goes first, and that two runs hold the turn at once. `AsksForItsTurnAsAHead` in `tests/Salon.Engine.Tests/HeadCommandTests.cs` waits for a whole task to start as long as that file's `Hung` says, in place of 30 seconds. - Files: `src/Salon.Engine/CheckTurn.cs`, `tests/Salon.Engine.Tests/CheckTurnTests.cs`, `tests/Salon.Engine.Tests/HeadCommandTests.cs` - Same file: the open steps of other plans that list these files change other behaviour, none the order of a check's turns. Whichever lands second keeps the other's behaviour.
  - Changed d, which was: - [ ] [[d]] {after b, c; gate} **Land head priority and gate reasons.** Judge from the three accounts whether a head's command can still wait behind a command of no head, whether a command of no head can go first by mistake, and whether every way of withdrawing an approval says why in a sentence the person can read. - Read: account of SAL-PL-118a - Read: account of SAL-PL-118b - Read: account of SAL-PL-118c - Read: `docs/salon/concepts/SAL-CN-6-claim.md`, "Heads go first" - Read: `docs/salon/concepts/SAL-CN-10-gate.md`, "Why a gate asks again"
  - and would be: - [ ] [[d]] {after b, c, e; gate} **Land head priority and gate reasons.** Judge from the four accounts whether a head's command can still wait behind a command of no head, whether a command of no head can go first by mistake, whether runs that wait for a check's turn always get it, and whether every way of withdrawing an approval says why in a sentence the person can read. - Read: account of SAL-PL-118a - Read: account of SAL-PL-118b - Read: account of SAL-PL-118c - Read: account of SAL-PL-118e - Read: `docs/salon/concepts/SAL-CN-6-claim.md`, "Heads go first" - Read: `docs/salon/concepts/SAL-CN-10-gate.md`, "Why a gate asks again"
- 2026-12-31T13:33:34Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

3,035,476 of 5,282,538 weighted tokens used: 2,193,640 by its tasks, 841,836 by its owner's turns.
- Approved with 5,282,538 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in docs/salon/manual/page.md.

By task, as each task's log shows it:

- SAL-TK-1235: waited 1, review finding 1.
- SAL-TK-1236: refused 1, waited 1, review finding 1.
- SAL-TK-1242: waited 1, review finding 1.
- SAL-TK-1244: review finding 1.
- SAL-TK-1249: review finding 1.
