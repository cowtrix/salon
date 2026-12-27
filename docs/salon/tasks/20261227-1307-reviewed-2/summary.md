---
task: 20261227-1307-reviewed-2
address: SAL-TK-1005
workflow: reviewed
steps: SAL-PL-92a
stopped: reviewed
started: 2026-12-27T02:07:32Z
ended: 2026-12-27T02:38:13Z
branch: sal/tk-1005
base: 1183449bd60370afd83e2d8ff9e1214a6e44bfc0
tokens: 320881
by-model: claude-opus-5-6=85720, claude-sonnet-5-6=149441
budget: 0
---

# Task 20261227-1307-reviewed-2

## Task

> Begin with the open question the rest of the plan stands on: does git's status stay silent about files in a submodule's folder that has no `.git` of its own? Before you build the rest, write the test for it: a worktree from `AddWorkingCopy`, files written into the submodule's folder, then `ChangedPaths` and `CommitAll`. Try it both for the filled files and for a further file written afterwards. If git does list or commit any of them, do not filter its answers and do not turn to a clone or a linked worktree. Stop, and report what git did: the plan's way of filling must then be decided again. Say in your account what the test showed, either way.
>
> Where to start:
> - `src/Salon.SourceControl.Git/GitSourceControl.cs`, class `GitRepository`:
>   - `Export`: the pattern to follow, `read-tree` and `checkout-index` with a temporary `GIT_INDEX_FILE`. For a submodule, git runs in the submodule's folder in the main checkout (`_main`).
>   - `Entries` and `Committed`: how a tree's listing is parsed. Mode `160000` is a pointer. `Committed` reads `HEAD`; the new member reads the commit it is given.
>   - `Must`, `Resolve` and `Failed`: how git is run and how a failure is worded.
>   - `RemoveWorkingCopy`: it deletes the folder itself and then prunes, so it should need no change. The test shows that it leaves the submodule alone.
> - `src/Salon.SourceControl.Abstractions/ISourceControl.cs`: put the member beside `Export` and `AddWorkingCopy`, and copy how their comments state what is made, left alone and thrown. The answer's record goes in `Types.cs`.
> - `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`, `Export` and `AddWorkingCopy`: the neighbours of the simulated member. These two classes are the only implementations of `IRepository`.
>
> Settled:
> - The member takes a folder path and a commit, not a `WorkingCopy`: the install will later call it on an unpacked archive that is no worktree.
> - Paths are answered from the root of the given folder, with forward slashes, nested ones too (`Modules/X/Inner`). The error names the path in the same form.
> - The recorded commit is the one in the tree of the given commit; for a nested submodule, the one in the tree of the outer submodule's recorded commit. What the main checkout has checked out is never asked.
> - A submodule that is not filled is answered once, and nothing within it is answered.
> - Nothing is fetched, initialised or registered. The main checkout and its submodules are only read.
> - Nothing calls the member yet. Later steps call it from the driver and the installer, and they remove the folder when it throws. Change no caller here.
>
> Traps:
> - In the empty folder of an uninitialised submodule, git finds the outer repository and answers from that. So establish that the folder has a repository of its own (a `.git` file or folder directly in it) before running git there.
> - Look for `.gitmodules` before anything else, `Resolve` included, since resolving a commit can start git.
> - Recent git refuses to clone a submodule from a local path unless run with `-c protocol.file.allow=always`. The fixture needs that for `submodule add`, and for `submodule update --init --recursive` with the nested one.
>
> Tests: `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`, on `GitSourceControlFixture`. In the fixture, copy how `MakeRepository` and `CommitLink` build real commits. For "no git started", copy the watched `GitSourceControl` in `ReadFileWithin_gives_the_bytes_as_committed_and_reads_no_file_over_the_limit`, which sees each git call's arguments. For the recorded commit, have the submodule's checkout in the main copy stand at a different commit with different content. Also cover a submodule left uninitialised, and a recorded commit that is missing, with the three things its message names. A test in `SourceControlContractTests` that a repository without submodules answers nothing holds the simulated repository to the same answer.
>
> These tests are in the `process` tier, which no check of this task runs. Run `GitSourceControlTests` yourself with the `test` tool and `everyTier` true, and say in your account that you did and what came out. The person reads that account at the gate.
>
> The step's line, as the user approved it: **Source control fills submodules.** `IRepository` gains a member that writes the files of each submodule of a given commit into a folder that already holds that commit's own files, and answers each submodule's path and whether the path was filled. A submodule is a pointer in the commit's tree that the folder's `.gitmodules` names. `GitSourceControl` reads the files from the repository at the same path in the main checkout, through an index of its own as `Export` does, and goes into submodules of submodules. A submodule the main checkout never initialised is left empty and answered as not filled. A recorded commit that is not in the submodule's repository throws `SourceControlException` naming the path, the commit and `git -C <path> fetch`. With no `.gitmodules` file in the folder the member answers nothing and starts no git. `SimulatedRepository` answers nothing. The tests in `GitSourceControlTests` use a real superproject with a submodule, built by `GitSourceControlFixture`, and catch: a submodule left empty, or filled with what the main copy has checked out rather than the recorded commit; a nested submodule left empty; `ChangedPaths` listing, or `CommitAll` committing, anything after a fill or after a file is written into the filled folder; a removed worktree that changed the main checkout's submodule or its repository; git started for a repository with no submodules.
>
> This is step SAL-PL-92a of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-92a` is built and ticked: source control can now fill submodules, though nothing calls it yet.  **The open question: git stays silent.** I tested this before building anything else. I wrote files by hand into the empty submodule folder of a worktree made by `AddWorkingCopy`, then changed one and added another. `ChangedPaths` listed nothing and `CommitAll` made no commit, both times. The plan's way of filling holds. The final test checks the same after a real fill, including a new file in a nested submodule.  **What I built** - `IRepository.FillSubmodules(folder, commit)` answers a list of `Submodule(Path, Filled)`. - `GitSourceControl` reads each submodule from the main checkout's copy at the recorded commit, nested ones too. `Export` now shares the file-writing code with it. - `SimulatedRepository` answers nothing. - One addition beyond the step: submodule reads set `GIT_NO_LAZY_FETCH=1`, so that a partial clone does not fetch behind your back.  **Tests** - I ran `GitSourceControlTests` with `everyTier` true: 127 passed in `Salon.Core.Tests` and 43 in `Salon.Engine.Tests`, none failed. - An earlier run had one failure, in my own test: a git call in a test helper rejected the stray pointer the test adds on purpose. I removed the helper. - The build passes, and so does a first-tier selection that includes the simulated repository's contract tests. - I did not run the rest of the `process` tier.  All changed files are ones the plan lists for the step, apart from the tick in the plan's document. I changed no manual page, since nothing behaves differently until a later step calls the member.  **Not verified** - No test uses a partial clone, so the no-fetch guard is untested. - A submodule that uses Git LFS might still download while being filled. I did not try it; it is worth checking in the project-nova trial (`SAL-PL-92e`) if a library uses LFS.  **For `SAL-PL-92b`:** a nested submodule is answered as not filled if the main checkout has no repository at that path, for example when its copy of the library is older than the commit that added it. | 149441 | a1639df1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Checked-out .gitattributes may shape the filled files   `WriteFiles` runs `checkout-index` in the submodule's folder of the main checkout. As I know git, and I could not try it here, `checkout-index` reads `.gitattributes` from the checkout it runs in first, and from the index only where that file is missing. So where the submodule's checkout stands at another commit whose `.gitattributes` differs, the content comes from the recorded commit, but line endings and filters would come from the checked-out one. A library that began to use LFS between the two commits would then be filled with LFS pointer files. That would break the settled rule that what the main checkout has checked out is never asked. `Export` has had the same trait towards the main checkout, and this step was told to follow `Export`, so I do not fail the change for it. The tests do not cover it: they differ only in plain text files.      To find out: record a library commit whose `.gitattributes` says `*.txt eol=crlf`, move the submodule's checkout to a commit where it says `*.txt eol=lf`, fill, and look at a text file. CRLF is right; LF shows the fault. If it is there, setting `GIT_ATTR_SOURCE` to the recorded commit beside `GIT_INDEX_FILE` in `WriteFiles` should mend it (git 2.41 or later). - unverified: LFS and partial clones are not tried by any test   `GIT_NO_LAZY_FETCH` stops git itself from fetching in a partial clone, but no test uses a partial clone. It does not stop an LFS filter, which may download while `checkout-index` runs and store what it got in the submodule's repository in the main checkout. The member's comment says that nothing is fetched and that the main checkout is only read. In the trial `SAL-PL-92e`, if a library uses LFS, look whether the filled files are real content rather than pointer files, and whether `.git/modules/<name>/lfs` in the main checkout grew during the fill. - follow-up: The plan still lists the git status question as open   The first point under "Open" in `docs/salon/plans/SAL-PL-92-git-submodules.md` still says that `SAL-PL-92a` finds out whether git's status stays silent and that the rest waits on it. It is answered: git lists and commits nothing, for filled files, for a changed one and for new ones, nested too. `Submodules_are_filled_at_the_recorded_commits_and_git_sees_nothing_of_them` holds it, and it passed when I ran it. The author could change the plan only through `plan_step`, so the plan's owner should take the point out or record the answer. | 171440 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `024CB82E181AB89B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,801 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 7, `list_files` 2, `test` 4, `build` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 6, `search_files` 6, `test` 1, `list_files` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Checked-out .gitattributes may shape the filled files   `WriteFiles` runs `checkout-index` in the submodule's folder of the main checkout. As I know git, and I could not try it here, `checkout-index` reads `.gitattributes` from the checkout it runs in first, and from the index only where that file is missing. So where the submodule's checkout stands at another commit whose `.gitattributes` differs, the content comes from the recorded commit, but line endings and filters would come from the checked-out one. A library that began to use LFS between the two commits would then be filled with LFS pointer files. That would break the settled rule that what the main checkout has checked out is never asked. `Export` has had the same trait towards the main checkout, and this step was told to follow `Export`, so I do not fail the change for it. The tests do not cover it: they differ only in plain text files.      To find out: record a library commit whose `.gitattributes` says `*.txt eol=crlf`, move the submodule's checkout to a commit where it says `*.txt eol=lf`, fill, and look at a text file. CRLF is right; LF shows the fault. If it is there, setting `GIT_ATTR_SOURCE` to the recorded commit beside `GIT_INDEX_FILE` in `WriteFiles` should mend it (git 2.41 or later). - unverified: LFS and partial clones are not tried by any test   `GIT_NO_LAZY_FETCH` stops git itself from fetching in a partial clone, but no test uses a partial clone. It does not stop an LFS filter, which may download while `checkout-index` runs and store what it got in the submodule's repository in the main checkout. The member's comment says that nothing is fetched and that the main checkout is only read. In the trial `SAL-PL-92e`, if a library uses LFS, look whether the filled files are real content rather than pointer files, and whether `.git/modules/<name>/lfs` in the main checkout grew during the fill. - follow-up: The plan still lists the git status question as open   The first point under "Open" in `docs/salon/plans/SAL-PL-92-git-submodules.md` still says that `SAL-PL-92a` finds out whether git's status stays silent and that the rest waits on it. It is answered: git lists and commits nothing, for filled files, for a changed one and for new ones, nested too. `Submodules_are_filled_at_the_recorded_commits_and_git_sees_nothing_of_them` holds it, and it passed when I ran it. The author could change the plan only through `plan_step`, so the plan's owner should take the point out or record the answer."

## Files reported changed

- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Abstractions/Types.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `src/Salon.SourceControl.Simulated/SimulatedRepository.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
