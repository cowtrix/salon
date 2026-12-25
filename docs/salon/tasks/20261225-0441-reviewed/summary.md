---
task: 20261225-0441-reviewed
address: SAL-TK-846
workflow: reviewed
steps: SAL-PL-80d
stopped: reviewed
started: 2026-12-24T17:41:51Z
ended: 2026-12-24T18:03:54Z
branch: sal/tk-846
base: 5a4108501df0fb4cd6159f3dd3a7474960ac48a5
tokens: 646266
by-model: claude-opus-5-6=203255, claude-sonnet-5-6=239756
budget: 0
---

# Task 20261225-0441-reviewed

## Task

> **What is wanted.** A `build`, `test` or `look` call may leave changed files in the working copy. Salon puts them back at the end of the attempt, and in some cases ends the attempt. An author once made 33 files that way, was told so only after the list of paths, and went on as if the files would be kept. After this step the warning comes first, is short, says what to do, and is repeated by every such call until the files are dealt with. The step's line gives every rule. The reasons are in `docs/salon/plans/SAL-PL-80-copy-and-move-files.md`, under "Decided" (the item on choice 146) and "The author's choices". Both are settled.
>
> Nothing below was built or run, only read. The places named are a start, not a limit on where to look.
>
> **Where to start**
>
> - `src/Salon.Engine/StepTools.cs`, `LeftByCommands(changedPaths)`: the one place that decides what commands left (`Calls`, `Paths`) and which of it ends the attempt (`Ends`, each path with why). `Driver.cs` asks it at the end of the attempt. Ask the same method for the warning, with the paths git reports as changed after the call, and write no second rule.
> - `Describe` in the same file builds the answer. It holds the old sentence, "If they are as it left them when you finish, the attempt is discarded.", which goes. The sentence is also no longer true. The list of what this call changed may stay where it is, after the warning.
> - `CallAsync` in the same file: `Describe` is called at the end of a call that ran, after `_leftBehind` has been added to.
> - `src/Salon.Core/PromptBuilder.cs`: the passage "A file you create or change elsewhere is put back as it was", and the list of tools that begins with "- Use `edit_file` for all edits", are where an author is told of files and tools. The new sentence is only for an author that is offered `build`, `test` or `look`. The same file already tests for those three tools where it speaks of time waited in the queue.
> - `docs/salon/manual/workflows.md`, under "Check reports", the paragraph that begins "A `build` or `test` call answers with how it ended". The passage on `look` is not this step's.
>
> **Easy to miss**
>
> - The warning is about the whole attempt, not about this call. A call that changed nothing still warns of what an earlier call left. That case is the reason for the step.
> - The answer has two forms, with a report and without, and `look` has its own first line. The warning is first in each, also where the command failed or was stopped at its time.
> - `Ends` gives its reason as a sentence. The advice differs by reason: "write the file again" is only for a file the author had written or removed before the command changed it (`LeftBehind.Replaced`). A protected file and the plan's document cannot be mended that way, so do not tell the author to.
> - Some left files may end the attempt while others are only put back. The answer must then say the right thing of each.
> - Five paths and a count is the limit for the files that end the attempt too, so that the warning stays short. Put those first.
> - Whether the step may write `.gitignore` is a question for `_outsideScope`, which knows the scope and the protected paths.
> - A reviewer's left file ends its step, and a reviewer is offered neither `delete`, `edit_file`, `copy`, `move` nor `.gitignore`. Name to an author only tools that its step is offered (`Names`).
> - `_leftBehind` can also hold files that git ignores. `LeftByCommands` leaves these out of what is changed. Check that no ignored file is warned of.
> - A command is still refused while a file outside the scope is changed. That refusal stays as it is.
>
> **Tests**
>
> - `tests/Salon.Engine.Tests/LookToolTests.cs`, `What_the_served_page_wrote_in_the_worktree_is_noted_as_left_by_the_look`: calls the tools directly through `Make` and reads the text of the answer. This is the shortest pattern for the warning's words.
> - `tests/Salon.Engine.Tests/ToolsTests.cs`: `A_file_a_command_leaves_is_put_back_and_the_rest_of_the_authors_work_is_committed`, `A_command_over_what_may_not_be_put_back_alone_still_ends_the_attempt`, `A_file_of_the_authors_that_a_command_rewrote_and_the_author_then_ignored_ends_nothing`, `A_reviewers_command_that_leaves_a_file_still_fails_the_review` and `Output_that_git_ignores_is_no_ones_concern` each set up one of the cases, with `SimulatedChecks`, `checks.Table.Does("leave", …)` and, where the author acts between calls, `CopyToolTests.Run`. `WithIgnoreFileInScope` is a workflow whose author may write `.gitignore`.
> - `tests/Salon.Core.Tests/PromptTests.cs` for the sentence: given to an author with a command tool, and not to an author without one or to a reviewer.
>
> **Not in this step**
>
> - What is put back, and what ends an attempt: done in `SAL-PL-80c`.
> - Recording files of a call that was refused or could not be run: proposed for `SAL-PL-80f` and not yet approved. Leave it.
> - What `copy`, `move` and `delete` accept or refuse: `SAL-PL-80f`.
> - The page's timing in `LookToolTests.cs`, and the times and limits of `look` in `workflows.md`: plan `SAL-PL-77`.
>
> **Done when**
>
> - Every answer of a `build`, `test` or `look` call that ran begins with the warning while a file a command left is still there as left and not ignored, and has no warning otherwise. Tests cover: a later call that changed nothing; the file ignored, removed, and written again by the author; and a warning of the same length in lines for 6 files and for 40.
> - A test shows that following the advice works: the author deletes the left file, makes it again with a file tool, the next call does not warn, and the file is committed.
> - Tests cover the files that end the attempt, the advice to an author that may not write `.gitignore`, and a reviewer's warning.
> - The old sentence is gone from the code, the tests and the manual, and the passage in `workflows.md` states the new behaviour.
>
> The step's line, as the user approved it: **Warning first in command answers.** Every answer of a `build`, `test` or `look` call that ran begins with the warning while any file a command left in the attempt is still as the command left it and not ignored by git, also where this call changed nothing. The warning is short however many files there are: the count, at most five paths and how many more. The warning says that the files will not be kept and that salon puts them back at the end. Where `SAL-PL-80c` would end the attempt instead, the warning says that the attempt will be discarded and names those files. The warning says what to do: to keep a file, remove the file with `delete` and then make the file with `edit_file`, `copy` or `move`, and for build output, have git ignore the output. Where the author had written the file before the command changed it, the warning says to write the file again. The advice on `.gitignore` is given only where the step may write `.gitignore`, and a reviewer is offered none of these ways. The warning goes when the file is ignored, removed or written again by the author. The old sentence after the list of paths is gone. `PromptBuilder` tells an author that has a command tool, in one sentence, that salon does not keep a file a `build`, `test` or `look` call writes. The step updates the passage of `docs/salon/manual/workflows.md` that says what a `build` or `test` call answers. The tests copy those of `ToolsTests` and `LookToolTests`, and catch a later call over the same files that says nothing, a warning that grows with the number of files, and a warning still given after the files were ignored.
>
> This is step SAL-PL-80d of the plan in docs/salon/plans/SAL-PL-80-copy-and-move-files.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-80d` is built and ticked. Every answer of a `build`, `test` or `look` call that ran now begins with the warning while a file a command left is still as left and not ignored by git. The build and the selected first-tier tests passed.  When salon can put the files back and keep the rest, an author reads:  > WARNING: salon will not keep 40 files that commands left changed, and puts them back at the end of the attempt: src/made00.txt, …, src/made04.txt and 35 more. > To keep a file, remove it with `delete`, then make it with `edit_file`, `copy` or `move`. For build output, have git ignore it in `.gitignore`.  When the attempt would end instead, it says the attempt will be discarded and names those files first. It names at most five paths in all.  **What changed** - **Warning:** it is in `StepTools.cs` and asks `LeftByCommands` which files are left and which end the attempt, so there is no second rule. - **Old sentence:** "If they are as it left them…" is gone. The list of what the call changed still follows the warning. - **Prompt and manual:** an author with a command tool is now told that salon keeps no file a command writes, and `workflows.md` describes the warning.  **Choices to check** - The advice on keeping a file appears only if the step can itself remove one of them. For a protected file, the plan's document or a file outside the scope, salon would refuse, so it isn't suggested. - For a file the author had removed before a command made it again, the warning says to delete it again rather than write it. - If a command deletes a committed file, the general advice to use `delete` doesn't fit that file. Salon restores it at the end anyway.  I changed only files the plan lists for the step.  **Left over:** after a command leaves a file outside the step's scope, later commands are still refused, and `delete` can't remove the file. I left this as the task asked and reported it as a follow-up; I found it by reading the code, not by running it.  **Not verified:** I didn't run the process-tier tests (the change starts no new process), and no real agent has read the warning. | 168123 | ed497a16 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: "Write the file again" is refused by `edit_file`   `Warning()` in `src/Salon.Engine/StepTools.cs` tells an author whose own file a command rewrote only to "write the file again". Both real providers have `NeedsFileTools`, so the author's writer is `edit_file` (the Claude step runs with `--tools ""`). `StepFiles.Edit` refuses that write both ways. With `before` text, the disk no longer equals the text salon holds, which nothing refreshes after a command: "The file changed since the step read it." With an empty `before`, the path exists: "Cannot create this file." For a file the author had copied or moved there, `copy` and `move` refuse too, as the target exists. So the author follows the advice, is refused, and still loses the attempt. What works is `delete` and then making the file again, because `Delete` takes the path out of both `_leftBehind` and `_texts`. The warning names `delete` only where some other file is merely to be put back (`Mendable(back)`), not where the rewritten file is the only one.      Make the advice for this case say how to write the file again: remove it with `delete`, then make it with the offered tools, as the other sentence does. Say the same in the bullet of `workflows.md`.      No test catches this. `A_warning_of_a_rewritten_file_says_the_attempt_is_discarded_and_names_it_before_the_rest` checks only the words. The `made again` and `written again` rows of `Every_command_warns_of_a_left_file_until_it_is_ignored_removed_or_written_again` write with `bench.Write`, which is `File.WriteAllText` and no tool of the author's; the task's "Done when" asks for the file to be made again with a file tool. Make the file with `bench.Call("edit_file", path, "", text)`, assert the call was not refused, and add a row where the command had rewritten the author's own file, followed through to the commit. - to fix: `delete` advice also reads as for a protected file   Where a command left both a protected file (or the plan's document) and an ordinary file in the scope, `Warning()` names the protected file first, then the other, and ends with "To keep a file, remove it with `delete`, then make it with …". Nothing limits that sentence to the second group, so it reads as a way to mend the protected file, which `delete` refuses. The task says not to tell the author that, and that the answer must say the right thing of each where both kinds are left. Tie the sentence to the files it fits, for example "To keep one of the other files, …" where some files end the attempt. `A_warning_of_a_protected_file_advises_nothing_that_salon_would_refuse` leaves only the protected file, so it does not reach the mixed case. - follow-up: A file a command deleted cannot be remade by `edit_file`   Where a command deletes a text file that salon lists, `StepFiles` still holds its text. `edit_file` then refuses to create the file (`_texts.ContainsKey(path)`) and to change it (the file is not there), and `delete` refuses it as "not a file of the worktree". If the author had written that file, the attempt ends and neither tool mends it; only `copy` or `move` to the path would. The cause is in `StepFiles.Edit.cs`, which this step does not list. Found by reading, not by running. - unverified: The refusals of `edit_file` were read, not run   A reviewer may add no test, so the two refusals after a command's rewrite are taken from `StepFiles.Edit.cs` lines 77 to 96 and from the places that change `_texts` (`Add`, `Written`, `Deleted` and `Edit`), none of which is called after a command. The selected tests of `ToolsTests`, `LookToolTests`, `PromptTests`, `CopyToolTests`, `DeleteToolTests` and `TextRulesTests` passed. | 241054 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-80d` is built and ticked, and both review findings are fixed. The build passed and so did the whole first tier.  Every answer of a `build`, `test` or `look` call that ran now begins with the warning while a file a command left is still as left and not ignored by git. When salon can put the files back and keep the rest, an author reads:  > WARNING: salon will not keep 40 files that commands left changed, and puts them back at the end of the attempt: src/made00.txt, …, src/made04.txt and 35 more. > To keep a file, remove it with `delete`, then make it with `edit_file`, `copy` or `move`. For build output, have git ignore it in `.gitignore`.  When the attempt would end instead, the warning says it will be discarded and names those files first. It names at most five paths in all.  **What changed** - **Warning:** it is in `StepTools.cs` and asks `LeftByCommands` which files are left and which end the attempt, so there is no second rule. - **Old sentence:** "If they are as it left them…" is gone. The list of what the call changed still follows the warning. - **Prompt and manual:** an author with a command tool is told that salon keeps no file a command writes, and `workflows.md` describes the warning.  **Fixed after review** - **Rewritten file:** "write the file again" was refused by `edit_file`. The warning now says to remove the file with `delete`, if it is still there, then make it again. Tests follow this with the real tools through to the commit. - **Mixed case:** where some files end the attempt, the advice now reads "To keep one of the other files, …", so it no longer seems to apply to a protected file. - **Deleted file:** the review's follow-up was that `edit_file` could not remake a file a command had deleted. That made the advice fail, so I fixed it here, and a test covers it.  **A file the plan doesn't list:** I changed `src/Salon.Engine/StepFiles.Edit.cs` for the deleted-file fix. `edit_file` now creates a listed file that is no longer on disk.  **Choices to check** - The advice on keeping a file appears only if the step can itself remove one of them. For a protected file, the plan's document or a file outside the scope, salon would refuse, so it isn't suggested. - For a file the author had removed before a command made it again, the warning says to delete it again. - If a command deletes a committed file the author never touched, the general advice to use `delete` doesn't fit it. Salon restores it at the end anyway.  **Left over:** after a command leaves a file outside the step's scope, later commands are still refused, and `delete` can't remove the file. I left the refusal as the task asked and reported this as a follow-up. I found it by reading the code, not by running it.  **Not verified:** I didn't run the process-tier tests, as the change starts no new process, and no real agent has read the warning. | 71633 | ca87afed |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A file left outside the scope blocks every later command   Where a command leaves a file outside the author's scope, `CallAsync` in `src/Salon.Engine/StepTools.cs` refuses each later `build`, `test` or `look` with "Undo that before calling". `Delete` refuses that same file through `NotToBeRemoved`, and `edit_file` refuses it through the scope, so an author with only salon's tools cannot undo it. The plan keeps the refusal on purpose and this step was told to leave it, so the change is right not to touch it. A later step could let `delete` take a new file that is still as a command left it, or have the refusal say that the file cannot be undone. Found by reading, not by running. - follow-up: The advice does not fit a file a command deleted   Where a command deletes a committed file that the author never touched, `Warning()` still counts it among the files to be put back and says "To keep a file, remove it with `delete`, then make it with …". `delete` answers that it is not a file of the worktree. Nothing is lost: salon restores the file at the end, the first line of the warning says so, and `edit_file` can now make the file at once. The author named this case in the step's result. Adding "if it is still there", as the sentence on rewritten files has, would cover it. - unverified: No live agent has read the new warning   The wording was judged by reading it and through the simulated tests. Whether a real author now stops and deals with the files, which is the reason for the step, was not seen. I ran `ToolsTests`, `LookToolTests`, `PromptTests`, `CopyToolTests`, `DeleteToolTests` and `TextRulesTests` under the project's filter, and all passed; the process tier was not run. | 165456 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,471 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,474 tests passed

## Tool calls

- implement attempt 1: `read_file` 16, `search_files` 17, `build` 1, `test` 2, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 14, `search_files` 16, `test` 1, 7 refused
- implement attempt 2: `search_files` 15, `read_file` 6, `build` 1, `test` 2
- review attempt 2: `read_file` 11, `search_files` 9, `test` 1, 2 refused

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused 5 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- repeated: review attempt 1: `read_file` refused or broken off 3 times for the same selection: "src/Salon.Engine/StepTools.cs"
- refused: review attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: A file left outside the scope blocks every later command   Where a command leaves a file outside the author's scope, `CallAsync` in `src/Salon.Engine/StepTools.cs` refuses each later `build`, `test` or `look` with "Undo that before calling". `Delete` refuses that same file through `NotToBeRemoved`, and `edit_file` refuses it through the scope, so an author with only salon's tools cannot undo it. The plan keeps the refusal on purpose and this step was told to leave it, so the change is right not to touch it. A later step could let `delete` take a new file that is still as a command left it, or have the refusal say that the file cannot be undone. Found by reading, not by running. - follow-up: The advice does not fit a file a command deleted   Where a command deletes a committed file that the author never touched, `Warning()` still counts it among the files to be put back and says "To keep a file, remove it with `delete`, then make it with …". `delete` answers that it is not a file of the worktree. Nothing is lost: salon restores the file at the end, the first line of the warning says so, and `edit_file` can now make the file at once. The author named this case in the step's result. Adding "if it is still there", as the sentence on rewritten files has, would cover it. - unverified: No live agent has read the new warning   The wording was judged by reading it and through the simulated tests. Whether a real author now stops and deals with the files, which is the reason for the step, was not seen. I ran `ToolsTests`, `LookToolTests`, `PromptTests`, `CopyToolTests`, `DeleteToolTests` and `TextRulesTests` under the project's filter, and all passed; the process tier was not run."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Engine/StepFiles.Edit.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
