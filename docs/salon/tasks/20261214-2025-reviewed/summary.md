---
task: 20261214-2025-reviewed
address: SAL-TK-396
workflow: reviewed
steps: SAL-PL-33e
stopped: reviewed
started: 2026-12-14T09:25:36Z
ended: 2026-12-14T09:40:43Z
branch: sal/tk-396
base: b5e055062617ad82f43f44b2644d9a2ed3ec9778
tokens: 758495
by-model: claude-opus-5-5=187732, claude-sonnet-5-5=383031
budget: 0
---

# Task 20261214-2025-reviewed

## Task

> This is a step of plan SAL-PL-33 (docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md). Your step's approved line is added to this brief and is the full specification, including what stays on real git. SAL-PL-33b, c, d and q are merged.
>
> WHERE
> - tests/**. Real git comes in through `TestRepo` (tests/Salon.Engine.Tests/TestRepo.cs), `RealGit` (tests/Salon.Host.Tests/RealGit.cs) and `GitSourceControl`; search for those. Many test files say in a comment above their `process` mark why they are on git; check each such reason, since earlier steps may have removed it.
> - The simulation is `SimulatedTestRepo` (tests/Salon.Engine.Tests/SimulatedTestRepo*.cs). Commands run inside a test with `InProcessSalon` (beside it).
>
> WATCH
> - A simulated repository has no `.git`, so code that looks for one has to be told (InProcessSalon and `HostApp.Build(isRepository: ...)` show how).
> - The simulation's state lives in the test's process: no started program can read it, a `git` command in a check included.
> - Where the simulation lacks something a test needs and git has it, what you add to it must agree with git (SimulatedVersusGitTests).
> - TestTierTests decides a test's tier from its source text. A test that still starts a process keeps the `process` mark.
>
> DONE
> The solution builds and the tests pass. Each test still on real git is there for a reason your step's line names. A moved test still fails for the fault it caught before.
>
> The step's line, as the user approved it: **Only git's behaviour stays on git.** Each test in `tests/**` that is still on real git only to have a repository moves to the simulation. Such tests include those that need a real command and no real git, such as `CheckQueueGitTests`, `ToolQueueGitTests` and `ToolsGitTests`, which then use `SimulatedTestRepo` with the real command runner. `PageTimingTests` moves to the simulation and no longer compares with times taken on git. Real git stays for the contract suite, the git adapter's tests, `SimulatedVersusGitTests`, `EndToEndOnGitTests`, the real runs of `salon`, the tests of installing that SAL-PL-33d names, the one test of `salon eval tasks` that SAL-PL-33q keeps, and each test of what only git does: git's settings, links, pruned commits, merging by lines, branch names that clash by prefix, and the catalogue under git's reset and clean. A moved test still fails for the fault the test caught before.
>
> This is step SAL-PL-33e of the plan in docs/salon/plans/SAL-PL-33-one-place-makes-each-thing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-33e` is built and ticked. Tests that used real git only to have a repository now run on the simulation. The solution builds, and the test classes I changed pass when run by name.  **Moved** - The check queue, tool queue and tools tests use the simulation with the real command runner. They're now in `CheckQueueShellTests`, `ToolQueueShellTests` and `ToolsShellTests`, which replace the three `*GitTests` files. - Also moved:   - `PageTimingTests`   - most of the repository list tests   - several host tests: archive commands, folders, held refresh and feed, machine commands, proposal rights and the task lock ordering test   - the two live agent tests, now in `LiveAgentTests` - `PageTimingTests`, the machine-wide archive command tests and the lock ordering test are now in the first tier, with no `process` mark. - `PageTimingTests` no longer compares with times taken on git. Its times now cover salon's own work and none of git's, so they can't be compared with earlier numbers.  **Still on git** - The contract suite, the git adapter's tests, `SimulatedVersusGitTests`, `EndToEndOnGitTests`, the real runs of `salon` your step's line allows, the install tests and the one `salon eval tasks` test. - Tests of what only git does: its settings, links, worktrees, pruned commits, merging by lines, branch names that clash by prefix, and what git sees after reset and clean. This includes one `CliTests` test that checks what git sees of the run state.  **Not verified** - I didn't run the two live agent tests, which need `SALON_LIVE` and a paid model. They compile, but I haven't seen them pass on the simulation. Their build check is now `echo ok` instead of `git --version`. - I didn't run the whole test suite; that is left to the check step.  I added no package or project references. | 383031 | 0e565395 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking fault found. I read the whole diff and every test class in tests/** that still uses real git. Each one left has a reason that SAL-PL-33e or SAL-PL-33d names, apart from the borderline rows in the next finding, so the tick on SAL-PL-33e holds. I saw no moved test that was weakened, but this is from reading: I could not change files, so I did not break the code to prove that a moved test still fails for its old fault. - Not blocking: in tests/Salon.Engine.Tests/CatalogueMarkTests.cs:95-96 the rows "delete" and "older" only delete or rewrite the catalogue file, and The_lock_taken_is_the_one_in_the_git_directory (:237) holds a lock file. They are about where the mark and the lock are kept more than about what git does. The class as a whole belongs on git (checkout, reset, clean, linked worktrees, git's ignore rules), so they may stay; SAL-PL-33f's record of what stays on git should mention them. - Not blocking: the two tests in LiveAgentTests (tests/Salon.Engine.Tests/SummaryAndCliTests.cs:679) now run on the simulation, but they were not exercised in this review. They return at once unless SALON_LIVE is set, so a pass from them says nothing about a real agent on the simulation. They should be run once with SALON_LIVE set. - Not blocking, cosmetic: a stray blank line is left before the closing brace of CliTests (tests/Salon.Engine.Tests/SummaryAndCliTests.cs, about line 675) and of MachineFeedGitTests (MachineTests.cs, about line 437). - What was run: the changed test classes passed in a first selected run (117 passed, 0 failed), and PageTimingTests and CatalogueMarkTests passed in a second (16 passed, 0 failed, with LiveAgentTests also selected). Salon's own build and test checks were reported as exit 0. I did not run the whole suite, as instructed, and changed no file. | 375464 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,367 tests passed

## Tool calls

- implement attempt 1: `delete` 1, `build` 2, `test` 3, `plan_step` 1
- review attempt 1: `test` 2

## Session compressions

- implement attempt 1: 2
- review attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- No blocking fault found. I read the whole diff and every test class in tests/** that still uses real git. Each one left has a reason that SAL-PL-33e or SAL-PL-33d names, apart from the borderline rows in the next finding, so the tick on SAL-PL-33e holds. I saw no moved test that was weakened, but this is from reading: I could not change files, so I did not break the code to prove that a moved test still fails for its old fault. - Not blocking: in tests/Salon.Engine.Tests/CatalogueMarkTests.cs:95-96 the rows "delete" and "older" only delete or rewrite the catalogue file, and The_lock_taken_is_the_one_in_the_git_directory (:237) holds a lock file. They are about where the mark and the lock are kept more than about what git does. The class as a whole belongs on git (checkout, reset, clean, linked worktrees, git's ignore rules), so they may stay; SAL-PL-33f's record of what stays on git should mention them. - Not blocking: the two tests in LiveAgentTests (tests/Salon.Engine.Tests/SummaryAndCliTests.cs:679) now run on the simulation, but they were not exercised in this review. They return at once unless SALON_LIVE is set, so a pass from them says nothing about a real agent on the simulation. They should be run once with SALON_LIVE set. - Not blocking, cosmetic: a stray blank line is left before the closing brace of CliTests (tests/Salon.Engine.Tests/SummaryAndCliTests.cs, about line 675) and of MachineFeedGitTests (MachineTests.cs, about line 437). - What was run: the changed test classes passed in a first selected run (117 passed, 0 failed), and PageTimingTests and CatalogueMarkTests passed in a second (16 passed, 0 failed, with LiveAgentTests also selected). Salon's own build and test checks were reported as exit 0. I did not run the whole suite, as instructed, and changed no file."

## Files reported changed

- `tests/Salon.Engine.Tests/CheckQueueShellTests.cs`
- `tests/Salon.Engine.Tests/DriverSourceControlSeamTests.cs`
- `tests/Salon.Engine.Tests/RepositoryListSimulatedTests.cs`
- `tests/Salon.Engine.Tests/RepositoryListTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueShellTests.cs`
- `tests/Salon.Engine.Tests/ToolsShellTests.cs`
- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/FolderTests.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/HeldRefreshTests.cs`
- `tests/Salon.Host.Tests/LargeWorld.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/PageTimingTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.Host.Tests/TaskLockTests.cs`
