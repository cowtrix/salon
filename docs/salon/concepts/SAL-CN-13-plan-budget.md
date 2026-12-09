# SAL-CN-13 Plan budget

Kind `CN`: a project term with an agreed meaning.

## Definition

A plan's **budget** is the tokens its tasks and its owner's turns may use together.

## Rules

A plan's budget is what its tasks and its owner's turns may use together, in tokens,
counted from their logs for as long as the plan runs. A task of the plan still has the
budget `salon.json` gives a task, where it gives one. Once the plan's is used up, each of
its tasks stops before its next agent step and shows that it stopped at its plan's budget,
the server starts no step of the plan, and the owner is told. `salon plan show` says what
is used, and `salon plan budget` adds to it; a task that stopped for it is then resumed
with `salon resume`, which is refused until the plan has more. The owner's turns are
counted against the repository's limit too, and are refused at that limit, not at the
plan's budget. A task started by a build from before plans had budgets does not stop at
its plan's.
