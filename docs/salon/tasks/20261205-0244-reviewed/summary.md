---
task: 20261205-0244-reviewed
address: SAL-TK-207
workflow: reviewed
steps: SAL-PL-18d
stopped: reviewed
started: 2026-12-04T15:44:12Z
ended: 2026-12-04T15:53:43Z
branch: sal/tk-207
base: a87f931781d6b7c2b59f3247c4386e3529ebc25f
tokens: 256773
by-model: claude-opus-5-5=49330, claude-sonnet-5-5=158113
budget: 0
---

# Task 20261205-0244-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> THE FAULT. In `src/Salon.Engine/PlanScheduler.cs`, `Read` (~221), at a reached gate (~266-286), the last return `behind ? TakeIn() : ...` (~285) merges the repository's branch into the plan's branch while that gate's landing checks run. `PlanBranches.RunAsync`/`WatchAsync` (`PlanBranches.cs` ~312-362) then stops the run because the branch left the commit, and `Carried` (`PlanCarry.cs`) carries only a check that passed in a recorded result, so ignored paths save nothing. The take-in for ready steps (~297) and for approval (~282) are other paths; I saw no way for the former to be reached at a gate.
>
> WHAT TO LOOK AT.
> - Whether a landing's checks run: `PlanState.Checking` is the `ChecksBegun` (`Salon.Core/PlanChecks.cs`) with `Why == BranchFailure.ForLanding`, `Gate` and `Commit`. Read it through `RunningChecks.Standing(state)` (`Salon.Engine/RunningChecks.cs`), so that a dead runner never holds a take-in. Rechecks of a failed landing check also record `ChecksBegun` with `ForLanding` (`PlanRechecks.cs` ~171); see what moving the branch does to those, and say what you did about them.
> - `Checking` is recorded in `RunInWorktreeAsync` only after the checks lock is taken and the worktree is made, so there is a window where a run is under way and the log does not say so (the lock is `ChecksLock`, `PlanRechecks.cs` ~93). Close it if you can within the step, otherwise say it remains.
> - "Ignored": `SalonConfig.CheckIgnores`, matched with `Globs.MatchesAny` as `PlanCarry.cs` ~66 does. Every incoming path must be ignored by every one of the landing's checks (`config.LandingChecks`, including any the run carried rather than ran); a check with no ignores reads everything. "Incoming" should mean what the take-in would change on the plan's branch, since that is what `PlanCarry` compares afterwards. If the paths or the config cannot be read, do not let that break or silently stall the scheduler (see which exceptions `Ready` catches, ~204).
> - The scheduler caches what it read (`_read`, ~177-189) until the log or a branch moves. A runner that dies moves neither, so a held take-in must not be returned as settled. While held, the gate still has to be returned as before where the landing is due.
>
> AFTER THE RUN. A failed run leaves `LandingDue` false at that tip and the existing return takes in. A passed run shows the gate, and the existing rule (~274) is that a shown gate stands and the take-in is made when the landing is approved; keep that rule. Make sure the later landing run then carries the checks that passed.
>
> DONE. `docs/salon/design.md` says the rule (near ~195, where taking in and the branch's checks are described). Tests in `tests/Salon.Engine.Tests` cover both cases: ignored incoming paths do not stop a running landing run, which ends, and the later taking in carries what passed; a path that any one landing check reads is taken in at once and the run is stopped as now. `PlanChecksStoppedTests.cs` (scheduler over `SimulatedTestRepo`, simulated commands) and `PlanCarryTests.cs` are the models. A test for a dead runner not holding the take-in is worth having. Existing tests pass.
>
> The step's line, as the user approved it: **Let a landing's checks finish.** `PlanScheduler` does not take the repository's branch into a plan's branch while a landing's checks run and every incoming path is ignored by every one of those checks. The taking in is made after the run ends, and `PlanCarry` carries what passed. Incoming paths that any landing check reads are taken in at once, as now. `design.md` says so. Tests in `Salon.Engine.Tests` cover both cases.
>
> This is step SAL-PL-18d of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The code, tests and `design.md` are written and step d is ticked; I'm writing up the result now.  **What changed** - **The hold:** at a reached gate, `PlanScheduler` no longer takes the repository's branch into the plan's branch while a landing's checks run there and every landing check ignores every incoming path. The rule is `PlanBranches.WaitsOnLanding`, in the new file `src/Salon.Engine/PlanHolds.cs`. - **What counts as incoming:** the difference between the plan's tip and the merge the take-in would make. The merge result is cached for each pair of commits, because asking git for it creates a commit that no branch points to. - **While held:** the gate is still returned if the landing is due, and the result is never cached as settled. A runner that has died therefore stops holding at the next look. - **When nothing is held:** the take-in happens as before if the configuration or paths can't be read, or if the two branches conflict. - **After the run:** a failed run is followed by the take-in. A passed run shows the gate, the take-in waits for approval, and the later landing run carries the passed checks.  **Rechecks of a failed landing check** - Moving the branch doesn't stop a recheck, but a recheck that then passes no longer shows the gate. - They are therefore held in the same way, so an ignored incoming path lets a passing recheck show its gate. - A path that any landing check reads is still taken in at once, and the recheck runs on to its end.  **The recording window** - Every check run on the plan's branch, including rechecks, is now recorded as begun before its worktree is made, not after. - The scheduler's take-in also repeats the hold test under the plan log's lock, so a run recorded just before the take-in is seen. - A small window remains between taking the checks lock and that first record, while the configuration is loaded and carried checks are worked out. A take-in there can still stop a landing run, but before any check has started.  **Verification** - The build passed. - I ran the new `PlanChecksHeldTests` with the related plan, check and test-tier classes. One new test had a wrong assertion; after fixing it, all 8 new tests passed. The other selected tests passed in the earlier run. - After that I edited only `design.md`. I did not run the whole suite or the process tier. - The tests use the simulated repository, so the hold has not been tried against real git.  No package or project references were added. | 158113 | 875ed0f6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not blocking: a short gap remains between taking the checks lock (TakeChecks) and the first RunningChecks.Begin in RunInWorktreeAsync (src/Salon.Engine/PlanBranches.cs ~320-341). In it, carried checks are worked out, HasLeft is asked and the watcher starts, and the log does not yet say checks are running. A take-in made then either stops the run before any check runs (RecordStopped) or is caught by the watcher, so no work is lost. The brief asked to close the gap or say it remains, and nothing in the diff says it remains. - Not blocking: while a take-in is held, the scheduler's Read caches nothing (PlanScheduler.cs ~288-290), so every look reloads salon.json in WaitsOnLanding. This is needed so a dead runner is noticed, and it costs little. - Confirmed correct: WaitsOnLanding (src/Salon.Engine/PlanHolds.cs) reads the running checks through RunningChecks.Standing, requires the run to be at the plan's tip and requires every check in config.LandingChecks, carried ones included, to ignore every path of the trial merge. A check with no ignores reads everything. It holds nothing on a conflict or on a config, git or file-system error. TakeIn(log, true) asks the question again inside the log's append. The rule that a shown gate stands until approval is kept. design.md adds rule 13, rechecks are handled and described, and the tests in PlanChecksHeldTests cover both cases plus a dead runner, an unreadable config, a recheck and recording before the worktree is made. The 81 selected Engine tests pass. | 98660 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,109 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanHolds.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `tests/Salon.Engine.Tests/PlanChecksHeldTests.cs`
