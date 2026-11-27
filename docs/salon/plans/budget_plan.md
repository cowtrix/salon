# Budgets: weighted tokens, a period, and where the spending shows

Not yet a plan of work. It records what has been decided and what is open; steps are
written once the open points are closed. `plans/scopes_plan.md` rests on it: a Desk hands
work down out of a budget.

## Why

The human, 2026-11-27, on agents giving each other work: "agents dispatching could be fine
if we just have a shared token budget - i.e. an agent can only allocate a portion of its own
budget to the subagent, not conjure token budget from thin air."

And, the same day: "In our model profile we should perhaps have a token weighting number
which embeds some level of knowledge about the relative token cost of that model. And I
think if it is unlimited, we are saying we don't care about token cost. That being said, we
should have a prominent place in our UX where we can see the historical token allocation in
a provider/model breakdown, and we should consider placing a budget on the salon project so
that we can verify it. The question is also what time period the budget is for - hourly,
daily?"

## Decided

- **A model carries a weight**, its cost for each token beside the other models'.
- **No budget means cost is not minded.** Nothing is held back for want of one, handing
  work down included.
- **The spending is shown prominently**, over time, by provider and model.
- **Salon's own repository is given a budget**, so that the budget is seen to work.

## What the code shows

- `salon.json` holds `models` as a name and the provider's id for it, and one `budget`: a
  number of tokens for each task, 0 for none. `salon budget` raises one task's.
- A task stops for budget after the step that crossed it (`Planner.OverBudget`).
- A task's log holds the model of each attempt and the tokens of each, in, out and read
  from the cache (`UsageReported`); `TaskView.TokensByModel` already sums them. A
  conversation's log holds the tokens of each turn (`TurnUsage`) and not its model.
- Task logs are in the repository's task folders and are not committed; conversation logs
  are in the machine's data folder. What was spent is known on the machine that spent it.

## Proposed (the author's, open to the human)

- **Limits, not accounts.** A scope has a limit for the period. What it has spent is
  counted from the logs: its own turns, its tasks, and the scopes under it. Work goes ahead
  only while it and every scope above it are under their limits. A Desk sets the limit of a
  scope under it, no higher than its own. Nothing is moved or given back, and a new period
  needs no bookkeeping.
- **The period is the day**, by the machine's clock, unless the repository says hour or
  week. A task's own budget stays, as the most one task may spend.
- **The unit is the weighted token**: a token of a model of weight 1. One weight for each
  model; tokens out and tokens read from the cache are not told apart at first.
- **A page of spending**: by day, by provider and model, by repository and scope, in tokens
  and weighted, from the logs on this machine. A turn's start records its model.

## Open

- The period. Asked calendar day or the last twenty-four hours, the human, 2026-11-27:
  "Perhaps 8 hour chunks, like claude code billing, is the most sensible approach?" Claude
  Code's own window is reported as five hours from the first message, with a weekly limit
  beside it, and is shared with everything else on the account, so salon cannot see where
  it begins. The author's proposal: the period is a number of hours in `salon.json`, 8
  unless told, in chunks counted from local midnight. Not yet confirmed.
- Whether tokens out weigh more than tokens in.
- What stops when a limit is reached: new work only, or work under way at its next step.
