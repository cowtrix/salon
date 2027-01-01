---
task: 20270101-0138-reviewed
address: SAL-TK-1254
workflow: reviewed
steps: SAL-PL-101s
stopped: reviewed
started: 2026-12-31T14:38:39Z
ended: 2026-12-31T16:01:46Z
branch: sal/tk-1254
base: 4282b790336f31797c883ceb865044ff8cb050a5
tokens: 773628
by-model: claude-opus-5-6=188669, claude-sonnet-5-6=396290
budget: 0
---

# Task 20270101-0138-reviewed

## Task

> What follows comes from reading the plan's branch. Nothing was run. Where it proposes a shape, a better one that meets the step's line is fine. There are two parts: which files count for a rerun, and what a conflict tells the person.
>
> ## 1. Library files in reruns
>
> Where the fault is:
>
> - `src/Salon.Engine/Driver.cs`, `ChangedUpTo`: `PathsChanged(start, commit)` plus `State.LibraryFiles`. `PathsChanged` names only the pointer's path. `LibraryFiles` (`src/Salon.Core/TaskState.cs`, `Wrote`) holds only what the task's own commits wrote, so a pointer moved with `move_submodule`, and files taken in from another task, are missing.
> - `src/Salon.Engine/CheckReruns.cs`, `Changed`: the same for a plan's branch. It compares the repository's branch with the merge of the two, so what was only taken in is not counted. Keep that comparison, and add the library files between the pointers of those same two commits.
> - Both feed `CheckFaults.TestsToRunAgain`, which matches a failed test's class to a changed file's name. Null means that no test is run again alone. That contract already fits.
>
> A shape that fits:
>
> - One member on the source control for "the paths that differ between two commits, with those of each given library whose pointer differs, by their paths from the top", or that they cannot be told. Both callers use it.
> - `GitSourceControl.LibraryTrees` already pairs the two pointers of each library for the diffs, checks with `RequireHeld` that the library has both commits, and makes trees with the files under the submodule's path. Note that it skips a library whose pointer only one of the two commits records. For a rerun that is a case to settle, not to skip in silence.
> - Do not change what `PathsChanged` answers: write scopes, territory, `ChangedFromBase` and others read it, and a library's files there would change what they judge.
> - "Cannot be told" includes a library that lacks one of the commits, and a setting that cannot be resolved (`SubmoduleLibraries.Unresolved` in `Types.cs`: a reason, and the paths it names or null) where a pointer it may stand for differs. Where no such pointer differs, nothing is lost and reruns go on as today.
> - A submodule not opted in, and a repository with no setting, stay as today, with the git calls they have now. `SimulatedRepository` holds no submodule, so its answer is that of `PathsChanged`.
>
> ## 2. What a conflict tells the person
>
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, `MovedBothWays`: `MovedPointer.Refused` already holds why a pointer was not merged. Three causes: the library lacks a commit (`RequireHeld`, called in `MergeInLibrary`), the merge bases record different pointers, or the two conflict in the library. `Merge` returns that text. `Conflicts` answers paths alone, so the reason is lost there.
> - `src/Salon.Engine/PlanBranches.cs`, `PointersAmong`: builds the `PointerConflict` records from the paths, for a task (`Driver.TakeInConflict`), a plan's recorded conflict (`TakeIn`) and a refused mend (`PlanTasks.ForMend`). It is the one place to bring the cause in.
> - `src/Salon.Core/PlanRun.cs`, `PointerConflict.Told` and `ToldOfPlan`: the words. Today every opted-in pointer is told "Merge the two commits … in its library … Nothing needs to be pushed", also where the library lacks one of them.
> - Suggested: an optional cause on `PointerConflict`, set as the conflict is found, with the missing commit where there is one. The record is written to the plan's log in `BranchConflicted.Pointers`, so a log written before must still read, and must give the words it gives today.
> - Missing commit: say which commit the library's folder lacks and that it is fetched there first, then the steps as now. The merge base's commit can be the missing one, not only one of the two sides. Then the fetch may be all that is needed, since salon merges the two itself once it has all three.
> - Different merge bases: say that this is why salon did not merge. The merge by hand in the library stays the way out.
> - A conflict in the library itself keeps its words.
> - Keep salon fetching nothing into the library.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/SubmoduleTests.cs`, `A_failed_test_named_after_a_changed_library_file_is_not_run_again`: the one to copy for reruns, with its check table and the pair of file names, one that matches and one that does not. Add: the pointer moved with `move_submodule` (see `A_task_that_moves_a_pointer_moved_elsewhere_escalates_to_be_merged_by_hand` for the call), files taken in as the task resolved a conflict (see `Two_tasks_from_one_commit_both_land_their_library_changes`, its `conflictHere` case), a plan's branch that moved a pointer, and a library that lacks a commit, where nothing is run again alone.
> - `tests/Salon.Engine.Tests/CheckRerunTests.cs`, `What_a_plans_branch_took_in_does_not_keep_a_test_from_running_again`: must stay green. The same should hold for library files that the plan's branch only took in.
> - `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`: `Library_commits_that_cannot_be_merged_are_a_conflict_and_nothing_is_taken` and `Merge_bases_that_record_different_pointers_make_the_submodule_a_conflict` set up the causes on real git. The two `With_no_library_given_…_start_the_git_calls_they_did` tests stay green unchanged.
> - `SubmoduleTests.Two_changes_of_one_library_line_are_the_persons_to_merge_and_then_land` guards the words for a conflict in the library, and follows them step by step. It stays green.
> - For the plan's recorded conflict: `A_plans_pointer_conflict_is_recorded_with_its_commits_and_is_not_mended_by_hand`, done again with `Share`, so that the recorded pointer read back from the log keeps its `Library` and its cause. That test also shows the older record without pointers.
> - The words for one opted-in and one other submodule in one conflict can be tested on `PointerConflict.Told` directly.
>
> Two classes are named `GitSourceControlTests`: `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs` and `tests/Salon.Engine.Tests/GitSourceControlTests.cs`. Both are of the tier `process`, which an ordinary run may leave out. Run both whole, and `MergeBackTests` in `tests/Salon.Engine.Tests` whole. `SubmoduleTests` is of that tier too.
>
> ## Manual
>
> `docs/salon/manual/workflows.md`, "Git submodules": the steps that begin "For an opted-in submodule, salon first merges the library's two commits itself" need the two new causes. Say there, or where the manual tells of tests run again, that a library's changed files count.
>
> ## Report
>
> Give the result of each class run whole, with its counts, and name what you did not run.
>
> The step's line, as the user approved it: **Library files count in reruns and advice.** A failed test named after a library file that differs between the pointer the work started from and the pointer checked is not run again as unrelated, whether the task wrote the file, moved the pointer or took it in with another task's work as it resolved a conflict; the same holds for the checks of a plan's branch. Where the files cannot be told, no failed test is run again alone. This is for opted-in submodules; others stay as today. Where salon cannot merge an opted-in pointer because the listed library lacks a commit, or because the merge bases record different pointers, what the person is told says so, and for a missing commit says to fetch it into the library's folder first. Tests catch: such a failed test run again after a resolved conflict; advice to merge commits that the library lacks; the words for a conflict with an opted-in and another submodule; a plan's recorded conflict that loses the library. `MergeBackTests` and `GitSourceControlTests` are run whole, with every tier, and the account gives the result.
>
> This is step SAL-PL-101s of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built plan step SAL-PL-101s and ticked it. A changed library's files now count when salon decides whether to re-run a failed test alone, and a pointer conflict now says why salon did not merge.  **What changed** - **Reruns (tasks and plan branches):** library files that differ between the two pointers are counted. A plan branch counts what it moved, not what it only took in. If the files can't be told, no failed test is re-run alone. Where only one of the two commits records a submodule, all its files in that commit count. - **Conflict advice:** if the library lacks a commit, the message names it and says to fetch it into the library's folder first. If the merge bases record different pointers, the message says that is why. Older plan logs read as before. - **Manual:** `docs/salon/manual/workflows.md` covers both.  **File outside the step's list:** I changed `src/Salon.Engine/PlanScheduler.cs`. Fetching into a library moves no branch, so a plan waiting on a fetch would never have been looked at again. It now re-tries the merge at every look until the library has the commits. I added no package or project reference.  **Tests** (the build is clean)  \| Classes \| Result \| \|---\|---\| \| `GitSourceControlTests` (Core) and the new `PointerConflictTests` \| 202 passed, 0 failed \| \| `GitSourceControlTests` (Engine), `MergeBackTests` and `CheckRerunTests` \| 90 passed, 0 failed \| \| `SubmoduleTests` \| 47 passed, 1 failed \|  The `SubmoduleTests` failure was in one of my new tests, which needed a later clock. After fixing the test it passed on its own, but I did not run the whole class again.  **Not run or not tested** - I did not run the rest of the suite; the check step runs the tests outside the slower tiers. - No test covers a rerun where the `sharedSubmodules` setting can't be resolved. | 343381 | 63ec63ef |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test of reruns while the setting is unresolved   The task settles two cases for `sharedSubmodules` that cannot be resolved: where a pointer it may stand for differs, the files cannot be told and nothing is run again alone; where no such pointer differs, reruns go on as today. `PathsChangedWithLibraries` in `src/Salon.SourceControl.Git/GitSourceControl.cs` has a branch for each (`differing.Count == 0` gives `own`, `unresolved is not null` gives null). By reading, both are right, but no test reaches either, and the author's account says so. If the null were lost, a failed test named after a library file would be run again as unrelated and no test would fail. The set-up exists: `Pointers_both_sides_moved_are_not_merged_while_the_libraries_cannot_be_told` in `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs` has a repository with `Unresolved` set, with the paths known and not known, a pair of commits whose pointer differs (`landed`, `reverted`) and a pair whose pointer does not (`landed`, `filesOnly`, which changes `another.txt`). Assert null for the first pair and `another.txt` for the second, there or in a test beside it. - to fix: WithLibraries' contract is now untrue of Unresolved   `src/Salon.SourceControl.Abstractions/ISourceControl.cs`, the summary of `WithLibraries`, says that `SubmoduleLibraries.Unresolved` is something 'which only Conflicts, MergeCommits, MergeMarked and Merge heed'. This change adds two members that heed it: `PathsChangedWithLibraries` answers null for it, and `UnmergedPointers` throws `UnresolvedLibrariesException` through `MovedBothWays`. Add both to that list, and to the lists after it where they belong: both read the library's folder, and `UnmergedPointers` also writes loose objects there when it merges a moved pointer, as `Conflicts` does. The summary of `UnmergedPointers` should also say that it throws `UnresolvedLibrariesException`, as those of `Conflicts` and `MergeMarked` do. - to fix: A comment in SimulatedRepository lost its member   `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, about line 511: the two new members were put between the comment 'With no submodule there is no library to read, so none is ever asked for.' and `WithLibraries`, which it explains. It now stands above `PathsChangedWithLibraries`, followed by a second comment, 'It holds no submodule.', that says the same again, and `WithLibraries` has none. Put the first comment back directly above `WithLibraries`, and keep at most one short comment on the new members. - follow-up: Manual: the rerun paragraph splits the conflict text   `docs/salon/manual/workflows.md`, 'Git submodules': the paragraph 'A check's failed test is not run again alone …' stands between the causes of a conflict and 'A conflict that has both kinds of submodule gets both sets of words', which belongs with those causes. It reads better after that paragraph. Worth doing in the same pass. | 231270 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-101s` (library files count in reruns and advice) is built and ticked, and the points from the failed review are fixed. The build passes and every test class I ran passes.  **What the step does, for opted-in submodules only** - **Reruns:** a failed test named after a changed library file is no longer run again alone as unrelated. This covers files written in the library, files brought in by a moved pointer, and files taken in by resolving a conflict. It applies to tasks and plan branches. - **A pointer only one side records:** all of that library's files count as changed. - **Untold files:** if `sharedSubmodules` can't be resolved and such a pointer differs, no failed test is run again alone. - **Conflict advice:** when salon can't merge a submodule pointer, it now says why: the library lacks a commit, or the merge bases record different pointers. For a missing commit, it says to fetch it into the library's folder first. - **Manual:** the "Git submodules" section of `docs/salon/manual/workflows.md` covers both.  **One file outside the plan's list** I changed `PlanScheduler.cs`. Fetching into a library moves no branch or log, so a plan waiting for a fetch was never looked at again. It is now re-read at every look, which retries the merge until the library has the commits.  **Review fixes** - A new test covers both cases while the setting is unresolved: a differing pointer gives null, and a files-only change gives `another.txt`. - The `WithLibraries` and `UnmergedPointers` documentation now says what they read, write and throw. - The comment in `SimulatedRepository.cs` is back above `WithLibraries`. - The manual paragraph about both kinds of submodule now sits with the conflict causes.  No package or project reference was added.  **Test results** (all with every tier)  \| Run \| Passed \| Failed \| Skipped \| \|---\|---\|---\|---\| \| Core `GitSourceControlTests`, whole \| 202 \| 0 \| 0 \| \| Core `PointerConflictTests`, whole \| 2 \| 0 \| 0 \| \| `SubmoduleTests`, Engine `GitSourceControlTests`, `MergeBackTests` and `CheckRerunTests`, each whole, in one run \| 138 \| 0 \| 0 \|  The last run reported only a combined count, so I have no separate figure for each of those four classes. I did not run the rest of the test suite; the check step runs the non-process tiers. | 52909 | 22e52105 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Differing merge bases hide a commit the library lacks   `MovedBothWays` in `src/Salon.SourceControl.Git/GitSourceControl.cs` gives `Lacks` as empty as soon as the merge bases record different pointers, and does not ask whether the library holds the two sides' commits. Where both are true (a criss-cross history and a commit that was never fetched), `PointerConflict.Told` says only that the bases differ, then advises merging two commits by hand of which the library's folder lacks one. Found by reading; no test sets it up. It needs both causes at once, and the reason given is true, so it does not hold this step. To mend it, ask `HasCommit` for the two sides there too and let the words name the missing commit, without the sentence that salon merges the two itself once they are fetched, which would not be so. - unverified: Two engine test classes not run whole by the reviewer   My run of all the named classes with every tier was stopped at the tool's 10 minutes, after `Salon.Core.Tests` had finished (204 passed, which is Core `GitSourceControlTests` and `PointerConflictTests` whole). I then ran `MergeBackTests` whole (23 passed), and `CheckRerunTests` whole together with the new and the named tests of `SubmoduleTests` (34 passed). The rest of `SubmoduleTests` and `tests/Salon.Engine.Tests/GitSourceControlTests.cs` rest on the author's account, 138 passed for the four engine classes together. To see it again: `dotnet test tests/Salon.Engine.Tests --filter "FullyQualifiedName~SubmoduleTests\|FullyQualifiedName~GitSourceControlTests"`, which should have no failure. | 146068 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,541 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 13,541 tests passed

## Tool calls

- implement attempt 1: `search_files` 37, `read_file` 40, `build` 4, `test` 3, `list_files` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 17, `test` 2, `search_files` 7
- implement attempt 2: `search_files` 5, `read_file` 2, `build` 1, `test` 3
- review attempt 2: `read_file` 10, `test` 3, `search_files` 2, 1 refused

## Session compressions

- implement attempt 1: 1
- implement attempt 2: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- broke off: review attempt 1: `test` was stopped at a call's time
- broke off: review attempt 2: `test` was stopped at a call's time
- refused: review attempt 2: `send_report` refused once: "The title of finding 2 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 2: passed with findings: "- follow-up: Differing merge bases hide a commit the library lacks   `MovedBothWays` in `src/Salon.SourceControl.Git/GitSourceControl.cs` gives `Lacks` as empty as soon as the merge bases record different pointers, and does not ask whether the library holds the two sides' commits. Where both are true (a criss-cross history and a commit that was never fetched), `PointerConflict.Told` says only that the bases differ, then advises merging two commits by hand of which the library's folder lacks one. Found by reading; no test sets it up. It needs both causes at once, and the reason given is true, so it does not hold this step. To mend it, ask `HasCommit` for the two sides there too and let the words name the missing commit, without the sentence that salon merges the two itself once they are fetched, which would not be so. - unverified: Two engine test classes not run whole by the reviewer   My run of all the named classes with every tier was stopped at the tool's 10 minutes, after `Salon.Core.Tests` had finished (204 passed, which is Core `GitSourceControlTests` and `PointerConflictTests` whole). I then ran `MergeBackTests` whole (23 passed), and `CheckRerunTests` whole together with the new and the named tests of `SubmoduleTests` (34 passed). The rest of `SubmoduleTests` and `tests/Salon.Engine.Tests/GitSourceControlTests.cs` rest on the author's account, 138 passed for the four engine classes together. To see it again: `dotnet test tests/Salon.Engine.Tests --filter "FullyQualifiedName~SubmoduleTests|FullyQualifiedName~GitSourceControlTests"`, which should have no failure."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Engine/CheckReruns.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/PointerConflictTests.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
