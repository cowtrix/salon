---
run: 20261124-2150-engine-foundations-plan
date: 2026-11-24
stage: 0 (process by hand)
task: Write the first plan, for the engine foundations
plan: docs/salon/plans/engine_foundations_plan.md
shape: author, independent cold read, revise, human gate
outcome: awaiting human approval of the plan
---

# Engine foundations plan

## Steps

| Step | Who | Model | Result |
|---|---|---|---|
| Write the plan | Session agent | Fable 5.2 | Plan with 23 steps |
| Cold read | Fresh-context, read-only agent | Opus | 5 blocking findings, 7 lesser |
| Revise | Session agent | Fable 5.2 | All 12 folded in; 25 steps |
| Approve | Human | | Pending |

The cold read used about 82,000 tokens. The session agent's share was not measured.

## What the cold read caught

Blocking:

1. No definition of where configuration comes from (models, check commands, protected paths,
   budget).
2. `SAL003` had no defined meaning for glob against glob, nothing enforced protected paths at
   run time, and the built-in templates' scopes were unspecified.
3. Committing a step was not tied to an event, so a resumed run could lose or duplicate work.
4. The fake provider needed an attempt number the provider contract did not carry.
5. Default `git status --porcelain` output is wrong for a scope check (collapsed directories,
   quoted paths, renames).

All five would have surfaced during implementation as a stuck implementer or a test that
could not be written.

## Checks run

None. No code exists yet.

## Files changed

- `docs/salon/plans/engine_foundations_plan.md` (new)
- `CLAUDE.md` (new)
- `.gitignore` (new)
- `docs/salon/runs/20261124-2150-engine-foundations-plan/summary.md` (this file)

## Friction

- **The cold read paid for itself.** Five blocking gaps from one read is a strong argument for
  keeping a plan-review step in the planning workflows, and for the reviewer being told to
  raise a question only when two plausible answers change behaviour.
- **The plan contradicted the design and only the plan noticed.** Writing validator rules
  showed that the design's smallest tier (no verifier) breaks invariant 1, and that committing
  the summary "with the change" cannot work when the outcome is only known after the gate.
  Both are recorded in the plan's Decisions and need settling in `design.md`.
- **The author applied the reviewer's findings without anyone checking the revision.** The
  process as written verifies steps, not plan revisions. Whether a second read is worth its
  cost after a large revision is an open question.
- **This summary was written by the agent it describes**, which the design forbids once the
  driver exists. At stage 0 there is no alternative.
