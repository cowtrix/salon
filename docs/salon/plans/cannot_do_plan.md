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
- **Nothing tells the Desk that a task it dispatched has escalated.** It sees it only if it
  asks for the task's status in a later turn.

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
- **An escalation of a task the Desk dispatched reaches the Desk** as a line in its
  conversation with the step's reason, and its standing text says what a blocked task
  means: the task was wrongly shaped, not badly done; propose it again differently.
- **Somewhere a documentation task can run.** A workflow whose step writes `docs/**` less
  the protected paths, or a write scope the proposal carries. Open below.

## Open

- Juncture: fail the writing step itself, or the check step as asked?
- Where does a concept ticket live, and which workflow may write there? The Catalogue plan
  names the kinds and not the folder.
- May the Desk abandon the blocked task itself, or does it only propose the replacement
  and leave the abandoning to the person?
- A review-sent-back attempt that rightly changes nothing: is that a failure too?

## Steps

Not written until the juncture is answered.
