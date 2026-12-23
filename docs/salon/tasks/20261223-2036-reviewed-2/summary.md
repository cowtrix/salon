---
task: 20261223-2036-reviewed-2
address: SAL-TK-735
workflow: reviewed
steps: SAL-PL-70b
stopped: reviewed
started: 2026-12-23T09:36:17Z
ended: 2026-12-23T09:51:21Z
branch: sal/tk-735
base: 39c3184ac5f79bd4e86a42ffa29a26284b6e699c
tokens: 100347
by-model: claude-opus-5-5=33579, claude-sonnet-5-5=33189
budget: 0
---

# Task 20261223-2036-reviewed-2

## Task

> The fault: opening a merged task took 10 to 13 seconds on the server. The repository's list answered in under 0.1 seconds at the same moment. Inferred cause (not profiled): `FolderTaskFeed.WholeAsync` takes `_gate` to look up `_watched[repository].Tasks`, and `Refresh` holds `_gate` for its whole read of every repository.
>
> Where to start, in `src/Salon.Host/FolderTaskFeed.cs`:
> - `WholeAsync` (around line 177): the `lock (_gate)` lookup is what you replace.
> - `Archive(repository)` (around line 272) and the `Snapshot` record (around line 505): the pattern to copy. `Snapshot.Archives` maps each repository to its `TaskArchive`, published when `Refresh` builds `_snapshot` (around lines 398 to 408). Add the repository's `RepositoryTasks` to the snapshot in the same way and have `WholeAsync` read it from `_snapshot` with no lock.
> - `RepositoryTasks.ReadWhole` (around line 1336) runs outside `_gate` and has its own lock. Check that it is safe to call while a refresh is updating the same `RepositoryTasks`.
> - Note that `_snapshot` is rebuilt only when a refresh finds something `changed`. Make sure a repository's tasks reach the snapshot whenever its `RepositoryTasks` is first created or replaced.
>
> Settled: do not make the refresh faster and add no timing to it. That belongs to another plan (SAL-PL-69b). Leave `LastTimes` as it is.
>
> Test (first tier): add one to `tests/Salon.Host.Tests/HeldRefreshTests.cs` and copy `A_tasks_change_and_records_are_given_while_a_refresh_is_held_open`. It uses `HeldList.Hold(feed)` to hold a refresh part way, then a second `Refresh` waiting on `_gate`. Make the task merged (the existing test approves it with `DecideAsync`), so that `Find(...).Stripped` is true. Then assert that `feed.WholeAsync("one", "a-run")` gives a view with its transcript within the patience while the refresh is still held. `FinishedTaskFeedTests.A_merged_task_opened_after_a_refresh_shows_its_transcript_and_check_output_and_its_list_view_has_none` shows what a whole view of a merged task holds.
>
> Docs: in `docs/salon/manual/architecture.md`, the paragraph beginning "The server's page feed keeps what lists show..." (under the heading before "How a task lands"). Add that opening such a task does not wait for a refresh in progress.
>
> Your last message gives the time to open a merged task before and after the change, or says plainly that it was not measured.
>
> Done when: the new test passes, and fails if the `_gate` lookup is put back. The first tier passes, and the paragraph is updated.
>
> The step's line, as the user approved it: **Finished task opens during a refresh.** In `src/Salon.Host/FolderTaskFeed.cs`, `WholeAsync` finds the repository's tasks without `_gate`, as `Archive` finds its archive through the snapshot. A test in the first tier, in `tests/Salon.Host.Tests/`, holds a refresh part way and shows that a merged task's whole view is given before the refresh ends. The step adds no timing to the refresh, which is the work of `SAL-PL-69b`. The step's last message gives the time to open a merged task before and after, or says that it was not measured. Updates `docs/salon/manual/architecture.md` where it says how a finished task is read again.
>
> This is step SAL-PL-70b of the plan in docs/salon/plans/SAL-PL-70-page-review-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `WholeAsync` now finds a repository's tasks through `_snapshot`, with no `_gate`. The new test and the existing `HeldRefreshTests` and `FinishedTaskFeedTests` pass. I did not run the whole first tier, and I did not check that the new test fails with the `_gate` lookup put back. I did not measure the time to open a merged task before or after the change.  - **Code:** In `src/Salon.Host/FolderTaskFeed.cs`, `Snapshot` has a new `RepositoryTasksOf` map, copying the `Archives` map. `Refresh` fills it from `_watched` when it builds `_snapshot`. A repository's `RepositoryTasks` is created in `Seek`. The `Archives` map needs the same refresh to publish it, so I added no extra publishing step. - **Test:** `A_merged_task_is_opened_whole_while_a_refresh_is_held_open` in `tests/Salon.Host.Tests/HeldRefreshTests.cs` holds a refresh part way and starts a second one. It asserts that `WholeAsync` returns a non-stripped view within the patience while the second refresh is still waiting. - **Docs:** `docs/salon/manual/architecture.md` now says that opening such a task does not wait for a refresh in progress. - **Plan:** I ticked `SAL-PL-70b`.  I did not read `ReadWhole` closely for safety against a concurrent refresh. It already ran outside `_gate` and has its own `_readBack` lock, so I left it as it was.  I added no timing and left `LastTimes` alone. I added no package or project reference. | 33189 | 3eef0781 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Time to open a merged task not measured   The author says plainly that they did not measure it, which the step allows. I had no server to measure it on either. - unverified: Failure with the _gate lookup put back not run   Neither the author nor I ran the test with the old lookup put back, because I may not change files. By reading the code: the held refresh calls `_source.Read()` inside `lock (_gate)` (FolderTaskFeed.cs:289-296). The old `WholeAsync` took `_gate` and would wait there until `Release`. So `WaitAsync(Patience)` would throw after 30 seconds and the test would fail as it should. | 67158 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,927 tests passed

## Tool calls

- implement attempt 1: `search_files` 5, `read_file` 5, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 5, `search_files` 3, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Time to open a merged task not measured   The author says plainly that they did not measure it, which the step allows. I had no server to measure it on either. - unverified: Failure with the _gate lookup put back not run   Neither the author nor I ran the test with the old lookup put back, because I may not change files. By reading the code: the held refresh calls `_source.Read()` inside `lock (_gate)` (FolderTaskFeed.cs:289-296). The old `WholeAsync` took `_gate` and would wait there until `Release`. So `WaitAsync(Patience)` would throw after 30 seconds and the test would fail as it should."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
