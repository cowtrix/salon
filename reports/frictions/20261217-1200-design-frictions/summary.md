---
task: 20261217-1200-design-frictions
date: 2026-12-17
drafted: later, from docs/salon/design.md; the time of the day is not known
---

# Frictions of 2026-12-17: Nova's first Specialist, a fixed build, a late territory change and the page

Nova is another repository that salon runs tasks in. Migration is the first Specialist there: a
long-running agent under the Desk, with a goal of its own, that dispatches tasks.

## Friction

- **A change to the territory came after the step it was for.** 2026-12-17, at SAL-PL-42. The
  plan came out right, but by a long way round. The person asked that the friction be noted.

  What happened: the owner briefed SAL-PL-42a at 10:01, telling it to leave
  `src/Salon.Cli/Program.cs` alone. In the same turn it proposed change 1, adding that file to
  the territory so the mock page could show limits. SAL-PL-42a started at once and was merged at
  10:16, with the question still open. The person approved change 1 at 10:24, after the step it
  was for had finished, so approving did nothing. The owner then proposed change 2, a new step
  SAL-PL-42d after SAL-PL-42b, to make the one-line change, and the person approved that too.
  One question took two decisions and an extra step. In between, three of the owner's messages
  repeated that change 1 waited, and nothing at change 1 said that the step it served had
  already been merged.

  Proposal: a change to the territory names the step it is for, and that step waits for it to be
  decided. Where the step has already started, the change offers what will use it, such as a
  new step, so one decision settles it. Where a pending change no longer applies, it says so
  where it is decided. The owner says a change waits once, not again with each message.

- **A Specialist was defined by its first job.** 2026-12-17, preparing SAL-PL-44x.

  What happened: the brief drafted for Nova's Desk made Migration's goal, sources and listeners
  the two fog-of-war notes and NOV-CN-1. That is one assignment, not a purpose. The person,
  2026-12-17: "This is a narrow specialist definition, which seems counter to our goal. Its
  goal is about a specific task, not a general jurisdiction or purpose." The narrowness came
  from the plan: SAL-PL-44x asks for "the narrow documentation scope" and the example
  definition in `docs/salon/manual/server.md` names the same two notes. Neither says where
  Migration keeps its record, which the `concepts` scope gave no home until the person chose
  the manual.

  The brief also told the Desk to activate nothing, to check the scope resolved and to report a
  cap over the limit. Salon already holds each of these: no agent can activate, and a
  definition that fails a check is refused with the reason. The person, 2026-12-17: "we
  shouldn't need to tell it to 'activate nothing' - that is a backstop request that should be
  guarded against in salon."

  Proposal: a definition states a jurisdiction, such as all of `docs/plan/**`; the first job is
  a message at activation. The manual's example says the same, and names where the Specialist
  keeps its record. A brief to an agent leaves out what salon enforces.

  Built 2026-12-17 (SAL-PL-47i): the example definition in `docs/salon/manual/server.md` is a
  jurisdiction, `docs/plan/**`, with the record's place in `progress`; the first job is a
  message after activation, and the setup of the Migration trial says so. Summary of that step:
  `docs/salon/tasks/20261217-2247-reviewed/summary.md`.

- **A fixed build did not reach the task it was fixed for.** 2026-12-17, Nova's NOV-TK-9, the
  draft of Migration's definition.

  What happened: landing it was refused because its name and file name differed in case.
  SAL-TK-519 made that check ignore case, and with SAL-TK-516 and SAL-TK-520 it was merged and
  installed by 16:04. The person then sent NOV-TK-9 back at 16:07, expecting the fix to apply.
  Every step after it still ran on `e1aa08a4`, the build that started the task, as `decide`
  hands over to it (`docs/salon/manual/installing.md`). Nothing on the page or in `decide` said
  so. Two more things went wrong on the way:
  - **A rename only of case did not happen.** Attempt 6 deleted `migration.json` and wrote
    `Migration.json` on Windows. Git kept the lowercase path, and the writer reported the
    rename done without looking. Its reviewer caught it.
  - **An old note was taken over a newer one.** The old build showed a reviewer no gate notes.
    Attempt 5's reviewer found the person's earlier note, "capitalize first letter of
    migration.json", in the summary, and failed the work for following the later one, which
    asked for a lowercase name. The loop limit then escalated the task.

  The person, 2026-12-17: "Bit of a mess - it seems that [SAL-TK-519] did not actually make the
  error go away on reinstall (perhaps the underlying NOV-TK-9 was locked to an old process?)
  and then because it could see the old contradicting advice when we tried to fix it the other
  way, it got very confused."

  Proposal: a task on an older build than the one installed says so where it is decided. Where
  the fix it waits on is in the newer build, it offers to start again on it. A writer's account
  of a file renamed or deleted is checked against the changed paths salon records. A note at a
  gate says it replaces any earlier note it contradicts, and the reviewer is shown which is
  latest. Summary of SAL-TK-519: `docs/salon/tasks/20261217-1533-reviewed/summary.md`.

- **A definition's name and its file's name differed only in case, and landing refused it.**
  2026-12-17. What happened: Nova's first draft, NOV-TK-9, named `Migration` in
  `migration.json`, passed its review and was refused at landing. The person, 2026-12-17: "we
  shouldn't be case sensitive around filenames at all in order to preserve unix support".
  Decided: a definition's name matches its file's name whatever the case. Two definitions whose
  names differ only in case are still one identity, and refused. Salon finds a definition by its
  file, never by building a path from the name. Proposal: neither the writer nor the reviewer
  could run the check landing applies, so the mistake cost a round; they should be able to.
  (The entry above tells what happened after the fix to this check.)

- **A Specialist definition started without the person's approval.** 2026-12-17. What happened:
  a Desk's draft of a Specialist definition was started at once, without asking (decided
  2026-12-16, `SAL-PL-44b`). At Nova's first draft that read as the Desk approving its own
  proposal. The person, 2026-12-17: "I think we should remove this exception for a standard
  behaviour of proposals." Decided: a Specialist definition is drafted by a proposal like any
  other, and a `propose_task` naming the `specialist` workflow waits for the person's approval.
  The workflow is an author, an independent review and a gate only a person approves. Its task
  changes one `docs/salon/specialists/*.json` file and nothing else, which salon checks on the
  changed paths. Every other task is refused those files, whatever its territory or scope. The
  definition is checked again before landing, against the configuration and workflows as
  committed then. A grant cannot include this workflow. Landing starts no Specialist.

- **Migration's first turn dispatched before it surveyed.** 2026-12-17, Nova.

  What happened: once activated, Migration read its definition, one of Nova's workflows, the
  Salon README, NOV-CN-1 and the catalogue, and within 40 seconds started NOV-TK-11: one `docs`
  task over eight top-level plans, `cast-and-chains.md` among them. It opened none of the eight
  first, so no claim was surveyed before the work was dispatched. It planned to go on in batches
  of about eight through some 120 files, one batch at a time because all write the one record,
  `docs/salon/manual/migration.md`. A batch that size is costly, and hard to judge at its gate.

  It named two gaps itself, in its message to the person, under "Gaps for the Desk":
  - **No plan carries its line.** Its standing text (`Texts/specialist.md`, "Shared plans")
    said its next steps, questions and evidence are kept in plans with `Specialist: Migration`,
    and that it cannot write one. It asked the person to have the Desk commission one. Its
    definition already keeps the record in the manual, so the text and the definition point two
    ways.
  - **It could not tell whether `docs` was the right workflow.** It saw `nova-core.json` and
    `nova-plan-docs.json` in `docs/salon/workflows/`, and nothing told it that `docs` is built
    in. It learnt that the name resolved only because the task started.

  Both were said to the person, not passed to the Desk: a Specialist had no tool that passes a
  matter up, only `note`, `listeners`, `start_task` and `own_tasks`. The person had to relay it.

  Proposal: a Specialist's first turn surveys before it dispatches, and a batch is sized to be
  judged at one gate. Its standing text and its definition agree on where its record lives; a
  definition that names a record does not also ask for a plan. A session is told what each of
  its granted workflows is and where it writes. A gap meant for the Desk reaches the Desk.

  Built 2026-12-17 (SAL-PL-47d): a Specialist raises a gap with `pass_up` and `about` empty. It
  is kept in its conversation as passed up, told to the Desk once as raised by that Specialist,
  and gives the Desk a turn; one raised while the Desk's turn runs waits for the next. A call
  with an `about` still passes up a task that stopped. `SAL-CN-3` and
  `docs/salon/manual/server.md` say it. Summary of that step:
  `docs/salon/tasks/20261217-1916-reviewed/summary.md`.

- **A Specialist's questions came as a numbered list.** 2026-12-17, Nova.

  What happened: after NOV-TK-11 landed, Migration put four disputes to the person: whether the
  rogue trader is built, what `set-stance` does, whether `Founds` is built, and whether
  contested sites belong in NOV-CN-2. Each had sources on both sides and an answer the person
  can give in a word. They came as a numbered list at the end of a long message in its
  conversation. The person, 2026-12-17: the Specialist "did not present the questions to the
  user in the way that salon is meant to provide, which gives a rich UX instead of the
  'numbered list in a conversation'".

  It could not do otherwise. `ask` was for the author of a planning task alone, and `choose`
  for that author and the Desk. A Specialist's tools were `note`, `listeners`, `start_task`,
  `own_tasks`, `retry_task` and `pass_up`, and `pass_up` takes only what salon told it of. So a
  Specialist's question had no record of its own: it was not shown as waiting, could not be
  answered in place, and was lost in the scroll once the next turn spoke.

  Three of the four should not have been asked. The person, 2026-12-17: "many of these
  questions would be answered if the specialist just read the code". Whether the rogue trader
  and `Founds` are built, and what `set-stance` does, are what the code says now; Migration
  cited `IncidentEffect.cs` and `SetStanceKind.cs` itself. A plan that disagrees with the code
  is out of date on what is built, and that is a fact to record, not a dispute. Only what the
  project should do, such as whether contested sites are an open question of NOV-CN-2, is the
  person's. The goal the Desk wrote into the definition pushed the other way: "Where a claim in
  a source disagrees with the code or with another source, record the dispute and ask the
  person".

  Proposal: a Specialist has `ask` and `choose`, recorded in its conversation as the Desk's
  forks are, each with its sources, shown on the page as waiting on the person and answered in
  place. An answer is told to the Specialist at its next turn. Its standing text says to put a
  question that way, not in prose. Before asking, it reads the code: what is built is settled
  there, and only intent goes to the person.

- **A Specialist filled pages before it shaped them.** 2026-12-17, Nova.

  What happened: Migration's two batches put what they read into two files. NOV-TK-11 added
  notes on Influence, incidents, events, Credits and orders to `manual/design.md`. NOV-TK-12
  then added crater baking, cloud LOD, overlay shells and shader cost rules below them, so
  gameplay and rendering sat in one file, in the order the sources were read. The record,
  `manual/migration.md`, reached about 400 lines with NOV-TK-12: a table row for each of 185
  claims over 16 sources, with about 120 sources still to go. Of its status marks, 140 were
  "deferred" and 69 "covered", and three concepts existed. The person, 2026-12-17: "It's just
  dumping things into design.md and migration.md, with no real rhyme or reason. Just sort of
  massing together graphical decisions, gameplay decisions, etc." NOV-TK-12 was declined.

  It did what it was told. Its definition's goal ended "Put design rationale work in
  docs/salon/manual/design.md": one file for every reason, with nothing about subjects. Nothing
  asked it to settle what Nova's documentation should look like before moving content into it,
  so it went straight to batches by source. The one-concept-per-task rule then turned most
  findings into "deferred: needs its own concept", and a deferral cost nothing to write, so the
  batches went on while placing little. SAL-PL-47 by then had it survey before dispatching and
  propose a plan for work across tasks; neither says to settle the structure before filling it.

  Proposal: salon's standing text stays general, since Specialists are defined for many kinds of
  work. The person, 2026-12-18: "we should be wary of making our specialist too narrow to the
  specific use case of this migration specialist. They should be flexible in how they can be
  defined". Work across tasks starts with a plan that settles its shape, which the person
  approves at a gate, and a Specialist whose tasks stop moving its objective changes the plan
  instead of dispatching more. What is particular to one Specialist, such as organising
  documents by subject or a record with one entry per source, belongs in its definition. The
  Desk's drafting leaves the shape of the work to the Specialist's plans unless the person has
  settled it.

  Built 2026-12-18 (SAL-TK-536): a Specialist's plan settles the shape of its work. Work that
  spans several tasks starts with a plan that says what will be made, where it goes and how the
  person will judge it, and the person approves that at the plan's gate. When its tasks stop
  moving its objective forward, the Specialist stops dispatching and changes the plan. A
  definition's goal leaves the shape of the work to the Specialist's plans unless the person has
  settled it. Summary of that task: `docs/salon/tasks/20261218-0057-reviewed/summary.md`.

- **The list opened on the oldest finished plans.** What happened: the list view opened on the
  earliest finished plans, not on current work. Changed 2026-12-17, in SAL-PL-41c: current work
  comes first in the list. A Desk's plans are grouped: those that need attention, then active
  work, then history, which is folded with a count. A label shared by a group is said in its
  heading alone. The plane's order and movement are unchanged. Summary of the work:
  `docs/salon/tasks/20261216-2358-reviewed/summary.md`.

- **The list undid the reader's folding.** What happened: the way to the selected row was held
  open for as long as a thing was selected, which undid the reader's folding. Changed
  2026-12-17, in SAL-PL-41d: entering the list shows the selection, once. The way to the
  selected row is opened when it is selected, not on each draw, and its row is scrolled into
  view on entry, or when it first arrives. The list keeps what the reader closed about the
  selection until it is selected anew; a plan that finishes under the keyboard leaves folded
  history folded. No change of the feed scrolls the list. The plane moves as before. Summary of
  the work: `docs/salon/tasks/20261217-0101-reviewed/summary.md`.

- **The sidebar filled half of a phone's screen.** What happened: at 640 pixels and below, the
  stacked sidebar filled the upper half of a phone's screen. Changed 2026-12-17, in SAL-PL-43a:
  navigation is a drawer there, the same sidebar, opened by a Menu button in the header that
  carries the number waiting on the person. It is always labelled: collapsing is a desktop
  preference and is kept. One thing lies over the page at a time: the drawer, the bar's panel,
  the machine panel, the Add repository dialog or the View switch. Who a message goes to is
  readable before it is sent: it has its own line in the closed bar, and no name in the open
  panel is cut. Summary of the work: `docs/salon/tasks/20261217-1116-reviewed/summary.md`.
