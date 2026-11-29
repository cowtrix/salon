---
task: 20261129-2130-direct
address: SAL-TK-71
workflow: direct
stopped: escalated
started: 2026-11-29T10:30:12Z
ended: 2026-11-29T10:39:17Z
branch: sal/tk-71
base: 3de132d5488b6b214e383f630ae06a6e4c8f1b92
tokens: 1173990
budget: 0
---

# Task 20261129-2130-direct

## Task

> Step D3 of docs/salon/plans/test_tiers_plan.md (read C3, D1, D3 and the Tier rules first): move two engine test files off real git and onto the in-memory simulation, so they run in the default tier: tests/Salon.Engine.Tests/HardeningTests.cs and ReviewFixTests.cs (about 24 and 27 raw git calls).
>
> Follow the pattern of the merged pilot and the earlier batches (InterveningTests, PromptAndScratchTests, ReadingTests, DeclineAndTagTests, RecordsTests, MergeBackTests, MergeSafetyTests are on the simulation now: copy how they did it) and the helpers tests/Salon.Engine.Tests/SimulatedTestRepo.cs, SimulatedTestRepo.Pilot.cs and SimulatedTestRepo.Scenarios.cs (salon-worded members for awkward states, backed by src/Salon.SourceControl.Simulated). For each test, find its raw `repo.Git(` / `TryGit(` calls and replace each with the member that means the same; use `SimulatedChecks` where the pilot does. A test whose point is git's own behaviour (config keys, autostash and the stash list, clone, worktree add, a symlink committed by object id, real junctions, bytes that are not text, git-internal files, git clean) stays on real git with its own `[Trait("Tier","process")]` mark on the method (or the class if all stay); say which and why in your account. A file may end up split between tiers: keep the marks as tests/Salon.Core.Tests/TestTierTests.cs requires (read it and pass it).
>
> Rules: write only tests/**. Do not edit src/**, and do NOT edit SimulatedTestRepo.cs, SimulatedTestRepo.Pilot.cs, SimulatedTestRepo.Scenarios.cs or SimulatedScenarioTests.cs. If a test needs a member that does not exist, keep that test on real git, process tier, and name the missing member and the test in your account. Keep every test's meaning; do not delete tests. Do not touch the UI tests (another task changes them).
>
> Done when `dotnet build` and the default tests pass, and you ran both classes by `select`, including tests that stayed in the process tier, and they pass. Say how many tests of each file moved and how many stayed.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Both files are done. Both classes pass by `select`, including the tests left on real git. `dotnet build` is clean, with 0 warnings and 0 errors.  The default-tier run had one failure, `Salon.UI.Tests.PlaneModuleTests.A_change_of_the_worlds_size_tells_the_module_the_new_bounds_and_nothing_else_does`. It timed out in bUnit's wait. That file isn't mine to touch, and the class passes when run alone (10 of 10), so I'm treating it as flaky. Everything else in the default tier passed, including `TestTierTests`.  I ran `HardeningTests`, `HardeningGitTests`, `ReviewFixTests` and `ReviewFixGitTests` by `select`: 33 passed, 0 failed. Each file is now split into a first-tier class and a class marked `[Trait("Tier","process")]`.  **HardeningTests.cs** (16 tests; 14 moved, 2 stayed) - The 14 that moved are in `HardeningTests`, on `SimulatedTestRepo` with `DriverWithChecks`. Branch moves, checkouts and `rev-parse` became `StartBranch`, `MoveBranch`, `CheckOutBranch`, `CreateBranch` and `Rev`/`Head`. Three of them never used git (the event-store line test, the workflow-JSON test and the half-folder test). They were only in the process tier because the whole class was marked. - The leftover-branch test needed a `Driver` with its own clock. I added a small `HardeningDrivers.DriverAt` extension in the test file that targets the simulation, so it stays in the first tier. The check-removed test now uses `echo ok` in place of `git --version`, since the resume is refused before any check runs. - The 2 that stayed are in `HardeningGitTests`:   - `Rewriting_the_worktrees_git_file_cannot_redirect_the_commit` uses git's worktree list and the worktree `.git` pointer file.   - `Commits_carry_the_salon_identity_whatever_the_environment_says` uses git config keys (`commit.gpgsign`, `gpg.program`).  **ReviewFixTests.cs** (9 test methods before; 7 moved, 4 stay) - The 7 that moved are in `ReviewFixTests`: the held merge found merged by hand with another merge under way, the sequencer/under-way hold, the tag on another commit, the branch `tst/tk-1` in the way, the two declines, the no-user-name decline, and the refused merge that never calls `Driving`. They use `MergeByHand`, `LeaveConflictedMerge`, `MarkUnderWay`, `TagAt`/`TagId`, `ConfigureUserName("")` and `TakeSnapshot`. The merge-under-way test compares the snapshot, `UnderWay()` and `UnmergedPaths()` where it used to compare the `MERGE_HEAD` bytes and `ls-files --unmerged`. - The 4 that stayed are in `ReviewFixGitTests`:   - The two `Abandoning…` tests run the `salon` CLI as a process.   - `Merge_options_set_for_the_branch…` uses the git config key `branch.main.mergeOptions`.   - `A_branch_named_as_the_prefix_of_the_task_branch…` is new: I split the `tst` case out of the old two-case theory.  **Missing member:** the simulation doesn't model git's rule that a branch named `tst` blocks `tst/tk-1`. With `CreateBranch("tst")` the start went through and no `SalonSetupException` was thrown. I kept that case on real git and put `tst/tk-1` on the simulation. Modelling the rule would take a change to `src/Salon.SourceControl.Simulated`.  **Totals:** 25 test methods across the two files before, counting each theory as one. 21 now run in the default tier: 14 from `HardeningTests.cs` and 7 from `ReviewFixTests.cs`. 6 stay in the process tier, 2 from `HardeningTests.cs` and 4 from `ReviewFixTests.cs`. The 6 counts the new `tst` test, so the file total is 26 methods, because I split one theory into two.  I edited only `HardeningTests.cs` and `ReviewFixTests.cs`. | 884409 (774471 cached) | 21593c7d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - tests/Salon.Engine.Tests/ReviewFixTests.cs, the `CommitFile` helper (diff lines 429-436): the original `git add <path>; git commit` committed only the named path, but the new code calls `repo.Commit(message)`. That member commits everything changed in the main checkout (SimulatedTestRepo.cs:79-80). In `A_branch_merged_by_hand_is_found_merged_even_with_another_merge_under_way`, the 'other readme' and 'main readme' commits are made after a task has run. They therefore also pick up whatever salon left uncommitted in the checkout, such as docs/salon/catalogue.json and any task files the hand-written .gitignore does not cover. So the conflicted-merge state the test builds is not the one the git version built. The member that means the same already exists: `repo.CommitPath(path, message)` (SimulatedTestRepo.Scenarios.cs:67). MergeSafetyTests, the precedent, uses it in the same helper (MergeSafetyTests.cs:40-44). The task requires replacing each git call with the member that means the same, so `CommitFile` should call `CommitPath`. - Everything else checks out. Build and tests exit 0. I ran HardeningTests, HardeningGitTests, ReviewFixTests, ReviewFixGitTests and TestTierTests by select: 33 Engine tests and 3 Core tests passed. Splitting each file into a first-tier class and a separate *GitTests class marked [Trait("Tier","process")] follows the MergeSafetyTests/MergeSafetyGitTests pattern. These tests are rightly kept on real git: the worktree .git pointer rewrite, gpg config, mergeOptions config, the two tests that run the salon CLI, and the 'tst' ref-prefix case, which the simulation's CreateBranch does not model. The other replacements match their originals: Rev, Head, StartBranch, MoveBranch, CheckOutBranch, DetachHead, MergeByHand, Before, LeaveConflictedMerge, UnderWay, UnmergedPaths, MarkUnderWay, TagAt, TagId, ConfigureUserName and the snapshot comparison. | 289581 (222421 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 2, `test` 4
- review attempt 1: `test` 1

## Escalations

- review: No loop to retry

## What the human did

- declined the task
