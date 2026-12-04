---
task: 20261205-0130-reviewed
address: SAL-TK-201
workflow: reviewed
stopped: reviewed
started: 2026-12-04T14:30:30Z
ended: 2026-12-04T14:35:19Z
branch: sal/tk-201
base: f122ab4c4fd414c8c544f251664a079d3e6ba65c
tokens: 44422
by-model: claude-opus-5-5=13283, claude-sonnet-5-5=17856
budget: 0
---

# Task 20261205-0130-reviewed

## Task

> Mend the branch of plan SAL-PL-15, sal/pl-15: its check `process` fails at f122ab4c4fd4. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> What its output said:
>
> ~~~
> The run failed (dotnet-test).
>
> Projects:
> - Salon.Core.Tests.dll (net10.0): 138 passed, 0 failed, 0 skipped, 2m 48s
> - Salon.Engine.Tests.dll (net10.0): 793 passed, 0 failed, 0 skipped, 5m 18s
> - Salon.Host.Tests.dll (net10.0): 348 passed, 1 failed, 0 skipped, 6m 28s
> - Salon.Providers.ClaudeCode.Tests.dll (net10.0): 30 passed, 0 failed, 0 skipped, 7s
> - Salon.Tools.Mcp.Tests.dll (net10.0): 27 passed, 0 failed, 0 skipped, 4s
>
> Failed tests:
> - Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are
>     Assert.Contains() Failure: Sub-string not found
>     String:    "There is no scene 'no-such-scene'. The sc"···
>     Not found: "There is no scene 'no-such-scene'. The sc"···
>     at Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Host.Tests\ServeTests.cs:110
> ~~~
>
> The first run printed:
>
> ~~~
>   Determining projects to restore...
>   All projects are up-to-date for restore.
>   Salon.Core -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.Core\bin\Debug\net10.0\Salon.Core.dll
>   Salon.SourceControl.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.SourceControl.Abstractions\bin\Debug\net10.0\Salon.SourceControl.Abstractions.dll
>   Salon.SourceControl.Simulated -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.SourceControl.Simulated\bin\Debug\net10.0\Salon.SourceControl.Simulated.dll
>   Salon.SourceControl.Git -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.SourceControl.Git\bin\Debug\net10.0\Salon.SourceControl.Git.dll
>   Salon.Core.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Core.Tests\bin\Debug\net10.
> [the middle of the output is removed here]
> der binder, Object[] parameters, CultureInfo culture)
>
> Failed!  - Failed:     1, Passed:   348, Skipped:     0, Total:   349, Duration: 6 m 28 s - Salon.Host.Tests.dll (net10.0)
>   Salon.Providers.ClaudeCode.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    30, Skipped:     0, Total:    30, Duration: 7 s - Salon.Providers.ClaudeCode.Tests.dll (net10.0)
>   Salon.Tools.Mcp.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    27, Skipped:     0, Total:    27, Duration: 4 s - Salon.Tools.Mcp.Tests.dll (net10.0)
>   Salon.UI.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> No test matches the given testcase filter `Tier=process` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> ~~~
>
> The second run, of Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are alone, printed:
>
> ~~~
>   Determining projects to restore...
>   All projects are up-to-date for restore.
>   Salon.Core -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.Core\bin\Debug\net10.0\Salon.Core.dll
>   Salon.UI -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.UI\bin\Debug\net10.0\Salon.UI.dll
>   Salon.SourceControl.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.SourceControl.Abstractions\bin\Debug\net10.0\Salon.SourceControl.Abstractions.dll
>   Salon.Providers.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.Providers.Abstractions\bin\Debug\net10.0\Salon.Providers.Abstractions.dll
>   Salon.SourceControl.Git -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\src\Salon.SourceControl.Git\bin\Debug\net10.0\Salon.SourceControl.Git.dll
>   Sal
> [the middle of the output is removed here]
> ne.Tests.dll
>   Salon.Host.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Engine.Tests\bin\Debug\net10.0\Salon.Engine.Tests.dll (.NETCoreApp,Version=v10.0)
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> A total of 1 test files matched the specified pattern.
> [xUnit.net 00:00:00.25]     Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are [FAIL]
> No test matches the given testcase filter `FullyQualifiedName~Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Engine.Tests\bin\Debug\net10.0\Salon.Engine.Tests.dll
>
>   Failed Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are [94 ms]
>   Error Message:
>    Assert.Contains() Failure: Sub-string not found
> String:    "There is no scene 'no-such-scene'. The sc"···
> Not found: "There is no scene 'no-such-scene'. The sc"···
>   Stack Trace:
>      at Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-15\plan-c496d3b2\tests\Salon.Host.Tests\ServeTests.cs:line 110
>    at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
>    at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)
>
> Failed!  - Failed:     1, Passed:     0, Skipped:     0, Total:     1, Duration: 103 ms - Salon.Host.Tests.dll (net10.0)
> ~~~
>
> From the plan's owner:
>
> The `process` check fails on the plan's branch in one test: `Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are` (`tests/Salon.Host.Tests/ServeTests.cs`, about line 110). It expects the whole list of mock scenes in order. Step f of plan SAL-PL-15 added a scene, `friction`, to `src/Salon.Mock/Scenes.cs` (see `Scenes.All`), and the test's expected sentence was not updated.
>
> Mend the test so that its expected list is the scenes there are, in the order of `Scenes.All`; compare the whole list, in case more than that one differs. Keep the test as strict as it is, and keep the new scene. Change nothing else.
>
> This test is in the `process` tier, which the ordinary test run leaves out: run it by name (select `A_scene_that_is_not_one_is_named_with_the_scenes_there_are`) and see that it passes. If it still fails, find out why before changing anything more. Build and tests pass.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I mended the one failing test, and I'm now writing up the result.  I added `friction` to the end of the expected scene list in `tests/Salon.Host.Tests/ServeTests.cs`. I compared the list with `Scenes.All`, and that was the only difference. The build passes, and so does `A_scene_that_is_not_one_is_named_with_the_scenes_there_are`, run by name. I didn't run the rest of the test suite, including the other `process` tests. The new scene and everything else are unchanged. | 17856 | 04ac2a69 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The fix is correct. The change touches one line, in `tests/Salon.Host.Tests/ServeTests.cs:110`: it adds `friction` to the end of the expected scene list and changes nothing else. - The expected list now matches `Scenes.All` in `src/Salon.Mock/Scenes.cs:121-138`. All 18 scene names are there, in the same order. - The test is as strict as before: it still checks the whole sentence. The `friction` scene is kept. - I ran `A_scene_that_is_not_one_is_named_with_the_scenes_there_are` by name and it passed. I did not run the rest of the `process` tier. | 26566 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,063 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1
- review attempt 1: `test` 1

## Files reported changed

- `tests/Salon.Host.Tests/ServeTests.cs`
