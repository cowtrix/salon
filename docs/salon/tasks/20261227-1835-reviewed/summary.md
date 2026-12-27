---
task: 20261227-1835-reviewed
address: SAL-TK-1029
workflow: reviewed
steps: SAL-PL-92q
stopped: reviewed
started: 2026-12-27T07:35:35Z
ended: 2026-12-27T07:52:59Z
branch: sal/tk-1029
base: 11bdfd2d0b19c029df0a1374dcd00ef1c7b2b035
tokens: 139997
by-model: claude-opus-5-6=43972, claude-sonnet-5-6=52053
budget: 0
---

# Task 20261227-1835-reviewed

## Task

> Start in `src/Salon.Engine/StepTools.cs`:
> - `Told(string path, SubmoduleMove move)` words the answer of `move_submodule`. The case is `move.From == move.To`: git counts it as forward with no commits between, so today it reads as a move.
> - `MovePointer`, just above it, passes that text both to the log (`Finished`) and to the agent. Wording the case in `Told` therefore covers both.
>
> Settled:
> - The two ids are compared after the name is resolved, so a tag or `origin/main` that resolves to the pointer's own commit is the same case as the full id.
> - The call stays a finished call with exit code 0, not a refusal. Source control is not changed: `GitRepository.MoveSubmodule` already answers the two equal ids.
> - Write the real path of the submodule in the `git -C <path> fetch` that the answer names, as the messages of `GitRepository.MoveSubmodule` do (`src/Salon.SourceControl.Git/GitSourceControl.cs`). The author cannot run the fetch in the main checkout, so the text should not read as an order to the author.
> - The answers for a real move keep their words.
>
> The test goes in `tests/Salon.Engine.Tests/SubmoduleTests.cs`. Copy `A_pointer_outside_the_write_scope_is_not_moved` for a short task with one call, but give it `Writing("Modules/X")`, so that the move is allowed. `A_moved_pointer_is_read_built_and_landed_with_the_newer_library` shows how to read the answer (`provider.Answers`) and the log (`ToolCallFinished`, `ToolCallRefused`). A name that is not the id itself, such as `origin/HEAD` or the remote's branch, shows the stale case best.
>
> `SubmoduleTests` is in the `process` tier, which no check of this task runs. Run the class with the `test` tool and `everyTier` true, and say in your account what it answered.
>
> The step's line, as the user approved it: **A move to the same commit says so.** Where `move_submodule` is given the commit that the pointer already names, the answer and the log say that the pointer of that submodule is already at that commit and that nothing was moved, and that `git -C <path> fetch` in the main checkout is what brings a newer commit of the library. Today the answer is "Moved the pointer of 'Modules/X' forward, from A to A.", which an author that was given a stale `origin/main` may read as success. The call is not a refusal. A test in `SubmoduleTests` catches such a call answered as a move.
>
> This is step SAL-PL-92q of the plan in docs/salon/plans/SAL-PL-92-git-submodules.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-92q` is built: a `move_submodule` call for the commit the pointer already names now says nothing was moved. The build passes, and `SubmoduleTests` run with `everyTier` true gave 14 passed, 0 failed, 0 skipped.  The answer and the log now read:  > The pointer of 'Modules/X' is already at commit `<id>`. Nothing was moved. What brings a newer commit of the library is 'git -C Modules/X fetch' in the main checkout.  - **Code:** the change is in `Told` in `src/Salon.Engine/StepTools.cs`. The ids are compared after the name is resolved. The call still finishes with exit code 0, real moves keep their words, and source control is unchanged. - **Test:** `A_move_to_the_commit_the_pointer_names_says_that_nothing_was_moved` passes `modules\x\` and `origin/HEAD`. It checks the answer, the log, the real path in the fetch command, and that the pointer did not change. - **Manual:** I added one sentence about this case to `docs/salon/manual/workflows.md`. The plan's `Files:` item doesn't list that file; I changed it because the manual describes what the answer and the log give. - **Plan:** I ticked `SAL-PL-92q`.  Nothing is left undone or unverified. No check of this task runs the `process` tier, so the run above is the only run of the new test in this task. | 52053 | d9bfe853 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 87944 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4479FB3B385C022F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,827 tests passed

## Tool calls

- implement attempt 1: `search_files` 4, `read_file` 4, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `search_files` 5, `test` 1

## Friction

None the log has.

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/SubmoduleTests.cs`
