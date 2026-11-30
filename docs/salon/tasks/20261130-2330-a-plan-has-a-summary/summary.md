# A plan that ends has a summary

The rest of step P2a of `plans/plan_execution_plan.md`. Built by hand.

## What was asked

"Let's continue" (the human, 2026-11-30), after P3. P2a's last sentence was the next step
nothing waited on: "A plan that finishes or is declined has a `summary.md` there,
committed." The decision: "the steps and the tasks that did each, the landings and what
was decided, each escalation and how far up it went, the budget used against the budget
approved, and Friction."

## What was built

- `PlanSummary` writes `docs/salon/plan-runs/<address>/summary.md` from the plan's log,
  the plan's document where the plan ended and what was spent.
- The landing of a plan's last gate makes a second commit, holding the summary, on top of
  the one that ticks the gate, before either branch moves. The repository's branch has it
  with the landing.
- `salon plan decline` writes a declined plan's when it leaves no task under way, in a
  commit on the plan's branch above the tag. Where that branch is checked out it is
  written into the plan's folder instead. A plan declined after it finished keeps the
  summary it has.
- `salon plan show` says where a declined plan's summary is committed.
- P2a is ticked.

## Checks

- `dotnet build`: clean.
- First tier: 5,412 passed, none failed.
- Process tier: not run, as for the seven slices before this. It is to be run before
  installing.
- Verifier (a different model, read-only): every claim found true at the first reading.

## What the verifier found

- First reading, six small faults and four sentences untrue. A declined plan's summary
  was also written into the checkout, where git does not ignore it. A plan declined after
  it finished got a second summary that disagreed with the first. A plan's branch that
  was gone made the command fail. The command's line for a summary not committed was said
  for any reason. Those are mended. Two are left and written in the plan: a task the
  command could not end, ending later, brings no summary until the plan is declined
  again; the last landing's time in the summary is a moment early.
- Second reading: the mends verified, and one line the command printed wrongly, for a
  finished plan declined with its branch checked out. Mended, with an assertion, and not
  read a third time.

## Friction

- Friction in the summary is counted from the log. The decision did not say who writes
  it, and no agent is alive to write it once the plan has ended.
- The plan's log has only the escalations that went above the owner. One the owner
  settled shows as its cause, where the log has that.
- Eight slices are now committed without the process tier.
