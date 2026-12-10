---
task: 20261211-0238-reviewed
address: SAL-TK-288
workflow: reviewed
steps: SAL-PL-21f.3
stopped: reviewed
started: 2026-12-10T15:38:19Z
ended: 2026-12-10T16:42:46Z
branch: sal/tk-288
base: 31482bcc93cd2bd7fbae425b9fbe0a5217cf0d8a
tokens: 382332
by-model: claude-opus-5-5=64799, claude-sonnet-5-5=252734
budget: 0
---

# Task 20261211-0238-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place; the rule is in AGENTS.md "What to test". This is the last part of the cut of fixed wording outside the page. Before cutting anything, read the plan's parts "The ten questions", "What stays, though it looks like a pin" and "How a deletion is checked".
>
> Already done (SAL-PL-21f.1 and f.2, merged): all of Salon.Core.Tests and Salon.Tools.Mcp.Tests, and DeskNotesStandingTests, OwnerNewsTests and DriverTests of Salon.Engine.Tests. See those commits and follow the same treatment; do not redo them.
>
> Scope: the rest of tests/Salon.Engine.Tests, all of tests/Salon.Host.Tests and tests/Salon.Providers.ClaudeCode.Tests. Leave tests/Salon.UI.Tests, tests/Salon.Eval.Tests and src/Salon.Eval alone.
>
> Remove: a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent. Where a test also has computed behaviour (a branch, limit, escape, quotation, fence, presence of a section), rewrite it to the headings' presence and the values the test supplied, and drop salon's sentences.
>
> Keep: everything "What stays" lists, among them strings code reads back, formats read across builds (including the provider's stream), tool names and parameters over MCP, the exact command line given to Claude Code (one per shape), and every test AGENTS.md names for an invariant. Each kept string says in the test what reads it; check by searching src/. Read each test and the code under it: the main risk is deleting a real test.
>
> Later steps handle constants, shape and removed things (SAL-PL-21g), fakes (h), moves off git (j, k, m), duplicates (r) and theory rows (s): do not do their work here.
>
> Done when `build` and `test` pass, every changed `process` or `slow` class has been run through the `test` tool's selection (the ordinary check runs only the first tier, and most of these classes are not in it), and your last message gives the report "How a deletion is checked" asks for: every test removed (file, name, question number, and the test that now catches the fault where it can still happen), every test merged, and counts before and after by tier, with the first tier's total from the `test` tool. If you can finish only part of the scope, split the part and say which files remain.
>
> The part's line: Cut the remaining fixed wording in the rest of `Salon.Engine.Tests`, in `Salon.Host.Tests` and in `Salon.Providers.ClaudeCode.Tests`, as step f says.
>
> This is part SAL-PL-21f.3 of step SAL-PL-21f of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Cut fixed wording outside the page.** In the test projects other than `Salon.UI.Tests` and `Salon.Eval.Tests`, a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent, is removed, and a test with computed behaviour as well is rewritten to the headings' presence and the supplied values. The part "What stays, though it looks like a pin" decides what is kept, and each kept string says in the test what reads it. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I cut only part of the scope. What I changed passes, and the build and first-tier tests pass.  **Plan:** `f.3` is now split. `f.3` holds what was built and is ticked, and the new `f.4` holds the rest.  **Tests removed** (all question 3, the expected value copies salon's own text):  \| File \| Test \| Tier \| What still catches a fault \| \|---\|---\|---\|---\| \| `StepLibraryTemplateTests.cs` \| `A_built_in_workflow_tells_each_agent_what_it_always_has` (5 rows) \| first \| Nothing needed: it only compared role text \| \| `AddressEngineTests.cs` \| `The_usage_says_a_task_is_named_by_its_id_or_its_address` \| process \| The exit code for a bad `decide` is checked by `A_refusal_before_the_task_is_in_hand_reaches_the_caller_with_its_own_exit_code` in `HandOffTests.cs` \| \| `SummaryAndCliTests.cs` \| `The_usage_lists_every_move_of_the_human` \| process \| Same test for the exit code. A move missing from the usage text is no longer caught \|  No tests were merged.  **Sentences cut from tests that stay:** they now check headings, tool bullets and the values each test supplies. - **Engine:** owner room, plan workflow, plan rewriting, tools, docs workflow, plan note, question answer, merge conflict, territory refusal, desk proposal and stopped-at-time tests. - **Host:** the Desk's first turn and the second-server refusal.  Three tests were renamed to match what they now check.  **Counts**  \| Tier \| Change in test methods \| Change in rows \| \|---\|---\|---\| \| first \| 1 theory fewer \| 5 fewer \| \| process \| 2 facts fewer \| none \| \| slow, live \| none \| none \|  The first-tier total from `test` is now 7762, all passing. By subtraction it was 7767 before. I did not count the whole suite by tier from source, so the report is short of that.  **Not run:** I did not run `CliTests` or `TaskAddressCliTests` as whole classes. Their only change is a deletion, and my attempt to run them was stopped at the 10-minute call limit. In `DeskProposalTests` and the Host classes, I confirmed the changed tests by name.  **Left for `f.4`:** - **Rest of `Salon.Engine.Tests`:** I searched it but did not judge most files. Likely candidates are in `OwnerMendTests`, `PlanBudgetTests`, `PlanTerritoryWriteTests`, `InterveningTests` and `CommandReportWordingTests`. - **Rest of `Salon.Host.Tests`:** mostly unread. - **`Salon.Providers.ClaudeCode.Tests`:** nothing changed. From a search, its strings look like computed results or the provider's stream format, which should be kept, but I haven't checked who reads them.  The task ran well past the step's 30 minutes, much of it waiting for a turn to run tests. I reported that wait as friction. | 252734 | bcc9e46a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Split: f.3 is now the part this task built (named Engine and Host tests) and f.4 holds the rest of Salon.Engine.Tests, the rest of Salon.Host.Tests and all of Salon.Providers.ClaudeCode.Tests. Together the two parts say what the old f.3 said and nothing more, and the brief allows a split. The ticked part is described by kind of test ('role texts, usage lines, owner standing text…') rather than by file, so 'built whole' can only be checked roughly. Of the fixed wording left in the named classes, what I found tells branches apart: Owner.Ended reasons, the conflict escalation reasons in PlanConflictTests, and the ToolsTests refusal. That is a reasonable thing to keep. - Removals checked against the code: the two usage-line tests (TaskAddressCliTests and CliTests) and the role theory in StepLibraryTemplateTests. All three pin fixed text that nothing reads back, and none is covered by 'What stays'. - Rewrites checked against PromptBuilder.cs, Owner.cs and Texts/. Each heading or value a rewrite still asserts really separates the branch it stands for. '## Your last attempt' appears only on the stopped-at-its-time branch (PromptBuilder.cs:146). '## Running things' appears in both the tools branch and the no-tools branch, so the added DoesNotContain("- `build`") checks are not vacuous. '## What you asked' is the heading of answers.md. In the owner's opening, `~~~` appears only through Fenced (the plan, the note and summaries), so the no-note and unreadable-note checks hold the branch. The conflict files appear in the reviewer's prompt only through review-conflict.md. - A small loss in OwnerRoomTests line 361: nothing now asserts the no-summary branch (' It has no summary that could be read.'). Under the rule there is nothing left to keep there except salon's sentence, so this is acceptable. Asserting that no fence follows that task's line would have kept the branch. - PlanWorkflowTests sized-plan test: the `small`/`large` it now asserts come from the fixed plan.md text, not from the sized plan the test supplies. The comment names Plans.Read as what reads them, which fits question 4 and 'each kept string says what reads it'. - Not verified: the author's last message with the deletion report (tests removed with question numbers, stand-ins, counts by tier) is not in the diff or the worktree, so I could not hold it to the list. The plan's 'How a deletion is checked' asks the reviewer to check that list, so whoever reads the result should confirm the report exists and lists the 4 removals (1 theory of 5 rows, 3 facts). - Runs: I selected the changed classes. Salon.Host.Tests passed (14, DeskCliTests among them). The Salon.Engine.Tests part was stopped at the tool's 10-minute limit without a result. In the process-tier classes (TaskAddressCliTests, CliTests, ServeCommandTests) the change only removes asserts or whole tests, so it cannot make them fail. The task's first-tier check passed: 7,762 tests. | 129598 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,762 tests passed

## Tool calls

- implement attempt 1: `test` 7, `plan_step` 1, `report` 1, `build` 1
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 21 min in all to start or for the machine's resources
- broke off: implement attempt 1: `test` was stopped at a call's time
- broke off: review attempt 1: `test` was stopped at a call's time
- review finding: review attempt 1: passed with findings: "- Split: f.3 is now the part this task built (named Engine and Host tests) and f.4 holds the rest of Salon.Engine.Tests, the rest of Salon.Host.Tests and all of Salon.Providers.ClaudeCode.Tests. Together the two parts say what the old f.3 said and nothing more, and the brief allows a split. The ticked part is described by kind of test ('role texts, usage lines, owner standing text…') rather than by file, so 'built whole' can only be checked roughly. Of the fixed wording left in the named classes, what I found tells branches apart: Owner.Ended reasons, the conflict escalation reasons in PlanConflictTests, and the ToolsTests refusal. That is a reasonable thing to keep. - Removals checked against the code: the two usage-line tests (TaskAddressCliTests and CliTests) and the role theory in StepLibraryTemplateTests. All three pin fixed text that nothing reads back, and none is covered by 'What stays'. - Rewrites checked against PromptBuilder.cs, Owner.cs and Texts/. Each heading or value a rewrite still asserts really separates the branch it stands for. '## Your last attempt' appears only on the stopped-at-its-time branch (PromptBuilder.cs:146). '## Running things' appears in both the tools branch and the no-tools branch, so the added DoesNotContain("- `build`") checks are not vacuous. '## What you asked' is the heading of answers.md. In the owner's opening, `~~~` appears only through Fenced (the plan, the note and summaries), so the no-note and unreadable-note checks hold the branch. The conflict files appear in the reviewer's prompt only through review-conflict.md. - A small loss in OwnerRoomTests line 361: nothing now asserts the no-summary branch (' It has no summary that could be read.'). Under the rule there is nothing left to keep there except salon's sentence, so this is acceptable. Asserting that no fence follows that task's line would have kept the branch. - PlanWorkflowTests sized-plan test: the `small`/`large` it now asserts come from the fixed plan.md text, not from the sized plan the test supplies. The comment names Plans.Read as what reads them, which fits question 4 and 'each kept string says what reads it'. - Not verified: the author's last message with the deletion report (tests removed with question numbers, stand-ins, counts by tier) is not in the diff or the worktree, so I could not hold it to the list. The plan's 'How a deletion is checked' asks the reviewer to check that list, so whoever reads the result should confirm the report exists and lists the 4 removals (1 theory of 5 rows, 3 facts). - Runs: I selected the changed classes. Salon.Host.Tests passed (14, DeskCliTests among them). The Salon.Engine.Tests part was stopped at the tool's 10-minute limit without a result. In the process-tier classes (TaskAddressCliTests, CliTests, ServeCommandTests) the change only removes asserts or whole tests, so it cannot make them fail. The task's first-tier check passed: 7,762 tests."

Said by agents, in their own words:

- implement attempt 1:
  > The test tool queued for over 10 minutes ("5 of 5 in line") and a selection of three process classes was stopped at the 10-minute call limit. With a 30-minute step this left most of the cut undone. A longer step budget when queued, or queue time not counting against it, would have spared it.

## Files reported changed

- `tests/Salon.Engine.Tests/AddressEngineTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/DocsWorkflowTests.cs`
- `tests/Salon.Engine.Tests/OwnerRoomTests.cs`
- `tests/Salon.Engine.Tests/PlanConflictTests.cs`
- `tests/Salon.Engine.Tests/PlanNoteTests.cs`
- `tests/Salon.Engine.Tests/PlanRewritingTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryCheckTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/QuestionAnswerTests.cs`
- `tests/Salon.Engine.Tests/StepLibraryTemplateTests.cs`
- `tests/Salon.Engine.Tests/StoppedAtItsTimeTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
