# Machine queue takes merge-queue heads first, and a gate says why it asks again

A command that works for the head of a repository branch's merge queue gets machine time before
other waiters, and a gate whose approval was withdrawn says that it was approved, when, and why it
asks again. The person's words, 2026-12-31: "Work at the head of a repository branch's merge queue
gets machine time first, and a gate that asks for approval again says why."

Specialist: friction

Display title: Smoother landings

Icon: 🥇

Territory: src/**, tests/**, docs/salon/concepts/**, docs/salon/manual/**, docs/salon/styles/layout.md

## What is there already

- `ResourceQueue` (`src/Salon.Engine/ResourceQueue.cs`, SAL-CN-6) orders the machine's waiters by
  `QueueOrder` (`src/Salon.Core/QueueOrder.cs`) alone: the time asked plus four times the expected
  length, at most ten minutes. The first waiter in that order that does not fit holds the rest.
  `ResourceRequest` and `QueueEntry` hold nothing about merge queues. The place an agent is told,
  `QueueForecast` and the list of `MachineFeed` all take the order from `ResourceQueue`.
- A waiter asks again every 100 ms and writes `resource-queue.json` where something changed. The
  file is one for every repository and every salon on the machine. An entry member that a build does
  not know is ignored on reading and lost when that build rewrites the file.
- Commands ask for the machine from `CheckRuns` in `src/Salon.Engine/PlanBranches.cs` and from
  `src/Salon.Engine/StepTools.cs`. Checks of a plan's branch ask under the plan's address. A task's
  check steps and an agent's calls ask under the task's id.
- A check marked alone or for landings only first takes a turn from `CheckTurn`
  (`src/Salon.Engine/CheckTurn.cs`): one line for each repository and check, in the order asked.
- `MergeQueueFile` (`src/Salon.Engine/MergeQueue.cs`, SAL-CN-20) keeps a queue for each repository
  and branch. A holder is a task's id or a plan's address. `ReadWaited` leaves out places whose
  process has gone.
- `PlanState` (`src/Salon.Core/PlanRun.cs`) holds a standing approval as `Approving`, a gate and a
  commit with no time. These clear `Approving` besides a merged landing: `LandingWithdrawn`, a
  failed `LandingChecked`, `BranchChecked` or `BranchRechecked`, a `TaskMerged` that is not the
  mend's, a `StepWritten` on the plan's branch, a `ChangeProposed` that touches the gate, a
  `BranchConflicted` without `approvalStands`, `LandingRevised`, `LandingRejected` and
  `PlanDeclined`.
- The `Reason` of a `LandingWithdrawn` is written by `PlanLandings.cs`, `PlanBranches.cs` and
  `PlanScheduler.cs` in `src/Salon.Engine`. Some reasons hold a commit's hash, and the reason for an
  unanswered choice holds more than one sentence and a command.
- `LandingOf` (`src/Salon.Core/PlanView.cs`) gives no landing where the gate is neither shown at the
  tip of the plan's branch nor approved. An approved landing that is no longer shown still gives
  one, with `Waits` false and `Approved` true, and `salon plan show` (`src/Salon.Cli/PlanCheck.cs`)
  says that the landing is approved. Neither says anything of a withdrawn approval.

## Decided

The person, 2026-12-31:

- "A command that works for the head of a repository branch's merge queue is taken before the other
  waiters. That covers the checks of a plan at the head, the mend that head waits for (its agent's
  calls and its check steps), and a task of no plan at the head. Nothing running is stopped for it."
- "where a gate was approved since the plan's last landing and that approval was withdrawn, the
  page's view of the gate and `salon plan show` say that it was approved, when, and in one plain
  sentence why it asks again. The same is said while the plan is still on its way back to the gate.
  A log written by an older build, as SAL-PL-110's is [...] gives the reason too. A gate shown for
  the first time says nothing new."
- "Salons of an older build share `resource-queue.json`, and must still read it."
- "`docs/salon/styles/layout.md` rules where it stands on the page."
- "The order of places in the merge queue. Whether approved landings go before gates still being
  prepared is put to the person apart from this." That order is no part of this plan.

## The author's choices

Which commands go first:

- **A head is the first waited place of any queue the merge queues hold for the repository.** A
  command names the holder it works for: a task of no plan names its own id, the checks of a plan's
  branch name the plan, `salon plan recheck` included, and a plan's mend names the plan. Every other
  task of a plan names none.
- **The heads of queues for plans' own branches (SAL-PL-105f) do not count.** The request asks only
  for the repository's branch, and such a head holds up only its own plan. Their holders are tasks
  of a plan, which no command names.
- **Headship is asked while a command waits, not fixed when it asks.** A holder that becomes the
  head moves ahead at its next look, and one that stops being the head moves back. The waiter
  records the answer in its own entry, so every process sees one order.
- **A merge queue that cannot be read makes nobody the head,** as SAL-CN-20 rules for merging.
- **Heads of different repositories rank alike.** Among heads, `QueueOrder` decides.

What is still promised:

- Among heads, and among the other waiters, `QueueOrder`'s promise holds: no waiter is passed for
  ever by another of its own kind.
- A waiter that is not a head is passed by head commands for as long as head commands keep being
  asked. No age bound is added, because the request says head commands are taken before the other
  waiters.
- With no head waiting, the order is exactly the order of today.
- A head whose claim does not fit holds every waiter behind it, as the first in line does today.

Older builds:

- **An older salon reads the file, orders by its own rule and may pass a head.** An older salon
  that rewrites the file drops the new member, and the head's waiter writes the member back at its
  next look. No new file is added.

Check turns:

- **A head's run goes before the other runs that wait for a check's turn.** A turn line is a wait
  for the machine too. The run that holds the turn keeps it, and is not moved up in the machine's
  queue for the head behind it.

Why a gate asks again:

- **The reason is worked out from the log's events,** so an older log gives it too. The first event
  that cleared the approval gives the sentence. `LandingWithdrawn` gains a plain sentence that new
  builds write.
- **An older `LandingWithdrawn` is given a plain sentence by the form of its `Reason`,** and the
  `Reason` itself is not shown, save the one form about a mend, which is already a plain sentence.
  Each form and its sentence:
  - "A choice has no answer" or "Choices have no answer": "A choice at the gate had no answer."
  - "... is at ..., and what was approved is ...": "The plan's branch was changed by hand after the
    approval."
  - "Gate ... is ticked on ...": "The gate was ticked on the plan's branch, and not by its
    landing."
  - "The mend of the conflict with ...": the `Reason` as written.
  - Any other reason with `Shown` set, as a Specialist's narrowed grant leaves: "The plan holds work
    that its Specialist may no longer land."
  - Any other reason: "Salon withdrew the approval."
- **The person's own send back, revert and decline show no note.** The person knows why. A new
  approval or a merged landing ends a note too.
- **The note is plain text, not a warning,** where the gate's landing stands, in the plan's column
  and the gate's. A withdrawn approval is no failure in itself.
- **One gate lands both parts,** so the person is asked once.
- **No step waits on SAL-PL-105 or SAL-PL-104.** Neither part needs their work. Both change some of
  the same files (`Driver.cs`, `PlanBranches.cs`, `PlanRun.cs`, `PlanView.cs`, `PlanCheck.cs`,
  `PlanCommands.razor`, SAL-CN-10), so whichever lands second keeps the other's behaviour.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-1235; large} **Head commands first in machine queue.** `ResourceRequest` gains a required member that answers whether the asker works for a head now, `QueueEntry` gains `head`, left out of the file where false, and `QueueOrder.Sort` puts heads first. `ResourceQueue` asks the member again at each look, never more than a second stale, and writes its own entry when the answer changes. `MergeQueueReading` in `src/Salon.Engine/MergeQueue.cs` gains the question whether a holder is at the head, false where the queues cannot be read. A pure member in `src/Salon.Core/TaskState.cs` says which holder a task works for, and the callers in `PlanBranches.cs`, `StepTools.cs` and `Driver.cs` name the holder as "The author's choices" says. SAL-CN-6 states the rule and what is still promised under a new heading "Heads go first", SAL-CN-20 says the rule in a sentence that cites SAL-CN-6, and `docs/salon/manual/architecture.md` changes where the queue's order is described. Tests copy `tests/Salon.Core.Tests/QueueOrderTests.cs` and `tests/Salon.Engine.Tests/ResourceQueueTests.cs`, and catch a head's command taken after a waiter that asked earlier, a holder that becomes the head while its command waits and stays behind, a former head that stays ahead, a running claim disturbed, another order where no head waits, a plan task that is no mend going first, a mend or a plan's branch check of the head not going first, a forecast or a told place in the old order, and an entry whose `head` an older rewrite dropped and that is not written back.
  - Files: `src/Salon.Core/QueueOrder.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Engine/**`, `src/Salon.Cli/**`, `src/Salon.Host/**`, `tests/**`, `docs/salon/concepts/SAL-CN-6-claim.md`, `docs/salon/concepts/SAL-CN-20-merge-queue.md`, `docs/salon/manual/architecture.md`
  - Same file: the open steps of other plans that list these files change other behaviour, among them the queues for plans' branches (SAL-PL-105f) and which checks of a plan's branch run (SAL-PL-104). Whichever lands second keeps the other's behaviour.
- [x] [[b]] {after a; by SAL-TK-1242; small} **Heads first in a check's turn line.** `CheckTurn.TakeAsync` takes the same question as `ResourceRequest` does after SAL-PL-118a. Among the runs waiting for a check's turn, a head's run is next, and the run holding the turn keeps the turn. A run that is no longer at the head waits behind the runs that asked before the run did. An older salon reading `check-turns.json` still takes the first entry as the holder. The callers in `Driver.cs`, `PlanBranches.cs` and `StepTools.cs` pass the question. SAL-CN-6 says the rule under "Heads go first", and `docs/salon/manual/architecture.md`, "Sharing the machine", changes where the order of check turns is described. Tests copy `tests/Salon.Engine.Tests/CheckTurnTests.cs` and catch a head served after an earlier waiter, a held turn taken from the holder, a former head served first, and two runs that both take the turn.
  - Files: `src/Salon.Engine/CheckTurn.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Engine/StepTools.cs`, `tests/Salon.Engine.Tests/**`, `docs/salon/concepts/SAL-CN-6-claim.md`, `docs/salon/manual/architecture.md`
  - Same file: the open steps of other plans that list these files change other behaviour, none the order of a check's turns. Whichever lands second keeps the other's behaviour.
- [x] [[c]] {by SAL-TK-1236; large} **A gate says why it asks again.** `PlanState.Apply` in `src/Salon.Core/PlanRun.cs` keeps, for an approval that is cleared as "The author's choices" says, the gate, the time of the `LandingApproved` and one plain sentence. `PlanView` gains the three as a member of its own, set whether or not the gate is shown, and `FolderTaskFeed.cs` compares the member. `LandingWithdrawn` gains the plain sentence, written by each writer in `PlanLandings.cs`, `PlanBranches.cs` and `PlanScheduler.cs`. A `LandingWithdrawn` without the sentence is given one in `PlanRun.cs` by the form of its `Reason`, as "The author's choices" says. `PlanCommands.razor` shows the note where the landing of the gate stands, in the column of the plan and of the gate, and `salon plan show` prints the same words. The step adds the place to `docs/salon/styles/layout.md`, "The right-hand column": never folded and never only in a hint. A new heading "Why a gate asks again" in SAL-CN-10 lists each cause with the sentence salon writes. The step updates `docs/salon/manual/page.md` and `commands.md`. A scene in `src/Salon.Mock/Scenes.cs` shows a gate that asks again and a plan on the way back to a gate, and the author looks at both at 390 and 1280 wide. Tests copy the folds in `tests/Salon.Core.Tests/PlanScheduleTests.cs` and catch a wrong or missing reason for each way of clearing an approval, no reason from a log of an older build with `BranchConflicted` without `approvalStands` or `LandingWithdrawn` without the new sentence, a commit's hash or a command in the note from any form of an older `Reason`, a note at a first showing, a note left after a new approval or a landing, a note missing while the gate is not shown, and `salon plan show` or the page leaving the note out.
  - Files: `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Engine/PlanScheduler.cs`, `tests/**`, `docs/salon/concepts/SAL-CN-10-gate.md`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`, `docs/salon/manual/commands.md`
  - Same file: `SAL-PL-118a` and `SAL-PL-118b` change which command asks as a head, in `PlanBranches.cs` and the folders listed, and `SAL-PL-118c` changes the words and the showing of a withdrawal. A merge settles the two. The open steps of other plans that list these files add other things to a landing and a plan's column, among them skipped checks (SAL-PL-104d) and pictures (SAL-PL-102j). Whichever lands second keeps both.
- [x] [[e]] {after b, c; by SAL-TK-1249; small} **Check turns never give way for ever.** In `CheckTurn.TakeAsync` a waiting run whose entry is missing from `check-turns.json` joins again at the back under a new id, so that no other waiting run still counts it among the runs that asked before. Today it joins under its old id, and two runs that have both been heads can then each give the first place up to the other without end, which holds every run of that check. A test in `tests/Salon.Engine.Tests/CheckTurnTests.cs` lets two runs be heads and stop, takes the entry of the one that asked first out of the file, lets it join again, and catches that either run never has the turn once the holder leaves, that the run that joined again goes first, and that two runs hold the turn at once. `AsksForItsTurnAsAHead` in `tests/Salon.Engine.Tests/HeadCommandTests.cs` waits for a whole task to start as long as that file's `Hung` says, in place of 30 seconds.
  - Files: `src/Salon.Engine/CheckTurn.cs`, `tests/Salon.Engine.Tests/CheckTurnTests.cs`, `tests/Salon.Engine.Tests/HeadCommandTests.cs`
  - Same file: the open steps of other plans that list these files change other behaviour, none the order of a check's turns. Whichever lands second keeps the other's behaviour.
- [x] [[d]] {after b, c, e; gate} **Land head priority and gate reasons.** Judge from the four accounts whether a head's command can still wait behind a command of no head, whether a command of no head can go first by mistake, whether runs that wait for a check's turn always get it, and whether every way of withdrawing an approval says why in a sentence the person can read.
  - Read: account of SAL-PL-118a
  - Read: account of SAL-PL-118b
  - Read: account of SAL-PL-118c
  - Read: account of SAL-PL-118e
  - Read: `docs/salon/concepts/SAL-CN-6-claim.md`, "Heads go first"
  - Read: `docs/salon/concepts/SAL-CN-10-gate.md`, "Why a gate asks again"
