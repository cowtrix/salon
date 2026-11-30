# An owner acts only so often, and the Desk adds to a plan's budget once

Steps E2 and E5 of `plans/plan_execution_plan.md`, and the tick of O5. Built by hand.

## What was asked

"All sounds good, let's continue" (the human, 2026-11-30), which accepted the readings
under O5 and E1. E2: "An agent acts once on a step. A further escalation of that step
still gives it a turn, in which its tools for acting are refused. The number is
`salon.json`'s, 1 unless set, and the user acting on the step sets the count back." E5:
"The Desk may add to a plan's budget once, by at most the fraction `salon.json` gives, a
quarter unless set, and never past the repository's limit. A second call, or one over
the fraction, is refused. It is told in one line when a plan lands, waits, is declined
or asks for more."

## What was built

- The owner's retries and additions to a task's budget are counted for each task. At
  `escalation.acts` its tools for the task are refused, it is told so when the task
  waits again, and it passes it up. A task the user moves on from an escalation is
  counted from nothing.
- `add_plan_budget`, the Desk's tool: once for a plan, when the plan's budget being
  used up has reached it, within `escalation.topUp` of the budget, by more than the plan
  is over, and within what the repository has left of its limit. The server adds it,
  resumes the plan's tasks that had stopped for the budget, and `salon plan show` says
  what the Desk added.
- The Desk is told in one line, with no turn, when a plan lands, waits at a gate or is
  declined.
- O5 is ticked.

## Checks

- `dotnet build`: clean.
- First tier: 5,381 passed, none failed. The tool server's own tests: 21 passed, run
  before the last mends, which did not touch it.
- Process tier: not run, as for the three slices before this. It is to be run before
  installing.
- Verifier (a different model, read-only): E2 verified; E5 refused, then verified.

## What the verifier found

- First reading. A task resumed after the Desk's addition set the owner's count back,
  though the user had done nothing. An addition that was made was told to the Desk as
  not made where the stopped tasks could not then be read.
- Second reading, both verified. Left: reading the stopped tasks fails in silence, and
  one test records a stop at the plan's budget by hand.

## Friction

- The test that the owner has no deciding tool failed when the server gained a command
  to resume a task, as it is meant to. The command was read and added to its list.
- E2's line counts for a step and the code counts for a task. The plan says why; it is
  the human's to accept.
- Four slices are now committed without the process tier.
