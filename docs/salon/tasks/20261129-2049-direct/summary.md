---
task: 20261129-2049-direct
address: SAL-TK-62
workflow: direct
stopped: gate
started: 2026-11-29T09:49:23Z
ended: 2026-11-29T09:55:48Z
branch: sal/tk-62
base: 0273b7bf253804c06788ce14a8b3e044c061efed
tokens: 2001753
budget: 0
---

# Task 20261129-2049-direct

## Task

> Step D3 of docs/salon/plans/test_tiers_plan.md (read C3, D1, D3 and the Tier rules first): move three engine test files off real git and onto the in-memory simulation, so they run in the default tier: tests/Salon.Engine.Tests/InterveningTests.cs, ReadingTests.cs and PromptAndScratchTests.cs.
>
> Follow the pattern of the merged pilot (see DriverTests.cs, AddressEngineTests.cs, ResumeTests.cs, SummaryAndCliTests.cs and the helpers tests/Salon.Engine.Tests/SimulatedTestRepo.cs, SimulatedTestRepo.Pilot.cs and SimulatedTestRepo.Scenarios.cs; the last holds salon-worded members for awkward states: DetachHead, MoveBranch, RestoreFromHead, TakeSnapshot, LeaveConflictedMerge, UnmergedPaths, TagId, FileId, ChangedIn, CommitCount, SubjectsBetween, MakeCommit, MergeByHand and others, backed by src/Salon.SourceControl.Simulated). For each test, find its raw `repo.Git(` / `TryGit(` calls and replace each with the member that means the same; use `SimulatedChecks` where the pilot does. A test whose point is git's own behaviour (config keys, autostash, stash list, clone, worktree add, a symlink committed by object id, git-internal files) stays on real git and keeps its process-tier mark; say which in your account. A file may end up split between the two tiers: then keep the tier mark on the class or the method as tests/Salon.Core.Tests/TestTierTests.cs requires (read it and pass it).
>
> Rules: write only tests/**. Do not edit src/**, and do NOT edit SimulatedTestRepo.cs, SimulatedTestRepo.Pilot.cs, SimulatedTestRepo.Scenarios.cs or SimulatedScenarioTests.cs: other tasks move other files at the same time and share them. If a test needs a member that does not exist, keep that test on real git, process tier, and name the missing member and the test in your account. Keep every test's meaning: the same thing is asserted. Do not delete tests.
>
> Done when `dotnet build` and the default tests pass, the moved tests run in the default tier (say how many of each file moved and how many stayed), and you ran each of the three classes by `select`, including those that stayed in the process tier, and they pass.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Three engine test files now run on the simulation, apart from 6 tests that stay on real git in the process tier. `dotnet build` and the default tier pass, and so do the three classes run by `select`, including the 6 that stayed.  I did not run the whole process tier.  Selecting `InterveningTests`, `PromptAndScratchTests`, `TaskArchiveTests` and `TestTierTests` gave 93 Engine tests plus 3 `TestTierTests` passing. The default-tier run was 4,744 tests, none failing: Engine 464, UI 2,906, Core 1,261, Host 46, ClaudeCode 66.  \| File \| Class \| Moved \| Stayed \| Total \| \|---\|---\|---\|---\|---\| \| `InterveningTests.cs` \| `InterveningTests` \| all (the class mark is removed) \| 0 \| 59 test cases \| \| `PromptAndScratchTests.cs` \| `PromptAndScratchTests` \| 12 methods \| 4 methods \| 16 methods \| \| `ReadingTests.cs` \| `TaskArchiveTests` \| 6 methods \| 2 methods \| 8 methods \|  `EventReadingTests`, the other class in `ReadingTests.cs`, was already in the first tier and is untouched. The `InterveningTests` total counts each theory data row as a test case.  **Stayed on real git, each with its own `[Trait("Tier","process")]`:** - `A_context_path_that_is_a_directory_or_a_link_is_skipped` commits a symlink by object id. - `The_diff_file_keeps_bytes_that_are_not_valid_text`: the simulation holds text, so it cannot keep bytes that are not text. - `A_directory_link_left_in_a_worktree_does_not_take_its_target_with_it` makes real junctions in a real git worktree. - `Deleting_a_scratch_directory_removes_read_only_entries_and_does_not_follow_a_link` makes real junctions with `cmd`. - `Nothing_is_read_through_a_link` and `No_task_is_listed_when_the_tasks_folder_itself_is_a_link` start `cmd mklink`, so they are process tests whatever the repository is.  **No missing members.** Every raw git call mapped to an existing member: - `rev-parse` became `Rev` or `Head`. - `update-ref` became `MoveBranch`. - `ls-tree` became `FilesOf`. - `diff` became `Diff` or `WriteDiff` with `Before`. - `worktree list` became `WorkingCopyCount`. - `for-each-ref` became `SalonBranches`, `Rev`, `Tags` and `TagId`.  **Where the meaning shifted slightly:** - **Working-copy count:** `WorkingCopyCount` leaves out the main checkout, so the asserted `1` is now `0`. - **Task author:** the simulation's user name is empty by default, so the tests that assert `By == "test"` call `ConfigureUserName("test")`. - **Diff text:** the simulation's diff has no `diff --git` header and no trailing newline. `The_change_is_gits_diff…` now compares with `repo.Diff(...).Trim()`. `A_long_change_is_cut…` checks the start against the first 20 characters of `repo.Diff(...)`. - **No `new Driver(` or `new TaskArchive(` text:** `PromptAndScratchTests` has a private helper `Simulated(repo, provider)` and `TaskArchiveTests` has `Archive(repo, path?)`. Both use `new(...)` with `repo.Source`, so the tier scan does not count them as process starters.  I only changed the three test files and did not touch the shared simulated-repo files. | 1662052 (1526506 cached) | c89c5642 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Only tests/** changed. src/** and the shared helpers (SimulatedTestRepo*.cs, SimulatedScenarioTests.cs) are untouched. - InterveningTests: all tests moved to the simulation, and the class-level process mark is removed. Each mapping matches its git call: WorktreeCount()==1 became WorkingCopyCount()==0 (the main checkout is not counted); rev-parse became Rev; update-ref became MoveBranch. ConfigureUserName("test") copies the user.name that TestRepo sets, which the Retried.By assertion relies on. - ReadingTests/TaskArchiveTests: moved to the simulation through TaskArchive(root, repo.Source), with two exceptions. Nothing_is_read_through_a_link and No_task_is_listed_when_the_tasks_folder_itself_is_a_link stay in the process tier with method-level marks, because they make real junctions with cmd. The Fingerprint helper still covers status, every branch, every tag, the working copies, HEAD and the task files. The '--output=' injection test keeps its meaning because TaskArchive.Change/Record validate their arguments before reaching source control. - Minor: in ReadingTests, A_long_change_is_cut_and_says_how_much_went now checks that the change starts with the first 20 characters of the simulated repository's diff, not the literal "diff --git". This is equivalent in practice and not a defect. - PromptAndScratchTests: most tests moved. Four stay in the process tier with method-level marks: the test of non-text bytes in the diff, the test of a symlink committed by object id, and two tests that make real junctions. These match the task's exceptions for git's own behaviour. - I ran InterveningTests, TaskArchiveTests, EventReadingTests and PromptAndScratchTests by select: 112 passed, 0 failed, including the tests that stayed in the process tier. The build and the default test run also passed (exit 0). | 339701 (285501 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 3
- review attempt 1: `test` 1
