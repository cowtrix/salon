# The owner writes a brief again and dispatches a mend

Step E4 of `plans/plan_execution_plan.md`. Built by hand.

## What was asked

"All sounds good, let's continue" (the human, 2026-11-30). E4: "On a `cannot_do` the
owner may write the brief again; on an escalation about the branch it may dispatch one
mend."

## What was built

- A task whose agent called `cannot_do` is told to the owner as that, and the note of
  its `retry_task` may be as long as a brief.
- `mend`, the owner's tool for the plan's branch. The server starts one `reviewed` task
  of the plan, told what failed or conflicts and then the owner's text.
- A mend for a check that fails on a plan's branch: a task of the plan for no step, cut
  at the plan's branch, which `salon task <workflow> --mend` now starts where there is
  no conflict. Its merge ends each kind of escalation as that kind ends; for one from a
  taking in, every check is owed again at its merge.
- The owner's mends are counted as its acts are, for the branch, until the branch
  stands clean. While a mend is asked for or under way the escalation stays with it.

## Checks

- `dotnet build`: clean.
- First tier: 5,388 passed, none failed. The tool server's own tests: 21 passed.
- Process tier: not run, as for the four slices before this. It is to be run before
  installing.
- Verifier (a different model, read-only): verified at its first reading.

## What the verifier found

No fault. Doubts: an escalation of the branch stays with the owner while any mend runs,
the user's own among them; a mend told as not started that then starts gives the count
back; a mend asked for a check could be started for a conflict outside the territory
(mended); one line of the note understated when a conflict is the owner's to mend
(reworded). No test runs a mend of a taking in's checks or a landing's through a driver.

## Friction

- The step was built in one pass on a design made while the verifier of E2 and E5 was
  still reading. That used the wait well, and nothing had to be undone.
- "Write the brief again" is built as a longer note on a retry, the smallest reading of
  it. A brief that replaces the first would need a change to the driver that tasks on
  older builds could not take.
- Five slices are now committed without the process tier.
