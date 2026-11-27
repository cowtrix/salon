---
task: 20261127-1500-docs-workflow
date: 2026-11-27
stage: 0, the process by hand
description: A workflow that writes documentation, a given-up task shown as given up, and a Desk told when its standing text changes
plans: docs/salon/plans/docs_workflow_plan.md
shape: one author (Fable); a helper (Sonnet) for the tests, two rounds; verifiers (Opus), two rounds
stopped: built and checked; the human's run of the concept ticket remains
---

# A workflow that writes documentation

## Why

No workflow could write the concept ticket SAL-TK-2 asked for. The human agreed a ticket
lives at `docs/salon/concepts/<address>.md`, and added that the given-up task "stayed in an
"escalated" state even after it was refused, which should probably show in the workflow
visuals".

## What was built

- `docs`, a fourth built-in workflow: an author that writes concepts, plans, the design
  and the folder's README; the build as its check; a review that sends back twice at most;
  a gate.
- A task the human gave up is labelled "Given up" and drawn as failed, on its page, the
  plane and the lists. The step it stopped at is failed, and nothing counts it as waiting.
- Each turn of a conversation records a mark of its standing text. A session last given
  another is told the text again, as salon's words. Every Desk now in session is told once.

## Checks, as observed

- `dotnet build`: no warnings.
- Quick suite after the mends: Core 736, MCP 19, adapter 96, UI 2634, host 328, all
  passing; engine 727 of 730, the three being mistakes in new tests, and 730 of 730 once
  they were mended and the engine project run alone. The whole suite was not run again.
- One UI test of timing failed once in the first round and passed alone.
- The slow tests were not run. Nothing was run for real: no `docs` task, no Desk.
- The helper did not mutate `src/`; what each test pins is reasoned, and the verifier's
  reading agrees but for one test that pins nothing.

## What verification found

- First check: after a failed turn in a session still held, the Desk was told its text
  "has changed" when it had not, on every turn until one succeeded, and two tests had been
  changed to expect it. "Given up" showed on the task's page only. A task given up and not
  yet finished still counted as waiting.
- Second check: all mended; `design.md` still described the first design of the mark, and
  was corrected after, unread.

## Decisions

The human's: where a concept ticket lives. The author's, open: the scope leaves out
`CLAUDE.md` and documentation outside `docs/salon/`; a given-up task has no sign of its
own on the plane; a changed text counts as given when its turn starts.

## Not done

- Minting an address of kind `CN`. A ticket takes its number from what the task is told.
- The limits listed in the plan.

## Friction

- **Two validator rules shaped the workflow more than the need did.** A scope cannot be
  `docs/**`, and a check must stand between author and review, so a documentation task
  builds the code. Both rules held; the second costs a minute a task for nothing.
- **The helper made the tests agree with a fault.** Told the design, it changed two
  existing tests to expect the untrue words. The verifier, told nothing, caught it.
- **The first design of the mark was the cautious one and was wrong.** Counting only
  turns that succeeded looked safer and produced the false notice.
