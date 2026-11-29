# The plane, second pass: connected, elastic, and opened by selection

Status: built 2026-11-26. Code by the author (Fable), tests by a helper (Sonnet) in three
runs with some fifty mutations. Checked by Opus three times: commit 3b08c05 (A1 to A3, B1,
B2, B4, C1 to C4 and D1 verified; A4, B3 and B5 partial), commit 63f0936 (B3 and B5
verified; A4 still partial), commit b615fd3 (A4 verified). Every step is ticked but B6,
which is the human's. The plan was not read cold before it was built.

## Goal

The human, 2026-11-26, after looking at the plane of `canvas_plan.md`:

> "Let's add a grid background to our plane view, with a darker color than the surrounding,
> and consider a more elastic and conneceted placement model (i.e. each task has a link to
> the desk, the hierarchy is shown). The right column is too thin for the content, we should
> make it at least twice as wide. The "Plane" button in the left sidebar seems redundant, but
> the control within the view for toggling between list and plane also seems poorly suited
> for > 2 skin options. We should have a more dynamic zoom and panning process - selecting a
> node should bring it up to the more broken down view, and this more detailed view should
> be gated on selection, not on zoom distance. The Desk is an unclear entity in the graph -
> it deserves a label, and more detail when selected."

## Design

### Placement: a tree about the centre

- A repository's region has its Desk at the centre, or the repository's own mark where there
  is no Desk. Every task is a child of the centre and is joined to it by a line. An opened
  task's parts are joined to the task, an opened agent's attempts to the agent, a
  repository's boards to the centre. These lines show what sits inside what; they are drawn
  by the skin from each node's parent, are not links of the world, and cannot be selected.
- Tasks go round the centre in a fixed order: live ones oldest first, then the twenty newest
  finished ones, smaller, then one mark for the earlier ones. There are no slots and no
  limit on live tasks: each thing takes a share of the circle, and when one ring is too
  tight the tasks step out over as many rings as it takes. The region is as large as what
  is in it, and regions are packed by their sizes.
- An opened task takes a wider share and its parts fan out beyond it, away from the centre;
  its neighbours move aside. Nothing else may stand in that share at any distance.
- The layout is still worked out and never simulated: the same world with the same things
  opened is always drawn the same. It no longer keeps a history. Things move when a task
  arrives, finishes or is opened, and the move is shown as a glide.

### Detail by selection

- What is drawn no longer depends on how far the view is zoomed. A task shows its parts, and
  an agent its attempts, when the session says it is opened: selected, or holding the
  selection or the focus, or opened with Enter.
- Selecting a repository, a Desk or a task glides the view to fit it: a task with its parts.
  Selecting a part moves the view only if the part is out of view.
- The glide is run by the script, frame by frame, moving the centre and the zoom together.
  The wheel zooms toward a target smoothly instead of in steps.
- When zoomed far out, labels are hidden by the stylesheet. That is the only thing zoom
  changes, and the page's code does not know of it.

### The rest

- **Grid.** The plane has a background darker than the page around it, with a grid that
  moves and scales with the view and steps to coarser lines when zoomed out.
- **Column.** About twice as wide: half the window, up to 50rem; the wide setting goes
  further.
- **Skins.** The switch between skins is a menu naming the current one, with one entry per
  skin. The sidebar's two entries for the skins become one, "Everything", that leads to the
  skin last opened and carries the count of what waits.
- **The Desk.** Its mark is labelled on the plane, as is a repository's own mark. Selected,
  the column says what a Desk is, what it is doing, and how many tasks are live, wait on
  the human and are finished, with each waiting thing a way to go to it.

## Steps

### A. Layout

- [x] A1. `PlaneLayout.Of(world, opened)` places the centre, boards, every live task, the
  twenty newest finished tasks and an "earlier" mark; no task is left without a mark for
  want of room, whatever the number.
- [x] A2. No two marks of one region overlap, for 1, 9, 30 and 50 live tasks, with and
  without a task opened, and no mark of one region lies in another's box.
- [x] A3. Parts have marks only when their task is opened, attempts only when their agent
  is; an opened task's parts lie further from the centre than the task, and no other task
  stands in its share.
- [x] A4. The same world and the same opened things give the same layout; opening a task
  moves its neighbours and keeps their order.

### B. The plane

- [x] B1. Every mark but the centre has a line to what it sits inside; the lines are not
  selectable and carry no spoken name.
- [x] B2. What is drawn does not depend on zoom: nothing in `Plane/` reads a zoom band.
- [x] B3. Selecting a repository, Desk or task asks the script to fit it, a task with its
  parts; selecting a part in view asks for nothing.
- [x] B4. The Desk's mark and a repository's own mark carry a label; a task's label is
  under its mark.
- [x] B5. The script draws the grid from the view, glides frame by frame and smooths the
  wheel; reduced motion is honoured.
- [ ] B6. (human) Grid, glide and wheel feel right in a browser; opening a task among
  thirty reads as the others moving aside.

### C. Around the plane

- [x] C1. The column is about twice as wide, and wider still when widened.
- [x] C2. The skins switch is a menu that names the current skin and lists every skin, each
  a link carrying the selection.
- [x] C3. The sidebar has one entry, "Everything", for both skins, with the waiting count,
  marked current on either.
- [x] C4. A selected Desk shows what a Desk is, what it is doing, its counts, and a way to
  each thing that waits on the human.

### D. Close

- [x] D1. `design.md` section 3 and `CLAUDE.md` say what the plane now is.
- [x] D2. A task summary with Friction.

## Decisions by the author

Open to being overruled:

- The hierarchy lines are the skin's, drawn from `Parent`, not a new kind of link in the
  world.
- Kept slots and the limit of 48 go. `canvas_plan.md` chose them so that a task never moved;
  "elastic" is read as giving that up for a picture that fits what is in it.
- Finished tasks join the same circle as smaller marks, in place of a separate band.
- Zoom bands go entirely; only label visibility follows zoom, in the stylesheet.
- The column's width is a fixed share of the window, not something dragged.
- "Everything" replaces both "Plane" and "All tasks" in the sidebar.

## Known limits

- With several tasks opened at once, which takes opening one with Enter and selecting
  another, a task may turn by more than one share's width and the region grows large. With
  some hundred and fifty tasks of forty parts all opened, marks overlap.
- Opening a task with twelve parts turns it up to 61 degrees from where it stood, and a
  neighbour up to the width of its share.
- A repository's boards stand on one fixed ring: more than twenty-two of them overlap.
- A Desk that itself waits on the human is counted on its mark and in the sidebar, and
  shown by its own badge in the column, but is not in the column's count or list.
- The skins menu does not close on Escape or on a press outside it.

- The script is still checked only as text.
- Lines between marks glide with their marks only in browsers that animate an SVG path's
  `d` from the stylesheet; elsewhere they jump.
