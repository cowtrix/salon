---
run: 20261124-2300-engine-foundations
date: 2026-11-24
stage: 0 (process by hand)
task: Implement the engine foundations plan
plan: docs/salon/plans/engine_foundations_plan.md
shape: author, driver-style checks, independent verify, fix, re-verify, fix, human gate
outcome: awaiting human review and commit
---

# Engine foundations

## Steps

| Step | Who | Model | Result |
|---|---|---|---|
| Implement all 25 plan steps | Session agent | Fable 5.2 | 7 projects, about 4,000 lines including tests |
| Build and test | Commands run by the session agent | | 0 warnings; 136 of 136 passed |
| Verify, pass 1 | Fresh-context, read-only agent | Opus | 24 steps verified, E2 partial, 11 defects |
| Fix | Session agent | Fable 5.2 | 169 of 169 passed |
| Verify, pass 2 | Same verifier, resumed | Opus | 9 fixed, 2 partly, 4 new low-severity points |
| Fix | Session agent | Fable 5.2 | 182 of 182 passed. Not independently re-read. |
| Review and commit | Human | | Pending |

The verifier used about 220,000 tokens over both passes. The session agent's share was not
measured.

## Checks run

Final state, run from the repository root:

- `dotnet build --no-incremental`: 0 warnings, 0 errors
- `dotnet test`: Salon.Core.Tests 93 of 93, Salon.Engine.Tests 89 of 89

## Plan status

24 of 25 steps ticked. E2 is left open: the verifier marked it partial, and the remedy is to
reword the step, which the author should not do alone.

## What verification caught

Pass 1, beyond the plan's steps:

1. An agent could rewrite the worktree's `.git` file so the driver's own commit landed on the
   user's branch. Reproduced by the verifier. Fixed by pinning each worktree's git directory
   when it is created; the regression test was confirmed to fail without the fix.
2. Workflow and step ids went into file paths and branch names unchecked. A crafted id wrote
   files into the working tree.
3. A Check step with an empty list of checks satisfied the "checks run before review" rule.
4. Resume re-read the configuration, so a changed model mapping could bypass the
   different-model rule mid-run.
5. A run that failed before its first event could not be resumed and left a folder behind.
6. The event store could silently drop a complete final line that lacked its newline.
7. The run branch was moved unconditionally, discarding any outside commit.
8. Starting with an existing run id overwrote the run.
9. An interrupted attempt was re-run without a budget check.
10. Bad CLI arguments produced stack traces.
11. Commit identity could be overridden from the environment.

Pass 2 added: workflow ids long enough to make every run id invalid; a run branch left behind
when run folder creation failed; unrelated JSON errors reported as an invalid workflow; a null
check command passing as a successful check; and a Unicode case-folding mismatch between the
validator's overlap test and the run-time protected-path match.

## Defects found by the author's own tests

- JSON source generation dropped default values on init-only properties.
- Worktree folders were keyed by run id alone, so two repositories starting the same workflow
  in the same minute deleted each other's worktrees. Found because tests run in parallel.

## Friction

- **Tests written by the author passed while real holes remained.** 136 green tests on the
  first full run, and the verifier still found a way to commit to the user's branch. This is
  the clearest evidence so far for the design's first invariant.
- **The verifier that could run things found more than one that could only read.** Its best
  findings came from reproducing attacks in scratch repositories. The built-in workflows give
  the Verify step no write scope; a verifier needs somewhere to experiment that is not the
  work under review.
- **Verification loops do not converge by themselves.** Each pass found new points. The process
  has no rule for when to stop. Here the author stopped after two passes and listed what
  remains; a driver would need a limit and a severity threshold.
- **Resuming the same verifier was cheap and effective** for checking fixes, since it held its
  own findings in context. That is in tension with "fresh context": a fresh reviewer might
  have found different things, a resumed one checks its own list.
- **The author is tempted to edit the test it is judged by.** E2 could have been ticked by
  rewording it. The plan desk idea in the design would have made that a request, not an edit.
- **One plan was too big for one unit of work.** 25 steps in a single pass meant one very large
  review. Group-sized runs (A to F) would have given the verifier smaller, sharper targets.
- **The plan's Design section drifted from the code** in about a dozen small ways, found only
  because the verifier was asked to list deviations. That question is worth keeping.
- **This summary was written by the agent it describes.** Stage 0 has no alternative.
