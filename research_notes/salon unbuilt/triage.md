# Triage tiers

Proposals from 2026-11-24 and 2026-11-25. No plan owes them (choice 152 of SAL-TK-548,
2026-12-18). Triage decides the shape of the workflow and the model of each step; model choice is
in `model-profiles.md`.

**What exists:** built-in workflows `direct`, `light`, `reviewed`, `docs` and `plan`, and a Desk
that may pick or assemble one. The validator refuses an author that changes files with no later
review. Not built (checked in `src/` on 2026-12-18): tiers as such, floors, promotion, a record of
the choice, and a confirmation step in place of review.

## Tiers

| Tier | Shape | For |
|---|---|---|
| 0 | One executor, the driver's checks, the orchestrator confirms no side effect | A typo in a translation string, prose |
| 1 | One executor, then review by a different model | Small contained changes |
| 2 | Plan, implement, spec-derived tests, review | Features, unclear requirements |
| 3 | Several tier-2 tasks against one plan, with a review across them | Long work |

Tier 3 is largely what plans with landings now do.

## Unverified work

**Decided 2026-11-24:** a workflow may end without a verifier only for a task with no chance of
introducing bad behaviour, such as a typo in a translation string. Renames and configuration can
change behaviour, so they start at tier 1.

**Decided 2026-11-25:** the orchestrating agent judges this per task and confirms afterwards. It
judges the task free of side effects; the executor returns a short account; the orchestrator reads
the account **and the diff** (the agent's addition, open to objection) and confirms, or the task
is promoted to a reviewed workflow. A project may write down a list of safe paths, which informs
the judgement and which the validator does not read. The confirmation is a `Verify` step with a
narrow question, so every change is still verified by someone other than its author.

## Proposed rules

- **Shed planning before verification.** Tier 1 drops the plan and the clarifier, not the check.
- **Deterministic floors.** Path rules (auth, migrations, payment, CI config) and size rules set a
  minimum tier the designer may raise and never lower. Floors would be set in `salon.json`.
- **Promote on evidence.** A tier-0 diff over its declared size or outside its scope promotes the
  task.
- **Record the call** and its outcome in the log, and in the task summary with why, so rules can
  be tuned from real misjudgements.
- **Spend strong models on planning and review**, which were under 10% of one task's spend.

## Where a task runs

**Raised by the person 2026-11-25:** the orchestrator sends long or conflicting work to a worktree
and may run short work in the main tree. Every step runs in a worktree today.

**Open:** how, in the main tree, a failed or out-of-scope step is discarded beside the person's own
uncommitted changes, and whether the driver commits there. It needs its own plan. A task there has
no branch, so its outcome record must say where it ran.
