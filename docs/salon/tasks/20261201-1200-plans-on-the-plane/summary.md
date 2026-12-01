# Plans on the plane

A plan, its steps and their tasks are drawn on the plane. By hand.

## What was asked

"Neither plan appears in our plane view. We only see 4 completed tasks, and the Desk."
and "Sure, let's build it by hand." (the human, 2026-12-01).

## What was found

Nothing was broken. `SAL-PL-1` and `SAL-PL-2` each said "The plane is not asked to draw any
of this well, only not to fail", and the plane's layout placed only what is directly in a
repository. A plan is in the Desk and a plan's task in its step, so neither was drawn, and
a plan's tasks left the plane once they had a step. On the list they were there, behind a
Desk that begins closed.

## What was done

- `PlaneLayout`: a plan that runs has a share of the circle after the finished tasks, its
  steps in a fan away from the Desk and each step's tasks beyond the step. A plan that has
  ended is a small mark before the finished tasks, and shows the same fan, small and over
  the picture, when opened.
- `Plane.razor` and its marks: a plan's sign, a step's letter, a gate's sign, the lines
  between them, and plans in the key.
- What waits on the person is counted over the whole repository, at the Desk's mark, in
  the Desk's column and in the sidebar: a plan's tasks and gates were left out.
- The list opens a Desk the first time it holds a plan that runs.
- `serve --mock plans`: a plan that runs, one that has ended, and tasks of no plan.

## Checks

- `dotnet build`: clean.
- First tier: 5,560 passed, none failed, with the wording pass in the same tree.
- Process tier: not run. The change is to the page and the mock world.
- The page was looked at by the author through a headless browser driven over its
  debugging port, at `/plane` of the mock scene: far, with the running plan selected, and
  with the ended plan selected. Not yet by the human.
- Verifier (a different model, read-only): see below.

## What the verifier found

Steps 1, 3 and 4 verified at the first reading. Step 2, the layout, refused three times
and verified at the fourth.

- First: the layout never ended with many ended plans, since none went behind "earlier";
  a step left room for only the first of its tasks; a live task of a declined plan had no
  mark; the Desk said "Plans 0"; the one test of overlap used one scene. All true. Mended:
  six ended plans are drawn, a step is as wide as every task beyond it, such a plan is
  laid out as one that runs, and tests make crowded worlds.
- Second: plans that did not fit the circle were pressed together and overlapped. The
  plans' ring now moves out until they fit, which holds to about eleven plans.
- Third: the six ended plans drawn were not the newest once there were ten, the feed
  giving them in the order of their names as text. Both now go by number.
- Fourth: verified, with three things known and left, which the plan lists.

## Friction

- Two plans of page work were reviewed and landed with the view the human uses showing
  none of it. The plans' own bound allowed it, and no reviewer could see a page.
- "agents do not currently have the ability to, say, drive a browser to the page to
  capture a screenshot" (the human, 2026-12-01). The author here could, with a script of
  forty lines against Edge's debugging port, and the first picture showed three things no
  test had: steps in an order that read backwards, a live task's name under its neighbour,
  and the Desk's counts disagreeing with its mark.
- The verifier found a layout that never ended. No test had a world with many ended
  plans, and the author had looked at one scene.
- Edge's own `--screenshot` took the page before the plane had drawn; it needed the
  debugging port and a wait.
