# A plan's budget, and the owner adding to a task's

Step O5 of `plans/plan_execution_plan.md`, and the budget tool of O4. Built by hand.

## What was asked

"Let's proceed with the O work by hand" (the human, 2026-11-30), and "Let's do it" to
O5 with the budget tool. O5: "A plan's budget is the Desk's to give and its tasks' to
draw on. A task's budget comes out of the plan's, and the plan's running out is an
escalation."

## What was built

- What a plan has used is counted from the logs of its tasks and of its owner's turns
  (`SpendingLimit.Plan`), against the budget it was approved with and whatever was added.
- A task of a plan stops before an agent step once the plan's budget is used up, and
  says it stopped at its plan's budget. The server starts no step of that plan. The
  owner is told, once for each budget the plan has had.
- `salon plan budget <address> <tokens>` adds to a plan's budget and names the tasks
  that stopped for it. `salon resume` has such a task go on, and is refused while the
  plan is still out. `salon plan show` says what is used.
- The owner's turns are counted against the repository's limit.
- `add_budget(task, tokens)` for a plan's owner: for a task that stopped at a budget of
  its own, no more than the plan has left. The server does it, as it does a retry.

## Checks

- `dotnet build`: clean.
- First tier: 5,352 passed, none failed. One run reported 1,748 tests of `Salon.UI.Tests`
  where every other reported 2,916, all passing; not explained.
- Process tier: not run. The last run, on the commit before this, was stopped by the
  machine for low memory, and it has not been started again. It is to be run before
  installing.
- Verifier (a different model, read-only): refused, then verified but for two readings
  that are the human's to accept. O5 is not ticked.

## What the verifier found

- First reading, refused. No way was found for a plan's task to spend past the plan's
  budget. "The Desk's to give" and "running out is an escalation" are built only as
  the author reads them, which the human has not accepted. A plan out of budget still
  took the repository's branch in. A task the plan's log held twice was counted twice.
  An addition could overflow the budget. A resume went ahead where the plan's log could
  not be read. Several limits were not written down, and tests were missing.
- Second reading, verified with the two readings left aside: the mends hold, and the
  limits left are under "Known and left" in the plan.

## Friction

- "The Desk's to give" could not be built in this step: the Desk has no tool for a plan
  until E5. The step is built as the user's to give, and the plan's note says so.
- The fake provider's reviewer reports no tokens, so no test can have a task end over
  its plan's budget; the tests stop a second task before its review instead. Four of
  the nine new tests failed first on that and on a second task that changed nothing.
- The process tier cannot be run while anything else large is open on this machine.
  Two slices are now committed or ready without it.
