# SAL-CN-15 Pause

Kind `CN`: a project term with an agreed meaning. Pause, resume and abort are built as
commands (`salon pause`, `resume` and `abort`); SAL-PL-52 builds the rest.

## Definition

A **pause** is a person's hold on one branch of salon's work. **Resume** lifts it. **Abort**
is a pause that does not wait. A fork's hold is not a pause: an agent's open question puts it on,
its answer lifts it, and Resume does not (`docs/salon/manual/server.md`).

## Rules

Pause starts nothing new under the node, stops what is under way at its next safe point and
keeps all work. The safe point is before each step of a workflow, an agent step or a check
step, and before each of the checks of a plan's branch or landing, where a wait for a turn or
a place ends too. A step under way runs to its end,
save that an agent's job that waits stops, and that a check step stops between its checks.
A wait in a merge queue (SAL-CN-20) is not ended by a pause: an approved task that needs no
mend still merges.

An agent's job waits where it asks for a place among the machine's commands (SAL-CN-6), or for a
check's turn, and its command has not run. A pause gives up every such wait and place of the
step, and queues no new one. A command already running finishes and is answered. Once a job has
been given up or refused and no command of the step runs, the agent's run is ended. What an
author wrote is committed to the task's branch, and the attempt is neither passed nor failed: it
runs again under the same number once the pause is lifted. An agent with nothing waiting goes on.

A check step gives up a wait for a check's turn or for a place before any check of an attempt,
and before the run of a failed check on the base commit. Under a pause no further check or run
on the base starts, whether or not it would wait. What is running finishes and is recorded, a
failed check's second run with it. Where a run is left to do, the attempt is neither passed nor
failed and runs again under the same number. It takes each result recorded before the pause as
it stands where the commit and the check's command and settings are the same, and runs the
rest. Salon's own check of the plans runs again. An attempt cut off any other way runs every
check again.

Resume brings everything back as it was.

Abort kills what runs under the node now, agents and checks, and leaves the node paused.
Resume then goes on from the last finished step: a step cut off runs again and loses what it
had not yet committed. A cut attempt counts against no loop's limit, a cut turn is no failure
and is given again with what it was told, and a cancelled check is neither passed nor failed.
A process that cannot be ended is named, and the pause stays. Decline is a separate move, which
ends the work.

A repository, a task, a plan, a Specialist, the Desk and a plan's owner take these moves. A
plan's step, and a task's step, agents and checks, are not paused on their own.

A pause holds its node and everything under it:

| Node | Its parents |
| --- | --- |
| A task | its repository, its plan where it has one, the Specialist that delegated it where one did |
| A plan | its repository |
| The Desk | its repository |
| A plan's owner | its plan and its repository |
| A Specialist | its repository, and not the Desk |

Pausing the Desk or a plan's owner stops only its turns. It holds no task and no ready step.

A plan, step or task that reads "waiting" with a cause is not paused: nothing holds it but what
the cause names, and it goes on by itself when that ends. Its sign is paused's square in outline.
Paused work reads Paused, or Pausing, also where it waits on the person too.

A child is not resumed alone while a parent holds it: the resume is refused and names the
parent. A child paused by itself stays paused when its parent is resumed.

A Specialist's pause is the Pause of its activation on this machine. The other pauses are
kept in `pauses.json` in salon's data folder. Where either file cannot be understood, that is
an error that says to mend it, and is never read as nothing paused. Where it cannot be read
while an agent runs, the agent's waiting job stops as under a pause.
