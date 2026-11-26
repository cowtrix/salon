---
task: 20261126-1100-plane-second-pass
date: 2026-11-26
stage: 0, the process by hand
description: The plane as a tree about each Desk, opened by selection, with a grid, a wider column, a menu of skins and a Desk that says what it is
plan: docs/salon/plans/plane_second_pass_plan.md
shape: one author (Fable) for the code; one helper (Sonnet) for the tests, with mutations, three runs; one verifier (Opus), three rounds
stopped: built and tested; B6 is the human's
---

# The plane, second pass

## Why

The human, 2026-11-26, after looking at the first plane: a grid background darker than the
surroundings; "a more elastic and conneceted placement model (i.e. each task has a link to
the desk, the hierarchy is shown)"; a column "at least twice as wide"; the sidebar's "Plane"
button redundant and the switch "poorly suited for > 2 skin options"; "selecting a node
should bring it up to the more broken down view, and this more detailed view should be
gated on selection, not on zoom distance"; and the Desk "deserves a label, and more detail
when selected."

## What was built

- **Placement.** Each repository is a tree about its centre. Every task has a line to the
  Desk, an opened task's parts to the task, attempts to their agent. Tasks take shares of
  the circle and step out over as many rings as they need; the region is as large as what
  is in it. Kept slots, the limit of 48, the "more" mark and the separate band of finished
  tasks are gone.
- **Detail by selection.** Zoom decides nothing but whether labels are drawn. An opened
  task fans its parts out beyond it and its neighbours move aside; the view glides to fit.
- **The script.** A grid drawn from the view, a glide run frame by frame, a wheel that
  zooms toward a target.
- **Around it.** The column is half the window, up to 50rem. The skins switch is a menu.
  The sidebar has one entry, "Everything", for both skins. A selected Desk says what a Desk
  is, what it is doing, what its repository holds, and lists what waits.

## Checks, as observed

- `dotnet build`: no warnings.
- `dotnet test --filter "Speed!=slow"` at the last commit of this work: Core 232, UI 760,
  MCP 14, adapter 56, engine 246, host 180, all passing.
- Slow tests: not run on this change.
- The author looked at four headless screenshots: three repositories at rest, a task
  selected, thirty live tasks at rest, and one of the thirty opened. Nobody drove a browser
  by hand.

## What verification found

- An opened task jumped far round the circle once a region had more than one ring: with
  thirty tasks, one moved 149 degrees. The author's first fix did not fix it; the helper's
  test showed 166 degrees. The share now stands where the task stood closed.
- With that fixed, the second check found the neighbours changing rings and swinging up to
  177 degrees. Each task's ring and place are now settled as if nothing were opened. The
  third check measured no ring changed, order kept, and no neighbour turned further than
  the opened share is wide.
- A key that opened or closed a task asked the script to fit a box from the layout before
  the change.
- The wheel's loop could run for ever with the zoom held at a limit, and a press that
  stopped a glide left the page not told of the view.
- A Desk drew a line of no length to its own centre.
- Tests that could not fail: a comparison of constants; an order test that left out the
  task being opened; overlap sweeps with no more than six parts.
- No overlap of marks in the helper's sweep or the verifier's of some 16,800 layouts.

## Tests removed, and why

Some twenty-five, for what the plan took out on purpose: slots kept by history, the limit
of 48 and its "more" mark, zoom bands deciding what is drawn, labels inside a task, the
two sidebar links. "A change redraws only the changed task's marks" became "nothing is
redrawn that neither moved nor changed", since a finishing task now moves its neighbours.

## Decisions

The author's, in the plan under "Decisions by the author" and not yet seen by the human:
tasks may move; finished tasks join the circle; the hierarchy lines are the skin's and not
links of the world; zoom bands go entirely; "Everything" replaces both sidebar entries.

## Not done

- B6, the human's: whether grid, glide and wheel feel right, and whether opening a task
  among thirty reads as the others moving aside.
- Known limits in the plan: many boards overlap; a Desk that itself waits is not in its own
  list; the skins menu does not close on Escape; the wheel during a drag.

## Friction

- **A fix written without a test was wrong.** The author's fix for the jumping task passed
  every existing test and was no better than the bug. Only the helper's measurement, asked
  for after the fix, showed it. The test should have come first.
- **Three rounds for one step.** A4 said "moves its neighbours and keeps their order" and
  gave no number. Each round measured something the last had not. A step about motion needs
  its bound written down before it is built.
- **The verifier's sweep was worth more than the helper's.** Both found no overlaps, but
  the verifier measured where things went, not only whether they touched, and that is where
  the defect was. "No overlap" was the wrong thing to have made the centre of step A2.
- **A redesign deletes tests wholesale.** A quarter of the plane's tests went, on the word
  of the model that then rewrote them. The list of what was deleted and why is the only
  control on that, and it was asked for up front.
- **The script grew and is still untested.** Two of the three defects' kin were in it. This
  is the third summary to say so.
- **Screenshots carried the design.** Four pictures settled spacing, label sizes and line
  weights in minutes. They cannot show motion, which is most of what this pass was about.
