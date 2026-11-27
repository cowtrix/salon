# A step that cannot do its work

## Why

The human, 2026-11-27, of SAL-TK-2 (a concept ticket, `SAL-CN-1`): "The Desk chose an
incorrect workflow - the agent cannot write to the concepts folder. The implementer
immediately recognized this and said 'I can't do this', but then marked its step as
successful and passed over to the check step. We should fail the check step if the task
hasn't changed anything, and if the implementer says 'I can't do this under any
circumstances' then it should get escalated back up to the Desk, and the Desk should
recognise 'oh I tried this with the wrong flow'."

## What the log and the code show

Task `20261127-1107-reviewed`, read 2026-11-27:

- `implement` ran eight seconds, wrote nothing, and its whole reply was that the ticket
  belongs outside `src/**` and `tests/**`, with two ways out. `stepFinished` says
  `succeeded: true`, with no commit. `check` then built and tested an unchanged tree.
- **The agent did not mark anything.** A provider step succeeds when the provider's turn
  ends without error (`Driver.cs`, about line 638). The agent has no way to say "this failed".
- **Nothing looks at whether a writing step wrote.** `CommitAll` returning no commit is
  carried into `StepFinished` and never read.
- **No built-in workflow could have done this task.** `direct`, `light` and `reviewed` all
  write `src/**` and `tests/**` only. The Desk had no right choice to make.
- **The Desk is not told where a workflow writes when it chooses one.** Its standing text
  names the workflows and nothing else; the scope appears only in a started task's status.
- **The Desk is told of an escalation only at its next turn.** `DeskRoom.ReportTasks` puts
  a `[Salon]` line with the step and its reason into the conversation when a turn begins,
  and a turn begins only when the person speaks. (An earlier reading of this plan said
  nothing told it at all; that was wrong.)

The human, later the same day: "There's also no way for the user to cancel a workflow
currently that I can see (i.e. this current TK-2 task is just going to keep going without
really being able to succeed)". So it is: `abandon` is refused unless the task has
escalated or stopped for its budget, and the page offers what the command does. SAL-TK-2
went on to a second attempt that again wrote nothing, and a second nine-minute check.

## Proposal

- **A writing step that changes nothing has failed.** Decided by the driver from the missing
  commit, as its own step's result ("changed nothing"), so no check is run on an unchanged
  tree. The human asked for this at the check step; failing the step that wrote nothing
  says it sooner and at the right place. Juncture below.
- **An agent can say it cannot.** A tool on the agent's tool server, `cannot_do(reason)`,
  not words searched for in its reply. The step fails as *blocked*, and a blocked step
  escalates at once, whatever loop it is in: running it again cannot help.
- **The Desk knows where each workflow writes** when it chooses, and is told to propose
  nothing whose work lies outside every workflow's reach, and to say so instead.
- **An escalation of a task the Desk dispatched reaches the Desk**, as it does already at
  its next turn, and its standing text says what a blocked task means: the task was wrongly
  shaped, not badly done; propose it again differently. Whether an escalation should start
  a turn of the Desk by itself, which spends tokens unasked, is open below.
- **Somewhere a documentation task can run.** A workflow whose step writes `docs/**` less
  the protected paths, or a write scope the proposal carries. Open below.

## Open

- Juncture: fail the writing step itself, or the check step as asked?
  - 2026-11-27, the human: "The suggestion on failure is solid." The writing step fails.
- Where does a concept ticket live, and which workflow may write there? The Catalogue plan
  names the kinds and not the folder.
- May the Desk abandon the blocked task itself, or does it only propose the replacement
  and leave the abandoning to the person?
- A review-sent-back attempt that rightly changes nothing: is that a failure too?
- Should an escalation start a turn of the Desk by itself?

## Status

Built 2026-11-27 by the author (Fable); tests by a helper (Sonnet) in three rounds, 33
mutations, one surviving (whether the whole process tree or only the driver is ended: the
stub cannot tell them apart); checked by Opus twice, at 43be50d and 4403661. Every step is
ticked but C3, the human's. One mend since the second check has been read by no one: the
log is read with sharing before a stop, so that the read and the driver's writing cannot
shut each other out.

## Known limits

- **A Desk already in session keeps its old standing text.** The text is sent when a
  session begins, and nothing begins one but the provider losing it. The Desk that
  dispatched SAL-TK-2 does not yet know where workflows write.
- **A task started by an older build cannot be stopped.** `abandon` is handed to the build
  that started the task, which refuses a running one. SAL-TK-2 is such a task.
- A repository's own workflow that would fail validation is still shown to the Desk with
  its scope; the start is then refused.
- A stop that lands in the moment a task reaches its gate and someone's decision takes the
  lock can end that decision. The stop is then refused.
- The Desk's line for a task that changed nothing gives the loop's reason, not those words.
- Tool calls open when a task is stopped stay shown as running.
- `serve --mock` refuses "Stop task" on a running task.

## Steps

Built with these taken as the author's defaults until the open points are answered: an
attempt sent back that changes nothing fails like any other, and the Desk proposes a
replacement but abandons nothing. A place for documentation tasks (the fifth proposal) is
not in these steps.

### A. The engine

- [x] A1. A provider step with a write scope whose turn ends well and leaves no change
  finishes as failed, with a result that says it changed nothing. No check runs after it.
- [x] A2. The agent's tool server offers `cannot_do(reason)`. A step whose agent called it
  finishes as failed and blocked, with the reason as its result, and anything it wrote is
  not committed.
- [x] A3. A blocked step escalates at once with the agent's reason, whatever loop it is in.
- [x] A4. The step's instructions tell the agent the tool exists and when to use it.

### D. Stopping a task

- [x] D1. `salon abandon` ends a task that is running: the process driving it is ended with
  whatever it started, the step under way is recorded as stopped, and the task is finished
  as abandoned with the reason given.
- [x] D2. The page offers it on a task that is running, driven or stalled. At a gate the
  way out stays rejecting it.

### B. The Desk

- [x] B1. The Desk's standing text gives each workflow's write scope, and says to propose
  nothing that lies outside all of them and to say so instead.
- [x] B2. When a task the Desk dispatched escalates, a line saying so, with the step and its
  reason, is put into the Desk's conversation, once. Already so, at the Desk's next turn
  (`DeskRoom.ReportTasks`, built and verified under the Desk plan).
- [x] B3. The standing text says what a blocked task means and what to do about it.

### C. Record

- [x] C1. `design.md` says how a step fails without an error, and how an agent refuses.
- [x] C2. Build with no warnings; the quick suite passes.
- [ ] C3. (human) A task that cannot be done, run for real, comes back to the Desk.
