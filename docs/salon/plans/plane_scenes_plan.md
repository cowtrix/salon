# The plane as scenes

Selecting a plan, a task or an agent on the plane shows its inside, inside its own bound,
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
- **A plan's scene**: the plan's bound, a rounded square. Its steps stand inside in
  rows, in the order of the document, each as large as a task. A step's tasks are the
  dots inside the step. Lines show flow, not belonging: from the bound's edge into each
  step that comes after nothing, from a step to each step that comes after it, and from
  a gate back to the bound's edge.
- **A step's scene**: its tasks, each as a task is drawn at the top.
- **A task's scene**: its parts in the order of its flow, with the links between them
  that are drawn now, and its boards. An agent's attempts are its dots.
- **An agent's scene**: its attempts.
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

- [ ] **1** `WorldView.Of` gives a link from each step to each step of its plan that comes after it, of a kind of its own; `PlanStepView` carries what a step comes after. Tests.
- [ ] **2** `WorldSession.Scope`: the container the selection is in or is; tests for a plan, a step with and without tasks, a task, a part, an agent with attempts, an attempt, a link, nothing.
- [ ] **3** `PlaneLayout.Of(world, scope)`: the top scene without fans; a scene for a plan, a step, a task and an agent, each within its bound; no two marks of a scene overlap and none leaves the bound; tests over made worlds and every mock scene.
- [ ] **4** `Plane.razor` draws the scope's scene alone: the bound with the container's name, flow lines in a plan's scene, the task's links in a task's scene; the view fits the bound when the scope changes; Escape and zooming out go up one.
- [ ] **5** A closed plan, task or agent shows a dot for each thing inside it, by state.
- [ ] **6** The tests of fans are replaced by tests of scenes; none is deleted without one that says the same of the new picture, or a line in the task summary saying why it no longer applies.
- [ ] **7** (human) The human has looked at it with a plan that runs.

## Known and left

- An animated passage from a mark to its scene. The view moves; the marks do not grow
  out of the mark that was selected.
- More than about forty steps in a plan's scene, or forty parts in a task's, are drawn
  smaller, not paged.
