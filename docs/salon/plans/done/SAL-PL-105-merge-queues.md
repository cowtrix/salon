# Merge queues for landings and task merges

Work that is to merge into a branch takes a place in that branch's queue before it mends any
conflict with the branch. While the head of the queue holds the place, salon merges nothing else
into the branch. "What is guaranteed" says how many mends a merge can still need.

The request takes up feedback 13 (a design idea of 2026-12-28): "Merge queues: currently different
branches can have contention over merging into a target branch. In a merge queue, workflows announce
intention to merge into main before mending any mergebacks, and proceed in a FIFO queue,
guaranteeing that a mergeback mend will only occur once."

Specialist: friction

Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/concepts/**, docs/salon/styles/layout.md, docs/salon/README.md

Icon: 🚦

## What is there already

Read on 2026-12-28 at `27e14a2fe3af`. Nothing was run. Nothing records that a branch is about to
merge.

- `PlanScheduler.Read` (`src/Salon.Engine/PlanScheduler.cs`) looks at each plan by itself. At a
  reached gate, with every task merged, a branch that is behind takes the repository's branch in
  (`TakeIn`, then `Mend`) before the landing's checks run. A gate shown stands while the repository's
  branch moves, and the move is taken in once the landing is approved.
- `PlanScheduler.Mend` starts one mend for each commit of the repository's branch that conflicts,
  where `Mendable`: every file in conflict is in the plan's territory, none is the plan's document and
  none is a submodule's pointer.
- `PlanBranches.TakeIn` (`src/Salon.Engine/PlanBranches.cs`) merges with nothing checked out and
  records `BranchTookIn` or `BranchConflicted`. `HoldsAllOf` (`PlanHolds.cs`) counts a branch behind
  by salon's catalogue alone as holding the other. `WaitsOnLanding` only puts off a taking in while
  the same plan's landing checks run.
- `PlanLandings.Approve` records `LandingApproved` and calls `Land`. `Land` returns with nothing
  merged where the plan's branch does not hold the repository's. A conflict withdraws the gate and
  the approval (SAL-CN-10). `Land` squashes or merges as `landAs` says, and records `landingRefused`
  where uncommitted files in the checkout stop it.
- In `src/Salon.Engine/Driver.cs`, a task about to finish approved runs `TakeInConflict`: the target
  is merged into the task's branch with the marks left, and the author and the steps after it run
  again. An `approve` gate already approved is not asked again (`src/Salon.Core/Planner.cs`), and an
  escalation withdraws that approval (`src/Salon.Core/TaskState.cs`). So today a conflict withdraws a
  landing's approval, and not a task's. `ConflictsResolved` is 2, over the task's whole life.
  `MergeBack` merges only after the task has finished. A target that moved in between holds the
  merge, and `ReopenForConflict` opens the task again.
- `RunningTasks` (`src/Salon.Engine/RunningTasks.cs`, SAL-CN-5) counts every driven task whose
  outcome is running, as running or as waiting to start. A driving process asks for that room once
  (`_admitted` in `Driver.cs`).
- A plan's task merges into its plan's branch by `MergeIntoPlan`, under the append to the plan's log.
- A pause (SAL-CN-15) holds no approved merge that needs neither an agent step nor checks.
  `PlanScheduler.Read` takes in and lands an approved landing without asking `Paused`,
  `PlanScheduler.CheckAsync` runs no checks under a pause, and `Driver` asks `PausedBy` only before a
  step runs. SAL-CN-7, SAL-CN-3, `server.md` and `commands.md` say that an approval still merges, and
  `PauseHoldTests` in `tests/Salon.Host.Tests/` holds that for a landing of a paused plan and of a
  paused repository.
- `ResourceQueue` (`src/Salon.Engine/ResourceQueue.cs`, SAL-CN-6) lends the machine's memory and
  processors, takes short commands first, and drops a claim whose process has gone.
- `salon status` (`src/Salon.Cli/StatusCommand.cs`) reads through the page's reader.

SAL-PL-90's two mends of 2026-12-26, at 14:47 and 15:18 UTC, came after the last task before gate d
had merged (14:45) and before the gate was shown: the checks for the landing at gate d ran at 16:10.

## Decided

- 2026-12-28, the request: "One queue for each target branch, first come, first served. A place is
  taken before a conflict is mended."
- 2026-12-28, the request: "While the head takes the target in, mends, runs its checks and merges,
  salon merges nothing else into that target. So one merge needs at most one mend, as far as salon's
  own merges go."
- 2026-12-28, the request: "Those behind do not mend or run landing checks against a tip that is
  about to move. They do so at the head."
- 2026-12-28, the request: "The person sees the queue: what is at the head, what it is doing, and the
  place of each one waiting, on the page and in `salon status`. A wait in the queue reads as a wait,
  not as a fault."
- **Choice 76 of SAL-TK-1111: When a place is held.** cowtrix, 2026-12-28, took option a, "Only while
  salon is working on it": "A plan holds a place from reaching a gate until the gate is shown, and
  again from your approval to the merge. A task holds one from being about to finish approved to the
  merge. Whenever it needs you it lets go, and later joins at the back. SAL-PL-90's case needs one
  mend. Others wait while a mend before a gate runs, about 30 minutes there."
- **Choice 77 of SAL-TK-1111: Approval after a mend at the head.** cowtrix, 2026-12-28, took option a,
  "Approval stands": "Where the mend passes its review and checks, salon merges without asking again:
  one approval and at most one mend, as far as salon's own merges go. You merge conflict resolutions
  you have not seen. A mend that fails or escalates withdraws the approval and lets the place go.
  Today a conflict withdraws the approval."

## What is guaranteed

- A merge needs at most one mend each time it holds a place, as far as salon's queued merges go. A
  task of no plan and a plan's task hold a place once, so they need at most one.
- A landing holds a place twice, so it can need two mends: one before its gate is shown, and one
  after its approval where other work merged while the gate waited on the person. Choice 76 lets
  the place go at the gate.
- An approval is asked once. A mend after the approval merges with no second look by the person.
- A commit made by hand, and salon's own commits that pass the queue, can still move the branch
  under the head, and a further mend can follow.
- Work that leaves the queue and joins again starts over.

## The queue's rules

**Who holds a place, and when.**

- A plan holds a place for the repository's branch from reaching a gate until the gate is shown. The
  gate is reached when every task before it has merged, and the place stays through a mend of the
  plan's branch and its task. The plan joins again, at the back, when the landing is approved.
- A task holds a place from being about to finish approved until it has merged.
- A holder behind the head takes nothing in, mends nothing and runs no landing checks. A holder
  does these at the head. A holder alone in its queue goes straight on, and nothing shows a queue.

**Leaving.** A holder lets its place go, and joins at the back when salon can go on:

- it needs the person: a shown gate, an escalation of the holder or of its mend, an open question, a
  spent budget, or a fork that holds it (SAL-PL-98);
- a pause stops it at the head, as "Under a pause" below says;
- it waits on the provider's usage limit;
- its landing checks fail;
- its merge is refused or held, such as for uncommitted files in the checkout. A landing joins again
  once those files are gone, and a task when `salon merge` is run;
- its conflict is one salon cannot mend (`Mendable`). The plan joins again once the merge made by
  hand is in its branch;
- it is declined or rejected, or it has merged.

A wait for the machine's resources is salon at work, and keeps the place.

**Under a pause.** A landing or a task that the person approved still merges under a pause, as today.

- A paused holder behind the head keeps its place and waits, as such a holder runs nothing there.
- At the head, a paused holder that needs neither an agent step nor checks merges.
- At the head, a paused holder that needs a mend or checks lets the place go, keeps its approval and
  joins at the back after Resume.
- An abort ends the process that drives a task, and with the process the task's place.
- A fork's hold (SAL-PL-98) is not treated as a pause: the hold ends the place wherever the holder
  stands, as the fork holds the merge of the work.

**What passes the queue.** Every landing and every task's merge is queued. Salon's small commits are
not: an address in `docs/salon/catalogue.json`, a mark done or dropped, an approved plan change and a
plan summary written outside a landing. Each touches only the catalogue or `docs/salon/plans/**`,
and each is made as the person acts or at once. Where the branch moves under the head, by such a
commit or by hand, the head keeps its place, takes the branch in again and, where that conflicts,
mends again.

## The author's choices

- **A plan's branch gets the same queue for its tasks.** The request's evidence shows tasks into a
  plan's branch resolving a conflict twice. The two queues cannot wait on each other: a plan's branch
  is queued for by its tasks alone, and a plan takes a place for the repository's branch only once its
  tasks have merged, so the only task it then waits on is its own mend.
- **Taking in for the start of a step takes no place.** Such a taking in merges nothing into the target.
- **The machine's resource queue is kept apart.** The resource queue lends memory and processors and takes
  short commands first, so it is no first-come queue of a branch. A waiting merge holds no claim and no
  check's turn.
- **The queue is one file in salon's data folder,** `merge-queues.json`, taken under a lock as
  `pauses.json` is, keyed by the repository's main folder and the branch. So the server and
  `salon merge` on the command line see one queue, and nothing is committed. Where the file is lost,
  only the order is lost.
- **Nothing that has ended holds a queue.** A place names the process that works on it, told apart as
  `ProcessIdentity` does, and is checked against the holder's log. A place whose holder has ended is
  dropped. A place whose process has gone is removed when another asks for the branch, so a restart
  that nobody came between keeps the order.
- **A task waits for its place in the process that drives it,** as its checks wait for the machine.
  So `salon merge` and `salon decide` wait too, and say so. A landing's approval does not wait: it is
  recorded, and the server merges it at the head, as it does an approval today that cannot merge at
  once.
- **A pause keeps what it does today.** An approved merge goes on under a pause (SAL-CN-7, SAL-CN-3),
  now after its wait in the queue. A pause ends a place only where the holder would hold the queue with
  no work that may run. A wait in a merge queue therefore goes on under a pause, unlike a wait for the
  machine's resources (SAL-CN-15).
- **A mend at the head does not wait for the running limit** (SAL-CN-5). A head that waited would keep
  the queue held while other work runs, so a queue's head can take the number of running tasks over
  the limit. Work that waits for its place counts neither as running nor as waiting to start.
- **The limit of two conflicts for a task stays** (`ConflictsResolved`). With the queue a task meets it
  only where the branch moved by hand, or where the task left the queue and came back.
- **An approval that stands is still withdrawn** where the mended plan has a choice newly open at the
  gate, or work its Specialist may no longer land. Both need the person.
- **Squashed and merged landings queue alike.** `landAs` changes what `Land` writes, not when.
- **No setting and no command is added.** Where nothing contends, a merge behaves as it does now.
- **The queue gets a concept of its own,** which SAL-CN-8, SAL-CN-9 and SAL-CN-10 cite.
- **The first gate covers every merge into the repository's branch,** tasks of no plan among them.
  Landings alone would leave a task free to merge during a landing's mend. The plan's branches come
  after, at `SAL-PL-105g`.
- **A taking in into a plan's branch waits while a task holds the head of that branch's queue.** A
  taking in moves the branch. A taking in takes no place itself. A ready step that needs the taking in
  waits with the taking in.

## Open

Nothing.

## Steps

Merges into the repository's branch.

- [x] [[a]] {by SAL-TK-1113} **A queue for each target branch.** A new `src/Salon.Engine/MergeQueue.cs` keeps the queues in `merge-queues.json` in the data folder, under a lock, with its model in `src/Salon.Core/MergeQueue.cs`. A queue is of one repository and one branch. A holder joins once, at the back, is told its place and whether it is the head, and leaves. A place names its holder (a task's id, or a plan's address with the gate and whether it is approved) and the process that works on it. A place whose process has gone (`ProcessIdentity`) is removed when another asks for the branch, and not before. A caller drops a place whose holder has ended. The class is required where it is used, and null only for a caller that wants no queue. Nothing asks for a place until `SAL-PL-105b`. Tests on a temporary data folder catch two askers both told they are the head, a later joiner served first, a dead holder that still blocks, a place lost over a restart that nobody came between, and a damaged file that blocks for good.
  - Files: `src/Salon.Core/MergeQueue.cs`, `src/Salon.Engine/MergeQueue.cs`, `src/Salon.Engine/Factories.cs`, `src/Salon.Cli/Composition.cs`, `tests/Salon.Engine.Tests/MergeQueueTests.cs`
  - Same file: `src/Salon.Core/MergeQueue.cs`, `src/Salon.Engine/MergeQueue.cs` and `tests/Salon.Engine.Tests/MergeQueueTests.cs` are new files for the queue, which the steps of `SAL-PL-101` and `SAL-PL-102` cover only by folder patterns and do not write. In `Factories.cs` and `Composition.cs`, this step adds only what makes and registers the queue, while `SAL-PL-101e` registers a source control wrapper in `Composition.cs`. A merge settles neighbouring lines.
- [x] [[b]] {after a, SAL-PL-98h; by SAL-TK-1129; large} **Tasks of no plan queue to merge.** In `src/Salon.Engine/Driver.cs`, a task of no plan about to finish approved takes a place for the checked-out branch before `TakeInConflict`, and keeps the place until `MergeBack` has merged. `salon merge` takes a place too. Behind the head, the driving process waits, holding no resource claim, and the task's log says that the task waits to merge and for which branch. `RunningTasks.Others` reads the wait from the log, and counts a task that waits for its place neither as running nor as waiting to start. At the head, a conflict is mended as now, and the mend runs without waiting for the limit of `SAL-CN-5`, in a new driving process too. A task's approval already stands through a mend, which is what the person chose ("Approval stands", under "Decided"), and an escalation already withdraws the approval; the step keeps both. The task leaves the queue as "The queue's rules" says, the wait ending on an abort or a fork's hold. A pause does not end the wait: an approved task that needs no mend still merges under a pause, and a paused task that conflicts at the head takes the target in, records the pause before the next agent step and lets the place go, as "Under a pause" under "The queue's rules" says. Where `SAL-PL-101m` has landed, a library's merge is made within the task's place. The step writes the concept of the merge queue under `docs/salon/concepts/`, at an address the step asks salon for, and gives the concept a row in `docs/salon/README.md`. The step updates `SAL-CN-9`, "A task's own conflict", for the queue; `SAL-CN-2`, for the merge waiting for its place, under a pause or not; `SAL-CN-5`, for what counts as running and for a head's mend that does not wait; `SAL-CN-15`, which says that a pause ends a wait for a turn or a place, to say that a pause does not end a wait in a merge queue; `SAL-CN-3`, `SAL-CN-7`, `server.md` and `commands.md`, where they say that an approval still merges under a pause, to add the wait in the queue; and `workflows.md`. Tests copy the fixture of the tests that reach `TakeInConflict`, and catch two approved tasks that conflict with one branch where the second mends before the first has merged or mends twice, a merge made into the branch during the head's mend, a person asked to approve again after a mend, a place still held after each way of leaving, an approved task that needs no mend and that a pause keeps from merging, a paused task that keeps the head while no mend may run, a restart while waiting, mending or merging that loses the merge or blocks the branch, a commit by hand under the head that stops the head, a waiting task that counts against the running limit, and a queue record written where nothing contends. One test merges with `landAs` `merge` and one squashes.
  - Files: `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/MergeQueue.cs`, `src/Salon.Engine/RunningTasks.cs`, `src/Salon.Core/Events.cs`, `src/Salon.Core/TaskState.cs`, `src/Salon.Cli/Program.cs`, `tests/Salon.Engine.Tests/TaskMergeQueueTests.cs`, `docs/salon/concepts/**`, `docs/salon/README.md`, `docs/salon/manual/workflows.md`, `docs/salon/manual/server.md`, `docs/salon/manual/commands.md`
  - Same file: the open steps `SAL-PL-85j`, `SAL-PL-85k`, `SAL-PL-85m` and `SAL-PL-86w` change which provider session an attempt takes up in `Driver.cs`, not the merge. `SAL-PL-86w` changes what SAL-CN-15 says of abort and a step that was cut off, not which waits a pause ends. `SAL-PL-101m` changes `MergeBack` and `Squash` for library changes, and waits behind a `human` step, so this step does not wait for it. Whichever lands second keeps the other's behaviour. `SAL-PL-102` and `SAL-PL-79` change other parts of these files.
- [x] [[c]] {after b; by SAL-TK-1135; large} **Landings queue to merge.** A plan takes a place for the repository's branch when it reaches a gate, and again when the landing is approved, as "The queue's rules" says. `PlanScheduler.Read` takes nothing in, starts no mend and runs no landing checks for a plan behind the head, and `PlanLandings.Land` merges only at the head. A conflict at the head after the approval no longer withdraws the approval ("Approval stands", under "Decided"): once the mend has merged into the plan's branch and the landing's checks pass on the commit that leaves, the landing is merged with no second gate. A mend that escalates, or checks that fail, withdraw the approval. Which checks a landing at the head runs is decided only by the rule in `src/Salon.Engine/PlanCarry.cs`: `PlanBranches.Carried` and, where `SAL-PL-104b` has landed, the skip beside it. The queue adds no rule of its own and runs no check that the rule leaves out. An approved landing under a pause still merges where the landing needs neither a mend nor checks, and otherwise lets the place go at the head with the approval kept, as "Under a pause" under "The queue's rules" says; `PauseHoldTests` stays true. A landing with every check carried, skipped or left out as advisory needs no checks. `PlanScheduler.CheckAsync` stops at a pause before it asks the rule, so the step has the rule asked first for an approved landing at the head, both for the checks owed after a taking in and for the landing's, and records the result where nothing is left to run. A head held up by a run of checks under way on its plan's branch, or by a lock on such a run, is salon at work and keeps its place, whether the server or the mend's driving process is held up. A landing approved from a command that then ends keeps its place for a running server, and holds nobody up where no server runs. A server's first round claims the places of its repository's work before anything else asks for the branch. The mend at the head starts even where the limit of `SAL-CN-5` is reached: neither the server's room nor the mend's own driving process holds the mend back. The step updates the merge queue's concept, "Taking in" and "Conflicts and mends" of `SAL-CN-9`, `SAL-CN-8` under "How the server starts steps", `SAL-CN-5` for a plan's mend that starts at the head, `SAL-CN-7` under "Pause", `SAL-CN-10`, `workflows.md`, `server.md`, with its sentence that an approved landing still merges under a pause, and `architecture.md`. Tests catch two approved landings that both conflict, where the second mends before the first has merged or mends twice; a landing and a task of no plan in the same race; the SAL-PL-90 sequence (a second merge arrives while a reached gate's mend runs) needing two mends; a merge refused for uncommitted files that blocks the queue; an approved landing that needs neither a mend nor checks and that a pause keeps from merging; a check command run for a landing at the head whose taking in brought only paths that its checks ignore, and the same landing kept from merging by a pause; a paused plan that keeps the head while no mend or checks may run; a head that lets its place go while another run of checks on its plan's branch is under way; a restart in the middle of a mend or a merge that needs a second mend or merges twice; a dead holder; a commit by hand under the head; and a shown gate that still holds a place.
  - Files: `src/Salon.Engine/PlanScheduler.cs`, `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Engine/PlanHolds.cs`, `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/MergeQueue.cs`, `src/Salon.Core/PlanRun.cs`, `src/Salon.Host/PlanRunner.cs`, `src/Salon.Cli/PlanCheck.cs`, `tests/Salon.Engine.Tests/LandingQueueTests.cs`, `docs/salon/concepts/**`, `docs/salon/manual/workflows.md`, `docs/salon/manual/server.md`, `docs/salon/manual/architecture.md`
  - Same file: `SAL-PL-101` and `SAL-PL-102` change other parts of `PlanRun.cs`, `PlanRunner.cs` and the landing, not when a landing merges. `SAL-PL-104` changes which checks of a plan's branch run and has runs at one commit share their passes, while this step changes when a landing merges. Whichever lands second keeps the other's behaviour. The open steps of other plans that list `Driver.cs` change sessions, libraries and those checks, not when a driving process waits to start. `SAL-PL-86w` changes SAL-CN-15, not these concepts.
- [x] [[d]] {after c; by SAL-TK-1150; large} **Queues on the page and in status.** `salon status` and the page show each queue of a repository by branch: the head, what the head is doing (taking the branch in, mending, checking or merging), and the place of each one waiting. The state of a waiting plan or task reads "Waiting to merge". For a plan, the branch and the place are in a hint on the state, as `layout.md`, "The right-hand column", asks of a routine cause. For a task, the branch and the place are among the facts in the line below the toolbar, so nothing new stands above the tabs ("A task's body"), and the step changes the facts line of "The right-hand column" from "workflow, branch and start time" to hold the place of a waiting task too. The Status tab of the Desk's column lists the queues. `docs/salon/styles/layout.md` keeps the waiting sign and counts for what waits on the person, under "The page", so a wait in a queue has no sign, no count and no warning colour. `layout.md`, "The right-hand column", lists what the Status tab holds, and the step adds the queues to that list. A queue of one, which is not waiting, is not drawn. A mock scene `merge-queue` in `src/Salon.Mock/Scenes.cs` has a head that mends and two waiting, and is looked at 390 and 1280 wide. The step shows every queue the file holds, whatever the branch. The step updates `page.md`, `layout.md` and `commands.md`. Tests of the feed and of `salon status`, copied from the pause tests of each, catch a waiting plan or task shown as needing the person or as a fault, a wrong place, and a queue shown where nothing waits.
  - Files: `src/Salon.Core/WorldView.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Core/TaskView.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `src/Salon.Cli/StatusCommand.cs`, `tests/Salon.Host.Tests/MergeQueueFeedTests.cs`, `tests/Salon.Engine.Tests/MergeQueueStatusTests.cs`, `docs/salon/manual/page.md`, `docs/salon/manual/commands.md`, `docs/salon/styles/layout.md`
  - Same file: the open steps of `SAL-PL-79`, `SAL-PL-86`, `SAL-PL-101` and `SAL-PL-102` that list these files draw other things, none of them a queue.
- [x] [[e]] {after d, h; gate} **Merges into main queue.** Judge from the four accounts whether nothing merges into the repository's branch while the head mends, whether anything can leave the queue blocked, and whether a wait reads as a wait.
  - Read: account of SAL-PL-105b
  - Read: account of SAL-PL-105c
  - Read: account of SAL-PL-105d
  - Read: account of SAL-PL-105h

Merges into a plan's branch.

- [x] [[f]] {after e; by SAL-TK-1187; large} **Plan tasks queue for their branch.** A task of a plan, a mend among them, takes a place for the plan's branch as a task of no plan does for the repository's (`SAL-PL-105b`), and keeps the place until `MergeIntoPlan` has merged. While a task holds the head, a taking in into the plan's branch is put off, and takes no place. A ready step that would start only after the taking in waits, and a step that may start on the branch as the branch is still starts. A holder of a plan's branch never asks for the repository's branch, so a landing that waits at its head for its mend cannot block the mend. "Under a pause" under "The queue's rules" holds for a plan's task as for a task of no plan. The step updates the merge queue's concept, `SAL-CN-9`, `SAL-CN-8` under "How the server starts steps" and `workflows.md`. Tests catch two tasks of one plan that conflict, where the second mends before the first has merged or mends twice; a taking in that moves the branch under a mending task; a plan at the head for the repository's branch whose mend never merges; an escalated task that blocks the rest; and a waiting task of a plan that the page does not show as waiting.
  - Files: `src/Salon.Engine/Driver.cs`, `src/Salon.Engine/PlanScheduler.cs`, `src/Salon.Engine/PlanBranches.cs`, `src/Salon.Engine/MergeQueue.cs`, `tests/Salon.Engine.Tests/PlanBranchQueueTests.cs`, `docs/salon/concepts/**`, `docs/salon/manual/workflows.md`
  - Same file: `SAL-PL-104` changes which checks of a plan's branch run after a merge and has runs at one commit share their passes, while this step changes when a task merges. Whichever lands second keeps the other's behaviour. The open steps of other plans that list these files change sessions, libraries and kept pictures, not the merge into a plan's branch.
- [x] [[h]] {after c; by SAL-TK-1154} **Checks that cannot start free the queue.** Where the checks of a plan's branch or of its landing could not be run, `PlanScheduler` leaves them for `Patience`, five minutes, and tries again, but `Wanted` in `src/Salon.Engine/PlanScheduler.cs` keeps the plan's place meanwhile. A plan at the head whose checks can never start so holds up every merge into the repository's branch. The plan gives its place up while those checks are left, unless a mend of its branch is at work, and takes a place again, at the back, when they are to be tried again. An approval stands meanwhile. The step updates `SAL-CN-20`. Tests catch a head whose checks cannot be started and that keeps a second landing from merging, an approval lost by it, and a plan that does not come back once its checks can be run.
  - Files: `src/Salon.Engine/PlanScheduler.cs`, `tests/Salon.Engine.Tests/LandingQueueTests.cs`, `docs/salon/concepts/SAL-CN-20-merge-queue.md`
  - Same file: `SAL-PL-105d` writes none of these files, and `SAL-PL-105f` comes after the gate that waits for this step.
- [x] [[g]] {after f; gate} **Plan branches queue their tasks.** Judge from the account whether a plan's tasks mend once each, and whether the two queues can wait on each other.
  - Read: account of SAL-PL-105f
- [x] [[j]] {after g; by SAL-TK-1225} **Approved work goes ahead of gates.** The queue of the repository's branch puts approved work first, as the person decided on 2026-12-31 (fork SAL-PR-190, option a, "Approved work goes first"): "Landings you approved, and tasks ready to merge, go ahead of plans that wait to prepare a gate. Within each group it stays first come, first served. A plan already at the head finishes its turn. Gates can take longer to reach you on a busy day." For that queue this replaces "first come, first served" over all places, and the approved plan that joins "at the back", in "Decided" and "The queue's rules"; when a place is held stays as choice 76 has it. The first place in the queue is the head and is never displaced, whatever its group. Behind it stand the approved landings and the tasks, in the order they came, and then the plans whose gate is not approved, in the order they came. `MergeQueueFile.Join` in `src/Salon.Engine/MergeQueue.cs` keeps this order at every join, so a queue file written in the old order comes right too. A waiting place whose landing is approved while it is held moves behind the approved work already waiting. One whose approval is withdrawn while it is held, and that still wants a place, moves to the back. At the head, either change leaves the place where it is. A look that read the plan's log before an approval does not put the place back among the unapproved. After a restart, the server's first round claims the places where they stand (`PlanScheduler.Claim`), so the order holds. The page and `salon status` show the places in this order, which they read from the file. The queue of a plan's branch holds tasks alone and stays first come, first served. The step updates `SAL-CN-20` and "Merging in turn" in `workflows.md`. Tests catch an approved landing or a finished task placed behind a waiting plan whose gate is not approved; a head that is displaced; two approved holders, or two unapproved, out of the order they came in; an approval given or withdrawn while the place is held that leaves a waiting place in the wrong group; an earlier look that undoes an approval's place; an order lost over a restart; and a file in the old order that stays so.
  - Files: `src/Salon.Core/MergeQueue.cs`, `src/Salon.Engine/MergeQueue.cs`, `src/Salon.Engine/PlanScheduler.cs`, `src/Salon.Engine/PlanLandings.cs`, `src/Salon.Engine/Driver.cs`, `tests/Salon.Engine.Tests/MergeQueueTests.cs`, `tests/Salon.Engine.Tests/LandingQueueTests.cs`, `docs/salon/concepts/SAL-CN-20-merge-queue.md`, `docs/salon/manual/workflows.md`
  - Same file: this step changes only the order of places in the queue of the repository's branch, and what a plan's place says of its approval. The open steps of other plans that list these files, many of them by folder patterns, change other things, such as libraries, sessions, pictures, checks and which states read as waiting. Whichever lands second keeps the other's behaviour.
- [x] [[k]] {after j; gate} **Approved work first in the queue.** Judge from the account whether approved landings and finished tasks go ahead of plans still preparing a gate, whether the head always finishes its turn, and whether the order holds over a restart.
  - Read: account of SAL-PL-105j
