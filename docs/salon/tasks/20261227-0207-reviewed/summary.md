---
task: 20261227-0207-reviewed
address: SAL-TK-967
workflow: reviewed
steps: SAL-PL-89f
stopped: reviewed
started: 2026-12-26T15:07:52Z
ended: 2026-12-26T16:26:36Z
branch: sal/tk-967
base: e5b740fe235df41cb41573ad2955794b3ec97718
tokens: 797708
by-model: claude-opus-5-6=164705, claude-sonnet-5-6=468298
budget: 0
---

# Task 20261227-0207-reviewed

## Task

> Read `docs/salon/manual/server.md`, "How the feed reads", first: SAL-PL-89c and SAL-PL-89e are merged, and this step uses both. The rule above the gain comes from the request for this plan: nothing may become stale, a change by another process, by git or by hand is seen as soon as today, and a crash leaves nothing wrong.
>
> What to build on. `ReadingRepositoryFactory.Reader()` (`src/Salon.Engine/Factories.cs`) gives a `RepositoryReader`: an `ISourceControl` whose `Open` returns one repository per folder until `Forget()`. `FolderTaskFeed.RepositoryPlans` shows the use: forget at the start of a refresh, then read. One reader can serve the runner's whole round: tips and head are kept for each repository, so forget once as the round begins.
>
> Where. `PlanScheduler` has one `_repository` for reading and writing; it needs two.
> - Reading: the tips in `Ready`, `PlanSquashes.CutOff`, the document and `IsAncestor` in `Read`, `Choices`, `Holds`.
> - Asking git: `Land`, both `TakeIn` calls, and `CheckAsync`, which runs on another thread after the round has ended and must never touch the reader. `Branches()` serves both `HoldsAllOf` and `TakeIn`; give it the repository that asks git, since it keeps its own merges.
>
> Forget after an act in two places:
> - `PlanRunner.ActAsync`, beside `TaskListing.Drop()` and in the same `finally`.
> - Inside the scheduler after `Land` and `TakeIn`, because `Ready` goes on to the next plan in the same call, and that plan's `tip` and `from` must be read after the landing.
>
> A scheduler used without a runner (`salon` commands, tests) must forget at the start of each `Next`.
>
> `ProposalWaitsFactory.For` also serves `DeskRoomFactory` and `src/Salon.Cli/MachineCommands.cs`; those keep asking git, so only the runner's call passes the reader. The constructor of `PlanRunner` and `PlanSchedulerFactory.For` are called from many test files: add optional parameters, or reach the reader through `PlanSchedulerFactory`, so that those files and `HostApp.cs` stay as they are.
>
> Leave alone: `OwnerNews`, which has a repository of its own (SAL-PL-89t), and the reading of ended plans' logs (SAL-PL-89g).
>
> Tests, in `tests/Salon.Host.Tests/RunnerCountsTests.cs`:
> - Copy the runner set-up of `ListingCountsTests.A_quiet_round_lists_the_tasks_folder_once` and count through `CountingSource`. Compare two numbers of ended plans, after the first rounds have settled.
> - `LargeWorld.AddEnded` names the ended work's branches and makes none. Make them at `EndedWork.Commit` and commit the moved documents; otherwise each ended plan fails to resolve, the scheduler swallows it, and the count proves nothing.
> - For the landing in the same round, let one plan's approved landing be merged by the scheduler while another plan, read after it, waits on it.
> - For the act, move a branch from outside after the round has read its tips and show that the landing judges the moved one.
> - One more, which a review of SAL-PL-89c found missing: a test that fails if `TaskListing.Drop()` is taken out of `ActAsync`. A new task folder moves the tasks folder's time and is listed anyway, so use an act that leaves that time alone (as `ListingCountsTests.Remove` does), or count `TaskListing.Listings` over a round with one act. The same test shape fits the reader's forgetting.
>
> `server.md`: add an item of its own on what a plan round keeps and when it forgets it, straight after "The task folders". SAL-PL-89h rewrites the item "The Specialists" at the same time; do not touch it.
>
> The step's line, as the user approved it: **Plan rounds read through kept answers.** `PlanRunner` and `PlanScheduler` ask their reading questions of the repository that SAL-PL-89e shares, with one `BranchTips` call for each look in place of a `ResolveBranch` and `BranchExists` for each plan. `OutsideMet.Holds` is already handed its repository by the scheduler. `ProposalWaitsFactory` in `Factories.cs` gives the runner's `ProposalWaits` the reader's source control from SAL-PL-89e, so this step does not edit `ProposalWaits.cs` or `OutsideMet.cs`. Writing keeps a repository that asks git: `PlanLandings.Land`, `TakeIn`, `CheckAsync`, starts, retries and merges. After each such act in a round, the round forgets its tips, head and task listing before the next question. Tests with the simulated repository over `LargeWorld` with ended plans catch: calls to git that grow with the number of plans in a quiet round; a branch moved from outside and not seen by the next round; a step or proposal that waits on a landing made earlier in the same round and is judged from the tips read before it; and an act handed a kept answer.
>
> This is step SAL-PL-89f of the plan in docs/salon/plans/SAL-PL-89-incremental-reads-in-server-and-status.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-89f is built and ticked. Plan rounds now ask their reading questions through the shared repository reader, with one `BranchTips` call per repository instead of branch questions for each plan.  **What changed** - **Reading and writing are split:** `PlanScheduler` reads through the reader. Landing, taking in and the checks of a plan's branch still ask git. - **Forgetting:** the runner's reader forgets as each round begins and after each command. The scheduler forgets after each landing or taking in, even one that fails. A scheduler used on its own also forgets at each `Next`. - **Proposal waits:** only the runner's call passes the reader to `ProposalWaitsFactory`. The other users still ask git. - **Manual:** `server.md` has a new item, "A plan round's reads", straight after "The task folders".  **Checks** - **Build:** it passed. - **Tests:** all Engine and Host tests that the check runs passed (3470 and 611). The 30 process-tier plan tests I picked, which use real git, passed too. - **New tests:** `RunnerCountsTests` has five. I broke each forgetting point in the runner and after landing or taking in, and a test failed each time. - **Scheduler on its own:** with its forget at `Next` removed, 25 existing tests fail. All these deliberate breaks are undone.  **Not verified** - The counts for quiet rounds were compared only on the simulated repository. I did not measure time or git processes on real git. - I did not run the other process, slow, live or flaky tests.  No `salon` command in `src/` uses this scheduler today, so only tests use it on its own. `OwnerNews` (SAL-PL-89t) and the reading of ended plans' logs (SAL-PL-89g) are unchanged. Board post 219 says open proposals also edit `PlanScheduler` and `PlanRunner.cs`, so a later merge may need resolving. | 405360 | 55e41955 |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: SAL-PL-89f is built and ticked. Plan rounds now ask their reading questions through the shared repository reader, with one `BranchTips` call per repository instead of branch questions for each plan.  **Why the last attempt failed:** `TestTierTests` thought `RunnerCountsTests` started a process. My test's nested class `Commands` had the same name as a helper in `InstallTests.cs` that does. I renamed mine to `NotingCommands`; nothing under `src/` changed in this attempt.  **What the change does** - **Reading and writing are split:** `PlanScheduler` reads through the reader. Landing, taking in and the checks of a plan's branch still ask git. - **Forgetting:** the runner's reader forgets as each round begins and after each command. The scheduler forgets after each landing or taking in, even one that fails. A scheduler used on its own also forgets at each `Next`; only tests use it that way today. - **Proposal waits:** only the runner's call passes the reader to `ProposalWaitsFactory`. The other users still ask git. - **Manual:** `server.md` has a new item, "A plan round's reads", straight after "The task folders".  **Checks** - **This attempt:** `TestTierTests`, `RealUseTests` and the five tests in `RunnerCountsTests` pass. - **The last check run:** the build worked, and the only test that failed was the tier test fixed here. All Engine and Host tests it ran passed (3470 and 611). - **First attempt:**   - The 30 process-tier plan tests I picked, which use real git, passed.   - Breaking each forgetting point in the runner, and after landing or taking in, made a test fail each time.   - Removing the forget at `Next` made 25 existing tests fail.   - All those deliberate breaks were undone.  **Not verified** - Quiet rounds were compared only on the simulated repository. I did not measure time or git processes on real git. - I did not run the other process tests, or any slow, live or flaky ones.  `OwnerNews` (SAL-PL-89t) and the reading of ended plans' logs (SAL-PL-89g) are unchanged. Board post 219 says approved proposals will also edit `PlanScheduler.cs` and `PlanRunner.cs`, so a later merge may need resolving. | 62938 | 1c93bba4 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A quiet round's git processes on real git   The count of git calls in a quiet plan round was compared (3 ended plans against 12) only on the simulated repository, in RunnerCountsTests. No time or number of git processes was taken on real git, by the author or by me. To check: run tests/Salon.Host.Tests/RoundCost.cs by hand before and after this change on a repository with many ended plans. Expect one for-each-ref for each listed repository in a quiet round, and no rev-parse for each plan. I ran no process-tier test. The author reports that 30 process-tier plan tests on real git passed, and that nothing under src/ has changed since. - follow-up: server.md leaves out one drop of the task listing   PlanScheduler.Act calls TaskListing.Drop() after each landing and each taking in, beside reader.Forget(). In docs/salon/manual/server.md, "The task folders" says the listing is dropped when the look ends, after each command a round runs, and once a lock is held. The new item "A plan round's reads" names only the tips and the commit checked out as forgotten after a landing or taking in. A few words in either item would make the manual say what the code does. No behaviour is wrong: a landing or taking in already drops the listing when it takes the plan log's lock. - follow-up: "BranchTips 1" also matches 10 to 19 calls   In tests/Salon.Host.Tests/RunnerCountsTests.cs, A_quiet_round_asks_git_no_more_for_many_ended_plans_than_for_few ends with Assert.Contains("BranchTips 1", many). This is a substring match, so "BranchTips 12" passes too. The equality of the two counts above it still catches calls that grow with the number of plans, so the test does its main work. Comparing the exact entry, for example after splitting on ", ", would also hold the promise of one call for each look. | 329410 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AF815EFC57074346`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_n…`. It was run twice: Salon.Core.Tests.TestTierTests.A_test_with_no_tier_starts_no_process alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,473 tests passed

## Tool calls

- implement attempt 1: `search_files` 49, `read_file` 27, `list_files` 1, `build` 2, `test` 11, `plan_step` 1
- implement attempt 2: `read_file` 2, `search_files` 5, `test` 2
- review attempt 1: `read_file` 16, `search_files` 15, `list_files` 1, `build` 1, `test` 1

## Session compressions

- implement attempt 1: 2

## Loops

- check back to implement, iteration 1

## Friction

- waited: 42 min in all to start or for the machine's resources
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 170339, 166210
- review finding: review attempt 1: passed with findings: "- unverified: A quiet round's git processes on real git   The count of git calls in a quiet plan round was compared (3 ended plans against 12) only on the simulated repository, in RunnerCountsTests. No time or number of git processes was taken on real git, by the author or by me. To check: run tests/Salon.Host.Tests/RoundCost.cs by hand before and after this change on a repository with many ended plans. Expect one for-each-ref for each listed repository in a quiet round, and no rev-parse for each plan. I ran no process-tier test. The author reports that 30 process-tier plan tests on real git passed, and that nothing under src/ has changed since. - follow-up: server.md leaves out one drop of the task listing   PlanScheduler.Act calls TaskListing.Drop() after each landing and each taking in, beside reader.Forget(). In docs/salon/manual/server.md, "The task folders" says the listing is dropped when the look ends, after each command a round runs, and once a lock is held. The new item "A plan round's reads" names only the tips and the commit checked out as forgotten after a landing or taking in. A few words in either item would make the manual say what the code does. No behaviour is wrong: a landing or taking in already drops the listing when it takes the plan log's lock. - follow-up: "BranchTips 1" also matches 10 to 19 calls   In tests/Salon.Host.Tests/RunnerCountsTests.cs, A_quiet_round_asks_git_no_more_for_many_ended_plans_than_for_few ends with Assert.Contains("BranchTips 1", many). This is a substring match, so "BranchTips 12" passes too. The equality of the two counts above it still catches calls that grow with the number of plans, so the test does its main work. Comparing the exact entry, for example after splitting on ", ", would also hold the promise of one call for each look."

Said by agents, in their own words:

- implement attempt 2:
  > TestTierTests matches helper names by text: my nested test class `Commands` matched InstallTests' top-level `Commands`, which starts processes. The failure named only my class, not the word that matched. It cost a whole extra attempt and reading the scan. Naming the matched helper in the message, and listing TestTierTests among the tests to run after adding a test, would have spared it.

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Host/PlanRunner.cs`
- `tests/Salon.Host.Tests/RunnerCountsTests.cs`
