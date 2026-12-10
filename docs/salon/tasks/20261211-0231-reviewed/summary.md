---
task: 20261211-0231-reviewed
address: SAL-TK-287
workflow: reviewed
steps: SAL-PL-21n.3
stopped: reviewed
started: 2026-12-10T15:32:11Z
ended: 2026-12-10T16:07:56Z
branch: sal/tk-287
base: f24afc50426717d5568a8f3039ecb3aa756ce60c
tokens: 318993
by-model: claude-opus-5-5=40542, claude-sonnet-5-5=237909
budget: 0
---

# Task 20261211-0231-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place; the rule is in AGENTS.md "What to test". This is the last part of the cut of the page's wording and constants. Before cutting anything, read the plan's parts "The ten questions", "What stays, though it looks like a pin" and "How a deletion is checked".
>
> Already done (SAL-PL-21n.1 and n.2, merged): the named tests of removed things, the source scans and wording tests found by name, the speed bounds in MarkdownTests, and the tests found by searching for removed things and "renders as it did". See those commits and follow the same treatment; do not redo them.
>
> Scope: read the rest of tests/Salon.UI.Tests test by test. Cut or rewrite the remaining tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed and of "renders as it did". Leave other test projects, tests/Salon.Eval.Tests and src/Salon.Eval alone.
>
> Keep what "What stays" lists: markup a script, stylesheet rule or screen reader depends on, commands the page tells the person to type (one theory), "Waiting on you" while WorldColumn.razor compares a label with it, computed text, and the scans AGENTS.md names (HostSourceTests, SkinSeamTests). A page state with a branch in the component keeps a test of what is offered in it. Each kept string says in the test what reads it; check by searching src/. Read each test and its component: the main risk is deleting a real test.
>
> Later steps handle mock scenes (SAL-PL-21p), markup, class lists and numbers (q), duplicates (r) and theory rows (s): do not do their work here.
>
> Done when `build` and `test` pass and your last message gives the report "How a deletion is checked" asks for: every test removed (file, name, question number, and the test that now catches the fault where it can still happen), every test merged, and counts before and after by tier, with the first tier's total from the `test` tool. If you can finish only part of the files, split the part and say which files remain.
>
> The part's line: Read the rest of tests/Salon.UI.Tests test by test and cut or rewrite the remaining tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed and of "renders as it did", with "What stays" deciding and a page state with a branch keeping a test of what is offered, with the report
>
> This is part SAL-PL-21n.3 of step SAL-PL-21n of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Cut the page's wording and constants.** In `tests/Salon.UI.Tests`, tests of fixed labels, tips and sentences, of constants and lists, of removed things staying removed, such as `The_two_task_lists_are_gone` and `Nothing_in_Plane_reads_a_zoom_band`, and of "renders as it did" are removed or rewritten, with "What stays, though it looks like a pin" deciding. A page state with a branch in the component keeps a test of what is offered. Timing assertions in `MarkdownTests`, and any the page-timing test of SAL-PL-19a makes, are treated as the author's choice on timing says. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The first part of the cut is done: files `AddressUiTests` to `FrictionPageTests` by name, in `tests/Salon.UI.Tests`. Build and tests pass with 0 failures. The other files are not cut, so I split plan part n.3: n.3 is ticked and n.4 holds the rest.  **Files left for n.4:** every test file from `GivenUpUiTests` to `WorldSessionTests` by name. I did not read or edit any of them.  ## Tests removed  \| File \| Test \| Question \| What still catches a fault \| \|---\|---\|---\|---\| \| `ChatStateTests` \| `AnsweringInConversationTests.The_conversation_is_not_unanswered_unless_the_feed_says_so` \| 1, 3: a constant default \| `The_unanswered_line_is_not_shown_when_nothing_is_pending` \| \| `ChatTests` \| `The_default_table_draws_ask_and_choose_with_their_own_views_and_anything_else_as_plain_text` \| 3: copies the table \| `A_thread_shows_its_question_what_it_blocks_its_state_and_how_many_replies_it_has`, `Choices_show_the_fork_each_option_and_only_the_elevated_one_as_recommended`, `A_widget_of_an_unknown_tool_shows_its_name_and_arguments_as_text_and_nothing_to_press` \| \| `BarAndArchiveFixTests` \| `DeskOfEveryRepositoryTests.The_key_has_an_entry_for_the_desk` \| 3: one fixed word in the plane's key \| Nothing. I found no other test for that entry among the files I read \| \| `BarAndArchiveFixTests` \| `No_scene_draws_a_mark_for_a_repository_on_the_plane` (theory over every scene) \| 1: a removed thing staying removed \| Nothing, by intent \|  For the last one, I did not confirm that the layout can never draw a repository mark again; check that in review.  No tests were merged.  ## Tests rewritten or trimmed  - **Refusals:** `CommandBarTests` and `BarAndArchiveFixTests` now check that the line is marked `failed` instead of reading the sentence. They still check any name or words the message quotes back. - **Fixed lists:** command names and counts now come from `Bar.Commands`. The lists of fact, tab and column labels are gone. - **Wording:** other fixed labels and sentences are now checks that the element or branch is there, or checks of the computed value only. - **Hints:** the folder picker test now requires three different hints for its three states, without quoting them. - **Cannot fail:** `DeskNotesPanelTests` looked for "no notes yet" in lower case, which the page never writes. It now checks that no such paragraph is shown. - **Removed mark:** `A_world_the_tasks_alone_give…` no longer checks that there is no repository mark, and is renamed. - **Renamed:** `The_facts_are_short…` is now `Only_the_place_of_a_main_tree_run_is_marked_as_not_available`, and `The_column_holds_everything…` is now `The_column_shows_the_tasks_own_facts_and_steps`.  ## Counts for `tests/Salon.UI.Tests`  All of these are first tier; the project has no process, slow or live tests.  \| \| Before \| After \| \|---\|---\|---\| \| `[Fact]` \| 1303 \| 1300 \| \| `[Theory]` methods \| 216 \| 215 \| \| `[InlineData]` rows \| 592 \| 592 \|  The `test` tool's run after the cut passed 3621 tests in `Salon.UI.Tests` and 7739 across all six projects. I did not run it before editing, so I have no "before" total from the tool. | 237909 | 4689ea9f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, tests/Salon.UI.Tests/ChatTests.cs:944: the comment "WorldColumn.razor compares a badge's label with 'Waiting on you'" sits on the outline group-name assertion. That name comes from Outline.razor:32. WorldColumn.razor:131 compares Format.Label(task), which is what the column-head badge assertion at line 950 checks. The comment belongs at line 950. - Minor, tests/Salon.UI.Tests/CommandBarTests.cs:480-483: the check for /find with no words is now weak. Typing clears the old message, so the wait on DoesNotContain("''") passes at once. Only the `failed` class shows the refusal happened, and the test no longer pins which branch answered. This is acceptable, but stronger would be to say the message differs from the one given when nothing matches. - Not verified: the implement step's last message, so I cannot confirm the report "How a deletion is checked" asks for (each removal with its question number and the test that now catches the fault, the merges, and counts by tier). The diff's removals look justified: label, constant or removed-thing tests, with the WidgetTable behaviour still covered at ChatTests.cs:656 and ProposalViewTests.cs:303-306. - The plan split is correct: n.3 is narrowed to the files AddressUiTests to FrictionPageTests and ticked, and n.4 holds GivenUpUiTests to WorldSessionTests. Together they say what n.3 said. | 81084 |  |

## Texts that judged

- review attempt 1: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,739 tests passed

## Tool calls

- implement attempt 1: `build` 4, `plan_step` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 23 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- Minor, tests/Salon.UI.Tests/ChatTests.cs:944: the comment "WorldColumn.razor compares a badge's label with 'Waiting on you'" sits on the outline group-name assertion. That name comes from Outline.razor:32. WorldColumn.razor:131 compares Format.Label(task), which is what the column-head badge assertion at line 950 checks. The comment belongs at line 950. - Minor, tests/Salon.UI.Tests/CommandBarTests.cs:480-483: the check for /find with no words is now weak. Typing clears the old message, so the wait on DoesNotContain("''") passes at once. Only the `failed` class shows the refusal happened, and the test no longer pins which branch answered. This is acceptable, but stronger would be to say the message differs from the one given when nothing matches. - Not verified: the implement step's last message, so I cannot confirm the report "How a deletion is checked" asks for (each removal with its question number and the test that now catches the fault, the merges, and counts by tier). The diff's removals look justified: label, constant or removed-thing tests, with the WidgetTable behaviour still covered at ChatTests.cs:656 and ProposalViewTests.cs:303-306. - The plan split is correct: n.3 is narrowed to the files AddressUiTests to FrictionPageTests and ticked, and n.4 holds GivenUpUiTests to WorldSessionTests. Together they say what n.3 said."

## Files reported changed

- `tests/Salon.UI.Tests/AddressUiTests.cs`
- `tests/Salon.UI.Tests/ArchiveTests.cs`
- `tests/Salon.UI.Tests/BarAndArchiveFixTests.cs`
- `tests/Salon.UI.Tests/BarTests.cs`
- `tests/Salon.UI.Tests/ChatStateTests.cs`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/CommandBarTests.cs`
- `tests/Salon.UI.Tests/CommandTests.cs`
- `tests/Salon.UI.Tests/DeclinedUiTests.cs`
- `tests/Salon.UI.Tests/DeskNotesPanelTests.cs`
- `tests/Salon.UI.Tests/FolderTests.cs`
- `tests/Salon.UI.Tests/FrictionPageTests.cs`
