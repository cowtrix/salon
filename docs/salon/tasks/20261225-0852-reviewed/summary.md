---
task: 20261225-0852-reviewed
address: SAL-TK-851
workflow: reviewed
steps: SAL-PL-80f
stopped: reviewed
started: 2026-12-24T21:52:12Z
ended: 2026-12-24T22:49:03Z
branch: sal/tk-851
base: 3ba988a9c70711e33a358d2ace02223e655d50af
tokens: 600190
by-model: claude-opus-5-6=112219, claude-sonnet-5-6=375752
budget: 0
---

# Task 20261225-0852-reviewed

## Task

> The step's line, which salon gives you, says exactly what is wanted. This brief says where each part sits and what is easy to miss. It comes from reading the plan's branch; nothing was built or run for it, so check line numbers and claims as you go. The files named are a start, not a limit on where to look.
>
> ## What is wanted, in four parts
>
> 1. **Gaps in `copy`, `move` and `delete`**: the `.gitignore` refusal of `move`, emptied folders removed, a source folder with no file to take refused, the case-only rename in the description of `move`, and a test of the midway failure.
> 2. **What a command wrote is recorded however its call ended.**
> 3. **A command's own file outside the scope is put back before the next command**, in place of today's refusal.
> 4. **Smaller**: the warning's advice for a deleted committed file, a Desk test built from a log, and two passages of the manual.
>
> ## Where to start
>
> `src/Salon.Engine/StepTools.cs`:
> - `CallAsync`, from `var agentWrites = AgentWrites();` (about 589) to its end: parts 2 and 3. The refusal of files outside the scope is at 592-598.
> - `LeftByCommands` (266): the one place that decides what commands left and which of it ends the attempt (`Ends`). Use it for part 3 and add no second rule. It already puts every file of a reviewer's step, protected files, the plan's document and replaced author's work in `Ends`, so those stay refused.
> - `StillLeftBehind`, `AuthorsAmong` and `Warning` (252-384).
> - `Delete` (about 1181), `CopyOrMove` (1256), `Taken` (1351, all checks of a pair; folder branch near 1403) and `RemoveEmptied` (1524).
>
> `src/Salon.Engine/Driver.cs`, about 3495-3552: the put-back at the attempt's end, the model for part 3. It puts back, looks again, checks that nothing stayed, and appends `FilesPutBack` with a command's files in both `Paths` and `ByCommand`.
>
> `src/Salon.Tools.Mcp/McpToolServer.cs`, 356: the description of `move`.
>
> `src/Salon.Core/TaskView.cs`, about 569: where `FilesPutBack` becomes `PutBack` and `PutBackByCommand`. `Desk.cs`, about 1207, words them.
>
> ## Easy to miss
>
> **Recording (part 2)**
> - After a command has run, two ways out of `CallAsync` record nothing today: the return for a selection over the limit (665-669) and the general `catch` (733), also reached when a running command is cancelled. Both must do what 687-701 does: add to `_leftBehind` and refresh `_ignored`, leaving out what the agent itself wrote meanwhile (`AgentWroteSince`).
> - The listing command can write files and the run itself then fail; the record must cover both.
> - Give `ChangedPaths` in the `ToolCallFinished` of those ends too.
> - A failure while recording must not hide the call's answer or leave the call without its `ToolCallFinished`.
> - Calls that end while waiting in the machine's line ran no command and have nothing to record.
>
> **Put-back before a command (part 3)**
> - Only files outside the scope are put back here. A command's file inside the scope stays until the attempt's end, as now, and is still warned of.
> - Where any file outside the scope must be refused (the author's, or one in `Ends`), refuse before putting anything back. A call refused for another reason, such as the resource budget at 603, should not have put files back either.
> - `before`, `ignoredBefore`, `marks` and `authors` must describe the working copy after the put-back. Otherwise it shows as this command's change or the author's work.
> - Look again after the put-back, as the driver does: an ignore rule put back may uncover files it hid. Judge those by the same rule.
> - `outside` also counts files git ignores (`WrittenWhereGitDoesNotLook`). `PutBack` is for changed paths, so do not hand it an ignored one.
> - `IRepository.PutBack` throws where it cannot put a file back. The call is then refused, naming the file and why. If some files were already put back, the log should still say so.
> - The answer must say what was put back on every way out after it: a normal end, a wait in the line, a selection over the limit, a failure.
> - One attempt can now have several `FilesPutBack` events with the same path in each. Check that their readers (`TaskView`, `Desk`, `PromptBuilder` near 497, `Friction`, `SummaryWriter`) do not then list a path twice.
>
> **Folders (part 1)**
> - `move` removes emptied folders only inside a named source folder today. Moving single files, and `delete`, leave the folder. Both must also go up through the parents and stop at the working copy itself.
> - A folder that still holds an ignored file or anything else stays. Never go through a link.
> - If removing a folder fails after files were deleted or moved, the author's record (`Wrote`, `_files?.Deleted`) must still be right, and the answer must say what was done.
>
> **The `.gitignore` refusal (part 1)**
> - It concerns ignored files that would stay in the folder of that `.gitignore` or below it. Decide it in `Taken`, before anything is written.
> - The simulated repository reads the ignore file at the top only (`WithIgnoreFileInScope` in `ToolsTests` says so). A nested `.gitignore` needs a test on real git, or a simulation that can show it.
>
> **The warning (part 4)**
> - `Warning()` advises "To keep a file, remove it with `delete`, then make it". For a committed file that a command deleted and the author had not touched there is nothing to delete. Where all the files are such, the advice should not name `delete`; it still holds for others.
>
> ## Tests
>
> - `tests/Salon.Engine.Tests/CopyToolTests.cs`: copy the use of `Bench` and `Run(...)`. `Ignored_files_in_a_folder_are_left_where_they_are_and_counted` is nearest for the `.gitignore` and empty-folder cases.
> - `DeleteToolTests.cs`: the folder that goes with its last file, its emptied parents, and a `copy` or `move` to that path afterwards.
> - `ToolsTests.cs`: `checks.Table.Does("leave", folder => ...)` on `SimulatedChecks`, with `WithTest("leave")`, makes a command write files. For the over-limit case copy `Limited` and `A_selection_that_matches_more_tests_than_the_limit_is_refused_with_the_count_and_does_not_run`, with a listing command that also writes a file. For a put-back that fails see `A_command_file_that_cannot_be_put_back_ends_the_attempt`.
> - `A_call_is_refused_while_a_file_outside_the_scope_is_changed_and_nothing_runs` and `A_verifier_that_has_changed_nothing_may_call_and_one_that_has_may_not` hold what must not change, and should pass unedited.
> - `tests/Salon.Core.Tests/DeskTests.cs`: `A_file_a_command_left_is_not_said_to_be_written_outside_where_the_attempt_may` sets the marks by hand, so it cannot see them lost. The new test builds the view from events.
>
> ## Manual
>
> - `docs/salon/manual/server.md`: only the two items under "Rights" on `delete` and on `copy` and `move`; another plan changes other parts.
> - `docs/salon/manual/architecture.md`: only "Where a step may write".
>
> ## Settled, and not in this step
>
> - Settled: a target that exists is refused; ignored files in a named folder stay and are counted; what a command wrote is never kept.
> - Not in this step: how a diff shows copies, `look`'s timing, and the words used where a command's file ends an attempt.
>
> ## Done when
>
> - Every behaviour in the step's line has a test that fails without the change, among them the four the line says the tests must catch.
> - Both passages of the manual say what the code now does.
> - Your account says what you could not try, such as anything shown only in the simulation and not on real git.
>
> The step's line, as the user approved it: **Gaps in file tools and put-back closed.** `move` refuses to take a `.gitignore`, named itself or inside a named folder, while the folder of that `.gitignore` holds files that git ignores and that would stay, as those files could otherwise be committed as the author's work. The refusal names the `.gitignore` and changes nothing. `copy` still takes a `.gitignore`. When `delete` or `move` takes the last entry of a folder, the folder goes too, and so does each folder above it that is then empty, up to the working copy itself, which stays. A folder can then be copied or moved to that path, and the sentence of `PromptBuilder` that a folder goes when its last file does is true. A named source folder that is empty or holds only ignored files is refused by `copy` and `move`, and the refusal says that the folder holds no file to take. The description of `move` says that a rename that changes only the case of letters takes two moves, through another name. A test reaches the branch of `CopyOrMove` that answers a failure of the file system midway, and checks that the answer names what was written before it. What a `build`, `test` or `look` call wrote is recorded as left by a command however the call ended, also where the command that lists a selection's tests wrote files and the selection was then refused as over the limit, and where running the command failed. Such files are then put back at the end like any other that a command left, and are not taken as the author's by the next call. Where a command left a file outside the step's scope that is still as the command left it, and the file would not end the attempt, the next `build`, `test` or `look` call puts that file back before it runs its command, says so in its answer and records it in the log as `FilesPutBack` with the mark of what a command left. This replaces, for such a file only, the refusal that the plan kept, as an author cannot undo the file with salon's tools. A call is still refused where a file outside the scope is the author's, where the file would end the attempt, and where it cannot be put back. For a committed file that a command deleted and the author had not touched, the warning in a command's answer no longer advises `delete`. A test builds the Desk's view of an attempt from a log with a `FilesPutBack` event, and fails where the mark of what a command left is lost on the way. The step updates the "Rights" list of `docs/salon/manual/server.md` and "Where a step may write" in `docs/salon/manual/architecture.md`. The tests extend `CopyToolTests`, `DeleteToolTests`, `ToolsTests` and `DeskTests`, and catch an ignored file that a `move` uncovers and that reaches a commit, a folder refused as a target after its last file was deleted, a file of a refused `test` call that reaches a commit, and a second `test` call refused for a file that the first one left outside the scope.
>
> This is step SAL-PL-80f of the plan in docs/salon/plans/SAL-PL-80-copy-and-move-files.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-80f` is built and ticked. All tests in `Salon.Core.Tests` (2662), `Salon.Engine.Tests` (2971) and `Salon.Tools.Mcp.Tests` (13) pass under the check's filter.  **What changed** - **`.gitignore`:** `move` now refuses one while its folder holds ignored files; `copy` still takes it. - **Folders:** `delete` and `move` remove folders they leave empty, up to but not including the working copy. `copy` and `move` refuse a source folder with no file to take. - **Recording:** what a command wrote is now recorded even when the selection was refused as over the limit or the run failed. - **Put-back:** command files left outside the scope are put back before the next `build`, `test` or `look`, and the answer and log say so. - **Warning:** it no longer advises `delete` for a committed file that a command deleted. - **Docs:** the two manual passages and the `move` tool description are updated.  **Changed files outside the plan's list** - One attempt can now log several `FilesPutBack` events, so I changed `Events.cs`, `TaskView.cs`, `PromptBuilder.cs`, `Friction.cs` and `SummaryWriter.cs` to list each path once. Only the `TaskView` path has its own test. - I changed one sentence in `workflows.md`, because it described the old `delete` advice.  **Not verified** - Putting files back and the nested `.gitignore` case were only tried on the simulated source control, not real git. - I didn't run the new tests against the old code to see them fail.  **Left open** - `delete` can still remove a `.gitignore` and uncover ignored files that then get committed. The step only covered `move`. - The warning still says files are put back at the end of the attempt, although those outside the scope now go back earlier. | 375752 | 8c1948ac |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Nested .gitignore and mid-attempt put-back on real git   The nested case in `A_gitignore_is_copied_and_not_moved_while_its_folder_holds_ignored_files` uses `src/art/one.log`, which the top `.gitignore` covers, because the simulation reads no other. It shows that the refusal is decided for a nested `.gitignore`, not that a nested rule itself hides the file. By reading, real git gives the same: `Taken` uses only `IgnoredFiles`, and git's `ls-files --others --ignored --exclude-standard` honours nested files. `PutBackOutside` calls the same `PutBack` as the attempt's end, but no run on real git puts files back between two calls. I did not run one either. - follow-up: `delete` of a .gitignore still uncovers ignored files   The step covers `move` only. `Delete` in `src/Salon.Engine/StepTools.cs` has no such check, so deleting a `.gitignore` whose folder holds ignored files leaves them to be committed as the author's work. The author reported this too. - follow-up: Warning still says all files go back at the attempt's end   `Warning()` in `StepTools.cs`, and `docs/salon/manual/workflows.md` line 470, say that salon puts the files back at the end of the attempt. A file outside the scope now goes back before the next `build`, `test` or `look` call. An agent told the old time could rely on such a file in its next call. The author reported this too. - follow-up: Emptied folders stay where a call fails midway   In `Delete` and `CopyOrMove`, folders are removed only after the loop over all files. Where the file system fails on a later file, a folder that the earlier files emptied stays, and its path is then refused as a target with `exists already`. The answer and the author's record are right in that case; only the folder is left. | 224438 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,528 tests passed

## Tool calls

- implement attempt 1: `read_file` 43, `search_files` 36, `build` 1, `test` 7, `report` 2, `plan_step` 1, 7 refused
- review attempt 1: `read_file` 17, `search_files` 11, `test` 2, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 5 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 34 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- unverified: Nested .gitignore and mid-attempt put-back on real git   The nested case in `A_gitignore_is_copied_and_not_moved_while_its_folder_holds_ignored_files` uses `src/art/one.log`, which the top `.gitignore` covers, because the simulation reads no other. It shows that the refusal is decided for a nested `.gitignore`, not that a nested rule itself hides the file. By reading, real git gives the same: `Taken` uses only `IgnoredFiles`, and git's `ls-files --others --ignored --exclude-standard` honours nested files. `PutBackOutside` calls the same `PutBack` as the attempt's end, but no run on real git puts files back between two calls. I did not run one either. - follow-up: `delete` of a .gitignore still uncovers ignored files   The step covers `move` only. `Delete` in `src/Salon.Engine/StepTools.cs` has no such check, so deleting a `.gitignore` whose folder holds ignored files leaves them to be committed as the author's work. The author reported this too. - follow-up: Warning still says all files go back at the attempt's end   `Warning()` in `StepTools.cs`, and `docs/salon/manual/workflows.md` line 470, say that salon puts the files back at the end of the attempt. A file outside the scope now goes back before the next `build`, `test` or `look` call. An agent told the old time could rely on such a file in its next call. The author reported this too. - follow-up: Emptied folders stay where a call fails midway   In `Delete` and `CopyOrMove`, folders are removed only after the loop over all files. Where the file system fails on a later file, a folder that the earlier files emptied stays, and its path is then refused as a target with `exists already`. The answer and the author's record are right in that case; only the folder is left."

Said by agents, in their own words:

- implement attempt 1:
  > Two test calls sat in the machine's queue (about 5 and 10 minutes) before running tests that took under 90 seconds, a large share of a 30-minute step. A short lane for test runs by name would have spared it.

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/server.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Engine.Tests/CopyToolTests.cs`
- `tests/Salon.Engine.Tests/DeleteToolTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
