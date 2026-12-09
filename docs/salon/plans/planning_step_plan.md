# A planning step that asks

Status: opened 2026-11-28. Question 1 is answered and its reading confirmed, 2026-11-29;
question 2 rests on the rule already decided for the Desk. Read cold twice by Opus, at
282a024 with this plan uncommitted. The first read gave 28 findings, five high, all about
a step that outlives its driver. The second, of the mended plan, gave 13, two high: the
state could not tell a reply that waits from one already used, nor a turn that ended from
one that was killed. Both sets are folded in. The mends to the second have not been read.
Nothing is built.

## Why

A plan's open questions have no one to answer them when the plan is written. Seen on
2026-11-28 in `resource_queue_plan.md`:

- The plan was written by SAL-TK-11, a `docs` task. Its author could ask no one, so it
  wrote eleven open points, each with a lean, and finished after three attempts.
- Six of the eleven, (a), (b), (d), (i), (j) and (k), were later marked "Settled in the
  built code" by another docs task, SAL-TK-18, from what the implementing task had chosen.
  The user was not asked. (b) says of itself that it stays open to the user.
- Three more, (e), (f) and (g), block section C. The Desk put all three to the user in one
  message, each with a lean, ending "Tell me whether to go with my leans". The user's next
  message was about something else. They are still open, and section C still waits. (c)
  and (h) are open and block nothing yet.

This is "open questions arrive as a block" of `design.md` section 14, now done by salon.

## Decided

- The user, 2026-11-28: "The planning step would optimally ask and discuss each open
  question one-by-one in the chat with the user, and once that clarification was complete,
  finish writing the plan doc."
- The discussion is in the task, not with the Desk. The user, 2026-11-28: "our goal with
  the Desk is to keep it the very top-level orchestrator for its scope. It should know
  roughly what is happening, and what has happened, but any getting into the weeds of
  details should be moved to a tighter scoped agent if at all possible."

## What the code shows

Read 2026-11-28 at 282a024, and checked there by the cold read.

- **A step runs once and is forgotten.** `ClaudeCommand.Arguments` gives a step
  `--no-session-persistence`. Only a conversation's turn is begun with `--session-id` and
  continued with `--resume` (`ClaudeCommand.TurnArguments`). `StepRequest` has no session.
  Both providers already say they have `Resume`, and a lost session is already known
  (`AgentSessionLost`, `ClaudeStream`).
- **A step's worktree does not outlive its driver.** `Driver.RunStepAsync` adds a worktree
  for each attempt at a path with a random part, under the temp folder, and removes it and
  its scratch folder in `finally`. Nothing records the path. Every way into the driver
  that drives the task on (`StartAsync`, `ResumeAsync`, `DecideAsync`, `ActAsync`) first
  removes every worktree of the task (`RemoveWorktreesUnder`). Claude Code keeps a session by the folder it is run
  in, and a step is run in its worktree.
- **An interrupted step is begun again from nothing.** For a step in progress `Planner.Next`
  gives `RunStep` with the attempt's base commit; the driver rewinds the branch, appends a
  new `StepStarted` and adds a new worktree. There is no action that continues an attempt,
  and the limit is looked at only before a `RunStep` (`LoopAsync`). A step has no event for
  a turn: `TurnStarted` and `TurnFinished` are a conversation's. An agent's last words
  reach the log only as `StepFinished.Result`.
- **The planner waits in two ways.** `WaitForGate` when the outcome is `AwaitingGate`, and
  `WaitForHuman` when the task escalated or stopped for budget. A wait leaves no agent
  running. The page also counts a held merge as waiting on the user. A task whose outcome
  is `Running` with no driver is shown as stalled (`WorldView`, `TaskDetail.razor`), and
  an outcome `WorldView` does not know is shown as escalated.
- **What a step's agent can say about whether its work can be done is `cannot_do`.** It
  sets `StepTools.Cannot` and answers "Stop now"; the driver acts on it only when the
  provider has ended. Nothing in salon ends an agent's turn. There is no `ask` or `choose`
  in the engine, for a step or for the Desk (`Desk.Tools` has `list_tasks`, `task_status`
  and `propose_task`).
- **A step's tools are a fixed list.** They are declared in `StepToolCalls`
  (`Salon.Tools.Mcp/McpToolServer.cs`) and offered by `StepTools.Names`.
  `IStepTools.CallAsync` takes a list of strings, so a tool with a form packs it as
  `propose_task` does. `StepTools` keeps what an attempt's calls left behind in memory, and
  the scope check, the left-behind check and the commit run once, when the provider ends.
- **The page draws both widgets, for the made-up world.** `done/chat_plan.md` built `ask` and
  `choose`; the `questions` scene raises them on an agent's node. The real
  `MachineCommands.AnswerAsync` answers a Desk's proposals and nothing else, and
  `AskWidget` has nowhere to show an answer as the agent understood it.
- **A real task cannot be talked to.** `MayBeTalkedTo` is set for a Desk only
  (`DeskFeed.cs`), and the real feed builds a conversation only for a Desk. What the user
  tells a task is a note at a gate or on a retry (`TaskState.Notes`, `PromptBuilder`).
- **What "waits on the user" means is decided in many places:** `WorldView` (which maps an
  outcome it does not know to `Escalated`), `Format`, `TaskView` (`StepStatus`),
  `TaskDetail.razor`, `InterveneCommands.razor` (whose last case offers Resume) and
  `Desk.State` and `Desk.StandingOf`.
- **A step has one clock.** `StepRequest.Timeout` is `StepTimeoutMinutes` (30) over one
  provider run. Claude Code gives up on a tool call after the tool timeout and a minute,
  and after 300 seconds on one that has sent nothing, so a tool call cannot wait on a
  person.
- **The library has no planning step, and a library step has no scope or tools of its
  own.** `LibraryStep` is a name, a kind, a role and a line. `StepLibrary` has `write` and
  `review-docs`; `docs` is `write`, `review-docs`, `approve` with a loop of two. A step
  taken from the library gets its write scope from its workflow, or from the Desk's
  territories when assembled, and the Desk is told of every library step.
- **`Preflight` sees no provider.** It is in `Salon.Core`. `Templates.Names` lists the
  built-in workflows. The commands that hand over to a task's own build are listed in
  `Elsewhere` (`Salon.Cli/Program.cs`).

## Proposed shape

The author's proposal, open to the user.

**A step may stop for the user and go on.** An author step that asks keeps its session,
its worktree and its scratch folder while a question is open.

- Raising a question records it and answers "asked; end your turn". Salon's tools refuse
  every later call of that turn. The task then waits, with no agent running, as at a gate.
- The task's outcome stays `Running`. That it waits on an answer is folded from its
  questions, and nothing that reads a task takes it for stalled or escalated.
- Each turn of an attempt is begun and ended by an event that names the reply it carries,
  and its end records the agent's last words as its reply. So a reply is pending when no
  ended turn carries it, and a turn is interrupted when it began and did not end.
- A turn that ends with a question open leaves the step in progress. A turn that ends with
  none open ends the step, and only then are the scope check and the commit made.
- A new session id is minted when an attempt begins, and whenever it is begun again, and
  is recorded then. The worktree's path is recorded once it is added. A step that asks is
  run without `--no-session-persistence`.
- From the end of its first turn until the step ends, no way into the driver removes the
  attempt's worktree and nothing begins the attempt again while its worktree and session
  stand. `abandon` and the step's end remove it.
- What the user says in reply is an event. The planner then gives a new action, continue
  the attempt, apart from `RunStep`: the same session, in the same worktree, with the
  reply as the message.
- An open question with no reply pending waits, before any look at the limit or the
  budget. A pending reply is held against both; after a stop for either it is continued
  once the task may go on.
- The agent may reply and leave the question open, which is the discussion. It closes the
  question with a tool that records the answer as the agent understood it. That reading is
  shown under the question, so a wrong one is seen at once.
- One question is open at a time: a second while one is open is refused, and so is one
  after `cannot_do`. A step's end, and a decline, close an open question unanswered.
- Each turn is its own provider run, so the step's clock is for each turn.
- A turn that was interrupted is run again in the same worktree, continuing the session
  with the same message, and told it may have heard it before.
- A worktree is lost when its folder or its link to the repository is gone, when git
  cannot read its state, or when it is not at the attempt's base commit. If the session or
  the worktree is lost, the attempt is begun again from its base commit and told every
  question and its recorded answer. The log says what was lost. What was written and not
  committed is lost with a worktree; the answers are not.
- A later attempt of the step, after a loop or a send-back, is told every question and
  answer of the step so far, and not to put again one that is answered.

**Two forms, as section 14 has them.** `ask` is an open question: the question, its
background, what it blocks, and no options. `choose` is a juncture: the fork, the closed
options with what each leads to and costs to undo, the option elevated if any, and any
stake the agent has. Work never goes on with the elevated option meanwhile: the step has
stopped. An answer that is none of the options turns it into a thread, as the page already
does. A question is given no `QN` address here; that is the Catalogue's, when it is built.

**The task is what is talked to.** The host builds a conversation for a step that asks
from the task's events, the step's node may be talked to while its question is open, and
the bar's listener for the task is that step. The page links the kept worktree, so the
draft can be read while its question is discussed. `salon answer <task> <text>` does the
same in a terminal, on the build that started the task. The Desk is given no turn for a
question. `task_status` says the task waits on an answer, and the Desk's report of the
finished task is as now.

**A `plan` step and a `plan` workflow.**

- `plan` is an author step in the library. It is told to read the code first; to write
  "What the code shows" from what it read; to raise each thing only the user can answer,
  one at a time, saying whether it is an open question or a juncture; to write each answer
  under its question with the date; and to write the steps only when nothing that blocks
  them is open.
- A juncture that is cheap to undo the author takes, and lists under "Decisions by the
  author" for the gate.
- `review-plan` is a verifier of it. It fails a plan whose steps are not verifiable code
  state, whose account of the code is not borne out, that has a blocking question open, or
  that calls a question settled with no answer on record.
- The `plan` workflow is `plan` writing `docs/salon/plans/**`, `review-plan`, `approve`,
  with a loop from `review-plan` to `plan` of two.
- A step that asks may write documentation only, wherever it is used, so it is offered no
  `build`, `test` or `report` and an assembled one cannot be given code to write.
- A plan that exists may be given to it, to close the questions it was left with.
  `resource_queue_plan.md` (e) to (g) is the first use.

## Decisions by the author

Open to being overruled:

- Asking is a property of the step, given by the library, not of the workflow. `plan` has
  it; `implement`, `write` and the verifiers do not yet.
- The session and the worktree are kept while a question is open; nothing is committed
  until the step ends.
- A question waits for as long as a gate does. Nothing answers it for the user.
- The Desk is not woken by a question, and does not answer one.
- A provider that cannot keep a session is refused a workflow with a step that asks, when
  the task starts. The driver refuses it; `Preflight` cannot see the provider.
- A step that asks writes documentation only, for now. It keeps tool calls that leave
  files behind, which are held in memory, out of a step that spans processes.
- A worktree or session that is lost costs the unwritten draft and not the answers. The
  worktree is not rebuilt at its old path.
- Salon does not stop an agent that goes on writing after it has asked. Its own tools
  refuse, the role says to stop, and `review-plan` fails a plan with a blocking question
  open.

## Open questions

One at a time, each answered here with its date before the next is put.

1. **What becomes of the planning agent once the plan is approved?** Open question.
   It could end with its task, as every step's agent does now, and the Desk would then
   read the plan and propose a task for each step. Or it could stay as the plan's own
   agent, a scope under the Desk: the one that cuts the steps into tasks, is asked when an
   implementing task meets something the plan did not settle, and has steps verified and
   ticked. The user's words on the Desk point at the second.
   Blocks: whether this plan builds a step or a standing agent; every step after the
   `plan` workflow itself.

   2026-11-28, the user: "We might consider that a Specialist is a type of planning agent
   which is capable, like the Desk, of proposing work and is stickier than the single
   planning session."

   The author's reading, to be corrected if wrong. A Specialist is the Desk of a scope, as
   `scopes_plan.md` has it: a standing agent for a territory, under the repository's Desk,
   that dispatches within its territory. This answer adds that it is a planning agent.
   So there are two things, and this plan builds the first:
   - The planning step of sections A to C lasts one task and ends with it. It is what
     plans where no Specialist stands, which today is everywhere.
   - A Specialist is the sticky one. It plans for its territory over many tasks, and puts
     work to the user as proposals. It is built by `scopes_plan.md`, not here.
   Whoever holds the scope dispatches a plan's steps: the repository's Desk now, a
   Specialist where one stands. The Desk does not take up the plan's questions either way.

   Confirmed 2026-11-29, the user: "Yes, your reading of specialist seems correct."

2. **Does approving a plan approve the tasks that build it?** Open question. The rule so
   far is that each large piece of work is previewed and approved
   (`desk_and_dogfooding_plan.md`, juncture 1).
   Blocks: how a plan's steps are dispatched. Waits on 1.

   2026-11-28: taken as answered by the same words, "capable, like the Desk, of proposing
   work". The author's reading, to be corrected if wrong: proposing is what the Desk does,
   a preview the user approves. Approving a plan approves the plan. Each task that builds
   it is still proposed and approved.

   2026-11-29: the user confirmed the reading under question 1 and did not speak to this
   one. It stands as the rule already decided for the Desk, and is the user's to overturn.

## Steps

### A. A step that stops and goes on

- [ ] A1. `StepRequest` carries a session and whether the turn begins or continues it;
  nothing in `Salon.Core` or `Salon.Engine` names a provider. `Step` and `LibraryStep`
  carry whether a step asks. `Validator` refuses it on a step that is not an author, and
  on an author whose write scope is not documentation. `Driver.StartAsync` refuses a
  workflow with a step that asks when the provider lacks `Resume`.
- [ ] A2. The fake provider runs a scripted step over several turns, across separate runs
  of the process.
- [ ] A3. The Claude Code adapter begins a step that asks under salon's session id and
  continues it with `--resume`, with every other flag of a step kept, and reports a lost
  session as a conversation's turn does. Checked against the stub `claude`.
- [ ] A4. `ask`, `choose` and the tool that closes a question are in `StepToolCalls` with
  their forms, and in `StepTools.Names` only for a step that asks; `PromptBuilder` tells
  the agent of them. A call records the question; a second while one is open is refused;
  one after `cannot_do` is refused; after one, every other call of the turn is refused.
- [ ] A5. Each turn of an attempt has an event for its beginning, naming the reply it
  carries, and one for its end, holding the agent's last words. An attempt's session id is
  minted and recorded when it begins or is begun again, and its worktree's path once
  added. A step that asks is run without `--no-session-persistence`.
- [ ] A6. `TaskState` folds questions, replies, answers and turns from the events: which
  question is open, whether a reply is pending, whether a turn is interrupted. The outcome
  of a task that waits on an answer is `Running`. A step's end, and a decline, close an
  open question unanswered.
- [ ] A7. `Planner.Next`, for a step that asks whose attempt has ended a turn: waits on an
  open question with no reply pending, before any look at the budget; continues the
  attempt, by an action of its own, on a pending reply or an interrupted turn; and gives
  `RunStep` for that attempt only when its worktree or session is lost.
- [ ] A8. A turn that ends with a question open leaves the step in progress with its
  worktree and scratch folder kept, and no scope check or commit is made. A turn that ends
  with none open ends the step as a step ends now.
- [ ] A9. From the end of an attempt's first turn until its step ends, no way into the
  driver removes its worktree. `resume` on a task that waits on an answer leaves it
  waiting.
- [ ] A10. A continued turn runs in the same worktree and session. The limit and the
  budget are looked at before it; after a stop for either, a pending reply is continued
  once the task may go on.
- [ ] A11. A driver stopped between recording a question and ending leaves the task
  waiting on it. A turn interrupted after its reply was recorded is run again in the same
  worktree and session, also when the interrupted turn had closed its question. Each has a
  `DriverPoint` and a test.
- [ ] A12. A lost session, or a worktree lost as the shape defines it, begins the attempt
  again from its base commit under a new session id, told the questions and answers so
  far, and the log says which was lost. A later attempt of the step is told them too.
- [ ] A13. `abandon` ends a task that waits on an answer, removes its worktree, and says
  it was declined while it waited on an answer.
- [ ] A14. `summary.md` lists each question, what it blocked and its answer.
- [ ] A15. (human, spends tokens) A real Claude Code step asks, its driver ends, and a
  reply continues the session in the same worktree with a new tool token.

### B. Talking to the task

- [ ] B1. `salon answer <task> <text>` replies to the open question, by id or address. It
  is refused unless the task waits on that question, and while a turn runs. It is in both
  lists of the commands handed to the task's own build (`Program.cs`), and the page starts
  it as it starts a decision. A run that stops on a question prints the question and the
  command that answers it.
- [ ] B2. The host builds a conversation for a step with a question from the task's
  events; that step's node may be talked to while the question is open; `SendAsync` and
  `AnswerAsync` on it reply to the question. `AskWidget` and `ChooseWidget` show the
  answer as the agent recorded it. The page links the kept worktree while the task waits.
- [ ] B3. A task that waits on an answer has a state of its own in `WorldView`, which
  waits on the user, is live and is not stalled; a status in `TaskView`; and words in
  `Format`. It counts in `Format.Waiting` and in `WorldView`'s own count. `TaskDetail`
  shows it no Stalled banner and `InterveneCommands` offers it no Resume.
- [ ] B4. `Desk.State` says the task waits on an answer, for `list_tasks` and
  `task_status`. `Desk.StandingOf` stays null for it, so no report is sent and no turn
  given.
- [ ] B5. A scene of the made-up world has a task whose own events hold an open question,
  drawn through `TaskView` and not as a widget placed on a node.

### C. The `plan` workflow

- [ ] C1. `plan` and `review-plan` are in the step library with the roles above, which
  say not to put again a question that is answered, and `plan` asks. `TakeFromLibrary` copies that; an assembled step cannot give it.
- [ ] C2. `plan` is a built-in workflow, in `Templates.Names`: `plan`, `review-plan`,
  `approve`, with a loop of two. The Desk is told of it and of when it fits.
- [ ] C3. (human, spends tokens) With a build that holds A to C installed,
  `resource_queue_plan.md` is given to a `plan` task, which puts (e), (f) and (g) one at
  a time and writes the answers into the plan.

### D. After the plan

Written 2026-11-28, on the readings under questions 1 and 2.

- [ ] D1. The Desk's standing text says that a plan's steps are dispatched as tasks whose
  description names the plan and the step, each put to the user as a proposal, and that a
  plan's open questions are for a `plan` task and not for the Desk to put.
- [ ] D2. (human, spends tokens) A step of a plan written by a `plan` task is proposed by
  the Desk from the plan, built, and ticked by a task that did not build it.

### E. Documents

- [ ] E1. `design.md` sections 3, 14 and 16 and `docs/salon/manual/workflows.md` say what was built.

## Known limits, as designed

- A kept worktree is under the temp folder, where the machine may clear it: Storage
  Sense, when it is on, clears what has lain there a day, so a question left overnight may
  lose its draft. The answers survive that; the draft does not.
- A step that asks leaves a session in Claude Code's own data, kept by the worktree's
  path. Nothing removes it.
- An agent may go on writing in the turn in which it asked.

## Stretch

- A conversation raises `ask` and `choose` as a step does, so that a Desk's or a
  Specialist's questions are threads with a state and not the tail of a message.
