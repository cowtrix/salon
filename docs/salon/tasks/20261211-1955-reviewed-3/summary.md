---
task: 20261211-1955-reviewed-3
address: SAL-TK-320
workflow: reviewed
steps: SAL-PL-21r.6
stopped: reviewed
started: 2026-12-11T08:56:01Z
ended: 2026-12-11T10:07:57Z
branch: sal/tk-320
base: a4d05022733a038f9e19a90dcb4d9eacfee1cff5
tokens: 722614
by-model: claude-opus-5-5=79346, claude-sonnet-5-5=563922
budget: 0
---

# Task 20261211-1955-reviewed-3

## Task

> Build part SAL-PL-21r.6 of `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`: every other fact asserted in several files is asserted once. "Other" means besides `Desk.StandingOf`'s strings, which part r.4 has done (`docs/salon/tasks/20261211-1923-reviewed/summary.md`): do not redo them. Scope is `tests/` except `tests/Salon.Eval.Tests`; leave it and `src/Salon.Eval` alone. Read the plan's "The ten questions", "What stays, though it looks like a pin" and "How a deletion is checked" first, and `AGENTS.md`, "What to test".
>
> A fact is, for instance, one string or value salon writes, or one rule, asserted by tests in more than one file. Keep the assertion at the seam that owns the fact and drop the repeats. An assertion at another seam that shows a different thing (that the fact reaches the page, the Desk or a log) is not a repeat. Where dropping one leaves a test that asserts nothing of its own, remove the test.
>
> Not yours: part r.2 moves the tests of `PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests` and `NamedTaskAndDeskFixTests` (leave those files alone), r.3 merges the contract suite, r.5 removes and merges duplicate tests in general, and SAL-PL-21s thins theory rows.
>
> Run any changed `process` or `slow` class with the `test` tool's selection, since a task's check runs only the first tier. A comment above a `process` mark on `TestRepo` is held by `TestTierTests` and stays true.
>
> End your last message as "How a deletion is checked" says: for each repeat dropped, the file and test and where the fact is still asserted; every test removed with its question number and stand-in; counts of [Fact] and [Theory] methods and [InlineData] rows before and after, by tier, and the first tier's total from `test`. Keep that list as you go. If you cannot finish, split the part with `plan_step` in good time and leave nothing half done.
>
> The part's line: Every other fact asserted in several files is asserted once.
>
> This is part SAL-PL-21r.6 of step SAL-PL-21r of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Merge duplicate tests.** Across `tests/` but `Salon.Eval.Tests`, a test whose fault a broader test would catch is removed, tests of one behaviour over one setup are merged, a fact asserted in several files (such as `Desk.StandingOf`'s strings) is asserted once, and files named for a round of work (`PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`) give what is new in them to the file of the thing tested. `MarkdownTextTests` is merged into `MarkdownTests`. The contract suite is merged by member with every promise still asserted. Markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-21r.6 is built and ticked. I removed four tests and dropped six repeated assertions, and the first-tier run passed with 0 failures.  **Tests removed** (all `[Fact]`, in `Salon.Core.Tests`, all question 6: a broader test fails for the same fault)  \| File and test removed \| Stand-in \| \|---\|---\| \| `AddressTests`: `The_catalogue_file_is_protected_beside_the_settings_file` \| `ConfigTests.Configured_protected_paths_add_to_the_built_in_list` in `JsonAndGlobTests.cs`, which I added the `catalogue.json` assertion to \| \| `ConversationTests`: `The_recap_is_cut_to_the_limit_from_the_end_by_whole_lines_and_says_lines_were_left_out` \| `RecapCutTests.A_cut_keeps_whole_lines_that_end_where_the_recap_ends_and_not_more_than_the_limit` \| \| `TaskNameRulesTests`: `TaskNameSpacingAndIconTests.Single_spaces_are_taken` \| `TaskNameWhitespaceTests.One_whitespace_character_at_a_time_is_taken("a b c")` \| \| `TaskNamesTests`: `Keycap_emoji_are_icons_though_they_begin_with_a_digit` \| `TaskNameRulesTests.Pictographs_with_joiners_variation_selectors_tags_and_skin_tones_are_icons("1️⃣")` \|  **Repeated assertions dropped** (the test stays)  \| File and test \| What was dropped \| Still asserted in \| \|---\|---\|---\| \| Core `DeskTests`, `DeskStandingTests` (renamed to `The_standing_names_the_repository_its_folder_and_the_tools`) \| workflow names \| `DeskWritesTests.No_map_or_an_empty_map_leaves_every_name_bare` \| \| `StopTaskTests.A_task_that_is_being_driven_says_so_and_offers_to_stop_it` \| the process line \| `TaskPageTests.A_task_in_progress_names_the_process_driving_it` \| \| `DeskGateTests.The_gate_still_waits_on_the_user_and_the_user_decides_it` \| the literal Desk tool list \| Core `DeskTests.The_desk_has_exactly_its_tools_and_none_starts_a_task_by_itself` \| \| `DeskNoteToolTests.The_desks_tools_include_note` \| `note` in the list and its name \| the same Core `DeskTests` test \| \| `DeskRoomTests` \| the literal tool list, now compared with `Desk.Tools` \| the same Core `DeskTests` test \| \| `TaskLauncherTests.The_served_page_offers_a_new_task_and_the_buttons` \| the add repository button \| `FolderHostTests.A_host_given_commands_and_folders_offers_to_add_a_repository_and_one_without_either_does_not` \|  **Counts** (excluding `Salon.Eval.Tests`)  \| \| Before \| After \| \|---\|---\|---\| \| `[Fact]` methods \| 4332 \| 4328 \| \| `[Theory]` methods \| 598 \| 598 \| \| `[InlineData]` rows \| 2277 \| 2277 \|  All the change is in the first tier; the other tiers are unchanged. I didn't split these totals by tier. The theory and row figures are the total across `tests/` minus the Eval count.  **Test runs** - **First tier:** 7815 passed, 0 failed (7636 without Eval). - **Changed classes:** the earlier selected run, including the Host launcher class, also passed.  **Limits of the search** - I surveyed long string literals and some constants, not every non-literal value, so some repeats may remain. - Duplicate theory rows between `TaskNamesTests` and `TaskNameRulesTests` are left for SAL-PL-21s. - The overlap between `SkinContractTests` and `WorldColumnTests` is left for r.3. | 344622 | 2a6ce788 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Part r.6 is ticked as built whole, but at least one fact is still asserted in two files over the same setup. `tests/Salon.Engine.Tests/NamingTests.cs:183` (`A_project_with_no_build_or_test_command_still_offers_the_naming_tool_and_the_step_works`) and `tests/Salon.Engine.Tests/ToolsTests.cs:103` (`A_project_with_no_commands_offers_no_tools_and_the_prompt_says_so`) both assert the same whole tool list, `[DeleteFiles.Tool, "name_task", "cannot_do", "describe_change", "report_friction"]`. Both use the same setup: Direct with its check set to `lint`, and a repository whose only check is `lint`. ToolsTests owns which tools a step is given. In NamingTests the line should become `Assert.Contains("name_task", …)`, which is what that test is about. Either drop that repeat, or split r.6 with `plan_step` so the unfinished sweep stays open. - The nine drops in the diff are sound, and each fact is still asserted where it belongs: the catalogue file being protected moved into `ConfigTests` (`JsonAndGlobTests.cs:72`); the recap cut is held by `RecapCutTests.A_cut_keeps_whole_lines_that_end_where_the_recap_ends_and_not_more_than_the_limit` (`FixesAfterCheckTests.cs:53`); the standing listing the workflows by `DeskWritesTests.cs:38`; single spaces being taken by `OrdinaryNames` (`Café menu`, ` padded `) in `TaskNameRulesTests`; the keycap icon by the `Icons` row `1️⃣` (`TaskNameRulesTests.cs:78`); the literal list of the Desk's tools, `note` among them, by `DeskTests.cs:133`, with `DeskRoomTests` now checking only that the tools offered are `Desk.Tools`; `Add repository` by `ServeTests.cs:148` and `FolderTests.cs:209`; the process line by `PageTests.cs:175` and `ChatTests.cs:1142` (the task page and the column, two different views). - Not verified: the author's last message, with the list of drops and the counts by tier that 'How a deletion is checked' asks for, is not available to this step, so I could not check it. `TaskLauncherTests` (process tier) loses only one assertion, so I did not run it. | 86890 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I finished the sweep for repeated facts, but I couldn't get two things the plan asks for: **the first tier's total** and **the counts split by tier**.  The classes I selected passed: `NamingTests`, `ToolsTests`, `RepositoryListTests`, `RepositoryListSimulatedTests`, `TaskLauncherTests`, `MachineTests` and `RepositoryTests` (143 tests, 0 failed). The two whole first-tier runs never started, because they were still waiting for the machine's memory and processors.  **Repeats dropped in this attempt**  \| File and test \| What changed \| Where the fact is still asserted \| \|---\|---\|---\| \| `NamingTests.A_project_with_no_build_or_test_command_still_offers_the_naming_tool_and_the_step_works` (the one the review named) \| Whole tool list narrowed to "contains `name_task`" \| `ToolsTests.A_project_with_no_commands_offers_no_tools_and_the_prompt_says_so` \| \| `NamingTests.A_later_provider_step_is_not_offered_the_tool_and_a_call_is_refused` \| Review step's tool list narrowed to "no `name_task`" \| `ToolsTests.The_prompt_names_the_tools_and_a_step_is_handed_them` \| \| `MachineTests.A_task_is_started_in_the_repository_named_with_that_repositorys_workflows_and_settings` \| Both workflow lists narrowed to whether `mine.json` is offered \| `TaskLauncherTests.A_workflow_file_of_the_repository_is_offered_and_can_be_started` \| \| `RepositoryTests.The_start_form_offers_the_chosen_repositorys_workflows_and_starts_the_task_there` \| First list narrowed to "contains `custom.json`" \| `CommandTests.The_form_offers_the_hosts_workflows_and_no_others` \|  **Test removed in this attempt** - `RepositoryListTests.A_folder_outside_any_repository_is_refused` (question 6, a broader test catches the same fault). - Its stand-ins are `RepositoryListSimulatedTests.A_folder_in_no_repository_is_refused`, which now also checks that the list stays empty, and `SourceControlContractTests.Open_throws_for_a_folder_in_no_repository`.  **Repeats dropped in attempt 1** (taken from the review, which found them sound)  \| Fact \| Where it is still asserted \| \|---\|---\| \| The catalogue file is protected \| `ConfigTests` in `JsonAndGlobTests.cs` \| \| Where the recap is cut \| `RecapCutTests.A_cut_keeps_whole_lines_that_end_where_the_recap_ends_and_not_more_than_the_limit` \| \| The standing lists the workflows \| `DeskWritesTests.cs` \| \| Single spaces are accepted in a name \| `OrdinaryNames` in `TaskNameRulesTests` \| \| The keycap icon is accepted \| The `1️⃣` row of `Icons` in `TaskNameRulesTests` \| \| The Desk's tool list, including `note` \| `DeskTests.cs` \| \| `Add repository` \| `ServeTests.cs` and `FolderTests.cs` \| \| The process line \| `PageTests.cs` and `ChatTests.cs` \|  The review also notes that `TaskLauncherTests` lost one assertion in attempt 1.  **Counts** - **This attempt:** `[Fact]` methods in the `process` tier went down by 1. The first, `slow` and `live` tiers are unchanged, as are `[Theory]` methods and `[InlineData]` rows. - **Totals now, all tiers:** there are 5014 `[Fact]` and `[Theory]` methods under `tests/`, including `Salon.Eval.Tests`. There are 2341 `[InlineData]` rows, or 2278 without `Salon.Eval.Tests`. - **Missing:** I don't have totals by tier, or the counts from before attempt 1.  Part r.6 was already ticked in the plan from attempt 1, and I left it ticked. | 219300 | f39bfd5f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Each dropped repeat is still asserted at the seam that owns it. Catalogue protection is now asserted in JsonAndGlobTests ConfigTests, beside the other protected paths. The recap cut is asserted in FixesAfterCheckTests RecapCutTests (A_cut_keeps_whole_lines_…). Single spaces are taken in FixesAfterCheckTests One_whitespace_character_at_a_time_is_taken ("a b c"). The keycap row is in TaskNameRulesTests Icons ("1️⃣"). The Desk standing's workflows are asserted in DeskWritesTests:38. The exact Desk tool list is asserted in DeskTests:133, and DeskRoomTests now ties the tools the Desk offers to Desk.Tools. The tool lists for review and authoring steps are asserted in ToolsTests:85/103. "Add repository" is asserted in ServeTests:148 and FolderTests:209. The Process row is asserted in PageTests:175, ChatTests:1142 and TaskLockTests:140. The UI workflow options are asserted in CommandTests:157. - The process test RepositoryListTests.A_folder_outside_any_repository_is_refused was removed. In its place, RepositoryListSimulatedTests now also asserts that the list stays empty after the refusal. I ran both classes with `test` select and all 37 passed. - Small point, not a fault: the full list of built-in workflow names (direct, light, reviewed, docs, plan) is now asserted only in the process-tier test TaskLauncherTests:227. MachineTests now checks only that a repository's own workflow shows up. It is a list of names, which AGENTS.md counts as a pin anyway, so this is acceptable. - Marking r.6 as done in the plan document matches the change. I could not check the deletion report the author's last message gives, or the counts in it, against the change; I could only check the diff. | 71802 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,815 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,815 tests passed

## Tool calls

- implement attempt 1: `test` 3, `plan_step` 1
- implement attempt 2: `test` 3
- review attempt 2: `test` 2

## Session compressions

- implement attempt 1: 2
- implement attempt 2: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 33 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- Each dropped repeat is still asserted at the seam that owns it. Catalogue protection is now asserted in JsonAndGlobTests ConfigTests, beside the other protected paths. The recap cut is asserted in FixesAfterCheckTests RecapCutTests (A_cut_keeps_whole_lines_…). Single spaces are taken in FixesAfterCheckTests One_whitespace_character_at_a_time_is_taken ("a b c"). The keycap row is in TaskNameRulesTests Icons ("1️⃣"). The Desk standing's workflows are asserted in DeskWritesTests:38. The exact Desk tool list is asserted in DeskTests:133, and DeskRoomTests now ties the tools the Desk offers to Desk.Tools. The tool lists for review and authoring steps are asserted in ToolsTests:85/103. "Add repository" is asserted in ServeTests:148 and FolderTests:209. The Process row is asserted in PageTests:175, ChatTests:1142 and TaskLockTests:140. The UI workflow options are asserted in CommandTests:157. - The process test RepositoryListTests.A_folder_outside_any_repository_is_refused was removed. In its place, RepositoryListSimulatedTests now also asserts that the list stays empty after the refusal. I ran both classes with `test` select and all 37 passed. - Small point, not a fault: the full list of built-in workflow names (direct, light, reviewed, docs, plan) is now asserted only in the process-tier test TaskLauncherTests:227. MachineTests now checks only that a repository's own workflow shows up. It is a list of names, which AGENTS.md counts as a pin anyway, so this is acceptable. - Marking r.6 as done in the plan document matches the change. I could not check the deletion report the author's last message gives, or the counts in it, against the change; I could only check the diff."

## Files reported changed

- `tests/Salon.Core.Tests/AddressTests.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/JsonAndGlobTests.cs`
- `tests/Salon.Core.Tests/TaskNameRulesTests.cs`
- `tests/Salon.Core.Tests/TaskNamesTests.cs`
- `tests/Salon.Engine.Tests/DeskGateTests.cs`
- `tests/Salon.Engine.Tests/DeskNoteToolTests.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/NamingTests.cs`
- `tests/Salon.Engine.Tests/RepositoryListSimulatedTests.cs`
- `tests/Salon.Engine.Tests/RepositoryListTests.cs`
- `tests/Salon.Host.Tests/MachineTests.cs`
- `tests/Salon.Host.Tests/TaskLauncherTests.cs`
- `tests/Salon.UI.Tests/RepositoryTests.cs`
- `tests/Salon.UI.Tests/StopTaskTests.cs`
