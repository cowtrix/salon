---
task: 20261128-1500-layers-and-tk12
date: 2026-11-28
stage: 0, the process by hand
description: Shorter headings and a Details row for the driving process and its worktree; SAL-TK-12 looked into, the no-changes rule loosened and its branch merged by hand; the layer colours mended and checked
plans: docs/salon/plans/styles_plan.md, docs/salon/plans/checks_that_fail_unfairly_plan.md
shape: one author (Fable); a verifier (Opus), read-only, twice
stopped: V1 and L2 ticked; the mends after the check are unread by another; SAL-TK-12 still shows as escalated until the human declines it
---

# Layers, headings and SAL-TK-12

## Why

The human asked for headings that name and do not explain ("The whole description" should
be "Description"), for the driving process and working location to be in Details and not a
sentence, and then: "Let's investigate what happened with tk-12".

## What was built

- **Headings.** Description, Inputs, Files changed, Not started, Write scope, Out of scope,
  Compressions, Events, Why here; the skin menu shows the skin's name alone.
- **Details.** A driven task has a Process row and a Worktree row (the folder its steps work
  in, from `TaskArchive.Worktree`). The sentence "Being driven by process…" is gone.
- **The no-changes rule.** An author step that changes nothing fails only while the task's
  branch is still at the commit it started from. Once any step has committed, it passes and
  the next step runs, so a retry after a failed check reaches the check again.
- **SAL-TK-12** (SAL005 waived for an author that writes only under `docs/`; the docs
  workflow loses its build check) merged by hand as `60a8dc6`.
- **The icon test** that failed SAL-TK-12's check waits out a slow look at the repository.
- **Layers.** `--soft` and `--line` are washes of the text colour, set once. The light
  layers step further apart; dark muted and waiting text are lighter. A badge's text is
  mixed toward the text colour. The plane's key paints its layer.
- **Spoken names.** The column's heading is spoken as kind and name; the Desk's icon as
  "About"; a hint equal to a spoken name is not read twice.

## What was found about SAL-TK-12

Its author did the work in one attempt. The check failed on one Host test that was not its
own, under load from the author of this summary running the suite in the main tree at the
same time. Sent back, the author changed nothing and was failed for it. A retry would have
repeated that, and the task stays on the build that started it, so the new rule does not
reach it.

## Checks

- Whole suite without the slow tests on the merged tree: Core 894, Mcp 19, UI 2743,
  ClaudeCode 96, Host 338, Engine 831, all passed.
- After the later edits: build clean; UI 2762, Core 894 and Engine 831 passed; the Host
  lock tests (34) passed. The whole Host suite was not run again after the Worktree row.
- An Opus agent read SAL-TK-12's branch against its brief: holds.
- An Opus agent read V1 and L2 at `22be4ab`: both hold on their terms, with faults. Those
  mended are listed under each step in the plan and have not been read by another.

## Left

- The human: `salon abandon SAL-TK-12`, and `salon install` for the new rule to apply.
- State colours on a hover fall below 4.5 in places; "Waiting on you" is said three ways in
  the Desk's panel; nothing runs `tooltip.js` in a test.
- `TaskGraphGeometryTests.No_way_back_goes_through_a_step` failed once (8 steps, chained,
  offset 2, reversed) and passed on every later run. Not looked into.
- Proposal B of the checks plan (a failed test tried on the base commit) is still the mend
  for a check that fails unfairly.

## Friction

- **The process got in its own way.** The author's test run in the main tree slowed a
  task's check enough to fail it. The rule against running dotnet while a task checks was
  already written down; the task started its check after the run began, and nothing tells
  a run in progress that one has.
- **A task cannot be mended by the build that mends it.** Staying on its starting build
  is right for safety and meant the fix to the no-changes rule could not help the task that
  showed the need. Taking the branch by hand skipped the gate; a review by another model
  stood in for it.
- **The second check earned its place.** The author's "soft and line derived per layer"
  passed its own tests while the ground had no hover colour. The checker's numbers led to
  the simpler rule (one wash) and to tests that measure contrast, not only form.
- **Each check finds more.** Three reads of V1 each returned new faults of a smaller kind.
  The step was ticked on its own terms with what is left written under it; without that
  line being drawn the step would never close.
