---
task: 20261229-1004-reviewed
address: SAL-TK-1126
workflow: reviewed
steps: SAL-PL-106d
stopped: reviewed
started: 2026-12-28T23:04:40Z
ended: 2026-12-28T23:37:38Z
branch: sal/tk-1126
base: ea0c3dcd52d74e61b046d16ac9979d2362a51bca
tokens: 292339
by-model: claude-opus-5-6=74347, claude-sonnet-5-6=143645
budget: 0
---

# Task 20261229-1004-reviewed

## Task

> In the plan's document, `docs/salon/plans/SAL-PL-106-connected-plans-stand-closer.md`, read "The author's choices" first, above all "Which arrangement wins" and "Two distances". They hold for any change to `PlaneGroups`.
>
> Starting files and members (a start, no limit on where to look):
> - `src/Salon.UI/Plane/PlaneGroups.cs`: the calculation to time. `Placing` calls `Pack` many times, in a search for the widest room. `Patches` keeps its results within one call of `Of` only. `Outlines` gives the shapes of a group. `Seated` finds the order in a shape: every order up to `EveryOrder` (6), exchanges of two up to `Bettered` (24). `Share` turns the patches for up to 1000 rounds.
> - `src/Salon.UI/Plane/PlaneLayout.cs`: `Place` uses `PlaneGroups` only where some unit has more than one member. `InOrder` decides a group's age. Both are to be read, not changed.
> - `tests/Salon.UI.Tests/PlaneLayoutTests.cs`: `Made.World` and the private helper `Waiting(world, "waiting>waited,...")` make the worlds to time. `A_group_too_long_for_what_is_left_of_a_circle_goes_on_at_the_nearest_places_of_the_next` shows a chain beside 20 tasks, and how a plan is made old.
> - `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs`: `AssertNothingMoves` for selection, and `PlaneStableZoomTests` for the wheel.
> - `src/Salon.Mock/Scenes.cs`, `ConnectedWork`: which plans wait on which, and which have a task. Read only.
>
> Timing:
> - Take the times before changing `PlaneGroups.cs`. Time the whole call `PlaneLayout.Of(world)`, with the world built outside the timed part.
> - `new Shape("r", 20, 0, Plans: n)` through `Waiting` gives each world. For the chain each plan waits on the one before. For the star every other plan waits on plan 1. That makes six worlds.
> - The account says how many warm-up and timed runs were made, beside the median and the longest time of each world.
> - Where every median is 50 ms or less, leave `PlaneGroups.cs` as it is. That is a full result, and the account says so.
> - Where one is over, find what takes the time by measuring before changing anything. Prefer doing the same work more cheaply over trying fewer arrangements. The result stays one fixed calculation from the arguments: no time limit inside it, no randomness, nothing kept from one call to the next.
> - If `PlaneGroups.cs` changes, compare every mark's place in `connected-work` and `waiting-plans` before and after, as numbers, and say in the account that they are equal. Say also whether the places in the six timed worlds changed.
>
> The age test, `Plans_and_tasks_share_the_outer_circles_oldest_innermost`:
> - Today its group is the two newest plans, so it passes whichever member the group counts by. Keep that case and add one with an old and a new member.
> - A plan takes the age of the earliest task inside it, and a plan with no task counts as newest. The `mend` node in the test named above, a task with `TaskId = "0"` and a plan as `Parent`, makes a plan the oldest of all.
> - Two joined plans may stand one straight outward of the other, on two circles. Do not assert that both are on the first circle.
> - Show that the new case can fail: make groups count by their newest member for one run, see the test fail for both counts of the theory, and put the code back. Say so in the account.
>
> The selection and zoom tests:
> - `SceneNames` in `PlaneStableLayoutTests` also feeds the test of a finished task, which needs a finished task with parts. Check that `connected-work` has one before adding it to that list. Otherwise add the scene to one selection test only.
> - Prefer a selection that goes through a plan of a group, such as plan 4, which three plans wait on and which has a task. `Going_down_through_a_plan_a_step_and_a_task_and_coming_out_leaves_every_mark_of_the_top_where_it_was` is the test to copy or widen.
> - The wheel zoom test has its world and its task fixed in `Draw` and `Task`. Let it take both, and keep the case it has. For `connected-work` use a task of no plan, because the test expects one zoom out to reach the top.
>
> Settled: the two distances, `JoinedApart` and `GroupRoom`, the scenes and the two documents stay as they are. The spacing of unconnected marks and arrowheads that touch a name are known and are not part of this step.
>
> The step's line, as the user approved it: **Time large groups and hold the rules.** This step times `PlaneLayout.Of` at the top, for worlds with one group of 6, 12 and 24 plans, each as a chain and as one plan that all the others wait on, beside 20 unconnected tasks. The page runs that calculation each time it is given a new world. The account gives the median and the longest time of each world, from a Release build after a warm-up, with a test that is run once and then removed. Where a median is over 50 ms, the step makes `src/Salon.UI/Plane/PlaneGroups.cs` do less work until none is, and the account gives the times before and after. The pictures of `connected-work` and `waiting-plans` stay as they are, and one world still gives one picture. In `tests/Salon.UI.Tests/PlaneLayoutTests.cs`, `Plans_and_tasks_share_the_outer_circles_oldest_innermost` gets a group of an old and a new member, so that the test fails where a group counts by its newest member. In `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs`, a selection test and the wheel zoom test also run on `connected-work`, and hold that no mark of the top moves.
>
> This is step SAL-PL-106d of the plan in docs/salon/plans/SAL-PL-106-connected-plans-stand-closer.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: SAL-PL-106d is done, and ticked in the plan. Only the 24-plan worlds were over 50 ms, and both medians are now under it with every mark in the same place.  **Times for `PlaneLayout.Of` at the top**  Each world has one group beside 20 unconnected tasks. These are Release builds with both `Salon.UI` and `Salon.Core` optimised, on a machine with 28 processors. Each world had 30 warm-up runs and 31 timed runs.  \| World \| Before: median / longest (ms) \| After: median / longest (ms) \| \|---\|---\|---\| \| chain of 6 \| 7.0 / 16.6 \| 4.4 / 7.3 \| \| star of 6 \| 8.1 / 9.6 \| 4.2 / 4.8 \| \| chain of 12 \| 14.9 / 22.9 \| 5.2 / 8.0 \| \| star of 12 \| 14.3 / 16.9 \| 5.2 / 7.0 \| \| chain of 24 \| **79.7** / 92.8 \| 24.3 / 37.9 \| \| star of 24 \| **78.6** / 91.7 \| 26.8 / 43.7 \|  A second run after the change, with the measuring counters still in, gave medians of 34.1 and 38.7 ms for the 24-plan worlds. One single run of the chain took 92.4 ms. The medians hold the limit, but a single run can still go over it. A slower machine or a phone would give other figures.  **What took the time:** for the chain of 24, about 69 of 82 ms went on the table of which straight lines run through a third mark, in `PlaneGroups.Seated`. It made a new mark and id string for every check. Each place's mark is now made once. No arrangement is skipped, and nothing is kept between calls.  **Places:** I compared every mark and Archive control as numbers, before and after. They are equal in `connected-work`, `waiting-plans` and all six timed worlds. I did not look at the pictures.  **Tests** (the layout, stable-plane and region-circle classes: 527 passed) - **Age:** `Plans_and_tasks_share_the_outer_circles_oldest_innermost` now also joins an old plan to a new one. I made groups count by their newest member for one run, and the new check failed for both counts (9 and 50). I then put `PlaneLayout.cs` back. - **Selection:** the plan, step and task test now also goes through plan 4 of `connected-work`. I left `SceneNames` as it was, so I did not check `connected-work` for a finished task with parts. - **Zoom:** the wheel zoom-out keeps its old case and also runs on a task of no plan in `connected-work`.  The timing test, which started its own `dotnet test -c Release`, and the counters are removed. The changes left are in the three files the plan lists. | 143645 | 0f21e315 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: The 24-plan medians after the change were not re-timed   The account gives Release medians of 24.3 ms (chain of 24) and 26.8 ms (star of 24) after the change, from 79.7 and 78.6 ms before. The timing test was removed, as the step asks, and a reviewer can write no file, so I could not repeat the times. By reading, the change to `PlaneGroups.Seated` removes three new marks and three id strings for each check in the table of lines through a third mark, which fits the cause the account names. To check: in a Release build, time `PlaneLayout.Of(world)` with the world built outside the timed part, for `new Shape("r", 20, 0, Plans: 24)` through `Waiting` as a chain and as a star, after about 30 warm-up runs. Expect both medians under 50 ms on a machine like the author's. The account itself reports one single run of the chain at 92.4 ms, so a longest time over 50 ms is no surprise. | 148694 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,568 tests passed

## Tool calls

- implement attempt 1: `read_file` 10, `search_files` 7, `list_files` 1, `test` 7, `report` 3, `delete` 1, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 7, `search_files` 4, `build` 1, `test` 1, `look` 2, 1 refused

## Friction

- waited: 16 min in all to start or for the machine's resources
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-1126, so its log is not given."
- review finding: review attempt 1: passed with findings: "- unverified: The 24-plan medians after the change were not re-timed   The account gives Release medians of 24.3 ms (chain of 24) and 26.8 ms (star of 24) after the change, from 79.7 and 78.6 ms before. The timing test was removed, as the step asks, and a reviewer can write no file, so I could not repeat the times. By reading, the change to `PlaneGroups.Seated` removes three new marks and three id strings for each check in the table of lines through a third mark, which fits the cause the account names. To check: in a Release build, time `PlaneLayout.Of(world)` with the world built outside the timed part, for `new Shape("r", 20, 0, Plans: 24)` through `Waiting` as a chain and as a star, after about 30 warm-up runs. Expect both medians under 50 ms on a machine like the author's. The account itself reports one single run of the chain at 92.4 ms, so a longest time over 50 ms is no surprise."

## Files reported changed

- `src/Salon.UI/Plane/PlaneGroups.cs`
- `src/Salon.UI/Plane/PlaneLayout.cs`
- `tests/Salon.UI.Tests/PlaneLayoutTests.cs`
- `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs`
- `tests/Salon.UI.Tests/TimingOnce.cs`
