# The plane: task icons on plan steps, and plan backgrounds that fit

Display title: Plan scenes drawn to their content

Icon: 🧩

Territory: src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.UI.Tests/**, docs/salon/styles/layout.md, docs/salon/manual/page.md

Specialist: friction

The person gave feedback 15 on 2026-12-28 from a plan's scene on a phone: "When viewing a plan on the plane, let's show the icons of the inner tasks in the circle. Let's then move the step letter to a different circle, like we do with the stays, but shown on a different quadrant edge. When a step contains multiple tasks, show up to 3 in composition. Additionally, make plans backgrounds in the plane fit horizontally. Currently they are drawn square but the design motivation behind this has been superseded."

"The stays" is read as "the states": the small circle on a mark's edge that shows its state.

## What is there already

A step's mark:

- `src/Salon.UI/Plane/PlaneMark.razor` draws a plan step's letter in the middle of its circle. A gate step draws a diamond there instead (`PlaneIcons.Kind`), so a gate's letter is only in its name. The mark redraws only when its `Snapshot` changes.
- `PlaneShape.Signs` in `src/Salon.UI/Plane/PlaneShape.cs` puts the state at the top right, the sign for waiting at the bottom right and the stalled sign at the top left. No sign stands at the bottom left.
- A step's tasks are its children in the world (`src/Salon.Core/WorldView.cs`). A task that covers several steps is a child of the first of them only. A task's node has `Icon` or null. A dropped task and a task archived on this machine are no child of a step.
- The feed gives tasks newest first (`src/Salon.Host/FolderTaskFeed.cs`). A task's id begins with the time it was made (`Driver.NewTaskId`).
- `Label` in `src/Salon.UI/Plane/Plane.razor` names a gate with its letter and title, and another step with its title. A gate's name that finds no room is written as its letter. A proxy's name holds the step's address.

A plan's background:

- `PlanScene` in `src/Salon.UI/Plane/PlaneLayout.cs` takes the larger of half width and half height for both, so the box is square.
- `PlaceProxies` takes one distance from the box's width for above, beneath and both sides.
- `PlaneLayout.Corner` and the cut of the plan's name in `Plane.razor` read the width.
- The plan's name in its scene is 34 units high (`.bound-name` in `src/Salon.UI/wwwroot/salon.css`) and does not grow as the view zooms out.
- `Passage` in `Plane.razor` joins a plan's square mark to the box of its scene, and `src/Salon.UI/wwwroot/plane.js` scales by width.
- The square came from `docs/salon/plans/done/plane_passage_plan.md`.

## Decided

- 2026-12-28: "let's show the icons of the inner tasks in the circle."
- 2026-12-28: "move the step letter to a different circle, like we do with the stays, but shown on a different quadrant edge."
- 2026-12-28: "When a step contains multiple tasks, show up to 3 in composition."
- 2026-12-28: "make plans backgrounds in the plane fit horizontally. Currently they are drawn square but the design motivation behind this has been superseded."

## The author's choices

- **The middle of a step's circle.** A step with a task icon shows icons there, and its letter stands in a small circle at the bottom left. A gate keeps its diamond, and its letter stands in that circle too. Any other step keeps its letter in the middle and has no small circle: not started, a human step, or tasks with no icon. Such a mark looks as it does now, and not empty. The letter is never drawn twice on one mark.
- **Gate names.** A gate's name becomes its title, as another step's is. The mark now shows the letter, so the rule that writes a gate's name as its letter goes.
- **Which three.** The three oldest tasks of the step that have an icon, by task id. A newer task never moves or replaces a shown one. The ring keeps one piece for every task.
- **Shared and archived tasks.** The icons follow the ring: they show the tasks the plane holds beneath the step. A later step that a shared task also covers keeps its letter, as does a step whose tasks are all archived.
- **The letter's size.** The radius is 0.3 and the text 0.42 of the mark's radius: 24 and about 33 units. At the person's zoom of 0.37 the letter is about 12 pixels. A mark does not change with the zoom, so a smaller zoom gives a smaller letter.
- **Colour and dropped steps.** The small circle takes the panel and line colours, never a state's. A dropped step's letter stays struck through.
- **Proxies.** A proxy is drawn as it is now. A proxy's name already holds the letter, and a small circle on a proxy would be too small to read.
- **The background's shape.** A rounded rectangle that fits in both directions, about the same middle as now, so no step moves. The corner is taken from the shorter side.
- **The plan's name.** The name is cut at the longer of 40 letters and what the width gives now.
- **The passage.** The passage keeps using the square whose side is the box's longer side. That square is today's box, so the movement into and out of a plan does not change.
- **The key.** The new entry reads "Letter: which step".

## Open

Nothing.

## Steps

- [x] [[a]] {after SAL-PL-106b; by SAL-TK-1133; large} **Task icons and the letter's circle.** In a plan's own scene, and not on a proxy, `PlaneMark.razor` draws the icons and the letter as "The author's choices" says. `Plane.razor` passes the icons to the mark as one string, as `Held` is passed, and `Snapshot` holds the string. One icon fills the middle. Two or three are composed inside the circle, clear of the letter's circle and of every sign. The icons are hidden from a screen reader, which hears the letter and title once, as now. `PlaneShape.cs` gives the place and radius of the letter's circle. The names in `Plane.razor`, the links of `PlaneRouter.cs` and the arrowheads keep clear of that circle. `Label` names a gate by its title, and the gate's letter fallback in `Plane.razor` goes. `PlaneKey.razor` gains the entry for the letter. `salon.css` styles the circle. In `src/Salon.Mock/Scenes.cs`, add two new scenes: `tall-plan`, a plan of one narrow column, and `wide-plan`, a plan with many steps side by side. Add both names to the scene list of `docs/salon/manual/page.md`, under "`serve --mock <scene>`". Between them the two scenes hold a step with no task, with one, two, three and four tasks, a task with no icon, a running gate, a human step and a dropped step. Component tests copy `A_plan_shows_its_icon_in_its_square_or_else_the_document_sign_and_its_label_holds_no_icon` in `PlaneMarkTests.cs`. The tests catch a mark that keeps old icons after a task's icon arrives, a letter shown twice or not at all, and a fourth task that changes the three shown. A layout test over the mock scenes, as in `PlaneRouterTests.cs`, fails where a link or a name runs through a letter's circle. Change the rules in `layout.md`, "The plane", and the passage of `page.md` that say a gate's name is written as its letter, and say there what a step's circle shows. Look at `tall-plan` and `wide-plan` at 390 by 844, 1280 by 720 and a wide window, in light and dark. The account says whether each icon of a step with two or three icons, and each letter, can be read at 390 by 844.
   - Files: `src/Salon.UI/Plane/**`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
   - Same file: open steps of SAL-PL-98, SAL-PL-101, SAL-PL-102, SAL-PL-103, SAL-PL-104 and SAL-PL-105 also list the page, the mock, the tests or the manual, for other work: forks that hold work, submodule libraries, approval summaries and kept pictures, the Desk's buttons, skipped checks and merge queues. This step keeps to the step marks of a plan's scene, so a merge settles neighbouring edits.
- [x] [[b]] {after a; by SAL-TK-1142; large} **A plan's background fits its tree.** `PlanScene` in `PlaneLayout.cs` works out the width and the height apart, each with the margins of now. `Corner` reads the shorter side. `PlaceProxies` uses half the height above and beneath, and half the width at the sides. The plan's name in `Plane.razor` is cut as "The author's choices" says, and the view a plan opens at shows the whole name. `Passage` is given the square of the box's longer side. The owner's mark stays at the top, clear of the check's sign and the corners. A plan of one column must still hold every routed link and every name under a mark. Replace the test `A_plans_bound_is_a_square_about_the_middle_with_round_corners_that_stop_growing` in `PlaneSceneTests.cs`, and change the square assertion in `PlaneScenePageTests.cs`. Two more tests expect the square. The helper `InScene.AssertSound` in `PlaneSceneTests.cs` asserts equal width and height for every scene: keep that assertion for the round bounds of steps and tasks, and drop the assertion for a plan's bound. `Going_into_a_thing_writes_the_square_of_its_mark_and_the_bound_it_opens_into_…` in `PlaneScenePageTests.cs` expects `Passage` to write `Bound.Box` itself: expect the square of the longer side. Layout tests over `PlanShapes()` and every mock scene catch a mark or a link outside the background, a proxy or the owner over another thing, and a tall plan drawn as wide as high. The step keeps these rules of `docs/salon/styles/layout.md`, "The plane". "Nothing is drawn over anything else" and "A label never lies on a mark, another label or a control": the plan's name, which may be wider than a narrow background, lies on no mark, proxy, owner or link. "Zoom and selection move no mark". "A name is never smaller than 12 pixels on the screen": the view a plan opens at draws the plan's name at 12 pixels or more wherever the view of now does. No line of `layout.md` says that the background is square, so add to "The plane", and to `page.md`, that a plan's background fits its tree. Look at `tall-plan` and `wide-plan`, which `SAL-PL-107a` adds, and at a plan with proxies, at the three sizes, in light and dark. Look also at the passage with `data-passage`, as `page.md` describes.
   - Files: `src/Salon.UI/Plane/**`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`
   - Same file: open steps of SAL-PL-98, SAL-PL-101, SAL-PL-102, SAL-PL-103, SAL-PL-104 and SAL-PL-105 also list the page, the mock, the tests or the manual, for other work: forks that hold work, submodule libraries, approval summaries and kept pictures, the Desk's buttons, skipped checks and merge queues. This step changes the background of a plan's scene and what stands about the background, so a merge settles neighbouring edits.
- [x] [[c]] {after b; gate} **Land step icons and fitted plans.** Judge from the two accounts and the rules of the plane whether step marks and plan backgrounds may land.
  - Read: account of SAL-PL-107a
  - Read: account of SAL-PL-107b
  - Read: `docs/salon/styles/layout.md`, "The plane"
- [x] [[d]] {after c; human} **Look at step icons and plan backgrounds.** On the installed build, open a plan with running and finished tasks on the phone and on the computer. Check that each letter can be read, that each icon of a step with two or three tasks can be told apart, that a narrow plan keeps its name, and that going into and out of the plan moves smoothly. Record a bad result with Fail step.
