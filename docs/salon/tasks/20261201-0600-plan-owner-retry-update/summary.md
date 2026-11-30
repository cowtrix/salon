# The owner retries a task and brings one up to date

Part of step O4 of `plans/plan_execution_plan.md`. Built by hand. O4 stays unticked.

## What was asked

"Let's proceed with the O work by hand" (the human, 2026-11-30). O4: the owner's tools,
among them retry a task with a note or after another, and bring a task up to date.

## What was built

- `retry_task(task, note, after)` and `update_task(task)` for a plan's owner. Each records
  what is asked in the owner's conversation (`ownerAsked`); the owner's process starts
  nothing.
- The server (`PlanRunner.DoAsync`, `OwnerNews.Asks` and `Settled`) does what was asked
  at its next look, once, and records how it went (`ownerAskSettled`). The owner is told
  of a retry that could not be made, and of a bringing up to date either way.
- A retry after another task waits for that task's merge, is brought up to date, and is
  then retried.
- `salon update <task-id>`: a command for what the driver could already do.

## Checks

- `dotnet build`: clean.
- First tier: 5,339 passed, none failed.
- Process tier: not completed. The run on the last build was stopped by the machine for
  low memory after two assemblies had passed (51 tests); the new test of `salon update`
  passed when run alone on an earlier build of this slice. It is to be run before installing.
- Verifier (a different model, read-only): refused twice, then verified.

## What the verifier found

- First reading: `salon update` handed to an older build fails with a usage text, which
  the docs did not say; a line in CLAUDE.md said the wrong branch; no test held that the
  owner gets a turn when told.
- Second reading: my mend, doing `update` on the build in use, would have written an
  event into a task's log that the task's own build might not read. Reverted: the
  command is handed over, and the limit is written down.

## Friction

- My first mend was worse than the fault it mended. The verifier's second reading caught
  it; a single reading would not have.
- Each mend to `Program.cs` meant stopping a twelve-minute process tier and starting it
  again: three runs for one slice, and none of them ran to its end.
- Not built, and why: adding to a task's budget waits on O5, proposing a change on P3.
