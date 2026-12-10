---
task: 20261210-1647-reviewed
address: SAL-TK-268
workflow: reviewed
stopped: reviewed
started: 2026-12-10T05:47:41Z
ended: 2026-12-10T05:56:14Z
branch: sal/tk-268
base: 3310c6cfdff289797e02907a9a98ab4d11c36a1c
tokens: 168291
by-model: claude-opus-5-5=42268, claude-sonnet-5-5=83755
budget: 0
---

# Task 20261210-1647-reviewed

## Task

> Mend the branch of plan SAL-PL-21, sal/pl-21: its check `process` fails at 3310c6cfdff2. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> What its output said:
>
> ~~~
> The run failed (dotnet-test).
>
> Projects:
> - Salon.Core.Tests.dll (net10.0): 139 passed, 0 failed, 0 skipped, 6m 50s
> - Salon.Engine.Tests.dll (net10.0): 835 passed, 0 failed, 0 skipped, 26m 2s
> - Salon.Eval.Tests.dll (net10.0): 6 passed, 0 failed, 0 skipped, 1m 14s
> - Salon.Host.Tests.dll (net10.0): 368 passed, 1 failed, 0 skipped, 23m 10s
> - Salon.Providers.ClaudeCode.Tests.dll (net10.0): 30 passed, 0 failed, 0 skipped, 7s
> - Salon.Tools.Mcp.Tests.dll (net10.0): 27 passed, 0 failed, 0 skipped, 6s
>
> Failed tests:
> - Salon.Host.Tests.PageTimingTests.The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out
>     Assert.Equal() Failure: Values differ
>     Expected: 50
>     Actual:   0
>     at Salon.Host.Tests.PageTimingTests.The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Host.Tests\PageTimingTests.cs:47
> ~~~
>
> What it printed:
>
> ~~~
>   Determining projects to restore...
>   All projects are up-to-date for restore.
>   Salon.Core -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\src\Salon.Core\bin\Debug\net10.0\Salon.Core.dll
>   Salon.SourceControl.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\src\Salon.SourceControl.Abstractions\bin\Debug\net10.0\Salon.SourceControl.Abstractions.dll
>   Salon.SourceControl.Simulated -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\src\Salon.SourceControl.Simulated\bin\Debug\net10.0\Salon.SourceControl.Simulated.dll
>   Salon.SourceControl.Git -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\src\Salon.SourceControl.Git\bin\Debug\net10.0\Salon.SourceControl.Git.dll
>   Salon.Core.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
>
> Passed!  - Failed:     0, Passed:   139, Skipped:     0, Total:   139, Duration: 6 m 50 s - Salon.Core.Tests.dll (net10.0)
>   Salon.Providers.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\src\Salon.Providers.Abstractions\bin\Debug\net10.0\Salon.Providers.Abstractions.dll
>   Salon.Engine -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\src\Salon.Engine\bin\Debug\net10.0\Salon.Engine.dll
>   Salon.Providers.Fake -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\src\Salon.Providers.Fake\bin
> [the middle of the output is removed here]
> d:     0, Passed:     6, Skipped:     0, Total:     6, Duration: 1 m 14 s - Salon.Eval.Tests.dll (net10.0)
>   Salon.Launcher -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\src\Salon.Launcher\bin\Debug\net10.0\salon-launcher.dll
>   StubSalon -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\StubSalon\bin\Debug\net10.0\stub-salon.dll
>   Salon.Host.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> [xUnit.net 00:00:41.83]     Salon.Host.Tests.PageTimingTests.The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out [FAIL]
>   Failed Salon.Host.Tests.PageTimingTests.The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out [41 s]
>   Error Message:
>    Assert.Equal() Failure: Values differ
> Expected: 50
> Actual:   0
>   Stack Trace:
>      at Salon.Host.Tests.PageTimingTests.The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Host.Tests\PageTimingTests.cs:line 47
>    at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
>    at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
>
> Failed!  - Failed:     1, Passed:   368, Skipped:     0, Total:   369, Duration: 23 m 10 s - Salon.Host.Tests.dll (net10.0)
>   Salon.Providers.ClaudeCode.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
>
> Passed!  - Failed:     0, Passed:    30, Skipped:     0, Total:    30, Duration: 7 s - Salon.Providers.ClaudeCode.Tests.dll (net10.0)
>   Salon.Tools.Mcp.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
>
> Passed!  - Failed:     0, Passed:    27, Skipped:     0, Total:    27, Duration: 6 s - Salon.Tools.Mcp.Tests.dll (net10.0)
>   Salon.UI.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> No test matches the given testcase filter `Tier=process` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-21\plan-cb17218f\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
> ~~~
>
> From the plan's owner:
>
> Mend a test that fails on a busy machine: Salon.Host.Tests.PageTimingTests.The_times_of_reading_mapping_and_laying_out_a_large_world_are_written_out (tests/Salon.Host.Tests/PageTimingTests.cs) failed the plan's landing check with `Expected: 50, Actual: 0` at line 47.
>
> Cause (from reading the code; confirm it): FolderTaskFeed.Refresh (src/Salon.Host/FolderTaskFeed.cs) waits only SeekPatience (5 s) for the repository to be opened on a background task. On a loaded machine the opening outlasts that, and the first Refresh returns true (the watched list changed) with no tasks, so the `Assert.Equal(Tasks, feed.Tasks.Count)` after it fails. Other host tests already allow for this; see the comments "One refresh waits only SeekPatience for the look, which a loaded machine can outlast" in tests/Salon.Host.Tests (DeskTests, FolderTests, MachineTests, DeskWakeTests, DeskGateWakeTests) and follow the same way.
>
> Make the test wait until the feed has looked and holds the tasks (and the plan) before it asserts and before it takes the later timings, with a generous deadline only wrong code would reach. Do not change SeekPatience or the feed's behaviour. The test writes out the time and phases of the first read: keep what it writes true, i.e. time from the first Refresh call until the tasks are there, and say so in the output line if the phases then belong to a later call. Make sure the following `Assert.False(feed.Refresh())` quiet reads cannot be broken by a late background change (the plan's reading too). Keep every assertion; no new test is needed. Change only this test (and a shared test helper if one fits).
>
> Check it by running PageTimingTests through the `test` tool's selection (it is in the process tier, which the ordinary check does not run). If you can, show it would have failed before by making the open slow for a moment, then revert.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I mended the failing timing test and also fixed a second, new build failure that blocked it. `PageTimingTests` now passes, and so do the build and the first test tier.  **The timing test** (`tests/Salon.Host.Tests/PageTimingTests.cs`) - **Cause, confirmed:** one `Refresh` waits only 5 s for the repository to open. With the open slowed to 8 s, the old code failed with the same `Expected: 50, Actual: 0`. - **Fix:** the test now calls `Refresh` until the feed holds the tasks and the plan, with the usual one-minute deadline. It passed with the 8 s delay and again without it. The delay is removed. - **Timings it writes:** the first-read time runs from the first `Refresh` until the tasks are there. If that took more than one call, the output says which call the phase figures belong to. - **Quiet reads:** no late background change can break them. The look at the repository has finished once the tasks are there, and the test never starts the feed's timer. - Every assertion is kept, and `FolderTaskFeed` is unchanged.  **The second failure, outside what was asked** - A NuGet security warning (`NU1903`, [GHSA-rqwp-67g9-2w53](https://github.com/advisories/GHSA-rqwp-67g9-2w53)) now fails any fresh restore. It is for `Microsoft.Extensions.Validation` 10.0.13, which `bunit` brings into `Salon.UI.Tests`. - I added a direct package reference in `Salon.UI.Tests.csproj` that holds it at **10.0.16**. This is the new reference `AGENTS.md` asks me to explain: without it nothing builds. - 10.0.14 and 10.0.15 are flagged too. I couldn't read the advisory page, so I know 10.0.16 is clear only because the restore accepts it. - `main` and other branches are likely to fail the same way until they get this pin. It might sit better in `Directory.Packages.props`, which I may not write to.  I did not run the whole `process` tier, only `PageTimingTests` from it. | 83755 | c530fd25 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - tests/Salon.Host.Tests/PageTimingTests.cs:44-55: the test now calls Refresh again until the feed holds all the tasks and the plan. It uses HeldTask.WaitFor, the shared helper with a 60-second deadline, and the comment matches the one the other host tests use. I checked this against FolderTaskFeed: Seek sets `_looked` and the tasks under the same lock, and RepositoryPlans.Refresh runs inside Refresh itself, not in the background. So once the snapshot holds the tasks, the look has already been used up, and the 10 quiet `Assert.False(feed.Refresh())` reads cannot be upset by a late seek or a late plan read. Every assertion is kept, and SeekPatience and the feed's behaviour are unchanged. - The output line stays true. The time of the first read still runs from the first Refresh call until the tasks are there, because the wait happens inside the timed action. Where more than one call was needed, the phases line now says which call its phases belong to. - PageTimingTests (process tier) passes when run alone with the `test` tool's selection (1 passed, 7 s). I could not show it failing before the change on a slow open: I may not change files. - tests/Salon.UI.Tests/Salon.UI.Tests.csproj: outside the requested scope, the author pinned Microsoft.Extensions.Validation to 10.0.16 with VersionOverride, citing GHSA-rqwp-67g9-2w53. I could not see the author's reason. The likely one is NuGet's vulnerability audit, which treats warnings as errors and would have broken `build`. If so, the pin was needed for the check to pass, and the csproj comment says why as AGENTS.md asks. I don't count it as a fault. If the plan's owner wants every version in Directory.Packages.props, the pin could move there instead. | 84536 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,805 tests passed

## Tool calls

- implement attempt 1: `test` 5, `build` 6
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- tests/Salon.Host.Tests/PageTimingTests.cs:44-55: the test now calls Refresh again until the feed holds all the tasks and the plan. It uses HeldTask.WaitFor, the shared helper with a 60-second deadline, and the comment matches the one the other host tests use. I checked this against FolderTaskFeed: Seek sets `_looked` and the tasks under the same lock, and RepositoryPlans.Refresh runs inside Refresh itself, not in the background. So once the snapshot holds the tasks, the look has already been used up, and the 10 quiet `Assert.False(feed.Refresh())` reads cannot be upset by a late seek or a late plan read. Every assertion is kept, and SeekPatience and the feed's behaviour are unchanged. - The output line stays true. The time of the first read still runs from the first Refresh call until the tasks are there, because the wait happens inside the timed action. Where more than one call was needed, the phases line now says which call its phases belong to. - PageTimingTests (process tier) passes when run alone with the `test` tool's selection (1 passed, 7 s). I could not show it failing before the change on a slow open: I may not change files. - tests/Salon.UI.Tests/Salon.UI.Tests.csproj: outside the requested scope, the author pinned Microsoft.Extensions.Validation to 10.0.16 with VersionOverride, citing GHSA-rqwp-67g9-2w53. I could not see the author's reason. The likely one is NuGet's vulnerability audit, which treats warnings as errors and would have broken `build`. If so, the pin was needed for the check to pass, and the csproj comment says why as AGENTS.md asks. I don't count it as a fault. If the plan's owner wants every version in Directory.Packages.props, the pin could move there instead."

Said by agents, in their own words:

- implement attempt 1:
  > A new NuGet advisory (NU1903, Microsoft.Extensions.Validation 10.0.13 via bunit) failed build and test in a fresh worktree, in code the task did not touch. fetch was denied, so finding the patched version took trial builds. Every other branch will hit this until main pins 10.0.16.

## Files reported changed

- `tests/Salon.Host.Tests/PageTimingTests.cs`
- `tests/Salon.UI.Tests/Salon.UI.Tests.csproj`
