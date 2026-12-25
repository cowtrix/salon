---
task: 20261225-0358-reviewed
address: SAL-TK-842
workflow: reviewed
steps: SAL-PL-80c
stopped: reviewed
started: 2026-12-24T16:59:00Z
ended: 2026-12-24T17:35:10Z
branch: sal/tk-842
base: 410b6e213eca73e7ca31aa034a87026911afe4be
tokens: 984015
by-model: claude-opus-5-6=263145, claude-sonnet-5-6=457725
budget: 0
---

# Task 20261225-0358-reviewed

## Task

> **What is wanted.** Today one stray file from a `build`, `test` or `look` call discards a whole attempt. After this step, salon puts such a file back at the end of an author's attempt and commits the rest, as it already does for a file outside the scope. The step's line gives every rule. The reasons are in `docs/salon/plans/SAL-PL-80-copy-and-move-files.md`: under "Decided" the item on choice 146, and under "The author's choices" the item "A file the author had written". Both are settled.
>
> Nothing below was built or run, only read. The places named are a start, not a limit on where to look.
>
> **Where to start**
>
> - `src/Salon.Engine/Driver.cs`, the loop at the end of an attempt that calls `tools.StillLeftBehind()`: it fails the attempt with "files left behind by tool calls" before it looks at the scope. Below it, `Repo.PutBack`, the second look, the check that nothing stayed, and `Append(new FilesPutBack …)` are what to reuse. `MayBePutBack` holds the present rule on protected paths, reviewers and the plan's document. `nothingLeft` is the text for an attempt with nothing to commit.
> - `src/Salon.Engine/StepTools.cs`: `CallAsync` takes `before` and `marks`, runs the command, and adds to `_leftBehind`. `StillLeftBehind`, `AgentWrote`, `Wrote`, `AgentWrites` and `AgentWroteSince` are the record of who wrote what.
> - `src/Salon.Core/Events.cs`, `FilesPutBack`: `Paths` is all it holds now.
> - The texts that say every such file was outside the scope: `PromptBuilder.cs` (two calls of `PutBack`, for the next attempt and the reviewer), `Desk.cs` ("Wrote outside where it may, and salon put back"), `Friction.cs` (`OutsideScope`), and `src/Salon.UI/Components/FileTree.razor` (the tip of "Put back"). `TaskView.cs` carries `PutBack` to the Desk's text.
> - `src/Salon.Cli/ExplainCommand.cs` and `src/Salon.Engine/SummaryWriter.cs` also print `FilesPutBack`, and `src/Salon.Core/StepSelection.cs` names it. They are not in the step's list of files. Check that what they say is still true, and change them only where it is not.
>
> **Easy to miss**
>
> - `_agentWrote` is a flat list of paths. It does not tell a write from a removal, nor a committed file from a new one, and an agent's shell writes may not be in it. What git reported as changed when the call began (`before`) may be the better evidence: a path already changed then, and not still as an earlier call left it, holds the author's work, and that includes a deleted committed file but not a deleted new one. Check this against the code before resting on it, also for an attempt that resolves a merge conflict.
> - Order matters. The author's write before the command changed the file ends the attempt. The author's write after it makes the file the author's, and it is committed. A write the agent reports while the command runs is not charged to the command, as now.
> - Several calls may touch one file. A second command over a file that only an earlier command left is still only put back. Once a command has rewritten the author's file, a later command over the same file must not make that look harmless.
> - A left file may also be outside the scope. It is then marked as left by a command and named once, not under both reasons.
> - An attempt can hold both kinds of put-back file. Each text must then say the right thing of each.
> - Putting back an ignore rule can uncover files it hid, which is why the loop looks again. Keep that for left files too.
> - The same code runs where the attempt failed or was stopped at its time, and partial work is then committed. The same rules hold there.
> - The decision on which left files end the attempt is made in one place, and the next step, `SAL-PL-80d`, asks it after each command while the attempt still runs. So it must be answerable from `StepTools` then, and not only from the Driver's loop at the end. Do not write that step's warning.
> - A `filesPutBack` line without the new mark reads as before: the files were outside the scope.
>
> **Tests**
>
> - `tests/Salon.Engine.Tests/ToolsTests.cs`: change `A_file_a_call_leaves_behind_fails_the_attempt_and_is_not_committed_even_inside_the_scope` and give it a name that is true. Its pattern, `SimulatedTestRepo(WithTest("leave"))` with `checks.Table.Does("leave", …)` and `Driven`, is the one to copy. `A_file_written_while_a_call_runs_is_the_agents_only_if_the_agent_said_it_wrote_it` asserts the old failure in its unsaid case, so look at what it should say now.
> - `tests/Salon.Engine.Tests/CopyToolTests.cs`: `Bench`, `Leaving` and `LeavingAFile` are fixtures for an author that calls `delete`, `move` or `edit_file` and also a command.
> - `tests/Salon.Engine.Tests/DriverTests.cs`: `A_write_outside_the_scope_is_put_back_and_the_rest_is_kept`, the test after it on what the author and the reviewer are told, and the one on protected paths must keep passing and are close models.
> - `tests/Salon.Engine.Tests/OlderTaskTests.cs` holds the old `filesPutBack` line, which must still read. Add a check that it is taken as outside the scope.
> - `tests/Salon.Core.Tests/DeskTests.cs` and `tests/Salon.UI.Tests/FileTreeTests.cs` are where the Desk's text and the flag are tested now.
>
> **Not in this step**
>
> - The warning in the answers of `build`, `test` and `look`, the old sentence there on discarding, and the sentence in the author's prompt: `SAL-PL-80d`.
> - How a copy or a move is shown in a diff, and the passage of `docs/salon/manual/page.md` on a task's change: `SAL-PL-80b`, which may be under way. In `page.md`, change only what is said of "Put back".
> - The list of scenes and the Checks section of the page: plan `SAL-PL-77`.
> - Changes to what `copy`, `move` and `delete` accept.
>
> **Done when**
>
> - A file a command left never reaches a commit, and the author's other work in that attempt does, with a test for each.
> - Each case in the line that still ends the attempt has a test, above all a command's rewrite of a file the author had written, and a committed file the author had deleted that a command made again. A new file the author deleted and a command made again has a test that it is only put back.
> - The next attempt, the reviewer, the Desk, the friction item, the step's result and the page's tip no longer say that a command's file was written outside the scope.
> - "Where a step may write" and the `stopped` row under "Friction" in `docs/salon/manual/architecture.md`, and the "Put back" passage of `page.md`, state the new behaviour.
>
> The step's line, as the user approved it: **Put back what a command left.** At the end of an author's attempt, `src/Salon.Engine/Driver.cs` puts back the files that a `build`, `test` or `look` call left and that are still as the call left them, in the scope or outside it, and commits the rest. The attempt still fails, as now, where one of those files is protected, where the step is a reviewer or may write nothing, where one is the plan's document, where the author had written, copied or moved to one of those files before the call changed it, or had deleted or moved away a committed one, and where a file cannot be put back. A new file that the author deleted and a command made again is only put back. Which left files end the attempt is decided in one place, which `SAL-PL-80d` uses. `FilesPutBack` marks which paths a command left, in a way that a log written before still reads. `PromptBuilder` tells the next attempt and the reviewer that a command wrote those files and that the change does not hold them. Where nothing is left to commit, the step's result says the same and not that the files were outside the scope. The Desk is told of such a file, in `src/Salon.Core/Desk.cs`, that a command left the file and salon put the file back, and not that the attempt wrote outside where it may. `AttemptView` in `src/Salon.Core/TaskView.cs` carries the mark of `FilesPutBack` to that text. A file a command left stays friction of the kind `stopped`, and `Friction.cs` no longer says that every put-back file was written outside the scope. On the page, the place is the file tree of a task's Change tab, where a file a command left takes the flag "Put back". The tip of the flag, in `FileTree.razor`, no longer says that every put-back file was written out of scope. The rule of `docs/salon/styles/layout.md`, "A task's body", that Change holds the attempt's write scope and files as one tree, is unchanged. The step updates "Where a step may write" and the `stopped` row of the table under "Friction" in `docs/salon/manual/architecture.md`, and what `docs/salon/manual/page.md` says of "Put back". `ToolsTests.A_file_a_call_leaves_behind_fails_the_attempt_and_is_not_committed_even_inside_the_scope` changes to the new behaviour. The tests catch a command's file reaching a commit, the author's other work being lost, and a command's rewrite of the author's file passing without a failure.
>
> This is step SAL-PL-80c of the plan in docs/salon/plans/SAL-PL-80-copy-and-move-files.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-80c` is built and ticked. A file that a `build`, `test` or `look` call leaves is now put back, and the rest of the author's work is committed. The solution builds, the selected tests passed, and after my last test addition `ToolsTests`, `CopyToolTests` and `DriverTests` passed again (118 tests).  The attempt still fails where the step's line says it should. The next attempt, the reviewer, the Desk, the friction item and the step's result now say a command left the file.  One thing goes beyond the brief: a command can add an ignore rule and write a file under it. Without extra handling, that file would be committed once the rule was put back, so it is put back too.  **Not done or not checked:** - **Failure wording:** when a command's file ends the attempt, the Desk and friction still say it was written outside the scope, even if it was inside. I left this as it was. - **Real git:** the new tests use the simulated repository only, and I ran no slow or process-tier tests. - **Copies and moves:** the cases where the author had copied, moved to or moved away a file have no test of their own. They rest on the same check as writes and deletes. - **Page:** the "Put back" tip now reads "Not kept; the rest was". I did not take a picture of it.  I added tests to `FrictionTests.cs` and `DeskTests.cs`, which are not in the plan's file list, because the friction and Desk wording changed. | 335057 | 1923ca98 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: An ignored file still ends the attempt   `StepTools.LeftByCommands` (src/Salon.Engine/StepTools.cs, the filter `changed.Contains(p.Key) \|\| call.Replaced.Contains(p.Key)`) keeps every path in `Replaced`, also one git now ignores. Case: the author writes a new `src/out.txt`, a `test` call rewrites it, and the author then adds it to an ignore file inside its scope. The mark is unchanged, so `StillLeftBehind` still holds the path, `Ends` names it, and the Driver discards the whole attempt. Nothing of it could reach a commit, and the author chose to have it ignored. Before this change the attempt passed, because the Driver's loop intersected with `changedPaths`. So this is a new way to lose an attempt, which the step is meant to reduce. The failure text even advises that `.gitignore` should cover such output.      It also contradicts what `SAL-PL-80d` needs from this method: its approved line says the warning counts only files "not ignored by git" and "goes when the file is ignored".      Mend: a replaced path that is not among the changed paths should end the attempt only where git does not ignore it, so that a command's reverting or removing the author's file is still caught. Where the ignore rule is itself put back, the second look finds the file among the changed paths and still ends the attempt. Add a test: author writes, command rewrites, author ignores the file; the attempt succeeds and `src/ok.txt` is committed. - to fix: No test for copied, moved-to or moved-away files   The task's "Done when" asks that each case in the step's line that still ends the attempt has a test. The line names a file the author had copied or moved to, and a committed file the author had moved away. `ToolsTests.A_command_over_what_may_not_be_put_back_alone_still_ends_the_attempt` has rows only for `write`, `delete` and `nothing`, and the implement step's result says these cases have no test. They do not take quite the same way through the code as the `write` row: that row writes straight to disk, while `copy` and `move` go through `Wrote`, which edits `_leftBehind`, and a copy keeps its source's time, on which `FileMark` rests. `CopyToolTests.Bench` already calls both tools, so this is a row each: a copy to a new path that a command rewrites, a move to a new path that a command rewrites, and a committed file moved away that a command makes again. - follow-up: A command's own ignore rule can hide a lost rewrite   In `StepTools.CallAsync`, `Replaced` is taken from `changed` only, never from `hidden`, and `authors` comes from `before`, which leaves ignored files out. Case, read from the code and not run: call 1 adds `*.gen` to `.gitignore`; the author writes or already has `src/a.gen`; call 2 rewrites `src/a.gen`. That path is then in `hidden` and not in `Replaced`. At the end `.gitignore` is put back, the second look uncovers `src/a.gen`, and it is removed as a command's file with no failure, so the author's work is lost. It needs a command that edits an ignore file, so it is rare, but it is the case the step wants to end the attempt. It is worth closing together with the first finding, as both turn on ignored files. - follow-up: Files left by a refused or failed run are not recorded   In `StepTools.CallAsync`, `_leftBehind` is added to only after the command itself has run. Where the listing command that counts a selection's tests runs and the selection is then over the limit, the call returns early, and where the runner throws, the `catch` returns. Files written by then are recorded nowhere, count as the author's in the next call's `before`, and would be committed. This was so before this change. `SAL-PL-80d` warns from the same record, so it would say nothing of them either. - follow-up: A failed attempt still says "wrote outside the scope"   Where a command's file ends the attempt, the Driver logs `ScopeViolation` with every path a command left. `Desk.cs` then says "Wrote outside where it may", `Friction.cs` says "wrote outside the write scope", and the page flags the file "Out of scope", also for a file inside the scope. The step's line speaks only of files put back, and the wording is as it was, so I do not hold it against this change. The step's own result text does give the right reason. - unverified: The "Put back" tip was not seen on the page   I opened the `write-scope` scene but did not reach the task's Change tab with `look`, so the new tip "Not kept; the rest was" is read in `FileTree.razor` only. From the code, a put-back file inside the scope takes the flag. - unverified: Not run against real git   The new tests use the simulated repository. I did not run the process tier, so putting back a mix of ignore files, new files and committed files in one call was not tried with the git adapter. | 252686 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-80c` is built and ticked. A file that a `build`, `test` or `look` call leaves is now put back at the end of an author's attempt, and the rest of the work is committed. The build passes and the tests I selected pass.  **What happens now** - The attempt still ends in the cases the step's line lists. That includes a command changing a file the author had written, copied or moved to, or making again a committed file the author had deleted or moved away. - A new file that the author deleted and a command made again is only put back. - The next attempt, the reviewer, the Desk, the friction item, the step's result and the page's tip now say a command left the file. - One function, `StepTools.LeftByCommands`, decides which files end the attempt. `SAL-PL-80d` can ask it while the attempt runs.  **Beyond the step's line** - A command can add an ignore rule and write a new file under it. That file is put back too, so it isn't committed once the rule is removed.  **Since the review** - A file git ignores when the attempt ends no longer ends it. `architecture.md` now says so. - A command can no longer use its own ignore rule to hide that it rewrote the author's file, so that case now ends the attempt. For an ignored file this relies on salon's record of the agent's writes, so a write made only through a shell wouldn't be recognised. - There are now tests for the copied, moved-to and moved-away cases.  **Left undone** - **Files outside the scope:** one left by a command still makes later `build`, `test` and `look` calls refuse until the author undoes it, as before. - **Refused or failed calls:** files left by a test selection refused as over its limit, or by a command run that throws, are still not recorded and would be committed, as before. - **Failed attempts:** when a command's file ends the attempt, the Desk, friction item and page still say it was written outside the scope, even if it was inside.  **Not verified** - The new tests use the simulated repository only. I ran no process or slow tests, so none of this was tried against real git. - I didn't see the new "Put back" tip ("Not kept; the rest was") on the page.  I also added tests to `tests/Salon.Core.Tests/DeskTests.cs` and `FrictionTests.cs`, which the plan's file list doesn't include, because the Desk and friction wording changed. | 122668 | f781abf3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Files left by a refused or failed run are not recorded   Still so from the last review, and the author says it was left undone. In `StepTools.CallAsync`, `_leftBehind` is added to only after the command itself has run. Where the listing command that counts a selection's tests writes files and the selection is then over the limit, or where the runner throws, the call returns before that. Those files then count as the author's in the next call's `before`, and are committed. It was so before this change. `SAL-PL-80d` warns from the same record, so it would say nothing of them either. - follow-up: A failed attempt still says "wrote outside the scope"   Still so from the last review, and outside the step's line, which speaks only of files put back. Where a command's file ends the attempt, the Driver logs `ScopeViolation` with every path a command left. `Desk.cs` then says "Wrote outside where it may", `Friction.cs` says "wrote outside the write scope" and the page flags the file "Out of scope", also for a file inside the scope. The step's own result gives the right reason. - follow-up: Un-ignoring a command's output makes it the author's   Read from the code, not run. In `StepTools.CallAsync`, `hidden` is empty where the call changed nothing git shows and no earlier call left anything. So an ignored file that such a command wrote is not recorded. If the author later takes away the rule that ignores it, the file shows as changed, nothing says a command left it, and it is committed. It was so before this change, and needs an author that edits `.gitignore` after a command has run. - follow-up: An ignored file a command removed still ends the attempt   Read from the code, not run. `StepTools.LeftByCommands` asks `IgnoredFiles`, which lists only files that exist. Case: the author writes a new `src/out.txt`, a command deletes it, and the author then adds it to `.gitignore`. The path is in `Replaced` and not among the ignored files, so the attempt ends, though nothing of it could be committed. `architecture.md` says an ignored file ends nothing. `IRepository.WouldIgnore` answers for a path that does not exist. - follow-up: No test carries `ByCommand` from the log to the Desk   `DeskTests.A_file_a_command_left_is_not_said_to_be_written_outside_where_the_attempt_may` sets `PutBackByCommand` on the attempt by hand. The line in `TaskView.cs` that adds `x.ByCommand` to the attempt is right as read, but I found no test that would fail if it were lost, and the Desk would then again be told that a command's file was written outside the scope. Building that test's view from a log with a `FilesPutBack` event would hold both. - unverified: Not run against real git   The new tests use the simulated repository, and I did not run the process tier. Putting back a mix of ignore files, new files and committed files in one call was read in `GitSourceControl.PutBack` and not tried. | 273604 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,447 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,452 tests passed

## Tool calls

- implement attempt 1: `search_files` 49, `read_file` 44, `build` 1, `test` 2, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 17, `search_files` 14, `test` 1, `look` 4, 1 refused
- implement attempt 2: `read_file` 11, `search_files` 15, `build` 2, `test` 4, `report` 2
- review attempt 2: `read_file` 20, `search_files` 13, `build` 1, `test` 1, `look` 5, 2 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Budget

- stopped at twice its step's estimate: 587743 of 523294 weighted tokens

## What the human did

- raised the budget by 300000 weighted tokens

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at twice its step's estimate
- waited: the budget stop stood 1 min until it was acted on
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `send_report` refused once: "The title of finding 4 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 2: passed with findings: "- follow-up: Files left by a refused or failed run are not recorded   Still so from the last review, and the author says it was left undone. In `StepTools.CallAsync`, `_leftBehind` is added to only after the command itself has run. Where the listing command that counts a selection's tests writes files and the selection is then over the limit, or where the runner throws, the call returns before that. Those files then count as the author's in the next call's `before`, and are committed. It was so before this change. `SAL-PL-80d` warns from the same record, so it would say nothing of them either. - follow-up: A failed attempt still says "wrote outside the scope"   Still so from the last review, and outside the step's line, which speaks only of files put back. Where a command's file ends the attempt, the Driver logs `ScopeViolation` with every path a command left. `Desk.cs` then says "Wrote outside where it may", `Friction.cs` says "wrote outside the write scope" and the page flags the file "Out of scope", also for a file inside the scope. The step's own result gives the right reason. - follow-up: Un-ignoring a command's output makes it the author's   Read from the code, not run. In `StepTools.CallAsync`, `hidden` is empty where the call changed nothing git shows and no earlier call left anything. So an ignored file that such a command wrote is not recorded. If the author later takes away the rule that ignores it, the file shows as changed, nothing says a command left it, and it is committed. It was so before this change, and needs an author that edits `.gitignore` after a command has run. - follow-up: An ignored file a command removed still ends the attempt   Read from the code, not run. `StepTools.LeftByCommands` asks `IgnoredFiles`, which lists only files that exist. Case: the author writes a new `src/out.txt`, a command deletes it, and the author then adds it to `.gitignore`. The path is in `Replaced` and not among the ignored files, so the attempt ends, though nothing of it could be committed. `architecture.md` says an ignored file ends nothing. `IRepository.WouldIgnore` answers for a path that does not exist. - follow-up: No test carries `ByCommand` from the log to the Desk   `DeskTests.A_file_a_command_left_is_not_said_to_be_written_outside_where_the_attempt_may` sets `PutBackByCommand` on the attempt by hand. The line in `TaskView.cs` that adds `x.ByCommand` to the attempt is right as read, but I found no test that would fail if it were lost, and the Desk would then again be told that a command's file was written outside the scope. Building that test's view from a log with a `FilesPutBack` event would hold both. - unverified: Not run against real git   The new tests use the simulated repository, and I did not run the process tier. Putting back a mix of ignore files, new files and committed files in one call was read in `GitSourceControl.PutBack` and not tried."

## Files reported changed

- `docs/salon/manual/architecture.md`
- `docs/salon/manual/page.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Friction.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.UI/Components/FileTree.razor`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/FrictionTests.cs`
- `tests/Salon.Engine.Tests/OlderTaskTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
