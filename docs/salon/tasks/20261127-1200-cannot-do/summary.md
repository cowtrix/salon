---
task: 20261127-1200-cannot-do
date: 2026-11-27
stage: 0, the process by hand
description: Steps that fail without an error, an agent that can refuse, stopping a running task, and installing from any folder
plans: docs/salon/plans/cannot_do_plan.md
shape: one author (Fable); a helper (Sonnet) for the tests, four rounds; verifiers (Opus), two rounds
stopped: built and checked; the human's run of it remains, and four questions
---

# A step that cannot do its work

## Why

SAL-TK-2 asked for a concept ticket under `docs/`. Every workflow writes `src/**` and
`tests/**` only. The implementer said so in eight seconds, its step passed, and the task
went on through two nine-minute checks and a review of nothing. The human: fail it when
nothing changed, let "I can't do this" go back to the Desk, and "there's also no way for
the user to cancel a workflow". Before that, in the same sitting: "we don't want to install
directly from the active build repo".

## What was built

- An author step that changes nothing fails. An agent can call `cannot_do` with a reason:
  the step ends blocked, nothing it wrote is kept, and the task escalates at once.
- `salon abandon`, and "Stop task" on the page, end a running task: the driver and what it
  started are ended, the step is recorded as stopped, the task as given up.
- The Desk is told where each workflow writes, to propose nothing outside all of them, and
  what a blocked task means.
- `salon install [<commit>] [--from <path>]` runs in any folder and remembers where salon's
  repository is. `CLAUDE.md` now says to install with the installed build, which builds
  nothing in the working tree.
- A fault of the day before: the bar asked a disposed service provider for the world feed
  when a prerendered page was torn down. Mended, untested.

## Checks, as observed

- `dotnet build`: no warnings.
- Quick suite before the last mend: Core 705, MCP 19, adapter 96, host 373 (slow included),
  engine 713, all passing; UI 2622 of 2623, the one a test of timing that passes alone.
- After the last mend: the 38 stop and cannot-do tests of engine and host, passing. The
  whole suite was not run again.
- Three tests failed once and passed alone, on different runs: two of the page's
  double-press tests, and the one that starts drivers at once.
- Nothing was run for real. No task has been stopped or blocked outside a test.

## What verification found

- First check: `abandon` ended whatever held the task's lock before asking whether the task
  could be abandoned, so a decision under way at a gate could be cut off and the abandon
  then refused. The stopped step had no end and showed as running. An install from a
  working tree added to the repository built the main tree's commit. `CLAUDE.md` claimed
  more than was so.
- Second check: all of that mended; a read of the log that could shut out the driver's
  writing, mended since and unread; and that a Desk in session never sees new standing text.
- The author's plan said nothing told the Desk of an escalation. It is told at its next turn.

## Decisions

The human's: the writing step fails, not the check. The author's, open: an attempt sent
back that changes nothing fails like any other; the Desk proposes a replacement and
abandons nothing; a stopped task ends as escalated and given up, with no outcome of its own;
at a gate the way out stays rejecting.

## Not done

- A workflow that can write documentation, so that SAL-TK-2's work can be done at all.
- A way to give a Desk in session its new standing text.
- Whether an escalation should start a turn of the Desk.
- Restarting the server after an install.

## Friction

- **The task that showed the fault cannot use the mend.** It runs on the build that started
  it, which cannot be stopped, and its Desk keeps the text it began with. Pinning a task to
  its build is right, and it means a mend to stopping arrives one task late.
- **The author's first account of the Desk was wrong** and went into a plan and a message
  to the human before the code was read. It was caught by reading, an hour on.
- **Every round waits on the human's own task's checks.** One build at a time on one
  machine made a day of four helper rounds.
- **The first check again found what the author would not have**: kill-then-refuse came
  from writing the stop before the test of whether to stop.
- **A deliberate rule broke seventeen tests at once**, and one change to a shared helper
  mended them. The checker judged it honest; it is the kind of mend that could hide a fault.
