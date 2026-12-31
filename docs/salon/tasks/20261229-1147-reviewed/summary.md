---
task: 20261229-1147-reviewed
address: SAL-TK-1140
workflow: reviewed
steps: SAL-PL-104f
stopped: reviewed
started: 2026-12-29T00:47:08Z
ended: 2026-12-29T01:00:36Z
branch: sal/tk-1140
base: dc910d875d2babf606479286b31bdb0e387ba546
tokens: 157296
by-model: claude-opus-5-6=47803, claude-sonnet-5-6=61690
budget: 0
---

# Task 20261229-1147-reviewed

## Task

> Why: a landing skips or carries `test`, then `salon plan recheck --all` runs `test` there and it fails. A plain `salon plan recheck` after that leaves `test` out, passes and ends the failure, and the gate can be shown although the check never passed. This was found by reading and has not been reproduced, so see the new tests fail before the fix.
>
> ## Where to start
>
> - `src/Salon.Engine/PlanRechecks.cs`, `Unpassed`: the fault. It reads `Carried` and `Skipped` from the last `BranchChecked` or `LandingChecked` of the kind at the commit, and `checks.RemoveAll` takes those names out, `escalation.Check` among them. `escalation.Check` is the check whose failure stands.
> - The same file, `BeginRecheck` (the caller) and `RecheckAsync` (records the result and decides whether the gate is shown), to read. By reading, neither needs a change.
> - `src/Salon.Core/PlanRun.cs`, `RecheckedAll` and `FailureOf`, to read: how a failed full run becomes the standing failure of its kind.
> - `tests/Salon.Engine.Tests/PlanRecheckTests.cs`: the tests go here. Copy `A_full_run_runs_every_check_where_none_failed_and_the_last_run_carried_each`, which records a run with carried checks by hand at the tip and then calls `RecheckAll`. `A_landings_failed_check_that_passes_on_asking_shows_the_gate_and_moves_no_branch_of_the_repository` shows what to assert of a gate that is shown.
> - `tests/Salon.Engine.Tests/PlanSkipTests.cs`, `Asking_again_runs_a_skipped_check_only_where_every_check_is_asked_for`, to read: it guards what must stay, that a plain recheck leaves out a skipped check that did not fail.
>
> ## Settled
>
> - Only `escalation.Check` is exempt from the removal. Every other carried or skipped check stays out of a plain recheck, also one listed after the failed check that the full run did not reach.
> - `BeginRecheckAll` stays as it is, and so does the carry and skip rule in `PlanCarry.cs`.
> - Keep the summary comment of `Unpassed` true, and that of the `Checks` parameter of `FailedChecks`, which says "none it carried among them".
> - The manual does not describe the faulty case, so no document needs a change.
>
> ## For the tests
>
> - Cover the three kinds of run (landing, task's merge, taking in), each with the failing check once carried and once skipped. A theory over `BranchFailure` and carried or skipped does it. A `BranchChecked` with no `TaskId` is a taking in's.
> - In this fixture the `test` check is answered by the simulation itself and is not in `checks.Table.CommandLines`. Use `build` as the failing check for the branch's two kinds, and `process` (or `build`) for the landing, so that the commands can be counted.
> - For the branch's kinds, record both `build` and `test` as carried or skipped, and have `build` fail in the full run. The plain recheck's `Checks` is then `build` alone, which also shows that the other check stays out.
> - Assert the state after each outcome. Failing again: the failure of that kind still stands at the commit and `Landing` is null. Passing: the failure is gone, and for a landing the gate is shown.
>
> The step's line, as the user approved it: **Recheck always runs the failed check.** `Unpassed` in `src/Salon.Engine/PlanRechecks.cs` removes from a plain `salon plan recheck` every check that the last `BranchChecked` or `LandingChecked` at the commit carried or skipped. Where such a check has since run there in `recheck --all` and failed, the plain recheck leaves it out, passes, and ends the failure without the check having run. The check whose failure stands is now always run, whatever an earlier run at the commit carried or skipped. The other carried and skipped checks stay out of a plain recheck, as today. Tests in `tests/Salon.Engine.Tests/PlanRecheckTests.cs` count the check commands. After a landing that skipped a check, one that carried it, a task's merge and a taking in, a `recheck --all` in which the check fails is followed by a plain recheck that runs the check. Where the check fails again the failure stands and no gate is shown, and where the check passes the failure ends.
>
> This is step SAL-PL-104f of the plan in docs/salon/plans/SAL-PL-104-branch-checks-over-document-changes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A plain `salon plan recheck` now always runs the check whose failure stands, even if an earlier run at that commit carried or skipped it. This is `SAL-PL-104f`, and I ticked it in the plan.  **The fault reproduced.** Before the fix, all six new test cases failed because the plain recheck ran no command at all.  **Changes** - `src/Salon.Engine/PlanRechecks.cs`: `Unpassed` no longer removes `escalation.Check` as carried or skipped. Other carried or skipped checks still stay out. I updated the two summary comments to match. - `tests/Salon.Engine.Tests/PlanRecheckTests.cs`: one new theory covers a landing, a task's merge and a taking in, each with the failing check carried and skipped. After `recheck --all` fails, a plain recheck runs `build` and fails again, leaving the failure standing and no gate shown. A second recheck passes, which ends the failure and, for a landing, shows the gate. `build` is the failing check in all three kinds, so the same case also shows that the other check stays out.  The selected tests (`PlanRecheckTests`, `PlanSkipTests` and `PlanCarryTests`) pass, 86 of 86. I did not run the full first tier or a separate build; the workflow's `check` step does both. | 61690 | b060c807 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 95606 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,743 tests passed

## Tool calls

- implement attempt 1: `read_file` 3, `search_files` 3, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 5, `test` 1

## Friction

None the log has.

## Files reported changed

- `src/Salon.Engine/PlanRechecks.cs`
- `tests/Salon.Engine.Tests/PlanRecheckTests.cs`
