---
task: 20261205-1227-reviewed
address: SAL-TK-222
workflow: reviewed
stopped: reviewed
started: 2026-12-05T01:27:55Z
ended: 2026-12-05T01:32:28Z
branch: sal/tk-222
base: bc6305c3e2fcaa24ae355aaee33368e030bc5dce
tokens: 110504
by-model: claude-opus-5-5=29790, claude-sonnet-5-5=50924
budget: 0
---

# Task 20261205-1227-reviewed

## Task

> Mend the branch of plan SAL-PL-18, sal/pl-18: its check `process` fails at bc6305c3e2fc. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> What its output said:
>
> ~~~
> The run failed (dotnet-test).
>
> Projects:
> - Salon.Core.Tests.dll (net10.0): 139 passed, 0 failed, 0 skipped, 7m 56s
> - Salon.Engine.Tests.dll (net10.0): 799 passed, 1 failed, 0 skipped, 20m 23s
> - Salon.Host.Tests.dll (net10.0): 358 passed, 0 failed, 0 skipped, 19m 47s
> - Salon.Providers.ClaudeCode.Tests.dll (net10.0): 30 passed, 0 failed, 0 skipped, 7s
> - Salon.Tools.Mcp.Tests.dll (net10.0): 27 passed, 0 failed, 0 skipped, 4s
>
> Failed tests:
> - Salon.Engine.Tests.HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit
>     Assert.Equal() Failure: Strings differ
>             ↓ (pos 0)
>     Expected: "cbb7813fb6f26fe6e782f8bad2c2cb6f9a68d8e0"
>     Actual:   "3d47951a8e245376b59b455229e4c6e6a674a01c"
>             ↑ (pos 0)
>     at Salon.Engine.Tests.HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Engine.Tests\HardeningTests.cs:290
> ~~~
>
> The first run printed:
>
> ~~~
>   Determining projects to restore...
>   All projects are up-to-date for restore.
>   Salon.Core -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.Core\bin\Debug\net10.0\Salon.Core.dll
>   Salon.SourceControl.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.SourceControl.Abstractions\bin\Debug\net10.0\Salon.SourceControl.Abstractions.dll
>   Salon.SourceControl.Simulated -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.SourceControl.Simulated\bin\Debug\net10.0\Salon.SourceControl.Simulated.dll
>   Salon.SourceControl.Git -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.SourceControl.Git\bin\Debug\net10.0\Salon.SourceControl.Git.dll
>   Salon.Core.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Core.Tests\bin\Debug\net10.
> [the middle of the output is removed here]
> total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:   358, Skipped:     0, Total:   358, Duration: 19 m 47 s - Salon.Host.Tests.dll (net10.0)
>   Salon.Providers.ClaudeCode.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    30, Skipped:     0, Total:    30, Duration: 7 s - Salon.Providers.ClaudeCode.Tests.dll (net10.0)
>   Salon.Tools.Mcp.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    27, Skipped:     0, Total:    27, Duration: 4 s - Salon.Tools.Mcp.Tests.dll (net10.0)
>   Salon.UI.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> No test matches the given testcase filter `Tier=process` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> ~~~
>
> The second run, of Salon.Engine.Tests.HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit alone, printed:
>
> ~~~
>   Determining projects to restore...
>   All projects are up-to-date for restore.
>   Salon.Core -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.Core\bin\Debug\net10.0\Salon.Core.dll
>   Salon.SourceControl.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.SourceControl.Abstractions\bin\Debug\net10.0\Salon.SourceControl.Abstractions.dll
>   Salon.Providers.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.Providers.Abstractions\bin\Debug\net10.0\Salon.Providers.Abstractions.dll
>   Salon.Providers.ClaudeCode -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.Providers.ClaudeCode\bin\Debug\net10.0\Salon.Providers.ClaudeCode.dll
>   Salon.SourceControl.Git -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\src\Salon.SourceControl.Gi
> [the middle of the output is removed here]
> lon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Engine.Tests\bin\Debug\net10.0\Salon.Engine.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Engine.Tests\bin\Debug\net10.0\Salon.Engine.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> [xUnit.net 00:00:12.43]     Salon.Engine.Tests.HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit [FAIL]
>   Failed Salon.Engine.Tests.HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit [12 s]
>   Error Message:
>    Assert.Equal() Failure: Strings differ
>            ↓ (pos 0)
> Expected: "72feb645a7dfc5c62e67124ca0061a3c8a1c2f9c"
> Actual:   "9e943d12752d7c43e1e22d4ea2d330334436b3b6"
>            ↑ (pos 0)
>   Stack Trace:
>      at Salon.Engine.Tests.HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Engine.Tests\HardeningTests.cs:line 290
> --- End of stack trace from previous location ---
>
> Failed!  - Failed:     1, Passed:     0, Skipped:     0, Total:     1, Duration: 12 s - Salon.Engine.Tests.dll (net10.0)
>   Salon.Host.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> No test matches the given testcase filter `FullyQualifiedName~Salon.Engine.Tests.HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-18\plan-3eb9f6b4\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll
> ~~~
>
> From the plan's owner:
>
> The `process` check fails, also when run alone, on one test: `Salon.Engine.Tests.HardeningGitTests.Rewriting_the_worktrees_git_file_cannot_redirect_the_commit` in `tests/Salon.Engine.Tests/HardeningTests.cs` (~259-295), at line 290: `Assert.Equal(head, repo.Git("rev-parse", "main"))`.
>
> From reading the code (nothing run): this plan made salon commit `docs/salon/catalogue.json` itself on the checked-out branch when it gives an address (`Salon.Engine/Catalogue.cs`, `Commit`), so `StartAsync` now moves `main` by that commit. The matching first-tier test, `DriverTests.Direct_task_ends_at_the_gate_with_the_work_on_the_task_branch` (~14-30), was brought up to date: main's new head has the old head as its only parent and changes only `Catalogue.RelativePath`. This process-tier test on real git seems to have been missed.
>
> First confirm that is what moved `main`: this test guards that rewriting the worktree's `.git` pointer cannot redirect the agent's commit onto the user's branch. If `main` holds anything besides the catalogue's own commit (in particular `src/ok.txt` or a step's commit), the fault is in the product, and is to be fixed there, not in the test.
>
> If it is the catalogue commit, change the test to assert exactly that, as strictly: from the old head, main gained only the catalogue's commit, changing only `docs/salon/catalogue.json`; `src/ok.txt` is not on main; the rest of the test's assertions stay. Do not loosen it to merely "main moved".
>
> Look also for other tests in the process tier (`[Trait("Tier", "process")]`) that assume main does not move at a task's start, and run the changed test and its class. Say in your last message what you found.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I fixed the failing test, `Rewriting_the_worktrees_git_file_cannot_redirect_the_commit`. The fault was in the test, not the product: `main` moves at a task's start only because salon now commits the catalogue itself.  **The change** (`tests/Salon.Engine.Tests/HardeningTests.cs`): I replaced "`main` has not moved" with three assertions: - The only parent of `main`'s new head is the old head, so `main` gained exactly one commit. - The only file changed between the old head and `main` is `docs/salon/catalogue.json`. - `src/ok.txt` is not on `main`.  The other assertions are unchanged: the working-copy status, the `AwaitingGate` outcome and `src/ok.txt` on the task branch. No product code changed.  **Confirming the cause:** I ran `HardeningGitTests` with the new assertions on real git, and both tests in the class passed. So `main` holds only the one catalogue commit on top of the old head, with neither `src/ok.txt` nor a step's commit.  **Other process-tier tests:** the failed run reported this as the only failure in the projects it listed, so no other process test there fails for assuming `main` stays put. I also searched the tests for `rev-parse` and `main` comparisons. I saw no other stale assumption that needed changing, but I did not read every process-tier test for assertions that might now pass without checking anything.  I did not rerun the whole `process` tier or the first tier. I ran only the changed class. | 50924 | 5cd51d54 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change edits only `tests/Salon.Engine.Tests/HardeningTests.cs:290-292`, which is inside the plan's territory. It replaces the assertion that `main` did not move with three checks, and is as strict as the owner asked. First, main's head has the old head as its only parent (`%P` would list two hashes for a merge, and a second commit would give a different parent). Second, the diff from the old head to main is exactly `Catalogue.RelativePath`. Third, `src/ok.txt` is not on main. The other assertions are unchanged, and `TestRepo.Git` trims its output, so the string comparisons are exact. - Since these assertions pass, the product is confirmed not at fault: the only thing that moved `main` is the catalogue's own commit. The rewritten `.git` pointer still did not redirect the step's commit onto main. - I ran `Salon.Engine.Tests.HardeningGitTests` (process tier, real git): 2 passed. I did not run the whole process tier again. In the failing run, every other process-tier test passed (Engine 799/800, Host 358, Core 139), so no other test there assumes main stays still when a task starts. - Minor: the author's last message is not part of the diff, so I could not check whether they reported their search of the other process-tier tests as the owner asked. | 59580 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,297 tests passed

## Tool calls

- implement attempt 1: `test` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- The change edits only `tests/Salon.Engine.Tests/HardeningTests.cs:290-292`, which is inside the plan's territory. It replaces the assertion that `main` did not move with three checks, and is as strict as the owner asked. First, main's head has the old head as its only parent (`%P` would list two hashes for a merge, and a second commit would give a different parent). Second, the diff from the old head to main is exactly `Catalogue.RelativePath`. Third, `src/ok.txt` is not on main. The other assertions are unchanged, and `TestRepo.Git` trims its output, so the string comparisons are exact. - Since these assertions pass, the product is confirmed not at fault: the only thing that moved `main` is the catalogue's own commit. The rewritten `.git` pointer still did not redirect the step's commit onto main. - I ran `Salon.Engine.Tests.HardeningGitTests` (process tier, real git): 2 passed. I did not run the whole process tier again. In the failing run, every other process-tier test passed (Engine 799/800, Host 358, Core 139), so no other test there assumes main stays still when a task starts. - Minor: the author's last message is not part of the diff, so I could not check whether they reported their search of the other process-tier tests as the owner asked."

## Files reported changed

- `tests/Salon.Engine.Tests/HardeningTests.cs`
