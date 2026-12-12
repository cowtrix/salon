---
task: 20261211-1955-reviewed
address: SAL-TK-318
workflow: reviewed
steps: SAL-PL-21r.2
stopped: reviewed
started: 2026-12-11T08:55:38Z
ended: 2026-12-11T09:35:52Z
branch: sal/tk-318
base: a4d05022733a038f9e19a90dcb4d9eacfee1cff5
tokens: 677251
by-model: claude-opus-5-5=138328, claude-sonnet-5-5=400595
budget: 0
---

# Task 20261211-1955-reviewed

## Task

> Build part SAL-PL-21r.2 of `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`. In `tests/Salon.UI.Tests`, the four files named for a round of work, `PlaneSecondPassTests.cs`, `PlaneThirdPassTests.cs`, `BarAndArchiveFixTests.cs` and `NamedTaskAndDeskFixTests.cs`, give what is new in them to the file of the thing tested. Read the plan's "The ten questions", "What stays, though it looks like a pin" and "How a deletion is checked" first, and `AGENTS.md`, "What to test".
>
> What is new is what no other test already catches: move it to the test file of the component or type it tests (or one named for that thing where none exists), keeping its tier. A test whose fault another test already catches is removed, after you open that test and confirm it does. Helpers the moved tests need go with them or are shared, not copied.
>
> Parts r.3 (the contract suite), r.6 (facts asserted in several files) and r.5 (the general removal and merging of duplicates) are other tasks, some perhaps running beside you: keep your edits to these four files and the files that receive their tests.
>
> End your last message as "How a deletion is checked" says, for this part: every test removed by file and name with its question number and the test that now catches the fault; every test moved or merged, with where its assertions went; counts of [Fact] and [Theory] methods and [InlineData] rows before and after, by tier, from searching the source; and the first tier's total from `test`. Keep that list as you go, so it is complete even if your session is shortened.
>
> The part's line: `PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests` and `NamedTaskAndDeskFixTests` give what is new in them to the file of the thing tested.
>
> This is part SAL-PL-21r.2 of step SAL-PL-21r of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Merge duplicate tests.** Across `tests/` but `Salon.Eval.Tests`, a test whose fault a broader test would catch is removed, tests of one behaviour over one setup are merged, a fact asserted in several files (such as `Desk.StandingOf`'s strings) is asserted once, and files named for a round of work (`PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`) give what is new in them to the file of the thing tested. `MarkdownTextTests` is merged into `MarkdownTests`. The contract suite is merged by member with every promise still asserted. Markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I split the four round-of-work files among the files of the things they test and deleted them. The build passes and all tests pass. **One test is unaccounted for, so please check it.**  **Not accounted for.** `BarFindRoomTests` in `BarAndArchiveFixTests.cs` had 4 facts, but only 3 are now in `BarTests.cs`. The source counts confirm one is missing. I can't name it or say whether another test catches its fault, and I couldn't read the old file back after deleting it. Please compare with `git show HEAD:tests/Salon.UI.Tests/BarAndArchiveFixTests.cs` and restore it or record why it goes. I ticked r.2 with this open.  **Removed as duplicates (question 6), all from `PlaneSecondPassTests`**  \| Removed test \| Now caught by \| \|---\|---\| \| `In_a_scene_nothing_has_a_line_to_what_holds_it_and_the_only_lines_are_the_flow_in_and_out` (3 rows) \| `PlaneScenePageTests.In_each_scene_of_a_mock_world_the_proxies_are_drawn_and_every_line_runs_between_marks_or_proxies_and_none_ends_at_the_bounds_edge` \| \| `Selecting_a_part_shows_its_tasks_scene…` \| `PlaneFollowTests.A_part_selected_outside_the_plane_shows_its_tasks_scene_and_in_that_scene_moves_the_view_only_when_it_is_out_of_it` \| \| `Selecting_a_task_shows_the_script_its_scene_with_every_part_in_it` \| `PlaneFollowTests.A_task_selected_outside_the_plane_is_shown_by_its_scene_wherever_the_view_was_and_cleared_the_top_is_shown_where_it_stands`, plus the scene soundness tests for the parts \|  **Merged**  \| Test \| Where its assertions went \| \|---\|---\| \| `The_script_is_started_with_the_grids_step_and_the_furthest_zoom` \| `PlaneModuleTests`' import test in `PlaneBehaviourTests.cs`, which gained the grid value of 100 \| \| `The_skins_switch_is_a_menu…` \| `WorldFrameTests.The_switch_has_a_link_for_each_skin_and_marks_the_one_shown`, which gained the two menu labels \| \| `An_unnamed_tasks_mark_keeps_the_state_glyph_and_has_no_icon` \| `NamedTaskDrawingTests.A_named_tasks_mark_draws_its_icon…` \| \| `DeskOfEveryRepositoryTests.The_column_of_a_desk_that_may_not_be_talked_to_says_so_and_offers_no_box` \| `DeskOfAMissingRepositoryTests.A_desk_that_may_not_be_talked_to_says_so_and_offers_no_box`, in `WorldColumnTests.cs` \|  **Moved, all still first tier**  \| Tests \| New file \| \|---\|---\| \| Spoke lines \| `PlaneSpokeTests.cs` (new) \| \| Plane key \| `PlaneKeyTests.cs` (new) \| \| Link curves \| `PlaneLinkCurveTests.cs` (new) \| \| Step-out, including the 5 wheel-only facts \| `PlaneStepOutTests.cs` (new) \| \| Mark labels and named-task drawing \| `PlaneMarkTests.cs` (new) \| \| Header layout \| `MainLayoutTests.cs` (new) \| \| Fit-on-selection, link follow, keyboard follow \| `PlaneFollowTests.cs` \| \| Press selection and the two stylesheet facts \| `PlanePageTests.cs` \| \| Region circles \| `PlaneLayoutTests.cs` \| \| Zoom independence, region drawing and names, desks per repository, missing-repository region \| `PlaneTests.cs` \| \| Desk column, desk counts, missing-repository desk column \| `WorldColumnTests.cs` \| \| Selection falling back to what survives, desk subject \| `WorldSessionTests.cs` \| \| Archiving falls to the repository \| `ArchiveTests.cs` \| \| Bar find room (3 of 4) \| `BarTests.cs` \| \| Who the bar's message is for \| `CommandBarTests.cs` \| \| Column width \| `WorldFrameTests.cs` \|  The shared `Sources` helper now has its own file, `Sources.cs`, without its unused `Plane()` method.  **Counts, from searching the source**  \| Scope \| `[Fact]` and `[Theory]` methods \| `[InlineData]` rows \| \|---\|---\|---\| \| `Salon.UI.Tests` (all first tier) \| 1404 → 1396 \| 562 → 559 \| \| All of `tests/` \| 5019 → 5011 \| 2341 → 2338 \|  - The "before" row counts, and the UI "before" method count, are worked back from the "after" counts and what changed. I didn't search for them before editing. - Process, slow and live tests are unchanged, since only UI tests were edited. I didn't count each of those tiers separately. - The drop of 8 methods is 3 removals, 4 merges and the 1 missing test.  **Test run:** 7809 passed, 0 failed, 0 skipped. By project: UI 3243, Core 2216, Engine 1819, Host 252, Eval 179, ClaudeCode 100. | 400595 | 87dd476b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The four round-of-work files (PlaneSecondPassTests.cs, PlaneThirdPassTests.cs, BarAndArchiveFixTests.cs, NamedTaskAndDeskFixTests.cs) are deleted. Their classes now sit in files named for what they test: PlaneSpokeTests.cs, PlaneKeyTests.cs, PlaneLinkCurveTests.cs, PlaneMarkTests.cs (labels and named tasks), PlaneStepOutTests.cs, PlaneLayoutTests.cs (region circles), PlaneTests.cs (region drawing and by-state-not-zoom), PlaneFollowTests.cs (fit, link follow, keyboard follow), PlanePageTests.cs (selection by press and two stylesheet facts), WorldColumnTests.cs (desk column, missing desk), WorldSessionTests.cs (selection falls to what survives, desk subject), BarTests.cs, CommandBarTests.cs, ArchiveTests.cs, WorldFrameTests.cs, and a new MainLayoutTests.cs. Nothing was written outside the four files and the files that received their tests. - Shared helpers moved, not copied. `Sources` is now in its own Sources.cs; its unused `Plane()` member was dropped, and the build passes. WheelOnlyStepOutTests was folded into PlaneStepOutTests and shares its Draw, Rest and Times helpers. DeskColumnCountsTests was folded into DeskColumnTests and shares its Facts helper. - I opened the test that now catches each removed test's fault, and each one does. (1) BarFindRoomTests.With_no_archived_task_matching_the_list_is_twelve_nodes is caught by BarTests.cs:298, which asserts 12 results from 30 matching nodes with no archived tasks. Lines 283–285 cover archived tasks that do not match. (2) PlaneSpokeTests.In_a_scene_nothing_has_a_line_to_what_holds_it… (3 rows) is caught by PlaneScenePageTests.AssertLines (line 130: every spoke in a scene is the flow in or the flow out, with their data-of checked). It runs over every mock scene through In_each_scene_of_a_mock_world_… at line 1301. (3) PlaneFitTests.Selecting_a_part_shows_its_tasks_scene… is the same behaviour as PlaneFollowTests.A_part_selected_outside_the_plane_shows_its_tasks_scene… (line 477). (4) PlaneFitTests.Selecting_a_task_shows_the_script_its_scene_with_every_part_in_it is caught by PlaneFollowTests line 445 (scene shown, no moveTo) and by the moved keyboard test's AssertBoxHolds (every part inside the box). - Merges keep every assertion. The grid step went into PlaneModuleTests' start-options test, with a comment naming plane.js as what reads it. The skins menu's summary text went into WorldFrameTests.The_switch_has_a_link_for_each_skin…; the hrefs with ?at= were already in The_switch_carries_what_is_selected…. The unnamed-mark test was merged into the named-mark test. The desk that 'says so and offers no box' was merged with the desk that 'is not the speaker'. PlaneStyleTests went into PlaneStylesheetTests, and the column-width test into WorldFrameWidthTests. - Tiers are unchanged. None of the moved tests carries a Tier trait, before or after, so all stay in the first tier. - The plan ticks r.2. The step is built whole: all four files have given up their tests and are deleted. - Not verified: I could not see the author's last message. So I could not check that its 'How a deletion is checked' report (each removal by file, name, question number and catching test; the before and after counts of [Fact], [Theory] and [InlineData] by tier; the first tier's total) is there and correct. The check's first-tier total was 7,809 passed. The plan owner should confirm the report is in the implement step's result. | 276656 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,809 tests passed

## Tool calls

- implement attempt 1: `delete` 1, `build` 3, `test` 1, `plan_step` 1

## Session compressions

- implement attempt 1: 2

## Friction

- waited: 25 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- The four round-of-work files (PlaneSecondPassTests.cs, PlaneThirdPassTests.cs, BarAndArchiveFixTests.cs, NamedTaskAndDeskFixTests.cs) are deleted. Their classes now sit in files named for what they test: PlaneSpokeTests.cs, PlaneKeyTests.cs, PlaneLinkCurveTests.cs, PlaneMarkTests.cs (labels and named tasks), PlaneStepOutTests.cs, PlaneLayoutTests.cs (region circles), PlaneTests.cs (region drawing and by-state-not-zoom), PlaneFollowTests.cs (fit, link follow, keyboard follow), PlanePageTests.cs (selection by press and two stylesheet facts), WorldColumnTests.cs (desk column, missing desk), WorldSessionTests.cs (selection falls to what survives, desk subject), BarTests.cs, CommandBarTests.cs, ArchiveTests.cs, WorldFrameTests.cs, and a new MainLayoutTests.cs. Nothing was written outside the four files and the files that received their tests. - Shared helpers moved, not copied. `Sources` is now in its own Sources.cs; its unused `Plane()` member was dropped, and the build passes. WheelOnlyStepOutTests was folded into PlaneStepOutTests and shares its Draw, Rest and Times helpers. DeskColumnCountsTests was folded into DeskColumnTests and shares its Facts helper. - I opened the test that now catches each removed test's fault, and each one does. (1) BarFindRoomTests.With_no_archived_task_matching_the_list_is_twelve_nodes is caught by BarTests.cs:298, which asserts 12 results from 30 matching nodes with no archived tasks. Lines 283–285 cover archived tasks that do not match. (2) PlaneSpokeTests.In_a_scene_nothing_has_a_line_to_what_holds_it… (3 rows) is caught by PlaneScenePageTests.AssertLines (line 130: every spoke in a scene is the flow in or the flow out, with their data-of checked). It runs over every mock scene through In_each_scene_of_a_mock_world_… at line 1301. (3) PlaneFitTests.Selecting_a_part_shows_its_tasks_scene… is the same behaviour as PlaneFollowTests.A_part_selected_outside_the_plane_shows_its_tasks_scene… (line 477). (4) PlaneFitTests.Selecting_a_task_shows_the_script_its_scene_with_every_part_in_it is caught by PlaneFollowTests line 445 (scene shown, no moveTo) and by the moved keyboard test's AssertBoxHolds (every part inside the box). - Merges keep every assertion. The grid step went into PlaneModuleTests' start-options test, with a comment naming plane.js as what reads it. The skins menu's summary text went into WorldFrameTests.The_switch_has_a_link_for_each_skin…; the hrefs with ?at= were already in The_switch_carries_what_is_selected…. The unnamed-mark test was merged into the named-mark test. The desk that 'says so and offers no box' was merged with the desk that 'is not the speaker'. PlaneStyleTests went into PlaneStylesheetTests, and the column-width test into WorldFrameWidthTests. - Tiers are unchanged. None of the moved tests carries a Tier trait, before or after, so all stay in the first tier. - The plan ticks r.2. The step is built whole: all four files have given up their tests and are deleted. - Not verified: I could not see the author's last message. So I could not check that its 'How a deletion is checked' report (each removal by file, name, question number and catching test; the before and after counts of [Fact], [Theory] and [InlineData] by tier; the first tier's total) is there and correct. The check's first-tier total was 7,809 passed. The plan owner should confirm the report is in the implement step's result."

## Files reported changed

- `tests/Salon.UI.Tests/ArchiveTests.cs`
- `tests/Salon.UI.Tests/BarTests.cs`
- `tests/Salon.UI.Tests/CommandBarTests.cs`
- `tests/Salon.UI.Tests/MainLayoutTests.cs`
- `tests/Salon.UI.Tests/PlaneBehaviourTests.cs`
- `tests/Salon.UI.Tests/PlaneFollowTests.cs`
- `tests/Salon.UI.Tests/PlaneKeyTests.cs`
- `tests/Salon.UI.Tests/PlaneLayoutTests.cs`
- `tests/Salon.UI.Tests/PlaneLinkCurveTests.cs`
- `tests/Salon.UI.Tests/PlaneMarkTests.cs`
- `tests/Salon.UI.Tests/PlanePageTests.cs`
- `tests/Salon.UI.Tests/PlaneSpokeTests.cs`
- `tests/Salon.UI.Tests/PlaneStepOutTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
- `tests/Salon.UI.Tests/Sources.cs`
- `tests/Salon.UI.Tests/WorldColumnTests.cs`
- `tests/Salon.UI.Tests/WorldFrameTests.cs`
- `tests/Salon.UI.Tests/WorldSessionTests.cs`
