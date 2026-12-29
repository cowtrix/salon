---
plan: SAL-PL-107
outcome: landed
approved: 2026-12-29T00:09:45Z
ended: 2026-12-29T04:40:51Z
branch: sal/pl-107
into: main
base: ff8ac4e73892d11d8783b2fd5c394640f7c4451e
tokens: 2536607
budget: 4831774
---

# Plan SAL-PL-107

Landed: its last gate, c, landed in main. At that landing these waited on the person to be marked done: SAL-PL-107d.

## Steps

- **a** **Task icons and the letter's circle.** In a plan's own scene, and not on a proxy, `PlaneMark.razor` draws the icons and the letter as "The author's choices" says. `Plane.razor` passes the icons to the mark as one string, as `Held` is passed, and `Snapshot` holds the string. One icon fills the middle. Two or three are composed inside the circle, clear of the letter's circle and of every sign. The icons are hidden from a screen reader, which hears the letter and title once, as now. `PlaneShape.cs` gives the place and radius of the letter's circle. The names in `Plane.razor`, the links of `PlaneRouter.cs` and the arrowheads keep clear of that circle. `Label` names a gate by its title, and the gate's letter fallback in `Plane.razor` goes. `PlaneKey.razor` gains the entry for the letter. `salon.css` styles the circle. In `src/Salon.Mock/Scenes.cs`, add two new scenes: `tall-plan`, a plan of one narrow column, and `wide-plan`, a plan with many steps side by side. Add both names to the scene list of `docs/salon/manual/page.md`, under "`serve --mock <scene>`". Between them the two scenes hold a step with no task, with one, two, three and four tasks, a task with no icon, a running gate, a human step and a dropped step. Component tests copy `A_plan_shows_its_icon_in_its_square_or_else_the_document_sign_and_its_label_holds_no_icon` in `PlaneMarkTests.cs`. The tests catch a mark that keeps old icons after a task's icon arrives, a letter shown twice or not at all, and a fourth task that changes the three shown. A layout test over the mock scenes, as in `PlaneRouterTests.cs`, fails where a link or a name runs through a letter's circle. Change the rules in `layout.md`, "The plane", and the passage of `page.md` that say a gate's name is written as its letter, and say there what a step's circle shows. Look at `tall-plan` and `wide-plan` at 390 by 844, 1280 by 720 and a wide window, in light and dark. The account says whether each icon of a step with two or three icons, and each letter, can be read at 390 by 844.
  Size: large. SAL-TK-1133 (962,768 weighted tokens): merged.
- **b** **A plan's background fits its tree.** `PlanScene` in `PlaneLayout.cs` works out the width and the height apart, each with the margins of now. `Corner` reads the shorter side. `PlaceProxies` uses half the height above and beneath, and half the width at the sides. The plan's name in `Plane.razor` is cut as "The author's choices" says, and the view a plan opens at shows the whole name. `Passage` is given the square of the box's longer side. The owner's mark stays at the top, clear of the check's sign and the corners. A plan of one column must still hold every routed link and every name under a mark. Replace the test `A_plans_bound_is_a_square_about_the_middle_with_round_corners_that_stop_growing` in `PlaneSceneTests.cs`, and change the square assertion in `PlaneScenePageTests.cs`. Two more tests expect the square. The helper `InScene.AssertSound` in `PlaneSceneTests.cs` asserts equal width and height for every scene: keep that assertion for the round bounds of steps and tasks, and drop the assertion for a plan's bound. `Going_into_a_thing_writes_the_square_of_its_mark_and_the_bound_it_opens_into_…` in `PlaneScenePageTests.cs` expects `Passage` to write `Bound.Box` itself: expect the square of the longer side. Layout tests over `PlanShapes()` and every mock scene catch a mark or a link outside the background, a proxy or the owner over another thing, and a tall plan drawn as wide as high. The step keeps these rules of `docs/salon/styles/layout.md`, "The plane". "Nothing is drawn over anything else" and "A label never lies on a mark, another label or a control": the plan's name, which may be wider than a narrow background, lies on no mark, proxy, owner or link. "Zoom and selection move no mark". "A name is never smaller than 12 pixels on the screen": the view a plan opens at draws the plan's name at 12 pixels or more wherever the view of now does. No line of `layout.md` says that the background is square, so add to "The plane", and to `page.md`, that a plan's background fits its tree. Look at `tall-plan` and `wide-plan`, which `SAL-PL-107a` adds, and at a plan with proxies, at the three sizes, in light and dark. Look also at the passage with `data-passage`, as `page.md` describes.
  Size: large. SAL-TK-1142 (1,140,911 weighted tokens): merged.
- **c** **Land step icons and fitted plans.** Judge from the two accounts and the rules of the plane whether step marks and plan backgrounds may land.
  Landed 2026-12-29T04:40:51Z.
- **d** **Look at step icons and plan backgrounds.** On the installed build, open a plan with running and finished tasks on the phone and on the computer. Check that each letter can be read, that each icon of a step with two or three tasks can be told apart, that a narrow plan keeps its name, and that going into and out of the plan moves smoothly. Record a bad result with Fail step.
  Not done.

## Landings

- 2026-12-29T02:27:25Z gate c: checks at 9c2449abe6cf. Carried, not run there: 'build' passed at 9c2449abe6cf (0 paths changed since); 'test' passed at 9c2449abe6cf (0 paths changed since).
- 2026-12-29T04:36:07Z gate c: approved by cowtrix.
- 2026-12-29T04:40:21Z gate c: checks at 473e5d3e57a2. Carried, not run there: 'build' passed at 473e5d3e57a2 (0 paths changed since); 'test' passed at 473e5d3e57a2 (0 paths changed since).
- 2026-12-29T04:40:51Z gate c: landed.

## Carried after a task's merge

- 2026-12-29T01:05:48Z checks of task 20261229-1111-reviewed's merge at 8162c7d29259. No check was run there. Carried: 'build' passed at f3543af19973 in task 20261229-1111-reviewed's check step (2 paths changed since); 'test' passed at f3543af19973 in task 20261229-1111-reviewed's check step (2 paths changed since).
- 2026-12-29T02:06:19Z checks of task 20261229-1207-reviewed's merge at e4652cef3684. No check was run there. Carried: 'build' passed at 228c82cf664e in task 20261229-1207-reviewed's check step (2 paths changed since); 'test' passed at 228c82cf664e in task 20261229-1207-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

2,536,607 of 4,831,774 weighted tokens used: 2,103,679 by its tasks, 432,928 by its owner's turns.
- Approved with 4,831,774 weighted tokens by cowtrix.

## Friction

- The checks on the plan's branch after it took in main were stopped: the branch moved from 3bfaa7abb642 to 473e5d3e57a2.

By task, as each task's log shows it:

- SAL-TK-1133: waited 1, review finding 1.
- SAL-TK-1142: refused 1, waited 1, review finding 1, compressed 1.
