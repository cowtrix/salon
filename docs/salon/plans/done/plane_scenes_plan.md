# The plane as scenes

Selecting a plan, a step or a task on the plane shows its inside, inside its own bound,
and nothing else. It replaces the fans, which spread a thing's parts over its neighbours.

## Why

Notes of the human on the plane with plans, 2026-12-01:

- "Similar to task selection change previously: currently we show lines radiating out
  from the plan to each step, where we should show flow (i.e. plan -> first step, gates
  back to plan, connections between steps showing dependencies)"
- "Significant overlap with other data. I think solving the overlap problem is a
  significant value in our UX, and the answer might just be to zoom in much more
  dramatically. I.e. a plan or tasks circle in the plane defines its bound, and when we
  select we zoom in and show the inner objects *inside* that circle, as oppose to
  splitting off from it. Implemented in a recursive way, and we don't really need to
  render parent or perhaps even sibling layers here (zooming out is moving up the
  hierarchy)."

Three more notes of the same day are done already (`0477863`): step letters that filled
in, a plan told from a task by shape, and a step's tasks in the column.

## Decided

Asked 2026-12-01, the human chose both:

- **A scene for each container**, not one nested picture. Selecting a plan, a step that
  has tasks, a task, or an agent that has attempts replaces the picture with that
  thing's inside, laid out at the usual size within its bound. What holds it and what
  stands beside it are not drawn. Zooming out or Escape goes up one.
- **A closed container shows small dots** for what is inside it, one for each, coloured
  by state, with no words: a plan's steps, a task's parts.

## Shape (the author's, open to the human)

- **The scope** is the container the picture is of: none at the top, else the nearest
  container at or above what is selected. It is worked out from the selection, in
  `WorldSession`, so every skin could use it; only the plane does.
- **The top scene** is as now without fans: each repository a circle, its Desk at the
  centre, live tasks and running plans on the rings, finished ones small at the foot.
  A running plan takes one place on a ring, as a task does. The region is sized for
  what stands in it, no longer for every fan opened.
- **A plan's scene**: the plan's bound, a rounded rectangle. Its steps stand inside in
  columns by what they come after: a step that comes after nothing in the first column,
  a step one further right than the last step it comes after, a gate lowest in its
  column. Each is as large as a task, with the start of its line under it. Columns that
  would make the scene very wide go on in a band beneath, as lines of text do. A step's
  tasks are the dots inside the step. Lines show flow, not belonging: from the bound's
  left edge into each step that comes after nothing, from a step to each step that
  comes after it, and from a gate out to the bound's edge.
- **A step's scene**: its tasks on a ring, each at a live task's size, finished or not.
- **A task's scene**: its parts clockwise in the order of its flow, with a gap at the
  top where a line comes in to the first and goes out from the last, the links between
  them that were drawn before, and its boards at the centre. An agent's attempts are its
  dots.
- **An agent has no scene.** Its attempts hold nothing: they are its dots, and the
  column shows them.
- **A link with an end that is not drawn** is drawn to what is drawn and holds that
  end: at the top a task whose agent asks the Desk has a line to the Desk. In a scene
  an end outside it is far off the picture, and the line runs from its source out of
  view. A link whose two ends are in one closed thing is not drawn.
- **Leaving for the top** puts the view where it was when the top was left, where that
  still shows what was come out of.
- **Keys**: Escape goes up one scene. Enter on a thing that holds something goes into
  it. Focus stays on what was come out of.
- **The world carries what a step comes after**, as links between step nodes of a kind
  of their own, so the plane draws flow from the world and reads no plan.
- A selected thing that is not a container (a step with no task, a check, an attempt)
  is selected within its container's scene.
- Zooming out by the wheel steps the selection out as now, and so the scope.
- The dots are drawn inside the mark, never beyond it, and take no click of their own.

## What goes

- `PlaneLayout`'s fans for tasks, agents and plans, and the sizing of a region for them.
- The rule that opening adds marks over the picture: a scene is a picture of its own.
- `plane_stable_layout_plan.md`'s promise holds within a scene: the same world and the
  same scope are always drawn the same.

## Steps

- [x] **1** `WorldView.Of` gives a link from each step to each step of its plan that comes after it, of a kind of its own; `PlanStepView` carries what a step comes after. Tests.
- [x] **2** `WorldSession.Scope`: the container the selection is in or is; tests for a plan, a step with and without tasks, a task, a part, an agent with attempts (its task), an attempt, a link, nothing.
- [x] **3** `PlaneLayout.Of(world, scope)`: the top scene without fans; a scene for a plan, a step and a task, each within its bound; no two marks of a scene overlap and none leaves the bound; tests over made worlds and every mock scene.
- [x] **4** `Plane.razor` draws the scope's scene alone: the bound with the container's name, flow lines in a plan's scene, the task's links in a task's scene; the view fits the bound when the scope changes; Escape and zooming out go up one.
- [x] **5** A closed plan, task or agent shows a dot for each thing inside it, by state.
- [x] **6** The tests of fans are replaced by tests of scenes; none is deleted without one that says the same of the new picture, or a line in the task summary saying why it no longer applies.
- [x] **7** (human) The human has looked at it with a plan that runs. Looked 2026-12-01; what was said of it is `plane_passage_plan.md`.

## Changed on seeing it

The human, 2026-12-01, of the first build: "we shouldn't dedicate a whole scene to leaf
objects, and also we should show external links shooting off screen from the source".
So an agent, whose attempts hold nothing, is no scene, and a link to something outside a
scene runs out of view and does not stop at the bound. A step's scene is kept: a task
holds something.

## Known and left

- An animated passage from a mark to its scene. The view moves; the marks do not grow
  out of the mark that was selected.
- A scene is never paged. One with many things has a larger bound, and the view that
  fits it shows them smaller.
- A plan's task is not on the top scene. One that waits on the person is counted at the
  Desk and is a dot of its step, two scenes down; the column's list leads to it.
- A step nearly always has one task, and its scene is that one task. The step is still a
  scene of its own, so that going in is the same everywhere.
- A gate's line out, and a link over two columns, may pass behind a step that stands in
  the way. Lines are drawn under marks.
- A small mark, such as a finished task at the foot of a repository, has no dots.
- Two running plans beside one another on a ring may cross at the corners of their
  squares by under two units. The corners are rounded, and it does not show.
- With nine or more dots, the last dot of the second row may touch the sign that a thing
  waits on the person.
