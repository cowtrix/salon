# The owner is given a turn by events, and briefs a ready step

Step O3 of `plans/plan_execution_plan.md`, with the `brief` tool of O4. Built by hand.

## What was asked

"Let's proceed with the O work by hand" (the human, 2026-11-30). O3: the owner is given a
turn only by events: a step ready for a brief, a task of its plan finished, an escalation,
a landing decided, something the user says to it.

## What was built

- `OwnerNews` (`Salon.Engine`): from the plan runner's five-second look, salon says each
  event in the owner's conversation and records it as told (`ownerTold`), so it is said
  once. What had happened before the owner was first told anything is recorded and not said.
- `Owner.Events` (`Salon.Core`): the events and the key each is told once under.
- `PlanRunner` gives an owner with something to answer a turn, in a process of its own
  (`salon --detached plan owner <address>`), once for each state of what is unanswered.
  A turn that cannot be given is recorded as refused.
- A ready step is put to the owner and held until the owner briefs it or the turn told of
  it has ended, failed, been refused or could not be given. Then the server starts it.
- `brief(step, text)`: the owner's one tool. It records the brief (`ownerBriefed`) and
  starts nothing. The server starts the step with the brief and the step's line after it.
  It is refused for a step not told ready, a ticked step, and one a task has begun on.

## Checks

- `dotnet build`: clean.
- First tier: 5,332 passed, none failed.
- Process tier, after the mend: 1,059 passed, none failed. The run before the mend had one
  failure, `DeskCliTests.A_turn_that_finds_the_conversation_taken_after_its_own_turn_ends_quietly_with_its_answer_printed`,
  which passed when run alone and in the run after: not explained.
- Verifier (a different model, read-only): refused once, then verified.

## What the verifier found

- The first build had `brief` start the task from the owner's process. On Windows that
  process is in a job that ends its members with it, so the task would have died when the
  turn ended. No test saw it, since the tests started the task in-process.
- `brief` checked that a step had once been told ready, not that it was ready, so the
  owner could start a step during an escalation, or one whose task the user had declined.
- Both were mended by one change: a brief is a record, and only the server starts a step.

## Friction

- The verifier earned its place: the job-object fault could not be found by any test in
  the tree, only by reading how a process is started.
- Building O3 without `brief` would have made a "step ready for a brief" an event with
  nothing to do, so the two were built together and O4 stays unticked for its other tools.
- The process tier holds the build output for twelve minutes. A verdict that arrives
  while it runs cannot be built against until it ends.
- The author's choices and what is known and left are in the plan, under O3.
