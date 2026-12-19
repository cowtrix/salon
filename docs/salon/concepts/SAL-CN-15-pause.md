# SAL-CN-15 Pause

Kind `CN`: a project term with an agreed meaning. Pause, resume and abort are built as
commands (`salon pause`, `resume` and `abort`); SAL-PL-52 builds the rest.

## Definition

A **pause** is a person's hold on one branch of salon's work. **Resume** lifts it. **Abort**
is a pause that does not wait.

## Rules

Pause starts nothing new under the node, stops what is under way at its next safe point and
keeps all work. The safe point is before each step of a workflow, an agent step or a check
step, and before the checks of a plan's branch or landing. A step under way runs to its end.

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

A child is not resumed alone while a parent holds it: the resume is refused and names the
parent. A child paused by itself stays paused when its parent is resumed.

A Specialist's pause is the Pause of its activation on this machine. The other pauses are
kept in `pauses.json` in salon's data folder. Where either file cannot be understood, that is
an error that says to mend it, and is never read as nothing paused.
