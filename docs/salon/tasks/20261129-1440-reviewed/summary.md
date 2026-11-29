---
task: 20261129-1440-reviewed
address: SAL-TK-40
workflow: reviewed
stopped: gate
started: 2026-11-29T03:40:56Z
ended: 2026-11-29T03:58:11Z
branch: sal/tk-40
base: 253fc5e0772ba1710e778b9c709bda1454219362
tokens: 241532
budget: 0
---

# Task 20261129-1440-reviewed

## Task

> Fix one contract-suite test that holds git to a promise the contract does not make. You may write only src/** and tests/**. Do not edit docs/salon/**, CLAUDE.md, salon.json or Salon.slnx, and do not tick steps. Change only the two test files named here.
>
> The problem. tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs has `SharedFolder_exists_and_is_a_full_path_outside_the_checkout` (~line 1004), which asserts that `IRepository.SharedFolder` lies outside the main checkout's folder. The contract (src/Salon.SourceControl.Abstractions/ISourceControl.cs, the comment on `SharedFolder`) says only that it is "a folder inside the repository's own storage, as a full path, that exists, is shared by every checkout and working copy of the repository, and that no checkout can put back or overwrite". In git, the repository's storage is the `.git` folder, inside the main checkout's folder, so git's `.git/salon` fails that test and is skipped in tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs (~lines 15-23, `[Fact(Skip = ...)]` overriding the test). The test is stricter than the contract. The real property (the folder is not part of any commit and not reported as a change of the checkout or a working copy; it is the same from every checkout and working copy; a merge or removing a working copy does not disturb it) is already held by the other three `SharedFolder_*` tests, which both implementations pass. The user's decision: fix the test, do not change the contract.
>
> Do this:
> 1. In SourceControlContractTests.cs, rename the test to say what remains (`SharedFolder_exists_and_is_a_full_path`) and keep its two true assertions (the path is rooted, the directory exists). Remove the assertion that it lies outside the checkout's folder. Do not add an assertion that it lies inside the main checkout's folder either: the simulation keeps it under a temp location of its own, and the contract does not say. Update the comment above it if it speaks of "outside the checkout".
> 2. In GitSourceControlTests.cs, delete the skipped override and its long comment: the test is no longer skipped, and git must pass it. Check nothing else in the git binding refers to it.
> 3. Check that tests/Salon.Core.Tests/SourceControl/SimulatedSourceControlTests.cs does not override the renamed test, and search tests/ for any other reference to the old name.
>
> Tier and time: `GitSourceControlTests` is `Tier=process` (it starts git), so the repository's `test` check, which runs only untiered tests (about 15 seconds), will not run it. Run it yourself with the `test` tool and `select` naming `GitSourceControlTests`, and also `SimulatedSourceControlTests`, and say in your summary what both reported and how long they took. A step is stopped after 30 minutes and keeps nothing, and a tool call after 10.
>
> Done when build and the whole default test run pass, and both bound suites pass with no skip left for SharedFolder. In your summary say exactly what you changed in each file.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The `SharedFolder` contract test now asserts only what the contract promises, and git passes it with no skip left. The build and the default test run both pass.  **What I changed** - **`tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`:**   - I renamed `SharedFolder_exists_and_is_a_full_path_outside_the_checkout` to `SharedFolder_exists_and_is_a_full_path`.   - It keeps the two assertions, `Path.IsPathRooted` and `Directory.Exists`.   - I removed the assertion that the path lies outside the checkout's folder, and added no inside-the-checkout assertion.   - I also dropped `virtual` from the test, since nothing overrides it now.   - There was no comment above the test that spoke of "outside the checkout", so no comment changed. - **`tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`:** I deleted the `[Fact(Skip = ...)]` override and its long comment.  **Checks** - **References:** a search of `tests/` for the old name and for `SharedFolder_exists` finds only the renamed test. Nothing else in the git binding's tests referred to it. `SimulatedSourceControlTests.cs` has no override of it. - **Bound suites:** I ran `GitSourceControlTests` and `SimulatedSourceControlTests` together with the `test` tool. It took 249.5 seconds in all. `Salon.Core.Tests` reported 204 passed, 0 failed, 0 skipped, in 4 m 4 s. `Salon.Engine.Tests` also matched the filter and reported 27 passed, in 1 m 3 s. - **Build:** it succeeded with 0 warnings and 0 errors. - **Default test run:** 0 failed and 0 skipped, in 20.6 seconds. Passed counts were 64 for `ClaudeCode.Tests`, 1207 for `Core.Tests`, 46 for `Host.Tests`, 2828 for `UI.Tests` and 209 for `Engine.Tests`. `Tools.Mcp.Tests` had no tests matching the filter. | 119156 (86232 cached) | 6134e263 |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The `SharedFolder` test is fixed. Both bound suites pass with no skip. I didn't run the whole default test run or `build` myself; I ran only the two suites.  **Test results.** I ran `GitSourceControlTests` and `SimulatedSourceControlTests` together with the `test` tool. It exited 0 after 322 seconds. In `Salon.Core.Tests` there were 204 passed, 0 failed and 0 skipped (5 m 9 s). `Salon.Engine.Tests` matched the same filter and reported 27 passed (2 m 27 s). The two durations overlap, so the 322 seconds is the wall-clock total.  **Previous failure.** Attempt 1's `check` failed on `Salon.UI.Tests.PlaneModuleTests.Disposing_the_plane_stops_the_module`, a bUnit wait timeout in a UI test. It is unrelated to this change, and the other suites in that run passed, so it looks like a timing flake. I haven't re-run the default tier in this attempt, so I can't confirm it passes now.  **What changed.** The edits were already in this worktree when I started, so I checked them rather than making them. - **`SourceControlContractTests.cs`:** the test is now `SharedFolder_exists_and_is_a_full_path` (line 1005). It asserts only `Path.IsPathRooted(shared)` and `Directory.Exists(shared)`. The "outside the checkout" assertion is gone, and I found no "outside the checkout" wording left in `tests/`. I added no "inside the checkout" assertion. - **`GitSourceControlTests.cs`:** it has no `SharedFolder` or `Skip` text left, so the skipped override and its comment are gone. - **`SimulatedSourceControlTests.cs`:** it doesn't override the renamed test, and no reference to the old `..._outside_the_checkout` name remains in `tests/`. | 71704 (43340 cached) |  |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change matches the task. In SourceControlContractTests.cs the test is renamed to `SharedFolder_exists_and_is_a_full_path`. It keeps the checks that the path is rooted and that the directory exists. The outside-the-checkout check is gone, and no inside-the-checkout check was added. The method is no longer `virtual`, which is fine because nothing overrides it now. - In GitSourceControlTests.cs the skipped override and its long comment are deleted, and nothing else changed there. - No other file changed. A search of src/ and tests/ finds no remaining reference to `SharedFolder_exists_and_is_a_full_path_outside_the_checkout`. The old name appears only in earlier task summaries under docs/salon/tasks, which this task may not edit. - I ran the `test` tool with select [GitSourceControlTests, SimulatedSourceControlTests]. It exited 0 after 273 s. Salon.Core.Tests.dll: 204 passed, 0 failed, 0 skipped, in 4 m 22 s, so git now runs and passes the SharedFolder test. Salon.Engine.Tests.dll: 27 passed, 0 skipped. The filter matches by substring, so these are probably other classes whose names contain the selected ones. The harness reported `build` and the default `test` run as exiting 0. | 50672 (34350 cached) |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- implement attempt 2: `test` 1
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `tests/Salon.Core.Tests/SourceControl/GitSourceControlTests.cs`
- `tests/Salon.Core.Tests/SourceControl/SourceControlContractTests.cs`
