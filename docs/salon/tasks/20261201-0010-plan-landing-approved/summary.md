# Plan execution: approving a landing

2026-11-30. By hand, after the landing's checks. The human: "Let's continue with the L tasks".

## What was done

Step L2 of `plans/plan_execution_plan.md`.

- `salon plan show <address>` says where an approved plan stands and what waits. When a gate
  is shown, the difference the landing holds is written to `landing-<gate>.diff` in the
  plan's folder.
- `salon plan decide <address> approve` records the approval, ticks the gate in a commit on
  the plan's branch, moves the repository's branch up to it, and records the landing as
  merged. The steps after the gate then start.
- Where the repository's branch has moved since the gate was shown, the approval stands
  while the server takes it in and runs the checks again, and the server lands the plan if
  they pass. A failure, a conflict, or a plan's branch moved by hand ends the approval.
- A merge cut off before it was recorded is found and recorded by the server.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and what
is known and left.

## Not done

- Revising, rejecting and declining (L3 to L5), and a step after another plan's landing (L6).
- The gate on the page, and a plan's summary when its last landing is merged.
- `docs/salon/salon.json` names no `landing`. The human allowed the edit; it was not made,
  since the installed build refuses a check marked for landings and one test of the process
  tier fails. It waits on the human's word.
- `design.md` says none of this yet. Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier, on the final code: 5,292 passed, none failed.
- Process tier: 1,058 passed and one failed,
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  as before this work. That run was of the code the first verifier read. After its mends
  the sixteen tests of `PlanRunnerTests` and `PlanCheckTests` were run again and passed, and
  after the last mend only the first tier was run.
- Two verifiers, each read-only and on another model (Opus; the author was Fable). The first
  refused: an approval that did not merge at once outlived a commit made by hand on the
  plan's branch, so work nobody saw could land. The second passed the step and named a
  stall, a gate ticked by hand while an approval waits, which was then mended with a test;
  no verifier read that mend.

## Friction

- An approval was first kept as the gate's letter. It had to be the commit as well: what a
  person approves is what they were shown, and only salon's own taking in may move it. The
  event recorded the commit from the start and nothing read it, which the verifier saw.
- A bash heredoc mangled a script of edits with apostrophes in it; scripts of edits go in a
  file.
- Twelve minutes of process tier with the build output held is now the longest part of a
  step. Running it beside the verifier, on the code the verifier reads, keeps it to one run
  where the verifier passes and leaves the mends after it checked by less.
