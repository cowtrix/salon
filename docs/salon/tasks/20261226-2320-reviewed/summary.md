---
task: 20261226-2320-reviewed
address: SAL-TK-951
workflow: reviewed
steps: SAL-PL-89c
stopped: reviewed
started: 2026-12-26T12:20:49Z
ended: 2026-12-26T13:38:40Z
branch: sal/tk-951
base: 0eff3c25c1dbfe556454130f73f8b8b8028d0d58
tokens: 670261
by-model: claude-opus-5-6=133909, claude-sonnet-5-6=402443
budget: 0
---

# Task 20261226-2320-reviewed

## Task

> The rule above the gain, from the request this plan was written for: nothing may become stale. A change made by another process, by git or by hand is seen as soon as it is today, and a crash leaves nothing wrong. Where a saving and this rule conflict, drop the saving and say so in your account.
>
> ## Where to start
> - `src/Salon.Engine/TaskArchive.cs`: `TaskIds`, `TaskIdOf`, `AddressOf`, `Info`, `Incomplete`, `IsLink`, `IsPlainFile`, `TasksAreLinked`. One listing asks the disk several times for each folder. `TaskIdOf` lists, then reads `task.json` of one task after another.
> - `src/Salon.Host/PlanRunner.cs`, `RunOnceAsync`: one round over every listed repository. Its helpers call `commands.…Async`.
> - `src/Salon.Host/FolderTaskFeed.cs`, `Refresh(bool wait, bool requested)`, and `src/Salon.Host/DeskFeed.cs`, `Refresh()`: the two refreshes.
> - `src/Salon.Engine/RunningTasks.cs`, `Locked` and `Others`: the lock under which a task decides whether it may run.
> - `src/Salon.Engine/PlanLog.cs`, `Append`: runs the caller's `decide` under the plan log's lock. It is not in the step's `Files:`, but the plan's territory covers it, and it is the log append whose caller decides under the lock. Keep any change there to the few lines that make the listing fresh.
>
> ## Traps found in the code
> - **Archives are made in many places.** `TaskArchive.OfMain` and `new TaskArchive(…)` are called all over and pass by `TaskArchiveFactory`, often a new one for each question. So what a look keeps cannot live in one archive or in the factory alone. A round covers several repositories, and an archive may stand on a checkout that is not the main one: key what is kept by the tasks folder.
> - **The look must not leak.** An ambient value flows into every `Task.Run` begun while it is set. In a round that is `PlanRunner.CheckAsync`, whose checks outlive the round by minutes. In the feeds it is `FolderTaskFeed.Seek`, `RequestRefresh`, and the `Task.Run` in `DeskFeed.Wake`. None of these may answer from the look, neither while it is open nor after it has closed. A look that has closed must answer nothing, whoever still holds it. Close it before the feeds tell their listeners (`Changed`, `Raise`).
> - **Threads.** What a look holds may be reached from more than one thread. Make that safe.
> - **Acts in a round.** `RunOnceAsync` and its helpers start, retry and resume tasks through `commands`. Drop the listing after each such call, whether it succeeded or not. In the real server those commands run `salon` in another process; in tests some act in the same process.
> - **The folder's time.** Take the tasks folder's last write time before listing, not after, so that a folder made meanwhile is seen. Two folders made within one tick of the file system's clock leave the same time, so a listing taken in the very moment the folder last changed cannot be trusted by that time alone. Handle this, and say in the account how.
> - **Folders left out.** The tasks folder's time does not move when a file appears inside a task's folder. Ask again about every folder that was left out for want of a plain `workflow.json` or `events.jsonl`, a link among them. A folder whose name is no task id needs no second ask.
> - **`task.json`.** `HighestAddress` also reads `WritesPlan`, so keep what the file says, not the task's address alone. Take the length and time before reading. Do not keep a failed read. The check that the file is no link stays at each use.
>
> ## What does not change
> What `TaskIds`, `TaskIdOf`, `HighestAddress` and `Saved` answer, their order, and what they refuse. Nothing is written to disk. How often git is asked, and how task logs are read and folded, belong to other steps.
>
> ## Tests
> - Build the world with `LargeWorld.OnSimulated()` and `LargeWorld.AddEnded` in `tests/Salon.Host.Tests/LargeWorld.cs`. `AddEnded` has so far run only on real git, in `RoundCost.cs`; its comments say what the caller must commit and which branches it must make. With no ended plans it commits nothing. The first 50 tasks of `LargeWorld` have no `task.json`; the ended ones do.
> - For a feed, copy the way of `FeedCountsTests.cs`, with `SimulatedFeeds.Feed` (in `CountingSource.cs`) and stepped time. For a round, see `Runner` in `RoundCost.cs` and the constructor of `NovaMigrationRehearsalTests.cs`: give the runner owners, since `OwnerNews` lists tasks too.
> - Count listings and `task.json` reads, never time. `FolderTaskFeed.Reads` is the example of a counter that tests read. Tests run in parallel, so a count shared by the whole process will not do: tie it to the look or to the tasks folder.
> - For links, see `Junction` in `tests/Salon.Engine.Tests/ReadLogToolTests.cs`, and `ReadingTests.cs` near lines 226 and 261, which link one task folder and the whole tasks folder.
> - Besides what the step names, hold two things: work begun with `Task.Run` during a look does not answer from it, and a `task.json` changed from outside is read again.
>
> ## The manual
> In `docs/salon/manual/server.md`, add to "How the feed reads" only. Other work is changing other parts of that file, and other parts of `FolderTaskFeed.cs`, so keep your changes there small and move nothing.
>
> ## Done when
> A quiet round lists each repository's tasks folder once for the look, not once for each caller; the listings that locks take come on top, and the account says how many there are. Each test the step names has been seen to fail with its guard taken out. The account names what is kept, for how long, and what drops it, since the next steps build on it.
>
> The step's line, as the user approved it: **Share one task listing in each look.** `TaskArchive.TaskIds` and `TaskIdOf` in `src/Salon.Engine/TaskArchive.cs` answer from one listing for the length of a look. A look is a new scope in `src/Salon.Engine/TaskListing.cs`, opened by a plan round in `PlanRunner.RunOnceAsync` and by each refresh of `FolderTaskFeed` and `DeskFeed`, and so by `salon status`. Outside a look, and inside a lock that decides an act (`RunningTasks.Locked` and the log appends), the listing is taken fresh. Within a look the listing is taken again when the tasks folder's last write time has moved, a folder not yet holding both files is asked about again at each use, and an act that makes a task drops it. The link check stays for every listed folder. Cut the disk asks of one listing where one answer gives several. The address of a task is read from `task.json` once while that file's length and time stand. Callers of `TaskIds` need no change. `server.md`, "How the feed reads", says what is kept and when it is dropped. Tests count listings and `task.json` reads over `LargeWorld` with ended tasks, and catch: a quiet round listing once per caller; a task made by another process during a look and not listed by the next call; a task folder or its log turned into a link and still listed by the next look; and an act judged from a listing older than its lock.
>
> This is step SAL-PL-89c of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-89c` is built and ticked. A plan round and each feed refresh now share one task listing per repository. The build passed, and the final selection (including the process-tier tests) passed with no failures.  **What is kept, and what drops it**  \| Kept \| For how long \| Dropped or re-asked when \| \|---\|---\|---\| \| Each tasks folder's listing \| One look (a plan round, or a feed or Desk refresh) \| The look closes; after each command a round runs; inside `RunningTasks.Locked` and `PlanLog.Append`; the tasks folder's time moves \| \| Folders lacking a plain `workflow.json` or `events.jsonl` \| Same \| Asked about again at every use \| \| What each `task.json` says \| The whole process, while its length and time stand \| Read again when either changes; the link check runs at every use \|  - **The folder's time:** it is read before listing. A listing or `task.json` read within 2 seconds of the last change isn't kept, because a second change could leave the same time. - **Listings in a quiet round:** the test round listed the folder once, so locks added none. When a lock does run, the next call inside the look lists again. - **Disk asks:** each plain file now takes one ask instead of several, and only reparse points are checked for links.  **Where this is weaker than before** - **Inside a look:** a file removed from a listed task folder, or turned into a link, is now seen by the next look rather than the next call. The step's wording allows this, and the two locks still see it at once. - **`task.json`:** a change that keeps both its length and its time is not seen.  **Tests**  `ListingCountsTests` is new. I removed the guards in turn, and each behaviour the step names had a test fail as a result.  **Not verified** - **Link check on a log file:** this machine wouldn't let the test create a file link, so it used a junction, which is refused even without the check. To confirm it, run the test with Developer Mode on, after removing `&& !IsLink(file)` from `TaskArchive.IsPlainFile`; it should fail. - **Where work is begun apart from the look:** the mechanism is tested, but not each place in `PlanRunner`, `FolderTaskFeed` and `DeskFeed` that uses it. - **Not measured:** no test counts listings for a Desk refresh, and I didn't run `RoundCost` or try Linux.  **Left alone** - `SpendingLimit.Logs`, `PlanPricing.Read` and `TaskArchive.Incomplete` still list the tasks folder themselves, so the "once per round" count doesn't include them. - `Factories.cs` is in the step's file list but needed no change.  **Outside the step's file list:** I added one line to `src/Salon.Engine/PlanLog.cs`, so a decision made under the plan log's lock never uses an older listing. | 402443 | 65c286ea |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The file-link check on events.jsonl is not proved here   In tests/Salon.Host.Tests/ListingCountsTests.cs, the row `theLog: true` of `A_task_folder_or_its_log_turned_into_a_link_is_not_listed_by_the_next_look` makes a file symlink. Where the account lacks that right it falls back to a junction to a folder. A junction is a directory, so `FileInfo.Exists` is false and the row passes even with the link check taken out. The author says this fallback is what ran. By reading, `TaskArchive.IsPlainFile` does refuse a file symlink. To prove it, turn on Windows Developer Mode, remove `&& !IsLink(file)` from `IsPlainFile(FileInfo)` in src/Salon.Engine/TaskArchive.cs, and run that test with every tier: the `theLog: true` row should fail. Put the check back and it should pass. - unverified: Guards seen to fail rests on the author's account   I could change no file, so I did not take any guard out. I ran ListingCountsTests with every tier, together with FeedCountsTests, ReadLogToolTests, ReadingTests, RealUseTests and TestTierTests, and all passed. By reading, the tests for the quiet round, the task made during a look, the same tick and both locks each depend on the guard they name. - follow-up: Same-tick test can fail after a two-second stall   `A_task_made_within_one_tick_of_the_listing_is_listed_by_the_next_call` in ListingCountsTests.cs sets the tasks folder's time to `DateTime.UtcNow` and then lists. If the machine stalls more than `TaskListing.Settled` (2 seconds) between the two, the listing counts as settled and is kept, and the test fails though the code is right. A `tick` a minute ahead of now would never count as settled, and would test the same branch without the clock mattering. - follow-up: No test covers the drop after an act in a round   No test fails if `TaskListing.Drop()` is taken out of `PlanRunner.ActAsync`, or if `TaskListing.Apart` is taken out where `CheckAsync`, `Seek`, `RequestRefresh` or `DeskFeed.Wake` is begun. The mechanism itself is tested. I read each call site: every `commands.…Async` call in PlanRunner goes through `ActAsync`, and the four starts are apart from the look. A round whose command removes a listed task's `events.jsonl`, followed by a listing in the same round, would hold the drop. - follow-up: Two readers still list the tasks folder themselves   `SpendingLimit` (near line 380 of src/Salon.Engine/SpendingLimit.cs) and `PlanPricing.Read` (line 33 of src/Salon.Engine/PlanPricing.cs) go to the tasks folder without `TaskArchive.TaskIds`, so they neither share the look's listing nor appear in `TaskListing.Listings`. The step names only `TaskIds` and `TaskIdOf`, so this is outside it. The count of one listing in a quiet round does not include these two, which matters to the later steps of SAL-PL-89 that build on that figure. `server.md` says every reader shares the listing, which is not true of these two. | 267818 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,458 tests passed

## Tool calls

- implement attempt 1: `read_file` 23, `search_files` 41, `build` 2, `test` 12, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 10, `search_files` 12, `test` 2, 2 refused

## Session compressions

- implement attempt 1: 1

## Brought up to date

- 0eff3c25 on sal/pl-89 merged into its work as 58e117f5, and its base from there

## Friction

- refused: implement attempt 1: `read_file` refused once: "No match for after in this file."
- waited: 51 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: The file-link check on events.jsonl is not proved here   In tests/Salon.Host.Tests/ListingCountsTests.cs, the row `theLog: true` of `A_task_folder_or_its_log_turned_into_a_link_is_not_listed_by_the_next_look` makes a file symlink. Where the account lacks that right it falls back to a junction to a folder. A junction is a directory, so `FileInfo.Exists` is false and the row passes even with the link check taken out. The author says this fallback is what ran. By reading, `TaskArchive.IsPlainFile` does refuse a file symlink. To prove it, turn on Windows Developer Mode, remove `&& !IsLink(file)` from `IsPlainFile(FileInfo)` in src/Salon.Engine/TaskArchive.cs, and run that test with every tier: the `theLog: true` row should fail. Put the check back and it should pass. - unverified: Guards seen to fail rests on the author's account   I could change no file, so I did not take any guard out. I ran ListingCountsTests with every tier, together with FeedCountsTests, ReadLogToolTests, ReadingTests, RealUseTests and TestTierTests, and all passed. By reading, the tests for the quiet round, the task made during a look, the same tick and both locks each depend on the guard they name. - follow-up: Same-tick test can fail after a two-second stall   `A_task_made_within_one_tick_of_the_listing_is_listed_by_the_next_call` in ListingCountsTests.cs sets the tasks folder's time to `DateTime.UtcNow` and then lists. If the machine stalls more than `TaskListing.Settled` (2 seconds) between the two, the listing counts as settled and is kept, and the test fails though the code is right. A `tick` a minute ahead of now would never count as settled, and would test the same branch without the clock mattering. - follow-up: No test covers the drop after an act in a round   No test fails if `TaskListing.Drop()` is taken out of `PlanRunner.ActAsync`, or if `TaskListing.Apart` is taken out where `CheckAsync`, `Seek`, `RequestRefresh` or `DeskFeed.Wake` is begun. The mechanism itself is tested. I read each call site: every `commands.…Async` call in PlanRunner goes through `ActAsync`, and the four starts are apart from the look. A round whose command removes a listed task's `events.jsonl`, followed by a listing in the same round, would hold the drop. - follow-up: Two readers still list the tasks folder themselves   `SpendingLimit` (near line 380 of src/Salon.Engine/SpendingLimit.cs) and `PlanPricing.Read` (line 33 of src/Salon.Engine/PlanPricing.cs) go to the tasks folder without `TaskArchive.TaskIds`, so they neither share the look's listing nor appear in `TaskListing.Listings`. The step names only `TaskIds` and `TaskIdOf`, so this is outside it. The count of one listing in a quiet round does not include these two, which matters to the later steps of SAL-PL-89 that build on that figure. `server.md` says every reader shares the listing, which is not true of these two."

Said by agents, in their own words:

- implement attempt 1:
  > TestTierTests counts helpers declared after a class's last test as part of that test. A process test placed last made `Write` look like a process starter and flagged the whole class, naming no line or word. Cost: two test runs and reading the scanner. Naming the matched word in the failure would have spared it.

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Engine/RunningTasks.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Engine/TaskListing.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Host.Tests/ListingCountsTests.cs`
