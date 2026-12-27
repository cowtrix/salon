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
scrolled and shown, and the window. The person may remove any of it before sending, and what
they remove is not kept.

It has one of two kinds:

- **friction**: something that got in the person's way;
- **design idea**: something salon could do, or do otherwise.

"Friction" on its own stays what salon works out from a task's log, or what an agent reports.
That friction has no state.

The person gives it from the page, by a button in the header or `Alt+Shift+F`, and the page
lists it at `/feedback`, where they edit, delete and copy a piece and set its state. No agent
reads it yet.

## Rules

- A piece is in one state: **open**, **taken up** by a named task or plan, **done**, or **set
  aside** with a reason. A new piece is open.
- The person may set any state, and may reopen a piece.
- Empty words, taken up without a name and set aside without a reason are refused.
- A piece's number is never given to another piece, also after the piece is deleted.
- An edit keeps no copy of the earlier words, and a delete takes the whole piece off the disk.
- A piece that cannot be read, or whose kind or state a build does not know, hides no other.
