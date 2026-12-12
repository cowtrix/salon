---
task: 20261212-0203-reviewed
address: SAL-TK-337
workflow: reviewed
steps: SAL-PL-21r.15
stopped: reviewed
started: 2026-12-11T15:03:17Z
ended: 2026-12-11T15:14:25Z
branch: sal/tk-337
base: 93ca9c6e98018d53b9d8acf12ddb3e769cf5cd0c
tokens: 322193
by-model: claude-opus-5-5=74234, claude-sonnet-5-5=173725
budget: 0
---

# Task 20261212-0203-reviewed

## Task

> Build part SAL-PL-21r.15 of `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`: in every file of `tests/Salon.Engine.Tests` (`Scripts` included) not named as done in the part's line, a test whose fault a broader test would catch is removed, and tests of one behaviour over one setup are merged. Roughly, that is the files after `NoAnswerTests` by name and whatever else the line does not list; take the list from the folder, not from that rule. Read the plan's "The ten questions" (question 6 above all), "What stays, though it looks like a pin", "How a deletion is checked" and "The author's choices" first, and `AGENTS.md`, "What to test".
>
> This is the last of the sweep. The other test projects and the listed Engine files are done (parts r.11 and r.14); leave them alone unless a stand-in has to be written there. Thinning theory rows is SAL-PL-21s: do no more of it than merging two tests needs.
>
> Keep: everything "What stays" names, every test `AGENTS.md` names for an invariant, each scan's check that it found its files, `SimulatedVersusGitTests`, any test that stops a fixture passing for nothing, and the named set of end-to-end tests on real git (SAL-PL-21j). Before removing a test, open the one that is to catch its fault and confirm it does; where none does, keep it, rewrite it or write the stand-in first. A test merged into another keeps its tier, or a cheaper one that can still show the fault, and a first-tier file must not gain anything that starts a process. A comment above a `process` mark on `TestRepo` is held by `TestTierTests` and stays true. Run every changed `process` or `slow` class with the `test` tool's selection, since a task's check runs only the first tier; those runs are slow and may wait in the machine's queue, so select only what you changed.
>
> Go through the files family by family, every file and not a sample, finishing each family before the next, and read no more than a family needs. Get as far as the step's time limit safely allows; finishing all of it is much preferred to another part. If you must split with `plan_step`, name in the part left exactly which files are not yet swept, and leave nothing half done.
>
> End your last message as "How a deletion is checked" says: every test removed by file and name, with its question number and the test that now catches the fault; every test merged, with the test that took its assertions; counts of [Fact] and [Theory] methods and [InlineData] rows before and after, by tier; and the first tier's total from `test`. Write the list down as you go, so it is complete even if your session is shortened.
>
> The part's line: The same in every other file of `Salon.Engine.Tests` (`Scripts` included): all but CatalogueTests, CatalogueSimulatedTests, CatalogueMarkTests, RepositoryListTests, RepositoryListSimulatedTests, RepositoryIconTests, StepMarkTests, StepMarksTests, ArchivedTasksTests, TaskArchiveSimulatedTests, SpendingLimitTests, SpendingLimitSimulatedTests, DeskNotesTests, DeskNoteToolTests, DeskNotesStandingTests, QuestionAnswerTests, QuestionToolTests, ApprovedPlanRulesTests, AssembledStartTests, CannotDoTests, CheckRerunTests, CheckStepRerunTests, CheckTurnTests, ClaimWarningsTests, CommandReportWordingTests, CommandRunnerSeamTests, CommandRunsTests, CommitCommandTests, CommitLinesTests, DeclineAndTagTests, DeleteToolTests, DescribeChangeRunTests, DeskEscalationTests, DeskFrictionReadingTests, DeskGateTests, DeskMergedInLastCommitTests, DeskRepositoryStateToolTests, DocsWorkflowTests, FrictionListTests, FrictionSummaryTests, HumanMovesSummaryTests, KeptReplyTests, LimitResetTests, MergeBackTests and NoAnswerTests.
>
> This is part SAL-PL-21r.15 of step SAL-PL-21r of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Merge duplicate tests.** Across `tests/` but `Salon.Eval.Tests`, a test whose fault a broader test would catch is removed, tests of one behaviour over one setup are merged, a fact asserted in several files (such as `Desk.StandingOf`'s strings) is asserted once, and files named for a round of work (`PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`) give what is new in them to the file of the thing tested. `MarkdownTextTests` is merged into `MarkdownTests`. The contract suite is merged by member with every promise still asserted. Markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I swept 20 files of `Salon.Engine.Tests` and split the part. The build passes, and so does the first tier.  `plan_step` ticked `r.15` for the swept files and wrote the rest as a new part, `r.16`, naming them. These are most of the Engine project: the Conversation, Desk, Driver, Plan, Owner, Queue, Tools and Summary families, and every file in `Scripts`. I did not read them for this sweep, apart from counting them.  **Swept:** FetchTool, WebFetcher, LookTool, PageLooker, HeadlessBrowser, StopTask, StoppedAtItsTime, RetryAfter, RetryWait, StandingChange, UpToDate, RunningTasks, StepFiles, StepLibraryTemplate, ReportTool, ReportFrictionRun, RecordedReply, RightsGrantDriver, RightsGrantSummary and Rights (all `…Tests`). Files not named below needed no change.  **Removed (all question 6)**  \| File \| Test \| Now caught by \| \|---\|---\|---\| \| FetchToolTests \| `Any_still_refuses_private_addresses` (theory, 4 rows) \| `WebFetcherTests.Any_does_not_lift_the_address_rules`, `Local_private_link_local_and_metadata_hosts_are_refused_even_when_listed` and `An_IPv4_mapped_literal_of_a_local_address_is_refused_by_its_address`; the tool's wiring of "any" by `FetchToolTests.Any_still_refuses_a_redirect_to_a_private_address` \| \| RetryAfterTests \| `Giving_up_clears_the_wait` \| `Every_move_out_of_escalation_clears_the_wait` (the `GivenUp` row) \| \| RetryWaitTests \| `A_server_started_after_the_merge_takes_up_the_wait` \| `An_awaited_task_that_was_archived_is_still_found` \| \| RetryWaitTests \| `A_task_finished_unapproved_ended_unmerged_and_an_approved_one_with_its_merge_held_did_not` \| `A_wait_for_a_task_that_ends_unmerged_is_ended_with_the_reason`, `An_approved_task_whose_merge_is_held_is_not_merged_yet` \| \| StandingChangeTests \| `A_second_turn_under_the_same_standing_does_not_give_it_again` \| `A_second_turn_after_the_standing_changed_is_given_the_new_text_once_and_the_turn_after_is_not` (its third turn) \| \| RunningTasksTests \| `A_task_within_the_limit_records_no_wait` \| `A_task_over_the_limit_waits_and_starts_when_one_before_it_no_longer_runs` (the first task) \| \| RightsGrantDriverTests \| `A_workflow_with_no_rights_appends_no_grant` \| `A_step_holding_rights_appends_the_grant_once_at_its_start_and_other_steps_append_nothing` \|  **Merged**  \| File \| Test merged \| Took its assertions \| \|---\|---\|---\| \| FetchToolTests \| `The_count_limit_stops_a_call` \| `The_count_limit_is_for_the_step_over_all_its_attempts` \| \| LookToolTests \| `A_page_that_was_not_served_is_said_with_what_the_command_printed_and_the_call_has_failed` \| The theory formerly `A_serving_command_that_ended_is_said_…`, now `A_page_not_served_fails_the_call_with_what_the_command_printed_and_a_build_is_asked_for_only_where_it_serves_without_one` \| \| StopTaskTests \| `The_stopped_attempt_is_recorded_as_failed_…`, `The_stopped_attempt_reads_as_finished_and_failed_…`, `The_escalation_names_the_step_that_was_running` \| `A_task_that_stalled_part_way_through_a_step_is_escalated_and_given_up_and_finishes` \|  **Counts for `Salon.Engine.Tests`, all tiers together, by searching the source**  \| \| Before \| After \| \|---\|---\|---\| \| `[Fact]` \| 1502 \| 1491 \| \| `[Theory]` \| 170 \| 169 \| \| `[InlineData]` \| 583 \| 579 \|  - **By tier:** everything removed or merged was in the first tier, so the `process`, `slow` and `live` counts are unchanged. I did not count each tier of the whole project separately, which "How a deletion is checked" asks for. - **First-tier total from `test`:** 7357 passed after. The 15 cases removed make it 7372 before, worked out rather than run. - **Engine first tier:** 1771 after, 1786 before, on the same basis. - **Process and slow classes:** I changed none, so I ran none. | 173725 | ddc2f190 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor style slip, not a reason to fail: tests/Salon.Engine.Tests/LookToolTests.cs:207 is missing a space after the comma in `Assert.Equal(told,result.Text...`. - Every removal has a test that catches its fault. FetchToolTests' private-address theory: WebFetcherTests (Any_does_not_lift_the_address_rules, Local_private_link_local_and_metadata_hosts_are_refused_even_when_listed, the private-literal theory under Any). RetryAfterTests.Giving_up_clears_the_wait: the GivenUp row of Every_move_out_of_escalation_clears_the_wait. RetryWaitTests' two removals: An_awaited_task_that_was_archived_is_still_found, A_wait_for_a_task_that_ends_unmerged_is_ended_with_the_reason and An_approved_task_whose_merge_is_held_is_not_merged_yet. RightsGrantDriverTests: the Single(RightsGranted) checks. RunningTasksDriverTests: A_task_over_the_limit's check on 'first'. StandingChangeTests: the third turn of A_second_turn_after_the_standing_changed. - The merges in FetchToolTests, LookToolTests and StopTaskTests keep every assertion of the tests they absorbed, and stay in the first tier with nothing that starts a process. - The plan was split by rewriting r.15 to list the 20 files swept and adding r.16 for the rest. Compared with the folder listing, r.11, r.14, r.15 and r.16 together cover every file that holds tests; only helper files with no tests are in none of them. - Not verified: the 12 files r.15 marks as swept with no change (WebFetcherTests, UpToDateTests, ReportToolTests, RightsTests and others) were not re-swept; test names were skimmed in five of them only. The author's last message was not visible, so its report of removals, merges and counts by tier was not checked. | 148468 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,357 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `plan_step` 1

## Friction

- review finding: review attempt 1: passed with findings: "- Minor style slip, not a reason to fail: tests/Salon.Engine.Tests/LookToolTests.cs:207 is missing a space after the comma in `Assert.Equal(told,result.Text...`. - Every removal has a test that catches its fault. FetchToolTests' private-address theory: WebFetcherTests (Any_does_not_lift_the_address_rules, Local_private_link_local_and_metadata_hosts_are_refused_even_when_listed, the private-literal theory under Any). RetryAfterTests.Giving_up_clears_the_wait: the GivenUp row of Every_move_out_of_escalation_clears_the_wait. RetryWaitTests' two removals: An_awaited_task_that_was_archived_is_still_found, A_wait_for_a_task_that_ends_unmerged_is_ended_with_the_reason and An_approved_task_whose_merge_is_held_is_not_merged_yet. RightsGrantDriverTests: the Single(RightsGranted) checks. RunningTasksDriverTests: A_task_over_the_limit's check on 'first'. StandingChangeTests: the third turn of A_second_turn_after_the_standing_changed. - The merges in FetchToolTests, LookToolTests and StopTaskTests keep every assertion of the tests they absorbed, and stay in the first tier with nothing that starts a process. - The plan was split by rewriting r.15 to list the 20 files swept and adding r.16 for the rest. Compared with the folder listing, r.11, r.14, r.15 and r.16 together cover every file that holds tests; only helper files with no tests are in none of them. - Not verified: the 12 files r.15 marks as swept with no change (WebFetcherTests, UpToDateTests, ReportToolTests, RightsTests and others) were not re-swept; test names were skimmed in five of them only. The author's last message was not visible, so its report of removals, merges and counts by tier was not checked."

## Files reported changed

- `tests/Salon.Engine.Tests/FetchToolTests.cs`
- `tests/Salon.Engine.Tests/LookToolTests.cs`
- `tests/Salon.Engine.Tests/RetryAfterTests.cs`
- `tests/Salon.Engine.Tests/RetryWaitTests.cs`
- `tests/Salon.Engine.Tests/RightsGrantDriverTests.cs`
- `tests/Salon.Engine.Tests/RunningTasksTests.cs`
- `tests/Salon.Engine.Tests/StandingChangeTests.cs`
- `tests/Salon.Engine.Tests/StopTaskTests.cs`
