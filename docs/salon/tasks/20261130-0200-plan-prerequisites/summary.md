# Plan execution: what it waits on, built

2026-11-30. By hand, in one session. The human: "Let's commit, and then see how much of
this plan we can execute. You can commit as you go."

## What was done

Steps H, R and C of `plans/ideation_and_suggestions_plan.md`, written there the same day.
None of `plans/plan_execution_plan.md`'s own steps is begun: each needs these first.

- **H, plans salon can read.** A step has an address (`SAL-PL-1a`). A plan's steps are
  read from its document, one line each, with what each comes after and its marks. A plan
  is checked alone and with the others. `salon plan check` prints what is refused.
- **R, a limit on running tasks.** `running` in `salon.json`, 3 unless given. A task over
  it waits its turn before its next agent step or check and shows `waiting to start`.
  `landing` and `escalation` are read and held for the execution plan; nothing uses them
  yet.
- **C, a task knows its steps.** `salon task … --steps SAL-PL-1b,SAL-PL-1c` records them
  in the task's first event, its state and view, and the Desk's line.

`CLAUDE.md` and SAL-CN-1 say what was built.

## Not done

- F2a and F2b, a task brought up to date: the last thing the execution plan waits on.
- `design.md` does not yet say any of this.
- `salon start` and the page's Start pass no steps. C1 claims only `salon task`.
- A mend for a plan's branch going ahead of other waiting tasks, which needs plans.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier: all passed on the last run but one UI test,
  `TaskGraphGeometryTests.Ways_back_that_are_nested…`, which failed once inside
  AngleSharp and passed on three reruns. This work changes nothing under `Salon.UI`.
- Process tier, run once, before the last two rounds of mends: all passed but
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  which expects a list of tools without `fetch`. That is from an earlier merged task, not
  this one. The process tier was not run again after the mends.
- Each step was put to a read-only verifier on another model (Opus; the author was
  Fable). The plan says which steps are ticked.

## Friction

- Verification earned its cost. Four rounds found: checkbox lines dropped without a word,
  fences of two kinds closing each other, marks lost when a step's line wrapped, two
  waiting tasks that could each wait on the other for ever, and a driver that would crash
  where it should go on. None was caught by the author's own tests.
- The most serious fault was found by a test, not a reader: reading another task's log
  the plain way holds the file from its driver, whose next line then fails. The log must
  be read shared (`EventStore.ReadFrom`).
- H2 took four rounds because "is every checkbox reported" has no end in markdown. The
  last round was asked a narrower question: would a person writing a plan here lose a
  step unreported. A step's wording should say where its edge is.
- The process tier takes ten minutes and holds the build output, so nothing can be built
  while it runs. Work was written blind in that time and built after.
- A shell heredoc turned `\n` in test source into line breaks twice. Scripts of edits now
  go in a file.
