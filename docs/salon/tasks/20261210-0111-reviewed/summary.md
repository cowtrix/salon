---
task: 20261210-0111-reviewed
address: SAL-TK-258
workflow: reviewed
steps: SAL-PL-23d
stopped: reviewed
started: 2026-12-09T14:11:14Z
ended: 2026-12-09T14:15:18Z
branch: sal/tk-258
base: 27d021df861f5b9fa3545073a9883e7b22a7c5f3
tokens: 79017
by-model: claude-opus-5-5=24428, claude-sonnet-5-5=30161
budget: 0
---

# Task 20261210-0111-reviewed

## Task

> Do step SAL-PL-23d: task reads cost less when nothing moved. Re-read src/Salon.Host/FolderTaskFeed.cs first (steps a, b, c changed it: phase timing record, optional ISourceControl/repository predicate, FeedReads counters, look-interval cache) and tests/Salon.Host.Tests (FeedSimulatedTests.cs, FeedGitCallsTests.cs, PageTimingTests.cs).
>
> Decision rule, per phase: make the mend for TaskArchive.Identity only if step a's timing shows the Identity phase above 10 ms for a quiet read, and for TaskArchive.Kept only if the Kept phase is above 10 ms. Get the figures from step a's record: run the process-tier timing test (tests/Salon.Host.Tests/PageTimingTests.cs) if the plan document or code does not already state them. For a phase at or under 10 ms change no file for it, add no test for it, and say its figure in your result. If neither is made, change no file at all.
>
> Wanted where made: in RepositoryTasks the feed calls TaskArchive.Identity again only when the log's creation time or length shows it was replaced (length below the last offset), and TaskArchive.Kept again only when the files it reads have a new stamp, keeping the last answers between. TaskArchive.DrivenBy is still called on every refresh. The feed counts each call it makes to Identity and Kept in FeedReads (from step b; the counters may already be incremented, check they count calls actually made). src/Salon.Engine, IRepository, ISourceControl and the git adapter are not changed. Behaviour must be unchanged otherwise.
>
> Tests: tests/Salon.Host.Tests/TaskReadCountTests.cs, first tier, on SimulatedTestRepo and a temporary folder, no clock assertions:
> - A_log_that_only_grew_is_not_read_at_its_start: the FeedReads start-of-log counter does not move over refreshes after a new line.
> - A_replaced_log_is_still_seen: the counter moves and the new identity shows.
> - A_kept_reply_is_seen_when_its_file_changes: by the kept-file counter.
> - A_lock_taken_is_seen_at_once.
> - A_lock_whose_process_has_gone_is_seen_on_the_next_refresh.
> Write only the tests for mends actually made (the lock tests hold DrivenBy still runs each refresh; write them if either mend is made).
> Docs: where made, add to docs/salon/manual/server.md, under the heading of how the feed reads, that a task's log start and kept replies are read again only when their files change.
>
> Territory: src/Salon.Host/**, src/Salon.Core/**, src/Salon.UI/**, tests/**, docs/salon/manual/page.md, docs/salon/manual/server.md. Done when it builds and all tests pass.
>
> The step's line, as the user approved it: **Task reads cost less when nothing moved.** In `src/Salon.Host/FolderTaskFeed.cs`, the feed calls `TaskArchive.Identity` again only when the log's creation time or its length shows it was replaced (a length below the last offset), and `TaskArchive.Kept` again only where the files it reads have a new stamp, and keeps the last answers between. `DrivenBy` is still called on every refresh. The feed counts each call it makes to `Identity` and `Kept` in `FeedReads` (defined by `SAL-PL-23b`). `src/Salon.Engine` is not changed. The step is made only where `SAL-PL-23a` shows `Identity` or `Kept` above 10 ms, and for a phase at or under 10 ms it changes no file for that phase and says in its result the figure. The test file is `tests/Salon.Host.Tests/TaskReadCountTests.cs`, in the first tier, on `SimulatedTestRepo` and a temporary folder: `A_log_that_only_grew_is_not_read_at_its_start` holds that the `FeedReads` start-of-log counter does not move over refreshes after a new line; `A_replaced_log_is_still_seen` holds that the counter moves and the new identity shows; `A_kept_reply_is_seen_when_its_file_changes` holds by the kept-file counter; `A_lock_taken_is_seen_at_once`; and `A_lock_whose_process_has_gone_is_seen_on_the_next_refresh`. Where the step is made, the step adds to `docs/salon/manual/server.md`, under the heading of how the feed reads, that a task's log start and kept replies are read again only when their files change.
>
> This is step SAL-PL-23d of the plan in docs/salon/plans/SAL-PL-23-what-the-times-show-is-mended.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made neither mend and changed no source, test or doc file. The only change is that I ticked step d in the plan, through `plan_step`.  I took the figures from step a's record (SAL-TK-251, in `docs/salon/tasks/20261209-2331-reviewed/summary.md`). I did not rerun the timing test. It runs in the process tier, and a passing run shows no output through my tools.  - **`Identity`:** it is not among the phases above 10 ms for a quiet read, so I never saw its exact quiet figure. The record lists only phases above 10 ms for a quiet read, and the one other read it gives for `Identity` is 12 ms after a line in a plan task. It was 553 ms on the first read, but the rule is about a quiet read. - **`Kept`:** 6 ms on the first read, and under 10 ms on a quiet read.  So the `TaskReadCountTests.cs` tests and the `server.md` text are not written. The lock tests are skipped too, since you wanted them only if a mend was made.  Step a's quiet figures came from one outlier read of 232 ms, against a 122.5 ms median. Its phase split is indicative, not exact.  If you want `Identity` mended anyway, the first read and the read after a new line are where it costs time. That would be a change to the plan's decision rule, not something I could settle here. | 30161 | f0c81567 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does not alter the code. Its only edit ticks SAL-PL-23d in docs/salon/plans/SAL-PL-23-what-the-times-show-is-mended.md. This follows the decision rule. SAL-TK-251's record (docs/salon/tasks/20261209-2331-reviewed/summary.md) gives the quiet-read phases above 10 ms as RefreshUnapproved (154 ms) and the branch resolves (40 ms) only. Every other phase is under 10 ms, Identity and Kept among them. So neither mend applies, and the step correctly adds no test file and no server.md text. - Ticking the step is right. Its line says that for a phase at or under 10 ms no file is changed, and that is what was done. - The figures are indicative. SAL-TK-251 gives no single number for Identity or Kept on a quiet read, only that every other phase was under 10 ms, taken from one outlier read of 232 ms. Its other reads put Identity at 553 ms on the first read and 12 ms after a line in a plan task, and Kept at 6 ms on the first read. The rule covers the quiet read only, so these do not change the decision. They do bear on SAL-PL-23g, which handles the first read. - Not verified: I cannot see the implement step's last message, so I could not check that it states the Identity and Kept figures as the step asks. I did not run the process-tier timing test again myself; its output does not show for a passing test. - On the counters: FeedReads.CountIdentity and CountKept are incremented just before each archive.Identity and archive.Kept call in RepositoryTasks (src/Salon.Host/FolderTaskFeed.cs:915-916 and 947-948), so they count calls actually made. | 48856 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,748 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- The change does not alter the code. Its only edit ticks SAL-PL-23d in docs/salon/plans/SAL-PL-23-what-the-times-show-is-mended.md. This follows the decision rule. SAL-TK-251's record (docs/salon/tasks/20261209-2331-reviewed/summary.md) gives the quiet-read phases above 10 ms as RefreshUnapproved (154 ms) and the branch resolves (40 ms) only. Every other phase is under 10 ms, Identity and Kept among them. So neither mend applies, and the step correctly adds no test file and no server.md text. - Ticking the step is right. Its line says that for a phase at or under 10 ms no file is changed, and that is what was done. - The figures are indicative. SAL-TK-251 gives no single number for Identity or Kept on a quiet read, only that every other phase was under 10 ms, taken from one outlier read of 232 ms. Its other reads put Identity at 553 ms on the first read and 12 ms after a line in a plan task, and Kept at 6 ms on the first read. The rule covers the quiet read only, so these do not change the decision. They do bear on SAL-PL-23g, which handles the first read. - Not verified: I cannot see the implement step's last message, so I could not check that it states the Identity and Kept figures as the step asks. I did not run the process-tier timing test again myself; its output does not show for a passing test. - On the counters: FeedReads.CountIdentity and CountKept are incremented just before each archive.Identity and archive.Kept call in RepositoryTasks (src/Salon.Host/FolderTaskFeed.cs:915-916 and 947-948), so they count calls actually made."
