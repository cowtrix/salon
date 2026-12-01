# The plane: passage, proxies and rings

What the human said on seeing the plane as scenes, built. By hand, with the tests
adapted by a second agent. The plan is `plans/plane_passage_plan.md`.

## What was asked

The human, 2026-12-01, of build `79ae358`: the change of scene is "a hard jump between
layers instead of a smooth zoom and pan", and "plans remain rounded squares instead of
fitting rectangles"; things linked from outside should be "sort of "proxy" objects
outside the container, clicking on them would switch the selection to those objects";
after backing out "the entity is still "selected" with the dotted line effect"; and for
what a thing holds, "segmented arc pieces around the circular shape" in place of the dot.

## What was done

- **Passage.** On a change of scene the page writes `data-passage` on the group the
  module moves. `plane.js` sees it before the scene is painted, puts the new scene where
  the mark was on the screen (or the mark where the bound was) and glides to the fit.
  The `show` call is gone. A report of the view from before a passage is ignored.
- **A plan's bound is a square** with a plan's corners.
- **Proxies.** `PlaneLayout.Proxies`: what holds the scene at the left, where flow comes
  from; the Desk again for each gate of a plan; and the outside end of each link. They
  are marks, dashed, and a press selects the thing. No line ends at a bound's edge or
  runs out of view. A task's parts leave their gap at the left.
- **Focus** is dashed only under `:focus-visible`.
- **A ring** of one piece for each thing held, by state, in place of the dots, the arc
  of progress and the turning arc.

## Checks

- `dotnet build`: clean.
- First tier: 5,727 passed, none failed (Core 1,526, UI 3,151, Engine 920, Host 55,
  provider 75).
- Process tier: not run to its end. It was started, and stopped by the machine for want
  of memory. Nothing is installed until it has been run.
- The page was looked at by the author through a headless browser on the mock scene
  `plans`: the top, a plan's scene part way through the passage and at rest, a step's, a
  task's, and Escape back out part way and at rest.

## Tests

By the second agent: about 33 adapted with their names kept, 18 renamed, none deleted,
27 added. The test that what stands in a mark with dots is lifted now says nothing is
moved and only the label is lower. The check that `resize` is called before `show` is
now that the passage carries the picture's bounds.

## What the second agent found

- A link's proxy that found no room about the bound was not placed, and its link was not
  drawn: with eight other tasks linked, one was lost. Mended: where a whole turn is
  taken the proxy stands further out.
- A press part way through a passage could leave the view beyond its limits and report
  it. Mended: the view is held to its limits before the report.
- Proxies take no key. Left, and in the plan.
- `resize` is still called on a change of scene, though the passage carries the bounds.
  Left: harmless.

## What the verifier found

A different model, read-only, read `c56fd17` against the plan. Steps 1, 2, 4 and 5:
verified. Step 3: refused.

- Two gates of one column, each with a step beside it, had their Desks on one point.
  Mended: the second stands beside the first. A test of it.
- After the keyboard was used, a press left the dashes of focus, the plane still having
  the browser's focus. Mended: the module marks the plane `pointed` on a press or the
  wheel, and the stylesheet draws no dashes then.
- A plan's ring began at its top left corner, a circle's at the top. Mended.
- Left, and in the plan: a gate's line down runs behind a step under it; an early turn of
  the wheel in a passage jumps a little; going two scenes at once opens from the nearest
  mark that was drawn.

At the second reading, of `560528c`: steps 1, 2, 3 and 5 verified. The mend had put the
second gate's Desk under the first's, on the second gate's own line; it now stands
beside. A Tab into the plane does not bring the dashes back: left, and in the plan.

## Friction

- The author could see the page, and a shot part way through the glide showed the
  passage working before any test did.
- The first picture showed a gate's line running through the next gate to the Desk at
  the right. No test would have said so. Each such gate now has its Desk beneath it.
- The tests were again most of the cost: 390 thousand tokens for the second agent. Some
  35 tests read the `show` call, which a change of how the view is told broke at once.
- The tests of `plane.js` read its text. One failed for a comment added inside a block.
