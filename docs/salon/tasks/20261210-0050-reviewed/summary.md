---
task: 20261210-0050-reviewed
address: SAL-TK-257
workflow: reviewed
steps: SAL-PL-23c
stopped: reviewed
started: 2026-12-09T13:50:56Z
ended: 2026-12-09T14:10:19Z
branch: sal/tk-257
base: 1862689972a2659a8ddcf245727fc18dd3c6102f
tokens: 209112
by-model: claude-opus-5-5=50260, claude-sonnet-5-5=108592
budget: 0
---

# Task 20261210-0050-reviewed

## Task

> Do step SAL-PL-23c: a quiet read asks git little. Re-read src/Salon.Host/FolderTaskFeed.cs first (steps a and b changed it: phase timing record, optional ISourceControl, repository predicate, FeedReads) and tests/Salon.Host.Tests/FeedSimulatedTests.cs (it holds the counting wrapper over ISourceControl/IRepository and the asserted count of a quiet refresh, from step b; reuse or move that wrapper to a shared test file rather than duplicating it).
>
> Decision rule: this step is made only if step a's timing (tests/Salon.Host.Tests/PageTimingTests.cs and the phase record in FolderTaskFeed; run the process-tier timing test if you need the figures, and use the step a figures where the plan document or code comments record them) shows the branch resolves (ResolveBranch/BranchExists) or RefreshUnapproved (Head) above 10 ms for a quiet read. If both are at or under 10 ms, change NO file, and say in your result the two figures and what you measured. Otherwise do the following.
>
> Wanted: in RepositoryPlans, keep the answer of each ResolveBranch, BranchExists and Head call with the time it was asked (via the feed's TimeProvider), and ask again only when the look interval has passed, or when the plan's log stamp or plan document stamp has moved (a moved stamp means look at once). The look interval is a constant beside UnmetLook, 5000 ms. Stamp-based freshness and the timer, not git ref files: no knowledge of .git layout in the Host. No change to IRepository, ISourceControl, the git adapter or src/Salon.Engine. Keep the existing behaviour otherwise. Update the step-b count test (A_quiet_refresh_calls_the_repository_a_known_number_of_times) to the new lower number if it is affected.
>
> Tests: tests/Salon.Host.Tests/FeedGitCallsTests.cs, first tier, on SimulatedTestRepo and a fake TimeProvider, using the counting wrapper; no test reads a real clock or fails on elapsed time:
> - A_quiet_refresh_makes_no_repository_call_inside_the_look_interval: zero ResolveBranch, Head and BranchExists calls over ten refreshes (after the first read).
> - A_branch_advanced_by_a_commit_is_seen_after_the_look_interval: advance the fake clock by the interval; the new tip is seen.
> - A_moved_plan_log_is_looked_at_at_once: a plan whose log moved is looked at without the clock moving.
> - A_changed_checkout_head_is_seen_after_the_look_interval: change the head, advance the clock, see it.
> Docs: add to docs/salon/manual/server.md, under the heading of how the feed reads (create it if none exists), the look interval and that a landing is seen up to that interval later.
>
> Territory: src/Salon.Host/**, src/Salon.Core/**, src/Salon.UI/**, tests/**, docs/salon/manual/page.md, docs/salon/manual/server.md. Done when it builds and all tests pass.
>
> The step's line, as the user approved it: **A quiet read asks git little.** In `src/Salon.Host/FolderTaskFeed.cs`, `RepositoryPlans` keeps the answer of each `ResolveBranch`, `BranchExists` and `Head` call with the time it was asked, and asks again only when the look interval has passed (a constant beside `UnmetLook`, 5000 ms), or when the plan's log stamp or plan document stamp has moved. No change is made to `IRepository`, `ISourceControl` or the git adapter. The step is made only where `SAL-PL-23a` shows the branch resolves or `RefreshUnapproved` above 10 ms; otherwise it changes no file, and says in its result the figure that shows the phase at or under 10 ms. The test file is `tests/Salon.Host.Tests/FeedGitCallsTests.cs`, in the first tier, on `SimulatedTestRepo` and a fake `TimeProvider`, with the counting wrapper of `SAL-PL-23b`: `A_quiet_refresh_makes_no_repository_call_inside_the_look_interval` counts zero `ResolveBranch`, `Head` and `BranchExists` calls over ten refreshes; `A_branch_advanced_by_a_commit_is_seen_after_the_look_interval` advances the fake clock by the interval and sees the new tip; `A_moved_plan_log_is_looked_at_at_once` sees a plan whose log moved without the clock moving; `A_changed_checkout_head_is_seen_after_the_look_interval` changes the head and sees it. Where the step is made, the step adds to `docs/salon/manual/server.md`, under the heading of how the feed reads, the look interval and that a landing is seen up to that interval later. Where `SAL-PL-23a` shows both phases at or under 10 ms, the step leaves every file as it is, and its result gives the two figures.
>
> This is step SAL-PL-23c of the plan in docs/salon/plans/SAL-PL-23-what-the-times-show-is-mended.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step `SAL-PL-23c` is made: `RepositoryPlans` now keeps each git answer for a 5000 ms look interval, and a quiet refresh asks git nothing. The four new tests and `FeedSimulatedTests` pass (6 tests, run by name). I did not run the whole first tier; salon's check does that.  **Why it was made.** I ran `PageTimingTests` with its output surfaced. I added a temporary throw to see the output and removed it afterwards. The figures are one noisy run of the large world, so they are not the plan's baseline: - **Branch resolves, quiet read:** about 260 ms. - **`RefreshUnapproved` on the first read:** about 741 ms, of which `Head` was 564 ms. On the last quiet read I saw only the 260 ms for the branch resolves; I did not see `RefreshUnapproved` for it. - **Quiet refresh overall:** median 313 ms, from 120 to 622 ms.  The branch resolves are well over 10 ms. The `RefreshUnapproved` figure I have is for the first read, not a quiet one.  **What changed** - **`src/Salon.Host/FolderTaskFeed.cs`**   - `RepositoryPlans` takes the feed's `TimeProvider`.   - A new `Ask` helper wraps `ResolveBranch`, `BranchExists` and `Head` (three call sites). It keeps each answer with its timestamp and asks again after `RepositoryLook` (5000 ms, beside `UnmetLook`).   - It forgets every answer when `PlanFiles.Stamp` moves or any plan log's stamp moves, so a moved stamp means look at once. It keeps an answer only when the call returned.   - `IRepository`, `ISourceControl`, the git adapter and `src/Salon.Engine` are untouched. - **Tests**   - `CountingSource.cs` now holds the counting wrapper, moved out of `FeedSimulatedTests`, and the shared `Feed` and `Approved` helpers.   - `FeedSimulatedTests` now expects a quiet refresh to make (0, 0, 0) calls.   - `FeedGitCallsTests.cs` has the four named tests, on `SimulatedTestRepo` and a stepped fake clock. None reads a real clock. - **Docs:** `docs/salon/manual/server.md` has a new "How the feed reads" section with the look interval and the up-to-5-second delay in seeing a landing. I did not touch `page.md`.  **Not verified** - Writing the document with a changed stamp also clears the cache, so the branch-advance tests move the plan branch through `MakeCommit` and `MoveBranch` without touching the checkout files. - I ran all of `Salon.Host.Tests` once, which includes the process tier. It hit the 10-minute tool limit, and `HeldFeedTests.A_repository_added_to_the_list_is_read_without_being_asked_for` failed. I did not check whether my change caused that failure or whether it is a timing flake of the process tier. - I added no package or project reference. | 108592 | 7fb73190 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The decision rule is met. Step a's result (SAL-TK-251, docs/salon/tasks/20261209-2331-reviewed/summary.md) gives a quiet read of `RefreshUnapproved` 154 ms, almost all of it `Head()`, and branch resolves 40 ms. Both are above 10 ms, so the step had to be made. - `src/Salon.Host/FolderTaskFeed.cs`: `RepositoryPlans.Ask` keeps each `ResolveBranch`, `BranchExists` and `Head` answer, keyed by call and argument, with a `TimeProvider` timestamp. It asks again after `RepositoryLook` (5000 ms, declared beside `UnmetLook`). The cache is cleared when `PlanFiles.Stamp` moves, which covers the plan documents, or when any read plan's log stamp moves. A failed call leaves nothing in the cache. No change was made to `IRepository`, `ISourceControl`, the git adapter or `src/Salon.Engine`. - A task merged into a plan branch is still seen at once: the driver writes `TaskMerged` to the plan log, so the log stamp moves and the cache is cleared. Only a branch that moves with no log or document change, such as a landing or an outside commit, is delayed by up to 5 s, as the plan and the manual say. - The counting wrapper moved from `FeedSimulatedTests.cs` to the shared `tests/Salon.Host.Tests/CountingSource.cs`, along with the shared feed and plan set-up (`SimulatedFeeds`). It is not duplicated. The step-b count test now expects (0, 0, 0), and its doc comment was updated to match. - `tests/Salon.Host.Tests/FeedGitCallsTests.cs` holds the four named tests. They run in the first tier on `SimulatedTestRepo` with a fake clock (`SteppedTime`), and none reads a real clock or fails on elapsed time. The quiet test checks that calls were made on the first read, then counts zero calls over ten refreshes that together cover 2.5 s. I ran `FeedGitCallsTests` and `FeedSimulatedTests` by name: all 6 passed. - `docs/salon/manual/server.md`: the new heading 'How the feed reads' states the 5-second look interval and that a landing is seen up to that interval later. - Plan tick for step c is right: the step was built whole. - Minor, not blocking: the summary of `RepositoryPlans` (`FolderTaskFeed.cs:434-438`) still says a quiet repository costs 'a resolve of each branch'. That is now true only once per look interval, so the comment should say so. - Minor, not blocking: the `Ask` method sits among the field declarations with no blank line before `_repository` (`FolderTaskFeed.cs:454-466`). Placing it after the fields, near the other private methods, would fit the file better. | 100520 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,748 tests passed

## Tool calls

- implement attempt 1: `test` 6, `report` 1, `plan_step` 1, 1 refused
- review attempt 1: `test` 1

## Friction

- refused: implement attempt 1: `report` refused once: "'PageTimingTests' is not a failed test of call 1 (test). That call's report lists no failed tests."
- broke off: implement attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- The decision rule is met. Step a's result (SAL-TK-251, docs/salon/tasks/20261209-2331-reviewed/summary.md) gives a quiet read of `RefreshUnapproved` 154 ms, almost all of it `Head()`, and branch resolves 40 ms. Both are above 10 ms, so the step had to be made. - `src/Salon.Host/FolderTaskFeed.cs`: `RepositoryPlans.Ask` keeps each `ResolveBranch`, `BranchExists` and `Head` answer, keyed by call and argument, with a `TimeProvider` timestamp. It asks again after `RepositoryLook` (5000 ms, declared beside `UnmetLook`). The cache is cleared when `PlanFiles.Stamp` moves, which covers the plan documents, or when any read plan's log stamp moves. A failed call leaves nothing in the cache. No change was made to `IRepository`, `ISourceControl`, the git adapter or `src/Salon.Engine`. - A task merged into a plan branch is still seen at once: the driver writes `TaskMerged` to the plan log, so the log stamp moves and the cache is cleared. Only a branch that moves with no log or document change, such as a landing or an outside commit, is delayed by up to 5 s, as the plan and the manual say. - The counting wrapper moved from `FeedSimulatedTests.cs` to the shared `tests/Salon.Host.Tests/CountingSource.cs`, along with the shared feed and plan set-up (`SimulatedFeeds`). It is not duplicated. The step-b count test now expects (0, 0, 0), and its doc comment was updated to match. - `tests/Salon.Host.Tests/FeedGitCallsTests.cs` holds the four named tests. They run in the first tier on `SimulatedTestRepo` with a fake clock (`SteppedTime`), and none reads a real clock or fails on elapsed time. The quiet test checks that calls were made on the first read, then counts zero calls over ten refreshes that together cover 2.5 s. I ran `FeedGitCallsTests` and `FeedSimulatedTests` by name: all 6 passed. - `docs/salon/manual/server.md`: the new heading 'How the feed reads' states the 5-second look interval and that a landing is seen up to that interval later. - Plan tick for step c is right: the step was built whole. - Minor, not blocking: the summary of `RepositoryPlans` (`FolderTaskFeed.cs:434-438`) still says a quiet repository costs 'a resolve of each branch'. That is now true only once per look interval, so the comment should say so. - Minor, not blocking: the `Ask` method sits among the field declarations with no blank line before `_repository` (`FolderTaskFeed.cs:454-466`). Placing it after the fields, near the other private methods, would fit the file better."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Host.Tests/CountingSource.cs`
- `tests/Salon.Host.Tests/FeedGitCallsTests.cs`
- `tests/Salon.Host.Tests/FeedSimulatedTests.cs`
- `tests/Salon.Host.Tests/PageTimingTests.cs`
