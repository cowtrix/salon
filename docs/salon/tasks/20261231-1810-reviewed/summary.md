---
task: 20261231-1810-reviewed
address: SAL-TK-1221
workflow: reviewed
steps: SAL-PL-101h
stopped: reviewed
started: 2026-12-31T07:10:38Z
ended: 2026-12-31T08:44:38Z
branch: sal/tk-1221
base: 2f54a394e8df59721216df98b4bf2b867b24d2d8
tokens: 588640
by-model: claude-opus-5-6=134412, claude-sonnet-5-6=319816
budget: 0
---

# Task 20261231-1810-reviewed

## Task

> This step makes source control see, undo, commit and show changes inside a submodule that has a library. Which writes are allowed is SAL-PL-101j's, and merging two library changes is SAL-PL-101k's: leave `StepTools`, the driver and the merge members alone. In `docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md`, under "The author's choices", read "The pointer on the consumer's branch is the only record", "A ref for each library commit salon makes", "A submodule inside an opted-in library is read-only" and "A repository that has not opted in starts the same git calls".
>
> **Where to start**
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, class `GitRepository`:
>   - `ChangedPaths`, `PutBack`, `WouldIgnore`, `CommitAll`: the members to extend. `InCopy` gives their git folder and work tree.
>   - `Difference`, behind `WriteDiff` and `ReadDiff`.
>   - `MoveSubmodule` and `Refill`, which replace the folder's files.
>   - `WriteFiles`: how files are written from a library through a temporary index.
>   - `LibraryFolders`, `FolderOf`, `Staged`, `Pointers`, `RequireHeld`, `NoFetch`: how a library and a recorded pointer are found today.
>   - `SetLibraryBranch`: already writes a `refs/salon/<consumer>/<commit>` ref. Keep one spelling for both.
>   - `StageCaseRenames` and `CaseRenamed`: renames of nothing but case.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: the members' comments are the contract. `ChangedPaths` says that files inside a submodule's folder are not listed, and `WithLibraries` says that only `SetLibraryBranches` writes in a library. Make both true again, and those of the other members you change.
> - `src/Salon.SourceControl.Simulated/SimulatedRepository.cs` holds no submodule, so it should need little or nothing.
>
> **Settled**
> - The recorded commit is the pointer staged in the working copy, not the one in its HEAD: `MoveSubmodule` stages a move and fills the folder from it. Changes are judged against it, single files are put back to it, and it is the parent of the library commit.
> - Putting back the submodule's own path does as today: the pointer goes back to the commit's and the whole folder is written again. That covers any file inside it given in the same call.
> - An edit inside the folder lists the files alone. The submodule's path is listed only where the staged pointer itself moved.
> - `CommitAll` makes a library commit only where the library's tree changed. Its order is: library commit, its ref, the pointer in the consumer's index, the consumer's commit. A library change alone is enough for a consumer commit. Author and message are those of the consumer's commit.
> - The library's checked-out branch, HEAD, index and files are never touched. Only objects and the `refs/salon` ref are added.
> - A submodule within the library is not looked into. Its pointer in the library commit stays as recorded.
> - In a diff, the section of the moved pointer stays, and the library's files are added to it, where both commits record a pointer for the submodule and the two differ. Where the library lacks one of the two commits, `WriteDiff` throws as `RequireHeld` does, so that no reviewer is given a diff with the library's files silently missing. `ReadDiff` then still gives the consumer's diff with the pointer's section. Say both in the contract.
> - `IgnoredFiles` and `PathsChanged` stay as they are.
>
> **Easy to get wrong**
> - **A working copy whose submodules were never filled.** `src/Salon.Engine/OtherPlansTicks.cs` and `PlanDocumentMoves.cs` add a working copy and call `CommitAll` with no `FillSubmodules`. The submodule's folder is then empty or absent, and must not read as "every library file deleted". Take an empty or absent folder as not filled: nothing listed, nothing committed. Say so in the contract and test it.
> - **The library's HEAD is not the recorded commit.** With the library's git folder, `git status`, `diff --cached` without a commit, `reset HEAD`, `checkout HEAD` and `Committed` all answer from whatever the library has checked out, and `git commit` would move its branch. Compare with the recorded commit instead, and make the commit from a tree.
> - A library's folder may itself be a linked working copy, whose `.git` is a file. Ask git for its git folder.
> - An index made afresh knows no file times, so every file is hashed at each call, and `StepTools` asks for `ChangedPaths` often. An index kept in the working copy's own git folder (`WorkingCopy.Token`) avoids that, but must not outlive a move or a refill unnoticed. Choose, and say why.
> - `--src-prefix` and `--dst-prefix` do not reach git's `rename from`, `rename to`, `copy from` and `copy to` lines, which `ChangedFile.Parse` in `src/Salon.Core/ChangedFile.cs` takes the path from. These need the submodule's path too, also where git quotes the path.
> - Paths inside the folder must be split off before the consumer's git is given them, in `PutBack` and `WouldIgnore` alike. `PutBack` still refuses a path that runs through a link before anything is put back.
> - `MoveSubmodule` refuses changed, deleted and new files inside the folder, with nothing changed. Files the library ignores still give way, as today. Without a library, the move does as today.
>
> **Tests**
> In `GitSourceControlTests`, start from `WithSubmodules`, `Landed`, `Listed`, `Pointing`, `RefLines` and `FilesUnder`. `A_library_listed_while_the_repository_is_open_is_what_its_submodule_is_filled_from` shows the set-up. `With_no_library_given_a_fill_a_move_and_a_merge_start_the_git_calls_they_did` compares git calls: extend it to the members changed here. The fixture has no `gc` yet; add one beside `Refs`. In the tests of `ChangedPaths` and `CommitAll`, have the library's checked-out branch stand at another commit than the pointer, or the HEAD fault above goes unseen. Beside what the step names, cover a rename inside the library as `ChangedFile.Parse` reads it, a commit after a staged move, and the library's branches, HEAD and status unchanged by a commit.
>
> The step's line, as the user approved it: **Source control commits inside a library.** For a submodule opened with its library, `ChangedPaths` lists the files changed inside the filled folder by their paths from the consumer's top, through an index of its own against the library's repository; `PutBack` restores them; `WouldIgnore` answers by the library's ignore rules; and `CommitAll` commits them into the library with the recorded commit as parent, holds the commit by `refs/salon/<consumer's key>/<commit>`, and records it as the pointer in the consumer's commit. `WriteDiff` and `ReadDiff` show the library's file diff under the submodule's path. `MoveSubmodule` refuses a folder that holds uncommitted changes. Tests in `GitSourceControlTests` catch: a change inside the folder that is not listed, not committed, or not in the diff; a new file the library ignores reported as kept; a commit that `git gc --prune=now` in the library removes; a move that discards an edit.
>
> This is step SAL-PL-101h of the plan in docs/salon/plans/SAL-PL-101-submodule-consumer-branches.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | failed: claude was stopped after 30 minutes without finishing. | 192052 | aa860117 |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-101h` is built: for a submodule opened with its library, source control now sees, undoes, commits and shows changes inside its folder. I ticked the step in the plan.  **What it does** - `ChangedPaths`, `PutBack` and `WouldIgnore` work on files inside the folder. They compare against the pointer staged in the working copy, not the library's HEAD. - `CommitAll` makes the library commit from a tree, holds it under `refs/salon/<consumer's key>/<commit>` and records it as the pointer. The library's branches, HEAD, index and files are left alone. - `WriteDiff` and `ReadDiff` show the library's files under the submodule's path, including renames. - `MoveSubmodule` refuses a folder with uncommitted changes. - An empty or absent folder counts as never filled, so nothing is listed or committed for it. - The contract comments in `ISourceControl.cs` say all this. `StepTools`, the driver, the merge members and the simulated repository are unchanged, and I added no package or project references.  **Choices I made** - **Index:** it is kept in the working copy's own git folder, so unchanged files are not hashed again at every call. It is reset to the recorded commit at each use, so a move or refill cannot leave it stale. - **Library settings:** `core.fsmonitor`, sparse checkout and hooks are turned off for these calls, so the library's own settings cannot hide files or run hooks on the working copy.  **A file the plan does not list:** I changed `docs/salon/manual/workflows.md`, because it said salon writes nothing in a library beyond its branch. It now describes the library commits.  **Tests:** the build passes. All 336 selected tests in `Salon.Core.Tests` passed, including the ones that start git, as did 10 engine tests. That test run hit the 10-minute limit after `Salon.Core.Tests` had passed. I did not run the whole first tier; the `check` step does.  **Worth knowing before the gates** - Until `SAL-PL-101j`, an agent with its own file tools can change files inside an opted-in submodule. If the step's write scope covers them, they are committed to the library, and the library's protected paths are not yet applied. - Only the library's ignore rules apply inside its folder. If they miss `bin/` or `obj/` output written there, a step can fail over files a command left. - Removing every file of a library reads as "never filled", so that deletion is not committed. | 127764 | 91420b88 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A fill may use the library checkout's .gitattributes   Found by reading; I did not reproduce it. `WriteFiles` in `src/Salon.SourceControl.Git/GitSourceControl.cs` runs `checkout-index --prefix` with the library's folder as its work tree. As I know git, `checkout-index` looks for `.gitattributes` in the work tree first and in the index only where that has none. So a fill would convert line endings by the attributes of the library's checked-out branch, not those of the recorded commit. `LibraryChanges` and `CommitInLibrary` then compare by the `.gitattributes` in the filled folder.      Where the two differ in what they say of line endings, untouched files would read as changed straight after a fill. Two examples: the checked-out branch says `* text eol=crlf`, and the recorded commit has no attributes with `core.autocrlf` false; or the recorded commit marks an LF file `-text`, and the checked-out branch does not, with `core.autocrlf` true. `ChangedPaths` would list the files, `MoveSubmodule` would refuse, a step that may not change files would be refused, and `CommitAll` would commit the new endings into the library.      The fill is older than this step and did no harm while nothing compared the folder. The case is narrow, so it does not hold this change. It is best settled before gate `SAL-PL-101n`: a test in `GitSourceControlTests` that commits `*.txt text eol=crlf` as `.gitattributes` on the library's branch after the recorded commit, fills, and expects `ChangedPaths` to be empty. If it fails, have a library's fill read attributes from its temporary index, for example by giving `checkout-index` a work tree that holds no files. - follow-up: No test has a linked working copy as the library   The task names a library folder whose `.git` is a file as easy to get wrong. `InLibrary` asks git with `rev-parse --absolute-git-dir`, which reads right, and `Initialised` accepts a `.git` file. No new test opens such a library, so a later change that takes `<library>/.git` for the git folder would go unseen. One test would do: list a linked worktree of the library, edit a file in the filled folder, call `CommitAll`, and expect the `refs/salon/<key>/<commit>` ref in the library's repository. - unverified: Other process-tier classes were not run here   I ran `GitSourceControlTests` with every tier: 180 passed and none failed in `Salon.Core.Tests`, before the call reached its 10-minute limit. I did not run the engine's and command line's tests that start git, though `ReadDiff`, `ChangedPaths` and `CommitAll` serve them. To check, run `dotnet test -m:1 --filter "Tier=process"` before the gate, and expect no failure. | 268824 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,235 tests passed

## Tool calls

- implement attempt 1: `read_file` 22, `search_files` 14, `list_files` 2, `build` 4, `test` 5
- implement attempt 2: `read_file` 15, `list_files` 1, `search_files` 10, `build` 1, `test` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 15, `search_files` 14, `test` 1, `list_files` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 27 min in all to start or for the machine's resources
- broke off: implement attempt 1: `test` was stopped at a call's time
- stopped: implement attempt 1: stopped at the step's time
- refused: implement attempt 2: `read_file` refused once: "Give a path listed by list_files."
- broke off: implement attempt 2: `test` was stopped at a call's time
- broke off: review attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- follow-up: A fill may use the library checkout's .gitattributes   Found by reading; I did not reproduce it. `WriteFiles` in `src/Salon.SourceControl.Git/GitSourceControl.cs` runs `checkout-index --prefix` with the library's folder as its work tree. As I know git, `checkout-index` looks for `.gitattributes` in the work tree first and in the index only where that has none. So a fill would convert line endings by the attributes of the library's checked-out branch, not those of the recorded commit. `LibraryChanges` and `CommitInLibrary` then compare by the `.gitattributes` in the filled folder.      Where the two differ in what they say of line endings, untouched files would read as changed straight after a fill. Two examples: the checked-out branch says `* text eol=crlf`, and the recorded commit has no attributes with `core.autocrlf` false; or the recorded commit marks an LF file `-text`, and the checked-out branch does not, with `core.autocrlf` true. `ChangedPaths` would list the files, `MoveSubmodule` would refuse, a step that may not change files would be refused, and `CommitAll` would commit the new endings into the library.      The fill is older than this step and did no harm while nothing compared the folder. The case is narrow, so it does not hold this change. It is best settled before gate `SAL-PL-101n`: a test in `GitSourceControlTests` that commits `*.txt text eol=crlf` as `.gitattributes` on the library's branch after the recorded commit, fills, and expects `ChangedPaths` to be empty. If it fails, have a library's fill read attributes from its temporary index, for example by giving `checkout-index` a work tree that holds no files. - follow-up: No test has a linked working copy as the library   The task names a library folder whose `.git` is a file as easy to get wrong. `InLibrary` asks git with `rev-parse --absolute-git-dir`, which reads right, and `Initialised` accepts a `.git` file. No new test opens such a library, so a later change that takes `<library>/.git` for the git folder would go unseen. One test would do: list a linked worktree of the library, edit a file in the filled folder, call `CommitAll`, and expect the `refs/salon/<key>/<commit>` ref in the library's repository. - unverified: Other process-tier classes were not run here   I ran `GitSourceControlTests` with every tier: 180 passed and none failed in `Salon.Core.Tests`, before the call reached its 10-minute limit. I did not run the engine's and command line's tests that start git, though `ReadDiff`, `ChangedPaths` and `CommitAll` serve them. To check, run `dotnet test -m:1 --filter "Tier=process"` before the gate, and expect no failure."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
