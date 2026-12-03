---
task: 20261203-2140-reviewed
address: SAL-TK-129
workflow: reviewed
stopped: reviewed
started: 2026-12-03T10:40:32Z
ended: 2026-12-03T10:51:38Z
branch: sal/tk-129
base: c22f20b59ab093665e282b18becab243ae92596e
tokens: 49945
budget: 0
---

# Task 20261203-2140-reviewed

## Task

> Mend the branch of plan SAL-PL-8, sal/pl-8: its check `process` fails at c22f20b59ab0. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> What the check said, its end:
>
> ams() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.Engine.Tests\ToolProcessTests.cs:line 89
> --- End of stack trace from previous location ---
>
> Failed!  - Failed:     1, Passed:   610, Skipped:     0, Total:   611, Duration: 9 m 14 s - Salon.Engine.Tests.dll (net10.0)
>   Salon.Launcher -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\src\Salon.Launcher\bin\Debug\net10.0\salon-launcher.dll
>   StubSalon -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\StubSalon\bin\Debug\net10.0\stub-salon.dll
>   Salon.Host.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.Host.Tests\bin\Debug\net10.0\Salon.Host.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:   341, Skipped:     0, Total:   341, Duration: 8 m 5 s - Salon.Host.Tests.dll (net10.0)
>   Salon.Providers.ClaudeCode.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    30, Skipped:     0, Total:    30, Duration: 7 s - Salon.Providers.ClaudeCode.Tests.dll (net10.0)
>   Salon.Tools.Mcp.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    24, Skipped:     0, Total:    24, Duration: 5 s - Salon.Tools.Mcp.Tests.dll (net10.0)
>   Salon.UI.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> No test matches the given testcase filter `Tier=process` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-8\plan-c628ca7e\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
>
>
>
> From the plan's owner:
>
> The check `process` fails on the branch of plan SAL-PL-8 (`sal/pl-8`, at c22f20b59ab0), after all its steps were merged, so the landing at its gate is held. Find the failing test or tests and mend them. The owner of the plan has only seen the end of the check's output, where the Providers.ClaudeCode, Tools.Mcp and UI tests pass, and has not identified the failure; run the check's tests (those with the trait `Tier=process`) and read what fails, looking in the test projects that ran before those.
>
> What the plan built, for context (docs/salon/plans/SAL-PL-8-budget-from-steps.md): steps may be marked `small` or `large` (Plans.cs); `PlanBudget` (src/Salon.Core/PlanBudget.cs) works a plan's budget out from its steps and the repository's past tasks; `salon plan approve` and the page's Approve use `--budget`, else the document's `Budget:` line, else the worked-out total, and say the worked-out one in every case; `salon plan check` says it for a plan not approved; the planner's prompts have it size steps and write no budget; a plan's summary gives each step's size beside what its task used. The last step merged was the approval's (task SAL-TK-125), which is a likely place to look but not a confirmed cause.
>
> Where a test fails because it expects behaviour the plan deliberately changed, bring the test in line with the plan; where the code is wrong, fix the code. Do not weaken, skip or delete a test to get past it, or change what the plan's steps say is built. If the failure turns out to be unrelated to this plan or intermittent, say so plainly with the evidence.
>
> Done when: the `process` tests and the rest of the project's tests pass. Write only within `src/**` and `tests/**`. CLAUDE.md is outside that: leave it as it is.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made a fix in `src/Salon.Engine/ToolProcess.cs` for the one failure shown in the check's output. The cause is my reading of the code: I couldn't reproduce the failure, and I didn't run the whole `process` suite.  ## What failed - The only failure I could see is one test of 611 in `Salon.Engine.Tests`. The cut-off trace points to `ToolProcessTests.cs:line 89`, in `A_command_gives_its_exit_code_and_both_streams`. That line checks that the command's output contains `to-out`. The line before it had passed, so both commands ran to completion with the expected exit codes, but the first command's output was missing that text. - **It looks intermittent and unrelated to SAL-PL-8.** All 11 `ToolProcessTests` passed when run alone, before I changed anything. The failing code runs a shell command and collects its output, which is not part of the budget work the plan describes. I had no way to diff the branch to confirm that the plan never touched the file.  ## Likely cause `ToolProcess.RunShellAsync` waits only 2 seconds for output after a command exits. The reads it was using depended on shared threads (the thread pool, or the test runner's own queue). On a busy machine, such as during a 9-minute parallel run, a read can wait longer than that, and the output is silently lost. This could also happen to real tool calls and checks, not just the test.  ## The fix Each of the two output streams is now read on its own thread, so reading no longer waits for a shared one. The 2-second limit is unchanged, including for a child process that keeps the output open. No test was changed, skipped or weakened.  I added no new test. Forcing the failure would mean starving the thread pool for every test running alongside it.  ## Verification - `build` passed. - All selected tests passed in two runs, which overlap on `ToolProcessTests`:   - 140 Engine and 123 Core tests, covering tool commands, queues, reports and the git and test-tier classes.   - 76 Engine and 9 Host tests, covering checks, resource queues and stopping tasks.  ## Not verified - I didn't run the full `process` filter or the first test tier. The tools here select tests by name only, and salon's checks run after this step. - I only saw the end of the check's output. Host, ClaudeCode and Mcp passed there, UI has no `process` tests, and Engine had the single failure. I saw no result for the whole of `Salon.Core.Tests`; the Core tests I ran by name passed. - Since the failure depends on load, a passing check won't prove the cause was right. If this test fails again with this change in place, the explanation above is wrong or incomplete.  CLAUDE.md is unchanged. | 32351 | d9c077d2 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Pass. The failing check was `ToolProcessTests.A_command_gives_its_exit_code_and_both_streams` at tests/Salon.Engine.Tests/ToolProcessTests.cs:89: the output did not contain "to-out". The fix is in src/Salon.Engine/ToolProcess.cs:43 and :75-94. Before, each stream was read with `ReadAsync` and waited for only during the 2-second `Drain` after the process exited. On Windows, the process's pipes are synchronous, so each `ReadAsync` already blocked a thread-pool thread. When the pool was busy during the process-tier run, a read could still be waiting for a thread when the drain ended, so the output came back empty. Now each stream is read with a blocking `Read` on a dedicated `LongRunning` thread, so a busy pool cannot delay it. - The test was not weakened and nothing outside src/** was touched. Behaviour with a lingering child process holding the pipe is unchanged: a blocked read stays blocked until the pipe closes or the process is disposed, as the old pool-thread read did. The `IOException`/`ObjectDisposedException` catch still covers that case. - I ran the whole `ToolProcessTests` class (process tier) once and all 11 passed, including the `It_returns_when_the_command_exits_though_a_child_holds_the_output_open` test. - The failure has nothing to do with SAL-PL-8's budget work: it is a timing race in tool-process output reading. The thread-pool cause is a reasonable inference but I could not prove it, and the old code failed only sometimes, so one clean run cannot prove the fix. I did not rerun the full process tier. | 17594 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,343 tests passed

## Tool calls

- implement attempt 1: `test` 3, `build` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Engine/ToolProcess.cs`
