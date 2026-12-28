---
task: 20261228-2029-assembled
address: SAL-TK-1095
workflow: assembled
stopped: gate
started: 2026-12-28T09:29:37Z
ended: 2026-12-28T09:40:42Z
branch: sal/tk-1095
base: 5c7c8836f8ce707968ecc46eced03440091e9586
tokens: 290702
by-model: claude-opus-5-6=79798, claude-sonnet-5-6=131106
budget: 0
---

# Task 20261228-2029-assembled

## Task

> SAL-TK-1083 gave authors the tool `run_check`, which runs one of the repository's checks by name. It works and is merged. Its review named three small gaps, which this task closes. The code was read for this brief, not run; line numbers may have moved.
>
> 1. A WRONG STATEMENT IN THE ACCOUNT OF A STEP'S TOOLS
> - `src/Salon.Core/ToolAccount.cs`, in `ToolsToday.Of`, about line 113: `ToolCommands.Available(config, runnable.Count > 0)` decides `ToolCondition.ProjectCommands` for every kind of step. Only an author is offered `run_check` (`Rights.ToolsOf`). So in a repository with no build, test or look command and one other check, a reviewer's account says that the condition holds, though the reviewer is offered no such tool.
> - Make the runnable checks count for an author only. The condition now also depends on the workflow, so its inputs (about line 138) should name `workflowInput` beside `configuration`.
> - The list of eligible tools is right already. An unreadable configuration must still leave the condition unknown (null).
> - Test: `tests/Salon.Engine.Tests/StepToolAccountTests.cs`. Its helpers `Explain` and `Holds`, and the test `An_old_log_with_no_calls_or_grants_leaves_the_offer_unknown_and_names_what_is_missing`, show how to ask for a condition from a `SavedTask` made by hand. Show that the condition holds for the author and not for the reviewer in such a repository.
>
> 2. TWO BEHAVIOURS THAT NO TEST HOLDS
> Both were read and found right. Add a test for each, and change the code only if a test shows a fault.
> - The longer time limit. `src/Salon.Engine/Driver.cs`, about line 3687, adds a second `ResourceQueue.CallWait` to the request's `ToolTimeout` where `run_check` is offered and a check it may run takes turns (`config.TakesTurns`). Without it, a provider could end a call that waited both for its turn and in the queue before its command had its full time. The test beside which this belongs is `With_a_queue_the_harness_waits_on_a_call_for_the_tools_time_and_the_calls_wait` in `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`. `The_author_of_a_plans_step_is_offered_run_check_only_where_the_repository_has_a_third_check` in `tests/Salon.Engine.Tests/RunCheckToolTests.cs` shows how to start a task whose author is offered the tool; its config needs `Alone` to hold the check's name. Assert that the author's request has the longer limit and the reviewer's has not.
> - The shared runs. `src/Salon.Engine/StepTools.cs`, about line 736, uses `CommandKinds.Check(name)` for a `run_check` call, so that the author's runs and the check step's inform each other's claim. The present test covers only a check that declares its claims. Test that a call for a check that declares none claims by a run kept for that check, and that the call's own run is kept under the same kind. `tests/Salon.Engine.Tests/SelectedClaimTests.cs` shows how to write kept runs, give a run a measured usage and read what was claimed.
>
> 3. DOCUMENTS THAT LEAVE run_check OUT
> `docs/salon/manual/workflows.md`, under "Files and tools", describes the tool rightly and needs no change. Make these agree with it:
> - `docs/salon/manual/architecture.md`, "Where a step may write": the paragraph that begins "Before a `build`, `test` or `look` call runs its command", and the first item of the list after it, on files a call left.
> - `docs/salon/manual/architecture.md`, the row "stopped" in the table of friction kinds, which speaks of "a file that a `build`, `test` or `look` call left".
> - `docs/salon/manual/architecture.md`, "Sharing the machine", the paragraph that begins "A check marked `alone` or `landing` also never runs beside another run of itself": say that an author's `run_check` call of a check marked `alone` takes the same turns, and stops waiting after as long as a call waits in the queue. `run_check` does not take a check marked `landing`.
> - `docs/salon/concepts/SAL-CN-6-claim.md`, the first sentence under "Rules": add a `run_check` call, and say that it claims as the check it names and shares that check's measured runs.
>
> DONE WHEN
> - The three new tests pass. For the longer time limit, and for the reviewer's account, say in your report that the test fails without the code it guards: take the code out, run the test, put the code back, and give both results.
> - The four passages agree with "Files and tools" in `workflows.md`.
> - The build and tests pass.
> Any temp folder a new test makes uses the shared self-deleting `TempFolder` in `tests/Salon.Engine.Tests/TempFolder.cs`, never `Directory.CreateTempSubdirectory`.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The three `run_check` gaps are closed. The build passes, and so does a selected run of 99 tests, including the three new ones. The full `build` and `test` checks are left to the workflow.  **1. The wrong statement about a reviewer's tools.** In `src/Salon.Core/ToolAccount.cs`, the other checks `run_check` can run now count towards project commands for an author only. That condition now lists the workflow as an input beside the configuration. An unreadable configuration still leaves it unknown.  **2. The two untested behaviours.** Both work as written, so I added tests and changed no code.  **3. The documents.** All four passages now mention `run_check` and match "Files and tools" in `workflows.md`. That is three in `docs/salon/manual/architecture.md` (the first covering both the paragraph and its list item) and one in `SAL-CN-6-claim.md`.  **Each test fails without the code it guards.** I removed all three pieces, ran the three tests (all failed), put the code back and ran them again (all passed).  \| Test \| Code removed \| Without it \| With it \| \|---\|---\|---\|---\| \| `A_check_beside_build_and_test_gives_project_commands_to_an_author_and_not_to_a_reviewer` \| the author-only condition \| fails: author and reviewer were `(True, True)`, expected `(True, False)` \| passes \| \| `The_harness_waits_on_a_call_for_a_checks_turn_too_only_where_run_check_may_take_one` \| the second `CallWait` in `Driver.cs` \| fails: time limit 9 minutes, expected 14 \| passes \| \| `A_check_that_declares_no_claim_is_claimed_for_by_its_kept_runs_and_the_call_adds_to_them` \| the check's run kind in `StepTools.cs` \| fails: claimed 334 MB, expected 250 \| passes \|  I did not run the process-tier tests, as nothing here changes what starts git, salon or a server. | 131106 | 0e67e4a1 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Account test's name says the opposite of its scene   tests/Salon.Engine.Tests/StepToolAccountTests.cs: `A_check_beside_build_and_test_gives_project_commands_to_an_author_and_not_to_a_reviewer` sets up a repository whose only check is `web`, with no build, test or look command. That absence is what makes the reviewer's condition false. With a build or test command the condition would hold for both steps, so a reader who takes the name literally is misled. A name such as `A_repository_whose_only_command_is_another_check_gives_project_commands_to_an_author_and_not_to_a_reviewer` would fit. What the test asserts is right. - follow-up: Two edited paragraphs were not rewrapped   One line in each runs past the width of the lines around it: docs/salon/concepts/SAL-CN-6-claim.md, "runs. Each such command waits in one queue … until it is first and its", and docs/salon/manual/architecture.md, in the first list item of "Where a step may write", "it. The rest of the work is kept, … which of them a command left." This affects the source only, not the rendered text. | 159596 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,492 tests passed

## Tool calls

- implement attempt 1: `search_files` 19, `read_file` 11, `test` 3, `build` 1
- review attempt 1: `read_file` 11, `search_files` 8, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Account test's name says the opposite of its scene   tests/Salon.Engine.Tests/StepToolAccountTests.cs: `A_check_beside_build_and_test_gives_project_commands_to_an_author_and_not_to_a_reviewer` sets up a repository whose only check is `web`, with no build, test or look command. That absence is what makes the reviewer's condition false. With a build or test command the condition would hold for both steps, so a reader who takes the name literally is misled. A name such as `A_repository_whose_only_command_is_another_check_gives_project_commands_to_an_author_and_not_to_a_reviewer` would fit. What the test asserts is right. - follow-up: Two edited paragraphs were not rewrapped   One line in each runs past the width of the lines around it: docs/salon/concepts/SAL-CN-6-claim.md, "runs. Each such command waits in one queue … until it is first and its", and docs/salon/manual/architecture.md, in the first list item of "Where a step may write", "it. The rest of the work is kept, … which of them a command left." This affects the source only, not the rendered text."

## Files reported changed

- `docs/salon/concepts/SAL-CN-6-claim.md`
- `docs/salon/manual/architecture.md`
- `src/Salon.Core/ToolAccount.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Engine.Tests/PromptAndScratchTests.cs`
- `tests/Salon.Engine.Tests/RunCheckToolTests.cs`
- `tests/Salon.Engine.Tests/StepToolAccountTests.cs`
