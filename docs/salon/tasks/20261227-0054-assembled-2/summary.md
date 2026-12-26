---
task: 20261227-0054-assembled-2
address: SAL-TK-962
workflow: assembled
stopped: gate
started: 2026-12-26T13:55:41Z
ended: 2026-12-26T15:18:57Z
branch: sal/tk-962
base: b38801e5223dacb16fca5def7bb3cb27a49f4dc1
tokens: 971108
by-model: claude-opus-5-6=262304, claude-sonnet-5-6=446500
budget: 0
---

# Task 20261227-0054-assembled-2

## Task

> WHAT IS WANTED
> Plans lose time after their branch takes main in: no step starts until every check has run on the new commit. Two changes, agreed by the person:
> 1. Take main in only when it is needed (a step waits on something only the repository's branch holds, or a landing), and otherwise at a much longer interval.
> 2. Do not hold step starts on the checks of a taking in. They run alongside, and a failure escalates and holds the plan as it does now.
>
> WHAT IS THERE
> - `src/Salon.Core/PlanRun.cs`, `PlanSchedule.Ready`: returns nothing where `state.Owed is not null`. This is the hold to remove.
> - Same file, `PlanSchedule.StartsAsItIs`: a step starts without taking main in where the last taking in is younger than the interval. It already refuses where a step comes after what only the repository's branch holds. A reached gate already takes main in whatever the interval (`PlanScheduler.Read`). Both stay.
> - `StartsAsItIs` counts from `state.TookInAt`, which only a `BranchTookIn` sets. A plan just approved or just landed holds main as well (`Holds` is set by `PlanApproved` and `LandingMerged`), yet it takes main in before its next step as soon as main moves.
> - `src/Salon.Core/SalonConfig.cs`: `DefaultTakeInIntervalMinutes` is 30.
> - `src/Salon.Engine/PlanScheduler.cs`: `Read` asks both, and `Owed` and `CheckAsync` run the owed checks.
>
> THE RULES (settled)
> 1. Checks owed since a taking in hold no step. `TookInEscalation`, `TaskEscalation`, `Conflict` and a reached gate hold steps as now. `TookInEscalation` stands until checks pass, also after main is taken in again or a mend is merged, so after a failure nothing starts until a pass is recorded.
> 2. A landing still waits for the owed checks: leave `PlanState.LandingDue` as it is.
> 3. The interval counts from the latest of the plan's approval, its last landing and its last taking in. Leave the meaning of `TookInAt` alone: `TaskDispatched` records it and `PlanDoing` shows it as when main was last taken in.
> 4. While checks are owed, main is not taken in again only because the interval has passed, since that would stop the run under way and begin it again. It is still taken in where a step needs what only main holds, and for a landing.
> 5. The default interval becomes 240 minutes. A value in `salon.json` is honoured as now, 0 included.
> 6. Nothing changes in how the checks run, are stopped or are moved to a new commit, nor in what a failure tells the owner.
>
> WHAT ELSE READS THIS
> - `src/Salon.Engine/PlanActivityReading.cs` (two places) and `src/Salon.Core/PlanDoing.cs` (`Told`) pass `state with { Owed = null }` to look past the hold. That is no longer needed, and for `StartsAsItIs` it would hide rule 4. What the page says must match what the scheduler does.
> - `PlanDoing.Of` shows checks that run or are due after a taking in together with the steps that start next. Check that this still reads true when steps start at once, and that a plan with a task under way and checks running is told sensibly.
> - `src/Salon.Engine/OwnerNews.cs` tests `Owed: null` before an owner's mend is taken as over. Leave it.
> - The comments on `PlanSchedule.Ready`, `StartsAsItIs`, the class `PlanScheduler` and `PlanScheduler.Read` state the old rule.
>
> TESTS
> Copy `tests/Salon.Engine.Tests/PlanTakeInIntervalTests.cs` for the interval, and `tests/Salon.Engine.Tests/PlanSchedulerTests.cs` for the checks: `Before_a_step_starts_the_plans_branch_takes_in_the_repositorys_branch_and_the_step_waits_for_the_checks` states the old rule and changes, and `Taking_the_repositorys_branch_in_cleanly_and_failing_the_checks_is_an_escalation_and_nothing_starts` must still hold once the failure is recorded. Fixtures that approve a plan, move main and expect a taking in at once will no longer get one: give them an interval of 0 where the interval is not what they test, and do not weaken what they assert. Show that:
> - after a taking in, the ready steps start at the next look while the checks are still owed, and the checks still run;
> - when those checks fail, no further step starts, also after main has moved and been taken in again, until they pass;
> - a gate is not shown while checks are owed;
> - a plan approved or landed less than the interval ago starts its step without taking main in, and takes it in once the interval has passed;
> - a step that waits on what only main holds takes it in at once, just after approval and while checks are owed too;
> - with checks owed and the interval passed, main is not taken in again and the run is not stopped;
> - the page's reading says the same as the scheduler in these cases.
>
> DOCUMENTS
> - `docs/salon/concepts/SAL-CN-9-plan-branch.md`, "Taking in": it says no step starts until the checks are recorded.
> - `docs/salon/concepts/SAL-CN-8-plan-step.md`, the paragraph on `takeInIntervalMinutes`: the new default and what the interval counts from.
>
> DONE when these tests pass with the repository's checks and both concepts say what the code does.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Both changes are made. Steps now start while the checks from a taking in are still running. `main` is taken in only when it's needed, or once the interval (now 240 minutes) has passed since the plan's approval, last landing or last taking in. The build passes and both concept documents are updated.  **How it behaves** - A failed check still holds all step starts until a pass is recorded. - Gates and landings still wait for the checks. - While checks are running, the interval alone doesn't take `main` in again. - The plan page's reading now matches the scheduler.  **One change the task didn't spell out:** after a failure, `main` moving no longer restarts the checks already running just so a waiting step can start. Without this, removing the hold would have broken that rule. A reached gate still takes `main` in, as before.  **Tests** - Fixtures that expected `main` to be taken in right after approval now use an interval of 0. - Tests that stated the old rule are rewritten, and new ones cover the cases you listed. - The last runs of the Core, Engine, Host, UI, provider and Eval tests all passed. They ran as separate selections, not as one full run. - I didn't run the slow, flaky or live tests, and ran only a few of the process tests. - I didn't view the plan page in a browser.  **Follow-up for you:** the page's "last taken in" time still counts only real takings in, as you asked. A step started soon after approval therefore has no time, and after a landing it shows the taking in from before that landing. You may want the page to say something else there. | 343811 | a0d54846 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: A process-tier mend test now fails on the new interval   `tests/Salon.Host.Tests/PlanRunnerTests.cs`, `PlanRunnerTests.The_server_starts_a_mend_for_a_branch_in_conflict_and_the_steps_once_its_merge_is_checked`, fails at line 231, `Assert.True(step.Mend)`. I ran it with `test`, `select` ["PlanRunnerTests", ...] and `everyTier` true.      Cause: the fixture (`Approve(SimulatedLaunch)`, line 20) approves the plan under the default settings and the test then moves main into a conflict. The plan was approved a moment ago, so by rule 3 step b now starts as it is and no taking in finds the conflict, so no mend is asked for. The code is right; the fixture is one of those the task says to give an interval of 0. The class `PlanRunnerSimulatedTests` in the same file was given it, this one was not. The workflow's `test` check leaves out the process tier, so it does not show this.      Mend: set `TakeInIntervalMinutes` to 0 for this test (for example with `launch.Repo.WriteConfig(SimulatedTestRepo.DefaultConfig with { TakeInIntervalMinutes = 0 })` before the approval, keeping what the launch's own settings hold), without weakening what it asserts, and run `PlanRunnerTests` with `everyTier`.      The same test states the old rule in its comment at about line 251, "the step waits until the checks that run from here have passed", and in its name, "the steps once its merge is checked". Steps no longer wait for those checks: say that the look that takes the mend in starts nothing and the next look starts the step. - to fix: The new order of what the page says has no test   `src/Salon.Core/PlanDoing.cs`, at `if (state.Owed is { } owed && !(...))`: with checks owed, a plan whose next steps are held by a used-up budget, a checked-out branch, no free place or an awaited brief now says that instead of "Checks due after main moved". No test asserts this. `PlanActivityTests.A_ready_step_says_what_holds_it` runs its four rows only on a state with nothing owed, and `A_checked_out_plan_branch_holds_no_step_that_starts_without_taking_main_in` only shows that the checkout is not named. Taking the added condition out would leave every test green, though the task asks for a proof that the page says what the scheduler does.      Mend: have the rows of `A_ready_step_says_what_holds_it` hold with `Owed` set as well as without.      Also in the tests: `PlanSchedulerTests.Approved` was given a parameter `interval` that no caller passes. Write the 0 in the method and drop the parameter. - unverified: Most of the process tier was not run on this change   I ran with every tier: PlanRunnerTests, PauseHoldTests, PlanOwnerHostTests, OwnerWithoutConversationsTests, PlanMovesHostTests, ReshapedPlanTests and NoProviderTests (50 passed, 1 failed, the one reported), then EndToEndOnGitTests, PlanRecheckTests, PlanSplitMergeTests, StepMarkTests, McpBoardTests, MergeSafetyTests, CatalogueMarkTests, ServeTests, HeldRefreshTests and ClaimToEvidenceTests with the plan tests of the first tier (161 passed). The rest of the tier was not run. Before an install, run `dotnet test -m:1 --filter "Tier=process"` and expect no failure once the mend test is fixed. | 318642 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: Both changes are made. Plan steps now start while the checks from taking `main` in are still running. `main` is taken in only when it's needed, or once the interval has passed. The build passes, the test classes I ran pass, and both concept documents are updated.  **How it behaves** - A failed check holds all step starts until a pass is recorded. - Gates and landings still wait for the checks. - `main` is taken in when a step needs something only `main` has, or for a landing. Otherwise it's taken in once 240 minutes have passed since the plan's approval, last landing or last taking in. - A value in `salon.json` is used as before, including 0. - While checks are running, the interval alone doesn't take `main` in again. - The plan page now says what the scheduler does. - **One change the task didn't spell out:** after a failure, `main` moving no longer restarts the running checks just so a waiting step can start. Without this, removing the hold would have broken that rule. A reached gate still takes `main` in, as before.  **What the review asked for** - **Mend test:** the server's mend test failed because of the new interval. It now uses an interval of 0, with a new optional setting on the test launcher. It was also renamed: the look after the mend takes `main` in, and the next look starts the step. - **Page wording:** the test of what holds a ready step now runs with and without checks due. - **Cleanup:** I removed an unused parameter from a scheduler test helper.  This attempt changed only test files.  **Tests** - Tests that stated the old rule are rewritten, new ones cover the cases you listed, and fixtures that rely on an immediate taking in use an interval of 0. - The Host process classes around plans, including `PlanRunnerTests`, passed (58 tests). - The first-tier classes for the scheduler, interval and page reading passed (204 tests).  **Not verified** - I didn't run the full first tier in one go; the workflow's `check` step does that. - Most of the process tier hasn't been run by me. Before an install, run `dotnet test -m:1 --filter "Tier=process"` and expect no failures. - I didn't view the plan page in a browser.  **Follow-up for you:** the page's "last taken in" time still counts only real takings in, as you asked. A step started soon after approval therefore shows no time, and one started soon after a landing shows the taking in from before it. You may want the page to say something else there. | 102689 | db893e0b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: Rest of the process tier not run on this change   With every tier I ran the ten classes this change's tests touch or that cover the scheduler and the page's reading (178 passed, the mend test of PlanRunnerTests among them), then HandOffTests, StopTaskHostTests, ReachHostTests, WaitingProposalFollowTests, ReleasedStartTests, StalledTaskTests, PauseCommandLaunchTests, PlanOwnerHostTests, ReshapedPlanTests, EndToEndOnGitTests and PlanRecheckTests (96 passed). The browser script classes, ServeTests, DeskTests, InstallTests and the other process classes were not run in this attempt. Before an install, run `dotnet test -m:1 --filter "Tier=process"` and expect no failure. - follow-up: "Last taken in" is older than what the branch holds   `PlanActivity.Of` in src/Salon.Core/PlanDoing.cs says "main not taken in · last taken in <time>" from `TookInAt`, which the task said to leave alone. The interval now also counts from an approval or a landing. A step started soon after a landing therefore shows a taking in from before that landing, though the branch has held main since the landing, and one started soon after approval says nothing of main. The new `PlanState.HeldSince` holds the time that would be true. Whether the line should show it is the person's to decide. | 205966 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,496 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,496 tests passed

## Tool calls

- implement attempt 1: `search_files` 36, `read_file` 32, `build` 2, `test` 9, `report` 1, 2 refused
- review attempt 1: `read_file` 19, `search_files` 19, `test` 3, `report` 1, 1 refused
- implement attempt 2: `search_files` 9, `read_file` 7, `test` 3, `build` 1
- review attempt 2: `read_file` 12, `test` 2, `search_files` 11, 2 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 40 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 2: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- unverified: Rest of the process tier not run on this change   With every tier I ran the ten classes this change's tests touch or that cover the scheduler and the page's reading (178 passed, the mend test of PlanRunnerTests among them), then HandOffTests, StopTaskHostTests, ReachHostTests, WaitingProposalFollowTests, ReleasedStartTests, StalledTaskTests, PauseCommandLaunchTests, PlanOwnerHostTests, ReshapedPlanTests, EndToEndOnGitTests and PlanRecheckTests (96 passed). The browser script classes, ServeTests, DeskTests, InstallTests and the other process classes were not run in this attempt. Before an install, run `dotnet test -m:1 --filter "Tier=process"` and expect no failure. - follow-up: "Last taken in" is older than what the branch holds   `PlanActivity.Of` in src/Salon.Core/PlanDoing.cs says "main not taken in · last taken in <time>" from `TookInAt`, which the task said to leave alone. The interval now also counts from an approval or a landing. A step started soon after a landing therefore shows a taking in from before that landing, though the branch has held main since the landing, and one started soon after approval says nothing of main. The new `PlanState.HeldSince` holds the time that would be true. Whether the line should show it is the person's to decide."

## Files reported changed

- `docs/salon/concepts/SAL-CN-8-plan-step.md`
- `docs/salon/concepts/SAL-CN-9-plan-branch.md`
- `src/Salon.Core/PlanDoing.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Engine/PlanActivityReading.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `tests/Salon.Core.Tests/PlanActivityTests.cs`
- `tests/Salon.Core.Tests/PlanScheduleTests.cs`
- `tests/Salon.Engine.Tests/PlanActivityReadingTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`
- `tests/Salon.Engine.Tests/PlanSchedulerTests.cs`
- `tests/Salon.Engine.Tests/PlanTakeInIntervalTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryCheckTests.cs`
- `tests/Salon.Host.Tests/PauseHoldTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/StandIn.cs`
