# Dogfooding in earnest: sessions that last, and a Desk that orchestrates

Status: written 2026-11-26. Not read cold. Section A was built at commit 43c91c9, code by
the author (Fable), tests by a helper (Sonnet), and checked there by Opus: A1 to A4 and A6
verified; A5 partial, because the checker could not confirm what a real Claude Code says
for a lost session (the author had seen it on this machine; see "Known limits"), and it
found that a message could be delivered twice, that salon's sessions were kept among the
person's own, and that tool calls and compressions were not in the log. Those are mended
and were checked at 0187c12, where A5 was verified against the real Claude Code. The
first slice of section B was built at 64a074d and checked there by Opus: B1 to B5 and B9
verified (B3 for its three tools only); B8 partial, because the page threw away what a
command had to say when it was done but something had gone wrong, so a task that started
without its record, and a Desk that could not take its turn, were never shown. That is
mended, and B8 was verified at f2ec02e, with the Markdown the page now draws for agents'
messages: no markup and no address that is not the web's reached the page from some
seventy hostile messages and twenty thousand random ones. B6 and B7 were built and merged
later and are checked against the code in the steps below (2026-11-28). Not built: `ask`,
`choose` and `archive_task` for the Desk (its tools are `list_tasks`, `task_status` and
`propose_task`: `Desk.Tools`), and sections C and D.
All three junctures are answered. Section A may be built; section B's steps are written
below and wait on A.

## Goal

The human, 2026-11-26:

> Let's clean up the active salon tasks (likely just archive) and consider working towards
> dogfooding more strongly. This also requires the long-standing Desk agent for
> orchestration. We should consider a `resume` type adapter for the inference engine, in
> this case claude, so that these long-standing conversations can persist across sessions.

## Where dogfooding stands

`design.md` once gave a ladder of stages (its section 14, since cut and not kept). Salon is at the top of stage 1 and part way into
stage 2: the engine, the Claude Code adapter and the page exist, and nearly all of salon's
own work is still done by hand at stage 0.

Three real tasks have been run on this repository, all on 2026-11-25 and all the same
small fix:

| Task | How it ended | Why |
|---|---|---|
| `1139-light` | escalated | the build check failed and `light` has no loop |
| `1144-reviewed` | escalated | four tries; the check failed again once the loop's two were used up |
| `1352-reviewed` | rejected by the human | it passed; it was a trial on a scratch base |

All three are now archived (2026-11-26, at the human's word; the list is the machine's).

What stands between here and running salon's work through salon:

1. **A task that got stuck stayed stuck.** Two of three escalated and could only be left.
   `done/task_names_and_intervening_plan.md` section B answers this; it is built and not yet
   checked.
2. **Nobody to talk to.** Starting a task means writing its whole description up front, and
   there is no one to ask what is going on. That is the Desk, below.
3. **Checks cost minutes and fail for reasons that are not the change.** Each `dotnet test`
   in a fresh worktree is a cold build. Not in this plan; noted so it is not lost.
4. **Nothing plans.** Stage 3. Not in this plan.

## A. Sessions that last

What is there: an adapter runs one step and forgets it. Claude Code is started with
`--no-session-persistence`, and `ProviderCapabilities.Resume` is a flag nothing uses.

What Claude Code offers, read from `claude --help` on this machine: `--session-id <uuid>`
starts a session under an id of the caller's choosing; `--resume <id>` continues one with
a new message; `--fork-session` continues into a copy; sessions are kept on disk by the
harness unless `--no-session-persistence` is given.

Design:

- A second thing a provider may be able to do, beside running a step: hold a
  **conversation**. `IConversationProvider`, implemented by a provider with the `Resume`
  capability:
  - a **turn** takes the conversation's id, whether it is the first turn, one message, the
    model, the working directory, what the agent is told it is (first turn only), and the
    tools it may call; it gives back the same stream of events a step does;
  - the id is salon's, a UUID minted when the conversation begins, so salon never has to
    learn it from the harness.
- Claude Code: the first turn is `-p --session-id <id>` without
  `--no-session-persistence`; each later turn is `-p --resume <id>`. Every other flag that
  makes a step start clean stays: no settings, no plugins, no hooks, no slash commands,
  only salon's tool server.
- **Salon keeps its own log of every turn**, as events, as it does for a task. The
  harness's stored session is a cache of that, not the record. If the harness has lost the
  session, or it was made by another machine, the next turn begins a new session and is
  given the tail of salon's log as what was said so far, and the log says that happened.
- Compression is asked for at a boundary salon chooses (as long-lived sessions
  will need: `manual/architecture.md`, "A compressed session") and is an event in the log.
- A conversation runs one turn at a time. A message that arrives during a turn waits.
- **A turn that did not finish may have been heard.** The harness may hold a message that
  salon's log says is unanswered. The next turn says the message again, telling the agent
  that it may have heard it before and to answer once. So the harness's session may hold
  what the log calls unanswered, once for each turn that was cut off, and holds nothing
  the log does not.
- **The harness is run in the conversation's own folder**, not in the repository, which it
  is given to read. Claude Code keeps sessions by the folder it is run in, and a session
  kept under the person's own checkout would be among their own, where `claude -c` could
  continue it without salon knowing.
- What the agent did with its harness's own tools, and each compression, are events in the
  log beside what was said.
- The fake provider holds conversations too, scripted, so everything above is tested
  without a model.

Steps:

- [x] A1. `IConversationProvider` and its request and events are in
  `Salon.Providers.Abstractions`; nothing in `Salon.Core` or `Salon.Engine` names a
  provider.
- [x] A2. The fake provider holds scripted conversations across separate runs of the
  process.
- [x] A3. A conversation's log is a file of events in a folder of its own; folding it gives
  what was said, who said it, which turn is under way and what it has cost.
- [x] A4. The Claude Code adapter starts a conversation and continues it with the flags
  above, and keeps every flag that makes a start clean. Checked against a stub `claude`.
- [x] A5. A turn against a session the harness no longer has begins a new one seeded from
  the log, and the log says so.
- [x] A6. Two turns at once on one conversation: the second waits or is refused, never
  interleaved.
- [ ] A7. (human, spends tokens) A real conversation with Claude Code is continued after
  the server and the machine have been restarted, and remembers what was said.

## B. The Desk as an agent

What is there: every repository has a Desk on the page, and it cannot be talked to. The
made-up world has Desks that talk, with threads and choices (`done/chat_plan.md`). The Desk as a
repository's long-running agent was proposed beside a registrar also called a Desk (now the
Catalogue, `research_notes/salon unbuilt/catalogue.md`).

Design, as a proposal:

- **One Desk per repository, one conversation each, long-standing.** It is who the human
  talks to about the repository: what is going on, what to do next, starting work. A
  task's own agents are still talked to directly and are not in the Desk's context.
- **It runs as a process of its own for each turn**, as a task does: `salon desk turn
  <repository>` takes the next message, runs one turn through the provider, and writes the
  conversation's log. The server starts it and reads the log; it never runs an agent
  itself.
- **It may read the repository and write nothing in it.** What it can do, it does through
  salon's own tools:
  - `list_tasks`, `task_status`: what the repository's tasks are doing;
  - `propose_task`: put a task to the human as a preview: a working name for it, what
    it asks for in full, the workflow and why that one, and the budget. It starts only
    when the human approves the preview, and they may change it first or turn it down.
    The Desk has no tool that starts a task without that;
  - `ask`, `choose`: raise a thread or choices to the human (the widgets of
    `done/chat_plan.md`, whose engine side this would build);
  - `archive_task`.
  It decides no gate and makes none of the human's moves on a task that waits.
- **It asks, of every task it proposes, whether the task would get in the way of others.**
  The human, 2026-11-26: "we should also embed in the desk a kind of parallelism process,
  in that when we request a task, we ask "would this conflict with other tasks", i.e. does
  it need its own worktree and mergeback process."
  - Before proposing, the Desk looks at the tasks under way in the repository: what each
    was asked, where it may write, and which files it has changed so far. `task_status`
    gives it those.
  - The preview then says where the task would run and why: **alongside**, in a worktree
    of its own, to be merged back when it is approved, because it touches what another
    task is touching or will take long; **after** a named task, because it builds on that
    task's work; or **in the main tree**, because it is short and nothing else is near
    those files. It names the tasks it weighed and the files they share.
  - This is the "where a task runs" call of `research_notes/salon unbuilt/triage.md`, made by the Desk and
    shown to the human before anything starts.
  - What the engine can do today is one of the three: every task runs in a worktree of its
    own on a branch of its own, and merging that branch back is done by the human. Running
    in the main tree is not designed (`triage.md` leaves it open), and neither is salon
    merging work back or holding a task until another is merged. Until they are, the
    preview says which it would choose and the task runs in a worktree all the same.
- **When it gets a turn:** when the user says something to it, and when something comes
  to it by the rules that already say where things go: a gate whose definition names it,
  and an escalation from a task it dispatched. There is no separate rule for waking it.
  Built (B6, B7): both are for a task this Desk dispatched only; for a task the user
  started they give nothing. A task that has finished, that stopped for budget, or that is
  under way gives no turn.
- **The Desk cannot decide a gate.** A gate that goes to the Desk still waits on the user.
  The Desk is given a turn and a `[Salon]` line saying so ("The gate is the user's to
  decide ... You cannot decide it": `Desk.GateLine`); it may look at the task and tell the
  user what it makes of it. None of its tools decides a gate, and the last gate of every
  workflow is the user's (`Validator.LastGateNotTheUsers`, SAL009).
- **It is told what its tasks did, briefly.** When a task it dispatched completes or
  breaks (escalates, stops for budget, or is given up or rejected), a short summary goes
  into the Desk's conversation as an entry: the
  task's name, how it stands, what it changed in a line or two, and what it cost. The
  entry is written by code from the task's log, costs no model call, and does not by
  itself give the Desk a turn; the Desk reads what has arrived at its next one. It is
  written when that next turn begins, by the process that holds the turn, and is put
  before what the person said.
- **The user, and two things salon alone gives a turn for.** Those two are an escalation of
  a task the Desk dispatched that waits escalated, and a task the Desk dispatched that
  waits at a gate that goes to the Desk, each once for each arrival
  (`Desk.EscalationsDue`, `Desk.GatesDue`; `ConversationHost.RunTurnAsync` takes them as
  `wakes`, and `DeskFeed` in `Salon.Host` gives the turn when it finds the Desk free and
  untold). What else salon has to tell, a report of a task that completed, or the fate of
  a proposal, still waits until the user next speaks.
- **A turn that fails is not tried again by itself.** What was said stays unanswered, the
  page says the last turn failed and why, and the next thing said gives one more try.
- **Escalation is a chain.** What a step cannot settle goes to its task's loop; what the
  loop cannot settle goes to whoever dispatched the task, which for a task the Desk
  proposed is the Desk; what the Desk cannot or may not settle goes to the human. A task
  the human started themselves escalates straight to them, as now.
- **Where its conversation is kept:** in the machine's data folder, beside the list of
  repositories and the archive, by the repository's folder. It is this person's
  conversation on this machine, not part of the repository.
- **The Catalogue** (`research_notes/salon unbuilt/catalogue.md`; the registrar and its clerk) keeps its design, and when it is built it is a tool the
  Desk and other agents call.

Steps:

- [x] B1. A task's start records who dispatched it: the human, or a Desk.
- [x] B2. `salon desk turn <repository>` runs one turn of the repository's Desk through a
  provider that holds conversations and writes the conversation's log in the machine's
  data folder; a second turn at once is refused.
- [x] B3. The Desk reads the repository and can write nothing in it; its only tools are
  `list_tasks`, `task_status`, `propose_task`, `ask`, `choose` and `archive_task`.
- [x] B4. `propose_task` starts nothing. It leaves a preview in the conversation that
  waits on the human; approving it starts the task as previewed or as the human changed
  it, and turning it down starts nothing. Either way the Desk is told at its next turn.
- [x] B4a. A preview says where the task would run (alongside, after a named task, or in
  the main tree), which tasks under way were weighed and which files they share with it.
  `task_status` gives the Desk each task's description, write scope and changed files.
- [x] B5. When a task a Desk dispatched completes or breaks, a short summary written by
  code is appended to that Desk's conversation, and no turn is run for it.
- [x] B6. An escalation of a task a Desk dispatched gives that Desk a turn. A task the
  human started escalates to the human as now.
  `Desk.EscalationsDue` (`Desk.cs`), `DeskRoom.EscalationDue` and `ReportTasks`
  (`DeskRoom.cs`), `wakes` in `ConversationHost.RunTurnAsync`, `DeskFeed.Wake`
  (`Salon.Host`), and the CLI's `desk turn` passing `room.EscalationDue`
  (`Salon.Cli/Program.cs`). Tests: `tests/Salon.Engine.Tests/DeskEscalationTests.cs`
  (a turn that begins with the report; none for a task the user started, for budget, or
  for a completed task; the same escalation not given twice, even by a new process; one
  after a send-back is given; an open turn waits; a failed turn is not retried by itself)
  and `tests/Salon.Host.Tests/DeskWakeTests.cs`.
- [x] B7. A gate's definition may name the Desk as who it goes to; the last gate of a
  workflow is still the human's. A gate that names the Desk gives it a turn.
  `Step.GoesTo`, `Step.GoesToDesk` and `GateTo` (`Workflow.cs`); `goesTo` other than
  `user` or `desk`, or on a step that is not a gate, is refused (`Validator.cs`, Structure);
  a last gate that goes to the Desk is refused as SAL009, `LastGateNotTheUsers`. A turn is
  given by `Desk.GateStanding`, `GatesDue` and `GateLine`, told once for each arrival in
  `DeskRoom.ReportTasks`. The Desk does not decide the gate: it is given a turn and tells
  the user, and the gate waits on the user. Tests: `tests/Salon.Core.Tests/GateGoesToTests.cs`,
  `tests/Salon.Engine.Tests/DeskGateTests.cs` (including
  `The_gate_still_waits_on_the_user_and_the_user_decides_it`) and
  `tests/Salon.Host.Tests/DeskGateWakeTests.cs`. No built-in workflow names the Desk as who
  a gate goes to.
- [x] B8. The server shows a Desk that can be talked to, its conversation, its previews
  and what waits in it; saying something to it starts a turn.
- [x] B9. The fake provider's scripted Desk drives all of the above in tests.
- [ ] B10. (human, spends tokens) A real Desk on Claude Code, talked to across a restart
  of the server.

## D. Routines: work that is asked for again and again

Proposal, not decided. The human, 2026-11-26:

> Let's consider what might be seen as a type of task, which is repeating workflows. I.e.
> we might have a persistent "Update the changelog" flow that we can trigger off, with a
> persistent orchestrator agent that keeps compacted context from the previous executions
> of the task.

A **routine** is a named piece of work a repository does repeatedly: "Update the
changelog", "Bump the dependencies", "Triage new issues". It is built from what sections A
and B already give, and adds little of its own:

- **It is a standing thing with an agent of its own**, as a Desk is: one long-standing
  conversation, held by the same means (section A). That agent is the routine's
  orchestrator. It does none of the work itself and writes nothing in the repository.
- **Each time it is triggered, it runs once.** A run is an ordinary task, with a workflow,
  a worktree, checks, a review and a gate like any other. The routine's agent writes that
  task's description, and this is where its memory earns its keep: it knows what the last
  run covered ("the changelog is written up to commit 4358ab6"), what the human sent back
  last time and why, and what went wrong before.
- **What it remembers is what its runs told it.** When a run completes or breaks, its
  short summary goes into the routine's conversation, by the same rule as for a Desk and
  its tasks. Human notes on a run (a send-back, a retry) go in too.
- **Its context is compacted between runs, never during one.** The end of a run is the
  boundary "Sessions that last" asks for: the session is compressed there, on salon's
  say, and the compression is an event in the routine's log. Salon's own log stays whole,
  so a session that is lost or compressed too far can be begun again from it.
- **What defines it is in the repository; what it remembers is on the machine.** The
  definition (its name, what it is for, the workflow its runs use, the budget of a run) is
  a file under `docs/salon/routines/`, protected as workflows are, so the project carries
  its routines with it. Its conversation is in the machine's data folder, as a Desk's is.
- **Triggers.** By hand at first: a control on the page beside the routine, `/run <name>`
  in the bar, `salon run <name>` in a terminal, or the Desk proposing it. Schedules and
  triggers from events (a merge, a new tag) come later and are not designed here.
- **Approval follows the rule already decided.** A run is a large piece of work. When the
  human triggers a routine themselves, that is the approval; they still see what the run's
  description came out as, since the agent wrote it. When the Desk or anything else
  triggers one, the run is put to the human as a preview first.
- **On the page** a routine sits by its repository's Desk, with its past runs behind it,
  and is talked to like a Desk: "skip the dependency bumps this time" is a message to it,
  and is in its memory for the next run.

Open points, to be put to the human when A and B are built:

- Whether a routine may be set to run without asking, and what bounds that (a budget per
  run, a count per day).
- Whether one run may start while the last is still at its gate.
- Whether what a routine remembers should also be written somewhere the repository
  carries, so that it is not lost with the machine.
- Whether a routine is a kind of task on the page, as the human put it, or a kind of
  agent with tasks under it. The proposal above is the second.

## E. What the Desk is told

2026-11-29. A review of the Desk's standing text, its tools' descriptions and the [Salon]
lines, after SAL-TK-26 and SAL-TK-27 were each lost to something the Desk was not told. The
author listed eight gaps; the human: "I think all of these are worth addressing."

- [x] E1. `task_status` says why. It gives the reason a task escalated in full, each step's
  last account, each failed check's line, what was written outside a scope, each gate's
  decision, why a task was declined and why a merge waits. Each is cut at a stated length.
- [x] E2. The standing text says a task starts from the last commit and the Desk reads the
  files as they are, and that the Desk asks before resting a task on uncommitted work.
- [x] E3. With the repository's configuration read, the standing text gives the step's and
  the tool call's minutes, that a stopped step keeps nothing, and the checks with their
  commands. It tells the Desk to state no duration it has not read.
- [x] E4. `after:` and `main` are no longer offered: `propose_task` takes no `where`, and
  the text says a task that needs another's work is proposed once that work is merged.
  A proposal's `Where` is kept in the log and is always `alongside`. F1 of
  `SAL-PL-5-ideation-and-suggestions.md` replaces this when it is built.
- [x] E5. The standing text gives each workflow's steps, levels and loops, the levels'
  models, and says to take the least that does the work and to give a budget of 0 unless
  the user names one.
- [x] E6. The standing text says that files at the repository's root count, naming the
  solution file's kind. Not done: salon refusing a proposal whose description names a path
  outside the scope, since a description also names files to be read.
- [x] E7. The standing text says how large a task is: one step of a plan, finished and
  checked within a step's time.
- [x] E8. The Desk reads "the user" throughout, not "the person" in one place and "the
  user" in another.

**What SAL-TK-45 showed.** 2026-11-29. Its reviewer failed the plan three times and the
task stopped at the loop's limit. The Desk was told "Loop limit of 2 used up" and nothing
of what the reviewer found, and the plan itself was on the task's branch, where the Desk
cannot read. The human: "the Desk could not see the reviewer's findings. This is a gap in
the desk's ability to orchestrate."

- [x] E9. The report of an escalated task gives what the failed step last said, cut at 300
  characters, where that is not the reason itself, and names `task_status` for the rest.
  `task_status` gives a failed last attempt's words to `Desk.FindingsLimit`.
- [x] E10. `task_changes` gives the Desk what a task wrote: its diff, or one file whole as
  the task's last commit holds it. Only a plain file of that commit is read, by its exact
  path. Not done: a file that is not text is given as it decodes.
- [x] E11. The standing text says what the user may do with an escalated task (have it go
  on with a note, or decline), which step then runs and whose agent gets the note, that a
  failed check with nothing to send back to only runs again, that the Desk can do neither, and that it reads the findings and the work and recommends
  one, with the note written out.
- [x] E12. The human, 2026-11-29: "We should probably enable looking into earlier
  attempts". `task_status` given a step tells what every attempt of that step said, to
  `Desk.FindingsLimit`, with its failed checks and what a gate was told, the latest
  attempt first. A step's status is cut at `Desk.StatusLimit`, which leaves out the
  earliest attempts and says so. A task's status is cut at the same length from its end,
  and what the task was asked is cut at `Desk.DescriptionLimit` (8,000 of 120,000) so
  that ordinary text does not crowd out the steps; text of very many short lines grows by
  its margins and still can. Known: an attempt interrupted and run again shows twice
  under one number. The two limits were set after the last reading, which found the
  earlier ones (20,000 of 60,000) too close.

A first reading by another model found faults in E1, E3, E5, E6, E9, E10 and E11, since
mended: paths in a status were an agent's words neither made one line nor cut; only a
gate's last decision showed; a failed attempt's files were listed as changed; the levels
were said twice; the report said a `cannot_do` reason and a failed check twice; the changed
files the tool trusted were only those an agent's file tool named; and the text said a
retry runs the failed step, where after a failed review it runs the author.

Not built: the Desk itself asking for a retry with a note as something the user approves.

### The Desk's goal

Until 2026-11-29 the standing text gave the Desk a role, limits and procedures, and no
goal. The human, 2026-11-29, on a goal of getting the intended work merged at the least
cost: "while 1. sounds like a partial definition, the general goal of the Desk also to
orchestrate agents in an efficient and logical manner, to work through the plans and
iterate on the design and planning documentation, and to in general act in the best
interests of the project (even if it disagrees with the stated plans - i.e. a bad plan
should not be followed, but rather pushed back on)."

The author's readings, none of them the human's words:

- Pushing back means the Desk does not propose the work and says why and what it would do
  instead; the user then decides, and if they still want it the Desk proposes it, within
  its other rules (it still cannot propose where no workflow writes, or on unmerged work).
- Orchestrating is saying what is next, in what order and by which workflow, so that
  tasks neither wait on nor undo each other.
- Working through the plans is reading what bears on the question and taking the next
  work from them.
- Iterating on the documentation is done by proposing tasks, since the Desk writes
  nothing: a task that writes a plan where work has none, or mends one that is thin,
  wrong, unclear or out of date.
- Pushing back covers what the user asks in conversation as well as a stated plan.
- The cost to be kept least is counted in steps, in models and in the user's attention,
  and the work is to be done "soundly" rather than only merged.
- The plans and the design are read where salon keeps them, `docs/salon/plans/` and
  `docs/salon/design.md`. A repository that keeps plans elsewhere is not provided for,
  and concept tickets are not named.

- [x] E13. After two lines saying what it is, the standing text gives the Desk's goal, the
  good of the project, before anything it may do, and the four things it does toward it:
  orchestrate, work through the plans, develop the plans and the design (write what is
  missing, mend what is wrong), and push back on a plan or a request that is bad for the
  project. Two readings by another model found it done. The second found the goal's
  first sentence made the project's good the same as the user's intended work; the
  sentence was then changed to put the project first, and that last wording has not been
  read by another model.

## F. What the first sixty tasks showed

A review made 2026-11-29, at the human's word:

> Salon has now come up to completing almost 60 tasks. Certainly some blockers in that
> dogfooding process have been built and fixed, but let's do a top-level review of the
> process and see if there are any gaps we've missed - places where salon could have
> functioned better, which are not captured in any planning documentation for future
> execution.

And, while it was being made:

> Some parts regarding the testing may be improved by our replacement of git, though I
> don't think we really track those metrics (and we should, over time, so we can identify
> "this task increased the test command runtime by 2 minutes" or whatever).

What was read: the event logs of the 62 tasks that have one (2026-11-25 to SAL-TK-58), the
26 hand-written summaries with a Friction section, the Desk's conversation log, and every
plan and `design.md` for what they record as not done. The logs and the plans were read by
agents and their reports held against each other by the author. Only points 1 and 2 below
were then checked in the code. The rest is as the logs were read, and is not checked
further.

### In numbers

- 62 tasks: 45 approved and merged, 4 approved and not merged by salon, 1 rejected, 9 ended
  escalated, 3 unfinished. 28 went through with no loop, escalation or retry.
- The `check` step took 9.2 hours over 79 runs, against 9.5 hours for `implement`. The
  `test` check failed 21 of 73 times, `build` 1 of 79. Agents' own `test` calls took 8.1
  hours, and 90 of 279 failed.
- Tasks sat escalated for 32.6 hours and at gates for 20.9. Of the escalation waits read
  closely (to SAL-TK-25, about 22 hours), none was caused by the quality of the work.
- A passing check's median time went from 1.5 minutes on 2026-11-25 to 24.7 minutes on the
  28th, and nothing said so. After the tiers (`test_tiers_plan.md`) it is 0.6 minutes. These
  are times on a machine where tasks checked at once, so load is mixed in with suite size.
- The Desk has had one session for 57 turns: 57 million input tokens, 48 million of them
  cached. Its latest turn read 3.7 million.

### Recorded elsewhere, and where the time went

Not new. Listed so that the cost is beside the plan that answers it.

| What | Seen | Where it is recorded |
|---|---|---|
| A check fails on a test that is not the task's | 16 of about 19 failed checks from SAL-TK-1 on | `checks_that_fail_unfairly_plan.md`, proposals A and B, which have no steps |
| A task is started without the work it builds on | SAL-TK-24, 25, 26, 27, 28 | `SAL-PL-5-ideation-and-suggestions.md`, F1, not begun; open point 12 |
| A failed or stopped step keeps nothing | SAL-TK-18 and 26, each done again whole | `checks_that_fail_unfairly_plan.md`, proposal I, no steps |
| A call the agent gave up on runs on and holds the next | 11 tasks to SAL-TK-25 | the same plan, proposal D, no steps |
| The Desk hears of a finished task only when spoken to | the user asking "what is next?" after each batch | section B here; Open points, "News that is urgent" |
| The Desk's session is never compressed | the last figure above | Known limits here, without the cost |
| No workflow writes `Salon.slnx` or `CLAUDE.md` | SAL-TK-27, 45 | `SAL-PL-5-ideation-and-suggestions.md`; `done/desk_notes_plan.md`, incident 4 |

### Found by the review and recorded nowhere before

1. **The reviewer is not given the author's account.** The `review` step of `reviewed` and
   of `docs` has no `inputs`, so its prompt carries the task and the diff alone; only the
   library's `confirm` step is told "The author's account is below". Reviewers failed work
   for saying nothing where the author had said it: SAL-TK-27 ("Leaving the item undone
   without a word is not acceptable"), SAL-TK-36, and SAL-TK-1, 2 and 3 before them.
   Checked in `PromptBuilder.Build` and `Templates/reviewed.json`.
2. **An author run again is not given what it said before.** `PromptBuilder.SentBack` gives
   it why it was sent back, not its own last result. After a check that failed unfairly the
   author changes nothing and writes a thinner account, and that is the one the summary and
   the gate carry: "I did not re-read it, so I can't say which of the requested features it
   has" (SAL-TK-46). Seen in SAL-TK-8, 12, 14, 17, 44, 46 and 56. Checked in `PromptBuilder`.
3. **What a passing review found goes nowhere.** Five tasks on 2026-11-29 passed with
   defects their reviewer called minor (SAL-TK-34, 35, 36, 52, 55; in SAL-TK-36 "Possible
   crash when called from several threads"). They are in the step's result and in no event,
   list or later task.
4. **The gate is not a reading of the work.** Of 49 decisions at a gate, 48 approved with no
   reason given, many within seconds of the gate opening (SAL-TK-19 after 3 seconds) and
   several together. The author's reading: the gate is where the user is asked, and the
   review is what is trusted. Nothing says which work needs the user's eye and which does
   not, so every task waits the same.
5. **Nothing is measured from one task to the next.** How long a check or a test project
   takes, which tests fail and then pass, and what a kind of task costs are all in the logs
   and are read by nothing. The process tier is run by no task, so its time is recorded
   nowhere.
6. **Documentation tasks cost more than code tasks.** On 2026-11-29 ten `docs` tasks used
   20.0 million input tokens, about 2.0 million each, against 1.6 million for each of 23
   code tasks. Each review reads everything again: four reviews were about 2.4 of
   SAL-TK-55's 3.6 million, the last of them for a mend made in 18 seconds. Six tasks did
   nothing but make a plan agree with the code or tick its steps (SAL-TK-28, 29, 32, 51, 52,
   57), at 1.3 to 2.5 million each where they ran.
7. **A step that is stopped or begun again reports no usage.** SAL-TK-26 shows 0 tokens for
   a 30-minute step, and the first runs of `implement` in SAL-TK-7 and 8, lost to a restart,
   have no usage event. A limit counts what is reported.
8. **Three things that are built are not in use here, for one reason.**
   `docs/salon/salon.json` names no report reader (`command_reports_plan.md` D1), no
   `claims` (`done/resource_queue_plan.md` E2) and no `limit` (`done/budget_plan.md` E1). Each is a
   step of its own plan. That all three wait on one file only the user may write is said in
   none of them. Meanwhile a summary says "`test` exited 1" and names no test, and nothing
   keeps two builds apart.
9. **The tests that fail unfairly now are not named.** Six of 32 checks on 2026-11-29
   failed on a first-tier UI test that timed out waiting and that the task had not
   touched: `PlaneModuleTests.Disposing_the_plane_stops_the_module` (three times),
   `PlaneModuleTests.The_module_is_imported_once_whatever_happens_to_the_plane_afterwards`,
   `HomePageTests.It_does_not_lead_anywhere_until_it_has_read_the_choice`,
   `OneChatBarTests.A_send_that_fails_in_the_host_frees_the_bar_for_another` and
   `FolderPickerTests.While_a_listing_is_awaited_nothing_more_is_asked_or_sent`. Two of the
   six failed with no other task building or testing. `test_tiers_plan.md` counts the UI
   tests as in memory and quick.
10. **Rules that always hold are written into each brief.** The 33 briefs of 2026-11-29 run
    from 3,000 to 9,600 characters, and each says again what the step may write, not to tick
    steps and, from SAL-TK-30, how long a call may take. `done/desk_notes_plan.md` would have the
    Desk remember them; it does not ask whether the step's own prompt should say them.
    Four authors reported that the brief's account of the code was wrong (SAL-TK-45, 52, 54,
    55).
11. **Small things.**
    - A new test file failed its first build on an xUnit analyzer rule in four tasks
      (SAL-TK-27, 30, 34, 44); no agent is told the rules are errors here.
    - `report`, given a test's name, was refused with "No build or test call has been made
      in this attempt that has a report" after six such calls (SAL-TK-48).
    - A warning the provider wrote to its error stream is kept as a step's result
      (SAL-TK-26).
    - A driver that dies leaves no event: SAL-TK-14 shows 37 minutes of nothing between two
      steps, and only `driver.out` says why.
    - The summary of a declined task, and `catalogue.json`, are committed by hand.

### Steps

None is begun. R1 and R2 come first: each is a change to what a prompt carries, and each
bears on every review loop.

- [ ] R1. The `review` step of `reviewed` and of `docs`, and of any assembled workflow, is
  given the result of each step it verifies. A test builds the reviewer's prompt and finds
  the author's last result in it. Taken into step 9 of `standing_texts_plan.md`.
- [ ] R2. An author step that is run again is given its own last result beside why it was
  sent back, and is told that its account is to stand whole and not only say what changed.
  A test builds the prompt of a second attempt and finds the first attempt's result in it.
  Taken into step 10 of `standing_texts_plan.md`.
- [ ] R3. What a passing review found is kept as something that can be listed: an event,
  with the task and the step. The Desk's `task_status` gives it. To settle first, with the
  user: whether such findings also show at the gate.
  Taken up whole by SAL-PL-15, which reads them from `StepFinished` and adds no event.
- [ ] R4. To settle with the user, as a juncture: what the gate is for now that most
  approvals are given unread, and which work may be merged on its review alone. No code
  until then. Juncture 1's "a size under which a task may start unasked" is the same
  question at the other end of a task.
- [ ] R5. Salon keeps how long each check took and, where a report reader names them, each
  test project, for every task, in the machine's data folder. The task's page and the Desk's
  `task_status` say when a task's check took longer than the checks before it by more than a
  margin. To settle first: whether the time is measured again alone on the merged commit, so
  that load is not counted.
- [ ] R6. The same store keeps each test that failed a check and passed the next one with
  no change to the files between. `/usage` or a page of its own lists them with how often.
  Taken up by SAL-PL-15, worked out from the logs and not kept in a store.
- [ ] R7. Usage of a step that was stopped, timed out or begun again is recorded, or the
  log says that it is not known. A test stops a step of the made-up provider part way and
  finds one or the other.
- [ ] R8. (human) `docs/salon/salon.json` is given a report reader, `claims` and a `limit`,
  in one sitting. This is D1 of `command_reports_plan.md`, E2 of `done/resource_queue_plan.md`
  and E1 of `done/budget_plan.md`; each is ticked there.
- [ ] R9. Each test named in point 9 no longer fails under load, or is marked `process`.
  Why each one waits, and on what, is found first and written here.

  Looked at on 2026-12-13. Four of the five tests of point 9 still exist, all in
  `Salon.UI.Tests`. `OneChatBarTests` (in `OneChatTests.cs`) has no test named
  `A_send_that_fails_in_the_host_frees_the_bar_for_another` now.

  What each waits on, read from the code. Each waits with bUnit's `WaitForAssertion` or the
  like, and none gives its own time limit.
  - `PlaneModuleTests.Disposing_the_plane_stops_the_module` and
    `.The_module_is_imported_once_whatever_happens_to_the_plane_afterwards`: the test ends
    the fake script's held import of `plane.js`. `Plane` then starts the module and draws
    again, and the test waits for a mark to be there.
  - `HomePageTests.It_does_not_lead_anywhere_until_it_has_read_the_choice`: the test releases
    the fake script's held reading of the stored skin. `HomePage` then navigates, and the
    test waits to be led to the list. Nothing is drawn again: `HomePage` navigates from
    `OnAfterRenderAsync` and asks for no redraw. So the wait checks once, when its turn on
    the renderer's dispatcher comes. Seen: with the release put off by half a second, in a
    change that was not kept, the wait failed at its limit after that one check.
  - `FolderPickerTests.While_a_listing_is_awaited_nothing_more_is_asked_or_sent`: three
    waits. The first, in the `Open` helper, is for the dialog to ask for its first listing.
    The second is for that listing to enable the button. The third follows the release of a
    held listing, and is for the box to show the folder.

  Why they timed out (inferred: no failing run was seen). bUnit gave a wait one second. On a
  loaded machine, with the thread pool busy with other tests, what a wait needs could take
  longer to be scheduled: a redraw, or for `HomePageTests` the wait's one check. A longer
  limit helps that check only where the dispatcher is late to run it. A check that came
  before the navigation would fail under any limit; it is inferred that none does, since the
  release queues its work on the dispatcher ahead of the check. Which of the three waits of
  the folder test ran out is not known. `ThreadPoolSetup.cs` now gives every wait of
  `Salon.UI.Tests` 10 seconds and raises the pool's minimum of threads.

  What the runs showed (seen). `Salon.UI.Tests` was run whole five times, one after another:
  each time 2917 passed, none failed and none was skipped, in 56 to 59 seconds. Nothing was
  mended and no test was marked. The load on the machine was not measured or forced, so this
  does not show that the four cannot fail under a heavier one. That the 10 seconds and the
  threads are what settled them is inferred.
- [ ] R10. A `docs` review after a send-back is given what changed since the review before
  it and that review's findings, and is asked first whether each is mended. To settle
  first: whether it still reads the whole once more before it passes. Bears on point 6.
- [ ] R11. What a step may write, how long the step and one call may take, and that the
  build treats analyzer warnings as errors are said by the step's prompt, from the workflow
  and `salon.json`, and the Desk's standing text tells it not to say them again in a brief.
  Taken into step 6 of `standing_texts_plan.md`.
- [ ] R12. The small things of point 11, each with a test: `report` given a test's name
  answers from the latest call that has a report; a provider's error stream is not a step's
  result; a driver that ends without finishing leaves an event the next one writes on
  resuming; salon commits a declined task's summary.

Not given a step: point 6's tasks that only tick plans, which proposal C of
`SAL-PL-5-ideation-and-suggestions.md` (tasks tied to plan steps) answers. The Desk's
session is section G.

## G. The Desk's session is compressed

Written 2026-11-29, before R1 to R12 are put to the Desk.

Read that day, from Claude Code's own transcript of the session and the Desk's log: the
Desk's one session held about 635,000 tokens after 57 turns and had never been compressed.
Each model call reads all of it, so a turn took 1.2 to 3.7 million input tokens, mostly
cached, which is about what a whole task takes. The last twenty turns each added about
15,000 tokens.

Read in the code that day:

- `DeskRoom` did not pass `compressAt` from `salon.json`, so that setting reached a task's
  steps and never the Desk. The Desk would be compressed only when Claude Code chose, at
  the window's limit.
- The standing text is given in a session's first message, and a compression did not have
  it given again. After one, the Desk would hold of its instructions what the summary kept.
- Of the checklist in `done/desk_notes_plan.md`, the standing text already said all but what
  makes two tasks independent (a shared guarding test), not forbidding a change to a test
  that cannot be avoided, and naming which task loosens a test that holds only for now.

The user, 2026-11-29, on mending this by hand before going on through the Desk: "Let's do
it".

- [x] G1. `DeskRoom` gives its conversation the repository's `compressAt`, and none where
  the repository sets none.
- [x] G2. A session compressed since its last turn began is given the standing text again,
  whole, at its next turn, under a [Salon] line saying its memory was shortened and that
  the text has not changed; the turn after is not. Where the text has also changed it is
  given once, as changed. `ConversationState.Shortened` holds it.
- [x] G3. The standing text says when two tasks are independent, that a brief must not
  forbid changing a test the task cannot avoid changing, and that a test asked for only
  for now names the task that loosens it.
- [ ] G4. (human) `salon.json` sets `compressAt`, the build is installed, and the Desk's
  next turn is read: that the log holds the compression and the turn after begins with the
  standing text. `compressAt` is one setting for the Desk and for every task's steps, so a
  size is chosen that a step seldom reaches. Then the Desk is asked to hand over, and the
  turn after is read: that it begins a new session with the note.
- [x] G5. The Desk may ask for its session to be shortened: steps G5a to G5d below, after
  the juncture on its form.

### The Desk asking for its own compression

The user, 2026-11-29: "We also have a concept that seems to work of the agent itself
suggesting good places to compress - we can see that in this conversation so it seems to
work. In claude code, the agent cannot trigger its own compression, but here we could
consider allowing such a move?"

The author's reading: a size is a poor boundary, since it is reached in the middle of
work; the Desk knows when a piece of work has closed (a task merged, a plan step done),
and salon does not. This is also the "boundary salon chooses" of section A and of
`manual/architecture.md`, "A compressed session", chosen by the agent salon runs. Two forms, the author's:

1. **The harness compresses, on the Desk's say.** A tool marks the turn; when the turn
   ends, salon asks the provider to compress. The adapter contract (`manual/architecture.md`, "Providers") was designed with such a
   request and no adapter builds it. In Claude Code it would be its compress command sent
   as a turn; salon starts Claude Code with such commands off, and whether the command
   works in a turn without a person was not tried. The summary is the harness's, and salon
   neither sees nor keeps it.
2. **The Desk hands over to itself.** A tool takes what the Desk wants kept, in its own
   words. Salon keeps that in its log, and the next turn begins a new session: the standing
   text, the note, and the end of what was said. No provider needs to compress anything,
   the note can be read on the page, and it is the first piece of `done/desk_notes_plan.md`.
   What the Desk leaves out of the note is gone from its memory, though never from the log.

The author would build the second, and with it have salon tell the Desk how large its
session is once it passes a size, so that it knows when to look for a boundary.

The user, 2026-11-29: "I think this should perhaps be another tool right that is granted
to an agent - short implementers shouldn't need it, but long running specialists do. Let's
go with your suggestions otherwise."

The author's reading: the second form, as a tool that an agent has only where it is
granted. Today the only long-running agent is the Desk, so the grant is the Desk's list of
tools, and a task's step is refused it as it is refused the Desk's other tools. A
Specialist, when there is one, is granted it the same way. Steps:

- [x] G5a. `hand_over` is one of the Desk's tools. It takes a note, refuses an empty one,
  one over `Desk.HandoverLimit` and one given outside a turn, and writes a `handedOver` event with the turn. A
  step's agent is not offered it.
- [x] G5b. When the turn it was called in ends well, the session ends: the next turn
  begins a new one, told the standing text, the note under a heading of its own, and the
  end of what was said. A turn that fails hands nothing over. The last note is given to
  every session begun after it, a lost one's successor too, until another replaces it.
- [x] G5c. A provider says how many tokens the session held at its last model call, where
  it can; Claude Code's adapter reads it from the stream. It is kept with the turn's usage.
- [x] G5d. Once that passes a size (half of `compressAt`, and at most 100,000), each turn
  of the Desk is told the size and that `hand_over` is the way to shorten it, at a point
  where the work in hand has closed. The standing text says what the tool is for and what
  a note should hold.

Not in these steps: the note shown on the page, and a command by which the user has the
Desk hand over.

G5a to G5d were read twice by a second model on 2026-11-29. The first reading found them
to hold in the code and found six defects, among them a test that would have failed, two
that proved nothing, a size told as zero, and a size from before a compression told after
it. The second reading found the six mended. Known limits of G5a to G5d:

- The Desk is told "Kept", and may tell the user it has handed over, in a turn that then
  fails. Nothing is then handed over and the note is not kept. If that turn failed because
  the session was lost, the new session's recap may hold the Desk's own claim.
- The line that tells the Desk its size is in no log and on no page, and neither a
  hand-over nor its note is shown on the page.
- The size is what the turn before last read at its last model call. A turn that is
  compressed after that leaves the size unknown, and the Desk is told nothing until a
  later turn gives one.
- The size told from is half of `compressAt` as `salon.json` gives it. Claude Code
  compresses at no less than 100,000 whatever is set, which the engine does not know.
- The last note is given to every later session however long ago it was written.
- Proposals still open are kept by salon, and the new session knows of them only by the
  note and the end of the conversation.
- The fake provider gives no session size, so no mock scene shows the Desk being told it.
- A build older than this one cannot read a conversation's log once it holds a
  `handedOver` line, as with any new kind of event.

G1 to G3 were read by a second model on 2026-11-29, which found them to hold and found
the second limit below. Known limits of G1 to G3:

- The turn in which a compression happens is not given the standing text again; the turn
  after is. What is left of that turn, a proposal it makes too, is done on what the
  summary kept.
- The standing text is given again only where the provider says it compressed: for Claude
  Code, a `compact_boundary` line in its stream. One that compresses without saying so
  gets nothing again, and nothing shows it.
- If the turn after a compression fails before the model reads it, the standing text is
  not given a second time. The same was already so for a standing text that changed.
- `--autocompact` is in the help of Claude Code 2.1.332 on this machine. That a session of
  635,000 tokens resumed with a smaller size is compressed at once, and to what size, is
  not known until G4.

## H. The Desk sees the state of source control

Written 2026-11-29, from the Desk's first turn after it handed over.

Read in the Desk's log that day. The hand-over worked: turn 58 was given 639,194 tokens,
Claude Code compressed it on the way in (not asked for), the Desk then called `hand_over`
with a note of 1,853 characters, and turn 59 began a new session that read 16,249 tokens at
its last model call. A turn had been taking 1.2 to 3.7 million input tokens; turn 59 took
32,057. The note was written after the compression, so from Claude Code's summary and not
from the session whole: the first known limit of G1 to G3, met at once.

In turn 59 the Desk asked the user: "Is everything committed, including the merged work?
Tasks start from the last commit." A merge is a commit, so merged work is always committed.
The standing text tells the Desk that it "cannot tell which files those are" and to ask,
and it has no tool that would tell it.

The user, 2026-11-29: "the Desk must be able to see and understand the state of source
control".

Read in the code: `IRepository` gives `Head`, `CheckedOutBranch`, `Describe`, `UnderWay`,
`IsAncestor` and `HasUncommittedChanges`, the last as yes or no only. Which files of the
main checkout are not committed is given by nothing; `ChangedPaths` is for a task's
working copy.

- [x] H1. The source control contract lists the main checkout's uncommitted paths (changed,
  deleted, new; ignored files left out), in the git implementation and the simulation, with
  the contract's suite covering both.
  Read 2026-11-29, not run: `IRepository.UncommittedPaths` (`ISourceControl.cs:121`);
  `GitSourceControl.UncommittedPaths` (`git status --porcelain=v1 -z --untracked-files=all
  --no-renames`, so a rename is two paths, sorted ordinally); `SimulatedRepository.UncommittedPaths`
  (the main root against the head's tree). `SourceControlContractTests` has nine
  `UncommittedPaths_*` tests (clean, changed, deleted, a new folder's files, rename, ignored
  left out, sorted, agrees with `HasUncommittedChanges`, empty after a commit), and both
  `GitSourceControlTests` and `SimulatedSourceControlTests` inherit it.
- [ ] H2. A Desk tool, `repository_state`, tells it: the branch checked out; the last
  commit by its short hash, its subject and when it was made; what the checkout is in the
  middle of, if anything; and the uncommitted paths, cut at a limit with the count of the
  rest. It runs no command of the Desk's choosing and changes nothing.
  Not ticked: built but for one thing. Read: `Desk.RepositoryState`, `Desk.RepositoryStateText`
  (branch or "HEAD is detached", short hash of 12 and subject, what is under way, paths cut at
  `Desk.PathsLimit` = 50 with "and N more"), `DeskRoom.DeskTools.State`, `McpToolServer.RepositoryState`
  (no parameters, "Refused from anything else"), and `DeskRepositoryStateToolTests` (clean folder,
  listed files, the limit, detached and under way, a source control failure refused, a step's
  tools refuse it, arguments refused, the call logged and nothing changed). **Missing: when the
  last commit was made.** `CommitInfo` is `(Parents, Author, Subject)` and has no time, so the
  text gives none.
- [x] H3. `list_tasks` and `task_status` say of a merged task that its work is in the last
  commit, or that it is not (a merge made and then undone by hand).
  Read: `DeskRoom.DeskTools.LastCommitChecker` (for an approved, finished, merged task whose
  merge has a commit: `IsAncestor(commit, head)`; "unknown" where source control fails),
  `Desk.Line`, `Desk.Status` and `Desk.LastCommitCheck` wording. Tests: `DeskMergedInLastCommitTests`
  (in; a merge moved off the branch says "NOT in the last commit"; a failing source control says
  it could not be checked and not "NOT"; a task not merged asks source control nothing). The
  tests use the simulation, not git.
- [x] H4. The standing text says what a commit, a merge and the working folder are to a
  task: a task starts from the last commit; a merged task's work is in it; only what
  `repository_state` lists as uncommitted is missing for a task. It tells the Desk to look
  before it proposes work that rests on recent changes, and to ask the user only to commit
  what it names. The words "you cannot tell which files those are" go.
  Read: the "How a task runs" lines of `Desk.Standing` (`Desk.cs`), and the tool line for
  `repository_state`. Test: `DeskTests.The_standing_says_where_a_task_starts_from_and_what_it_cannot_build_on`
  asserts each sentence and that "cannot tell which files those are" is gone, and the list of
  tools names `repository_state`.
- [ ] H5. (human, spends tokens) A real Desk turn is read: asked what is next with
  uncommitted work in the folder, it names the files and does not ask whether merged work
  is committed.

Juncture, 2026-11-29: who builds H1 to H4. The author put two ways: through the Desk, as
`reviewed` tasks, which the author would choose; or by hand outside salon. The user: "Yes,
let's write it into the plan". The author's reading: through the Desk, taken from this
section.

For the Desk, when it proposes them:

- H1 is a task of its own and comes first: it changes `src/Salon.SourceControl.*` and the
  contract's suite, and H2 cannot be built until it is merged.
- H2, H3 and H4 change `Desk.cs`, `DeskRoom.cs` and `McpToolServer.cs`, and so do N2 and N3
  of `done/desk_notes_plan.md`. Tasks on those files are proposed one at a time, each after the
  one before is merged. H2 to H4 come before N2: until they are built the Desk asks the
  user what it could see for itself. (Out of date: N2 was built first.)
- Tests that list the Desk's tools by name must gain the new one: `DeskTests`,
  `DeskGateTests`, `DeskRoomTests` and the tool server's `ServerTests`. The last three are
  in the process tier, which a task's `test` check does not run, so the brief names them
  and says to run them by selection.

Open, for the user:

- (a) Whether the Desk should also read a file as the last commit holds it, where the
  working folder differs. `task_changes` already does this for a task's branch. The author
  would leave it out until a turn shows the need.
- (b) Whether the Desk is told what is ahead of or behind a remote. The author would leave
  it out: a task starts from the local commit, and pushing is the user's.

## C. Using it

- [ ] C1. (human) One real change to salon is asked of the Desk, started by it, watched and
  steered on the page, and merged, with the friction written down.
- [ ] C2. `CLAUDE.md`'s "Process" says which work goes through salon from then on. Taken up by SAL-PL-25.

## Decisions by the author

Open to being overruled:

- A conversation is a second ability of a provider, not a kind of step: a step has a
  worktree, a write scope and a result that is judged, and a conversation has none of them.
- Salon mints the session's id and keeps its own log; the harness's stored session is
  treated as a cache.
- A Desk's turn is a process of its own, so that the server still runs no agent.
- The Desk's conversation is kept on the machine, not in the repository.

## Junctures

1. **May the Desk start tasks by itself?** A task spends tokens. Either every `start_task`
   is put to the human as choices and starts only when they pick it, or the Desk may start
   within a budget the human sets for it. The author's proposal: confirm each one at
   first.

   Answered 2026-11-26, the human: "I think in general, where possible, when an agent is
   about to create some large chunk of work (like the Desk creating and starting a new
   Task), a preview of said proposal should need approval from the user. Small spends are
   totally fine, it's just these larger pieces that should be approved. So casual
   conversation with the Desk shouldn't require approval - it's more the dispatching of
   the large groups of work."

   So: talking with the Desk, and what the Desk reads and looks up to answer, needs no
   approval. Dispatching a task does, by a preview the human approves. The author reads
   every task as a large piece of work for now, since the smallest real one so far cost
   some 86,000 tokens; a size under which a task may start unasked is a setting to add
   when there is a task small enough to want it. The rule is general and is written into
   `design.md` (the Desk, now `manual/server.md`, "The Desk"): it will hold for swarms and spawned work too.
2. **Should the Desk be woken by its tasks?** Waking it when a task reaches a gate,
   escalates or finishes lets it report and propose the next thing unasked, and costs a
   model call each time. The author's proposal: not at first; a digest at its next turn.

   Answered 2026-11-26, the human: "I think this question is best left to the gate
   definition itself, and to the natural escalation chain that arises."

   The author's reading, to be corrected if wrong: there is no rule of its own for waking
   the Desk. A gate says in its definition who it goes to, and that may be the Desk; an
   escalation goes up to whoever dispatched the work, and that is the Desk for work it
   proposed. The Desk gets a turn exactly when one of those reaches it. This asks two
   things of the engine that it does not have: a gate that can name who decides it, where
   today every gate is the human's, and a task that knows who dispatched it. What the Desk
   may do with an escalation without asking is bounded by the first answer: a small spend
   it may make, a large one it puts to the human.

   Added by the human, 2026-11-26: "But yes, the Desk should receive short and succinct
   summaries from child tasks". Taken as: the summaries always arrive, whatever does or
   does not wake the Desk.

   And: "When they complete, or break, that is". So a summary is sent at those two
   moments and not at a gate along the way.
3. **Is "the Desk" the agent, with the registrar renamed?** Section 16 left this open.
   The author's proposal: yes.

   Answered 2026-11-26, the human: "Yes, the Desk is the agent; rename the registrar."
   And of its name: "We might consider "Library" for this". `design.md` then
   called that function the Library throughout; what is left of it is in
   `research_notes/salon unbuilt/catalogue.md`.

   Then, the human: "Perhaps "Archive" is a less ambigious name for this." The author
   pointed out that "archive" already means a task archived out of view and the engine's
   `TaskArchive`, and offered Registry or Catalogue. The human: "Yeah Catalogue is perhaps
   the best choice then." It is the Catalogue.

## Open points

- **Merging back.** A task that ran alongside others ends as a branch. Today the human
  merges it. Whether salon merges approved work itself, and what happens when a second
  task's branch no longer merges cleanly because the first went in, wants a plan of its
  own; the Desk's preview is where its answer would be shown.
  - 2026-11-27, the human, on asking for the first Desk-dispatched branch
    (`salon/20261126-1946-reviewed`) to be merged by hand: "consider in future that merging
    back should be part of the workflow." So it is to be planned, not left to the human
    after the fact. That branch merged cleanly a day and twelve commits later, as 40591a7.
  - Still to settle in that plan: invariant 6 of the old design, since cut, said "Humans merge". A merge
    step that runs only after the human approves at the last gate keeps the decision
    theirs and takes the mechanics off them; anything looser changes the invariant.
- **Budgets that bind.** 2026-11-27, the human, of task SAL-TK-1's first step on Sonnet:
  "used 3 million tokens... that seems high. And no token limit was enforced here."
  What its log shows, and what the code does:
  - The step reported 2,995,202 input tokens, of which 2,856,387 were read from the
    provider's cache, and 34,528 output, over 27 minutes. The figure is the sum over every
    turn of the whole context re-read; new input was about 139,000.
  - No limit was set: `salon.json` says `"budget": 0`, which means none, and the Desk's
    proposal showed that as "Budget: Default".
  - A limit would not have stopped it either. The budget is looked at only before a step
    that runs on a provider starts (`Planner.OverBudget`), and usage is reported once, when
    the step ends.
  - `TokensUsed` adds cached input at full weight, so it overstates cost about fivefold
    here, and one long step and one expensive step look alike.
  To settle: a default that is not "none"; a limit on a single step, enforced while it runs
  (the provider's stream gives usage per turn); what cached input counts for; and the page
  saying "no limit" where there is none.
- **Running in the main tree**, as `research_notes/salon unbuilt/triage.md` leaves it.
- **News that is urgent, and news that is settled.** Raised 2026-11-29 from
  `research_notes/Multi agent coding orchestrator lessons/orchestrator_inc_agent_orchestrator.md`.
  Orchestrator.inc sends its conductor "stuck" and "needs input" at once. It holds "done"
  for up to 5 minutes while the project's other workers finish, then sends one message
  15 seconds after the last of them. It holds any delivery while the human has an unsent
  message in the composer. Salon already does the first half: a finished task gives no
  turn, and its summary waits for the next one (B). Two parts are left, the author's
  proposal and open to the human:
  - Escalations that arrive within a few seconds of each other share one turn, as AO
    gathers its reports. Those already due when a turn begins share it today
    (`DeskRoom.ReportTasks`). One that comes while the Desk is free is given a turn at once,
    before the next one can join it (`DeskFeed`). A swarm that a broken test fails all at once would then cost one
    turn, not one for each task.
  - A turn salon gives by itself waits while the user is writing in the bar, so that the
    reply to what they are writing is not overtaken by the Desk's reply to an escalation.
- **Small things found in other projects' code**, 2026-11-29, each the author's and open to
  the human. They come from the notes in `research_notes/Multi agent coding orchestrator
  lessons/` named after each:
  - A task rejected at a gate ends `salon task` with 0, as an approved one does
    (`Program.cs`, the switch at the end of the run). OpenHands reports success however a
    run ends, and a script that wraps it cannot tell. A rejected task should exit with a
    code of its own. (`openhands.md`.)
  - The log keeps a tool call's raw output (`ToolCallFinished`, `StepTools.cs` about L252),
    not the text the agent was given (about L261). If a report reader changes, what an agent
    was shown cannot be rebuilt from the log. SWE-agent records each step's whole prompt.
    Keeping the returned text beside the output fixes it. (`swe_agent.md`.)
  - Each limit message a tool returns should name the next move: a cut log points to
    `report`, a timed-out run to `test` with a selection. SWE-agent's messages all do.
    (`swe_agent.md`.)
  - A gate holds no process. vibe-kanban keeps a live `claude` waiting at an approval for
    up to ten hours, in memory only, and loses it on a restart. Salon's gate ends the
    driver and resumes on a decision. The planned `ask` and `choose` should keep to that.
    (`vibe_kanban.md`.)
  - A Desk tool that changes a repository's settings goes through a gate. vibe-kanban's
    MCP server lets any agent rewrite the setup scripts that every later workspace runs.
    (`vibe_kanban.md`.)

## Known limits

- "Not answered yet" waits fifteen seconds after the person's newest line, so someone who
  keeps writing does not see it, and it may show for a moment between two of a Desk's
  turns.

- A Desk whose last turn failed looks, in the list and on the plane, like one that is idle;
  the failure is told in its conversation.
- A message over thirty thousand characters is drawn as plain text, not as Markdown.
- What a link in an agent's message says and where it leads may differ, and the page does
  not show the address beside it.
- Markdown is drawn in conversations and in a proposal's justification, and not in
  threads, choices or a step's output.

- A proposal's name is the proposal's. The task is named by its own first agent when it
  starts, which may choose another.
- Something said to a Desk while its turn is failing, or after it has taken eight turns in
  one go, is not answered until the person speaks again.
- A Desk's whole conversation is read twice a second by the page's server: some 40 ms for
  a log of twenty thousand events.
- `driver.out` in a Desk's folder grows without limit.

- Two tasks approved in the same minute for the same workflow are given the same id by
  the engine, and the second start is refused. This is older than the Desk and is the
  engine's to mend.
- The recap a new session is given may be a few characters over its limit, and its cut
  may fall inside a character that is written as a pair.

- Salon chooses no boundary to compress at. The Desk may choose one and hand over to a new
  session (section G); short of that a conversation is compressed when it reaches the size
  set for it, and the log records that as not asked for.
- The agent's file tools start in the conversation's own folder, where it could read its
  own log; it is told where the repository is.

- A lost session is known by what Claude Code 2.1 prints for one ("No conversation found
  with session ID", in the `errors` of its result line; seen on this machine by resuming an
  id that did not exist, which reaches no model). A later version that says it otherwise
  would leave a conversation failing every turn until the adapter is taught the new words.
- An agent that is told a message twice after a cut-off turn may still answer it twice.
- An icon is judged by its Unicode category, not against the list of emoji, so a few signs
  that are not emoji pass and a few emoji that are letters or dashes do not.
- A conversation's whole log is read for every line appended to it.
