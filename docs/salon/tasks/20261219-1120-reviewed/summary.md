---
task: 20261219-1120-reviewed
address: SAL-TK-606
workflow: reviewed
steps: SAL-PL-54h
stopped: reviewed
started: 2026-12-19T00:20:51Z
ended: 2026-12-19T00:42:08Z
branch: sal/tk-606
base: a3435696bb366587c5a7fe044844621dc1668421
tokens: 248075
by-model: claude-opus-5-5=62473, claude-sonnet-5-5=123129
budget: 0
---

# Task 20261219-1120-reviewed

## Task

> `salon explain <task> <step> [--attempt <n>] [--role]` is built and documented. Reviews found behaviour with no test and one wrong heading. This step adds those tests and corrects the heading. Change other code only where a test shows it wrong.
>
> Read first: `src/Salon.Cli/ExplainCommand.cs`, `src/Salon.Core/StepExplanation.cs` (`UsedBy`, around line 288), `src/Salon.Core/StepSelection.cs` (`Select`, around lines 57-87), `src/Salon.Core/ToolAccount.cs` (`ToolsToday.Of`). Put command tests beside `tests/Salon.Engine.Tests/ExplainCommandTests.cs` and follow its way of running the command in-process. Pure selection tests go with the existing Core tests.
>
> **Tests to add**
> 1. Recorded uses. `UsedBy` is private, so test through the explanation or the command's output and leave it private. Each of these events shows as a recorded use of its tool, under its own start, and not as a call: `TaskNamed` (`name_task`), `ChangeDescribed` (`describe_change`), `ReportSent` (`send_report`), `FrictionReported` (`report_friction`), `QuestionAsked` and `ChoicesOffered` (the two question tools), and a blocked `StepFinished` (`cannot_do`). Check that the events' own text (the name, description, finding, friction, question or reason) is not printed.
> 2. The naming window in `StepSelection.Select`. `TaskNamed` carries no step id. It belongs to the first provider step's attempt 1, before that attempt's `StepFinished`. Show that it is given there, and that it is not given to attempt 2, to a later agent step, or to attempt 1 when it was logged after that attempt finished. Include two starts under number 1, with the naming under the start in whose window it falls.
> 3. A Desk-assembled workflow, made through `Assembly.Build`. The output has the line `Source: the Desk assembled the workflow for this task...` and does not have the generic unknown-source gap. A workflow that was not assembled shows the reverse.
> 4. The notes that the refused-files list is not the driver's whole decision (`LoggedPaths`, around lines 361-392): one for a Specialist drafting task (exactly one definition file), one for a task whose logged paths include its plan's document (judged by path only). Check each note appears for its own case, and that an ordinary task shows neither.
>
> **Heading to correct**
> `ExplainCommand.Today`, around line 344, prints `Tools, for a start made now:` for a step with no start. `ToolsToday.Of` judges such a step with the attempt number missing, so `name_task` can be undecided. Change the heading to say that the step has no start and that the attempt number is not known. Keep `ToolsToday.Of` as it is: `docs/salon/manual/architecture.md` (around line 266) already describes it correctly. Test the new heading on the unstarted first agent step of an unnamed task, with `name_task` shown as undecided. If `docs/salon/manual/commands.md` quotes the old heading, correct it there.
>
> **Worked comparison**
> `StepToolAccountTests.Eligibility_today_is_what_reaches_the_provider` compares the captured list with the eligible list but states no names. `docs/salon/plugin-design.md`, "A worked comparison" (around line 285), lists twelve: delete, build, test, report, name_task, cannot_do, describe_change, plan_step, send_report, report_friction, fetch, read_log. For the case the document describes (attempt 1 of `write`, `CallsTools` alone), assert the names in the captured request, in order, as literals. Also assert the document's other two claims: attempt 2 has the same list without `name_task`, and a provider that cannot take tools gets an empty list. Take the expected names from the document and the actual ones from the captured request. If they differ, the captured request is right: correct the document. Then make the document's wording say that the test asserts the names.
>
> All tests are first tier, in the simulated repository, with no live agent, real git or new process. Write only within `src/Salon.Core/**`, `src/Salon.Engine/**`, `src/Salon.Cli/**`, `tests/Salon.Core.Tests/**`, `tests/Salon.Engine.Tests/**`, `docs/salon/manual/commands.md`, `docs/salon/manual/architecture.md` and `docs/salon/plugin-design.md`.
>
> Done when each point above has a test that would fail without the behaviour it covers, the heading is corrected, the build and all tests pass, and the result names any code that a test showed to be wrong.
>
> The step's line, as the user approved it: **Test and correct explain's output.** Add the in-process tests the review of e found missing. Cover `StepExplanation.UsedBy`, showing naming, describe_change, reports, friction, questions and cannot_do as recorded uses. Cover the rule in `StepSelection.Select` that gives `TaskNamed` to the first agent step's first attempt. Run `salon explain` on a Desk-assembled workflow and check the assembled-source line. Run it on drafting and plan-document tasks and check the notes that the refused-files list is partial. In `ExplainCommand.Today`, the heading for a step with no start says the tools are for a start made now, but they are judged with the attempt number missing. Make the heading say that, and test it. In the provider boundary test, assert the captured tool names that the worked comparison in `docs/salon/plugin-design.md` lists, and correct the document if they differ. Change other code only where a test shows it wrong.
>
> This is step SAL-PL-54h of the plan in docs/salon/plans/SAL-PL-54-explain-the-present-system.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The missing `explain` tests for `SAL-PL-54h` are added and the heading is corrected. The selected classes (`ExplainCommandTests`, `StepSelectionTests`, `StepToolAccountTests`) pass, 40 tests with none skipped.  **Heading:** a step with no start now prints `Tools, for a step with no start, its attempt number not known:`. `commands.md` did not quote the old heading, and `ToolsToday.Of` is unchanged.  **Tests added:** - **Recorded uses:** all seven events show as `Used:` lines under their own start, with no `Called:` line, and none of their text is printed. - **Naming window:** `TaskNamed` goes only to the first agent step's first attempt, before it finishes. With two starts under number 1, it goes to the one it was logged in. - **Assembled workflow:** it shows the assembled-source line and no unknown-source gap, and a workflow that was not assembled shows the reverse. - **Refused-files notes:** the drafting task and the plan task each show only their own note, and an ordinary task shows neither. - **Unstarted step:** the new heading appears, with `name_task` undecided. - **Worked comparison:** the captured names matched the twelve in `plugin-design.md`. The test now asserts them, along with the second attempt's list and the empty lists. The document's wording says so.  **Code shown to be wrong:** none. The only code change is the heading.  **One thing I noticed:** the note about the plan's document appears for any plan task with logged files, even if none of them is the document. The statement is still true, so I left it and listed it as a follow-up.  I did not run the whole suite or the process tier; salon's checks run the first tier after this step. I didn't break the code on purpose to watch each new test fail. | 123129 | 295322a5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Plan-document note shows where no document was logged   `ExplainCommand.LoggedPaths` prints "the plan's document is judged by its path only" whenever `Writing.Plan` is not null and the attempt logged any file, even if none of those files is the plan's document. The sentence stays true, but says nothing about the files listed. `A_plans_task_says_its_document_is_judged_by_path_only` covers only a task that did log the document, so nothing pins the other case. Either show the note only where the document is among the logged paths, or decide that it belongs on every plan task. This step was told to change code only where a test shows it wrong, so it need not be settled here. | 124946 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,735 tests passed

## Tool calls

- implement attempt 1: `read_file` 13, `search_files` 11, `list_files` 1, `test` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 9, `search_files` 1, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 14 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Plan-document note shows where no document was logged   `ExplainCommand.LoggedPaths` prints "the plan's document is judged by its path only" whenever `Writing.Plan` is not null and the attempt logged any file, even if none of those files is the plan's document. The sentence stays true, but says nothing about the files listed. `A_plans_task_says_its_document_is_judged_by_path_only` covers only a task that did log the document, so nothing pins the other case. Either show the note only where the document is among the logged paths, or decide that it belongs on every plan task. This step was told to change code only where a test shows it wrong, so it need not be settled here."

## Files reported changed

- `docs/salon/plugin-design.md`
- `src/Salon.Cli/ExplainCommand.cs`
- `tests/Salon.Core.Tests/StepSelectionTests.cs`
- `tests/Salon.Engine.Tests/ExplainCommandTests.cs`
- `tests/Salon.Engine.Tests/StepToolAccountTests.cs`
