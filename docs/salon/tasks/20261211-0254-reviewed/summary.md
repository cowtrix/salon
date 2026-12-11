---
task: 20261211-0254-reviewed
address: SAL-TK-289
workflow: reviewed
stopped: reviewed
started: 2026-12-10T15:54:05Z
ended: 2026-12-10T16:37:15Z
branch: sal/tk-289
base: 417e91b1b5fedd0e42c76f59d20b41c9390ecffa
tokens: 77508
by-model: claude-opus-5-5=23264, claude-sonnet-5-5=30980
budget: 0
---

# Task 20261211-0254-reviewed

## Task

> Mend the branch of plan SAL-PL-26, sal/pl-26: its check `process` fails at 417e91b1b5fe. Your worktree is that branch as it stands. Change what makes the check fail, and nothing more.
>
> What its output said:
>
> ~~~
> The run failed (dotnet-test).
>
> Projects:
> - Salon.Core.Tests.dll (net10.0): 139 passed, 0 failed, 0 skipped, 10m 42s
> - Salon.Engine.Tests.dll (net10.0): 831 passed, 4 failed, 0 skipped, 44m 25s
> - Salon.Eval.Tests.dll (net10.0): 6 passed, 0 failed, 0 skipped, 1m 24s
> - Salon.Host.Tests.dll (net10.0): 365 passed, 4 failed, 0 skipped, 40m 33s
> - Salon.Providers.ClaudeCode.Tests.dll (net10.0): 30 passed, 0 failed, 0 skipped, 9s
> - Salon.Tools.Mcp.Tests.dll (net10.0): 27 passed, 0 failed, 0 skipped, 6s
>
> Failed tests:
> - Salon.Engine.Tests.CatalogueTests.Mints_at_once_with_one_instance_and_with_a_number_in_use_still_never_repeat
>     Salon.Engine.CatalogueException : Another salon is giving out an address from C:\Users\seand\AppData\Local\Temp\salon-tests\cat-e16302bec0a8\docs\salon\catalogue.json. Try again.
>     at Salon.Engine.Catalogue.Hold(String kept) in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.Engine\Catalogue.cs:299
> - Salon.Engine.Tests.CatalogueTests.A_hundred_mints_of_mixed_kinds_at_once_give_distinct_addresses_and_no_gap_within_a_kind
>     Salon.Engine.CatalogueException : Another salon is giving out an address from C:\Users\seand\AppData\Local\Temp\salon-tests\cat-b2dc100e97bb\docs\salon\catalogue.json. Try again.
>     at Salon.Engine.Catalogue.Hold(String kept) in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.Engine\Catalogue.cs:299
> - Salon.Engine.Tests.CheckQueueTests.A_second_check_waits_for_the_first_to_release
>     System.TimeoutException : The operation has timed out.
>     at Salon.Engine.Tests.CheckQueueTests.A_second_check_waits_for_the_first_to_release() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Engine.Tests\CheckQueueTests.cs:274
> - Salon.Engine.Tests.CatalogueMarkTests.A_linked_worktree_and_the_main_checkout_share_the_mark_and_the_lock
>     Salon.Engine.CatalogueException : Another salon is giving out an address from C:\Users\seand\AppData\Local\Temp\salon-tests\linked-c574d3309314\docs\salon\catalogue.json. Try again.
>     at Salon.Engine.Catalogue.Hold(String kept) in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.Engine\Catalogue.cs:299
> - Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are
>     Assert.Contains() Failure: Sub-string not found
>     String:    "There is no scene 'no-such-scene'. The sc"···
>     Not found: "There is no scene 'no-such-scene'. The sc"···
>     at Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Host.Tests\ServeTests.cs:110
> - Salon.Host.Tests.UsageHostTests.The_server_serves_the_usage_page_with_what_a_task_spent_and_the_limit_with_a_way_to_allow_more
>     Assert.Contains() Failure: Sub-string not found
>     String:    "<!DOCTYPE html>\n<html lang="en"><head><me"···
>     Not found: "By model"
>     at Salon.Host.Tests.UsageHostTests.The_server_serves_the_usage_page_with_what_a_task_spent_and_the_limit_with_a_way_to_allow_more() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Host.Tests\UsageHostTests.cs:51
> - Salon.Host.Tests.FolderTaskFeedTests.A_task_folder_deleted_and_made_again_under_the_same_id_is_read_as_the_new_task
>     System.NullReferenceException : Object reference not set to an instance of an object.
>     at Salon.Host.Tests.FolderTaskFeedTests.A_task_folder_deleted_and_made_again_under_the_same_id_is_read_as_the_new_task() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Host.Tests\FeedTests.cs:266
> - Salon.Host.Tests.FolderTaskFeedTests.A_plan_not_approved_says_what_it_may_run_beside_as_a_running_plans_branch_moves_and_ends
>     System.InvalidOperationException : Sequence contains no matching element
>     at Salon.Host.Tests.FolderTaskFeedTests.<A_plan_not_approved_says_what_it_may_run_beside_as_a_running_plans_branch_moves_and_ends>g__Beside|29_0(<>c__DisplayClass29_0&) in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Host.Tests\FeedTests.cs:506
> ~~~
>
> What it printed:
>
> ~~~
>   Determining projects to restore...
>   All projects are up-to-date for restore.
>   Salon.Core -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.Core\bin\Debug\net10.0\Salon.Core.dll
>   Salon.SourceControl.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.SourceControl.Abstractions\bin\Debug\net10.0\Salon.SourceControl.Abstractions.dll
>   Salon.SourceControl.Simulated -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.SourceControl.Simulated\bin\Debug\net10.0\Salon.SourceControl.Simulated.dll
>   Salon.SourceControl.Git -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.SourceControl.Git\bin\Debug\net10.0\Salon.SourceControl.Git.dll
>   Salon.Core.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Core.Tests\bin\Debug\net10.0\Salon.Core.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
>
> Passed!  - Failed:     0, Passed:   139, Skipped:     0, Total:   139, Duration: 10 m 42 s - Salon.Core.Tests.dll (net10.0)
>   Salon.Providers.Abstractions -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.Providers.Abstractions\bin\Debug\net10.0\Salon.Providers.Abstractions.dll
>   Salon.Engine -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.Engine\bin\Debug\net10.0\Salon.Engine.dll
>   Salon.Providers.Fake -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\src\Salon.Providers.Fake\bi
> [the middle of the output is removed here]
> SAL-PL-26\plan-aa232749\tests\Salon.Host.Tests\FeedTests.cs:line 266
> --- End of stack trace from previous location ---
> [xUnit.net 00:06:37.74]     Salon.Host.Tests.FolderTaskFeedTests.A_plan_not_approved_says_what_it_may_run_beside_as_a_running_plans_branch_moves_and_ends [FAIL]
>   Failed Salon.Host.Tests.FolderTaskFeedTests.A_plan_not_approved_says_what_it_may_run_beside_as_a_running_plans_branch_moves_and_ends [59 s]
>   Error Message:
>    System.InvalidOperationException : Sequence contains no matching element
>   Stack Trace:
>      at System.Linq.ThrowHelper.ThrowNoMatchException()
>    at System.Linq.Enumerable.Single[TSource](IEnumerable`1 source, Func`2 predicate)
>    at Salon.Host.Tests.FolderTaskFeedTests.<A_plan_not_approved_says_what_it_may_run_beside_as_a_running_plans_branch_moves_and_ends>g__Beside|29_0(<>c__DisplayClass29_0&) in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Host.Tests\FeedTests.cs:line 506
>    at Salon.Host.Tests.FolderTaskFeedTests.A_plan_not_approved_says_what_it_may_run_beside_as_a_running_plans_branch_moves_and_ends() in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Host.Tests\FeedTests.cs:line 510
>    at System.RuntimeMethodHandle.InvokeMethod(ObjectHandleOnStack target, Void** arguments, ObjectHandleOnStack sig, BOOL isConstructor, ObjectHandleOnStack result)
>    at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
>    at System.Reflection.RuntimeMethodInfo.Invoke(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
>
> Failed!  - Failed:     4, Passed:   365, Skipped:     0, Total:   369, Duration: 40 m 33 s - Salon.Host.Tests.dll (net10.0)
>   Salon.Providers.ClaudeCode.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Providers.ClaudeCode.Tests\bin\Debug\net10.0\Salon.Providers.ClaudeCode.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
>
> Passed!  - Failed:     0, Passed:    30, Skipped:     0, Total:    30, Duration: 9 s - Salon.Providers.ClaudeCode.Tests.dll (net10.0)
>   Salon.Tools.Mcp.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.Tools.Mcp.Tests\bin\Debug\net10.0\Salon.Tools.Mcp.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
>
> Passed!  - Failed:     0, Passed:    27, Skipped:     0, Total:    27, Duration: 6 s - Salon.Tools.Mcp.Tests.dll (net10.0)
>   Salon.UI.Tests -> C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Test run for C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll (.NETCoreApp,Version=v10.0)
> A total of 1 test files matched the specified pattern.
> No test matches the given testcase filter `Tier=process` in C:\Users\seand\AppData\Local\Temp\salon\worktrees\2178545A475B\SAL-PL-26\plan-aa232749\tests\Salon.UI.Tests\bin\Debug\net10.0\Salon.UI.Tests.dll
> Data collector 'Blame' message: All tests finished running, Sequence file will not be generated.
> ~~~
>
> From the plan's owner:
>
> The landing's check `process` (the tests of the `process` tier) failed on the plan's branch at 417e91b1b5fe with 8 failures.
>
> One is certainly from the plan's work: `Salon.Host.Tests.ServeCommandTests.A_scene_that_is_not_one_is_named_with_the_scenes_there_are` (`tests/Salon.Host.Tests/ServeTests.cs`) expects the full list of scenes, and `src/Salon.Mock/Scenes.cs` now ends with a new one, `waiting-inside`, after `held-by-gate`. Bring the expected text up to date.
>
> The others look like they may be from a loaded machine, but run each and find out; fix any that fails because of the code, and do not weaken or skip a test:
> - `Salon.Engine.Tests.CatalogueTests.Mints_at_once_with_one_instance_and_with_a_number_in_use_still_never_repeat`, `...CatalogueTests.A_hundred_mints_of_mixed_kinds_at_once_give_distinct_addresses_and_no_gap_within_a_kind`, `...CatalogueMarkTests.A_linked_worktree_and_the_main_checkout_share_the_mark_and_the_lock` (all "Another salon is giving out an address");
> - `Salon.Engine.Tests.CheckQueueTests.A_second_check_waits_for_the_first_to_release` (timed out);
> - `Salon.Host.Tests.UsageHostTests.The_server_serves_the_usage_page_with_what_a_task_spent_and_the_limit_with_a_way_to_allow_more` ("By model" not on the page);
> - `Salon.Host.Tests.FolderTaskFeedTests.A_task_folder_deleted_and_made_again_under_the_same_id_is_read_as_the_new_task` (NullReferenceException) and `...A_plan_not_approved_says_what_it_may_run_beside_as_a_running_plans_branch_moves_and_ends` ("Sequence contains no matching element").
>
> Say in your report which of them failed again for you and why.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made one fix: the expected scene list in `tests/Salon.Host.Tests/ServeTests.cs:110` now ends with `waiting-inside`. It was the only one of the 8 failures that failed because of the code or tests. `docs/salon/manual/page.md` already lists that scene, so it needed no change.  **What I ran** - The build passed. - The Engine tests matched by `CatalogueTests`, `CatalogueMarkTests` and `CheckQueueTests` all passed (124 of 124). That covers all four Engine failures. - The four Host tests passed when run by name, including the fixed scene test.  **Failed again for me:** none of the other seven. I changed nothing for them, and weakened or skipped no test.  **Why they probably failed.** A loaded machine is the likely cause, but a pass on rerun does not prove it, and a rare race would look the same:  \| Failure \| What happened in the check's run \| \|---\|---\| \| The three catalogue tests \| They waited longer than the catalogue lock allows (`Catalogue.Hold`) and gave up. \| \| `A_second_check_waits_for_the_first_to_release` \| It timed out. \| \| `A_task_folder_deleted_and_made_again…` \| Judging by the failing line, the feed did not yet list the task after one refresh. \| \| `A_plan_not_approved_says_what_it_may_run_beside…` \| Likewise, the feed listed no unapproved plan after one refresh. \| \| The usage page test \| "By model" was not on the page. I did not find out why. \|  The two feed tests and the usage page test are the ones I'd watch. If they fail again on a quieter machine, they need their own investigation.  **Not verified:** I did not run the whole `process` tier, or all of `FolderTaskFeedTests`. My first run hit the 10-minute limit on a tool call just after reaching the Host tests, so I ran only the four named Host tests afterwards. | 30980 | 1ae09332 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change is a single line in `tests/Salon.Host.Tests/ServeTests.cs:110`. It adds `waiting-inside` to the end of the expected scene list. That matches `src/Salon.Mock/Scenes.cs:172`, where `waiting-inside` comes right after `held-by-gate`. Nothing else was changed, as the task asked. - I ran all eight tests that failed in the check, by name: the 4 Engine tests and the 4 Host tests. All 8 passed, in about 4 minutes in total. The serve test passes because of this fix. The Catalogue, CatalogueMark, CheckQueue, UsageHost and FolderTaskFeed tests passed with no code change, which points to a busy machine during the 40-minute landing run rather than a fault in the code. - I could not check whether any of the 7 tests that recovered on their own fail now and then under heavy load. One run on a quieter machine cannot show that. | 46528 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,846 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2
- review attempt 1: `test` 1

## Friction

- waited: 22 min in all to start or for the machine's resources
- broke off: implement attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- The change is a single line in `tests/Salon.Host.Tests/ServeTests.cs:110`. It adds `waiting-inside` to the end of the expected scene list. That matches `src/Salon.Mock/Scenes.cs:172`, where `waiting-inside` comes right after `held-by-gate`. Nothing else was changed, as the task asked. - I ran all eight tests that failed in the check, by name: the 4 Engine tests and the 4 Host tests. All 8 passed, in about 4 minutes in total. The serve test passes because of this fix. The Catalogue, CatalogueMark, CheckQueue, UsageHost and FolderTaskFeed tests passed with no code change, which points to a busy machine during the 40-minute landing run rather than a fault in the code. - I could not check whether any of the 7 tests that recovered on their own fail now and then under heavy load. One run on a quieter machine cannot show that."

Said by agents, in their own words:

- implement attempt 1:
  > In a 30-minute mend step, `build` waited over 5 minutes in the machine's queue, and one `test` call selecting six process-tier test classes hit the 10-minute cap after only the Engine project had finished, so the Host tests had to be run again by name. It cost about half the step. Running the selected projects side by side, or letting a long test call be waited on again like a queued build, would have spared it.

## Files reported changed

- `tests/Salon.Host.Tests/ServeTests.cs`
