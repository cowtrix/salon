---
task: 20261227-1636-reviewed
address: SAL-TK-1021
workflow: reviewed
steps: SAL-PL-92p
stopped: reviewed
started: 2026-12-27T05:36:01Z
ended: 2026-12-27T06:09:41Z
branch: sal/tk-1021
base: cf8dee0448db0a71b253a70d088b34f5117e6e4c
tokens: 201625
by-model: claude-opus-5-6=57204, claude-sonnet-5-6=87217
budget: 0
---

# Task 20261227-1636-reviewed

## Task

> The code is in `src/Salon.SourceControl.Git/GitSourceControl.cs`: `MoveSubmodule`, and `Refill`, which it calls.
>
> **The files that come back**
> - `Refill` moves the submodule's folder aside, moves the new files into place, and discards the old folder in its `finally`. `MoveSubmodule` runs `update-index --add --cacheinfo` only after that, so by then the old files are gone.
> - The pointer has to be staged while the old folder is still held, and the old folder moved back if staging fails. One way is to give `Refill` the last act to run before it discards.
> - What comes back is the held folder itself, not a refill at the old commit: the folder may hold files a command wrote there, and those must still be there.
> - `PutBack` calls `Refill` too. What it does stays as it is.
> - The error thrown is the one that says what git said about the staging, also where moving the old folder back fails as well; then say that too.
>
> **The name git cannot read**
> - `MoveSubmodule` resolves the name with `rev-parse --verify --quiet`. Exit code 1 gives the "has no commit" message, and any other code gives git's raw error. A name that begins with `^` ends with another code. Look at what git answers for it before you choose how to tell it apart.
> - A real failure of git, such as a damaged repository, must still say what git said. So do not turn every exit code into "has no commit".
> - Empty names and names that begin with `-` are already refused in the right words.
>
> **Tests**, in `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
> - Extend `A_refused_move_says_why_and_changes_nothing` for the name. Its local function `Refused` already checks the message, that `ChangedPaths` is empty, and the library's file.
> - For the failed staging, copy that test's setup. Make a file `index.lock` in the working copy's own git folder (`WorkingCopy.GitDirectory`) before the move and remove it afterwards. Put an extra file in the submodule's folder first, and check that it, the old library file and the old pointer are all there after the failure. After the lock is gone, the same move succeeds.
> - `Putting_back_a_submodule_restores_the_pointer_and_the_folders_files` must stay green unchanged.
> - These tests are in the `process` tier, which no check of this task runs. Run `GitSourceControlTests` with the `test` tool and `everyTier` true, and say in your account that you did and what it answered.
>
> Leave `FollowPointers` and `Follow` in the same file alone: they belong to another change.
>
> The step's line, as the user approved it: **A failed pointer move changes nothing.** Where `GitRepository.MoveSubmodule` has replaced the files in the submodule's folder and git then fails to stage the pointer, the folder gets back the files it held before the call, and the move throws with what git said. A commit name that git cannot read as a name, such as one that begins with `^`, is refused with the same words as a name that is no commit there. The tests in `GitSourceControlTests` catch: new files left under the old pointer where the working copy's index is locked; a name that begins with `^` answered with git's raw error.
>
> This is step SAL-PL-92p of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-92p: a pointer move that git fails to stage now leaves the submodule's folder and pointer as they were, and a name beginning with `^` gets the "has no commit" words.  **What changed**, in `src/Salon.SourceControl.Git/GitSourceControl.cs`: - **Failed staging:** `Refill` now takes a last act to run before it discards the old folder, and `MoveSubmodule` passes the staging as that act. If it fails, the held folder itself is moved back, including files a command wrote there, and git's message is thrown. `PutBack` behaves as before. - **Move back also fails:** the error gives git's words and then says the folder could not be put back. The old files are then kept beside the working copy instead of discarded, and the error names where they are. - **Names beginning with `^`:** they are now refused before git runs. Git 2.45 answers `^HEAD` with exit 0 and `^<id>`, so the raw error came from a later command. - **One addition you didn't name:** `HEAD@{99}` (a reflog entry that isn't there) made git exit 128 with no output, which surfaced as an empty raw error. It now gets the "has no commit" words. A 128 where git does say something still reports what it said.  **Tests** I ran `GitSourceControlTests` with the `test` tool and `everyTier` true. It passed: 147 in `Salon.Core.Tests` and 43 in `Salon.Engine.Tests`, none failed or skipped. That includes `Putting_back_a_submodule_restores_the_pointer_and_the_folders_files`, unchanged.  - I added `A_move_whose_pointer_cannot_be_staged_leaves_the_folder_as_it_was`. - I added two rows to `A_refused_move_says_why_and_changes_nothing`, for `^HEAD` and `HEAD@{99}`. - The task says the git folder is `WorkingCopy.GitDirectory`, but no such property exists. The test uses `WorkingCopy.Token`, which holds that folder for git.  **Not verified** - No test reaches the case where moving the old folder back also fails. - I did not run the new tests against the old code to see them fail.  I ticked SAL-PL-92p in the plan. All changed files are within the ones the plan lists for the step. | 87217 | f550bbf8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: No test reaches a move back that fails too   `Refill` in `src/Salon.SourceControl.Git/GitSourceControl.cs`: where staging fails and the held folder cannot be moved back, the error should give git's words, then say so and name where the old files are, and those files should be kept. Read, the code does this: `stranded` is set before the throw, so the `finally` discards nothing, and the thrown SourceControlException is not caught by the outer IOException handler. No test runs it, and the task's list of tests did not ask for one. To see it on Windows: put `index.lock` in the working copy's git folder, have a program open a file of the new commit in `Modules/X` once the new files are in place, and call `MoveSubmodule`. Expect the message to hold git's `index.lock` words and the path of the `old` folder, and that folder to hold the old files. `GitProcess`'s `intercept` could open that file as `update-index` is called, if a test is wanted. - follow-up: Old files still lost if the new ones cannot be moved in   `Refill` has an earlier catch, not changed here: where `Directory.Move(fresh, target)` fails it runs `Directory.Move(old, target)`. If that second move fails as well, the `finally` discards `beside`, and with it the only copy of what the folder held, for `MoveSubmodule` and `PutBack` alike. The new `stranded` handling covers only a failure after the new files are in place. The step's line speaks only of that later failure, and the task kept `PutBack` as it is, so this is not a fault of the change. The same guard would fit there. - follow-up: A file standing at the submodule's path is not given back   Where a command replaced the submodule's folder with a plain file, `Refill` deletes that file (`File.Delete(target)`) before the new files go in. If staging then fails, the new folder is moved away and nothing is put back, so the file is lost. If moving the new folder away fails too, the error says `What it held is in '<old>'`, though no `old` folder was made. The step's line covers only the files a folder held, so this is left for later. Moving the file aside as the folder is moved would settle both. - follow-up: MoveSubmodule's contract leaves out a failed staging   The comment on `IRepository.MoveSubmodule` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs` lists the cases in which it throws with nothing changed. A pointer that cannot be staged is now one of them, except where the folder cannot be moved back, when the error says where the old files are. The comment says neither. The file is not among those the plan lists for SAL-PL-92p. SAL-PL-92h, which builds the tool on this method, could add it. | 114408 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `5E01B9C828036F5D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,826 tests passed

## Tool calls

- implement attempt 1: `search_files` 13, `read_file` 4, `list_files` 1, `test` 3, `report` 2, `delete` 1, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 6, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: No test reaches a move back that fails too   `Refill` in `src/Salon.SourceControl.Git/GitSourceControl.cs`: where staging fails and the held folder cannot be moved back, the error should give git's words, then say so and name where the old files are, and those files should be kept. Read, the code does this: `stranded` is set before the throw, so the `finally` discards nothing, and the thrown SourceControlException is not caught by the outer IOException handler. No test runs it, and the task's list of tests did not ask for one. To see it on Windows: put `index.lock` in the working copy's git folder, have a program open a file of the new commit in `Modules/X` once the new files are in place, and call `MoveSubmodule`. Expect the message to hold git's `index.lock` words and the path of the `old` folder, and that folder to hold the old files. `GitProcess`'s `intercept` could open that file as `update-index` is called, if a test is wanted. - follow-up: Old files still lost if the new ones cannot be moved in   `Refill` has an earlier catch, not changed here: where `Directory.Move(fresh, target)` fails it runs `Directory.Move(old, target)`. If that second move fails as well, the `finally` discards `beside`, and with it the only copy of what the folder held, for `MoveSubmodule` and `PutBack` alike. The new `stranded` handling covers only a failure after the new files are in place. The step's line speaks only of that later failure, and the task kept `PutBack` as it is, so this is not a fault of the change. The same guard would fit there. - follow-up: A file standing at the submodule's path is not given back   Where a command replaced the submodule's folder with a plain file, `Refill` deletes that file (`File.Delete(target)`) before the new files go in. If staging then fails, the new folder is moved away and nothing is put back, so the file is lost. If moving the new folder away fails too, the error says `What it held is in '<old>'`, though no `old` folder was made. The step's line covers only the files a folder held, so this is left for later. Moving the file aside as the folder is moved would settle both. - follow-up: MoveSubmodule's contract leaves out a failed staging   The comment on `IRepository.MoveSubmodule` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs` lists the cases in which it throws with nothing changed. A pointer that cannot be staged is now one of them, except where the folder cannot be moved back, when the error says where the old files are. The comment says neither. The file is not among those the plan lists for SAL-PL-92p. SAL-PL-92h, which builds the tool on this method, could add it."

Said by agents, in their own words:

- implement attempt 1:
  > `test` with select on a class whose project did not compile answered "The run passed" (exit code 1), listing only Salon.Engine.Tests; the compile error in Salon.Core.Tests was not named. It cost a 97 s run, reading the log and a `build` call. A report that names the build error, or does not say "passed" at exit 1, would have spared it.

## Files reported changed

- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/ProbeTests.cs`
