---
task: 20261231-2106-reviewed
address: SAL-TK-1238
workflow: reviewed
steps: SAL-PL-101q
stopped: reviewed
started: 2026-12-31T10:06:52Z
ended: 2026-12-31T11:02:02Z
branch: sal/tk-1238
base: 332ced5bf7aa930a02f046ad3f35fbb6954ef0a5
tokens: 280721
by-model: claude-opus-5-6=71374, claude-sonnet-5-6=137973
budget: 0
---

# Task 20261231-2106-reviewed

## Task

> The fault was found by reading the code and has not been reproduced. So write the tests first and run them before changing the code. Say in your account what they showed.
>
> START HERE
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, class `GitRepository`:
>   - `WriteFiles`: runs `read-tree` and `checkout-index --all --force --prefix=<target>/` in the source repository's folder, with a temporary index. This is where the suspected fault is: git probably reads `.gitattributes` from the files of the folder it runs in before those of the index, so the library's checked-out files decide the conversion.
>   - Its callers: `Fill` (a fill, and nested submodules by recursion), `Refill` (a move and a put-back) and `Export`. `Export`, and a fill from the main checkout's own submodule, are not this step's.
>   - `InLibrary`: how `ChangedPaths` and `CommitAll` read the folder afterwards, with `GIT_DIR` from `rev-parse --absolute-git-dir` and the filled folder as `GIT_WORK_TREE`. The writing has to agree with this reading. Finding the git folder this way also suits a linked worktree, whose `.git` is a file.
> - `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`:
>   - `Shared`: a listed library whose checked-out branch is one commit past the pointer, and a copy filled from it. Copy its set-up; the attributes have to be committed before the fill, so it may not serve as it is.
>   - `A_change_inside_a_library_s_submodule_is_listed_committed_on_the_pointer_shown_and_held`: the pattern for the linked worktree test, with `RefLines`, `With` and `PointedAt`.
>   - `With_no_library_given_a_fill_a_move_and_a_merge_start_the_git_calls_they_did`: must still pass. It compares only the arguments of the calls and only two ways of having no library with each other, so it does not see a call or variable that you add for both. Keep the path without a library as it is.
> - `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`: `CommitFile`, `UpdateRef` and `AddWorktree`, which takes a branch that exists and is not checked out elsewhere. The template sets `core.autocrlf` to false, so only attributes convert.
>
> THE ATTRIBUTES TEST
> - Cover both directions, for the fill and for the move, and compare bytes, not text:
>   - The checked-out branch says `*.txt text eol=crlf` and the written commit has no `.gitattributes`. A wrong fill gives CRLF, and `ChangedPaths` should then list the file.
>   - The written commit says it and the checked-out branch does not. A wrong fill gives LF. `ChangedPaths` may list nothing here even when the bytes are wrong, since git normalises them, so only the bytes catch it.
> - For the move, the commit moved to must also differ in attributes from what the library has checked out, and the library's checked-out branch must hold it, or `MoveSubmodule` refuses it. After a move `ChangedPaths` lists the submodule's own path, because the pointer moved. That is right: the test is that it lists nothing inside the folder.
>
> IF THE FAULT IS THERE
> - One way to look at first, not tried: for a source that is a library, run the two commands with `GIT_DIR` as in `InLibrary` and the target as `GIT_WORK_TREE`. The target is empty when the writing begins, so git should fall back to the attributes in the temporary index, which are the written commit's. Check that a file sorted before `.gitattributes`, and one in a subfolder with attributes of its own, also come out right.
> - A submodule within the library is written by the same code from the library's own nested checkout. Treat it the same where the same change covers it.
> - The library's own index, files and refs must stay as they were.
>
> SETTLED
> - If the attributes test shows no fault, keep it and leave the code alone.
> - The linked worktree test is expected to pass as the code stands. If it does not, mend what it finds in `GitSourceControl.cs`.
> - Merging library changes, what a task may write and how a task is landed belong to other steps.
>
> The step's line, as the user approved it: **Library fill uses recorded attributes.** A submodule filled or refilled from its listed library has its files converted (line endings, filters) by the `.gitattributes` of the commit that is written, never by those of the branch the library has checked out. A test in `GitSourceControlTests` is written first: the library's checked-out branch and the recorded commit differ in `.gitattributes`, and after a fill and after a move `ChangedPaths` lists nothing inside the folder and the files' bytes are those the recorded commit's attributes give. Where the test shows no fault, it is kept and the code is not changed. A repository with no library starts the same git calls as today. A second test lists a linked worktree of the library as the library's folder, edits a file in the filled folder, calls `CommitAll`, and finds the commit under `refs/salon/<consumer's key>/` in the library.
>
> This is step SAL-PL-101q of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-101q is built and ticked. A submodule filled or refilled from its listed library now takes its line endings and filters from the `.gitattributes` of the commit written. This applies to submodules within the library too.  **What the tests showed before the fix**  With the writing code unchanged, the fault was there in all four attribute rows:  \| `eol=crlf` is in \| By \| Result \| \|---\|---\|---\| \| checked-out branch \| fill \| CRLF written where LF was right \| \| checked-out branch \| move \| refused, because the wrong fill already listed `lib.txt` as changed \| \| commit written \| fill \| LF written where CRLF was right \| \| commit written \| move \| LF written where CRLF was right \|  The linked worktree test passed on the unchanged code, as expected.  The first run of my tests was wrong: two assertions compared arrays and lists by reference, so they failed whatever the code did. I fixed them and reran against the old writing code. The table comes from that rerun.  **The changes**  - **Writing:** for a library, `WriteFiles` now runs git on the library's repository with the empty target folder as its work tree. It shares these settings with `InLibrary`. Without a library, the git calls are the same as before. - **A second fault:** after a move that changed the conversion, `ChangedPaths` listed an unchanged `lib.txt`. The kept index still had the old file's size. There is now one index per recorded commit. - **Manual:** I added one sentence to `docs/salon/manual/workflows.md`, which the step's file list doesn't include, to state the new rule.  **Testing**  The build passed. After the last change, the selected tests passed: 30 runs covering fill, move, put-back and library behaviour, including the two new tests.  **Not verified**  A run of the whole `GitSourceControlTests` class hit the 10-minute limit, and the workflow's checks skip these process-tier tests. To check, run `dotnet test --filter "FullyQualifiedName~GitSourceControlTests"` and expect no failures.  **Follow-up**  A fill from the main checkout's own submodule, and `Export`, still run git in the source folder. They probably have the same fault, but I haven't reproduced it, and the task left both out of this step. | 137973 | 17bffb58 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Fills without a library still use checked-out attributes   `WriteFiles` in `src/Salon.SourceControl.Git/GitSourceControl.cs`, where `inLibrary` is false, still runs `read-tree` and `checkout-index` in the source checkout. So `Export`, and a fill or refill from the main checkout's own submodule, should take `.gitattributes` from the files checked out there before those of the commit written. This is the same mechanism that the author's tests showed for a library. It is found by reading and not reproduced for these two callers. The task puts both outside this step and asks that the git calls without a library stay as they are, so it needs a step or task of its own. | 142748 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,245 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 10, `test` 6, `build` 1, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 8, `test` 3

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- waited: 11 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Fills without a library still use checked-out attributes   `WriteFiles` in `src/Salon.SourceControl.Git/GitSourceControl.cs`, where `inLibrary` is false, still runs `read-tree` and `checkout-index` in the source checkout. So `Export`, and a fill or refill from the main checkout's own submodule, should take `.gitattributes` from the files checked out there before those of the commit written. This is the same mechanism that the author's tests showed for a library. It is found by reading and not reproduced for these two callers. The task puts both outside this step and asks that the git calls without a library stay as they are, so it needs a step or task of its own."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
