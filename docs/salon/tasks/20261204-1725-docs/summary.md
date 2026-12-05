---
task: 20261204-1725-docs
address: SAL-TK-182
workflow: docs
steps: SAL-PL-15a.2
stopped: reviewed
started: 2026-12-04T06:25:35Z
ended: 2026-12-04T06:27:10Z
branch: sal/tk-182
base: d0523fa6da57ef5c1c6b3ccae23800807b07c0a4
tokens: 90956
budget: 0
---

# Task 20261204-1725-docs

## Task

> Documentation only, for part SAL-PL-15a.2 of the plan SAL-PL-15: change `docs/salon/design.md` so that sections 8 and 14 say that salon writes `## Friction` in every task summary and what it counts.
>
> Read the plan's document, `docs/salon/plans/SAL-PL-15-friction-recorded-as-it-happens.md`, under "What salon counts", and the code SAL-PL-15a.1 built: `src/Salon.Core/Friction.cs` and the `## Friction` section in `src/Salon.Engine/SummaryWriter.cs`. Say what the code does now: the kinds counted, their thresholds, that an item is one line, that free text from the log stays a quotation, and "None the log has." where there is nothing. Say nothing of what later steps of the plan will build.
>
> Change no other file but `docs/salon/design.md`. Tick SAL-PL-15a.2 with `plan_step` if it is offered.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| write | 1 | claude-sonnet-5-5 | passed: I changed `docs/salon/design.md` so that sections 8 and 14 say salon writes `## Friction` in every task summary and what it counts. I ticked SAL-PL-15a.2 with `plan_step`, which also completes step a. I changed no code and did not run a build or tests. I checked the wording by reading `src/Salon.Core/Friction.cs` and `src/Salon.Engine/SummaryWriter.cs`.  **Section 8** - A new subsection, "Friction in the summary", says each item is one line and that free text from the log stays a quotation, cut at 300 characters for repeated and broken-off calls. It also gives "None the log has.", a table of the nine kinds with what each takes to be counted, and the three thresholds (3 repeats, 4 attempts, 5 minutes). - The summary's body list now includes friction.  **Section 14** - The "Friction" text described a section covering what the process got in the way of, missed and had to work around. It now describes what salon counts from the log and points to section 8. I kept the sentence about reviewing these when a plan closes.  **Other statements in section 8 that friction made untrue** - "Free text appears only as quotation" now lists friction's quotations. - "The summary contains nothing lifted from them beyond the quoted verdicts" now says that `## Friction` also quotes from the event log, which is ignored too. - The open point calling quoted reviewer text "the one place" free model output reaches a committed file now also names step results and the input of a repeated call.  **For the user to weigh:** `## Friction` copies the name and input of a repeated harness call, and the reason for a refusal or failure, from the ignored log into a committed file. If one of those held a secret, it would be committed. The 300-character cut on repeated and broken-off calls does not prevent that, and the secret scan the open point proposes would cover it. | 49924 | d4b3496f |
| review | 1 | claude-opus-5-5 | passed: - Only docs/salon/design.md and the plan's document changed; the plan's document changed only in its tick lines, as plan_step makes them. A.2 is ticked {by SAL-TK-182}. Parent [a] is ticked too, which is right because a.1 and a.2 together make up the whole of it. - Section 8 (docs/salon/design.md:995-1051) agrees with src/Salon.Core/Friction.cs and SummaryWriter.FrictionLine on every point checked. It names all nine kinds and the thresholds Repeats=3, RoundsAttempt=4 and LongWait=5 min, which have no setting. It says each item is one line holding the kind, step and attempt, and salon's words. Items come in the order of their events (OrderBy Seq). Quotations are in quotation marks at the end of the line with line breaks turned to spaces (OneLine). Quotations of repeated and broke-off calls are cut at 300 characters (CallQuoted). The section says "None the log has." when there are no items. Tokens are weighted, and left out when weights is null. - Each row of the kinds table matches the code. That covers the refused grouping by step, attempt and tool with the first reason, and went round counting only the first attempt after a loop, send-back or retry. It also covers what resets nothing new and passed unchanged, waits being acted on through Retried, WaitSet, BudgetRaised or GivenUp, the four sources of stopped, and review finding being a Verify step that succeeded with more than 'pass'. - Section 14 (design.md:1725-1733) now says salon writes ## Friction in every task summary and what it counts, and points to section 8 for what each kind takes to be counted. Neither section says anything of later steps (report_friction, salon friction, the plan summary, the page). - Minor, not failing: the Open point 'Quoted text' (design.md:1077-1080) names a step's result and a repeated call's input as the free model text that can reach a committed file. ## Friction also quotes escalation reasons and the output of a call salon could not carry out. A later edit could say 'such as' or list those too. - Not verified: nothing was built or run, since this is a documentation-only change and I had no shell. | 41032 |  |

## Tool calls

- write attempt 1: `plan_step` 1, 1 refused

## Files reported changed

- `docs/salon/design.md`
