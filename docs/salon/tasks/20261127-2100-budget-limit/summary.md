---
task: 20261127-2100-budget-limit
date: 2026-11-27
stage: 0, the process by hand
description: Weighted tokens, a repository's limit for a period, allowing more, and a page of spending
plans: docs/salon/plans/budget_plan.md, docs/salon/plans/scopes_plan.md
shape: one author (Fable); a helper (Sonnet) for the tests, one round; a verifier (Opus), one round
stopped: built and checked; the mends after the check are unread; the human's limit on salon remains
---

# A limit on what a repository spends

## Why

Considering Desks for parts of a repository, the human wanted agents to give each other
work only out of "a shared token budget", a weight for each model, "a prominent place in
our UX where we can see the historical token allocation in a provider/model breakdown",
and a budget on salon itself "so that we can verify it". Scopes are not built; this is
what they rest on.

## What was built

- A model in `salon.json` may carry a weight. A repository may set a limit of weighted
  tokens for each period: fixed chunks of eight hours from local midnight unless told.
- At the limit no task starts, a task stops before its next step on a provider and waits,
  and a Desk turn is refused with the reason.
- `salon allow <tokens>`, and "Allow more" on the page, for the period under way. A stopped
  task goes on with `salon resume` or "Go on".
- `/usage`, linked from the sidebar: each repository against its limit, then spending by
  provider and model, by repository and by day.
- A task's start records its provider, a turn's start its provider and model.

## Checks, as observed

- `dotnet build`: no warnings.
- Quick suite after the mends: Core 804, MCP 19, adapter 96, UI 2681, host 329, engine 771,
  all passing.
- One UI test of timing on the plane failed once before the tests were written and passed
  alone.
- The slow tests were not run. Nothing was run for real: no limit was set on a repository,
  no task stopped at one, and the page was not looked at in a browser.

## What verification found

Every step held. No fault of high weight. Mended after, and not read again: a
configuration unreadable for a moment ended a running task; two allowing at once could
lose one; the page ran git each time it was drawn; the task's summary called going on
"raised the budget by 0"; the Desk was told a stop at the limit was a stop for budget.
The rest is listed in the plan as known limits.

## Decisions

The human's: weights; no limit means cost is not minded; eight-hour chunks from midnight;
everything on a provider stops, with a move to allow more. The author's, open: limits and
not accounts; a stop at the limit recorded as a budget stop with the period's end; tokens
read from the cache count as tokens in; a stopped task is resumed by hand.

## Not done

- Scopes. Tokens out weighing more than tokens in. Starting a stopped task again when the
  period ends.

## Friction

- **The design moved while being decided, usefully.** Accounts with transfers were proposed
  and recorded, then replaced by limits counted from the logs once a period was wanted. The
  plan kept both, so the change is on the page.
- **A scan caught the page reading the clock.** The time now comes from the feed. The rule
  cost a few minutes and kept the layers apart.
- **A patch replaced one line too many.** Taking parameters off a component by pattern also
  took them off its neighbour's line; the build did not notice, the diff did.
- **Much was built before any of it was tested.** Tests and the check came after both
  halves, to keep one build running at a time. The check found nothing structural, which
  was luck as much as care.
