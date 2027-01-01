# The dependency graph: Specialists add waits and read them

A Specialist gets to say what its proposed work waits on, and to ask what any piece of work waits
on and what waits on it. The person, on 2027-01-01: "Yes, proposals and the dependency graph are
essentially interwoven, and one without the other is only half working. So let's let specialists
access and add to that dependency graph system."

Territory: `src/**`, `tests/**`, `docs/salon/manual/**`, `docs/salon/concepts/**`

Icon: 🕸️

Specialist: friction

## What is there already

Read from the code; nothing was run.

- **The records.** "Dependency graph" is what salon already records of which work waits on which:
  a proposal's `after` (`TaskProposed.After`), the `{after ...}` of a plan's steps and choices,
  what an open question or choice holds (`ForkPut.Holds`, read by `ForkHolds`), and a
  Specialist's wait on a task (`SpecialistEvents.Wait`). An escalated task can also have a wait
  for another task before it is tried again (`TaskView.WaitsOn`).
- **A Specialist's `after`.** `DesksAlone` in `src/Salon.Engine/SpecialistRoom.cs` refuses it, and
  `SpecialistRoom.ProposeTask` records none. The checks of a Desk's `after` are written inside
  `DeskRoom.Propose`. One of them refuses an `after` on a step that the proposal builds itself.
- **Steps that proposals do.** A Desk's proposal can build steps of a plan that is not approved
  (`TaskProposed.Builds`, `PlanTasks.ForBuilding`), or mend a failed step (`TaskProposed.Mends`).
  `ProposalWaits.OfPlan` answers not done for a step of a plan that is not approved, so such a
  step can be waited on.
- **Standing.** `ProposalWaits.Due` and `Held` already read the proposals of the Desk and of the
  checkout's Specialists. `ProposalWaits.StateOf` reads only the Desk's conversation, and
  `StateOfAbout` adds only the caller's own. So another Specialist's proposal is "not found" to
  `about` and `holds`, and the Desk cannot wait on any Specialist's. `ForkNews.Named` has the
  same limit.
- **Approval.** `MachineCommands.AnswerAsync` records a Desk's approval as waiting while `after`
  names work that is not done. `MachineCommands.AnswerSpecialistAsync` does so only for a fork
  that holds the proposal, and never looks at `after`.
- **After approval.** `PlanRunner.FollowProposalsAsync` starts and holds any proposer's waiting
  proposals. `StartWaitingProposalAsync` and `HoldWaitingProposalAsync` find a Specialist's
  conversation through `PutBy`.
- **What gives a Specialist a turn.** `SpecialistTurns.Waiting` answers to a line of the person's
  that waits, a request for a hand-over, a listener's reason or a key of `OwnerTold`. The lines of
  an approval that waits (`ProposalAnswers.DecideAsync`), of a start, by itself or by "Start now"
  (`MachineCommands.StartHeldAsync`), and of a dropped wait are said to a Specialist as the
  person's words, so each gives a turn. The line of a hold (`HoldWaitingProposalAsync`) is said as
  salon's, with no key, so it gives no turn: the Specialist reads it only when something else
  gives it one. The Desk's line of a hold gives the Desk no turn either.
- **The page.** `DeskFeed.Widget` passes a proposal's `after` to its card only once the proposal
  waits or its wait was dropped. The open card, which the person approves from, names none.
- **Reading.** The Desk has `list_tasks` and `task_status`, a Specialist only `own_tasks`. None
  says what waits on a piece of work.

## Decided

- The person, 2027-01-01: "So let's let specialists access and add to that dependency graph
  system."
- The person, in feedback 42: "Allow our defined specialists to write the kinds of work they need
  to propose. Passing up to the desk for this is just asking for reduction in task specification
  fidelity."
- The task of this plan, 2027-01-01:
  - "A Specialist gives `after` with `propose_task`, by the Desk's rules."
  - "A proposal of the Desk may wait on a Specialist's proposal, a Specialist's on the Desk's, and
    one Specialist's on another's, within one checkout. The same holds for what `about` and
    `holds` may name."
  - "When awaited work ends unmerged, the Specialist's waiting proposal is held and the Specialist
    is told which work ended and how."
  - "A Specialist can ask what a piece of work waits on and what waits on it", bounded in size,
    and it "must not show another checkout's Desk proposals".
  - No second record beside the ones salon has.
  - "A Specialist's proposal still starts nothing without the person's approval." A Specialist
    does not change another agent's waits or the order of a plan's steps. `builds`, `rewrites`,
    `reshapes`, `mends`, `rights` and `stepModels` stay the Desk's.
  - "Waits must not go round."

## The author's choices

- **`SAL-PL-121` comes first, and does not change.** The building steps here wait on its gate
  `SAL-PL-121e` and on `SAL-TK-1302`. `SAL-PL-121a` and `SAL-PL-121c` change the same code
  (the approval of both proposers, both rooms, the refusal of an `after` that goes round), and
  `SAL-PL-121c` leaves a Specialist's `after` to the Desk. The first step here then lets a
  Specialist give and clear `after` with `revise_proposal`. The price: nothing here starts until
  `SAL-PL-121` has landed, and that waits on `SAL-PL-120j`.
- **One set of checks.** The Desk's checks of `after` move to one function that both rooms call.
- **A checkout's proposals are its Desk's and its Specialists'.** `ProposalWaits` judges them all,
  so `after`, `about`, `holds` and the news of a fork follow from one reading.
- **A hold gives the Specialist a turn.** A Specialist is not told of what it may never read, and
  nothing else need ever give it a turn. The line stays salon's and is recorded under a `held:`
  key, since a hold is no act of the person's. The lines of a start and of a dropped wait give a
  turn already. The Desk's hold stays as it is: the person talks to the Desk, and nobody asked
  for a turn there. The price is one turn of the Specialist for each hold.
- **The open card says what the proposal will wait on**, for the Desk's and a Specialist's. An
  approval that starts nothing should not come as a surprise, and the card names no wait today.
- **Where a circle can arise.** Through three records together: a proposal's `after`; a plan's
  `{after ...}`, by which a step or gate waits on what comes before it; and a proposal's `builds`
  or `mends`, by which a step waits on the proposal. So a new proposal can close a circle, and so
  can a revision. Say SAL-PL-5 is not approved and a Specialist's proposal waits on SAL-PL-5b. A
  new Desk proposal that builds SAL-PL-5b and waits on the Specialist's closes the circle, though
  no `after` was revised. The code refuses only the one-proposal form, and `SAL-PL-121c` adds
  only the refusal of an `after` that goes round at a revision.
  - One walk refuses the circle. It starts at the proposal's `after` and looks for the way back
    to the proposal.
  - From a proposal of the checkout with no task, the walk goes to what the proposal's `after`
    names.
  - From a plan's step or gate, the walk goes to what the plan's order has the step come after,
    and to each open or waiting proposal that builds or mends the step, by `PlanTasks.Overlaps`.
    The proposal being checked is one of them.
  - From a whole plan, which only a plan's order can name, the walk goes to the plan's steps.
  - The walk runs when a proposal is made, at a revision of `after`, `builds` or `mends`, and
    again at approval: two conversations' logs share no lock, so two calls made at once could
    each pass.
  - A retry wait is a task on a task, and leads to no proposal. A hold by a question or choice
    waits on the person, who can always answer or dismiss it, not on work.
  - One circle is left possible: a plan's order that changes after a proposal is approved can
    close it, and nothing walks again then. "Drop wait" and "Start now" end such a wait.
- **`wait_on_task` stays for tasks alone.** With `after`, a Specialist proposes the work that
  follows at once, without waiting to hear first. Of its own proposal it is told the task's
  address when the task starts, which earns it a turn, and it can record the wait then. What
  stays missing is being woken by the end of another's proposal or of a plan step. Nobody has
  asked for that. It would make `SpecialistEvents`, which judges an end from a task's log alone,
  follow proposals and plans, and change how a wait ends, which `SAL-PL-93d` settled. The read
  below gives a proposal's task once there is one.
- **One read, `read_waits`, for the Desk and Specialists alike.** It takes one address: a task, a
  proposal, a question or choice, a plan, or a plan's step or gate.
  - It says what that is and where it stands, then "Waits on" and "Waited on by", each one hop,
    each entry with its address and standing. To go further, the agent asks about an entry.
  - Every record above counts, whoever made it. A Specialist's wait is listed as waiting to hear
    of the task's end. A proposal or task that builds or mends a plan's step says which step, and
    the step lists it under "Waits on".
  - "Waited on by" lists only what is still waiting: not started, not ended. Finished plans'
    steps are left out.
  - Each of the two lists holds at most 20 entries, what is not done first, and then says how
    many are left out. It gives names, never briefs or accounts.
  - Another checkout's Desk proposals are not listed, and asking about one is refused.
  - Giving Specialists `list_tasks` and `task_status` instead was dropped: neither says what
    waits on a thing or shows a plan's steps, and both are long. The Desk gets the same tool
    because it cannot ask what waits on a thing either.

## Open

- `SAL-TK-1302` had not merged when this plan was written, so its changes to
  `SpecialistRoom.ProposeTask`, `MachineCommands.cs`, `McpToolServer.cs` and `specialist.md` were
  not read. `SAL-PL-124a` reads those places anew.

## Steps

- [ ] [[a]] {after SAL-TK-1302, SAL-PL-121e; large} **A Specialist's proposal waits.** `propose_task` takes `after` from a Specialist, and `revise_proposal` lets a Specialist give and clear it. The Desk's checks of `after`, at a proposal and at a revision, move to one function that both rooms call: work that is unknown, another checkout's, done already or ended unmerged is refused, and the refusal is recorded as other refusals are. `ProposalWaits.StateOf`, `StateOfAbout` and `TaskOf` judge the proposals of the checkout's Desk and of all its Specialists, so that `after`, `about` and `holds` may name any of them and `ForkNews` tells of their end. `MachineCommands.AnswerSpecialistAsync` records an approval as waiting while `after` names work not done or a fork holds the proposal, by the same working out as the Desk's approval, and the Specialist is told what it waits on. Starting, holding, "Start now" and "Drop wait" exist for a Specialist, and are proved by test. The hold of a Specialist's proposal is made to give the Specialist a turn, which it does not today: `ProposalHeld` and the line of the hold are recorded in one write, the line under an `Escalations.HeldKeys` key (`ConversationHost.RecordIf` with `owed`), and the line still tells of the proposal, as its `tells` does today. The lines of an approval that waits, of a start and of a dropped wait give a turn already, and the hold of a Desk's proposal still gives the Desk none. A walk in `src/Salon.Engine`, as "Where a circle can arise" under "The author's choices" says, refuses a proposal that would wait on itself: it goes through the `after` of the checkout's proposals of any conversations, through what a plan's step or gate comes after, and from an awaited step to an open or waiting proposal that builds or mends that step, by `PlanTasks.Overlaps`. The walk runs when a proposal is made, at a revision of `after`, `builds` or `mends`, and at approval, where a circle leaves the proposal open and starts nothing. The present check of `DeskRoom.Propose`, which refuses an `after` on a step that the proposal builds itself, is kept in the shared function. The open card of a proposal with an `after`, drawn by `ProposalView.razor` in the conversation of the Desk or the Specialist, names what it will wait on in its state line, which keeps the shape of a pending item in `docs/salon/styles/layout.md` under "Where each thing is read and answered". A scene in `src/Salon.Mock/Scenes.cs` shows a Specialist's conversation with an open proposal that has an `after`, a waiting one and a held one, and is looked at at 390 by 844 and 1280 by 720. `specialist.md` and the descriptions of `propose_task` and `revise_proposal` give `after`, and say to propose follow-on work at once with it. `docs/salon/manual/server.md` says so under "A Specialist proposes a task", in the passage on waiting proposals, with the turn that a hold gives a Specialist, and in what it says `about` and `holds` may name. `docs/salon/concepts/SAL-CN-1-address.md` says that a Specialist's proposal waits as a Desk's does. `docs/salon/manual/page.md` says what the state line of an open proposal now says of the work the proposal will wait on, beside its items "A proposal approved to wait" and "Work that a fork holds says so", and lists the scene. The refusal of `after` leaves the test `What_only_the_Desk_may_give_is_refused_by_name_and_records_nothing`. Tests, in `tests/Salon.Host.Tests/SpecialistProposalApprovalTests.cs`: `An_approved_Specialist_proposal_starts_only_once_what_it_waits_on_has_merged` (catches a start before the merge and no start after it) and `A_Specialist_proposal_whose_awaited_work_was_declined_is_held_and_the_Specialist_is_told` (catches no hold and no turn). In `tests/Salon.Engine.Tests/`: `A_proposal_may_wait_on_another_conversations_proposal` (Desk on Specialist, Specialist on Desk, Specialist on Specialist), `A_Specialist_is_refused_an_after_on_work_that_cannot_be_waited_on`, `An_after_that_goes_round_across_conversations_is_refused` and `A_fork_may_name_another_conversations_proposal_and_is_told_when_it_ends`. The test of waits that go round has a row for each way round: a revision between two conversations; a new Desk proposal that builds a step of an unapproved plan and waits on a Specialist's proposal that waits on that step; the same where the Specialist's proposal waits on a gate after the step; a new proposal that mends the step; and an approval where two calls each passed.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Cli/MachineCommands.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.UI/**`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.Mock/**`, `tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/page.md`, `docs/salon/concepts/SAL-CN-1-address.md`
  - Same file: `SAL-PL-122a` to `SAL-PL-122d` move the columns' lists and change `Scenes.cs`, `page.md` and the page's tests, not the proposal card or how a proposal is answered. `SAL-PL-86p` adds the Desk's `withdraw` for forks to `Desk.cs`, `DeskRoom.cs` and `server.md`, and `SAL-PL-86w` resumes a stopped step. A conflict is merged by hand.
- [ ] [[b]] {after a} **Desk and Specialists read the waits.** The Desk and Specialists get the tool `read_waits`, as "One read" under "The author's choices" says: one address, where it stands, "Waits on" and "Waited on by", one hop, at most 20 entries a list with the rest counted, and no proposal of another checkout's Desk. One reader in `src/Salon.Engine` serves both rooms, built on `ProposalWaits`, `ForkHolds`, the current plans, the tasks' states and the Specialists' waits, and records nothing. `specialist.md` and `desk.md` say to use it before giving `after` and to learn what hangs on a piece of work. `docs/salon/manual/server.md` describes it. `read_waits` only tells the agent something, so the step adds the tool to `ProbeTools.Reading` in `src/Salon.Eval/ProbeTools.cs` and to the list of such tools in `docs/salon/manual/evals.md`. Tests in `tests/Salon.Engine.Tests/`: `The_waits_of_a_task_name_all_that_wait_on_it` (a proposal, a plan step, a question that holds it and a Specialist's wait), `Another_checkouts_Desk_proposals_are_neither_listed_nor_answered` and `A_long_list_of_waits_is_cut_and_says_how_many_are_left`.
  - Files: `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `src/Salon.Eval/**`, `tests/**`, `docs/salon/manual/server.md`, `docs/salon/manual/evals.md`
  - Same file: `SAL-PL-86p` adds the Desk's `withdraw` for forks to `Desk.cs`, `DeskRoom.cs`, `desk.md`, `specialist.md` and `server.md`, and `SAL-PL-86w` resumes a stopped step. A conflict is merged by hand.
- [ ] [[c]] {after b; gate} **Land the Specialists' waits.** Judge from the checks and the two accounts whether a Specialist's approved proposal can start before what it waits on has merged, or be left waiting with no one told, whether waits can go round, and whether the read can show another checkout's Desk proposals or grow without bound.
  - Read: account of SAL-PL-124a
  - Read: account of SAL-PL-124b
- [ ] [[d]] {after c; human} **Try a waiting proposal installed.** On the installed build, while a task is running, ask a Specialist to propose work that waits on it. Approve the proposal and leave it.
  - Tell: Good: the open card names the running task, the approved card says "Waiting on" it, the new task starts by itself once that task lands, and the Specialist is told the new task's address. Bad: it starts before the landing, still waits after it, or the Specialist hears nothing.
