---
task: 20261203-0237-reviewed
address: SAL-TK-115
workflow: reviewed
stopped: escalated
started: 2026-12-02T15:37:51Z
ended: 2026-12-02T23:25:29Z
branch: sal/tk-115
base: a4215f2eb2b5b14dab5c4f2688207777d0d44650
tokens: 64129
budget: 0
---

# Task 20261203-0237-reviewed

## Task

> Mend the branch of plan SAL-PL-7, sal/pl-7: its check `process` fails at a4215f2eb2b5. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> What the check said, its end:
>
> ourceControl.Git -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.SourceControl.Git\bin\Debug\net10.0\Salon.SourceControl.Git.dll
>   Salon.Core.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:   119, Skipped:     0, Total:   119, Duration: 1 m 42 s - Salon.Core.Tests.dll (net10.0)
>   Salon.Providers.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.Providers.Abstractions\bin\Debug\net10.0\Salon.Providers.Abstractions.dll
>   Salon.Engine -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.Engine\bin\Debug\net10.0\Salon.Engine.dll
>   Salon.Providers.Fake -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.Providers.Fake\bin\Debug\net10.0\Salon.Providers.Fake.dll
>   Salon.UI -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.UI\bin\Debug\net10.0\Salon.UI.dll
>   Salon.Host -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.Host\bin\Debug\net10.0\Salon.Host.dll
>   Salon.Mock -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.Mock\bin\Debug\net10.0\Salon.Mock.dll
>   Salon.Tools.Mcp -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.Tools.Mcp\bin\Debug\net10.0\Salon.Tools.Mcp.dll
>   Salon.Providers.ClaudeCode -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.Providers.ClaudeCode\bin\Debug\net10.0\Salon.Providers.ClaudeCode.dll
>   Salon.Cli -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\src\Salon.Cli\bin\Debug\net10.0\salon.dll
>   StubClaude -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\tests\StubClaude\bin\Debug\net10.0\stub-claude.dll
>   QueueProbe -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\tests\QueueProbe\bin\Debug\net10.0\queue-probe.dll
>   Salon.Engine.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\tests\Salon.Engine.Tests\bin\Debug\net10.0\Salon.Engine.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-7\plan-76666936\tests\Salon.Engine.Tests\bin\Debug\net10.0\Salon.Engine.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> [The check was stopped after 60 minutes.]
>
> From the plan's owner:
>
> The landing check `process` (`dotnet test -m:1 --filter "Tier=process"`, see `docs/salon/salon.json`) failed on the plan's branch: salon stopped it after 60 minutes. Its output ends in the `Salon.Engine.Tests` run ("A total of 1 test files matched the specified pattern") with no result and no failed test named, so it is not known whether a test hangs, the tier has grown too slow, or the machine was loaded. Earlier records put this tier at about 8 to 12 minutes, and 37 minutes at one large plan's gate, so 60 is far out.
>
> Find the cause. Start with what this plan changed (steps a-d of `docs/salon/plans/SAL-PL-7-planner-follow-ups.md`; compare the plan's branch with where it left the repository's branch): task events are now stamped with the driver's `GetLocalNow()` and not `GetUtcNow()` (`src/Salon.Engine/Driver.cs`); a planning task can rewrite a plan (`--rewrites`, `PlanTasks.ForRewriting`, `PlanRewritingTests.cs`, a changed plan check); the view shows a task with an open question as waiting while its step runs. Look for process-tier tests in `Salon.Engine.Tests` that wait or poll with no time limit, test `TimeProvider`s that override only some members, and anything that can block on a child process, a lock or the resource queue.
>
> Run the process tier in parts, by test class with the `test` tool's selection (a single call may be stopped after about 11 minutes, so keep selections small), beginning with the classes nearest the changes. Say in your result which classes you ran, how long they took, which hang or are unusually slow, and what you could not run.
>
> If a defect in `src/**` or `tests/**` causes a hang or a large slowdown, fix it, with a test that would catch it. Do not remove tests, move them out of the process tier, weaken assertions or add skips to make the time fit. The check's time limit is configured outside where this plan may write: do not change it. If you find no cause in the code, say so plainly with what you measured, and do not invent a change.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: claude was stopped after 30 minutes without finishing. | 0 |  |
| implement | 2 | claude-sonnet-5-5 | failed: No cause of the 60-minute `process` check found in this step's time, so no files changed. This does not show the check will now pass, or that the plan's code is clear.  Ran (process tier, Salon.Engine.Tests), both passed: LimitDrivingTests, 14 tests, 33 s (call 55 s); CheckQueueTests, 16 tests, 43 s (call 49 s). No earlier per-class times to compare.  Read, no hang found: - Step d: the queued-start wait (Driver.cs ~956) and a search for `.At` arithmetic in src: DateTimeOffset subtraction is unaffected by offset. Test TimeProviders seen override GetUtcNow, which GetLocalNow builds on. - Step c: PlanTasks.ForRewriting/ForBuilding loop once over tasks, no wait or lock. PlanRewritingTests is not process tier. Plan check and Driver rewrite start not read. - Steps a, b: changed files not read. No full diff (no shell).  Seen, not shown to be the cause: CheckQueueTests.cs:235 polls in `while (true)` with no limit, so would hang unnamed if the task failed before asking the queue (passed here). Some helpers call WaitForExit() with no timeout (TestRepo.cs:115, ResourceQueueTests.cs:90, :127).  Untried: all other process classes, including those in DeskRoomTests (changed by c; its author reported DeskProposalTests passing), HardeningGitTests, ResourceQueueTests, MergeSafetyGitTests, GitSourceControlTests; other projects. Machine load is possible but unproven: a SAL-TK-114 test call timed out at 660 s, and its review later passed the selected classes.  Needed: run the whole tier without these limits, on an idle machine, on the plan's branch: dotnet test -m:1 --filter "Tier=process" --blame-hang --blame-hang-timeout 5m --logger "console;verbosity=normal" It should name a hanging test or give per-test times. If it finishes in the usual time, rerun the plan's check; else start a mend from the test named. | 64129 |  |

## Tool calls

- implement attempt 1: `test` 9
- implement attempt 2: `test` 2, 2 refused

## Escalations

- implement: No loop to retry
- implement: Cannot be done as asked: No cause of the 60-minute `process` check found in this step's time, so no files changed. This does not show the check will now pass, or that the plan's code is clear.

Ran (process tier, Salon.Engine.Tests), both passed: LimitDrivingTests, 14 tests, 33 s (call 55 s); CheckQueueTests, 16 tests, 43 s (call 49 s). No earlier per-class times to compare.

Read, no hang found:
- Step d: the queued-start wait (Driver.cs ~956) and a search for `.At` arithmetic in src: DateTimeOffset subtraction is unaffected by offset. Test TimeProviders seen override GetUtcNow, which GetLocalNow builds on.
- Step c: PlanTasks.ForRewriting/ForBuilding loop once over tasks, no wait or lock. PlanRewritingTests is not process tier. Plan check and Driver rewrite start not read.
- Steps a, b: changed files not read. No full diff (no shell).

Seen, not shown to be the cause: CheckQueueTests.cs:235 polls in `while (true)` with no limit, so would hang unnamed if the task failed before asking the queue (passed here). Some helpers call WaitForExit() with no timeout (TestRepo.cs:115, ResourceQueueTests.cs:90, :127).

Untried: all other process classes, including those in DeskRoomTests (changed by c; its author reported DeskProposalTests passing), HardeningGitTests, ResourceQueueTests, MergeSafetyGitTests, GitSourceControlTests; other projects. Machine load is possible but unproven: a SAL-TK-114 test call timed out at 660 s, and its review later passed the selected classes.

Needed: run the whole tier without these limits, on an idle machine, on the plan's branch:
dotnet test -m:1 --filter "Tier=process" --blame-hang --blame-hang-timeout 5m --logger "console;verbosity=normal"
It should name a hanging test or give per-test times. If it finishes in the usual time, rerun the plan's check; else start a mend from the test named.

## What the human did

- after implement escalated, had implement run again: The last attempt was stopped after 30 minutes with nothing finished and no files changed. A step has that limit, and `test` calls may be stopped after about 11 minutes, so do not try to run the whole process tier, and plan to end well inside 30 minutes. Read first: compare what this plan changed in `src/**` and `tests/**` and look for what could hang (unbounded waits or polls, locks held across a step, child processes, test time providers). Then make at most one or two small `test` selections: a single process-tier class, or a few methods, nearest the most likely cause. Do not start a call you cannot afford to lose. If you find a defect, fix it and add its test early, so the work is kept. If you have not found one by about 20 minutes, end then: change nothing you cannot justify, and report which classes you ran and their times, which call did not return, what you read and ruled out, and what remains untried. That report is useful even with no fix.
- declined the task: Cause found: process-tier tests used the machine's data folder and waited in its queue behind the landing check; fixed on main in 2bf1a26
