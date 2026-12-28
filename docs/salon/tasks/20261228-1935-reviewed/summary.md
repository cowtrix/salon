---
task: 20261228-1935-reviewed
address: SAL-TK-1089
workflow: reviewed
stopped: gate
started: 2026-12-28T08:35:30Z
ended: 2026-12-28T08:55:05Z
branch: sal/tk-1089
base: 9eebf2fce7873c8847544c9df5e34fc2b8c6636d
tokens: 592796
by-model: claude-opus-5-6=164795, claude-sonnet-5-6=263206
budget: 0
---

# Task 20261228-1935-reviewed

## Task

> Salon's tests left some 177,000 folders in the machine's temp folder. The task before this one stopped the known leaks and gave `TempFolder`, a test folder that deletes itself when disposed, a file of its own in `tests/Salon.Engine.Tests/`. This task moves the remaining test files to it and adds a test that catches a new one. The code behind this brief was read, not run, and before that earlier task merged: search again for `CreateTempSubdirectory` in `tests` first.
>
> WHAT IS WANTED
> 1. No test calls `Directory.CreateTempSubdirectory` outside the shared file. These 36 files did, besides the ones already mended:
>    - `tests/Salon.Engine.Tests/`: CheckQueueTests, CheckTimesTests, ClaimWarningsTests, EffortInRequestsTests, PageLookerTests, PausesTests, ProviderRegistrationTests, ReadingTests, Scripts/MockPageServer, SelectedClaimTests, SpecialistActivationsTests, StalledTaskTests, StoppedCheckTests, ToolProcessTests, ToolQueueTests, UnchangedPassStoreTests, ValidateCommandTests. ReadLogToolTests had a second call too, about line 202.
>    - `tests/Salon.Eval.Tests/`: Made, PersonReviewsTests.
>    - `tests/Salon.Host.Tests/`: BoardFeedTests, DeskListCost, DeskListCountsTests, EvalCommandTests, EvalTasksCommandTests, FeedCountsTests, FeedTests, PauseFeedTests, PhoneNoticeTests, PlanChangeChatTests, PlanChoiceChatTests, PlanOwnerHostTests, PlanRunnerTests, ProposalApprovalRightsTests, SpecialistAnswerTests, TaskLauncherTests, TaskQuestionChatTests.
>    Most delete their folder already, so the change is mostly mechanical. `PlanRunnerTests` (about 377-398) deletes on the last line of the test, so a failed test leaves the folder, and `PauseFeedTests` looks the same: check that every one is gone after a failed test too.
> 2. `tests/Salon.Eval.Tests/Made.cs` has a second `TempFolder`, with a `Write(relative, text)` helper that about 12 files use. Let it be built on the shared one, or be replaced by it, so that one piece of code does the deleting.
> 3. There is no shared test library. Projects share a file by `<Compile Include="..\X\Y.cs" Link=... />`: see `tests/Salon.Host.Tests/Salon.Host.Tests.csproj` (about 28-42) and `tests/Salon.Eval.Tests/Salon.Eval.Tests.csproj` (about 22). Do the same.
> 4. A guard in `tests/Salon.Core.Tests/`: a test that reads every `tests/**/*.cs` outside `bin` and `obj` and fails for a call of `CreateTempSubdirectory` outside the shared file. Its message lists the file and line and says what to use instead. Copy `AgentsFileTests.cs` for finding the root and the files. Copy `TestTierTests.cs` for the listing message, and for a second test that the scan finds an offender in made-up source and passes clean source. The guard must not trip on its own text.
>
> EXCEPTIONS TO JUDGE
> - `TaskLauncherTests` (about 122-123) makes folders with `TaskLauncher.DescriptionFolderPrefix` on purpose, since it tests the sweep of old folders. `StalledTaskTests` (about 9 and 35) tests deletion itself. Let the shared folder take a prefix if that serves, or make them inside a shared folder where the test still means the same. Prefer this to a list of exceptions in the guard. If one must stay, name it in the guard with its reason.
> - `HeadlessBrowser.DiscardAsync` and `Folders.Discard` are used for folders a browser or process may still hold. Keep that care where it is needed: do not swap in a delete that gives up sooner.
>
> SETTLED
> - The task deletes nothing on the machine: a test deletes only the folder it made itself.
> - No mechanism for folders that a stopped test run leaves.
> - Tests keep what they check. This changes only where their folder comes from and how it goes.
> - Do not rename a test class or test that `AGENTS.md` names; `AgentsFileTests` fails if you do.
>
> ALSO SAY IN THE REPORT
> About 70 test files make a folder another way, by `Path.Combine(Path.GetTempPath(), "salon-tests...")`, and the guard does not see them. Most have a `Dispose`. Look through them, and list any that never delete theirs, or only when the test passes. Do not move them in this task.
>
> DONE WHEN
> - The only `CreateTempSubdirectory` in `tests` is in the shared file, apart from any exception the guard names, and the guard fails when a call is added elsewhere.
> - The build and tests pass.
> - The report lists what the look through the other 70 files found, or says there was nothing. If the time did not allow all of it, it says which were not looked at.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: All the listed tests now get their temp folders from the shared `TempFolder`, and a new guard test stops the old call coming back. The build passes, and the changed test classes passed with every tier included. I didn't run the full test command; the `check` step does that.  - **Shared folder:** `TempFolder` can now take a prefix and has the `Write` helper, and the Eval project's second copy is gone. Eval now links the shared file (a linked `Compile` item, not a new package or project reference). - **Guard:** `TempFolderUseTests` in `Salon.Core.Tests` needs no exceptions. It fails with the file and line for any such call outside `TempFolder.cs`. Its second test checks the scan on made-up source; I didn't plant a real call in another file to watch it fail. - **Also changed:** `RunCheckToolTests` and `MockPageServer` made folders the same way, though they weren't on your list. - **Not run:** `DeskListCost`, a slow cost measurement. It compiles.  **The other temp-folder tests:** `HeldFeedTests.cs:219` deletes its folder only when the test passes. I didn't move it.  That look is incomplete, because I searched lines rather than reading the files and ran short of time:  - **No delete found, not settled:** `PlanLandingTests.cs:633`, `ResourceQueueWiringTests.cs:11` and `:22`, `UsageHostTests.cs:16` and `InstallSourceTests.cs:377`. - **Not looked at:** the folders in `Salon.Providers.ClaudeCode.Tests` and `DeskTests.cs:86`. - **Elsewhere:** where I did find a delete, I didn't check that it always runs when a test fails. | 263206 | 0213c799 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Hand-made temp folders: the open entries, settled   The author's report left several of the folders made with Path.Combine(Path.GetTempPath(), ...) unsettled. I read the ones it named and checked the deletes of the others by search, reading those that looked doubtful. No code of this task needs to change for this.      Never deletes its folder:   - tests/Salon.Host.Tests/ResourceQueueWiringTests.cs:22 (A_budget_that_cannot_be_understood_is_a_setup_error_naming_the_file) creates salon-tests/queue-<id>, writes a budget file in it and has no delete. This leaves one folder on every run of the first tier. Line 11 of the same file only names a path: neither NewQueue, the queue's constructor nor the part of MachineBudget.Read that I read creates it.      Deletes only when the test gets that far:   - tests/Salon.Host.Tests/HeldFeedTests.cs:219 deletes on its last line (231), as the author says.   - tests/Salon.Engine.Tests/PlanLandingTests.cs:633 (salon-cut-<id>) removes its working copy with RemoveWorkingCopy in mid-test, not in a finally. A failure between the two leaves it.      Named by the author as having no delete found, but they do delete:   - tests/Salon.Host.Tests/UsageHostTests.cs:16 is deleted in DisposeAsync (line 38). If InitializeAsync throws part way, _app may be null and DisposeAsync would stop before the delete.   - tests/Salon.Host.Tests/InstallSourceTests.cs:377 is removed by `git worktree remove --force` in a finally.      Named by the author as not looked at, and they delete in Dispose:   - tests/Salon.Host.Tests/DeskTests.cs:86.   - tests/Salon.Providers.ClaudeCode.Tests: LiveTests, ProviderTests, SessionRemovalTests, TurnTests.      Moving ResourceQueueWiringTests, HeldFeedTests and PlanLandingTests to TempFolder would close what I found. - unverified: Guard not seen to fail on a real planted call   The author did not plant a call in a real test file, and I may not change files. By reading, the guard would catch one: it lists every tests/**/*.cs but the shared file and those under bin and obj, and passes each to the same Calls method that the second test shows finding an offender. To see it, add `Directory.CreateTempSubdirectory("x");` to any other test file and run TempFolderUseTests: Only_the_shared_temp_folder_makes_one should fail and name that file and line. - unverified: DeskListCost was compiled but not run   tests/Salon.Host.Tests/DeskListCost.cs is a cost measurement outside the first tier. Neither the author nor I ran it. Its change is only TempFolder.Make for the folder and TempFolder.Remove in Dispose, and it builds. | 329590 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,488 tests passed

## Tool calls

- implement attempt 1: `search_files` 48, `read_file` 24, `build` 1, `test` 1, 1 refused
- review attempt 1: `read_file` 28, `search_files` 29, `list_files` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: Hand-made temp folders: the open entries, settled   The author's report left several of the folders made with Path.Combine(Path.GetTempPath(), ...) unsettled. I read the ones it named and checked the deletes of the others by search, reading those that looked doubtful. No code of this task needs to change for this.      Never deletes its folder:   - tests/Salon.Host.Tests/ResourceQueueWiringTests.cs:22 (A_budget_that_cannot_be_understood_is_a_setup_error_naming_the_file) creates salon-tests/queue-<id>, writes a budget file in it and has no delete. This leaves one folder on every run of the first tier. Line 11 of the same file only names a path: neither NewQueue, the queue's constructor nor the part of MachineBudget.Read that I read creates it.      Deletes only when the test gets that far:   - tests/Salon.Host.Tests/HeldFeedTests.cs:219 deletes on its last line (231), as the author says.   - tests/Salon.Engine.Tests/PlanLandingTests.cs:633 (salon-cut-<id>) removes its working copy with RemoveWorkingCopy in mid-test, not in a finally. A failure between the two leaves it.      Named by the author as having no delete found, but they do delete:   - tests/Salon.Host.Tests/UsageHostTests.cs:16 is deleted in DisposeAsync (line 38). If InitializeAsync throws part way, _app may be null and DisposeAsync would stop before the delete.   - tests/Salon.Host.Tests/InstallSourceTests.cs:377 is removed by `git worktree remove --force` in a finally.      Named by the author as not looked at, and they delete in Dispose:   - tests/Salon.Host.Tests/DeskTests.cs:86.   - tests/Salon.Providers.ClaudeCode.Tests: LiveTests, ProviderTests, SessionRemovalTests, TurnTests.      Moving ResourceQueueWiringTests, HeldFeedTests and PlanLandingTests to TempFolder would close what I found. - unverified: Guard not seen to fail on a real planted call   The author did not plant a call in a real test file, and I may not change files. By reading, the guard would catch one: it lists every tests/**/*.cs but the shared file and those under bin and obj, and passes each to the same Calls method that the second test shows finding an offender. To see it, add `Directory.CreateTempSubdirectory("x");` to any other test file and run TempFolderUseTests: Only_the_shared_temp_folder_makes_one should fail and name that file and line. - unverified: DeskListCost was compiled but not run   tests/Salon.Host.Tests/DeskListCost.cs is a cost measurement outside the first tier. Neither the author nor I ran it. Its change is only TempFolder.Make for the folder and TempFolder.Remove in Dispose, and it builds."

## Files reported changed

- `tests/Salon.Core.Tests/TempFolderUseTests.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
- `tests/Salon.Engine.Tests/CheckTimesTests.cs`
- `tests/Salon.Engine.Tests/ClaimWarningsTests.cs`
- `tests/Salon.Engine.Tests/EffortInRequestsTests.cs`
- `tests/Salon.Engine.Tests/PageLookerTests.cs`
- `tests/Salon.Engine.Tests/PausesTests.cs`
- `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`
- `tests/Salon.Engine.Tests/ReadLogToolTests.cs`
- `tests/Salon.Engine.Tests/ReadingTests.cs`
- `tests/Salon.Engine.Tests/RunCheckToolTests.cs`
- `tests/Salon.Engine.Tests/Scripts/MockPageServer.cs`
- `tests/Salon.Engine.Tests/SelectedClaimTests.cs`
- `tests/Salon.Engine.Tests/SpecialistActivationsTests.cs`
- `tests/Salon.Engine.Tests/StalledTaskTests.cs`
- `tests/Salon.Engine.Tests/StoppedCheckTests.cs`
- `tests/Salon.Engine.Tests/TempFolder.cs`
- `tests/Salon.Engine.Tests/ToolProcessTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
- `tests/Salon.Engine.Tests/UnchangedPassStoreTests.cs`
- `tests/Salon.Engine.Tests/ValidateCommandTests.cs`
- `tests/Salon.Eval.Tests/Made.cs`
- `tests/Salon.Eval.Tests/PersonReviewsTests.cs`
- `tests/Salon.Eval.Tests/Salon.Eval.Tests.csproj`
- `tests/Salon.Host.Tests/BoardFeedTests.cs`
- `tests/Salon.Host.Tests/DeskListCost.cs`
- `tests/Salon.Host.Tests/DeskListCountsTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
- `tests/Salon.Host.Tests/EvalTasksCommandTests.cs`
- `tests/Salon.Host.Tests/FeedCountsTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.Host.Tests/PauseFeedTests.cs`
- `tests/Salon.Host.Tests/PhoneNoticeTests.cs`
- `tests/Salon.Host.Tests/PlanChangeChatTests.cs`
- `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`
- `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- `tests/Salon.Host.Tests/PlanRunnerTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.Host.Tests/SpecialistAnswerTests.cs`
- `tests/Salon.Host.Tests/TaskLauncherTests.cs`
- `tests/Salon.Host.Tests/TaskQuestionChatTests.cs`
