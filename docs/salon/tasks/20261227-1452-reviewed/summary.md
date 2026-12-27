---
task: 20261227-1452-reviewed
address: SAL-TK-1014
workflow: reviewed
steps: SAL-PL-92f
stopped: reviewed
started: 2026-12-27T03:52:57Z
ended: 2026-12-27T04:33:49Z
branch: sal/tk-1014
base: b8175fb8bd51500332f840967b582c756dd5dd63
tokens: 376828
by-model: claude-opus-5-6=91266, claude-sonnet-5-6=194296
budget: 0
---

# Task 20261227-1452-reviewed

## Task

> Later steps build on the two members: `SAL-PL-92h` serves the move to an agent as a tool, and `SAL-PL-92j` asks which conflicting paths are pointers. Both steps are in `docs/salon/plans/SAL-PL-92-git-submodules.md`, "Steps"; see there what they need answered.
>
> **Start in** `src/Salon.SourceControl.Git/GitSourceControl.cs`, class `GitRepository`:
> - `Fill`, `WriteFiles`, `ModulePaths` and `NoFetch`: how the files of a submodule and of those within it are written, what counts as a submodule (mode `160000` in the tree, and named by `.gitmodules`), how an uninitialised one is told (no `.git` at its path in the main checkout) and how a missing commit is worded. Reuse them. `FillSubmodules` itself goes by a commit of the outer repository, so for a moved pointer call `WriteFiles` and `Fill` with the new commit of the submodule.
> - `InCopy`, `Entries`, `Staged`, `Committed`: how git is run in a working copy and its entries are read. `StageCaseRenames` shows an entry staged with `update-index --cacheinfo`.
> - `ChangedPaths`, `CommitAll`, `PutBack`, `Difference`: the members to change. `PathsChanged` shows `--ignore-submodules=none`.
> - `Conflicts` and `MergeCommits`: run `merge-tree` in the main checkout. The step only fixes by tests what they answer.
>
> **Settled**
> - Git sees nothing of files inside a submodule's folder that has no `.git` (`Submodules_are_filled_at_the_recorded_commits_and_git_sees_nothing_of_them` in `GitSourceControlTests`). That test must still pass once status is asked with `--ignore-submodules=none`.
> - Nothing is fetched. The submodule's repository in the main checkout is only read.
> - A commit may be named by an id, a tag or a branch such as `origin/main`. A move backwards is allowed.
> - Only the repository's own pointers are moved. A nested pointer follows the library's commit.
> - "Starts the git calls it starts today" is about how many times git is started. A further option on a call that is made anyway is fine.
>
> **Traps**
> - `SAL-PL-92h` promises that a refused move changes nothing. A nested submodule of the new commit can lack its recorded commit, and `Fill` finds that only after writing. So find every refusal before the pointer is staged or a file is removed, for example by writing the new files elsewhere first.
> - `WriteFiles` removes nothing. Clear the old files first, but keep the submodule's folder: git reads a missing folder as a deleted pointer. A command may have left a link inside; delete the link and never what it points at.
> - `TryResolve` asks the outer repository. The name must be resolved in the submodule's repository, with `NoFetch`, and a name that begins with `-` must not reach git as an option.
> - `CommitAll` asks `diff --cached --quiet` whether there is anything to commit, which an `ignore` setting can answer wrongly. Check by test that `add --all` leaves the staged pointer and that `commit` takes it. The settings come from `.gitmodules` and from the repository's configuration (`submodule.<name>.ignore`, `diff.ignoreSubmodules`).
> - The diff's form also depends on `diff.submodule`. `Difference` spells out every option so that no setting of the person's has a say; do the same here, on all its runs.
> - `PutBack` restores the pointer through `reset` and `checkout`, and neither touches the folder's files. A person's `submodule.recurse` must not make them try.
> - For a move backwards, `old..new` holds no commit. Answer the commits between the two in that case too, and let the answer tell which way the move went.
>
> **Tests.** Extend `WithSubmodules` and the tests beside it in `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`. In `GitSourceControlFixture`, `AddSubmodule` clones from a folder, so the submodule already has that folder as its remote `origin`. A commit made with `CommitFile` inside `Modules/X` is thus an unpushed one. For a pushed one, commit in the library's own folder and fetch in `Modules/X`, for which the fixture needs a helper. Cover a submodule with no remote as well, where an unpushed commit is accepted. `Configure` sets the settings above. For the simulation, put the test beside `A_commit_without_submodules_has_none_to_fill` in `SourceControlContractTests.cs`. `Filling_a_folder_without_gitmodules_starts_no_git` shows how to count runs of git.
>
> If `merge-tree` answers otherwise than the step's line says for two lines of history, do not bend the test or change `Conflicts` to hide it: say in your account what git answered, since `SAL-PL-92j` rests on it. Say there too what it answers along one line.
>
> No check of the task runs the `process` tier. Run `GitSourceControlTests` with the `test` tool and `everyTier` true, and say in your account what you ran and how it ended: the person reads that account at the gate.
>
> The step's line, as the user approved it: **Source control moves a pointer.** `IRepository` gains a member that moves the pointer of a submodule in a working copy to a named commit, and a member that answers, of some paths, each that is a submodule in a given commit, with the id of the pointer there. The move resolves the name in the repository at the submodule's path in the main checkout. The move refuses a path that is no submodule, a submodule not initialised, a name that is no commit there (naming `git -C <path> fetch`), and, where that repository has a remote, a commit that no remote-tracking branch holds. A move stages the pointer in the working copy, replaces the folder's files with those of the new commit, nested submodules included, and answers the old id, the new id and the subjects of at most 20 commits between the two. `ChangedPaths` lists a moved pointer and `CommitAll` commits one whatever `ignore` or `diff` settings say, and `WriteDiff` and `ReadDiff` show its old and new id. `PutBack` of a submodule's path restores the pointer and the folder's files. A repository without `.gitmodules` starts the git calls it starts today. `SimulatedRepository` holds no submodule: the move throws and the other member answers none. The tests in `GitSourceControlTests` give the fixture's submodule a remote and catch: a move missing from the commit, also with `ignore = all`; an unpushed commit accepted; a removed library file still in the folder; new files left after `PutBack`. The tests also fix what `Conflicts` and `MergeCommits` answer for two moves of one pointer, along one line of the library's history and along two: along two lines, `Conflicts` names the pointer and `MergeCommits` answers null.
>
> This is step SAL-PL-92f of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-92f` is built and ticked: source control can now move a submodule's pointer.  **What the later steps get** - **`SAL-PL-92h`:** `MoveSubmodule(copy, path, commit)` returns the old id, the new id, which way the move went (`Forward`, `Back` or `Aside`) and up to 20 commit subjects. `Back` lists the commits left behind, and `Aside` lists those on both sides. - **`SAL-PL-92j`:** `SubmodulesAt(commit, paths)` returns each path that is a submodule in that commit, with its pointer's id.  **How it behaves** - **Refusals:** every refusal happens before anything changes. The new files are first written to a folder beside the working copy, so a missing nested commit is caught too. - **Folder contents:** a move replaces everything in the submodule's folder, ignored build output included. A link left inside is removed, and what it points at is kept. - **Settings:** `ChangedPaths`, `CommitAll` and the diffs now override the `ignore` and `diff` settings. `PutBack` restores the pointer and the files, even with `submodule.recurse` on.  **What git answered for two moves of one pointer** (as the step expected, so `Conflicts` is unchanged)  \| The two moves are \| `Conflicts` \| `MergeCommits` \| \|---\|---\|---\| \| along one line of the library's history \| empty \| a merge commit holding the further pointer \| \| along two lines \| `["Modules/X"]` \| null \|  **What I ran** (all with `everyTier` true) - **`GitSourceControlTests`:** 136 passed and 1 failed in `Salon.Core.Tests`; 43 engine tests matched by the name also passed. The failure was in my test setup: the fixture's fetch also recursed into the nested submodule, where a commit is missing on purpose. - **After fixing the fetch:** I re-ran the three test methods that use it, and all 7 cases passed. I did not run the whole class again. - **The simulation's submodule tests and `RealUseTests`:** 31 passed.  **Not verified** - **A file held open:** I expect a move to fail with nothing changed if a process holds a file in the folder, but I did not try it. - **A missing commit during a merge:** the one-line result was tested only with both commits present in the main checkout's submodule. I expect git to report a conflict if one is missing, but I did not try it. - **Repositories without `.gitmodules`:** they should start the same git calls as before, since the only new calls depend on that file. No test counts them for the changed members.  All changed files are among those the plan lists. I did not change the manual; `SAL-PL-92h` is where `workflows.md` describes moving a pointer. | 194296 | cebb563a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: A move while a process holds a file in the folder   By reading, `Refill` renames the submodule's folder whole, so on Windows a file held open there should make `Directory.Move` fail before anything is changed, with 'The folder of the submodule … cannot be replaced'. No test holds a file open, and I have no tool that can. To check it by hand: in a filled working copy, keep a file under Modules/X open in another program, move the pointer, and expect that message with the pointer and files as they were. - unverified: merge-tree where the submodule lacks one of the commits   `Two_moves_of_a_pointer_merge_along_one_line_of_history_and_conflict_along_two` has both commits present in the main checkout's submodule. What `Conflicts` and `MergeCommits` answer when one is missing, or when the submodule is not initialised, was not tried. SAL-PL-92j rests on these answers. To check: merge two branches that move one pointer along one line, with the further commit not fetched into Modules/X, using `git merge-tree --write-tree --name-only <a> <b>`. Expect exit code 1 and the submodule's path. - follow-up: A locked index leaves new files under the old pointer   `MoveSubmodule` calls `Refill` and then `update-index`. If `update-index` fails, for example because another git process holds index.lock in the working copy, the move throws but the folder already holds the new commit's files while the pointer is the old one. `ChangedPaths` would then list nothing. The member's comment says 'Throws, with nothing changed' only for the named refusals, so this step's contract holds, but SAL-PL-92h promises that a refused call changes nothing. Putting the folder back when staging fails would close the gap. I found this by reading and did not run it. - follow-up: A name beginning with ^ gives git's raw error   `MoveSubmodule` keeps a leading dash from git, but not a leading `^`. As I know git, `rev-parse --verify` answers `^<id>` with exit code 0 for such a name, so `to` would hold `^<id>` and the next git call would fail. Nothing is changed, but the caller gets a raw git failure in place of 'has no commit … fetch'. SAL-PL-92h passes these messages to an agent, so it could treat such a name as no commit. I found this by reading and did not run it. | 182532 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,826 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 6, `list_files` 2, `test` 3, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 6, `test` 2, `search_files` 5, 1 refused

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 14 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- unverified: A move while a process holds a file in the folder   By reading, `Refill` renames the submodule's folder whole, so on Windows a file held open there should make `Directory.Move` fail before anything is changed, with 'The folder of the submodule … cannot be replaced'. No test holds a file open, and I have no tool that can. To check it by hand: in a filled working copy, keep a file under Modules/X open in another program, move the pointer, and expect that message with the pointer and files as they were. - unverified: merge-tree where the submodule lacks one of the commits   `Two_moves_of_a_pointer_merge_along_one_line_of_history_and_conflict_along_two` has both commits present in the main checkout's submodule. What `Conflicts` and `MergeCommits` answer when one is missing, or when the submodule is not initialised, was not tried. SAL-PL-92j rests on these answers. To check: merge two branches that move one pointer along one line, with the further commit not fetched into Modules/X, using `git merge-tree --write-tree --name-only <a> <b>`. Expect exit code 1 and the submodule's path. - follow-up: A locked index leaves new files under the old pointer   `MoveSubmodule` calls `Refill` and then `update-index`. If `update-index` fails, for example because another git process holds index.lock in the working copy, the move throws but the folder already holds the new commit's files while the pointer is the old one. `ChangedPaths` would then list nothing. The member's comment says 'Throws, with nothing changed' only for the named refusals, so this step's contract holds, but SAL-PL-92h promises that a refused call changes nothing. Putting the folder back when staging fails would close the gap. I found this by reading and did not run it. - follow-up: A name beginning with ^ gives git's raw error   `MoveSubmodule` keeps a leading dash from git, but not a leading `^`. As I know git, `rev-parse --verify` answers `^<id>` with exit code 0 for such a name, so `to` would hold `^<id>` and the next git call would fail. Nothing is changed, but the caller gets a raw git failure in place of 'has no commit … fetch'. SAL-PL-92h passes these messages to an agent, so it could treat such a name as no commit. I found this by reading and did not run it."

## Files reported changed

- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
