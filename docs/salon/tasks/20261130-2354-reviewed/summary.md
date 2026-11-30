---
task: 20261130-2354-reviewed
address: SAL-TK-87
workflow: reviewed
steps: SAL-PL-1b
stopped: reviewed
started: 2026-11-30T12:54:29Z
ended: 2026-11-30T13:04:13Z
branch: sal/tk-87
base: ca24f4e837c8521140c1a3e0fa74aa1fd1d2a296
tokens: 167920
budget: 0
---

# Task 20261130-2354-reviewed

## Task

> Step a is merged: `Salon.Core` now has `PlanView` (address, title, runs/finished/declined, steps with letter, text, marks, task ids, state), made by a pure function from a `PlanDocument` and `PlanState`. Read it first (grep `PlanView` in src/Salon.Core).
>
> Do: add `Plans` to `ITaskFeed` (`src/Salon.UI`): the `PlanView` of each approved plan of each repository, each naming its repository (e.g. a small record `RepositoryPlan(repository, PlanView)`; use whatever identifies a repository in the feed's existing members, so that step c/d can put the plan under that repository's Desk). The mock feed and the test feeds (every other `ITaskFeed` implementation; build will find them) give none (empty). The machine's feed in `src/Salon.Host` reads them: for each repository, its plan logs with `PlanLog` (`src/Salon.Engine`, `docs/salon/plan-runs/<address>/`), keeping only approved plans (`state.Approved` with a Branch and Document), and the plan's document read on the plan's branch tip (as `salon plan show` does in `src/Salon.Cli/PlanCheck.cs`: `ResolveBranch`, `ReadFileAt`, `Plans.Read`), with the title from the document's `# ` heading (use the helper step a added if there is one). A plan whose branch or document cannot be read is skipped, not thrown. Salon.Core does no I/O; all reading is in Host/Engine. Keep it cheap if the feed is polled (no per-call work beyond reading the logs and one file per plan).
>
> Done when: build passes, and a test creates a real git repository with an approved plan (log + document on the plan's branch; follow how existing tests under tests/ build real repositories and plan logs) and reads the plan through the machine's feed, checking address, title, repository and step states; plus a check that the mock and test feeds give none. Touch only src/** and tests/**. Do not touch WorldView or the pages (steps c and d).
>
> The step's line, as the user approved it: `ITaskFeed` has `Plans`, the `PlanView` of each approved plan of each repository, naming its repository; the machine's feed in `Salon.Host` reads them from each repository's plan logs and the plan's document on the plan's branch, the mock and test feeds give none, and a test reads one from a real repository.
>
> This is step SAL-PL-1b of the plan in docs/salon/plans/SAL-PL-1-plans-on-the-page.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `ITaskFeed` now has `Plans`, and the machine's feed reads the approved plans of each repository. The build passes (0 warnings, 0 errors). Three new tests pass, but I did not run the full suite, so I haven't checked the existing tests or the `TestTierTests` check.  - **Interface:** `src/Salon.UI/ITaskFeed.cs` has a new `RepositoryPlan(Repository, PlanView)` record, where `Repository` is the `RepositoryView.Key`. `Plans` is a default interface member that returns empty, so the mock feed and every test feed give none without an override of their own. - **Machine feed:** `src/Salon.Host/FolderTaskFeed.cs` reads each repository's `docs/salon/plan-runs/*` logs with `PlanLog`. It keeps plans where `state.Approved` has a Branch and a Document. It reads the document at the branch tip with `ReadFileAt`, takes the title from `PlanView.TitleOf`, and builds the view with `PlanView.Of`. A plan whose log, branch or document can't be read is skipped and logged at debug level. - **Cost:** A plan is re-read only when its log file's size or time, or its branch tip, has changed. Otherwise the cached view stands, so a quiet repository costs one file stat and one `rev-parse` per plan on each refresh. `Plans` shows up in the feed's change notification and in the repository order of the list. - **Real-repository test:** `An_approved_plan_is_read_from_its_log_and_its_document_on_the_plans_branch` in `FeedTests.cs` approves a plan in a real git repository. It checks address, title, repository key and step states (Done, Ready, Waiting) through the feed, and that a second refresh reports no change. - **Skip test:** `A_plan_not_approved_or_with_no_document_to_read_is_left_out` checks a plan whose branch is gone and a plan folder with no log. - **Mock and test feeds:** `The_mock_and_test_feeds_give_no_plans` in `MockTests.cs` checks the mock feed, `FakeFeed` and `ArchiveFeed`.  I touched only `src/` and `tests/`, and left `WorldView` and the pages alone. | 96586 | 9c10fbba |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The failing check, `HostSourceTests.The_host_writes_no_file_and_starts_no_process`, now passes. I haven't re-run the full first-tier suite, only that test class.  The test forbids the word `FileInfo` anywhere in `Salon.Host`, and my plan-reading code in `FolderTaskFeed.cs` used `new FileInfo(log.File)`. I added `PlanLog.Stamp()` in `src/Salon.Engine/PlanLog.cs`, which returns the log's size and last-write time, or null if there is no log. `FolderTaskFeed` now calls that and does no file access itself. The stamp is still compared between polls, so the cost per poll is unchanged.  The build passes with 0 warnings and 0 errors. | 31503 | 28997205 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Checked: `ITaskFeed.Plans` (src/Salon.UI/ITaskFeed.cs) defaults to an empty list, and each item is a `RepositoryPlan(Repository, PlanView)` keyed by `RepositoryView.Key`. The mock feed and the test feeds therefore give none, and MockTests.The_mock_and_test_feeds_give_no_plans checks this. - Checked: the machine's feed (src/Salon.Host/FolderTaskFeed.cs, `RepositoryPlans`) does what the task asks. For each plan folder it reads the plan's log with `PlanLog`. It keeps only plans with `Approved`, `Branch` and `Document` set. It resolves the branch tip, reads the document there with `ReadFileAt`, and builds the view with `Plans.Read`, `PlanView.Of` and `PlanView.TitleOf`. When the branch or document can't be read, or the log has no entry, the plan is skipped: the error is caught and logged at debug level, not thrown. Salon.Core does no I/O. - Checked: the feed keeps polling cheap. The document is read again only when the log's size or write time, or the branch tip, has changed. Each poll still makes one `rev-parse` per approved plan, which is within the 'one file per plan' allowance. - The two new FolderTaskFeedTests are in the process tier, so the check run (first tier only) did not include them. I ran them myself: all 20 tests in FolderTaskFeedTests passed, and so did the new MockTests check. They build a real git repository, approve the plan with `PlanApprovals.Approve`, and check the address, title, repository, step letters and states (Done/Ready/Waiting). They also check that a second refresh reports no change, and that a deleted branch or a plan folder with no log is left out. - Minor, not blocking: within one repository, plans are sorted by address string, so TST-PL-10 comes before TST-PL-2. On a branch that can't be resolved, each poll throws and catches an exception again. | 39831 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- implement attempt 2: `build` 1, `test` 1
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/ITaskFeed.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
