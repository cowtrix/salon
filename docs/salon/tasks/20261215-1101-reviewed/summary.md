---
task: 20261215-1101-reviewed
address: SAL-TK-408
workflow: reviewed
steps: SAL-PL-31e
stopped: reviewed
started: 2026-12-15T00:01:21Z
ended: 2026-12-15T00:18:20Z
branch: sal/tk-408
base: 89a60af0414283337f38b85710e4a0889c56e7d6
tokens: 401564
by-model: claude-opus-5-5=84674, claude-sonnet-5-5=232216
budget: 0
---

# Task 20261215-1101-reviewed

## Task

> **Why.** `Driver.RunChecks` records a `CheckResult` with memory and processor time and no duration, and `CommandRuns` keeps only the last five runs of a kind, for sizing claims. So nobody is told when a check has become slower. The person asked: "Salon keeps how long each check took, and says where the person and the Desk will see it when a check has become slower by more than a margin." Load on the machine must not look like a slowdown.
>
> **What to keep.** A new store in `src/Salon.Engine`, in the machine's data folder, keeps for each check of a repository: the duration of each passed whole run, the duration of each test project where the check's reader gives one (`TestProjectReport.Duration`), and the share of the processors that other work took while it ran. Several salon processes share the data folder (see how `CommandRuns.cs` and `QueueFiles.cs` cope). A changed check command starts that check's history anew.
>
> **The rules.**
> - A run is counted and compared only if it passed, ran whole (not a rerun of a few named tests), and other work took at most a quarter of the machine's processors while it ran. Where that share cannot be read, the run is left out. The duration is the command's own, without any wait in the queue or for a turn.
> - A run is slower if it took more than one and a half times the median of up to ten earlier counted runs, and at least 30 seconds longer. At least five earlier runs are needed.
> - There is no second measuring run.
>
> **Where.** Checks run through `CheckRuns.RunAsync` (`src/Salon.Engine/PlanBranches.cs`), from a task's check step (`Driver.RunChecks`), from the check of the plan's branch and at landing; reruns go through `CheckReruns.cs`. `IMachineReadings` (`MachineReadings.cs`) reads the whole machine's processor time (`Cpu`) and a claimed command's (`CpuMs`), and a command's `CommandUsage.ProcessorMs` is what it used. Other work is what the machine used beyond the command's own.
>
> **What is told.** A slower run of a task's check step is recorded on the task's `CheckResult` (`src/Salon.Core/Events.cs`; old logs must still read): the time taken, the usual time, and the slower projects. A later step of this plan (SAL-PL-31f) shows it on the task's page from that record, so do not change `src/Salon.UI`. The Desk's `task_status` (`Desk.Status` in `src/Salon.Core/Desk.cs`, called from `DeskRoom.cs`) says the check, the slower projects, the time taken and the usual time. A check that is not slower adds nothing. Section 8 of `docs/salon/design.md` says all this, including what the figures cannot show: a slowdown that had already happened before the history began, or one that creeps by less than the margin.
>
> **Done when** tests with stand-in machine readings catch a busy run reported as a slowdown, and a real slowdown that is not reported; and cover too few earlier runs, a changed command, and an unreadable share. The plan was written before SAL-PL-30 landed, so read the code as it is now. Change nothing outside `src/**`, `tests/**`, `docs/salon/design.md`, `docs/salon/concepts/**` and `docs/salon/manual/**`.
>
> The step's line, as the user approved it: **Keep check times and tell of slowdowns.** A new store in `src/Salon.Engine`, in the machine's data folder, keeps for each check of a repository the duration of each passed whole run, the duration of each test project where the reader gives one, and the share of the processors that other work took. A run is compared and counted only as "The author's choices" sets out; a changed check command starts the history anew. Where the other work's share cannot be read, the run is left out. A run that is slower is recorded on the task's `CheckResult`, and the Desk's `task_status` says the check, the slower projects, the time taken and the usual time. Section 8 of `docs/salon/design.md` says this. Tests, with stand-in machine readings, catch a busy run reported as a slowdown and a real slowdown that is not reported.
>
> This is step SAL-PL-31e of the plan in docs/salon/plans/SAL-PL-31-time-goes-on-the-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Salon now keeps how long each check took, and records a slower run of a task's check step on its `CheckResult`. The Desk's `task_status` says the check, the slower test projects, the time taken and the usual time. I ticked SAL-PL-31e.  **What changed** - **Store:** the new `src/Salon.Engine/CheckTimes.cs` writes `check-times.json` in the machine's data folder, under the queue's lock. A store it can't read or write never affects a check. - **Rules:** they are as the task gives them. Only passed, whole runs are kept, and only where other work's share of the processors can be told. A run is compared and counted only if that share is at most a quarter. - **Record:** `CheckResult` has a new optional `Slower` field, so old logs still read. `src/Salon.UI` is unchanged. - **Docs:** section 8 of `docs/salon/design.md` has a new "Check times" part, including what the figures cannot show. - **Wiring:** `IMachineReadings` is now registered in `EngineServices.cs`, and the driver and plan branches receive it. I added no packages or project references.  **Limits you might not expect** - **Windows only:** salon doesn't measure a command's processor time elsewhere, so the share can't be told and no run is kept. - **Plan and landing checks:** their runs add to the history, but a slow one is told to nobody, because only a task's check step records it. - **One slow project:** if it doesn't make the whole check slower by the margin, it isn't reported.  **Verification** - The build passes, and the 7 new tests in `CheckTimesTests` pass with stand-in machine readings. - I also ran the related test classes. Their only failure was in one of my new tests, which I then fixed; I did not rerun those other classes afterwards. - I did not run the whole suite or the process tier. - I did not check the live processor readings against a real check on a busy machine. | 175845 | fcc618f7 |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.Core.Tests.DeskStatusTests.A_status_gives_what_each_s…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Salon now keeps how long each check took, and records a slower run of a task's check step on its `CheckResult`. The Desk's `task_status` says the check, the slower test projects, the time taken and the usual time. SAL-PL-31e is ticked in the plan.  **What changed** - **Store:** the new `src/Salon.Engine/CheckTimes.cs` writes `check-times.json` in the machine's data folder, under the queue's lock. If the store can't be read or written, the check is not affected. - **Rules:** they are as the task gives them. A run is kept only if it passed, ran whole and other work's share of the processors can be told. It is compared and counted only if that share is at most a quarter. A changed check command starts the history anew. - **Record:** `CheckResult` has a new optional `Slower` field, so old logs still read. `src/Salon.UI` is unchanged. - **Docs:** section 8 of `docs/salon/design.md` has a new "Check times" part, including what the figures cannot show. - **Wiring:** `IMachineReadings` is now registered in `EngineServices.cs`, and the driver and plan branches receive it. I added no packages or project references.  **The last check failure:** my change to `src/Salon.Core/Desk.cs` had dropped the space in the "Wrote outside where it may:" line of `task_status`, which failed two tests. The space is back.  **Limits you might not expect** - **Windows only:** salon doesn't measure a command's processor time on other systems, so no run is kept there. - **Plan and landing checks:** their runs add to the history, but a slow one is told to nobody, because only a task's check step records it. - **One slow project:** it isn't reported unless the whole check is also slower by the margin.  **Verification** - The build and the Desk and `CheckTimesTests` tests pass, including the two that failed. The `CheckTimesTests` use stand-in machine readings. - In the last check run, those two tests were the only failures. I did not run the whole suite again after the fix. - I did not run the process tier. - I did not check the live processor readings against a real check on a busy machine. | 31782 | 9f7e9b32 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - tests/Salon.Engine.Tests/CheckTimesTests.cs, `A_run_on_a_busy_machine_or_one_that_cannot_be_read_is_neither_told_nor_counted`: the test cannot catch a busy run reported as a slowdown, which the task's 'Done when' asks for. The busy run follows only four earlier runs (`Earlier(4)`), so `Usual` returns null whatever the busy rule does, and `Assert.Null(busy.Slower)` always holds. A check of the mutation: in `CheckTimes.Add` (src/Salon.Engine/CheckTimes.cs), replace `Counted(run) ? Compare(history.Runs, run) : null` with `Compare(history.Runs, run)`. Every test in the class still passes, so a busy, slow run after five quiet ones could be reported and no test would fail. The fix needs a case of five earlier counted runs followed by a slow busy run (share 0.5) that asserts `Slower` is null. Keep a separate case for 'busy runs are not counted', because the `next` assertion as written relies on there being only four earlier runs. - Not a fault, noted for the owner: a slow run of the plan's branch check or of the landing check goes into the history but is told to nobody. Only a task's check step records `Slower`. This is what the task asked for, and design.md section 8 says it. - Checked and found right: the duration is `result.Duration`, timed after the turn and the queue claim. `CpuReading.AllMs` counts every processor's time (MachineFeed divides it by Cpus), so `other` is a share of the processors. The rule is more than 1.5 times the median and at least 30 s longer (`taken*2 > usual*3 && taken-usual >= 30000`), with five earlier runs needed and up to ten weighed. Reruns of named tests are neither timed nor kept (`selected is null`). A changed command replaces the history. `Slower` is optional on `CheckResult` and left out when null, so old logs still read. The store's lock and replace follow QueueFiles. src/Salon.UI is unchanged. No package or project reference was added. - Not verified: I ran no build and no tests myself; the check step's build and first tier passed. I did not run the process tier, and I did not check live processor readings. | 103730 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Salon now keeps how long each check took, and records a slower run of a task's check step on its `CheckResult`. The Desk's `task_status` says the check, the slower test projects, the time taken and the usual time. SAL-PL-31e is ticked in the plan.  **What the work holds** - **Store:** `src/Salon.Engine/CheckTimes.cs` writes `check-times.json` in the machine's data folder, under the queue's lock. If the store can't be read or written, the check is not affected. - **Rules:** they are as the task gives them. A run is kept only if it passed, ran whole and other work's share of the processors can be told. It is compared and counted only if that share is at most a quarter. A changed check command starts the history anew. - **Record:** `CheckResult` has a new optional `Slower` field, so old logs still read. `src/Salon.UI` is unchanged. - **Docs:** section 8 of `docs/salon/design.md` has a "Check times" part, including what the figures cannot show. - **Wiring:** `IMachineReadings` is registered in `EngineServices.cs`, and the driver and plan branches receive it. I added no packages or project references.  **The review's finding, now fixed:** no test could catch a busy run reported as a slowdown, because the busy run followed only four earlier runs. `CheckTimesTests` now has two separate tests, each for a busy machine and an unreadable share: - A slow run after five earlier counted runs is not told. - Such a run is not counted.  I made the reviewer's change to `CheckTimes.Add` as a trial, and the new test failed for the busy run as it should. I then restored the code.  **Limits you might not expect** - **Windows only:** salon doesn't measure a command's processor time on other systems, so no run is kept there. - **Plan and landing checks:** their runs add to the history, but a slow one is told to nobody, because only a task's check step records it. - **One slow project:** it isn't reported unless the whole check is also slower by the margin.  **Verification** - The `CheckTimesTests` pass after restoring the code. They use stand-in machine readings. - The tests selected by `CheckTimesTests` and `Desk` also passed. - I did not run the whole first tier in this attempt, nor the process tier. - I did not check the live processor readings against a real check on a busy machine. | 24589 | 2d8191e1 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - The last review's finding is fixed. `A_slow_run_on_a_busy_machine_or_one_that_cannot_be_read_is_not_told` in tests/Salon.Engine.Tests/CheckTimesTests.cs now puts the slow run after five earlier counted runs. The busy case (share 0.5) would therefore fail if `CheckTimes.Add` compared runs it does not count. I worked through the stand-in `Machine`'s readings for the build and test checks of each task: they give exactly the share the test asks for. - `A_run_on_a_busy_machine_or_one_that_cannot_be_read_is_not_counted` is now a separate test. It follows four earlier runs, so it fails if the busy or unreadable run were counted as the fifth: the median would stay 100 s and the 200 s run would be reported as slower. - Not a fault, noted for the owner: a slow run of a plan's branch check or of the landing check is added to the history but nobody is told of it. Only a task's check step records `Slower`. This is as the task asked, and section 8 of design.md says so. - I read the whole change again and found it right. The time kept is the command's own (`result.Duration`), without the queue's wait. Reruns of named tests are neither timed nor kept. The rule is more than 1.5 times the median of up to ten earlier counted runs and at least 30 s longer, with at least five earlier runs. A changed command starts the history anew. `Slower` is optional and left out when null, so old logs still read. src/Salon.UI is unchanged, and no package or project reference was added. SAL-PL-31e is ticked and built whole. - Verified: `CheckTimesTests` passes (9 tests). Not verified: I did not run the process tier, and I did not check live processor readings on a busy machine. | 65618 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.Core.Tests.DeskStatusTests.A_status_gives_what_each_s…` and 1 more. It was run twice: Salon.Core.Tests.DeskStatusTests.A_status_gives_what_each_steps_last_attempt_said_its_failed_checks_and_what_was_decided, Salon.Core.Tests.DeskStatusTests.A_path_cannot_pass_for_a_line_of_the_status_and_files_never_committed_are_left_out alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,449 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 7,451 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 3, `report` 1, `plan_step` 1
- implement attempt 2: `test` 1
- implement attempt 3: `test` 3
- review attempt 2: `test` 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 31782 weighted tokens
- nothing new: implement attempt 3: changed no file that its earlier attempts had not; 24589 weighted tokens
- review finding: review attempt 2: passed with findings: "- The last review's finding is fixed. `A_slow_run_on_a_busy_machine_or_one_that_cannot_be_read_is_not_told` in tests/Salon.Engine.Tests/CheckTimesTests.cs now puts the slow run after five earlier counted runs. The busy case (share 0.5) would therefore fail if `CheckTimes.Add` compared runs it does not count. I worked through the stand-in `Machine`'s readings for the build and test checks of each task: they give exactly the share the test asks for. - `A_run_on_a_busy_machine_or_one_that_cannot_be_read_is_not_counted` is now a separate test. It follows four earlier runs, so it fails if the busy or unreadable run were counted as the fifth: the median would stay 100 s and the 200 s run would be reported as slower. - Not a fault, noted for the owner: a slow run of a plan's branch check or of the landing check is added to the history but nobody is told of it. Only a task's check step records `Slower`. This is as the task asked, and section 8 of design.md says so. - I read the whole change again and found it right. The time kept is the command's own (`result.Duration`), without the queue's wait. Reruns of named tests are neither timed nor kept. The rule is more than 1.5 times the median of up to ten earlier counted runs and at least 30 s longer, with at least five earlier runs. A changed command starts the history anew. `Slower` is optional and left out when null, so old logs still read. src/Salon.UI is unchanged, and no package or project reference was added. SAL-PL-31e is ticked and built whole. - Verified: `CheckTimesTests` passes (9 tests). Not verified: I did not run the process tier, and I did not check live processor readings on a busy machine."

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Engine/CheckTimes.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/EngineServices.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `tests/Salon.Engine.Tests/ApprovedPlanRulesTests.cs`
- `tests/Salon.Engine.Tests/CheckRerunTests.cs`
- `tests/Salon.Engine.Tests/CheckTimesTests.cs`
- `tests/Salon.Engine.Tests/StoppedCheckTests.cs`
