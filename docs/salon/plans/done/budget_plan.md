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

## What the code showed before

- `salon.json` holds `models` as a name and the provider's id for it, and one `budget`: a
  number of tokens for each task, 0 for none. `salon budget` raises one task's.
- A task stops for budget after the step that crossed it (`Planner.OverBudget`).
- A task's log holds the model of each attempt and the tokens of each, in, out and read
  from the cache (`UsageReported`); `TaskView.TokensByModel` already sums them. A
  conversation's log holds the tokens of each turn (`TurnUsage`) and not its model.
- Task logs are in the repository's task folders and are not committed; conversation logs
  are in the machine's data folder. What was spent is known on the machine that spent it.

## What is built

- **Weights.** In `salon.json` a model is its id, or `{ "id": ..., "weight": ... }`. A weight
  is 1 unless given. Spending is weighted when it is read, by the configuration as it then
  stands: a changed weight re-weighs what was already spent.
- **The limit.** `"limit": { "tokens": N, "hours": 8 }` in `salon.json`, in weighted tokens.
  What a repository has spent in the period is counted from its tasks' logs and its Desk's
  (`SpendingLimit`). At the limit no task starts, a task stops before its next step on a
  provider and waits, and a Desk turn asked for is refused with the reason.
- **Allowing more.** `salon allow <tokens>` in the repository, or "Allow more" on the page
  of spending, for the period under way. Kept in `allowed.json` in the machine's data
  folder.
- **Going on.** A task stopped at the limit goes on with `salon resume`, or "Go on" on its
  page, once the period has ended or more was allowed. Nothing starts it again by itself.
- **The page.** `/usage`, linked from the sidebar as Spending: each repository against its
  limit in the period now, then by model, by repository and by day, for today, seven days
  or everything.
- A task's start records its provider; a turn's start records its provider and model.

## Decisions taken by the author, open to the human

- Limits, not accounts: nothing is moved or given back, and what is spent is counted from
  the logs.
- A stop at the limit is recorded as a budget stop that says when the period ends, and
  drawn as "At the limit". It has no outcome of its own.
- The unit counts tokens in and out, as a task's budget does.
- **Tokens read from the cache are not counted**, in a budget, a limit or anything shown.
  The human, 2026-11-29: "make our token count not show cache hits (as this is more the
  figure people use for token usage, it seems?)". The log still records them
  (`CachedInputTokens`), so the choice can be undone without losing anything. Tokens
  written to the cache are counted as tokens in.
- **The weights in salon's own `salon.json` follow the provider's price**, with the
  `strong` model at 1, set 2026-11-29 from the first-party prices per million tokens in
  and out: Haiku 5.5 $0.10 / $0.50 (0.05), Sonnet 5.5 $2 / $10 (1), Opus 5.5 $4 / $20 (2).
  Out costs five times in for each of the three, so one weight for each loses nothing.
- One weight for a model, whichever way the tokens go.
- Periods are counted in hours passed since local midnight. On the day the clocks go
  forward the last is an hour short; on the day they go back a fourth, of one hour, ends
  the day.

## Known limits

- A task waiting at the limit is not started again when the period ends: someone resumes
  it.
- The limit is checked before a step and before a turn, so a repository ends over it by as
  much as the last step or turn spent. Tasks running side by side each pass the check.
- Logs from before this was built name no provider, and a Desk's name no model: the page
  says "not recorded", and a Desk's old spending weighs 1.
- The page counts from what the server has read, the limit from the logs themselves: the
  two may differ for a moment.
- The Desk is counted against the limit only for a repository on the machine's list.
- Spending is known on the machine that spent it.
- A Desk turn refused at the limit is not given when the limit lifts: what was said is
  answered with the next thing said.
- What was allowed is matched to a period by its start. Changing the hours within a period
  may lose it or carry it to a period of another length.
- From a linked working tree, `salon allow` and a task do not find the listed repository's
  Desk or what was allowed for it.
- The page's "This period" is hidden until something has been spent, shows an eight-hour
  period for a repository with no limit, and lists thirty days at most without saying so.
- A step that is stopped, times out or is begun again after a restart reports no usage, so
  what it spent is counted against no limit. Seen in SAL-TK-26, 7 and 8.
  `desk_and_dogfooding_plan.md`, section F, step R7.
- Nothing tests `salon allow` itself, the page's command behind "Allow more", or that the
  Desk's turn is refused from the CLI: each is tested one layer in.

## Open

- Whether tokens out weigh more than tokens in.
- **The provider's own limit.** Raised 2026-11-29 from
  `research_notes/Multi agent coding orchestrator lessons/orchestrator_inc_agent_orchestrator.md`.
  Salon's limit is salon's. Nothing in `src/` handles the case where Claude's plan limit is
  reached in the middle of a step, so the step most likely fails and the task escalates for
  a reason that is not the work's. Orchestrator.inc reads the reset time from the provider,
  waits, checks again every 5 minutes, and resumes. Proposed: the provider adapter reports
  "limited until T" as a kind of its own, and the driver stops the task as it stops at
  salon's limit, recording T. The stop does not count against a loop. Unlike salon's own
  stop, the task goes on by itself at T (see "Known limits", first item). Not yet seen in a
  task's log, so what Claude Code says when the limit is reached is to be found first.
  - 2026-11-29, two more sources, both in the same folder. Gas Town matches Claude Code's
    usage-limit messages with a list of patterns (`internal/daemon/usage_limit.go`, L15-23
    in `gastown_and_beads.md`), a place to start. Codex holds a limit as data internally:
    a reset time and percentages used. Its headless JSON output turns that into a sentence
    in local time ("try again at 3:15 PM") (`openai_codex.md`). So the adapter should parse
    T into a time once, and the driver should never read it out of text.
- **A limit inside a step.** The Claude Code adapter reports a step's usage once, when the
  step ends (`ClaudeStream.Finish`). So no limit can stop a step part way, a step that is
  killed reports nothing (`desk_and_dogfooding_plan.md`, R7), and a spawned child could not
  be charged to its parent as it spends (design section 10, "What others got wrong").
  OpenHands checks cost after every model call. Whether Claude Code's `stream-json` carries
  usage on each assistant message is to be found first. (`openhands.md`.)

## Status

Built and checked 2026-11-27. One check on another model verified every step and found no
fault of high weight; what it found of middle weight was mended after and is unread. E1 is
the human's.

## Steps

- [x] A1 `salon.json` gives a model as its id, or as its id and a weight; a weight is 1
      unless given and must be above nothing; a limit is tokens above nothing and hours
      from 1 to 24, 8 unless given.
- [x] A2 A task's start records its provider, a turn's start its provider and model.
- [x] B1 In `Salon.Core`, what was spent is told from a log alone: each report with its
      time, provider, model and tokens in, out and from the cache.
- [x] B2 The period a time falls in is told from the time, the hours and the zone, with no
      clock read in `Salon.Core`: fixed chunks from local midnight.
- [x] C1 At the limit no task starts; a task stops before its next step on a provider,
      with the period's end recorded, and waits; a Desk turn asked for is refused and its
      conversation says why.
- [x] C2 More is allowed for the period under way, from the CLI and from the page, and for
      that period and that repository only.
- [x] C3 A task stopped at the limit goes on with resume once it may, and not before; the
      task's page says which stop it was and offers the move.
- [x] D1 A page of spending, linked from the sidebar: each repository against its limit,
      then by provider and model, by repository and by day.
- [x] D2 `CLAUDE.md` and `design.md` say how a limit is set, what stops, and how more is
      allowed.
- [ ] E1 (human) Salon's own repository is given a limit, and it is seen to stop work.
