# SAL-CN-4 Limit

Kind `CN`: a project term with an agreed meaning.

## Definition

The **limit** is what a repository may spend in each period, in weighted tokens, as
`salon.json` sets it.

A **weighted token** is a fixed reference price that belongs to no provider. A model's weight
converts its tokens into this unit, so the limit is counted the same whichever provider ran
the work.

## Rules

`salon.json` may set a limit: `"limit": { "tokens": N, "hours": 8 }`, in weighted tokens for
each period, the periods being fixed chunks from local midnight. A model given as
`{ "id": ..., "weight": ... }` counts each of its tokens that many times. Salon looks up
the concrete model id across `models` and every provider's map in the main checkout.
The greatest explicit weight for that id applies. An id with no weight counts for 1.
Changing the repository's provider leaves earlier spending counted at the rates now given.

At the limit no task starts, a running task stops before its next agent step and waits,
and no Desk turn is given, until the period ends or `salon allow` lets more be spent. With
no limit set, the repository's cost is not minded. `plans/done/budget_plan.md` has the rest.

A Specialist also has a **cap**: the most it may spend in a period, as its effective grant
gives it. Its own turns and the tasks it delegated count once against its cap and once
against the limit. Both hold its work. A cap is a ceiling and sets nothing aside: what an
idle Specialist has not spent is open to other work. The period is the repository's, or
8 hours from local midnight where there is no limit. A task's budget and a plan's budget are
bounds of their own, and a new period changes neither. `salon allow` adds to the limit and
never to a cap.
