# Plans on the plane

"Neither plan appears in our plane view. We only see 4 completed tasks, and the Desk."
(the human, 2026-12-01). "Really we need the whole 'show plan as child of desk, tasks of
plan as child of that child' thing to visualize the state properly in our web UI" (the
human, 2026-12-01).

## Why

`SAL-PL-1` and `SAL-PL-2` put a plan, its steps and its tasks into the world and onto the
list. Both said "The plane is not asked to draw any of this well, only not to fail", and
the plane draws none of it: `PlaneLayout` places a repository's Desk, boards and the tasks
directly under it. A plan is under the Desk, and a task of a plan under its step, so
neither has a place, and a plan's tasks left the plane when they gained a step.

Built by hand: "Sure, let's build it by hand." (the human, 2026-12-01). A reviewer cannot
see the picture.

## Shape (the author's, open to the human)

- **A plan that runs** stands on the first ring with a share of the circle of its own,
  joined to the Desk. Its steps stand about it in a fan that opens away from the Desk,
  always drawn. A step's tasks stand beyond the step, joined to it: a live one as large
  as any live task, and it opens out as one; a finished one small.
- **A plan that has ended** is a small mark among the finished tasks, before them. Opened,
  it shows the same fan over the picture, its tasks small.
- A step's mark carries its letter and its state. A gate is drawn as a gate.
- Nothing here moves when something is opened, as now.
- The list opens a Desk that holds a plan which runs.
- A mock scene, `plans`, has a plan that runs, one that has ended and tasks of no plan.

## Steps

- [x] **1** `serve --mock plans` shows a world with a running plan, an ended plan and loose tasks.
- [x] **2** `PlaneLayout` places a running plan, its steps and their tasks, and an ended plan among the finished; no two marks of the closed picture overlap, and opening moves nothing.
- [x] **3** `Plane.razor` draws them: spokes Desk to plan, plan to step, step to task; labels; the count of what waits on the user includes plans and their steps.
- [x] **4** The list opens a Desk holding a plan that runs.
- [ ] **5** (human) The human has looked at `/plane` with real plans and with the mock scene.

## Known and left

- More than about eleven plans running at once in one repository do not fit the circle,
  and their marks may then overlap.
- Of the plans that have ended, the plane draws the newest six. The list has every one.
- A plan of more than about sixty steps opens wider than was reasoned about.
- Where a plan and its fan stand is the author's; the human has not yet said.

- "agents do not currently have the ability to, say, drive a browser to the page to
  capture a screenshot. This is a per-project sort of tool (i.e. only relevant to
  projects building web interfaces) and is an example of a gap between claude code and
  salon." (the human, 2026-12-01). Salon's reviewers passed two plans of page work
  without seeing a page. A tool a repository offers its steps, as `web-read` is offered,
  is the likely shape. Not designed.
