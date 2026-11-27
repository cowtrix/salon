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
- **The period is eight hours, in fixed chunks from local midnight.** Asked calendar day or
  the last twenty-four hours, the human, 2026-11-27: "Perhaps 8 hour chunks, like claude
  code billing, is the most sensible approach?" Claude Code's own window is reported as
  five hours from the first message and is shared with the whole account, so salon cannot
  follow it. Asked fixed chunks or chunks begun by the first spending, the human,
  2026-11-27: "Fixed eight-hour chunks from midnight sounds good." The number of hours is
  in `salon.json`, 8 unless told.
- **At the limit everything on a provider stops, and the human may allow more.** Offered
  that, or stopping only what agents start, the human, 2026-11-27: "Everything on a
  provider, with the allow-more move". No task starts, a task under way stops before its
  next step and waits, and no Desk turn is given, the human's own included. Allowing more
  is for the chunk under way, and is kept on the machine.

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
- A task's own budget stays, as the most one task may spend.
- On a day the clocks change, the last chunk is an hour short or long.
- **The unit is the weighted token**: a token of a model of weight 1. One weight for each
  model; tokens out and tokens read from the cache are not told apart at first.
- **A page of spending**: by day, by provider and model, by repository and scope, in tokens
  and weighted, from the logs on this machine. A turn's start records its model.

## Open

- Whether tokens out weigh more than tokens in.

## Steps (a draft: C waits on what stops at a limit)

- [ ] A1 `salon.json` gives a model as its id, or as its id and a weight; a weight is 1
      unless given and must be above nothing. A task's start records the weights it began
      with.
- [ ] A2 A turn's start records its model, and a conversation's log gives its tokens by
      model.
- [ ] B1 In `Salon.Core`, what was spent is told from logs alone: each spending with its
      time, provider, model, tokens in, out and from the cache, and its weighted count.
- [ ] B2 The chunk a time falls in is told from the time, the hours and the machine's
      offset, with no clock read in `Salon.Core`.
- [ ] C1 `salon.json` takes a limit of weighted tokens for the period, and the hours.
- [ ] C2 Over the limit, what stops is what the human decided.
- [ ] C3 The page and the CLI say that a limit was reached, what was spent and when the
      chunk ends.
- [ ] D1 A page of spending, reached from the header: by chunk and day, by provider and
      model, by repository, in tokens and weighted, against the limit where one is set.
- [ ] E1 (human) Salon's own repository is given a limit, and it is seen to stop work.
