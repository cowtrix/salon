---
task: 20261223-2320-direct
address: SAL-TK-762
workflow: direct
stopped: gate
started: 2026-12-23T12:20:38Z
ended: 2026-12-23T12:33:22Z
branch: sal/tk-762
base: f4f9da8e24c507cc5d79b7b4545aa5929cbb9a17
tokens: 77683
by-model: claude-opus-5-5=24015, claude-sonnet-5-5=29653
budget: 0
---

# Task 20261223-2320-direct

## Task

> Mend one gap in how a Desk draft's claim is given up after a send that did not finish. SAL-PL-68h wrote the code, and SAL-PL-68 has landed.
>
> The fault: `DraftSends.Release` in `src/Salon.Engine/DraftSends.cs` first tries to release the claim where the act's process does not run. Where that process still runs, the write is refused, and the method reads the claim again. If the act's process ends between those two reads, the second read finds the claim still this process's and its child ended, and the method returns (`kept.Process != process || !Lives(kept)`) with the claim neither released nor given up. The claim then names the server. `SendAsync` settles a claim only where its claimer has ended or is 0, so the draft stays "That draft is being sent." until the server restarts.
>
> What is wanted: `Release` ends only with the claim released, kept for the act's living process with `Process = 0`, or no longer this process's. `ProposalAnswers.Release` in `src/Salon.Engine/ForkAnswers.cs` already does this for proposals: it reads the claim once a pass, acts on what it read, and goes round again where a write was refused. Write the draft's the same way. Do not change `ProposalAnswers`. The method's doc comment already says what is wanted.
>
> Tests, in `tests/Salon.Engine.Tests/DraftSendsTests.cs`:
> - The gap is a race between two reads. Do not add a seam to the code only to test it. If no first-tier test can reach it without one, say so in your last message, and show from the code why the loop now ends only in the three ways above.
> - Add one first-tier test that SAL-PL-68h's review asked for: a claim recorded in the log with `Process = 0` and an ended child (`int.MaxValue`) is settled by the next send, which goes ahead while the server runs. It holds the `stale.Process > 0` guard in `SendAsync`.
>
> No document changes: `docs/salon/manual/server.md` already says how a claim is given up.
>
> Done when: `Release` cannot return with a claim that names this process and an ended child, the new test passes, and the build and the first tier pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I rewrote `DraftSends.Release` so it can no longer return with a claim that names this process and an ended child. I added the `Process = 0` test. The 17 `DraftSendsTests` pass. I did not run the full first tier or the build, which the workflow's checks do next.  **The fix** (`src/Salon.Engine/DraftSends.cs`). Each pass reads the claim once, then acts on what it read: - If there is no claim, or it is not this process's, the method returns. - If the act's process lives, it writes the claim with `Process = 0`, kept for that process. - If the act's process has ended, it writes `DraftReleased`. - Both writes are conditioned on the claim still equalling the one read. If a write is refused, the method goes round again.  The loop therefore ends in one of three ways: a write succeeded (released, or kept with `Process = 0`), or the claim read is absent or no longer this process's. A pass where the child ends between two reads can no longer slip out. The next pass sees the child ended and releases it.  **The test** (`tests/Salon.Engine.Tests/DraftSendsTests.cs`): `A_claim_given_up_by_a_server_that_runs_on_is_settled_by_the_next_send_once_the_process_of_its_act_has_ended`. It records a claim with `Process = 0` and `ChildProcess = int.MaxValue`. The next send then goes ahead while the server runs, which holds the `stale.Process > 0` guard in `SendAsync`.  **Not tested:** the gap between the two reads. No first-tier test can reach it without a seam added to the code, and you asked for none. The argument above is the justification instead.  I did not change `ProposalAnswers` or any document, and I added no package or project reference. | 29653 | 1005aa14 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: New test may not fail without the Process > 0 guard   The test asked for, `A_claim_given_up_by_a_server_that_runs_on_is_settled_by_the_next_send_once_the_process_of_its_act_has_ended`, is meant to hold the `stale.Process > 0` guard in `SendAsync` (src/Salon.Engine/DraftSends.cs). If that guard were removed, `ProcessIdentity.IsAlive(0, null)` would decide instead. On Windows, `GetProcessById(0)` returns the Idle process, and `HasExited` most likely throws Win32Exception, which `IsAlive` catches and turns into false. On Linux it most likely throws ArgumentException, also false. So the test would probably still pass with the guard gone. I could not change the code to check this, because this step may not write files. The test does still hold something real: a claim with `Process = 0` and an ended child does not block the next send. And it is the test the task asked for, so I am not asking for a fix. | 48030 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,006 tests passed

## Tool calls

- implement attempt 1: `read_file` 2, `search_files` 1, `test` 1, 1 refused
- review attempt 1: `read_file` 3, `search_files` 2, `test` 1, 2 refused

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: New test may not fail without the Process > 0 guard   The test asked for, `A_claim_given_up_by_a_server_that_runs_on_is_settled_by_the_next_send_once_the_process_of_its_act_has_ended`, is meant to hold the `stale.Process > 0` guard in `SendAsync` (src/Salon.Engine/DraftSends.cs). If that guard were removed, `ProcessIdentity.IsAlive(0, null)` would decide instead. On Windows, `GetProcessById(0)` returns the Idle process, and `HasExited` most likely throws Win32Exception, which `IsAlive` catches and turns into false. On Linux it most likely throws ArgumentException, also false. So the test would probably still pass with the guard gone. I could not change the code to check this, because this step may not write files. The test does still hold something real: a claim with `Process = 0` and an ended child does not block the next send. And it is the test the task asked for, so I am not asking for a fix."

## Files reported changed

- `src/Salon.Engine/DraftSends.cs`
- `tests/Salon.Engine.Tests/DraftSendsTests.cs`
