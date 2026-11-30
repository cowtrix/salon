# The user may send back a merged task of a running plan

Step L7 of `plans/plan_execution_plan.md`. Built by hand.

## What was asked

"Let's do it" (the human, 2026-11-30), to L7: "The user may send back a merged task of a
running plan. The owner is given the note and dispatches a mend; nothing is unmerged, and
nothing waits on the user."

## What was built

- `salon decide <task> revise --reason <text>`, for a task merged into its plan's branch,
  records the note in the plan's log. For any other task the command is the task's own, as
  before.
- Nothing of the plan is held: steps start, the repository's branch is taken in, and a
  gate is shown and may land with the note standing.
- The owner is told, as an escalation of the branch, and may dispatch one mend, whose task
  is told the note. `salon task <workflow> --mend` starts one too. A note the owner
  dispatches no mend for goes up.
- The note stands until a mend of the branch started after it is merged. `salon plan
  show` says it meanwhile, and the plan's summary has it under Friction.
- L7 is ticked.

## Checks

- `dotnet build`: clean.
- First tier: 5,420 passed, none failed.
- Process tier: not run, as for the eight slices before this. It is to be run before
  installing.
- Verifier (a different model, read-only): refused, then verified.

## What the verifier found

- First reading, six faults. Once one escalation of the branch had gone up, the owner
  could mend no later note. `salon plan show` named a mend started before the note, whose
  merge would not end it. An id that is no task's, or a plan's log that could not be read,
  made the command fail where it had gone to the task's own. A refusal and the plan going
  on had no test. A doc comment was misplaced. Those are mended. Two are left and written
  in the plan: a mend ends a note it was never told, and a note ended by a mend that a
  rejected landing then discards does not stand again.
- Second reading: verified. Left untested: the command's route through `salon` itself,
  and `salon plan show` naming a mend under way.

## Friction

- The mend tool refused where any escalation of the branch had gone up. That was right
  while a branch had one trouble at a time, and wrong once notes could gather.
- The decision gives the user no way to take a note back, and none was built.
- Nine slices are now committed without the process tier.
