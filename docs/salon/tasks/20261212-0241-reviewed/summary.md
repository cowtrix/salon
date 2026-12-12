---
task: 20261212-0241-reviewed
address: SAL-TK-341
workflow: reviewed
steps: SAL-PL-21r.17
stopped: reviewed
started: 2026-12-11T15:41:23Z
ended: 2026-12-11T15:56:59Z
branch: sal/tk-341
base: c2f3a497c6a9c6235c092545c953710b6f699df9
tokens: 444046
by-model: claude-opus-5-5=70784, claude-sonnet-5-5=302478
budget: 0
---

# Task 20261212-0241-reviewed

## Task

> Build part SAL-PL-21r.17 of `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`: in the files of `tests/Salon.Engine.Tests` its line lists as not yet swept, `Scripts` included, a test whose fault a broader test would catch is removed, and tests of one behaviour over one setup are merged. Read the plan's "The ten questions" (question 6 above all), "What stays, though it looks like a pin", "How a deletion is checked" and "The author's choices" first, and `AGENTS.md`, "What to test".
>
> Everything else in `tests/` is swept: leave it alone unless a stand-in has to be written there. Thinning theory rows is SAL-PL-21s: do no more of it than merging two tests needs.
>
> Keep: everything "What stays" names, every test `AGENTS.md` names for an invariant, each scan's check that it found its files, `SimulatedVersusGitTests`, the contract tests (`GitSourceControlTests` runs the contract suite on git), any test that stops a fixture passing for nothing, and the named set of end-to-end tests on real git in `EndToEndOnGitTests` (SAL-PL-21j). Before removing a test, open the one that is to catch its fault and confirm it does; where none does, keep it, rewrite it or write the stand-in first. A test merged into another keeps its tier, or a cheaper one that can still show the fault, and a first-tier file must not gain anything that starts a process. A comment above a `process` mark on `TestRepo` is held by `TestTierTests` and stays true. Run every changed `process` or `slow` class with the `test` tool's selection, since a task's check runs only the first tier; those runs are slow and may wait in the machine's queue, so select only what you changed.
>
> The plan's budget is tight, so be economical: for each file, read the test names and shared setup first and open bodies only where two tests look like they cover one fault; do not re-read the plan or files you have judged. A sweep that finds little to remove in a file is a fine result. Take the files in groups (the `Plan*` files; the driver, queue and tool files; the rest; `Scripts`), every file, finishing each group before the next. Finishing the whole list without another split is much preferred. If you must split with `plan_step`, name in the part left exactly which files are not yet swept, and leave nothing half done.
>
> End your last message as "How a deletion is checked" says, kept brief: every test removed by file and name, with its question number and the test that now catches the fault; every test merged, with the test that took its assertions; counts of [Fact] and [Theory] methods and [InlineData] rows before and after, by tier; and the first tier's total from `test`. Write the list down as you go, so it is complete even if your session is shortened.
>
> The part's line: The same in the files of Salon.Engine.Tests not yet swept: AddressEngineTests, CheckQueueGitTests, CheckQueueTests, DriverSourceControlSeamTests, DriverTests, EndToEndOnGitTests, EscalationTests, GitSourceControlTests, HardeningTests, InterveningTests, LimitDrivingTests, MergeSafetyTests, NamingTests, PartsTests, PlanAddressStartTests, PlanAddressingTests, PlanBehindLogTests, PlanChangeTests, PlanChecksBegunTests, PlanChecksHeldTests, PlanChecksStoppedTests, PlanConflictTests, PlanDeclineTests, PlanFinishingTests, PlanMarkDoneTests, PlanNoteTests, PlanPricingTests, PlanRecheckTests, PlanShowTests, PlanTerritoryCheckTests, PlanTerritoryTests, PlanTerritoryWriteTests, PlanTickConflictTests, PlanWorkflowTests, PromptAndScratchTests, ProviderLimitDrivingTests, QuestionWaitTests, ReadingTests, RecordsTests, ResourceQueueTests, ResumeTests, ReviewFixTests, SimulatedScenarioTests, SimulatedVersusGitTests, StalledTaskTests, StoppedCheckTests, SummaryAndCliTests, TaskBudgetTests, ToolProcessTests, ToolQueueGitTests, ToolQueueTests, ToolsGitTests, ToolsTests, UnchangedPassStoreTests and every test file in Scripts.
>
> This is part SAL-PL-21r.17 of step SAL-PL-21r of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Merge duplicate tests.** Across `tests/` but `Salon.Eval.Tests`, a test whose fault a broader test would catch is removed, tests of one behaviour over one setup are merged, a fact asserted in several files (such as `Desk.StandingOf`'s strings) is asserted once, and files named for a round of work (`PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`) give what is new in them to the file of the thing tested. `MarkdownTextTests` is merged into `MarkdownTests`. The contract suite is merged by member with every promise still asserted. Markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-21r.17 is built whole and ticked, which also completes step r. The build passes, and so do the first tier (7316 passed, 0 failed; 1730 of them in `Salon.Engine.Tests`) and `BarScriptTests` (42 passed). Only tests changed, all in `tests/Salon.Engine.Tests`.  **Removed (11), all under question 6**  \| File and test \| Fault now caught by \| \|---\|---\| \| `PlanTerritoryTests.A_budget_given_with_the_approval_is_the_plans_whatever_its_document_names` \| `PlanPricingTests.A_budget_given_or_named_is_used_in_place_of_the_worked_out_one_which_is_said_beside_it` (territory: `PlanTerritoryTests.A_plan_is_approved_with_the_territory_its_document_names`) \| \| `DriverTests.A_valid_configuration_loads` \| `DriverTests.Unrelated_levels_may_share_a_model` \| \| `PartsTests.ArchitectureTests.The_engine_references_no_concrete_provider` \| `ConversationArchitectureTests.The_conversation_contract_lives_in_the_provider_abstractions_and_core_and_the_engine_hold_no_provider_name` \| \| `PartsTests.EventStoreTests.Events_are_read_back_in_order` \| `EventStoreTests.A_truncated_last_line_is_ignored_and_then_overwritten` \| \| `HardeningTests.A_task_branch_moved_by_someone_else_stops_the_resume` \| `HardeningTests.One_commit_by_someone_else_on_the_task_branch_is_not_discarded` \| \| `NamingTests.After_a_name_is_given_a_second_attempt_cannot_change_it` \| `NamingTests.A_second_attempt_is_not_offered_the_tool_and_a_call_is_refused` \| \| `SummaryAndCliTests.A_task_with_an_address_has_it_in_the_front_matter_right_after_the_task_line` \| `SummaryTests.A_task_writes_its_summary_from_its_own_log` \| \| `SummaryAndCliTests.The_same_log_always_gives_the_same_summary` \| `SummaryTests.A_recorded_log_gives_the_approved_summary` \| \| `ReviewFixTests.A_sequencer_folder_holds_the_merge` \| `MergeSafetyTests.A_merge_or_pick_the_person_has_under_way_holds_the_merge_and_is_left_exactly_as_it_was` (cherry-pick row) \| \| `Scripts/BarScriptTests.A_press_on_the_stand_in_opens_the_panel_with_the_box_focused` \| `BarScriptTests.Focus_lost_to_nothing_leaves_the_panel_open` \| \| `Scripts/BarScriptTests.Escape_dismisses_the_panel_and_puts_the_focus_on_the_stand_in` \| `BarScriptTests.A_dismissed_panel_stays_shut_when_the_focus_returns_to_the_stand_in_from_nothing` \|  **Merged (10)**  \| Test merged away \| Test that took its assertions \| \|---\|---\| \| `PlanWorkflowTests.A_plan_with_sized_steps_and_no_budget_passes_and_reaches_the_gate` \| `A_plan_the_check_passes_is_reviewed_and_reaches_the_gate` \| \| `PlanFinishingTests.A_plan_with_no_document_is_refused` \| `A_plan_without_just_one_document_to_move_is_refused` (new row) \| \| `LimitDrivingTests.The_check_before_the_stopped_step_still_runs` \| `A_task_whose_repository_reaches_the_limit_stops_before_its_next_provider_step` \| \| `LimitDrivingTests.A_task_stopped_for_its_own_budget_is_raised_as_before_with_a_limit_set` and `…_has_no_until_and_resume_does_not_raise_it` \| one test, `A_task_stopped_for_its_own_budget_has_no_until_and_only_raising_it_goes_on_with_a_limit_set` \| \| `HardeningTests.Starting_a_task_id_that_exists_is_refused_and_leaves_it_alone` \| `AddressEngineTests.A_start_of_an_id_that_exists_is_refused_before_a_number_is_given` \| \| `AddressEngineTests.Two_tasks_started_at_the_same_moment_get_different_addresses` \| `Starts_from_separate_drivers_at_once_never_share_an_address` \| \| `NamingTests.A_bad_call_alone_leaves_the_task_unnamed_and_the_step_working` \| `A_bad_name_or_icon_is_refused_with_the_reason_and_the_agent_may_try_again` \| \| `InterveningTests.At_the_final_gate_a_send_back_has_the_summary_written_again_when_the_gate_opens_again` \| `A_task_sent_back_twice_and_then_approved_ends_with_its_outcome_and_one_summary_per_gate_opening` \| \| `SummaryAndCliTests.A_started_tasks_written_summary_names_its_address` \| `A_task_writes_its_summary_from_its_own_log` \| \| `RecordsTests.Harness_settings_are_outside_every_scope` \| `DriverTests.A_protected_path_is_outside_every_scope` (new `.claude/settings.json` row) \|  **Counts**  These are attributes in `Salon.Engine.Tests` source, before → after. No other test project changed. Inherited contract tests did not change and are not counted a second time.  \| Tier \| `[Fact]` \| `[Theory]` \| `[InlineData]` \| \|---\|---\|---\|---\| \| first \| 1191 → 1172 \| 125 → 125 \| 445 → 447 \| \| process \| 274 → 272 \| 44 → 44 \| 135 → 135 \| \| slow \| 0 → 0 \| 0 → 0 \| 0 → 0 \| \| live \| 2 → 2 \| 0 → 0 \| 0 → 0 \|  **How far the sweep went:** in many files, including most of `Scripts`, I judged by test names and shared setup, and opened bodies only where two tests looked like they covered one fault. Duplicates that the names don't suggest could remain. | 302478 | cc4f9583 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No fault found. Every removed test has a catcher, which I opened and checked: ConversationArchitectureTests (engine references, the test AGENTS.md names for the invariant); MergeSafetyTests 'a cherry-pick' row (sequencer folder holds the merge); PlanPricingTests 'Budget: 900','70' row (budget given at approval); DriverTests .claude row (harness settings, ProtectedPaths(null) == BuiltInProtectedPaths); the NamingTests Bad theory (bad call alone); One_commit_by_someone_else... (branch moved by someone else); OpenByPressAsync and DismissByEscapeAsync helpers plus A_dismissed_panel_stays_shut... (BarScriptTests); A_task_writes_its_summary_from_its_own_log (address front matter, same log gives same summary). - Merges are coherent and keep every assertion: AddressEngine concurrency (still asserts TST-TK-1..4), Intervening send-back summaries, LimitDriving check-still-runs and own-budget raise, PlanWorkflow sized steps, PlanFinishing no-document row, HardeningTests task-exists into TaskAddressStartTests. - Not verified: the author's last message with the list of removals and the counts by tier was not given to me, so I could not compare it with the diff. Most listed files (including all Plan* files but three) are unchanged, which I took as 'little to remove'; I did not re-sweep them. Ticking r.17, and r with it, is right: r.17 was the last open part. The check passed: build exit 0, 7,316 first-tier tests. | 141568 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,316 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- No fault found. Every removed test has a catcher, which I opened and checked: ConversationArchitectureTests (engine references, the test AGENTS.md names for the invariant); MergeSafetyTests 'a cherry-pick' row (sequencer folder holds the merge); PlanPricingTests 'Budget: 900','70' row (budget given at approval); DriverTests .claude row (harness settings, ProtectedPaths(null) == BuiltInProtectedPaths); the NamingTests Bad theory (bad call alone); One_commit_by_someone_else... (branch moved by someone else); OpenByPressAsync and DismissByEscapeAsync helpers plus A_dismissed_panel_stays_shut... (BarScriptTests); A_task_writes_its_summary_from_its_own_log (address front matter, same log gives same summary). - Merges are coherent and keep every assertion: AddressEngine concurrency (still asserts TST-TK-1..4), Intervening send-back summaries, LimitDriving check-still-runs and own-budget raise, PlanWorkflow sized steps, PlanFinishing no-document row, HardeningTests task-exists into TaskAddressStartTests. - Not verified: the author's last message with the list of removals and the counts by tier was not given to me, so I could not compare it with the diff. Most listed files (including all Plan* files but three) are unchanged, which I took as 'little to remove'; I did not re-sweep them. Ticking r.17, and r with it, is right: r.17 was the last open part. The check passed: build exit 0, 7,316 first-tier tests."

## Files reported changed

- `tests/Salon.Engine.Tests/AddressEngineTests.cs`
- `tests/Salon.Engine.Tests/DriverTests.cs`
- `tests/Salon.Engine.Tests/HardeningTests.cs`
- `tests/Salon.Engine.Tests/InterveningTests.cs`
- `tests/Salon.Engine.Tests/LimitDrivingTests.cs`
- `tests/Salon.Engine.Tests/NamingTests.cs`
- `tests/Salon.Engine.Tests/PartsTests.cs`
- `tests/Salon.Engine.Tests/PlanFinishingTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
- `tests/Salon.Engine.Tests/RecordsTests.cs`
- `tests/Salon.Engine.Tests/ReviewFixTests.cs`
- `tests/Salon.Engine.Tests/Scripts/BarScriptTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
