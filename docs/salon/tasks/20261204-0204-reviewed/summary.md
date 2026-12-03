---
task: 20261204-0204-reviewed
address: SAL-TK-150
workflow: reviewed
stopped: reviewed
started: 2026-12-03T15:04:43Z
ended: 2026-12-03T15:21:01Z
branch: sal/tk-150
base: 54d94036bb6d56dc2ad6979f5e982a920c1f1f63
tokens: 52074
budget: 0
---

# Task 20261204-0204-reviewed

## Task

> Mend the branch of plan SAL-PL-9, sal/pl-9: its check `process` fails at 54d94036bb6d. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> What the check said, its end:
>
> st.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> [xUnit.net 00:00:10.54]     Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are [FAIL]
>   Failed Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are [455 ms]
>   Error Message:
>    Assert.Contains() Failure: Sub-string not found
> String:    "There is no scene 'no-such-scene'. The sc"···
> Not found: "There is no scene 'no-such-scene'. The sc"···
>   Stack Trace:
>      at Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-9\plan-c1411ab9\tests\Salon.Host.Tests\ServeTests.cs:line 110
>    at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
>    at System.Reflection.RuntimeMethodInfo.Invoke(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
>
> Failed!  - Failed:     1, Passed:   341, Skipped:     0, Total:   342, Duration: 9 m 58 s - Salon.Host.Tests.dll (net10.0)
>   Salon.Providers.ClaudeCode.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-9\plan-c1411ab9\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-9\plan-c1411ab9\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    30, Skipped:     0, Total:    30, Duration: 7 s - Salon.Providers.ClaudeCode.Tests.dll (net10.0)
>   Salon.Tools.Mcp.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-9\plan-c1411ab9\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-9\plan-c1411ab9\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    24, Skipped:     0, Total:    24, Duration: 5 s - Salon.Tools.Mcp.Tests.dll (net10.0)
>   Salon.UI.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-9\plan-c1411ab9\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-9\plan-c1411ab9\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> No test matches the given testcase filter `Tier=process` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-9\plan-c1411ab9\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
>
>
>
> From the plan's owner:
>
> The landing check `process` (`dotnet test -m:1 --filter "Tier=process"`) failed on the plan's branch at 54d94036bb6d. Find the failing test or tests and mend the cause.
>
> The output salon kept is only the end of the run and does not name the failure. It shows `Salon.Providers.ClaudeCode.Tests` (30) and `Salon.Tools.Mcp.Tests` (24) passing, and `Salon.UI.Tests` having no test of this tier, so look in the projects that ran before those. The run did not show a timeout message at its end.
>
> The ordinary `test` check leaves out `Tier=process` tests, so a change merged by this plan's tasks may have broken one unnoticed. Run process-tier test classes with the `test` tool and `select`, a few at a time, as the whole tier may be too long for one call. Start with those that cover what this plan changed: the machine feed read from the data folder and the pages served by the host and `serve --mock` (`src/Salon.Host`, `src/Salon.Mock`); checks on a plan's branch, their new begin events in the plan's log, kept errors, landings, rechecks and what the owner is told (`src/Salon.Engine`: PlanBranches, Driver, PlanRechecks, PlanScheduler, OwnerNews; `src/Salon.Cli` plan commands); and an approved gate now drawn as running (`src/Salon.Core/PlanView.cs`). Then go through the other process classes in Salon.Engine.Tests, Salon.Host.Tests, Salon.Cli.Tests and the rest.
>
> Mend the code where it is wrong; change a test only where it expects behaviour this plan's approved steps changed on purpose (see docs/salon/plans/SAL-PL-9-page-observations.md). Do not skip, retier or weaken a test to make the check pass. If every process test you can run passes and nothing in the code explains the failure, say so plainly, naming what you ran and anything that looked flaky or slow, and make no change for the sake of one.
>
> Done when: the failing test passes when selected, and build and tests pass. Write only within src/** and tests/**.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I fixed the failing `process` test with a one-line change in `tests/Salon.Host.Tests/ServeTests.cs:110`.  **Cause:** this plan added two scenes, `half-held` and `fully-held`, to `src/Salon.Mock/Scenes.cs`. They fit step a's "A scene of `serve --mock` shows each colour". `A_scene_that_is_not_one_is_named_with_the_scenes_there_are` still expected the old list. `MockTests` already had the new one. The code is right, so I added the two names to the test's expected message, in the order the scenes are listed.  **Verified:** - `build` passes. - `ServeCommandTests`, which holds the failing test, passes along with `MockTests`. - I also ran batches of plan, queue, git, command-line, Desk and other process-tier classes selected by name, because the output the plan's owner saw was cut off. Every selected test passed.  **Not verified:** - I did not run the whole `process` tier in one go, or every class in it. For example, `CommandRunsTests`, `ConversationHostChecksTests`, `ResourceQueueTests`' neighbours outside my selections and most Host process classes beyond those matched were not all selected again. - The part of the check's output given in this task shows the Host project with 341 passed and this one test failing. The output for projects that ran before it was cut off, and I saw no other failure in what I ran. - I did not run the first-tier suite; salon's `check` step does that. | 40543 | b738c6ac |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change edits only one expected string, in tests/Salon.Host.Tests/ServeTests.cs:110. It adds the scenes `half-held` and `fully-held` after `queue`, in the order `Scenes.Known` lists them (src/Salon.Mock/Scenes.cs:108-123). - Changing the test rather than the code is justified. Step a of the plan (SAL-PL-9-page-observations.md: "A scene of `serve --mock` shows each colour") added those scenes on purpose, so the old list was out of date. - I ran the failing test, A_scene_that_is_not_one_is_named_with_the_scenes_there_are, on its own and it passed. The build and the first-tier tests passed in the checks. I did not run the rest of the process tier. | 11531 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,522 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 5, 1 refused
- review attempt 1: `test` 1

## Files reported changed

- `tests/Salon.Host.Tests/ServeTests.cs`
