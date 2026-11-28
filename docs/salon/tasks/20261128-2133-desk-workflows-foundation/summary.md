---
task: 20261128-2133-desk-workflows-foundation
date: 2026-11-28
stage: 0, the process by hand
description: The ground for a Desk that assembles workflows: territories in salon.json, a library of steps, and assembling a workflow from them; SAL-TK-17's escalation looked into and two tests mended
plans: docs/salon/plans/desk_workflows_plan.md, docs/salon/plans/scopes_plan.md, docs/salon/plans/checks_that_fail_unfairly_plan.md
shape: one author (Fable); a verifier (Opus), read-only, five times
stopped: T1 to T3 ticked; T1b is the human's; T4 to T8 not begun, so the Desk can do nothing new yet
---

# The ground for a Desk that assembles workflows

## Why

The human: "the desk should be aware of the workflow components and seek to construct them
either from that set of templates, or from scratch, depending only on the suitability to
the task at hand." Then, of what a step is: "The Desk only assembles them". Of where a step
may write, named territories were agreed, "though refer to existing patterns around scope".

## What was built

- **T1** `salon.json` reads a `scopes` section: named territories with paths, nested. One
  that overlaps a sibling, reaches outside its parent, takes in a protected path or repeats
  a name is refused.
- **T2** `StepLibrary`: eight steps, each with its kind and what its agent is told. The
  four built-in workflows name them and load as they did.
- **T3** `Assembly.Build`: a document that only names library steps becomes a workflow, or
  a list of what is wrong. A step writes where its territories are, a check step runs
  every check the repository has, and the result must pass the validator and preflight.
- **Before these**, SAL-TK-17: it escalated on three tests in three checks, one its own.
  Two Host tests that failed under load were mended (`dc59a13`).

## Checks

- Fast suite after T3, before its mend: Core 1040, UI 2813, Engine 904, Host 338,
  ClaudeCode 96, Mcp 20, all passed. After the mend, Core alone: 1057 passed.
- The slow tests were not run.
- Opus read each step: T1 did not hold, was mended and held; T2 held with its wording
  narrowed; T3's rules held but it threw on unreadable text, was mended and held. What
  each left is under the step in the plan.

## Left

- T1b: salon's own `salon.json` naming `code` and `docs`, the human's to write.
- T4 to T8. Nothing in `src/` calls `Assembly.Build` yet.
- The two test mends were not seen under load.

## Friction

- **The plan's steps were wrong twice and the code was the cure.** T3 was written as new
  validator rules; building it showed the rules belong in assembling, where they hold by
  construction. Two "gaps" the plan listed were already closed (a check must name a check;
  two levels on one model). Reading the validator whole before writing steps would have
  saved both.
- **Every first check found a false acceptance.** T1 and T3 each passed the author's own
  tests and failed an adversarial read. Asking the verifier to take the attacker's side,
  with a list of what to try, is what found them.
- **The guard against building while tasks run read an escalated task as checking**, and
  blocked for nothing; it also cannot see an author's own test call, so one whole run took
  31 minutes beside a task's.
- **A backslash was lost between the patch script and the file** when the script was
  written inline. Scripts written as files kept them.
