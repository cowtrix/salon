# The second plan salon ran

`SAL-PL-2` watched from approval to its last landing, and what it showed written into
`plan_execution_plan.md`. By hand; the plan's work was salon's.

## What was asked

"When salon completes, see if you can move it on to the next tasks", "If the plan does
hit the budget we can extend it up to 2 million at the limit", and "we should move to
the second plan after analyzing how this first run went" (the human, 2026-12-01).

## What was done

- `SAL-PL-2` was written, checked and approved with a budget of 1,000,000.
- At the first budget stop 1,000,000 was added with `salon plan budget` and the task
  resumed, under the leave above. The second stop the Desk settled itself.
- Both landings were approved by the human; the command was refused to the author.
- `d29c0adad95b` was installed after the last landing.
- `plan_execution_plan.md` has a section on the trial.
- `catalogue.json` is committed with this, as the plan's tasks left it.

## Checks

- The landing's checks at gate h, run by salon on `0379b56`: build, first tier and
  process tier passed.
- The process tier was not run again before installing. `main` differs from `0379b56`
  by the tick of step h and the plan's summary, two documents.
- No verifier read this: it changes no code and ticks no step.

## Friction

- Nothing told the watcher that a landing's checks were running. For 37 minutes the
  plan looked idle, and the human asked.
- `salon plan show` gave nothing at four looks; watching the plan's log was reliable.
- The human's limit of 2,000,000 was a thing said to the author. Salon's Desk, which
  knew nothing of it, took the plan to 2,500,000.
- The human could not see the plan's tree on the page while the plan that built on it
  ran, the server being an older build.
