# SAL-CN-11 Plan change

Kind `CN`: a project term with an agreed meaning.

## Definition

A **change** to an approved plan alters its steps, territory or budget. Its owner proposes it,
and the user approves or declines it.

## Rules

A change to an approved plan is proposed by its owner, with `propose_change`: step lines as
the plan's document writes them, a line for the user, and where they are to change the
territory and tokens to add to the budget. A line with a step's letter takes that step's
place, one with a new letter adds a step after the one given before it, a line the same as
its step only says where the next goes, and the mark `dropped` drops one. A step that is ticked or dropped is not changed, nor one a task is
doing. Salon runs the plan's check on what the change would leave and refuses one that does
not pass. A letter held by a choice that the owner added at a gate (SAL-CN-10) is refused. The
server records it in the plan's log as waiting, in the place of one that
waited, and `salon plan show` gives its number, the owner's line and its difference from
what was approved. While it waits the steps it alters do not start, a gate it alters is not
shown, one shown already being withdrawn, and the rest go on. No change is made to a plan
whose last gate has landed. `salon plan change SAL-PL-1 approve <number>` reads it against
the plan's branch as that then stands, writes it into the plan's document in a commit
there, and records the steps, territory and budget as approved from then; `decline` leaves
the plan as it was. The owner is told which. The user changes a plan by telling its owner.
