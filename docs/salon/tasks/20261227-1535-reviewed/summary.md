---
task: 20261227-1535-reviewed
address: SAL-TK-1016
workflow: reviewed
steps: SAL-PL-92g
stopped: reviewed
started: 2026-12-27T04:35:42Z
ended: 2026-12-27T05:33:01Z
branch: sal/tk-1016
base: a7c8a2c56ec3f39afd34afa46942059c0dc01776
tokens: 466719
by-model: claude-opus-5-6=139333, claude-sonnet-5-6=188053
budget: 0
---

# Task 20261227-1535-reviewed

## Task

> Start in `src/Salon.SourceControl.Git/GitSourceControl.cs`, class `GitRepository`:
> - `Merge` and `FastForward` both move the main checkout, `_main`. Each has one place where the move has succeeded. What follows the pointer belongs there, once, for both. A merge that is refused or aborted must touch no submodule.
> - `PathsChanged(from, to)` lists a changed pointer whatever the settings say, and `SubmodulesAt(commit, paths)` answers which of some paths are submodules in a commit, with the pointer's id. Together, for the commit checked out before and the one after, they give old and new id.
> - `Initialised` tells a submodule that has a repository of its own. Without one, git run in that folder answers from the superproject, so ask it before any git call there.
> - `Fill` shows how the file goes down into nested submodules. `NoFetch` is the environment for each git call in a submodule: salon fetches nothing.
> - `PutBack` shows `--no-recurse-submodules`, needed where the person has set `submodule.recurse`.
>
> What is settled:
> - A submodule that is new in the merge, removed by it, or not initialised is left as it is.
> - "Holds no uncommitted change" is read as `HasUncommittedChanges` reads it for the main checkout: an untracked file counts. Ask with `--ignore-submodules=none`, so that no `ignore` setting hides a change in a nested submodule.
> - `git checkout` overwrites an ignored file without a word where the new commit tracks that path. Use `--no-overwrite-ignore`, so the file stays and the submodule is left.
> - Where the new commit moves the pointer of a nested submodule, that one follows by the same rule. If it did not, `git status` in the main checkout would still show the outer submodule as changed.
> - Once the main checkout has moved, nothing about a submodule may turn the result into a refusal or an exception: a commit its repository lacks, a checkout git refuses, a git call that fails. The submodule is left, and `git status` shows it.
> - For a repository without `.gitmodules`, look for the file before starting any git call for this, as `FillSubmodules` does.
>
> Tests, in `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`: copy the shape of `Putting_back_a_submodule_restores_the_pointer_and_the_folders_files`. `WithSubmodules` makes a superproject with a library at `Modules/X` that has a submodule `Inner`. `Pushed` commits to the library, moves `Inner` and fetches both into the main checkout without checking them out. `MoveSubmodule` and `CommitAll` in a working copy then give a commit to merge or fast-forward to. For a true merge, the main checkout needs a commit of its own first; `CommitFile` of `GitSourceControlFixture` stages everything, so call it while the submodules are clean. If the fixture has no way to ask for `git status`, add a small helper beside `Head`; ask with `--ignore-submodules=none`. In the tests where a submodule is left, assert both that the merge answered null and that the submodule's commit and files are as they were.
>
> These tests are in the `process` tier, which no check of this task runs. Run `GitSourceControlTests` and the source control contract tests with the `test` tool and `everyTier` true, and say in your account what you ran and what came of it. The person reads that at the gate.
>
> Documentation: the comments of `Merge` and `FastForward` in `src/Salon.SourceControl.Abstractions/ISourceControl.cs`, and "Git submodules" in `docs/salon/manual/workflows.md`. In the manual, say when a submodule is left and that `git status` then shows it. Leave the paragraph that begins "A task cannot change a submodule": a later step changes it.
>
> The step's line, as the user approved it: **The main checkout follows a pointer.** Where `GitRepository.Merge` or `FastForward` moves the main checkout and a pointer changed, salon checks out the new commit, detached, in the submodule's checkout there, where that checkout was at the old commit and holds no uncommitted change. Otherwise the submodule's checkout is left as it is, and the merge still succeeds. A repository without `.gitmodules` starts no further git. The comments on the two members in `ISourceControl.cs` say so. `workflows.md` says so under the part on submodules that `SAL-PL-92b` adds. The tests in `GitSourceControlTests` catch: `git status` showing the submodule as changed after a clean fast-forward or merge; a submodule's uncommitted change lost; a submodule that the person had at another commit moved.
>
> This is step SAL-PL-92g of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The main checkout now follows a moved submodule pointer after `Merge` or `FastForward`, and `SAL-PL-92g` is ticked in the plan.  **Behaviour** (`GitSourceControl.cs`): - A submodule that was at the old commit and has no uncommitted change (untracked files count) is checked out at the new one, detached. Nested submodules follow by the same rule. - Any other submodule is left as it is, and the merge still succeeds. That covers one that is new, removed or not initialised, or one whose checkout git refuses. - Without `.gitmodules`, no extra git is started.  I also updated the comments in `ISourceControl.cs` and "Git submodules" in `workflows.md`. I left the "A task cannot change a submodule" paragraph for the later step.  **Tests:** I added three tests (nine cases) to `GitSourceControlTests` and a `Status` helper to the fixture. No check of this task runs these tests, so I ran `GitSourceControlTests` and `SimulatedSourceControlTests` with `everyTier` true on the final code. All passed: 263 in `Salon.Core.Tests` and 43 in `Salon.Engine.Tests`, with none failed or skipped. All the changed files are on the plan's list.  **`submodule.recurse`:** I first passed `submodule.recurse=false` to the main checkout's merge and abort, in case git moved submodules itself under that setting. With it turned off, the follow, abort and left-as-it-was tests still passed, so I removed it. Two tests keep the setting on, and would probably catch a git that behaves differently.  **Not verified:** - I only tested with the git installed on this Windows machine. - A git failure while working out which pointers changed is caught, but no test forces that case. - If a submodule's own `post-checkout` hook fails, git reports the checkout as failed although it has moved. Its nested submodules are then left behind, and `git status` shows it. | 131291 | ff9db33b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The aborted-merge test passes whatever the change does   `A_merge_that_is_aborted_touches_no_submodule` (tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs) commits `mine` in `Modules/X` before the merge, so the submodule is not at the old pointer. `Follow` leaves such a submodule on every path. If `Merge` wrongly followed the pointers after the abort, even with `Follow(_main, before, id)`, the `head != old` guard would skip it and the test would still pass. It also passes on the code from before this task. So it does not hold the rule it is named for: an aborted merge touches no submodule.      Leave the submodule clean at the old commit, the only state in which a misplaced follow would move it. Drop the `CommitFile(module, ...)` line and keep the conflict in `a.txt`. Then assert that the submodule's commit and files are unchanged and that `fixture.Status(folder)` is empty. The empty status also shows that the abort itself succeeded with `submodule.recurse` on, which the test does not check today: `git merge --abort` ends in a reset, and reset is a command that reads that setting. If this case shows that git itself touches the submodule there, the abort needs the setting turned off. - to fix: One git call in a submodule runs without NoFetch   The task settles that `NoFetch` is the environment for each git call in a submodule. In src/Salon.SourceControl.Git/GitSourceControl.cs, `Pointers` takes an `environment` and gives it to `ls-tree`, but calls `ModulePaths("--blob", $"{id}:.gitmodules", checkout)` without it. `ModulePaths` then runs `git.Run(arguments, checkout ?? _main)` with no environment. When `Follow` goes down into a submodule, `git config --blob` therefore runs in that submodule with lazy fetching allowed.      The effect is rare, because a normal checkout already holds the `.gitmodules` blob. In a partial clone whose sparse checkout leaves out `.gitmodules`, git would go to the network for the blob after the merge is made, which salon must not do.      Pass the environment on from `Pointers` through `ModulePaths` to `git.Run`. No test is needed for this. | 174712 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: After `Merge` or `FastForward`, the main checkout now follows a moved submodule pointer. `SAL-PL-92g` is ticked in the plan.  **Behaviour** (`GitSourceControl.cs`): - A submodule at the old commit with no uncommitted change (untracked files count) is checked out at the new one, detached. Nested submodules follow by the same rule. - Any other submodule is left as it is, and the merge still succeeds. That includes one that is new, removed or not initialised, or whose checkout git refuses. - A repository without `.gitmodules` starts no extra git.  I also updated the comments in `ISourceControl.cs` and "Git submodules" in `workflows.md`. The "A task cannot change a submodule" paragraph is left for the later step. All changed files are on the plan's list.  **What the review sent back:** - **Aborted-merge test:** the submodule now stays clean at the old commit, and the test also expects an empty `git status`. To check that it catches the fault, I temporarily made `Merge` follow the pointers after the abort. The test failed, then passed once I removed that line. - **`NoFetch`:** `Pointers` now passes it through `ModulePaths`, so reading `.gitmodules` in a submodule cannot fetch.  **Tests:** I added three tests (nine cases) to `GitSourceControlTests` and a `Status` helper to the fixture. No check of this task runs these tests, so I ran `GitSourceControlTests` and `SimulatedSourceControlTests` with `everyTier` true. All passed: 263 in `Salon.Core.Tests` and 43 in `Salon.Engine.Tests`, with none failed or skipped.  **`submodule.recurse`:** the main checkout's merge and abort do not turn this setting off. With it on, the follow test and the corrected abort test both pass, so git left the submodule alone in those cases.  **Not verified:** - I only tested with the git installed on this Windows machine. - A git failure while working out which pointers changed is caught, but no test forces that case.  **One limit:** if a submodule's own `post-checkout` hook fails, git reports the checkout as failed although the submodule has moved. Its nested submodules then stay behind, and `git status` shows it. | 56762 | fbdf7e0b |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A failing post-checkout hook stops nested submodules   In `Follow` (src/Salon.SourceControl.Git/GitSourceControl.cs) the way down into nested submodules depends on `git checkout` ending with 0. Git gives a `post-checkout` hook's exit code as the checkout's own, so where such a hook in the submodule fails (Git LFS installs one, which fails where git-lfs is not on the path), the submodule has moved but those within it stay at their old commits. No work is lost, the merge still answers null, and `git status` shows the outer submodule as changed. The author names this limit. It could be closed by asking for the submodule's HEAD after the checkout instead of trusting the exit code. Found by reading and from git's documented behaviour; not run. | 103954 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,826 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,826 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 7, `list_files` 1, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 4, `list_files` 1, `test` 1
- implement attempt 2: `search_files` 9, `read_file` 2, `test` 3, 1 refused
- review attempt 2: `read_file` 4, `test` 1, `search_files` 4

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 2: passed with findings: "- follow-up: A failing post-checkout hook stops nested submodules   In `Follow` (src/Salon.SourceControl.Git/GitSourceControl.cs) the way down into nested submodules depends on `git checkout` ending with 0. Git gives a `post-checkout` hook's exit code as the checkout's own, so where such a hook in the submodule fails (Git LFS installs one, which fails where git-lfs is not on the path), the submodule has moved but those within it stay at their old commits. No work is lost, the merge still answers null, and `git status` shows the outer submodule as changed. The author names this limit. It could be closed by asking for the submodule's HEAD after the checkout instead of trusting the exit code. Found by reading and from git's documented behaviour; not run."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.SourceControl.Abstractions/ISourceControl.cs`
- `src/Salon.SourceControl.Git/GitSourceControl.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlFixture.cs`
- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
