---
task: 20261225-1747-reviewed-2
address: SAL-TK-887
workflow: reviewed
steps: SAL-PL-85h
stopped: reviewed
started: 2026-12-25T06:47:58Z
ended: 2026-12-25T07:15:38Z
branch: sal/tk-887
base: 05a7d5588c29a7f3e4702c7976d19558fb63b8e7
tokens: 498237
by-model: claude-opus-5-6=140010, claude-sonnet-5-6=218217
budget: 0
---

# Task 20261225-1747-reviewed-2

## Task

> A later step, SAL-PL-85j, will let an author that was sent back go on in the session it had. This step writes only the words such an author is given. Nothing calls the new method yet, and the driver is not changed.
>
> Start here:
> - `src/Salon.Core/PromptBuilder.cs`, `Build`: the whole prompt, with authors' and reviewers' sections interleaved. `LastAccount`, `SentBack`, `RetryNotes`, `PutBack` and `ProjectBoard` are its parts.
> - `src/Salon.Core/Texts/last-account.md`: how an author is told today that its last message takes the place of the one before.
> - `src/Salon.Core/Texts.cs`: `Fill` refuses a value that is missing or not used. `PutBack` shows how paths are fenced, as they are an agent's words.
>
> Settled:
> - The method is defined by what it leaves out. Have both methods share one body, so that a section added to `Build` later reaches a continued author unless someone leaves it out on purpose. Two reviews of the plan found sections that a list of contents had missed.
> - What `Build` gives today does not change, for any step.
> - "The instructions for the tools" are everything under `if (tools is not null)`, "Naming the task" to "Running things", and the standing words on the board's tools (`BoardTools.StepStanding()`). The board's posts themselves stay, and where there are none the board's heading goes too. The section "A new concept" goes with the addresses.
> - These stay, though they may repeat: the files the plan lists, where the step may write, commits, time and the results of input steps.
> - The method is for author steps only.
> - The caller passes the files that differ from what the author left, and whether the session was compressed. The list may be empty, and the words must then still read right.
> - For a compressed session: `Build`'s whole prompt, "Your account last time" included, and then the template's words.
>
> Tests: `ContinuedPromptTests.cs` in `tests/Salon.Core.Tests` is new. Copy `Implement`, `State`, `Finished` and `Checked` from `PromptTests.cs`, with `A_retry_after_a_failed_check_names_the_check_and_shows_what_it_printed` for the send-back, and `Post` from `StepBoardPromptTests.cs` for the board. Beside the tests the step's line names, hold that each part the line leaves out is absent, and that a section `Build` gives an author otherwise is present. `TextRulesTests` and `TextsTests` check every template, the new one too.
>
> Quote `continued-attempt.md` whole in your last message: the person reads it there at a gate.
>
> The step's line, as the user approved it: **Words for a continued author.** `PromptBuilder` gains a second method for an author going on in its session. The method leaves out of the whole prompt only the standing text, the role, the context files, the task, the plan's and concept's addresses, the instructions for the tools and for the report, and the text under "Your account last time". Every other part that `Build` gives an author is given as now, among them the notes, why the work was sent back with its failed checks, files put back, a conflict, a stop at its time, answers, the board's posts, input results, commits and the time. A template `src/Salon.Core/Texts/continued-attempt.md` adds what is new: the files that differ from what the author left (passed in by the caller), that the scratch folder is empty and nothing built before is there, that the author must describe its change and report again, and that its new last message takes the place of the one before and must stand whole. Where the caller says the session was compressed, the method gives the whole prompt, the last account included, and the template's words. Tests catch a send-back reason left out, a board post made since the last attempt left out, and a compressed author not given its task or its last account. The account quotes the template whole.
>
> This is step SAL-PL-85h of the plan in docs/salon/plans/SAL-PL-85-persistent-implementers.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `PromptBuilder` now has a second method, `BuildContinued`, that writes the words for an author going on in its session, and I ticked SAL-PL-85h. Nothing calls it yet, and the driver is unchanged.  **What it does** - `Build` and `BuildContinued` share one body, so a section added later reaches a continued author unless someone leaves it out on purpose. What `Build` gives is meant to be unchanged. - A continued author is not given the standing text, role, context files, task, the plan's and concept's addresses, the tool and report instructions, or "Your account last time". It still gets the board's posts, without the words on the board's tools. - With a compressed session it gets `Build`'s whole prompt and then the template. - It refuses a step that is not an author's.  **The template, `src/Salon.Core/Texts/continued-attempt.md`, whole**  ```markdown ## You continue in your session  You continue this step in the session that you had. Salon made your working copy again.  The files that differ from what you left:  {{files}}  Before you rely on what you remember of a listed file, read the file again.  Your scratch folder is empty. Your working copy contains nothing that was built before.  Each attempt needs its own description of the change and its own report:  - Where you have a change for salon to commit, describe the change again. - Where you are asked for a report, send the report again.  Your new last message takes the place of the one before. Make the new last message stand whole. Say all that is true of the work now, not only what changed. ```  `{{files}}` is one path per line inside a fence, or `None.` when no file differs. Every file is listed; the list of files salon put back stops at 40, but here an unnamed file could leave the author relying on stale memory.  A compressed author reads the "new last message" instruction twice: once under its last account and once in the template.  **Checks** The build passes. I ran the new tests and the related prompt, text and architecture test classes: 172 passed, none failed. I changed only the three files the plan lists, apart from the plan tick.  **Left for SAL-PL-85j** - For a delegated task, the driver adds the limits on what it may write after `Build`'s prompt. `BuildContinued` does not include them, so the driver must add them for a continued author too. I posted this to the plan's owner. - `architecture.md` still says every attempt starts with no memory of another. That stays true until SAL-PL-85j, whose plan line already covers the change.  **Not verified** No agent has been given these words in a real session. | 126148 | b7fe0084 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Compressed test passes without the template's words   tests/Salon.Core.Tests/ContinuedPromptTests.cs, `A_compressed_author_is_given_the_whole_prompt_and_then_what_is_new`. Its last assertion is `Assert.EndsWith(prompt[whole.Length..], Continued(...))`. If `BuildContinued` returned only `Build`'s prompt for a compressed session, `prompt[whole.Length..]` would be the empty string, every string ends with that, and the test would pass. No other test passes `compressed: true` to `BuildContinued`, so nothing catches the template's words being left out for a compressed author, though the task settles that they follow the whole prompt and the test's name says so. Assert something of the added part directly, for instance that what follows `whole` holds the heading `## You continue in your session` and the fenced `src/a.cs`. This was found by reading; the reviewer cannot edit the code to run it. - to fix: "Every section" test sets up only four that stay   tests/Salon.Core.Tests/ContinuedPromptTests.cs, `A_continued_author_is_given_every_section_but_those_its_session_holds`. The comparison of headings can only see sections that `Build` gives in the state it is handed. That state yields four that stay: why it was sent back, where it may write, the board and the commits. It has no note, retry note, files put back, conflict, time-out, answered question, input result, listed files or `config` (so no Time section). The `Continued` helper never passes `config` or `listedFiles` at all. So a continued author losing its notes, a conflict, its answers, input results or the time, or `BuildContinued` failing to hand on `listedFiles` or `config`, would pass every test, while the step's line names most of these as given as now and the test's name claims every section. Give the state and the call those parts, so that the one existing comparison covers them; no further tests are needed. The code itself does give them today, as read in `Prompt`. - follow-up: SAL-PL-85j must add a delegated task's limits itself   `Driver.Prompted` (src/Salon.Engine/Driver.cs:3659-3667) appends `authority.Told()` after `PromptBuilder.Build`, and sets `Territory` to null for a delegated task. `BuildContinued` holds neither, rightly, as the driver is outside this step. SAL-PL-85j has to route the continued prompt through the same place, or a continued author of a delegated task loses what bounds its writing. The author says it told the plan's owner; the post was not checked. - unverified: No model has been given the continued words   Nothing calls `BuildContinued` yet, so how an author in a resumed or compressed session acts on continued-attempt.md has not been seen. This includes a compressed author reading the instruction on its last message twice, once under its last account and once in the template. | 144464 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `PromptBuilder` now has a second method, `BuildContinued`, which writes the words for an author going on in its session. SAL-PL-85h is ticked. Nothing calls the method yet, and the driver is unchanged.  **What it does** - `Build` and `BuildContinued` share one body, so a section added later reaches a continued author unless someone leaves it out on purpose. What `Build` gives is meant to be unchanged. - A continued author is not given the standing text, role, context files, task, the plan's and concept's addresses, the tool and report instructions, or "Your account last time". - It still gets the board's posts, without the words on the board's tools. - With a compressed session it gets `Build`'s whole prompt and then the template. - It refuses a step that is not an author's.  **The template, `src/Salon.Core/Texts/continued-attempt.md`, whole**  ```markdown ## You continue in your session  You continue this step in the session that you had. Salon made your working copy again.  The files that differ from what you left:  {{files}}  Before you rely on what you remember of a listed file, read the file again.  Your scratch folder is empty. Your working copy contains nothing that was built before.  Each attempt needs its own description of the change and its own report:  - Where you have a change for salon to commit, describe the change again. - Where you are asked for a report, send the report again.  Your new last message takes the place of the one before. Make the new last message stand whole. Say all that is true of the work now, not only what changed. ```  `{{files}}` is one path per line inside a fence, or `None.` when no file differs. Every file is listed. The list of files salon put back stops at 40, but here an unnamed file could leave the author relying on stale memory. A compressed author reads the "new last message" instruction twice: once under its last account and once in the template.  **Mended after review** Both fixes are in `ContinuedPromptTests.cs`: - The compressed-session test now looks for the template's heading and the fenced file after `Build`'s prompt, so leaving the template out fails it. - The "every section" test now also sets up notes, retry notes, listed files, files put back, a conflict, a time-out, a question, an input result and the time. A temporary check showed each of these appears in the continued prompt.  **Checks** The build passes. I ran `ContinuedPromptTests`, `PromptTests`, `TextRulesTests`, `TextsTests`, `StepBoardPromptTests` and the classes matching `ArchitectureTests`: 137 passed, none failed. The step changes only the three files the plan lists, apart from the plan tick.  **Left for SAL-PL-85j** - For a delegated task, the driver adds the limits on what it may write after `Build`'s prompt. `BuildContinued` does not include them, so the driver must add them for a continued author too. I posted this to the plan's owner (post 163). - `architecture.md` still says every attempt starts with no memory of another. That stays true until SAL-PL-85j, whose plan line already covers the change.  **Not verified** No agent has been given these words in a real session. | 92069 | 815d2224 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: SAL-PL-85j must add a delegated task's limits itself   `Driver.Prompted` (src/Salon.Engine/Driver.cs:3660-3667) sets `Territory` to null for a delegated task and appends `authority.Told()` after `PromptBuilder.Build`. `BuildContinued` holds neither, rightly, as the driver is outside this step. SAL-PL-85j has to route the continued prompt through the same place, or a continued author of a delegated task is told the wrong bounds on its writing. The plan's line for SAL-PL-85j does not name this. The author says it posted it to the plan's owner (post 163); I could not read the post. - unverified: No model has been given the continued words   Nothing calls `BuildContinued` yet, so how an author in a resumed or compressed session acts on src/Salon.Core/Texts/continued-attempt.md has not been seen. A compressed author is told twice that its last message takes the place of the one before: under its last account and in the template. The two agree. | 135556 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `B8ECC5D56FFAD58E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,912 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,912 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 14, `list_files` 2, `build` 1, `test` 1, `plan_step` 1, `post` 1
- review attempt 1: `read_file` 8, `search_files` 8, `test` 1, 1 refused
- implement attempt 2: `search_files` 8, `read_file` 8, `test` 3, `report` 1, `build` 1, `read_board` 1, 1 refused
- review attempt 2: `read_file` 9, `test` 1, `search_files` 6

## Loops

- review back to implement, iteration 1

## Friction

- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-PL-85j must add a delegated task's limits itself   `Driver.Prompted` (src/Salon.Engine/Driver.cs:3660-3667) sets `Territory` to null for a delegated task and appends `authority.Told()` after `PromptBuilder.Build`. `BuildContinued` holds neither, rightly, as the driver is outside this step. SAL-PL-85j has to route the continued prompt through the same place, or a continued author of a delegated task is told the wrong bounds on its writing. The plan's line for SAL-PL-85j does not name this. The author says it posted it to the plan's owner (post 163); I could not read the post. - unverified: No model has been given the continued words   Nothing calls `BuildContinued` yet, so how an author in a resumed or compressed session acts on src/Salon.Core/Texts/continued-attempt.md has not been seen. A compressed author is told twice that its last message takes the place of the one before: under its last account and in the template. The two agree."

## Files reported changed

- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Core/Texts/continued-attempt.md`
- `tests/Salon.Core.Tests/ContinuedPromptTests.cs`
