# The Desk's session: a review of sixty tasks, compression, and handing over

Done by hand on 2026-11-29, outside salon, by one author (Fable) with read-only verifiers
on another model (Opus). Plan: `docs/salon/plans/desk_and_dogfooding_plan.md`, sections F
and G.

## What was done

- **A review of the first sixty tasks** from their logs and the Desk's log. Most of what
  cost time was already in a plan; eleven gaps were not. They are section F, with steps R1
  to R12, none begun. Only gaps 1 and 2 were checked in the code.
- **G1.** The Desk's session is given the repository's `compressAt`. Before, the setting
  reached task steps only.
- **G2.** A session that was compressed is given the standing text again at its next turn.
- **G3.** The standing text says when two tasks are independent.
- **G5.** `hand_over`, a fifth tool of the Desk: it writes a note, the session ends with the
  turn, and the next begins with the standing text, the note and the end of the
  conversation. Claude Code's adapter now reads the session's size from the stream, and the
  Desk is told it at each turn once it is large.
- A test of `serve --mock` that a merged task had left failing (it did not list the `queue`
  scene) was mended.

G4 is the user's: set `compressAt`, install, and read the Desk's next turns.

## Checks

Observed on the working tree that was committed:

- `dotnet build`: no warnings, no errors.
- First tier: passed (Core 1252, UI 2906, Engine 365, Host 46, Claude Code 66).
- Process tier, each project alone: Engine 722 passed, Core 103, Claude Code 30, Tools 21.
  Host: 307 of 308 passed; the one failure was the `serve --mock` test above, which passed
  alone after it was mended. The whole Host project was not run again after that.
- The slow and live tiers were not run. No turn was given to a real Desk.

## Friction

- **The verifier earned its keep, and so did running what it could not.** It found a test
  that would fail and two that proved nothing. It was right about the failing test, and I
  had reported the Desk tests as passing: my filter matched the file's name, and the tests
  are in a class of another name, so they had not run. A count that did not go up was the
  only sign.
- **A check of the first tier alone lets the process tier rot.** The `queue` scene's task
  merged with a process-tier test broken, and nothing said so until this run. This is
  section F's point on what a task's check leaves out, seen again.
- **One more flaky UI test**, for R9:
  `ProposalViewTests.While_an_answer_is_awaited_both_buttons_are_off_and_a_second_submit_is_not_sent`
  failed once and passed unchanged.
- **One dotnet at a time made the process tier slow to reach**: about seventeen minutes of
  waiting across the projects, with a ten-minute ceiling on one command, so the tier had to
  be run a project at a time.
- **The fake provider picks a reply by a word anywhere in the message.** A new session's
  message holds the standing text and a recap, so "one" matched in turns it was not meant
  for. Scripts for conversations that begin again need words found nowhere else, and the
  later turn's reply listed first.
- **Stage 0 did what salon's gate does not**: the plan was written before the code, the
  user's words were put under the question, and each step was ticked only after a second
  model read it.
