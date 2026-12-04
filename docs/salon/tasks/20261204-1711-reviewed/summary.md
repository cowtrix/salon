---
task: 20261204-1711-reviewed
address: SAL-TK-180
workflow: reviewed
stopped: reviewed
started: 2026-12-04T06:11:31Z
ended: 2026-12-04T06:27:53Z
branch: sal/tk-180
base: 6273d28dffa35b58eabde8b18400bee056a24044
tokens: 86306
budget: 0
---

# Task 20261204-1711-reviewed

## Task

> Mend the branch of plan SAL-PL-16, sal/pl-16: its check `process` fails at 6273d28dffa3. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> The first errors it found:
>
> Salon.Host.Tests.FolderTaskFeedArchiveTests.A_list_of_archived_tasks_that_cannot_be_read_at_the_first_look_archives_nothing_and_does_not_stop_the_feed: Assert.Equal() Failure: Collections differ
>
> What the check said, its end:
>
> NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> [xUnit.net 00:02:33.91]     Salon.Host.Tests.FolderTaskFeedArchiveTests.A_list_of_archived_tasks_that_cannot_be_read_at_the_first_look_archives_nothing_and_does_not_stop_the_feed [FAIL]
>   Failed Salon.Host.Tests.FolderTaskFeedArchiveTests.A_list_of_archived_tasks_that_cannot_be_read_at_the_first_look_archives_nothing_and_does_not_stop_the_feed [2 m 33 s]
>   Error Message:
>    Assert.Equal() Failure: Collections differ
>                                                  ↓ (pos 0)
> Expected: <generated>                           ["a-run"]
> Actual:   IListSelectIterator<TaskView, string> []
>   Stack Trace:
>      at Salon.Host.Tests.FolderTaskFeedArchiveTests.A_list_of_archived_tasks_that_cannot_be_read_at_the_first_look_archives_nothing_and_does_not_stop_the_feed() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-16\plan-fcd060d8\tests\Salon.Host.Tests\ArchiveHostTests.cs:line 244
> --- End of stack trace from previous location ---
>
> Failed!  - Failed:     1, Passed:   346, Skipped:     0, Total:   347, Duration: 31 m 21 s - Salon.Host.Tests.dll (net10.0)
>   Salon.Providers.ClaudeCode.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-16\plan-fcd060d8\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-16\plan-fcd060d8\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    30, Skipped:     0, Total:    30, Duration: 10 s - Salon.Providers.ClaudeCode.Tests.dll (net10.0)
>   Salon.Tools.Mcp.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-16\plan-fcd060d8\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-16\plan-fcd060d8\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
>
> Passed!  - Failed:     0, Passed:    25, Skipped:     0, Total:    25, Duration: 6 s - Salon.Tools.Mcp.Tests.dll (net10.0)
>   Salon.UI.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-16\plan-fcd060d8\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-16\plan-fcd060d8\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> No test matches the given testcase filter `Tier=process` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-16\plan-fcd060d8\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
>
>
>
> From the plan's owner:
>
> The landing check `process` failed on one test: Salon.Host.Tests.FolderTaskFeedArchiveTests.A_list_of_archived_tasks_that_cannot_be_read_at_the_first_look_archives_nothing_and_does_not_stop_the_feed (tests/Salon.Host.Tests/ArchiveHostTests.cs, about line 234), "Collections differ".
>
> A likely cause, from reading and not from a run: the test calls `feed.Refresh()` once and expects the task to be shown, but the feed looks for a repository only with a few seconds' patience (`FolderTaskFeed.SeekPatience`, src/Salon.Host/FolderTaskFeed.cs), which a loaded machine can outlast. A helper in the same file (`Fresh`, about line 270) says so in a comment and refreshes until the tasks appear, within a minute. Confirm this against the code and the failure before changing anything; if the cause is another, find it. If the product is wrong (say a list of archived tasks that cannot be read is treated differently from what the test says), fix that.
>
> If it is the test's single look, make it wait for the condition with a bound, keeping what it claims: the task is shown, nothing is archived, there is no problem, and the unreadable list was there at the feed's first look. Look for other tests in that file that rest on one `Refresh` in the same way and treat them alike. Do not skip, remove or re-tier a test, or weaken an assertion. Only src/** and tests/** may be written.
>
> Run FolderTaskFeedArchiveTests by name with `test`, more than once, since the check `test` does not run the process tier. Say in your last message what the cause was, whether you showed it or infer it, and what you ran.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I fixed the failing test. **One thing needs action before this merges:** I left an empty file, `tests/Salon.Host.Tests/TempSlowSeekTests.cs`, and it should be deleted. I created it for a temporary reproduction, and none of my tools can delete a file, so I could only empty it. It holds no code or tests, but it doesn't belong in the branch. If the next step can't delete it either, whoever can should.  ## Cause The test looked at the feed only once. On its first look, `Refresh()` waits at most `SeekPatience` (5 s) for the repository to be found. Finding it opens the repository through git on a pool thread. If that takes longer, the feed shows no tasks yet and picks them up on a later look.  - **Shown:** a temporary test with an unreadable archive list and a repository lookup delayed by 8 s failed after one `Refresh()` with the same "Collections differ" message: expected `["a-run"]`, got nothing. - **Inferred:** that a loaded machine caused the delay in the failed check. I didn't observe that run; its one test took 2 m 33 s, which fits heavy load. - **Product:** from reading the code, I found nothing wrong with how it treats an unreadable list. The error is caught and logged, nothing is archived and no problem is set.  ## Change All in `tests/Salon.Host.Tests/ArchiveHostTests.cs`; no product code changed.  - I added a helper, `LookFor(feed, n)`, which refreshes until the feed has `n` tasks, listed or archived. It fails with a timeout after a minute, using the existing `HeldTask.WaitFor`. - The failing test now uses it. The unreadable list is still there at the first look, and its three assertions are unchanged. - I applied it to the other tests in the file that relied on one first look: those in `FolderTaskFeedArchiveTests`, and the running-task test in `FreshArchiveCommandTests`. The first test still asserts that its first `Refresh()` returns true. - `Fresh` had its own copy of this loop and now uses the helper. If the tasks never appear, it now fails with a timeout instead of carrying on.  No test was skipped, removed or moved to another tier, and no assertion was weakened.  ## What I ran - The temporary reproduction, once, before the fix: it failed as described. - `FolderTaskFeedArchiveTests` and `FreshArchiveCommandTests` together, twice after the fix: 14 of 14 passed both times. This was after I emptied the temporary file.  I didn't run the whole process tier, and passing runs can't prove the failure won't recur under heavier load. I didn't check the other `Salon.Host.Tests` files for the same single-look pattern, since the task covered only this one. | 60399 | 9bef3101 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The fix is right. Each test in `FolderTaskFeedArchiveTests` used to look at the feed with a single `Refresh()`, and one refresh waits for a repository only as long as `FolderTaskFeed.SeekPatience` (5 seconds, `src/Salon.Host/FolderTaskFeed.cs:19`). A busy machine can take longer than that, and the feed then shows no tasks. That matches the failure, where the expected `["a-run"]` came back as `[]`. I am inferring this cause from the code and the failure; I did not reproduce the slow lookup. The same remedy is already used in `DeskWakeTests`, `DeskGateWakeTests`, `MachineTests` and `FolderTests`. - `ArchiveHostContext.LookFor` (`tests/Salon.Host.Tests/ArchiveHostTests.cs:80`) refreshes until the shown and archived tasks together reach the expected count. It gives up after 60 seconds, through `HeldTask.WaitFor`. Every test in the file that relied on one `Refresh` now uses it, and so does the `held` test in `FreshArchiveCommandTests`. `Fresh` now uses it in place of its own loop, which used to time out without failing and now throws. - Every assertion is unchanged and no test was skipped or moved to another tier. In the failing test, the garbage list is written before the feed is built, so it is there at the feed's first look. The checks that the task is shown, nothing is archived and `Problem` is null all still stand. The count-based wait is also correct for the path-case test on both Windows and other systems. - Not fixed: a stray empty file, `tests/Salon.Host.Tests/TempSlowSeekTests.cs`, is added by the change. It does no harm to the build, but it falls outside 'nothing more' and should be deleted. The author probably used it to probe the cause and could only empty it, since no tool here deletes files. I am passing the change anyway, because another attempt could not delete it either. The plan's owner, or a person, should remove it. - What I ran: `test` with `FolderTaskFeedArchiveTests` and `FreshArchiveCommandTests`, once. All 14 passed in 2 minutes 11 seconds. I did not run them repeatedly or on a loaded machine. | 25907 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,666 tests passed

## Tool calls

- implement attempt 1: `test` 3
- review attempt 1: `test` 1

## Files reported changed

- `tests/Salon.Host.Tests/ArchiveHostTests.cs`
- `tests/Salon.Host.Tests/TempSlowSeekTests.cs`
