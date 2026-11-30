# Plan execution: a step after another plan's step

2026-11-30. By hand, after approving a landing. The human: "Let's continue with the L tasks".

## What was done

Step L6 of `plans/plan_execution_plan.md`.

- A step that comes after another plan's step is ready once that plan's log has the
  landing of the gate that carries the step, and the commit asked about holds that
  landing's. A step after a whole plan waits for that plan's last landing.
- Met in the repository's branch and not yet in the plan's own, the step makes the plan's
  branch take the repository's in, and it starts once the checks are recorded.
- A gate that comes after another plan's step is reached the same way.
- A step of another plan that was ticked when that plan was approved is met by the commit
  that plan was approved at.
- A plan that waits on another plan is read again at every look, since the other plan's
  log moves with nothing of its own moving.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and what
is known and left.

## Not done

- Revising, rejecting and declining (L3 to L5), and sending back a merged task (L7).
- A plan declined, or a step dropped, that another plan waits on leaves that step waiting.
- `docs/salon/salon.json` still names no `landing`; it waits on the human's word.
- Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier, on the final code: 5,294 passed, none failed.
- Process tier: 1,058 passed and one failed,
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  as before this work. That run was of the code the first verifier read; after the mends
  only the first tier was run. The step's tests are all in the first tier.
- Two verifiers, each read-only and on another model (Opus; the author was Fable). The first
  refused: `CLAUDE.md` left out the step ticked at approval, a read of the other plan that
  failed was kept as settled, and two claims had no test. The second refused once, for a
  step ticked at approval being met at a commit that might not hold it; it agreed on a
  second reading that the taking in before any start already prevented that, and passed
  the step with the commit asked for besides.

## Friction

- The first test of a kept read came only from the verifier: nothing failed with the
  flag removed. A test for each thing the code remembers between looks would have found it.
- The second verifier's defect was not reachable, and saying why took less than a third
  verifier would have. Sending the reply to the same verifier kept its reading of the code.
- A plan whose last step is not a gate is refused at approval, which a test's made-up plan
  found before its author remembered it.
