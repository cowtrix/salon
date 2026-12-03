---
task: 20261203-1821-reviewed-2
address: SAL-TK-118
workflow: reviewed
steps: SAL-PL-10f
stopped: reviewed
started: 2026-12-03T07:21:32Z
ended: 2026-12-03T07:30:49Z
branch: sal/tk-118
base: 137ff0edf4bacc659b0ad5a5570c34d9a8ef43f2
tokens: 203363
budget: 0
---

# Task 20261203-1821-reviewed-2

## Task

> Wanted: a run of checks that has been overtaken is stopped. Checks run on a plan's branch, for a landing or after the branch took in the repository's branch, are stopped as soon as the plan's branch moves past the commit they check. Their claim on the machine is let go, their worktree removed, and the stop is recorded in the plan's log with the commit that moved the branch. The checks are then owed on the new commit as now. A task's checks of its merge into the plan's branch (`Driver.CheckPlanBranchAsync`) are not stopped.
>
> Why: a plan's landing checks once ran on to the end after the branch had moved twice beneath them, holding the machine for a result that could not be used.
>
> Where: `src/Salon.Engine/PlanBranches.cs` (`CheckAsync` for a taking in, `CheckLandingAsync` for a landing, `RunAsync`, and `CheckRuns.RunAsync`, which holds the claim and disposes it in a finally). `src/Salon.Engine/PlanScheduler.cs` (`CheckAsync`, `Owed`, `Read`) and `src/Salon.Host/PlanRunner.cs`, which keeps one run of checks for a plan at a time. Events and `PlanState` are in `src/Salon.Core/PlanRun.cs`; a new event also needs its `JsonDerivedType`, and whatever reads or describes plan events (such as `PlanSummary.cs`) should handle it.
>
> Points to watch:
> - The branch can be moved by another process (a task's merge, a take in, a change written to the document), so the run has to notice the move itself while a check runs or waits for its claim. A run still waiting for its claim must give up its place too.
> - `TaskMerged` does not move `PlanState.Owed` except for a mend of a failed taking in. If checks owed after a take in are stopped because a task merged on top, `Owed` still names the old commit: make sure the checks come to be owed on the new commit, and that the old one is not simply run again and stopped again. A task's own checks may be fewer than the branch's, so they do not pay what is owed.
> - A stop for being overtaken is not a failure and not a pass: it raises and ends no escalation, and must not make `PlanScheduler` leave the checks for a while as it does for checks that could not be run. Keep it apart from cancellation because salon is shutting down, which records nothing as now.
> - Other steps of this plan change the same files at about the same time (carrying a passed check over, and running failed checks again on asking), so keep the change contained.
>
> Done when: tests in `Salon.Engine.Tests` show, for both a landing's checks and a taking in's, that a move of the plan's branch stops the running check, releases its claim, removes the worktree, records the stop with the commit that moved the branch, and leaves the checks owed on the new commit; that checks whose branch has not moved finish as before; and that a task's checks of its merge are not stopped. Build and tests pass.
>
> The step's line, as the user approved it: A run overtaken is stopped. Checks run on the plan's branch, for a landing or after a taking in, are stopped as soon as the branch moves past the commit they check, their claim on the machine let go and their worktree removed, and the stop is recorded in the plan's log with the commit that moved it; the checks are then owed on the new commit as now. A task's checks of its merge are not stopped. Tests in `Salon.Engine.Tests`.
>
> This is step SAL-PL-10f of the plan in docs/salon/plans/SAL-PL-10-checks-carried-over.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Checks on a plan's branch, both for a landing and after a taking in, are now stopped once the branch leaves the commit they're checking. The build passes. In my last run of the plan, summary, architecture and test-tier tests, one new test failed; I fixed it and reran only the new test class (9 passed). I didn't run the whole first tier or the process tier. I ticked step SAL-PL-10f.  ## How it works - **Noticing the move:** `PlanBranches` looks at the branch every 2 seconds while a run is checking or waiting for its claim (`src/Salon.Engine/PlanBranches.cs`). A move cancels the run, which gives up its claim or place in the queue and removes the worktree. - **Record:** a new `checksStopped` event holds the gate (landings only), the commit checked and the commit the branch moved to. It also appears under Friction in the plan's summary. - **What is owed:** if the stopped commit was the one in `Owed`, `Owed` moves to the new commit, including after a task merged on top. A landing becomes due on the new commit as before. A stop raises and ends no escalation, and `PlanScheduler` doesn't hold the checks back afterwards. - **Unaffected:** cancellation because salon is shutting down still records nothing, and a task's checks of its merge aren't watched. `PlanRunner` needed no change.  ## Behaviour to check in review - **Already overtaken before starting:** if the owed commit has been left before a run begins, nothing is run on it. A stop is recorded and the checks are owed on the current commit. Before, the old commit was checked and paid the debt. - **Three existing tests changed:** three tests in `PlanSchedulerTests` set up a task's merge *before* the owed checks ran. They now make that merge while the first check is being answered, so the run still ends before the move is seen. Their assertions are unchanged in meaning. - **Finishing just before the move is seen:** a run that ends within the 2-second gap is treated as before. A taking in's result is recorded (marked overtaken where that applies), and a landing's result is dropped.  ## Not verified The new tests use the simulated repository and a stand-in command runner and queue. I didn't try stopping a real shell command, or removing a real git worktree just after its processes are killed on Windows. I added no package or project references, and didn't change `docs/salon/design.md`, which is outside what this step may write. | 158328 | a316a2d1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor (not blocking): src/Salon.Core/PlanSummary.cs:188 changes the untouched helper `By(string who) => …` to `By(string who)=> …`, losing the space before `=>` by accident. - Note: the three PlanSchedulerTests rewritten to move the branch mid-run rely on the remaining checks finishing within the scheduler's 2-second watch after the move. That is a small timing assumption; the scenario they test is unchanged. | 45035 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,295 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `tests/Salon.Engine.Tests/PlanChecksStoppedTests.cs`
- `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`
