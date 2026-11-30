# Plan execution: the checks before a landing

2026-11-30. By hand. The human: "Let's continue with the L tasks".

## What was done

Step L1 of `plans/plan_execution_plan.md`.

- A check of `salon.json` may be given as `{ "run": "...", "landing": true }`: for landings
  only. `landing` must name it, an assembled check step leaves it out, a workflow that
  names it is refused, and the checks after a taking in leave it out.
- `PlanSchedule.Reached` gives the gate a plan is at. A plan at a gate starts no step.
- Once every task of the plan has ended, the server takes the repository's branch in if it
  has moved, and runs the landing's checks on the plan's branch. `landingChecked` in the
  plan's log has the result: the plan's state has the landing, or an escalation.
- A gate shown stands though the repository's branch moves. It is withdrawn when a task is
  merged into the plan's branch or a task's checks of its merge fail.

`CLAUDE.md` says what was built. The plan's step says what was chosen by the author and what
is known and left.

## Not done

- Nothing decides a landing (L2 to L4), so a plan at a gate waits there.
- Only the plan's log shows a gate or its escalation.
- `docs/salon/salon.json` names no `landing`: that file is the human's to change.
- `design.md` says none of this yet. Nothing was installed.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier, on the final code: 5,277 passed, none failed.
- Process tier: 1,058 passed and one failed,
  `Salon.Tools.Mcp.Tests.ServerTests.A_client_with_the_token_lists_the_tools_and_calls_each`,
  as before this work. That run was before the last change to the scheduler (a gate shown
  stands when the repository's branch moves); after it the seven tests of `PlanRunnerTests`
  were run again and passed, the whole tier was not. A run before that had two more
  failures, in `FreshArchiveCommandTests` and `FolderTaskFeedTests`, which passed alone and
  in the next whole run.
- Three verifiers, each read-only and on another model (Opus; the author was Fable). The
  first refused for a gate left shown when a task's late checks failed, and for sentences
  that overstated. The second refused for a gate withdrawn whenever the repository's branch
  moved, against what was decided. The third found no defect in the code and asked for one
  sentence of `CLAUDE.md` and one test's name to be made true; both were, and no verifier
  read them after.

## Friction

- What was decided, `"landing": ["build", "test", "process"]`, could not work as written: a
  task runs every check of `checks`. The mark on a check is the author's, and the plan says
  so. It should have been seen when the setting was read into `salon.json` (R1), not here.
- The author read "before a landing's gate is shown" and forgot the sentence after it, that
  a move of the repository's branch after the gate waits for the approval. The second
  verifier had the Decided section beside the code and caught it.
- The process tier holds the build output for twelve minutes, so a verifier's findings
  could be mended but not built until it ended. Twice the wait was longer than the mend.
- Two tests of the process tier failed once under the load of a verifier reading beside
  them, and passed alone.
