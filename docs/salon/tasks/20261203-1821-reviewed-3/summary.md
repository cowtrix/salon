---
task: 20261203-1821-reviewed-3
address: SAL-TK-119
workflow: reviewed
steps: SAL-PL-10g
stopped: reviewed
started: 2026-12-03T07:21:42Z
ended: 2026-12-03T09:14:12Z
branch: sal/tk-119
base: d53a0152f79ade988ba058ecad9207125b9b2067
tokens: 455239
budget: 0
---

# Task 20261203-1821-reviewed-3

## Task

> Wanted: failed checks can be run again on asking. `salon plan recheck <address>`, and "Check again" on the page beside a check that failed on the plan's branch or for its landing, run the checks that failed on the commit they failed at, with no move of the repository's branch. It is recorded in the plan's log, and a pass ends the escalation as a pass after a taking in does. It is refused, with the reason, where no check has failed or where the checks are already running. The escalation of a failed check names the command.
>
> Why: after a crash of the machine, the only way to have a plan's failed checks run again was to make an empty commit on the repository's branch.
>
> This is the user's move only: give no tool for it to a plan's owner or to the repository's Desk.
>
> Where:
> - `src/Salon.Core/PlanRun.cs`: `PlanState` has three escalations about the branch, `TaskEscalation` (after a task's merge), `TookInEscalation` (after a take in) and `LandingEscalation`, each a `BranchEscalation(Commit, TaskId, Check, Output)`. All three are checks that failed on the plan's branch or for its landing. See how `BranchChecked` and `LandingChecked` fold. `LandingDue` is false while `LandingEscalation` is of the branch's tip, so `CheckLandingAsync` as it stands will not run again there.
> - `src/Salon.Engine/PlanBranches.cs` runs the checks (`CheckAsync`, `CheckLandingAsync`, `RunAsync`); a task's checks of its merge are in `Driver.CheckPlanBranchAsync`, which will not record a commit already in `PlanState.Checked`. `PlanScheduler.cs` and `src/Salon.Host/PlanRunner.cs` run what is owed in the server.
> - The command goes with the other `plan` commands in `src/Salon.Cli/Program.cs` and `PlanCheck.cs`. The page is in `src/Salon.UI`; follow how its other plan actions reach the host.
> - The escalation texts are in `src/Salon.Core/Owner.cs` (the `branch:task:`, `branch:took-in:` and `branch:landing:` entries); check also what `salon plan show` and the plan's summary (`PlanSummary.cs`) say of a failed check.
>
> Points to watch:
> - A run of checks stops at the first that fails, so the checks listed after it never ran on that commit. A pass of a recheck must not end the escalation, or show a gate, with checks of that kind that never ran there: run the failed one and those left unrun.
> - "Already running" has to hold across processes: the server runs checks and the command is another process. Two askings must not start two runs.
> - Where the plan's branch has moved since the failure, the run is still of the commit that failed; make sure its result cannot be taken for the new tip's.
> - Other steps of this plan change the same files at about the same time (stopping a run the branch has moved past, and carrying a passed check over), so keep the change contained.
>
> Done when: tests in `Salon.Engine.Tests` cover a recheck of each kind of failure that passes and one that fails again, its record in the plan's log, no move of the repository's branch, and both refusals; tests in `Salon.UI.Tests` cover "Check again" beside a failed check and its absence where none failed; and the escalation text names the command. Build and tests pass.
>
> The step's line, as the user approved it: Failed checks are run again on asking. `salon plan recheck <address>`, and "Check again" on the page beside a check that failed on the plan's branch or for its landing, run the checks that failed on the commit they failed at, with no move of the repository's branch; it is recorded in the plan's log, and a pass ends the escalation as a pass after a taking in does. It is refused, with the reason, where no check has failed or the checks are already running. The escalation of a failed check names the command. Tests in `Salon.Engine.Tests` and `Salon.UI.Tests`.
>
> This is step SAL-PL-10g of the plan in docs/salon/plans/SAL-PL-10-checks-carried-over.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Failed checks can now be run again with `salon plan recheck <address>`, or with "Check again" on the plan's page. The build passes and the test classes I selected pass; I didn't run the whole suite. I ticked step SAL-PL-10g.  **What it does** - It runs every failed check standing on the plan (after a take in, after a task's merge, for a landing), each on the commit it failed at. It starts at the failed check and includes those listed after it, which never ran. No branch is moved by the run. - Each result is written to the plan's log as a new `branchRechecked` event. A pass ends the escalation; another failure replaces its check and output. - A passing landing check shows the gate only if the plan's branch is still at that commit and nothing else holds the gate. An old run can't count for a newer commit. - It is refused, with the reason, if the plan isn't approved or was declined, no check has failed, or checks are already running. It is also refused if the failed check, or one to be run after it, is no longer in the repository's config. - The three escalation texts, `salon plan show` and the plan's summary now mention it. The plan's owner and the Desk get no tool for it.  **Choices to check** - All of the server's and the command's runs of a plan's branch checks now share a lock, so only one runs at a time. The lock file sits beside the plan's temporary worktree folder, not in `docs/salon/plan-runs`: a file locked for minutes inside the repository broke the simulated source control, and could get in the way of `git add`. - A task's own merge checks, run by its driver, don't take this lock. - For a failure after a task's merge, the list of checks comes from that task's workflow. If that can't be read, the repository's ordinary checks are used. - On the page, one "Check again" button covers all the listed failures. It answers as soon as the run starts. If the run then breaks, the server logs it and the failure stays. - Only results are logged, so a run that is cut off leaves no entry. - I reworded the landing escalation, which said the branch had to move before a gate could be shown.  **Tests added** - `tests/Salon.Engine.Tests/PlanRecheckTests.cs` covers a pass and a repeat failure for each kind, the log entry, unmoved branches, a branch that has since moved, both refusals and the command named in the escalation texts. The after-a-task failure is written straight into the log rather than produced by a failing task. - Two tests in `PlanColumnTests.cs` cover the button being shown and absent.  **Not verified** - No test runs the `salon plan recheck` command itself or the server's background run behind the button. - I didn't look at the page in a browser. - Nothing was tried against real git or real check processes.  I added no package or project references. | 320616 | 18c62f9f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Nit, src/Salon.Cli/Program.cs:165: the `plan budget` line was touched only to lose the space after `=>` (`=>PlanCheck.Budget`). This is an accidental reformat of a line the task did not need to change. - Nit, src/Salon.Engine/PlanRechecks.cs:67: `??throw` is missing its space (`?? throw`). - Nit, src/Salon.UI/Components/PlanCommands.razor: the label for a taking-in failure reads "after a take in". The task and the escalation texts say "taking in" or "took ... in". - Not covered by a test: `salon plan recheck` in `PlanCheck.RecheckAsync`, and `PlanMoves.RecheckAsync` in the host, which runs the checks in the background. The task's done-when asks only for Engine and UI tests, so this is not a failure. | 55615 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed the three nits from the last review. The build passes, and `PlanColumnTests` (22) and `PlanRecheckTests` (10) pass.  - `src/Salon.Cli/Program.cs`: I restored the space after `=>` on the `plan budget` line. - `src/Salon.Engine/PlanRechecks.cs`: `??throw` is now `?? throw`. - `src/Salon.UI/Components/PlanCommands.razor`: the label now reads "after taking in".  I changed nothing else in this attempt. That includes the merge of `sal/pl-10` made by hand, where `RecheckAsync` calls `RunInWorktreeAsync`. Step `SAL-PL-10g` was already ticked in the plan's document, so I made no `plan_step` call.  Neither `salon plan recheck` (`PlanCheck.RecheckAsync`) nor the host's background run (`PlanMoves.RecheckAsync`) has a test of its own. The task asks only for Engine and UI tests. I did not run the whole suite or the process tier in this attempt; salon's checks run after this step. | 23802 | da069c86 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Minor, not blocking: `PlanMoves.Rechecks` (src/Salon.Host/PlanMoves.cs) is public, but nothing reads it: no test and no shutdown path. Either let the host wait on it when it stops, or drop it. The `_rechecking` lock field is also declared after the method that uses it, unlike the rest of the class. - Minor, not blocking: nothing tests the host's `PlanMoves.RecheckAsync`, which runs the checks in the background and turns a refusal into an answer. The task's done-when list does not ask for such a test. - Checked and correct: `BranchRechecked` changes a failure only where one of the same kind and commit still stands. It leaves `Checked` and `Owed` alone, so a pass on a commit the branch has left cannot be taken for the new tip's. The gate is shown only where the branch is still at that commit and the landing is due (tested by `A_pass_on_a_commit_the_plans_branch_has_left_shows_no_gate_there`). A pass after a taking in clears `TaskEscalation` only where no later commit's checks were recorded, the same rule `BranchChecked` follows. - Checked and correct: a recheck runs the check that failed and those listed after it (`Unpassed`). For a failure after a task's merge, it uses the task's own workflow checks, as `Driver.CheckPlanBranchAsync` does. - Checked and correct: 'already running' holds across processes through a `FileShare.None` lock file beside the plan's checks' worktree folder. `CheckAsync`, `CheckLandingAsync` and `BeginRecheck` all take that lock. A server run that finds it taken records nothing, so the checks stay owed and `PlanRunner` tries again on its next pass. - Checked and correct: there is no MCP tool for the recheck. The escalation texts in Owner.cs name `salon plan recheck <address>` and say the owner has no tool for it, and `salon plan show` prints the command. - Ran `PlanRecheckTests` and `PlanColumnTests`: 32 passed. The tests cover each kind of failure passing on a recheck and failing again, the record in the plan's log, no move of the repository's branch, both refusals, and 'Check again' shown or absent on the page. The plan's tick of g matches what was built. | 55206 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,298 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,321 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1
- implement attempt 2: `build` 2, `test` 2
- review attempt 2: `test` 1

## Session compressions

- implement attempt 1: 1

## Escalations

- review: Its work conflicts with sal/pl-10 in src/Salon.Core/PlanSummary.cs, src/Salon.Engine/PlanBranches.cs.

## Brought up to date

- d53a0152 on sal/pl-10 merged into its work as 381690db, and its base from there

## What the human did

- after review escalated, had implement run again: The user merged sal/pl-10 into this task's work by hand: both sides kept in PlanSummary.cs and CheckAsync, and RecheckAsync now calls RunInWorktreeAsync, since step f's RunAsync stops a run once the branch leaves its commit and a recheck is asked for on the commit it failed at. Build and the process tier pass. Review the merged whole.

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `tests/Salon.Engine.Tests/PlanRecheckTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
