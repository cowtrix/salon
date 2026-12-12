---
task: 20261211-2308-reviewed
address: SAL-TK-324
workflow: reviewed
steps: SAL-PL-21r.9
stopped: reviewed
started: 2026-12-11T12:08:37Z
ended: 2026-12-11T12:18:50Z
branch: sal/tk-324
base: 5ebfcac3ad0e127a38dfbb72458ed4090fada010
tokens: 341378
by-model: claude-opus-5-5=71072, claude-sonnet-5-5=199234
budget: 0
---

# Task 20261211-2308-reviewed

## Task

> Build part SAL-PL-21r.9 of `docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md`: in `tests/Salon.Engine.Tests` (`Scripts` included) and `tests/Salon.UI.Tests`, a test whose fault a broader test would catch is removed, and tests of one behaviour over one setup are merged. Read the plan's "The ten questions" (question 6 above all), "What stays, though it looks like a pin", "How a deletion is checked" and "The author's choices" first, and `AGENTS.md`, "What to test".
>
> These two are all that is left of this sweep. The other test projects, `MarkdownTextTests`, the round-of-work files, the contract suite and facts asserted in several files are done (parts r.1 to r.8). Thinning theory rows is SAL-PL-21s: do no more of it than merging two tests needs. Leave `tests/Salon.Eval.Tests` and `src/Salon.Eval` alone.
>
> Keep: everything "What stays" names, every test `AGENTS.md` names for an invariant, and each scan's check that it found its files. Before removing a test, open the one that is to catch its fault and confirm it does; where none does, keep it, rewrite it or write the stand-in first. A test merged into another file keeps its tier, or a cheaper one that can still show the fault, and a first-tier file must not gain anything that starts a process. A comment above a `process` mark on `TestRepo` is held by `TestTierTests` and stays true. Run every changed `process` or `slow` class with the `test` tool's selection, since a task's check runs only the first tier.
>
> Take one of the two projects first and finish it, family of files by family, going through every file and not a sample, then the other. Get as far as the step's time limit safely allows before splitting. If you must split with `plan_step`, do it between projects or named families of files, say in the part left exactly which are not yet swept, and leave nothing half done.
>
> End your last message as "How a deletion is checked" says: every test removed by file and name, with its question number and the test that now catches the fault; every test merged, with the test that took its assertions; counts of [Fact] and [Theory] methods and [InlineData] rows before and after, by tier (first, `process`, `slow`, `live`); and the first tier's total from `test`. Write the list down as you go, so it is complete even if your session is shortened.
>
> The part's line: The same in `Salon.Engine.Tests` (`Scripts` included) and `Salon.UI.Tests`, all of both not yet swept.
>
> This is part SAL-PL-21r.9 of step SAL-PL-21r of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md. The step's line, as the user approved it: **Merge duplicate tests.** Across `tests/` but `Salon.Eval.Tests`, a test whose fault a broader test would catch is removed, tests of one behaviour over one setup are merged, a fact asserted in several files (such as `Desk.StandingOf`'s strings) is asserted once, and files named for a round of work (`PlaneSecondPassTests`, `PlaneThirdPassTests`, `BarAndArchiveFixTests`, `NamedTaskAndDeskFixTests`) give what is new in them to the file of the thing tested. `MarkdownTextTests` is merged into `MarkdownTests`. The contract suite is merged by member with every promise still asserted. Markup assertions left in `HostTests.cs` are judged as in SAL-PL-21q. The step reports as "How a deletion is checked" says.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I did only part of r.9: the Plane layout, scene, step-out, follow and stable-layout tests of `Salon.UI.Tests`. I split the step: r.9 is ticked for what was built, r.10 is the rest of `Salon.UI.Tests`, and r.11 is all of `Salon.Engine.Tests`. I stopped because of the step's time limit.  The first tier passed after my last edit: **7562 passed, 0 failed, 0 skipped** (UI 3155, Core 2081, Engine 1819, Host 245, Eval 179, ClaudeCode 83). No `src` files changed.  **Removed** (all question 6):  \| Removed test \| Fault now caught by \| \|---\|---\| \| `PlaneSceneTests.An_agent_with_attempts_is_one_mark_of_its_tasks_scene_and_an_attempt_has_none` \| `PlaneLayoutTests.Parts_have_marks_only_in_their_tasks_scene_and_attempts_in_none`; `PlaneSceneTests.The_scene_of_each_thing_of_a_made_world_is_sound` \| \| `PlaneSceneTests.A_gate_is_the_last_of_its_row` (every gate was alone in its row, so it could not fail) \| `PlaneSceneTests.A_gate_written_before_a_step_of_its_row_still_stands_after_it` \| \| `PlaneSceneTests.A_plan_that_has_ended_is_small_and_what_it_holds_has_no_mark` \| `PlaneTests.A_plan_that_has_ended_is_small_and_what_is_beneath_it_stands_only_in_its_scene_and_its_steps` \| \| `PlaneLayoutTests.The_same_world_gives_the_same_layout` \| `PlaneSceneTests.The_top_of_a_mock_scene_and_the_scene_of_each_thing_in_it_that_holds_one_are_sound`, which now compares regions as well as marks \| \| `PlaneLayoutTests.A_tasks_scene_among_many_holds_an_agent_with_attempts_as_one_mark_and_no_attempt` \| `Parts_have_marks_only_…`, which took its radius check; `PlaneSceneTests.The_scene_of_a_task_of_many_parts_each_of_several_attempts_is_sound_and_holds_no_attempt` \| \| `PlaneLayoutTests.The_marks_of_a_mock_scene_do_not_overlap_at_the_top_nor_in_the_scene_of_its_first_live_task` \| `The_top_of_a_mock_scene_…`; `PlaneLayoutTests.Every_mark_of_a_mock_scene_lies_in_the_circle_of_its_repository_at_the_top`; `Regions_follow_the_lists_order_and_do_not_overlap` \| \| `PlaneLayoutTests.The_same_world_and_the_same_scope_give_the_same_layout` \| `InScene.AssertSound`'s recompute, run by `The_scene_of_each_thing_of_a_made_world_is_sound` \| \| `PlaneLayoutTests.A_task_of_twelve_parts_has_a_scene_that_stays_inside_its_bound` \| `A_tasks_scene_of_many_parts_holds_them_apart_and_inside_its_bound`; `The_scene_of_each_of_several_tasks_live_and_finished_…` \| \| `PlaneTests.No_mark_of_a_plans_scene_or_of_a_steps_lies_on_another_mark` \| `The_top_of_a_mock_scene_…` \| \| `PlaneStepOutTests.With_a_part_selected_zooming_out_leaves_its_tasks_scene_for_the_top` \| `A_part_selected_and_zoomed_out_until_its_tasks_bound_fits_twice_over_selects_nothing_and_leaves_the_tasks_scene` \| \| `PlaneFollowTests.A_repository_level_board_sits_between_the_desk_and_the_first_ring_and_lies_on_no_other_mark` \| `PlaneLayoutTests.A_board_stands_near_the_centre_and_overlaps_nothing`; `The_top_of_a_mock_scene_…` \| \| `PlaneStableLayoutTests.A_wheel_zoom_out_with_nothing_selected_moves_no_mark` \| `PlaneTests.What_is_drawn_is_the_same_at_every_zoom_the_module_reports`; `PlaneStepOutTests.With_nothing_selected_zooming_out_selects_nothing_…` \|  **Merged** (all question 6):  \| Test merged away \| Test that took its assertions \| \|---\|---\| \| `The_scene_of_a_task_among_many_holds_its_parts_apart_and_inside_its_bound` \| `No_two_marks_of_a_region_or_of_a_tasks_scene_in_it_overlap_and_none_lies_outside_it` (the renamed region test) \| \| `A_live_task_of_a_plan_that_has_ended_stands_in_its_steps_scene_as_large_as_a_task` and `A_plan_that_has_ended_with_a_task_still_live_stands_on_the_ring_as_large_as_one_that_runs` \| `A_plan_that_has_ended_with_a_task_still_live_and_that_task_in_its_steps_scene_are_as_large_as_ones_that_run` \| \| `A_tasks_scene_whose_bound_is_seen_less_than_twice_over_is_not_left_when_zoomed_out` \| `A_tasks_scene_is_left_…_twice_over_and_not_before` \| \| `A_selected_task_that_holds_nothing_seen_less_than_twice_over_stays_selected_when_zoomed_out` and `A_step_out_of_a_task_at_the_top_to_its_repository_is_followed_by_the_view_remaining_where_it_is` \| `A_selected_task_that_holds_nothing_steps_out_to_its_repository_…` \| \| `A_repository_not_yet_zoomed_far_out_enough_stays_selected` \| `A_selected_repository_zoomed_far_out_selects_nothing_and_not_before` \|  **Counts for `Salon.UI.Tests`** (all first tier; it has no `process`, `slow` or `live` tests). "Before" is the count after my edits plus what I removed.  \| \| Before \| After \| \|---\|---\|---\| \| `[Fact]` \| 1197 \| 1186 \| \| `[Theory]` \| 199 \| 192 \| \| `[InlineData]` rows \| 559 \| 548 \|  `Salon.Engine.Tests` is unchanged in every tier, and I did not count it.  **Left to do:** - **r.10:** every other `Salon.UI.Tests` file, including the other `Plane*` files and the tests in `PlaneTests` outside `PlaneWithAPlanTests`. - **r.11:** all of `Salon.Engine.Tests`, `Scripts` included. | 199234 | dc3245d6 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. Each removed test was checked against the test that now catches its fault. PlaneFollowTests' board test: PlaneLayoutTests.A_board_stands_near_the_centre_and_overlaps_nothing, plus AssertTopSound over the mock scenes. The two same-layout tests: AssertTopSound, which now also compares regions, and InScene.AssertSound's worked-out-again checks. The mock-scene no-overlap and in-scene tests: PlaneSceneTests.The_top_of_a_mock_scene_and_the_scene_of_each_thing_in_it_that_holds_one_are_sound, Regions_follow_the_lists_order_and_do_not_overlap and the circle check. The twelve-parts and agent-with-attempts tests: ManyParts, SeveralTasks, the several-attempts theory and Parts_have_marks_only..., which now asserts part size. A_gate_is_the_last_of_its_row: each gate stood alone in its row in its shapes, and A_gate_written_before_a_step_of_its_row_still_stands_after_it holds the real case. The ended-plan test: PlaneTests.A_plan_that_has_ended_is_small_and_what_is_beneath_it_stands_only_in_its_scene_and_its_steps. No_mark_of_a_plans_scene...: the mock-scene sound theory run on `plans`. The wheel zoom-out with nothing selected: with no bound, StepOut does nothing and the layout is fixed by world and scope; With_nothing_selected_zooming_out_selects_nothing_and_asks_nothing_of_the_script covers the rest. The part-selected step-out: Plane.StepOut looks only at the scene's bound, never at the selection. - PlaneStepOutTests and PlaneTests merges are sound: each merged test keeps the zoom steps going down, so each step-out is still taken. - Plan split: r.9 is narrowed to the six files it swept and ticked; r.10 (the rest of Salon.UI.Tests) and r.11 (all of Salon.Engine.Tests) are left open, and together they say what r.9 said. A small point: the ticked r.9 text drops the clause about reporting as 'How a deletion is checked' says, which the other parts carry. - Not verified: the author's last message, so its counts by tier and its removal list are unchecked. I also did not open every test in the swept files. No process or slow class changed, so the first-tier check, which passed, covers the change. | 142144 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2BDECB6EA5400FF8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,562 tests passed

## Tool calls

- implement attempt 1: `test` 2, `plan_step` 1

## Session compressions

- implement attempt 1: 1

## Friction

- review finding: review attempt 1: passed with findings: "- No blocking findings. Each removed test was checked against the test that now catches its fault. PlaneFollowTests' board test: PlaneLayoutTests.A_board_stands_near_the_centre_and_overlaps_nothing, plus AssertTopSound over the mock scenes. The two same-layout tests: AssertTopSound, which now also compares regions, and InScene.AssertSound's worked-out-again checks. The mock-scene no-overlap and in-scene tests: PlaneSceneTests.The_top_of_a_mock_scene_and_the_scene_of_each_thing_in_it_that_holds_one_are_sound, Regions_follow_the_lists_order_and_do_not_overlap and the circle check. The twelve-parts and agent-with-attempts tests: ManyParts, SeveralTasks, the several-attempts theory and Parts_have_marks_only..., which now asserts part size. A_gate_is_the_last_of_its_row: each gate stood alone in its row in its shapes, and A_gate_written_before_a_step_of_its_row_still_stands_after_it holds the real case. The ended-plan test: PlaneTests.A_plan_that_has_ended_is_small_and_what_is_beneath_it_stands_only_in_its_scene_and_its_steps. No_mark_of_a_plans_scene...: the mock-scene sound theory run on `plans`. The wheel zoom-out with nothing selected: with no bound, StepOut does nothing and the layout is fixed by world and scope; With_nothing_selected_zooming_out_selects_nothing_and_asks_nothing_of_the_script covers the rest. The part-selected step-out: Plane.StepOut looks only at the scene's bound, never at the selection. - PlaneStepOutTests and PlaneTests merges are sound: each merged test keeps the zoom steps going down, so each step-out is still taken. - Plan split: r.9 is narrowed to the six files it swept and ticked; r.10 (the rest of Salon.UI.Tests) and r.11 (all of Salon.Engine.Tests) are left open, and together they say what r.9 said. A small point: the ticked r.9 text drops the clause about reporting as 'How a deletion is checked' says, which the other parts carry. - Not verified: the author's last message, so its counts by tier and its removal list are unchecked. I also did not open every test in the swept files. No process or slow class changed, so the first-tier check, which passed, covers the change."

## Files reported changed

- `tests/Salon.UI.Tests/PlaneFollowTests.cs`
- `tests/Salon.UI.Tests/PlaneLayoutTests.cs`
- `tests/Salon.UI.Tests/PlaneSceneTests.cs`
- `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs`
- `tests/Salon.UI.Tests/PlaneStepOutTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
