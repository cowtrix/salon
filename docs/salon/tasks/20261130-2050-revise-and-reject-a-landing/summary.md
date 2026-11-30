# A landing may be sent back or rejected

Steps L3 and L4 of `plans/plan_execution_plan.md`. Built by hand.

## What was asked

"Let's do L3 and L4" (the human, 2026-11-30). L3: "Revising a landing gives the owner the
note, keeps the work, and opens the gate again when the mends it dispatches are merged."
L4: "Rejecting a landing tags the plan's branch `salon/rejected/sal/pl-<n>`, sets it back
to the repository's branch, and gives the owner the reason and one proposal. The plan
waits until that is approved or the plan declined. The steps of the stretch are unticked
on the branch."

## What was built

- `salon plan decide <address> revise --reason <text>`. The plan's branch is kept, no gate
  is shown and nothing is taken in. The owner is told the note as an escalation of the
  branch and may dispatch one mend, whose task is told the note. A task merged into the
  branch ends the revision, and the gate is shown again once the checks pass.
- `salon plan decide <address> reject [--reason <text>]`. The plan's branch is tagged
  where it stood and set back to the repository's branch, and the plan starts nothing,
  takes nothing in and lands nothing. The owner is told the reason.
- `salon plan show` says both, and offers the three moves at a gate.
- L3 is ticked. L4 is not: the owner's proposal and the user's approval of it wait on P3,
  so a rejected plan can only be declined.

## Checks

- `dotnet build`: clean.
- First tier: 5,399 passed, none failed. The tool server's own tests: 21 passed.
- On one run of the first tier the UI tests' host process ended with "Fatal error" after
  2,242 of 2,916. Run again, twice, all passed. This change touches nothing of the UI; the
  cause was not found.
- Process tier: not run, as for the five slices before this. It is to be run before
  installing.
- Verifier (a different model, read-only): L3 refused, then verified. L4's claims of what
  is built found true at the second reading.

## What the verifier found

- First reading. A mend for a landing sent back was told only a failing check where a
  task's checks failed after the gate was shown, and lost the user's note. A landing whose
  merge was cut off before it was recorded could be sent back or rejected. A rejection cut
  off could not be asked again once the repository's branch had moved. A rejection left a
  task started by hand at the gate unable to merge. All four mended.
- Second reading. A rejection cut off before it was recorded let the server start a step
  on the branch as set back. Mended after that reading, with a test, and not read by the
  verifier again.

## Friction

- L4 cannot be finished before P3, which the plan's order does not say. The step is built
  as far as it goes and left unticked, with what waits written under it.
- The verifier's four faults were all of moments between two things happening: a late
  check, a merge cut off, a rejection cut off. None was found by the tests written with
  the code. Asking it by name for races with the server's look was worth the words.
- Six slices are now committed without the process tier.
