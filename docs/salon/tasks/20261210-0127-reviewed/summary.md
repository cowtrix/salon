---
task: 20261210-0127-reviewed
address: SAL-TK-262
workflow: reviewed
steps: SAL-PL-23f
stopped: reviewed
started: 2026-12-09T14:27:42Z
ended: 2026-12-09T14:32:52Z
branch: sal/tk-262
base: f185dfd4eedd73033e806bcfa1b11637dcae421d
tokens: 87529
by-model: claude-opus-5-5=29220, claude-sonnet-5-5=29089
budget: 0
---

# Task 20261210-0127-reviewed

## Task

> Do step SAL-PL-23f: icon, lock and log reads cost less. Re-read src/Salon.Host/FolderTaskFeed.cs and src/Salon.Host/FeedReads.cs first (steps a-e changed them: phase timing record, optional ISourceControl/repository predicate, FeedReads counters, look-interval cache, Identity/Kept caches, per-task plan views), and the existing tests in tests/Salon.Host.Tests. Reuse existing test helpers.
>
> Decision rule, per mend: each of the three is made only if step a's timing shows its phase above 10 ms for a quiet read: icon (RepositoryIcon.DataAddress), DrivenBy (lock file read), log read (opening a task's log; Identity and ReadFrom each open it). Get figures from step a's record (run the process-tier tests/Salon.Host.Tests/PageTimingTests.cs if the plan document or code does not state them). For a phase at or under 10 ms change no file for it, write no test for it, and say its figure in your result. If none is made, change no file at all.
>
> Wanted where made:
> - Icon: keep RepositoryIcon.DataAddress per repository beside the stamp of the icon files it reads; ask again only when the stamp moves.
> - Lock: keep what TaskLock.Driver read from each task's lock file beside that file's stamp; on EVERY refresh still ask ProcessIdentity.IsAlive for the process it names, so a driver's death is seen on the next refresh. No check made only every few seconds.
> - Log: read a task's log tail once per refresh, taking its length and its new lines from one open where Identity and ReadFrom now open it twice (note step d may already have made Identity rarer; make the remaining double open one).
> - The feed counts the icon reads, lock-file reads and log opens in FeedReads (add counters there). src/Salon.Engine, IRepository, ISourceControl and the git adapter are not changed. Behaviour otherwise unchanged.
>
> Tests: tests/Salon.Host.Tests/FeedFileReadTests.cs, first tier, on SimulatedTestRepo and a temporary folder, no clock assertions, only for mends made:
> - An_icon_is_read_again_only_when_its_files_change (counters).
> - A_lock_file_is_read_again_only_when_its_stamp_moves (counters).
> - A_driver_whose_process_has_gone_is_seen_on_the_next_refresh (the stamp cache does not hide a death).
> - A_refresh_with_a_new_line_opens_the_log_once (log-open counter).
> Docs: where made, add to docs/salon/manual/server.md, under the heading of how the feed reads, that icons and lock files are read again only when they change.
>
> Territory: src/Salon.Host/**, src/Salon.Core/**, src/Salon.UI/**, tests/**, docs/salon/manual/page.md, docs/salon/manual/server.md. Done when it builds and all tests pass.
>
> The step's line, as the user approved it: **Icon, lock and log reads cost less.** In `src/Salon.Host/FolderTaskFeed.cs`, the feed keeps `RepositoryIcon.DataAddress` per repository beside the stamp of the icon files it reads and asks again only when the stamp moves; keeps what `TaskLock.Driver` read from each task's lock file beside that file's stamp, and on every refresh still asks `ProcessIdentity.IsAlive` for the process it names, so a driver's death is seen on the next refresh; and reads a task's log tail once per refresh, taking its length and its new lines from one open where `Identity` and `ReadFrom` now open it twice. The feed counts the icon reads, lock-file reads and log opens in `FeedReads` (defined by `SAL-PL-23b`). `src/Salon.Engine` is not changed. Each of the three is made only where `SAL-PL-23a` shows its phase above 10 ms; for a phase at or under 10 ms the step changes no file for it and says its figure in its result. The test file is `tests/Salon.Host.Tests/FeedFileReadTests.cs`, in the first tier, on `SimulatedTestRepo` and a temporary folder: `An_icon_is_read_again_only_when_its_files_change` and `A_lock_file_is_read_again_only_when_its_stamp_moves` hold by the counters; `A_driver_whose_process_has_gone_is_seen_on_the_next_refresh` holds that the stamp cache does not hide a death; `A_refresh_with_a_new_line_opens_the_log_once` holds by the log-open counter. Where made, the step adds to `docs/salon/manual/server.md`, under the heading of how the feed reads, that icons and lock files are read again only when they change.
>
> This is step SAL-PL-23f of the plan in docs/salon/plans/SAL-PL-23-what-the-times-show-is-mended.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made none of the three mends and changed no file. Step a's timing (SAL-TK-251) puts all three phases at or under 10 ms for a quiet read. The step's own rule then says to change nothing, write no test and give the figure. I ticked step f, which writes only to the plan's document.  Step a's figures are from one run on 50 tasks, 300 agents and a plan of 40 steps, on real git. The phase split comes from a single read, not a median:  \| Phase \| Quiet read \| First read \| \|---\|---\|---\| \| Icon (`RepositoryIcon.DataAddress`) \| under 10 ms \| 1 ms \| \| `DrivenBy` (lock file read) \| 5.6 ms \| 42 ms \| \| Log read (opening a task's log) \| under 10 ms \| 38 ms \|  - **Quiet read:** that run's quiet read was an outlier at 232 ms total, so its split is only indicative. Step a's summary names every phase it found above 10 ms in a quiet read, and none of these three is among them. It gives a number only for `DrivenBy`. The icon and log-read quiet figures are known only as "under 10 ms". - **First read:** `DrivenBy` and the log read are above 10 ms here, but the rule is set by the quiet read. Step g is the one that works on the first read. - **Not done:** I didn't re-run the process-tier `PageTimingTests.cs`. I have no shell, and step a's recorded figures were enough to apply the rule. - **Not written:** there is no `FeedFileReadTests.cs`, no new `FeedReads` counters and no `server.md` text. Step h's `FeedCountsTests.cs` should leave out `A_quiet_refresh_over_the_large_world_reads_no_icon_and_no_lock_file`, since no mend backs it.  I added no package or project reference. | 29089 | 3c81b92d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change only ticks SAL-PL-23f in docs/salon/plans/SAL-PL-23-what-the-times-show-is-mended.md and changes no other file. This is right under the step's rule. In step a's result (SAL-TK-251, docs/salon/tasks/20261209-2331-reviewed/summary.md), every quiet-read phase except RefreshUnapproved and the branch resolves is under 10 ms. Icon: 1 ms on the first read, under 10 ms on the quiet read. DrivenBy: 5.6 ms on the quiet read. Log read: under 10 ms on the quiet read; Identity reached 12 ms only after a new line in a plan task, and step d mended it. So none of the three mends was due. - No mend was made, so it is right that there is no FeedFileReadTests.cs, no new FeedReads counter and no new text in server.md. Ticking the step whole is fair, because its line says to change no file for a phase at or under 10 ms. - Not verified: I could not see the implement step's last message, so I could not check that it gives the three figures as the step requires. Step a's quiet-read phase split comes from a single read that step a called an outlier, on one machine. I did not re-run the process-tier PageTimingTests. - Step h writes a test only for a mend that was made, so FeedCountsTests.cs should not get the SAL-PL-23f test. | 58440 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,751 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- The change only ticks SAL-PL-23f in docs/salon/plans/SAL-PL-23-what-the-times-show-is-mended.md and changes no other file. This is right under the step's rule. In step a's result (SAL-TK-251, docs/salon/tasks/20261209-2331-reviewed/summary.md), every quiet-read phase except RefreshUnapproved and the branch resolves is under 10 ms. Icon: 1 ms on the first read, under 10 ms on the quiet read. DrivenBy: 5.6 ms on the quiet read. Log read: under 10 ms on the quiet read; Identity reached 12 ms only after a new line in a plan task, and step d mended it. So none of the three mends was due. - No mend was made, so it is right that there is no FeedFileReadTests.cs, no new FeedReads counter and no new text in server.md. Ticking the step whole is fair, because its line says to change no file for a phase at or under 10 ms. - Not verified: I could not see the implement step's last message, so I could not check that it gives the three figures as the step requires. Step a's quiet-read phase split comes from a single read that step a called an outlier, on one machine. I did not re-run the process-tier PageTimingTests. - Step h writes a test only for a mend that was made, so FeedCountsTests.cs should not get the SAL-PL-23f test."
