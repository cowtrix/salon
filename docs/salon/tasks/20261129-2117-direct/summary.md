---
task: 20261129-2117-direct
address: SAL-TK-68
workflow: direct
stopped: gate
started: 2026-11-29T10:17:34Z
ended: 2026-11-29T10:24:48Z
branch: sal/tk-68
base: 5b70da8d42fd233e22b49048f661e3b4af480a1b
tokens: 1189267
budget: 0
---

# Task 20261129-2117-direct

## Task

> Step D3 of docs/salon/plans/test_tiers_plan.md (read C3, D1, D3 and the Tier rules first): move two engine test files off real git and onto the in-memory simulation, so they run in the default tier: tests/Salon.Engine.Tests/MergeBackTests.cs and MergeSafetyTests.cs (about 22 and 25 raw git calls).
>
> Follow the pattern of the merged pilot and of the last batches (InterveningTests, PromptAndScratchTests, ReadingTests, DeclineAndTagTests, RecordsTests are now on the simulation: copy how they did it) and the helpers tests/Salon.Engine.Tests/SimulatedTestRepo.cs, SimulatedTestRepo.Pilot.cs and SimulatedTestRepo.Scenarios.cs (salon-worded members for awkward states, such as DetachHead, MoveBranch, RestoreFromHead, TakeSnapshot, LeaveConflictedMerge, UnmergedPaths, MergeByHand, MakeCommit, CommitPath, backed by src/Salon.SourceControl.Simulated). For each test, find its raw `repo.Git(` / `TryGit(` calls and replace each with the member that means the same; use `SimulatedChecks` where the pilot does. A test whose point is git's own behaviour (config keys such as branch.main.mergeOptions or commit.gpgsign, autostash and the stash list, clone, worktree add, a symlink committed by object id, real junctions, bytes that are not text, git-internal files, git clean) stays on real git with its own `[Trait("Tier","process")]` mark on the method (or the class if all stay); say which and why in your account. A file may end up split between tiers: keep the marks as tests/Salon.Core.Tests/TestTierTests.cs requires (read it and pass it). The merge-safety tests compare what a failed merge-back left untouched: use TakeSnapshot before and after.
>
> Rules: write only tests/**. Do not edit src/**, and do NOT edit SimulatedTestRepo.cs, SimulatedTestRepo.Pilot.cs, SimulatedTestRepo.Scenarios.cs or SimulatedScenarioTests.cs. If a test needs a member that does not exist, keep that test on real git, process tier, and name the missing member and the test in your account (the user will decide whether to add it). Keep every test's meaning; do not delete tests. Do not touch the Desk's files or tests (another task changes them).
>
> Done when `dotnet build` and the default tests pass, and you ran both classes by `select`, including tests that stayed in the process tier, and they pass. Say how many tests of each file moved and how many stayed.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Both files are moved. `MergeBackTests.cs` is entirely on the simulation. `MergeSafetyTests.cs` is split, with two tests left on real git. `dotnet build` and the default tier pass, and selecting `MergeBackTests`, `MergeSafetyTests`, `MergeSafetyGitTests` and `TestTierTests` passes too: 22 passed in Salon.Engine.Tests, 3 in Salon.Core.Tests.  **What moved and what stayed**  \| File \| Moved \| Stayed (process tier) \| \|---\|---\|---\| \| `MergeBackTests.cs` \| all 13 \| 0 \| \| `MergeSafetyTests.cs` \| 7 methods (the theory counts as 2 cases) \| 2 \|  - **`MergeBackTests`:** the `[Trait("Tier","process")]` mark is gone, and it now uses `SimulatedTestRepo` and `DriverWithChecks`. The raw git calls became:   - `Rev`, `Head`, `SubjectOf` and `Parents`.   - `DetachHead` and `CheckOutBranch`.   - `RestoreFromHead` and `MergeByHand`.   - `CommitPath`, which commits only the one file as `git add <path>` did.   - `UnderWay()` in place of the `MERGE_HEAD` check.   - `Status()` filtered to ` M` lines in place of `git diff --name-only`. - **`MergeSafetyTests`:**   - **Conflicted merge or pick:** the merge-or-pick theory now builds the other branch with `MakeCommit` and `CreateBranchAt`. It leaves the conflict with `LeaveConflictedMerge("other", "a merge" / "a cherry-pick")`.   - **Hand-moved branch:** the two hand-moved-branch tests use `MakeCommit` and `MoveBranch`.   - **Event-log tests:** the remaining tests that drop events from the log use `Rev` and `Head`. - **Stayed on real git:** the two autostash tests (`With_autostash_configured_…`). They depend on git's `merge.autostash` config key and the stash list, so they moved into a new `MergeSafetyGitTests` class marked `[Trait("Tier","process")]`. I split them into their own class because `TestTierTests` flags a whole class that mentions `TestRepo` in its shared part. They now qualify `TestRepo.Script` and `TestRepo.Passing`, so the file can use `SimulatedTestRepo`'s static helpers.  **Two differences from the original assertions**  - **Snapshot comparison:** `TakeSnapshot` hashes ignored files and every branch tip, and a held merge changes two things the snapshot sees. It appends its event to the task's `events.jsonl`, and it commits its record to the task's own branch. So the conflicted-merge/pick test compares the snapshot taken before and after with the lines for `docs/salon/tasks/**` and the task's branch removed, by filtering the snapshot's text in a local helper. Everything else is compared: the head, branch, under-way state, unmerged paths, other refs and the rest of the checkout. The git version never compared those two. - **Conflict test in `MergeBackTests`:** I did not use `TakeSnapshot` there, since you named it only for the merge-safety tests. The `write-tree` comparison is replaced by the head, `StatusBesidesCatalogue`, `UnderWay`, `UnmergedPaths` and the checked-out branch.  No member was missing, so nothing else was kept on git for that reason. I changed only the two test files; I did not touch `src/**` or the four protected helper and scenario-test files. I did not run the slow tier or the whole process tier, only these classes by `select`. | 919509 (809149 cached) | 7a4b5851 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Not blocking. The two process-tier autostash tests were moved into a new class, MergeSafetyGitTests, in tests/Salon.Engine.Tests/MergeSafetyTests.cs. They no longer keep a method-level [Trait("Tier","process")] inside MergeSafetyTests as PromptAndScratchTests does. Their full names change, and selecting MergeSafetyTests alone no longer runs them. TestTierTests passes either way. - Not blocking. In MergeBackTests (the held conflicting-merge test), the `git write-tree` index comparison was dropped. The simulation keeps no separate index, so it was replaced by checks on the checked-out branch, UnderWay() and UnmergedPaths(), plus the existing head and status comparisons. A TakeSnapshot before/after would have been a little stronger. - Verified: the build passes, and I ran MergeBackTests, MergeSafetyTests, MergeSafetyGitTests and TestTierTests by select: 22 engine tests and 3 tier tests passed. MergeBackTests: every test moved to the default tier. MergeSafetyTests: all moved except the 2 autostash tests, which stay on real git (process tier) because they test git's own merge.autostash setting and stash list. Raw git calls were replaced with the matching salon-worded members. The under-way merge/cherry-pick theory uses TakeSnapshot before and after, leaving out only the task's own folder and branch. No tests were deleted, and src/** and the protected helper files are untouched. | 269758 (220603 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3
- review attempt 1: `test` 1

## Files reported changed

- `tests/Salon.Engine.Tests/MergeBackTests.cs`
- `tests/Salon.Engine.Tests/MergeSafetyTests.cs`
