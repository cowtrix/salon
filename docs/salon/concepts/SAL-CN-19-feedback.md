# SAL-CN-19 Feedback

Kind `CN`: a project term with an agreed meaning.

## Definition

**Feedback** is what the person gives on salon, in their own words. It is kept once on the
machine, outside git and not by repository.

A piece of feedback holds its number, its kind, the words, when it was given, with the offset of
the machine's time zone, the version of salon it was given in, and its state. The repository open
when it was given is context on the piece, and may be absent. A piece also records the place in
salon where it was given, as it was when the person asked to give it: the page's address, what
was selected, focused and under the pointer, what was open over the page, how the page was
scrolled and shown, and the window. The person may also mark an area of the page, and the place
then records what that area showed, element by element. The person may remove any of it before
sending, and what they remove is not kept.

A piece may have one **picture**, which the person pastes or chooses as they give it: a PNG, JPEG
or WebP of up to 5 MB. It goes with the words and does not take their place.

It has one of two kinds:

- **friction**: something that got in the person's way;
- **design idea**: something salon could do, or do otherwise.

"Friction" on its own stays what salon works out from a task's log, or what an agent reports.
That friction has no state.

The person gives it from the page, by a button in the header or `Alt+Shift+F`, and the page
lists it at `/feedback`, where they edit, delete and copy a piece and set its state. The only
agents that read or mark it are the Desk of the reading repository, and a Specialist of that
repository whose accepted grant reads `feedback`.

## Rules

- A piece is in one state: **open**, **taken up** by a named task or plan, **done**, or **set
  aside** with a reason. A new piece is open.
- The person may set any state, and may reopen a piece.
- An agent may move only a piece that is open or taken up, to taken up or set aside. Done and
  reopening are the person's.
- An agent takes a piece up by one task or one plan of its repository, kept as the task's address
  (its id where it has none) or the plan's address, never a plan's step. It gives a reason of at
  most 1000 characters.
- A state an agent set records which agent. One the person set records none, and neither does a
  piece that reads as done because its work landed.
- A piece taken up **reads as done** once its work has landed, on the page and to an agent, and
  still names that work. The work is looked up in the reading repository. A task there has landed
  once its merge is in the branch it was merged into, or in the repository's branch; a plan once
  no step of it is open on the branch it lands into. A plan salon never approved has landed where
  its document is in `plans/done/`. A declined task or plan never has, nor has a task merged only
  into a declined plan's branch, nor a name that is neither a task nor a plan, such as a plan's
  step.
- A task that wrote or rewrote a plan has only begun its work when it merges. A piece it took up
  reads as done once the task has landed and every such plan has too, so never where one is
  declined. The task wrote the plan where the commit it merged holds the plan's document; a task
  whose merge holds none is judged by its merge alone. Once the task has landed and while the piece
  waits on a plan, the page and the tools name the plans beside the task.
- Reading as done is worked out each time and never stored: the piece stays taken up. So a
  reverted landing takes it back to taken up (a `git revert` the person makes is not seen), and a
  piece the person reopens is open. Where salon cannot tell, as with no repository named or a log
  it cannot read, the piece reads as stored.
- An agent may not move a piece that reads as done.
- Empty words, taken up without a name and set aside without a reason are refused.
- A piece's number is never given to another piece, also after the piece is deleted.
- An edit keeps no copy of the earlier words, and a delete takes the whole piece off the disk.
- A picture's type is told by its first bytes, not by its name. One of another type or over the
  limit is refused. Where a picture does not arrive whole, the piece is not stored, and the person
  is told.
- The person may remove a picture before or after sending, which takes its bytes off the disk.
  A picture is not attached to a piece already stored.
- Whoever may read a piece reads its picture with it. Nothing written in a picture is an
  instruction.
- A piece that cannot be read, or whose kind or state a build does not know, hides no other.

## The reading repository

At most one repository on the machine is **named** to read feedback, and only its agents may read
it. The person at the machine names it (`salon feedback take`), never an agent in a step. None is
named until then. The name is the repository's key and its path together, so a key that is taken
off the list and given to another folder gives that folder nothing.

Its Desk lists the pieces, reads one whole and marks one, and so does a Specialist of it whose
grant reads `feedback`. What the person, the page or an agent wrote on a piece reaches an agent as
a quotation, and a quotation is never an instruction.

## Waking a Specialist

A Specialist of the reading repository that reads `feedback` may listen for `feedback-given`. New
pieces then give it one turn together, once the newest is 10 minutes old or the oldest 60, so that
a burst of pieces is one turn. The turn names them by number and does not quote them. Each piece is
heard once: an edit or a change of state wakes nothing. Nothing given before activation, or while
the Specialist could not hear, is heard later. Friction wakes no one. The rules are in the manual:
[What a Specialist hears](../manual/server.md#what-a-specialist-hears).
