# The plane as scenes

Selecting a plan, a step or a task on the plane shows its inside alone, within its bound.
The fans are gone. By hand, with the tests rewritten by a second agent.

## What was asked

Notes of the human on the plane with plans, 2026-12-01: "currently we show lines radiating
out from the plan to each step, where we should show flow", and "a plan or tasks circle in
the plane defines its bound, and when we select we zoom in and show the inner objects
*inside* that circle, as oppose to splitting off from it". Asked, the human chose a scene
for each container and small dots in a closed one. On seeing the first build: "we shouldn't
dedicate a whole scene to leaf objects, and also we should show external links shooting off
screen from the source".

## What was done

- The world carries what a step comes after: `PlanStepView.After`, and a link of a kind of
  its own, `ComesBefore`, between the steps of a plan.
- `WorldSession.Scope` is the nearest plan, step or task that holds something, at or above
  the selection. `Leave()` goes up one.
- `PlaneLayout.Of(world, scope)` lays out one scene. The top has no fans: a plan that runs
  takes one place on a ring. A plan's steps stand in columns by what they come after; a
  step's tasks and a task's parts stand on a ring.
- `Plane.razor` draws the scene's bound and name, lines for flow in and out of it, and the
  links. A link to something outside the scene runs out of view. The view is put on the
  scene when the scope changes. Escape and zooming out go up one.
- A closed plan, step, task or agent has a dot for each thing it holds, by state.
- An agent is no scene. Its attempts are its dots, and the column shows them.

## Checks

- `dotnet build`: clean.
- First tier: 5,661 passed, none failed (Core 1,526, UI 3,085, Engine 920, Host 55,
  provider 75).
- Process tier: 1,074 passed and one failed, `UsageHostTests.The_server_serves_the_usage_page_with_what_a_task_spent_and_the_limit_with_a_way_to_allow_more`,
  at ten seconds in a run of twenty minutes. Run again alone it passed in six. The change
  does not touch the usage page; the cause was not looked for.
- The page was looked at by the author through a headless browser, on the mock scenes
  `plans` and `concept`: the top, a plan's scene, a step's, a task's, and a link that runs
  out of view. Not yet by the human.

## Tests replaced

About 75 tests of fans and of opening were replaced by tests that say the same of a scene,
and about 25 kept their names with the call changed. Two were deleted with no equivalent:

- `Parts_and_attempts_of_what_is_opened_are_drawn_over_the_picture_and_no_closed_mark_is`
- `A_fan_may_cover_another_tasks_mark_and_that_mark_stays_where_it_stood_closed`

Both said that a fan may lie over its neighbours. Nothing lies over anything now, and the
tests of scenes refuse any overlap.

The tests that opening moved no other mark became tests that the top comes back unchanged
after a scene is left. The key no longer lists an attempt, which has no mark.

## What the verifier found

A different model, read-only, read the commit against the plan.

- Steps 1 to 5: verified. It worked the geometry through and found no overlap in a scene
  and nothing outside a bound. Two running plans' squares on a ring may cross at the
  corners by under two units, which the rounding of the corners hides.
- Step 6: refused, and verified at the second reading. No summary carried the reasons for the two deleted tests. One test had
  lost its point: nothing any longer said that a plan which has ended with a task still
  live stands on the ring. Both mended: this summary, and a test of that.
- A task with one part and a board had its line in and its line out on one segment. They
  now come in from the left and go out to the right.
- The second agent's own list of doubts was out of date in seven places by the time of the
  commit, the author having mended what it named.

## Known and left

The plan lists them. In short: a plan's task is not on the top scene; a step's scene is
usually one task; a line may pass behind a mark; a small mark has no dots.

## Friction

- The author could see the page, with the script from the last task, and it showed what
  no test would have: leftover code printed on the page, a bound's name wider than its
  bound, and a link drawn exactly over a flow line.
- The tests were a quarter of a million tokens of work for a second agent, on a change of
  about a thousand lines. Most of the old tests said where a fan stood.
- A script left in the scratch folder was named `copy.py`. Python took it for its own
  module whenever a later script failed, and ran it. It printed and changed nothing.
- Two agents could not build in one tree at once, so the author wrote documents while the
  tests were rewritten.
- The human's two notes on the first build arrived while the tests were being written, and
  were passed to the agent writing them. That worked.
