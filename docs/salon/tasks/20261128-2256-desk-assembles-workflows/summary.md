---
task: 20261128-2256-desk-assembles-workflows
date: 2026-11-28
stage: 0, the process by hand
description: The Desk may assemble a workflow for a task: the tool takes steps, the preview shows them, approval runs them, and the Desk is told the parts
plans: docs/salon/plans/desk_workflows_plan.md
shape: one author (Fable); a verifier (Opus), read-only, three times
stopped: T4 to T7 ticked; T1b and T8 are the human's
---

# The Desk assembles a workflow

## Why

The human: "the desk should be aware of the workflow components and seek to construct them
either from that set of templates, or from scratch". T1 to T3 made the parts; nothing used
them.

## What was built

- **T4** `propose_task` takes `steps` and `loops` in place of a workflow's name. Salon
  assembles them, gives the workflow its id, and refuses with the reasons what cannot run.
  What passes is kept on the proposal.
- **T5** The preview shows an assembled workflow as one line a step, then its loops. A
  named workflow shows its name as before.
- **T6** On approval the launcher writes the stored workflow to a file and the task runs it.
- **T7** A Desk whose repository names territories is told the steps, what it may set, the
  rules, and to take a workflow that fits before assembling one.
- **A rule added on the way**: an assembled author must name a territory.

## Checks

- Fast suite after the last code change: Core 1076, UI 2819, Engine 925, Host 343,
  ClaudeCode 96, Mcp 21, all passed. The last change after it was two sentences of the
  Desk's text and their test; Core ran again, 1076 passed.
- `PlaneModuleTests.Disposing_the_plane_stops_the_module` failed once in a full run and
  passed alone and in two later full runs. Not looked into.
- The slow tests were not run.
- Opus read the work three times. T4, T5 and T6 held at the first. T7 did not hold twice;
  the third read left two sentences wanting, which were added and not read again.

## Left

- T1b: salon's own `salon.json` naming `code` and `docs`. Until then its Desk is told
  nothing of assembling.
- T8: a real Desk asked for a task no workflow fits.
- What the checks left is under T7 in the plan.
- A broken surrogate in `steps` given as text is handed on, not thrown; the MCP test
  client cannot send one, so no test covers it.

## Friction

- **The Desk's text took three reads and still was not whole.** Each read found rules the
  code enforces and the text did not say. Asking the third reader to match every refusal
  in the code to a sentence is what closed it; that should have been the first question.
- **A read of the text found a fault in the code.** An author with no territory was
  accepted by the assembler and by its earlier check; it surfaced only when a sentence
  had to be true of it.
- **Splitting a test with a patch moved a line into the wrong test**, caught by the build.
- **The full suite takes ten minutes**, so after small mends only the touched projects
  were run until the end.
