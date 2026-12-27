---
task: 20261227-0643-reviewed-2
address: SAL-TK-990
workflow: reviewed
steps: SAL-PL-89m
stopped: reviewed
started: 2026-12-26T19:43:12Z
ended: 2026-12-26T20:11:19Z
branch: sal/tk-990
base: 2bdee064267b3eb0bbd4f13b7cea993399d61ac8
tokens: 417431
by-model: claude-opus-5-6=115737, claude-sonnet-5-6=185957
budget: 0
---

# Task 20261227-0643-reviewed-2

## Task

> **Where it starts**, all in `src/Salon.Host/FolderTaskFeed.cs` unless named
> - `RepositoryTasks.Unmoved` (about line 1301) is asked at each refresh for each finished task (`Followed.Stripped`). It stats the log, reads the driver through `archive.DrivenBy`, and opens `replies.jsonl` through `archive.Kept` only to compare a count.
> - `RepositoryTasks.Read` strips a task and sets `LogStamp`. Whatever `Unmoved` is to compare must be taken there, before the files are read, so that a write made meanwhile is seen next time.
> - `RepositoryPlans.Refresh` stats each plan's log (`log.Stamp()`, line 601). `RefreshUnapproved` (line 756) stats each again to fill `logged` (line 761).
> - `src/Salon.Engine/TaskArchive.cs` has `Events`, `Kept` and `DrivenBy`; the one listing of a task's folder belongs beside them. The names of the files are in `src/Salon.Engine/TaskLock.cs` (`task.owner`) and `src/Salon.Engine/KeptReplies.cs` (`replies.jsonl`).
>
> **What is settled**
> - Nothing may show later than it does now. The saving never comes before that.
> - Do not skip the listing because the task folder's own last write time stands: a write into a file already there does not move it.
> - No `task.owner` in the listing means no driver. Where one is there, left by a driver that died or held by one that runs, ask `DrivenBy` as now, since whether its process lives is in no file. Say this exception in `server.md`.
> - No `replies.jsonl` in the listing means no kept moves. Where one is there, its length and time in the listing may stand in for reading it, but only if they are right as soon as a write has ended. Prove that with a test that appends to the file. If they lag on Windows, ask the file itself and say so in your report.
> - The checks that a folder or file is no link stay.
> - The stat that `UnfinishedTasks.Read` (`src/Salon.Engine/PlanTasks.cs`) makes of each log is a different reader's. It stays, and is not part of the count for `Unmoved`.
> - `RefreshUnapproved` takes which plans have a log from the stamps that `Refresh` has just taken. Where a stamp could not be taken, keep what happens today. It already gets its task ids through `TaskArchive`, which shares the look's listing (`TaskListing`, opened at line 360). Hold that with a test and add no other sharing.
> - The comment above `RefreshUnapproved` ends "folds only those that have grown". Make it "have moved": a log is folded again when its length or its write time changes.
>
> **Tests**
> - Copy `tests/Salon.Host.Tests/FeedCountsTests.cs`: `LargeWorld.OnSimulated()`, `SimulatedFeeds.Feed`, `SteppedTime`, and the counts in `feed.Reads`. Those counts are in `src/Salon.Host/FeedReads.cs`, which has none for stats of a log or listings of a folder. Add them there. `tests/Salon.Host.Tests/FinishedTaskFeedTests.cs` has tests on stripped tasks.
> - For another process's write, append `MergeReopened` to a finished task's log file, as `tests/Salon.Engine.Tests/UnfinishedTasksTests.cs` does.
> - For a driver, take the task's lock with `TaskLock.Take`.
> - Add one test that the step's line does not name, for `UnfinishedTasks.Read`: a finished task's log is rewritten to the same length so that it reads as unfinished, only its write time moves, and the task is unfinished at the next read. It belongs in `UnfinishedTasksTests.cs`, beside the test that keeps both the same.
>
> **Manual**
> In `server.md`, under "How the feed reads", add an item on what a refresh asks of a finished task.
>
> The step's line, as the user approved it: **Ask less of finished tasks.** In `FolderTaskFeed.cs`, `RepositoryTasks.Unmoved` comes to cost a quiet finished task one ask about its log and at most one listing of its folder, in place of the separate asks about log, driver and kept moves. `RefreshUnapproved` uses the listing of the look and does not stat a plan's log twice in a refresh. `UnfinishedTasks` keeps what SAL-PL-89d made it do. The log's own length and time are asked of the file, not taken from a folder listing. `server.md` says what a refresh asks of a finished task. Tests copy `FeedCountsTests` over `LargeWorld` with ended tasks and catch: asks or log opens beyond the one stat and listing for each ended task; a finished task that goes on by another process's write and still shows as finished; a driver that takes a finished task up and is not shown; and a kept move made by hand and not shown.
>
> This is step SAL-PL-89m of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-89m` is built and ticked. The build passes, and all `Salon.Host.Tests` and the `UnfinishedTasks` tests pass in the first tier.  **What changed** - **Finished tasks:** a quiet one now gets one stat of its log and one listing of its folder from `Unmoved`. The listing is the new `TaskArchive.Files`. - **Driver and kept moves:** the driver is asked about only where `task.owner` is listed. `replies.jsonl` is compared by its listed length and time instead of being read. - **Unfinished tasks too:** `Read` takes the listing before reading any file. So for every task it reads, it asks about a driver only where `task.owner` is there, and opens `replies.jsonl` only where that is there. - **Plan logs:** `RefreshUnapproved` uses the stamps `Refresh` has just taken. It stats a log again only where that first ask failed. - **Manual:** `server.md` has the new item on finished tasks, including the `task.owner` exception.  **The listing on Windows** did not lag: straight after each of 20 writes, it gave the same length and time as the file itself. A test in `FinishedCountsTests.cs` holds that, so I did not fall back to asking the file.  **Choices you might want to check** - **A linked `replies.jsonl`** is still read, because the listing shows the link's length and time, not those of the file it points to. No test covers this case, since making a file link needs extra rights on Windows. - **The shared tasks-folder listing** is already held by `ListingCountsTests.A_quiet_refresh_of_the_feed_lists_the_tasks_folder_once`, so I added no second test. - **Cost that remains:** listing the tasks folder still stats each finished task's `workflow.json` and `events.jsonl`, and `UnfinishedTasks` stats each log again. Both were settled as staying.  **Files outside the step's list** - `src/Salon.Host/FeedReads.cs` has the new counts the task asked for. - `tests/Salon.Engine.Tests/UnfinishedTasksTests.cs` has the requested test for a log rewritten at the same length.  I did not run the process tier, as nothing that starts git, salon or a server changed. I also did not time a refresh, so the saving is shown only as counts. | 185957 | ab103b67 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: server.md leaves out a third ask of plans' finished tasks   The new item "A finished task" in docs/salon/manual/server.md (lines 1266-1268) says "Two other readers still ask of each task for themselves": the listing of the tasks folder, and the list of unfinished tasks. There is a third, for tasks of approved plans. In a quiet refresh, RepositoryPlans.Refresh (src/Salon.Host/FolderTaskFeed.cs, the line comparing before.Escalations.Logs with SpendingLimit.Stamps(before.Escalations.Paths)) asks the length and time of every log in SpendingLimit.PlanLogs. That list holds all the plan's tasks, merged ones too, and the plan can itself have landed. The sentence is literally true, as this reader asks only of plans' tasks, but a reader will take the two to be all. The item "A plan's escalations" does not fill the gap: it speaks only of unmerged tasks. Suggested addition: "What a plan has used is counted from its tasks' logs, so the length and time of each, a finished task's too, are asked again for each approved plan." The code is as the step asked: the brief kept other readers out of the count for Unmoved. This ask is also what is left to save if finished tasks are to cost still less. - unverified: A linked replies.jsonl is held by no test   Where replies.jsonl is a link, Unmoved reads the file and compares the number of moves, as it did before the change. By reading, TaskArchive.Files and RepositoryTasks.Unmoved do this rightly. No test covers it, since making a file link on Windows needs extra rights, and I have no tool that makes one. To check by hand: in an elevated shell, replace a merged task's replies.jsonl with a symbolic link to a file elsewhere, open the page, then append a QuestionReplied line to the target file. The reply should show on the task at the next refresh. | 231474 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,645 tests passed

## Tool calls

- implement attempt 1: `search_files` 16, `read_file` 22, `build` 4, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 13, `search_files` 11, `test` 1

## Friction

- waited: 12 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: server.md leaves out a third ask of plans' finished tasks   The new item "A finished task" in docs/salon/manual/server.md (lines 1266-1268) says "Two other readers still ask of each task for themselves": the listing of the tasks folder, and the list of unfinished tasks. There is a third, for tasks of approved plans. In a quiet refresh, RepositoryPlans.Refresh (src/Salon.Host/FolderTaskFeed.cs, the line comparing before.Escalations.Logs with SpendingLimit.Stamps(before.Escalations.Paths)) asks the length and time of every log in SpendingLimit.PlanLogs. That list holds all the plan's tasks, merged ones too, and the plan can itself have landed. The sentence is literally true, as this reader asks only of plans' tasks, but a reader will take the two to be all. The item "A plan's escalations" does not fill the gap: it speaks only of unmerged tasks. Suggested addition: "What a plan has used is counted from its tasks' logs, so the length and time of each, a finished task's too, are asked again for each approved plan." The code is as the step asked: the brief kept other readers out of the count for Unmoved. This ask is also what is left to save if finished tasks are to cost still less. - unverified: A linked replies.jsonl is held by no test   Where replies.jsonl is a link, Unmoved reads the file and compares the number of moves, as it did before the change. By reading, TaskArchive.Files and RepositoryTasks.Unmoved do this rightly. No test covers it, since making a file link on Windows needs extra rights, and I have no tool that makes one. To check by hand: in an elevated shell, replace a merged task's replies.jsonl with a symbolic link to a file elsewhere, open the page, then append a QuestionReplied line to the target file. The reply should show on the task at the next refresh."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Host/FeedReads.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Engine.Tests/UnfinishedTasksTests.cs`
- `tests/Salon.Host.Tests/FinishedCountsTests.cs`
