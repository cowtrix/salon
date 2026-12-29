---
plan: SAL-PL-106
outcome: landed
approved: 2026-12-28T13:49:46Z
ended: 2026-12-29T00:00:33Z
branch: sal/pl-106
into: main
base: e5ec36ef1bd59659184c1174ecf57b19cf5738bc
tokens: 1377163
budget: 2143907
---

# Plan SAL-PL-106

Landed: its last gate, b, landed in main. At that landing these waited on the person to be marked done: SAL-PL-106c.

## Steps

- **a** **Plane groups connected plans closely.** This step changes where `PlaneLayout.Place` puts the plans and tasks of no plan at the top of the plane (`InOrder` and `Circles` in `src/Salon.UI/Plane/PlaneLayout.cs`). The step defines the two distances of "The author's choices" as constants of `PlaneLayout`. A group is what `InOrder` calls a group today, from the same links. Every joined pair stands at most the first distance apart where the group's shape allows, and every group is whole. Every mark outside a group stands at least the second distance from every mark of the group. A group may take places on two neighbouring circles, so that a plan that several wait on stands among them. A group that fits whole is never cut by the end of a circle. The arrangement of a group is chosen as "Which arrangement wins" says. The room left on a circle is shared between groups and unconnected marks as evenly as the distances let. Groups and unconnected marks fill the circles from the inside by age, and the first stands at the top. The number of circles follows "A circle more", "Age gives way to a circle" and "A second circle is never added for a group's shape". A repository with no group is drawn as today. The places are one fixed calculation from the world alone: the order of nodes and links changes nothing. `PlaneLayout.Of` runs again as the world changes, so the step tries no every-order search for a large group. The doughnut, `Around`, the names and the scenes inside a plan, a step and a task stay. The step adds the scene `connected-work` to `src/Salon.Mock/Scenes.cs`, like `salon` today: a Desk, two Specialists, a Board, fourteen plans and six tasks of no plan. In the scene three plans wait on one, a chain of three and a pair have addresses that alternate, the eleven other marks are unconnected, and the ages of plans and tasks are mixed. Copy `WaitingPlans` for the scene. In `tests/Salon.UI.Tests/PlaneLayoutTests.cs` the step changes three tests and does not remove them. `Plans_and_tasks_share_the_outer_circles_oldest_innermost` holds that groups and unconnected marks are innermost by age, a group counting by its oldest member, and that a world with no waits is spread evenly. `Plans_that_wait_on_one_another_stand_together_each_after_what_it_waits_on` holds that a group is whole, that the plan in the middle of its waits stands between the others, that two chains which meet in one plan do not interleave, and that a turned world gives one picture. `A_group_too_long_for_what_is_left_of_a_circle_goes_on_at_the_nearest_places_of_the_next` holds that a long group stays whole across circles, and that a group that fits is not cut. Copy those tests and `No_link_runs_under_a_mark_among_plans_that_wait_on_one_another`. In `connected-work` and `waiting-plans` the tests catch a joined pair further apart than the first distance, a mark of another group or an unconnected mark nearer a group than the second distance, marks or labels that overlap, more than two circles, and a link under a mark. Other tests catch a mark moved by zoom or selection, and one world that gives two pictures. `docs/salon/styles/layout.md` under "The plane" and `docs/salon/manual/page.md` under "A repository is circles round its Desk" say the new rules and drop the old ones, and `page.md` names `connected-work` among its scenes. The rule of `layout.md` that no kept places exist stays. The account gives the total and the longest length of the drawn lines, before and after, in `connected-work` and `waiting-plans`. The length is that of each `path.link` as `PlaneChevrons.Flatten` follows it. Take the lengths before changing the layout, with a test that is run once and then removed. The author and the reviewer each look at `connected-work`, `waiting-plans`, `external-links`, `crowded-repository`, `fifty-live` and `three-repositories`, at 1280 x 720, 390 x 844 and 2269 x 1307, in light and dark, and say in the account what they saw. The account says in particular whether each group reads as one, whether a repository with no connected plans still looks balanced, and any distance that was changed.
  Size: large. SAL-TK-1120 (765,878 weighted tokens): merged.
- **d** **Time large groups and hold the rules.** This step times `PlaneLayout.Of` at the top, for worlds with one group of 6, 12 and 24 plans, each as a chain and as one plan that all the others wait on, beside 20 unconnected tasks. The page runs that calculation each time it is given a new world. The account gives the median and the longest time of each world, from a Release build after a warm-up, with a test that is run once and then removed. Where a median is over 50 ms, the step makes `src/Salon.UI/Plane/PlaneGroups.cs` do less work until none is, and the account gives the times before and after. The pictures of `connected-work` and `waiting-plans` stay as they are, and one world still gives one picture. In `tests/Salon.UI.Tests/PlaneLayoutTests.cs`, `Plans_and_tasks_share_the_outer_circles_oldest_innermost` gets a group of an old and a new member, so that the test fails where a group counts by its newest member. In `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs`, a selection test and the wheel zoom test also run on `connected-work`, and hold that no mark of the top moves.
  Size: unmarked. SAL-TK-1126 (292,339 weighted tokens): merged.
- **b** **Land the closer groups on the plane.** Judge from the account of SAL-PL-106a whether the drawn lines got shorter in `connected-work` and `waiting-plans`, whether each group read as one at all three window sizes, and whether a repository with no connected plans still looked balanced. Judge from the account of SAL-PL-106d whether the layout stays quick with a large group.
  Landed 2026-12-29T00:00:33Z.
- **c** **Look at the plane of salon.** On the installed build, open the plane of the repository `salon` on the computer and on a phone. Say whether plans that wait on one another now read as connected, and whether anything unconnected looks as if it belongs to a group. Where the answer is no, record the result with Fail step and say what you saw.
  Not done.

## Landings

- 2026-12-28T23:57:47Z gate b: checks at eb92258b0704. Carried, not run there: 'build' passed at eb92258b0704 (0 paths changed since); 'test' passed at eb92258b0704 (0 paths changed since).
- 2026-12-29T00:00:02Z gate b: approved by cowtrix.
- 2026-12-29T00:00:33Z gate b: landed.

## Carried after a task's merge

- 2026-12-28T14:35:33Z checks of task 20261229-0050-reviewed's merge at b5bbc541c7f5. No check was run there. Carried: 'build' passed at f6847a80e6b2 in task 20261229-0050-reviewed's check step (2 paths changed since); 'test' passed at f6847a80e6b2 in task 20261229-0050-reviewed's check step (2 paths changed since).
- 2026-12-28T23:37:49Z checks of task 20261229-1004-reviewed's merge at a03aa959362a. No check was run there. Carried: 'build' passed at 0f21e3154853 in task 20261229-1004-reviewed's check step (2 paths changed since); 'test' passed at 0f21e3154853 in task 20261229-1004-reviewed's check step (2 paths changed since).

## Changes

- 2026-12-28T14:36:21Z change 1 proposed: The review of SAL-PL-106a found that nobody timed the new layout with a large group, though it runs on every new world, and that two rules lack a test. One small step before the landing settles both.
  - Added: - [ ] [[d]] {after a} **Time large groups and hold the rules.** This step times `PlaneLayout.Of` at the top, for worlds with one group of 6, 12 and 24 plans, each as a chain and as one plan that all the others wait on, beside 20 unconnected tasks. The page runs that calculation each time it is given a new world. The account gives the median and the longest time of each world, from a Release build after a warm-up, with a test that is run once and then removed. Where a median is over 50 ms, the step makes `src/Salon.UI/Plane/PlaneGroups.cs` do less work until none is, and the account gives the times before and after. The pictures of `connected-work` and `waiting-plans` stay as they are, and one world still gives one picture. In `tests/Salon.UI.Tests/PlaneLayoutTests.cs`, `Plans_and_tasks_share_the_outer_circles_oldest_innermost` gets a group of an old and a new member, so that the test fails where a group counts by its newest member. In `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs`, a selection test and the wheel zoom test also run on `connected-work`, and hold that no mark of the top moves. - Files: `src/Salon.UI/Plane/PlaneGroups.cs`, `tests/Salon.UI.Tests/PlaneLayoutTests.cs`, `tests/Salon.UI.Tests/PlaneStableLayoutTests.cs` - Same file: open steps of other plans change these tests, if at all, for other things than how groups are placed, so a merge settles neighbouring edits.
  - Changed b, which was: - [ ] [[b]] {after a; gate} **Land the closer groups on the plane.** Judge from the account of SAL-PL-106a whether the drawn lines got shorter in `connected-work` and `waiting-plans`, whether each group read as one at all three window sizes, and whether a repository with no connected plans still looked balanced. - Read: account of SAL-PL-106a
  - and would be: - [ ] [[b]] {after a, d; gate} **Land the closer groups on the plane.** Judge from the account of SAL-PL-106a whether the drawn lines got shorter in `connected-work` and `waiting-plans`, whether each group read as one at all three window sizes, and whether a repository with no connected plans still looked balanced. Judge from the account of SAL-PL-106d whether the layout stays quick with a large group. - Read: account of SAL-PL-106a - Read: account of SAL-PL-106d
- 2026-12-28T23:00:43Z change 1: approved by cowtrix.

## Escalations

Nothing went above the plan's owner.

## Budget

1,377,163 of 2,143,907 weighted tokens used: 1,058,217 by its tasks, 318,946 by its owner's turns.
- Approved with 2,143,907 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-1120: review finding 1, said 1.
- SAL-TK-1126: refused 1, waited 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-1120 implement attempt 1:
  > The task asked for 6 scenes at 3 sizes in light and dark: 36 `look` calls and 36 picture reads, a large part of the 30-minute step. A `look` that takes several views, sizes and themes in one call would have spared most of it.
