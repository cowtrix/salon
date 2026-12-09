# SAL-CN-4 Limit

Kind `CN`: a project term with an agreed meaning.

## Definition

The **limit** is what a repository may spend in each period, in weighted tokens, as
`salon.json` sets it.

## Rules

`salon.json` may set a limit: `"limit": { "tokens": N, "hours": 8 }`, in weighted tokens for
each period, the periods being fixed chunks from local midnight. A model given as
`{ "id": ..., "weight": ... }` counts each of its tokens that many times; a model given no weight weighs
1. At the limit no task starts, a running task stops before its next agent step and waits,
and no Desk turn is given, until the period ends or `salon allow` lets more be spent. With
no limit set, cost is not minded. `plans/done/budget_plan.md` has the rest.
