---
task: 20261228-2029-light
address: SAL-TK-1094
workflow: light
stopped: gate
started: 2026-12-28T09:29:32Z
ended: 2026-12-28T09:38:36Z
branch: sal/tk-1094
base: fbc0203f1419e2ee0543fe3a5188898ab4ae3530
tokens: 39408
by-model: claude-haiku-5-5=48481, claude-sonnet-5-6=36983
budget: 0
---

# Task 20261228-2029-light

## Task

> Four small places still leave a folder in the machine's temp folder, or can fail while deleting one. The reviews of SAL-TK-1087 and SAL-TK-1089 found them. The code was read for this brief, not run; line numbers may have moved.
>
> The shared, self-deleting test folder is `tests/Salon.Engine.Tests/TempFolder.cs` (`new TempFolder()`, `.Path`, deleted on dispose, also after a failed test). `Salon.Host.Tests` gets it by a linked `Compile` item.
>
> 1. `tests/Salon.Host.Tests/ResourceQueueWiringTests.cs`, `A_budget_that_cannot_be_understood_is_a_setup_error_naming_the_file` (about line 22): it makes a folder and never deletes it, so each run of the first tier leaves one. Use `using var folder = new TempFolder();`. The other test in the file only names a path and makes nothing; leave it.
>
> 2. `tests/Salon.Host.Tests/HeldFeedTests.cs`, `What_the_page_allows_is_read_again_without_waiting_for_the_timer` (about lines 219 to 231): it deletes `data` on its last line, so a failed test leaves it. Use a `TempFolder` declared before `app`, so that the app is disposed first, and drop the delete on the last line.
>
> 3. `tests/Salon.Engine.Tests/PlanLandingTests.cs`, `A_landing_merged_and_cut_off_before_it_was_recorded_is_found_and_recorded` (about line 633): its working copy is removed in the middle of the test, so a failure before that leaves it. Put the copy at a path inside a `TempFolder`, such as `Path.Combine(temp.Path, "copy")`. `RemoveWorkingCopy` stays where it is, since the test needs it there.
>
> 4. `src/Salon.Providers.Codex/CodexProvider.cs`, the outer `finally` (about line 100): `directory.Delete(recursive: true)` is tried once. Where a process still holds a file it throws, which can hide the run's own error, and the folder stays. Have it try a few times and then leave the folder without throwing. Copy the behaviour of `TokenDirectory.Dispose` in `src/Salon.Providers.ClaudeCode/ClaudeCodeProvider.cs`: five tries, 100 ms apart, `DirectoryNotFoundException` counts as done, and only `IOException` and `UnauthorizedAccessException` are tried again. The two providers are separate projects; a few repeated lines are better than a new shared project or reference.
>
> SETTLED
> - Tests keep what they check.
> - Nothing already on the machine is deleted.
> - Item 4 needs no new test. Say in your report that it was checked by reading and by the build.
>
> DONE WHEN
> - The four places are changed, and the build and the tests of items 1 and 3 pass.
> - The test of item 2 is in the tier `process`, which the task's checks leave out. Run it by name, and give its result in your report.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-haiku-5-5 | passed: All four places are changed. The build passes, and the tests for items 1, 2 and 3 pass.  **What I changed**  1. **`tests/Salon.Host.Tests/ResourceQueueWiringTests.cs`**: `A_budget_that_cannot_be_understood_is_a_setup_error_naming_the_file` now takes its folder from `using var temp = new TempFolder();` and sets `var folder = temp.Path;`. The body still uses `folder` as a string, so the path is kept in its own variable. I added `using Salon.Engine.Tests;` for `TempFolder`. The other test in the file is unchanged. 2. **`tests/Salon.Host.Tests/HeldFeedTests.cs`**: `What_the_page_allows_is_read_again_without_waiting_for_the_timer` declares `using var temp = new TempFolder();` and `var data = temp.Path;` before `app`, so the app is disposed first. The `Directory.Delete` on the last line is gone. 3. **`tests/Salon.Engine.Tests/PlanLandingTests.cs`**: `A_landing_merged_and_cut_off_before_it_was_recorded_is_found_and_recorded` puts its copy at `Path.Combine(temp.Path, "copy")`, inside a `using var temp = new TempFolder();`. `RemoveWorkingCopy` stays where it was. 4. **`src/Salon.Providers.Codex/CodexProvider.cs`**: the outer `finally` now calls a new `DeleteDirectory(directory.FullName)`. It makes up to five tries, 100 ms apart. It returns quietly on `DirectoryNotFoundException`, retries on `IOException` and `UnauthorizedAccessException`, and leaves the folder after the last try without throwing. This follows `TokenDirectory.Dispose` in the ClaudeCode provider. The two providers keep their own copies, with no shared project.  **Tests**  - Items 1 and 3, selected by name with the first-tier filter: `A_budget_that_cannot_be_understood_is_a_setup_error_naming_the_file` and `A_landing_merged_and_cut_off_before_it_was_recorded_is_found_and_recorded` both pass. I also ran `Only_the_shared_temp_folder_makes_one` in the same call, and it passes. - Item 2, in the process tier, run by name with `everyTier` set: `HeldFeedRepositoryTests.What_the_page_allows_is_read_again_without_waiting_for_the_timer` passed (1 passed, 0 failed, in `Salon.Host.Tests.dll`, 673 ms). - Item 4 has no new test, as the task asks. It was checked by reading against `TokenDirectory` and by the build. The retry path itself was not exercised.  **Unaffected**  Nothing outside these four places changed. No package or project reference was added. | 2425 | eaec8421 |
| check | 1 | driver | passed: checks passed | 0 |  |
| confirm | 1 | claude-sonnet-5-6 (high) | passed: pass | 36983 |  |

## Texts that judged

- confirm attempt 1: role `633ED7594A27B64A`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,489 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 6, `build` 1, `test` 2, 1 refused
- confirm attempt 1: `read_file` 4, `search_files` 2, `test` 1

## Friction

- refused: implement attempt 1: `name_task` refused once: "The name is 47 characters long, and the most is 40. Use a few plain words, not a sentence."

## Files reported changed

- `src/Salon.Providers.Codex/CodexProvider.cs`
- `tests/Salon.Engine.Tests/PlanLandingTests.cs`
- `tests/Salon.Host.Tests/HeldFeedTests.cs`
- `tests/Salon.Host.Tests/ResourceQueueWiringTests.cs`
