---
task: 20261226-2320-reviewed-2
address: SAL-TK-952
workflow: reviewed
steps: SAL-PL-89d
stopped: reviewed
started: 2026-12-26T12:20:55Z
ended: 2026-12-26T13:45:21Z
branch: sal/tk-952
base: 95a3b7a102dd9bd0c7e368aa0185c2b0b71b891a
tokens: 207333
by-model: claude-opus-5-6=38527, claude-sonnet-5-6=130279
budget: 0
---

# Task 20261226-2320-reviewed-2

## Task

> The rule above the gain, from the request this plan was written for: nothing may become stale. A change made by another process, by git or by hand is seen as soon as it is today, and a crash leaves nothing wrong.
>
> ## Where to start
> - `UnfinishedTasks` at the top of `src/Salon.Engine/PlanTasks.cs`. `Read` skips a task once its kept state is finished, before it looks at the log, and otherwise compares the log's length alone. Look at the log first, then compare length and last write time for every task, finished or not.
> - `MergeReopened` in `src/Salon.Core/TaskState.cs` shows what makes a finished task unfinished. `Driver.cs` appends it.
> - `FolderTaskFeed.cs` is the one user, through `_underWay`. It needs no change.
>
> ## Settled
> - Ask the log file itself for its length and time, as `Read` does now with `FileInfo`. A folder's listing can give late times on Windows. Take both before folding, so that a line written meanwhile is seen at the next read.
> - One ask of the disk for each finished task at each read is accepted. Opening its log is not.
> - A log that cannot be read stays as it is handled today: passed over, and read again when it moves.
> - Correct the class's summary, which says that a finished task is never read again.
> - `TaskArchive.cs` is being changed by another task at the same time. Leave it alone.
>
> ## Tests
> - `tests/Salon.Engine.Tests/UnfinishedTasksTests.cs` is new. `TaskArchiveSimulatedTests.cs` shows a small `SimulatedWorld` with task folders written as text and an archive over it. Write real event lines with `SalonJson.SerializeEvent`.
> - Keep one `UnfinishedTasks` across the reads of a test: a new one has nothing kept, and would pass without the change.
> - Nothing counts log opens here. To show that an unmoved finished log is not opened, one way is to put other text of the same length in its place, which would read as unfinished, set the last write time back, and see that the next read does not list the task. Add no counter to the product code for this.
>
> ## Done when
> Both tests pass, and each has been seen to fail: the first with the old skip put back, the second with the log folded at every read.
>
> The step's line, as the user approved it: **Read a reopened task again.** `UnfinishedTasks.Read` in `src/Salon.Engine/PlanTasks.cs` keeps a finished task for good, though `MergeReopened` makes it unfinished again, so the feed's reading of unapproved plans misses the work. A finished task is read again when its log's length or last write time has moved. A test appends `MergeReopened` to a finished task's log from outside and catches the task still left out of the next read. A second test catches a finished task with an unmoved log opened again.
>
> This is step SAL-PL-89d of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A reopened task is now read again, and step `SAL-PL-89d` is ticked in the plan.  **The change:** `UnfinishedTasks.Read` in `src/Salon.Engine/PlanTasks.cs` no longer skips a task once it has finished. It asks every task's log file for its length and last write time, and folds the log again when either has moved. Both are read before folding, so a line written during the fold is picked up next time. I corrected the class summary to match. A finished task now costs one file check per read, as the task accepted.  **Tests:** the new `tests/Salon.Engine.Tests/UnfinishedTasksTests.cs` has two, and I saw each one fail: - With the old skip put back, the reopened-task test failed. - With the log folded at every read, the unmoved-log test failed.  With the fix restored, the build passed, as did the two new tests, `FolderTaskFeedTests` (32) and `FeedCountsTests`. I didn't run the process tier, since nothing here changes what starts git, salon or a server.  I changed only the two files the plan lists for this step, and nothing is left undone. | 70310 | 09998a36 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A task reopened after it finished is now read again, and the tier check that failed last time now passes. Step `SAL-PL-89d` is ticked in the plan.  **The change:** `UnfinishedTasks.Read` in `src/Salon.Engine/PlanTasks.cs` no longer skips a task once it has finished. It asks every task's log file for its length and last write time, and folds the log again only when either has moved. Both are read before folding, so a line written during the fold is picked up next time. I corrected the class summary to match. A finished task now costs one file check per read, which the task accepted.  **Why the check failed:** the new test wrote `new TaskArchive(`, which `TestTierTests` reads as starting a process. The test runs over the simulated repository and starts none. It now builds the archive the way `TaskArchiveSimulatedTests` does.  **Tests:** `tests/Salon.Engine.Tests/UnfinishedTasksTests.cs` is new and has two tests. I saw each fail again against the corrected test file: - With the old skip put back, the reopened-task test failed. - With the log folded at every read, the unmoved-log test failed.  With the fix restored, both pass, as do the `TestTierTests` tests. `RealUseTests`, `FolderTaskFeedTests` and `FeedCountsTests` also passed with the same fix and corrected test file, before I made the two temporary breaks. I didn't run the full first tier, which the workflow's check will do, or the process tier, since nothing here changes what starts git, salon or a server.  I changed only the two files the plan lists for this step, and nothing is left undone. | 59969 | e0feac07 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: No test holds the last-write-time half of the comparison   In `UnfinishedTasks.Read` (`src/Salon.Engine/PlanTasks.cs`), dropping `known.Written != written` would leave both tests of `UnfinishedTasksTests` passing: the reopened log also grows, and the unmoved log keeps both its length and its time. The task asked for only these two tests, so this does not hold the change. A third test could put a log of the same length in place of the finished one, as the second test does, but set a later write time, and expect the task to be listed at the next read. - follow-up: Comment of RefreshUnapproved says only grown logs are folded   The summary of `RefreshUnapproved` in `src/Salon.Host/FolderTaskFeed.cs` ends "Each poll stats the task logs and folds only those that have grown." A log is now also folded when only its last write time has moved. The task said this file needs no change, so the author was right to leave it. SAL-PL-89e lists the file and could change "have grown" to "have moved". | 77054 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,452 tests passed

## Tool calls

- implement attempt 1: `read_file` 6, `search_files` 12, `list_files` 1, `test` 5, `build` 1, `plan_step` 1
- implement attempt 2: `read_file` 5, `search_files` 2, `test` 7, `plan_step` 1
- review attempt 1: `read_file` 3, `search_files` 9, `list_files` 1, `test` 1

## Loops

- check back to implement, iteration 1

## Friction

- waited: 1 h 1 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: No test holds the last-write-time half of the comparison   In `UnfinishedTasks.Read` (`src/Salon.Engine/PlanTasks.cs`), dropping `known.Written != written` would leave both tests of `UnfinishedTasksTests` passing: the reopened log also grows, and the unmoved log keeps both its length and its time. The task asked for only these two tests, so this does not hold the change. A third test could put a log of the same length in place of the finished one, as the second test does, but set a later write time, and expect the task to be listed at the next read. - follow-up: Comment of RefreshUnapproved says only grown logs are folded   The summary of `RefreshUnapproved` in `src/Salon.Host/FolderTaskFeed.cs` ends "Each poll stats the task logs and folds only those that have grown." A log is now also folded when only its last write time has moved. The task said this file needs no change, so the author was right to leave it. SAL-PL-89e lists the file and could change "have grown" to "have moved"."

## Files reported changed

- `src/Salon.Engine/PlanTasks.cs`
- `tests/Salon.Engine.Tests/UnfinishedTasksTests.cs`
