---
task: 20270101-1238-reviewed
address: SAL-TK-1258
workflow: reviewed
stopped: reviewed
started: 2027-01-01T01:38:13Z
ended: 2027-01-01T02:19:31Z
branch: sal/tk-1258
base: 8399f97ed79dab4e1eb7a9d868ea0f1a48b4083a
tokens: 466546
by-model: claude-opus-5-6=198360, claude-sonnet-5-6=69826
budget: 0
---

# Task 20270101-1238-reviewed

## Task

> Mend the merge of main into sal/pl-101, the branch of plan SAL-PL-101. The two branches changed the same lines of: src/Salon.Engine/Factories.cs.
>
> Your worktree contains the merge, which is begun and not finished. Where the two sides differ, each conflicting file has both sides:
> - the plan's side, after a line that begins <<<<<<<
> - then a line =======
> - then the side of main, ended by a line that begins >>>>>>>
>
> Change each conflicting file so that the file keeps what both sides meant. Leave none of the three kinds of marker line in a file. A file that one side deleted has no marker lines. Such a file is there as the other side left the file. Do not run git. The merge is finished when your changes are reviewed.
>
> Name a plan's step by its full address, such as `SAL-PL-5f1a`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I resolved the one conflict, in `src/Salon.Engine/Factories.cs`, and left no marker lines in it. The build passes.  **The conflict:** both sides added an argument to the step's tools in `StepToolsFactory.For`, and I kept both: - **Plan's side:** `libraries`, the libraries the task started with. - **Main's side:** `head`, which says whether the task is at the head of a merge queue.  **Merge-queue overlap:** post 325 warned that the merge queue and the plan's library merge both change how a task lands. The library branches are still set inside `MergeBack`, so that happens while the task holds its place in the queue. Where main's code catches source control errors, it also catches the plan's `UnresolvedLibrariesException`. I changed nothing for either.  **Tests:** - A first-tier selection covering libraries, submodules, merge queues, tools and architecture rules passed (347 tests). - Two process-tier cases for setting library branches after a merge also passed.  **Not verified:** two wider runs with the process tier included were stopped at the 10-minute limit, including one of `SubmoduleTests` alone. No check of this task runs that tier. To run the rest of the class, use `dotnet test tests/Salon.Engine.Tests -m:1 --filter "FullyQualifiedName~SubmoduleTests"`; every test should pass. | 69826 | 2310d00b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A gate's pointer conflict is not retried after a fetch   Found by reading, not run. Where merge queues exist, as under the server, a plan at a reached gate or with an approved landing takes the repository's branch in only at the head of the queue (src/Salon.Engine/PlanScheduler.cs, Read). Where a shared submodule's pointers conflict because the library lacks a commit, Wanted returns null while neither branch has moved, because a pointer conflict has no mend (Mend(state).Count == 0). The plan then holds no place, so PlanBranches.TakeIn is not called again. A fetch into the library moves neither branch, so the plan stays stuck until one of them moves. docs/salon/manual/workflows.md (about line 400) says the server takes the branch in by itself once the library's folder has the commit.      This does not count against the merge. The rule in Wanted is from SAL-PL-105c and the retry after a fetch is from SAL-PL-101s. Judging by the logs and the order of the tasks, the plan's branch already held both before this merge; I could not read the history of commits to confirm it. The conflict in Factories.cs has no part in it.      Likely mend: let Wanted give such a plan a place again after a while (conflict.AwaitsFetch), as it does for checks that could not be run, so that it does not hold the queue up. Add a test with a data folder and a plan at a gate. The present test, SubmoduleTests.A_plans_conflict_over_a_commit_the_library_lacks_says_to_fetch_it_and_is_merged_once_fetched, has no queues and a ready step in place of a gate. It bears on the gate SAL-PL-101n. - follow-up: Library branch is set after a landing's place is given up   Found by reading, not run. PlanLandings.Land (src/Salon.Engine/PlanLandings.cs, about lines 660 to 680) gives up the plan's place in the merge queue before LibraryBranches.OfLanding sets the library's branch. A task of no plan sets it while it still holds its place (Driver.RecordMergedOfNoPlan). In a narrow race, a second landing could set the library's branch first and the older one could then set it back. The commit displaced is kept under a ref and the next run sets the branch right, so no work is lost. Setting the library's branch before the place is given up would close the gap. This merge did not change the file. - unverified: The whole of SubmoduleTests on the merged code   I ran six methods of SubmoduleTests with every tier (10 tests, all passed, 194 s) and not the whole class in the process tier. The author did not finish it either. To run it: dotnet test tests/Salon.Engine.Tests -m:1 --filter "FullyQualifiedName~SubmoduleTests". Every test should pass. | 396720 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,799 tests passed

## Tool calls

- implement attempt 1: `search_files` 8, `read_file` 6, `build` 1, `test` 4, `list_files` 1, 3 refused
- review attempt 1: `read_file` 24, `search_files` 24, `build` 1, `test` 2, `list_files` 1, `read_log` 2

## Session compressions

- review attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- broke off: implement attempt 1: `test` was stopped at a call's time
- refused: implement attempt 1: `search_files` refused once: "Give limit as a whole number of 1 or more."
- broke off: implement attempt 1: `test` was stopped at a call's time
- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A gate's pointer conflict is not retried after a fetch   Found by reading, not run. Where merge queues exist, as under the server, a plan at a reached gate or with an approved landing takes the repository's branch in only at the head of the queue (src/Salon.Engine/PlanScheduler.cs, Read). Where a shared submodule's pointers conflict because the library lacks a commit, Wanted returns null while neither branch has moved, because a pointer conflict has no mend (Mend(state).Count == 0). The plan then holds no place, so PlanBranches.TakeIn is not called again. A fetch into the library moves neither branch, so the plan stays stuck until one of them moves. docs/salon/manual/workflows.md (about line 400) says the server takes the branch in by itself once the library's folder has the commit.      This does not count against the merge. The rule in Wanted is from SAL-PL-105c and the retry after a fetch is from SAL-PL-101s. Judging by the logs and the order of the tasks, the plan's branch already held both before this merge; I could not read the history of commits to confirm it. The conflict in Factories.cs has no part in it.      Likely mend: let Wanted give such a plan a place again after a while (conflict.AwaitsFetch), as it does for checks that could not be run, so that it does not hold the queue up. Add a test with a data folder and a plan at a gate. The present test, SubmoduleTests.A_plans_conflict_over_a_commit_the_library_lacks_says_to_fetch_it_and_is_merged_once_fetched, has no queues and a ready step in place of a gate. It bears on the gate SAL-PL-101n. - follow-up: Library branch is set after a landing's place is given up   Found by reading, not run. PlanLandings.Land (src/Salon.Engine/PlanLandings.cs, about lines 660 to 680) gives up the plan's place in the merge queue before LibraryBranches.OfLanding sets the library's branch. A task of no plan sets it while it still holds its place (Driver.RecordMergedOfNoPlan). In a narrow race, a second landing could set the library's branch first and the older one could then set it back. The commit displaced is kept under a ref and the next run sets the branch right, so no work is lost. Setting the library's branch before the place is given up would close the gap. This merge did not change the file. - unverified: The whole of SubmoduleTests on the merged code   I ran six methods of SubmoduleTests with every tier (10 tests, all passed, 194 s) and not the whole class in the process tier. The author did not finish it either. To run it: dotnet test tests/Salon.Engine.Tests -m:1 --filter "FullyQualifiedName~SubmoduleTests". Every test should pass."

Said by agents, in their own words:

- implement attempt 1:
  > SubmoduleTests (process tier, real git) does not finish within the 10-minute tool limit, and a stopped call reports no test results. It cost about 20 minutes of this step's 30 across two calls. A note of the class's run time, or partial results from a stopped run, would have led me straight to naming single methods.

## Files reported changed

- `src/Salon.Engine/Factories.cs`
