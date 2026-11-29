# A started task brought up to date

2026-11-30. By hand, in the session that built H, R and C. The human: "Let's continue".

## What was done

Steps F2a and F2b of `plans/ideation_and_suggestions_plan.md`, the last thing
`plans/plan_execution_plan.md` waited on.

- A task that waits after an escalation can be brought up to the commit the repository's
  branch is on, by `Driver.BringUpToDateAsync`. It goes on waiting.
- One that changed nothing has its branch moved there. One with work of its own has that
  commit merged into its branch. Either way the commit is the task's base from then on:
  for the next step's worktree, the reviewer's diff, the page, the summary, and "changed
  nothing".
- A merge that would conflict is not begun. The task records why, and its view, the
  Desk's account and the summary say it.
- Source control gained `MergeCommits`: a merge of two commits that moves no branch and
  touches no checkout. Git and the simulation both have it.

## Not done

- No command and nothing on the page brings a task up to date: F2c to F2e.
- It brings a task up to the repository's branch only. A task of a plan will need the
  plan's branch.
- `design.md` says none of this yet.

## Checks

- `dotnet build`: no warnings, no errors.
- First tier: 5,236 passed, none failed.
- Process tier: only the git contract tests of `MergeCommits`, the driver's seam tests
  and the simulation-against-git tests were run, 14 in all, and passed, before the mends
  below. The whole tier was not run.
- A read-only verifier on another model (Opus; the author was Fable) gave both steps as
  verified and five things to mend. They were mended and tested after its report, and it
  was not asked again.

## Friction

- The verifier found what the tests had not asked: a move cut off and then overtaken by
  a new commit would have left the task refusing every move, and a task whose work had
  been merged by hand would have lost its own change. Both came from one line that tried
  to cover two cases.
- The step says "the commit the repository's branch is on" and not what to do with no
  branch, or a branch behind the task. Each was settled by the author and written beside
  the steps.
- The driver's tests run on the simulation, which has no ignore rules, so a commit made
  in a test took the task's log with it. Harmless, but an assertion had to be loosened.
