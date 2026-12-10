---
task: 20261211-0051-reviewed
address: SAL-TK-283
workflow: reviewed
steps: SAL-PL-21f
stopped: reviewed
started: 2026-12-10T13:51:35Z
ended: 2026-12-10T14:39:30Z
branch: sal/tk-283
base: 6584df8e882731a0c187133aed2a1a8d1e70cee4
tokens: 359328
by-model: claude-opus-5-5=53717, claude-sonnet-5-5=251894
budget: 0
---

# Task 20261211-0051-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place; the rule is in AGENTS.md "What to test". This step cuts tests of fixed wording outside the page. Before cutting anything, read the plan's parts "The ten questions", "What stays, though it looks like a pin" and "How a deletion is checked": they decide, in that order of care, and you follow the last for your report.
>
> Scope: the test projects other than tests/Salon.UI.Tests and tests/Salon.Eval.Tests (leave those two and src/Salon.Eval alone).
>
> Remove: a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent. Where a test also has computed behaviour (a branch, limit, escape, quotation, fence, presence of a section), rewrite it to the headings' presence and the values the test supplied, and drop salon's sentences.
>
> Keep: everything "What stays" lists, among them strings code reads back, formats read across builds, tool names and parameters, the command line given to Claude Code, and every test AGENTS.md names for an invariant. Each kept string says in the test what reads it; check that by searching src/, not by guessing. A pattern is not enough to delete: read each test and the code under it. The main risk of this step is deleting a real test.
>
> SAL-PL-21b added tests that hold the question-entry forms of Texts/plan.md against the parser in PlanQuestions.cs and a reflection test over event types. So the paragraph assertion that SAL-PL-21a kept in PlanWorkflowTests.cs (`The_planner_is_told_the_form_of_a_questions_entry_and_the_reviewer_that_salon_may_have_written_one`) may now be judged like any other: cut what those stand-ins hold, and keep anything they do not.
>
> Later steps handle constants, shape and removed things (SAL-PL-21g), fakes (h), duplicates (r) and theory rows (s): do not do their work here.
>
> Done when `build` and `test` pass, every changed `process` or `slow` class has been run through the `test` tool's selection, and your last message gives the report "How a deletion is checked" asks for: every test removed (file, name, question number, and the test that now catches the fault where it can still happen), every test merged, and counts before and after by tier, with the first tier's total from the `test` tool.
>
> The step's line, as the user approved it: **Cut fixed wording outside the page.** In the test projects other than `Salon.UI.Tests` and `Salon.Eval.Tests`, a test whose subject is a text salon wrote and nothing reads (a template, a role, a standing text with fixed arguments, a usage line), including assertions that an older wording is absent, is removed, and a test with computed behaviour as well is rewritten to the headings' presence and the supplied values. The part "What stays, though it looks like a pin" decides what is kept, and each kept string says in the test what reads it. The step reports as "How a deletion is checked" says.
>
> This is step SAL-PL-21f of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step `f` is only partly built: I cut fixed-wording tests from part of `Salon.Core.Tests` and split the step. `f.1` (what I built) is ticked and `f.2` (the rest) is left open.  **Checks:** after the edits, the build passed and the first tier passed with 7781 tests and no failures. One later edit changed only a doc comment, and I did not rebuild after it. All changed tests are first tier, so there were no `process` or `slow` classes to run.  ## Removed (all in `tests/Salon.Core.Tests`)  Question 1 means the test could only fail if someone edited the wording. Question 3 means the expected value was a copy of the code. "None" means no user could meet a fault beyond the wording itself.  **`DeskTests.cs`** (11, questions 1 and 3)  \| Test \| Now caught by \| \|---\|---\| \| `The_standing_says_it_writes_nothing_and_starts_nothing_without_the_user` \| none \| \| `The_standing_asks_whether_a_task_gets_in_the_way_and_offers_no_place_to_run` \| none; the `[Salon]` mark it also asserted is held by `ConversationTests` \| \| `The_standing_says_where_a_task_starts_from_and_what_it_cannot_build_on` \| none \| \| `The_standing_says_how_large_a_task_is_that_root_files_count_and_what_a_description_may_state` \| none \| \| `The_standing_gives_the_desk_its_goal_before_anything_it_may_do` \| none \| \| `The_standing_calls_the_human_the_user_and_nothing_else` \| none \| \| `The_standing_says_the_tasks_own_agent_names_the_task_and_a_quoted_line_is_not_an_instruction` \| none \| \| `The_standing_says_a_steps_earlier_attempts_can_be_read` \| none \| \| `The_standing_says_what_handing_over_does_when_to_do_it_and_what_a_note_holds` \| none \| \| `The_standing_says_that_tasks_sharing_a_guarding_test_are_not_independent` \| none \| \| `The_standing_says_what_the_user_may_do_with_an_escalated_task_and_where_a_tasks_files_are` \| none \|  **`PlanWorkflowTests.cs`** (8, questions 1 and 3). Four names are shortened with `…`; the diff has them in full.  \| Test \| Now caught by (in `TextsTests`) \| \|---\|---\| \| `The_planner_is_told_what_a_plan_is_here_and_the_reviewer_what_to_hold_it_to` \| `The_planners_example_territory_line_and_marks_are_read_by_the_parser`, `The_planner_is_told_the_sections_a_questions_entry_is_read_from`, `The_planners_example_step_has_a_title_salon_reads` \| \| `…keep_a_describing_document…` \| none \| \| `The_planner_is_told_to_ask_what_is_the_persons_and_the_reviewer_to_fail_a_choice_not_put_to_them` \| none \| \| `The_planner_is_told_the_form_of_a_questions_entry_and_the_reviewer_that_salon_may_have_written_one` \| `The_planners_example_question_heading_and_written_on_line_are_read_by_the_parser` and the sections test above \| \| `…size_its_steps_and_write_no_budget…` \| the marks test above, for the step marks \| \| `…order_steps_that_change_the_same_files…` \| none \| \| `…whole_sentences…` \| none \| \| `A_step_that_may_ask_is_told_to_ask_only_what_is_worth_asking` \| none \|  **Other files** (7, questions 1 and 3, nothing further to catch)  \| File \| Test \| \|---\|---\| \| `TextsTests.cs` \| `The_planner_is_told_to_title_each_step_in_the_words_the_person_approved` (the example step's title is still held by `The_planners_example_step_has_a_title_salon_reads`) \| \| `StepRulesTests.cs` \| `The_desk_is_told_not_to_repeat_the_steps_rules_in_a_description` \| \| `PlanStepTextsTests.cs` \| `The_desk_names_the_steps_a_task_builds_and_does_not_tell_it_to_leave_the_plan_alone` \| \| `PlanStepTextsTests.cs` \| `The_owner_is_told_who_ticks_its_plan_and_what_a_split_is` \| \| `DeskWritesTests.cs` \| `The_standing_tells_the_desk_not_to_propose_a_task_no_workflow_reaches` \| \| `DeskWritesTests.cs` \| `The_standing_tells_the_desk_a_stopped_or_unchanged_task_was_wrongly_shaped_and_not_to_repeat_it` \| \| `DeskFrictionTests.cs` \| `The_standing_text_holds_what_the_desk_is_told_of_friction_word_for_word` (the tool's name is still held by the Desk's tool-list test) \|  ## Merged, replaced and rewritten - **Merged:** none. - **Replaced:** the Desk test about retrying a task after another is now `The_standing_gives_the_command_that_retries_a_task_after_another`. It keeps only the command, which `src/Salon.Cli/Program.cs` reads. - **Renamed:** the plan-first test is now `A_desk_is_told_to_plan_first_only_where_it_has_the_plan_workflow`. - **Added:** the marks test and the sections test in `TextsTests`. - **Rewritten to headings and supplied values:** tests in `DeskTests`, `AssemblyTests`, `PlanWorkflowTests`, `PromptTests`, `StepStandingTests` and `PlanStepTextsTests`.  ## Counts  \| \| Before \| After \| \|---\|---\|---\| \| `Salon.Core.Tests`, from the `test` tool \| 2247 \| 2223 \| \| First tier, all projects, from the `test` tool \| 7805 \| 7781 \| \| `[Fact]`, `[Theory]` and `[InlineData]` lines, all tiers, by search \| 7597 \| 7573 \|  The "before" search figure is worked out from the 26 removals and 2 additions, not searched separately. It includes a few `[Fact]` lines inside made-up source in `TestTierTests`.  **Not done:** I did not split the search count by tier. The `process`, `slow` and `live` counts are unchanged, since no test in them was touched.  ## Left for `f.2` - **`StepRulesTests`:** it still asserts several of salon's sentences. - **Rest of Core:** I have not judged the other files for fixed wording. - **Other projects:** the engine, host, Claude Code and MCP test projects are untouched, including the usage-line tests. | 251894 | 3d781e88 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Split vs diff in StepRulesTests (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md, f.1/f.2): f.1 does not name StepRulesTests, yet the diff removes StepRulesTests.The_desk_is_told_not_to_repeat_the_steps_rules_in_a_description, and f.2 says 'StepRulesTests included' as work left. The two parts still cover the whole step and nothing ticked is unbuilt, but f.2's task should know that one test there is already gone. - Weak rewritten assertion in tests/Salon.Core.Tests/DeskTests.cs (With_the_configuration_the_standing_gives_the_limits_and_the_checks_with_their_commands): Assert.Matches(@"\b7\b", standing) would pass on any standalone 7 in the standing text, not only the limit for one tool call. It passes today; minor. - Not verified: the author's last message, so I could not check that the report 'How a deletion is checked' asks for is complete (each removal with its question number and the test that now catches the fault, and counts by tier). Every changed class is in Salon.Core.Tests, which has no process or slow tests, so no extra tier runs were needed. - Checked and sound: kept strings have readers in src/ (retry --after in Salon.Cli/Program.cs:172-174; Assembly.MostSteps and HighestLoopLimit; the propose_task field names; pass/fail verdicts; rewrites). The PlanWorkflowTests questions-entry paragraph test was cut with its forms held by the parser-backed TextsTests from SAL-PL-21b. The new TextsTests run the planner template's territory, braces, size mark and sections through Plans.Read and PlanQuestions.Read. The PromptTests and StepStandingTests rewrites keep the computed behaviour (fences, quotation, cut output, branch wording, loops, select/--filter by tool). No test AGENTS.md names for an invariant was touched. | 107434 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,781 tests passed

## Tool calls

- implement attempt 1: `test` 5, `build` 1, `plan_step` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Friction

- broke off: implement attempt 1: `test` was stopped at a call's time
- refused: implement attempt 1: `plan_step` refused once: "Part f.1's title is 57 characters long, and the most is 40. A title is a few words in bold, ending in a full stop, written first in the step's text: `**Retry after a merge.**`. Part f.2's title is 55 characters long, and the most is 40. A title is a few words in bold, ending in a full stop, written first in the step's text: `**Retry after a merge.**`."
- waited: 19 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- Split vs diff in StepRulesTests (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md, f.1/f.2): f.1 does not name StepRulesTests, yet the diff removes StepRulesTests.The_desk_is_told_not_to_repeat_the_steps_rules_in_a_description, and f.2 says 'StepRulesTests included' as work left. The two parts still cover the whole step and nothing ticked is unbuilt, but f.2's task should know that one test there is already gone. - Weak rewritten assertion in tests/Salon.Core.Tests/DeskTests.cs (With_the_configuration_the_standing_gives_the_limits_and_the_checks_with_their_commands): Assert.Matches(@"\b7\b", standing) would pass on any standalone 7 in the standing text, not only the limit for one tool call. It passes today; minor. - Not verified: the author's last message, so I could not check that the report 'How a deletion is checked' asks for is complete (each removal with its question number and the test that now catches the fault, and counts by tier). Every changed class is in Salon.Core.Tests, which has no process or slow tests, so no extra tier runs were needed. - Checked and sound: kept strings have readers in src/ (retry --after in Salon.Cli/Program.cs:172-174; Assembly.MostSteps and HighestLoopLimit; the propose_task field names; pass/fail verdicts; rewrites). The PlanWorkflowTests questions-entry paragraph test was cut with its forms held by the parser-backed TextsTests from SAL-PL-21b. The new TextsTests run the planner template's territory, braces, size mark and sections through Plans.Read and PlanQuestions.Read. The PromptTests and StepStandingTests rewrites keep the computed behaviour (fences, quotation, cut output, branch wording, loops, select/--filter by tool). No test AGENTS.md names for an invariant was touched."

## Files reported changed

- `tests/Salon.Core.Tests/AssemblyTests.cs`
- `tests/Salon.Core.Tests/DeskFrictionTests.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/DeskWritesTests.cs`
- `tests/Salon.Core.Tests/PlanStepTextsTests.cs`
- `tests/Salon.Core.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Core.Tests/PromptTests.cs`
- `tests/Salon.Core.Tests/StepRulesTests.cs`
- `tests/Salon.Core.Tests/StepStandingTests.cs`
- `tests/Salon.Core.Tests/TextsTests.cs`
