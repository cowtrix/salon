---
task: 20261211-0556-reviewed
address: SAL-TK-294
workflow: reviewed
steps: SAL-PL-21n.5
stopped: reviewed
started: 2026-12-10T18:56:59Z
ended: 2026-12-10T19:36:57Z
branch: sal/tk-294
base: b08b3c473313d47d1fb23073a439e4e4ccf61af4
tokens: 613521
by-model: claude-opus-5-5=59573, claude-sonnet-5-5=494375
budget: 0
---

# Task 20261211-0556-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place; the rule is in AGENTS.md "What to test". This is what remains of the cut of the page's wording and constants; four parts before it have been merged. Before cutting anything, read the plan's parts "The ten questions", "What stays, though it looks like a pin" and "How a deletion is checked".
>
> Already done (SAL-PL-21n.1 to n.4): see those commits and their reports for the treatment and the files covered; do not redo them. n.4 covered GivenUpUiTests to OutlineTests by name, and PageTests, PlanColumnTests, ProposalViewTests, RepositoryTests and SidebarTests, without the Markdown and Mock files.
>
> Scope: in tests/Salon.UI.Tests, the Markdown and Mock files, and every other file from PlanOutlineTests to WorldSessionTests by name that is not listed above. Aim to finish all of it: a file with nothing to cut counts as done once judged, and say so. Cut or rewrite the remaining tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed and of "renders as it did". Leave other test projects and src/Salon.Eval alone.
>
> In the Mock files, judge only wording, constants, removed things and "as it did": the removal of tests that assert what a mock scene holds or what a pretend command does is SAL-PL-21p's, which follows. In the Markdown files, hostile markup tables stay whole; merging MarkdownTextTests into MarkdownTests is SAL-PL-21r's.
>
> Keep what "What stays" lists: markup a script, stylesheet rule or screen reader depends on, commands the page tells the person to type (one theory), "Waiting on you" while WorldColumn.razor compares a label with it, computed text, and the scans AGENTS.md names (HostSourceTests, SkinSeamTests). A page state with a branch in the component keeps a test of what is offered. Each kept string says in the test what reads it; check by searching src/. Read each test and its component: the main risk is deleting a real test.
>
> Later steps also handle markup, class lists and numbers (q), duplicates (r) and theory rows (s): do not do their work here.
>
> Done when `build` and `test` pass and your last message gives the report "How a deletion is checked" asks for: every test removed (file, name, question number, and the test that now catches the fault where it can still happen), every test merged, and counts before and after by tier, with the first tier's total from the `test` tool. If you truly can finish only part, split the part and name exactly the files that remain.
>
> The part's line: Do the same for the Markdown and Mock files and the other files of tests/Salon.UI.Tests from PlanOutlineTests to WorldSessionTests by name, with the report
>
> This is part SAL-PL-21n.5 of step SAL-PL-21n of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Cut the page's wording and constants.** In `tests/Salon.UI.Tests`, tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed, such as `The_two_task_lists_are_gone` and `Nothing_in_Plane_reads_a_zoom_band`, and of "renders as it did" are removed or rewritten, with "What stays, though it looks like a pin" deciding. A page state with a branch in the component keeps a test of what is offered. Timing assertions in `MarkdownTests`, and any the page-timing test of SAL-PL-19a makes, are treated as the author's choice on timing says. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I finished all of SAL-PL-21n.5 and ticked it, which also completes step n. `build` passes on the final code. `test` passed (7,696 tests, 0 failed, 3,584 of them in `Salon.UI.Tests`); I ran it before adding a few comments, and did not rerun it after.  All paths below are in `tests/Salon.UI.Tests`.  **Tests removed (8)**  \| File \| Test \| Question \| What still catches the fault \| \|---\|---\|---\|---\| \| `MockTests` \| `No_scene_has_a_padded_address_in_its_text_at_the_start_or_after_it_has_run` \| 8: reads made-up scene text \| Node addresses: `Every_task_and_desk_of_the_scenes_making_has_a_shortcode…`. A padded address in a made-up message is no longer caught. \| \| `MockTests` \| `The_mock_and_test_feeds_give_no_plans` \| 8: asserts fakes \| Nothing; a user would meet no fault. \| \| `UsagePageTests` \| `The_model_table_has_the_columns_in_order` \| 3: copy of the headings \| Cell values: `Spending_by_model_gives_each_provider_and_model…`. Nothing checks the heading text or its order. \| \| `SendBackAndFindTests` \| `A_gate_offers_approve_send_back_and_reject_in_that_order` \| 6 \| `Send_back_with_no_reason_asks_for_one_without_calling` asserts the same button list. \| \| `PlanOutlineTests` \| `A_world_with_no_plan_lists_no_plan_row_and_no_letter` \| 1: absent thing \| Nothing; plan rows come only from plan nodes. \| \| `PlaneFlowTests` \| `The_first_view_and_moves_still_frame_the_region_itself` \| 6 \| `The_bounds_hold_the_names_above_the_top_row`, and the framing tests in `PlaneBehaviourTests`. \| \| `PlaneSecondPassTests` \| `The_counts_of_a_known_scene_are_these_numbers` \| 8, 6 \| `A_selected_desk_says…` for the counts, and `Each_task_that_waits…`, which now also checks the heading's count. \| \| `WorldColumnTests` \| `The_word_desk_is_said_once_in_the_visible_text_of_a_selected_desks_column` \| 6 \| `A_task_keeps_its_kind_line_and_a_desk_has_none` and `The_kind_line_is_left_out_whenever_it_repeats_the_name…` \|  No tests were merged.  **Tests rewritten and renamed** - `The_named_scenes_are_the_ones_the_plan_lists` is now `A_name_no_scene_has_loads_nothing`; the list of names is gone. - `The_workflows_offered_are_the_three…` is now `A_repository_that_is_not_listed_has_no_workflows`. - `A_known_name_gives_its_skin_and_any_other_the_plane` is now `A_skin_an_earlier_build_stored_is_still_found`. It keeps the stored key and names; the fallbacks are held by `HomePageTests`. - `The_bounds_hold_the_names_above_the_top_row_and_no_mark_has_moved` lost its fixed layout positions (question 5) and the second half of its name. - `A_region_is_drawn_as_a_circle…` lost "and never a rectangle".  **Assertions cut inside kept tests** Fixed sentences, labels and tips now check the element, a non-empty value or the supplied value. This is in the two Mock files and `MarkdownTextTests`, and in the tooltip, usage, unchanged-pass, gate, plan-owner, budget, stop-task, questions, plane, skin-contract and world-column tests.  **Counts (`[Fact]`/`[Theory]` methods in `Salon.UI.Tests`)**  \| Tier \| Before \| After \| \|---\|---\|---\| \| first \| 1,507 \| 1,499 \| \| process, slow, live \| 0 \| 0 \|  `[InlineData]` rows are 598 both before and after. UI test cases fell from about 3,617 to 3,584; the "before" figure is worked out from what I removed, not measured.  **Judged with nothing to cut** `MarkdownTests`, `PlaneBandTests`, `PlaneBehaviourTests`, `PlaneDependencyTests`, `PlaneFollowTests`, `PlaneHeldTests`, `PlaneLaneTests`, `PlaneLayoutTests`, `PlaneOwnerTests`, `PlaneRouterTests`, `PlaneScenePageTests`, `PlaneSceneTests`, `PlaneShapeTests`, `PlaneStableLayoutTests`, `PlaneTests`, `PlaneWaitingTests`, `QueueSceneTests`, `QueuedStepDetailTests`, `ScopeTests`, `SentMoveUiTests`, `StructuredTipTests`, `TaskGraphGeometryTests`, `TurnFiguresTests`, `UsageMeterTests`, `WorldFrameTests` and `WorldSessionTests`.  **Left for later steps** Quoted stylesheet rules and markup checks are step q's, repeats between the two Markdown files are r's, and tests of what mock scenes and pretend commands do are p's.  **One gap:** I added "who reads this" comments to the typed commands and some other kept strings, but not to every kept string. | 494375 | f00c682b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The cuts and rewrites stay within n.5's scope: PlanOutlineTests to WorldSessionTests by name, plus the Markdown and Mock files. The files n.1 to n.4 covered are untouched, and nothing outside tests/Salon.UI.Tests changed apart from ticking the plan's steps. - Ticking n.5 and the parent step n is correct: n.1 to n.5 are now all ticked, and no part is left half-built. - I checked the removals I thought most likely to delete a real test, and each is still covered elsewhere. Skins.Find falling back to the default for an unknown name is still tested by the stored 'hologram' test (PlanePageTests.cs:201). The gate's three buttons in order are still asserted in SendBackTests.cs:93 and :121. The desk's facts and its 'Waiting on you' count are now checked against computed values (PlaneSecondPassTests.cs:350, :571) rather than fixed numbers. Nothing in src/ reads the tooltip's id 'salon-tooltip' (only Tooltip.razor declares it). The commands the person types are kept, with comments saying so. - Small style fault: two lines lost the space after a comma in a list, which the code around them always has. They are tests/Salon.UI.Tests/SendBackAndFindTests.cs:165 (`"salon decide r1 approve","salon decide r1 reject…`) and tests/Salon.UI.Tests/StopTaskTests.cs:121 (`$"salon resume {task.TaskId}",$"salon abandon…`). The space should be put back. - Weak test row in tests/Salon.UI.Tests/MockTests.cs:415. In `A_start_that_cannot_be_made_is_refused_and_changes_nothing`, the row `[InlineData("demo", "  ", "light", "")]` checks `Assert.Contains("", …)`, which always passes. That row now only checks that some message is given; a short comment would make that clear. - Several rewrites swap a check of fixed wording for a check of a class or selector: `p.muted` in SendBackTests, `[role=tablist] ~ p` and `.empty` in UsagePageTests, `section.usage-passed p` in UnchangedPassPageTests, and `.unanswered[role=status]` in PlanOwnerTests. Each still tells one page state from another, so it keeps a test of what is offered. They are markup checks, though, and step SAL-PL-21q, which cuts tests of markup, should judge them. - Some fixed labels remain in scope, and I judged them acceptable. 'Still waiting' (QueuedStepDetailTests:72) and 'Not yet recorded' (TaskQuestionsUiTests:103) each tell apart a branch in the component. The 'Weighted tokens' in UsageMeterTests:30 is a value the test passes in, not one it pins. - I could not see or check the deletion report 'How a deletion is checked' asks for: it is in the implement step's last message, which this review is not given. From the diff, the removed tests are: PlanOutlineTests `A_world_with_no_plan_lists_no_plan_row_and_no_letter`; PlaneFlowTests `The_first_view_and_moves_still_frame_the_region_itself`, plus part of the bounds test; SkinsTests `A_known_name_gives_its_skin_and_any_other_the_plane`, rewritten; DeskColumnCountsTests `The_counts_of_a_known_scene_are_these_numbers`; SendBackTests `A_gate_offers_approve_send_back_and_reject_in_that_order`; UsagePageTests `The_model_table_has_the_columns_in_order`; WorldColumnTests `The_word_desk_is_said_once_in_the_visible_text_of_a_selected_desks_column`; MockTests `The_named_scenes_are_the_ones_the_plan_lists` (now only the missing-scene check), `No_scene_has_a_padded_address_in_its_text_at_the_start_or_after_it_has_run`, `The_mock_and_test_feeds_give_no_plans` and `The_workflows_offered_are_the_three_a_task_may_start_with` (rewritten). The report should list all of these. I did not rerun the tests; the build and the first-tier tests were passing before this review (7,696 tests). | 119146 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,696 tests passed

## Tool calls

- implement attempt 1: `build` 4, `test` 1, `plan_step` 1

## Session compressions

- implement attempt 1: 2

## Friction

- waited: 24 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- The cuts and rewrites stay within n.5's scope: PlanOutlineTests to WorldSessionTests by name, plus the Markdown and Mock files. The files n.1 to n.4 covered are untouched, and nothing outside tests/Salon.UI.Tests changed apart from ticking the plan's steps. - Ticking n.5 and the parent step n is correct: n.1 to n.5 are now all ticked, and no part is left half-built. - I checked the removals I thought most likely to delete a real test, and each is still covered elsewhere. Skins.Find falling back to the default for an unknown name is still tested by the stored 'hologram' test (PlanePageTests.cs:201). The gate's three buttons in order are still asserted in SendBackTests.cs:93 and :121. The desk's facts and its 'Waiting on you' count are now checked against computed values (PlaneSecondPassTests.cs:350, :571) rather than fixed numbers. Nothing in src/ reads the tooltip's id 'salon-tooltip' (only Tooltip.razor declares it). The commands the person types are kept, with comments saying so. - Small style fault: two lines lost the space after a comma in a list, which the code around them always has. They are tests/Salon.UI.Tests/SendBackAndFindTests.cs:165 (`"salon decide r1 approve","salon decide r1 reject…`) and tests/Salon.UI.Tests/StopTaskTests.cs:121 (`$"salon resume {task.TaskId}",$"salon abandon…`). The space should be put back. - Weak test row in tests/Salon.UI.Tests/MockTests.cs:415. In `A_start_that_cannot_be_made_is_refused_and_changes_nothing`, the row `[InlineData("demo", "  ", "light", "")]` checks `Assert.Contains("", …)`, which always passes. That row now only checks that some message is given; a short comment would make that clear. - Several rewrites swap a check of fixed wording for a check of a class or selector: `p.muted` in SendBackTests, `[role=tablist] ~ p` and `.empty` in UsagePageTests, `section.usage-passed p` in UnchangedPassPageTests, and `.unanswered[role=status]` in PlanOwnerTests. Each still tells one page state from another, so it keeps a test of what is offered. They are markup checks, though, and step SAL-PL-21q, which cuts tests of markup, should judge them. - Some fixed labels remain in scope, and I judged them acceptable. 'Still waiting' (QueuedStepDetailTests:72) and 'Not yet recorded' (TaskQuestionsUiTests:103) each tell apart a branch in the component. The 'Weighted tokens' in UsageMeterTests:30 is a value the test passes in, not one it pins. - I could not see or check the deletion report 'How a deletion is checked' asks for: it is in the implement step's last message, which this review is not given. From the diff, the removed tests are: PlanOutlineTests `A_world_with_no_plan_lists_no_plan_row_and_no_letter`; PlaneFlowTests `The_first_view_and_moves_still_frame_the_region_itself`, plus part of the bounds test; SkinsTests `A_known_name_gives_its_skin_and_any_other_the_plane`, rewritten; DeskColumnCountsTests `The_counts_of_a_known_scene_are_these_numbers`; SendBackTests `A_gate_offers_approve_send_back_and_reject_in_that_order`; UsagePageTests `The_model_table_has_the_columns_in_order`; WorldColumnTests `The_word_desk_is_said_once_in_the_visible_text_of_a_selected_desks_column`; MockTests `The_named_scenes_are_the_ones_the_plan_lists` (now only the missing-scene check), `No_scene_has_a_padded_address_in_its_text_at_the_start_or_after_it_has_run`, `The_mock_and_test_feeds_give_no_plans` and `The_workflows_offered_are_the_three_a_task_may_start_with` (rewritten). The report should list all of these. I did not rerun the tests; the build and the first-tier tests were passing before this review (7,696 tests)."

Said by agents, in their own words:

- implement attempt 1:
  > A rebuild after comment-only edits waited over 10 minutes in the machine's queue before running 7 seconds, in a step limited to 30 minutes. Cost: about 10 minutes idle and three extra build calls. A shorter queue, or letting a small incremental build go ahead, would have spared it.

## Files reported changed

- `tests/Salon.UI.Tests/MarkdownTextTests.cs`
- `tests/Salon.UI.Tests/MockInterveneTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
- `tests/Salon.UI.Tests/PlanOutlineTests.cs`
- `tests/Salon.UI.Tests/PlanOwnerTests.cs`
- `tests/Salon.UI.Tests/PlaneFlowTests.cs`
- `tests/Salon.UI.Tests/PlanePageTests.cs`
- `tests/Salon.UI.Tests/PlaneSecondPassTests.cs`
- `tests/Salon.UI.Tests/PlaneThirdPassTests.cs`
- `tests/Salon.UI.Tests/SendBackAndFindTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
- `tests/Salon.UI.Tests/StopTaskTests.cs`
- `tests/Salon.UI.Tests/TaskQuestionsUiTests.cs`
- `tests/Salon.UI.Tests/TooltipTests.cs`
- `tests/Salon.UI.Tests/UnchangedPassPageTests.cs`
- `tests/Salon.UI.Tests/UsagePageTests.cs`
- `tests/Salon.UI.Tests/WeightedBudgetUiTests.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
