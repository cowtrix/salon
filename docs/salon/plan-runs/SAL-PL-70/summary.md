---
plan: SAL-PL-70
outcome: finished
approved: 2026-12-23T09:25:36Z
ended: 2026-12-23T12:46:14Z
branch: sal/pl-70
into: main
base: d2f9000c7dfe83c5affa50e0c93b523772b91d12
tokens: 946155
budget: 1530394
---

# Plan SAL-PL-70

Finished: its last gate, e, landed in main.

## Steps

- **a** **Plane view kept for its own scene.** `src/Salon.UI/Plane/Plane.razor` tells `plane.js` which scene opens, and `plane.js` keeps that scene's name with the view and with the box it was fitted to, also after a passage from one scene to another. A kept view or box of another scene is not used. A view kept by an earlier build, which names no scene, is not used either. What holds today stays: a reload of the same scene gives back the user's zoom and place, or fits the view again where the page chose it. Tests in `tests/Salon.Engine.Tests/Scripts/`, in the process tier because only a browser runs the script: the top opens fitted after a plan's scene was left; the same scene opens where the user had panned it. The step runs these tests itself, since no check of a task runs that tier. Updates "The plane follows its size" in `docs/salon/manual/page.md`.
  Size: unmarked. SAL-TK-734 (120,216 weighted tokens): merged.
- **b** **Finished task opens during a refresh.** In `src/Salon.Host/FolderTaskFeed.cs`, `WholeAsync` finds the repository's tasks without `_gate`, as `Archive` finds its archive through the snapshot. A test in the first tier, in `tests/Salon.Host.Tests/`, holds a refresh part way and shows that a merged task's whole view is given before the refresh ends. The step adds no timing to the refresh, which is the work of `SAL-PL-69b`. The step's last message gives the time to open a merged task before and after, or says that it was not measured. Updates `docs/salon/manual/architecture.md` where it says how a finished task is read again.
  Size: unmarked. SAL-TK-735 (100,347 weighted tokens): merged.
- **c** **Counts readable in dark mode.** `src/Salon.UI/wwwroot/salon.css` has a variable for text on a filled state colour, set once for light and once for dark, and `.count.waiting-on-you` uses it. The initial on a repository's icon reads at 4.5 or more on every hue a repository can be given, in both schemes. `tests/Salon.UI.Tests/LayerTests.cs` holds both at 4.5, in light and in dark. `docs/salon/styles/visual.md` gains the rule under "Layers": text on a filled state colour reads at 4.5 or more in both schemes.
  Size: small. SAL-TK-736 (124,592 weighted tokens): merged.
- **d** **Waiting sign on a stopped plan.** `src/Salon.UI/Components/PlanDoingLine.razor` draws the "Waiting on you" sign for `PlanDoingKind.Stopped`, the same shape as on the plane. Before changing it, the step reads each cause of `Stopped` in `src/Salon.Core/PlanDoing.cs`. A cause that is not the person's to act on is named in the step's last message and keeps its sign. The shape is written in one place, and nothing outside `src/Salon.UI/Plane/` comes to know where anything is drawn. The step looks at the `quiet-plans` scene in light and in dark.
  Size: small. SAL-TK-745 (57,634 weighted tokens): ended unmerged. It was declined. SAL-TK-751 (188,002 weighted tokens): merged.
- **f** **Mock scenes flag the owner's mends.** In `src/Salon.Mock/Scenes.cs`, the stopped plans of `quiet-plans` (DEM-PL-4, "test failed on the plan's branch") and `landing-failed` ("test failed for the landing at b") set `OwnerMends`, so they draw the two bars as a real plan in that state does. `tests/` gains a row through `PlanDoing.UnderPause` that shows the flag set on a stop made from `StoppedOn`. In `src/Salon.UI/Plane/PlanDoingSigns.cs`, `Checking` and `Stopped(bool)` each carry their own comment.
  Size: small. SAL-TK-760 (74,906 weighted tokens): merged.
- **e** **Review faults mended.** The plane opens in view, a finished task opens while the server reads, the waiting counts can be read in dark mode, and a plan that waits on the person says so by its sign.
  Landed 2026-12-23T12:46:14Z.

## Landings

- 2026-12-23T12:45:47Z gate e: approved by cowtrix.
- 2026-12-23T12:46:14Z gate e: landed.

## Carried after taking in

- 2026-12-23T11:55:39Z checks at e153ceaf476d. No check was run there. Carried: 'build' passed at 55ed607947b2 (12 paths changed since); 'test' passed at 55ed607947b2 (12 paths changed since).

## Changes

- 2026-12-23T10:34:41Z change 1 proposed: Step d must keep two bars for the plan's own mends (failed check, conflict, reverted or sent-back landing), and today nothing in `PlanDoing` tells those apart from the person's causes. Adds `src/Salon.Core/PlanDoing.cs` to the territory for one flag. Step d's line is unchanged.
  - Territory: src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, src/Salon.Core/PlanDoing.cs, tests/**, docs/salon/manual/page.md, docs/salon/manual/architecture.md, docs/salon/styles/visual.md, docs/salon/plans/SAL-PL-70-page-review-fixes.md, which was: src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, docs/salon/manual/page.md, docs/salon/manual/architecture.md, docs/salon/styles/visual.md, docs/salon/plans/SAL-PL-70-page-review-fixes.md
- 2026-12-23T10:52:10Z change 1: approved by cowtrix.
- 2026-12-23T11:50:40Z change 2 proposed: After d, the mock scenes you would open to see the new sign show "Waiting on you" on two stops the owner mends. A real plan in that state shows two bars. Small fix, plus two loose ends from d's review.
  - Added: - [ ] [[f]] {after d; small} **Mock scenes flag the owner's mends.** In `src/Salon.Mock/Scenes.cs`, the stopped plans of `quiet-plans` (DEM-PL-4, "test failed on the plan's branch") and `landing-failed` ("test failed for the landing at b") set `OwnerMends`, so they draw the two bars as a real plan in that state does. `tests/` gains a row through `PlanDoing.UnderPause` that shows the flag set on a stop made from `StoppedOn`. In `src/Salon.UI/Plane/PlanDoingSigns.cs`, `Checking` and `Stopped(bool)` each carry their own comment.
  - Changed e, which was: - [ ] [[e]] {after a, b, d; gate} **Review faults mended.** The plane opens in view, a finished task opens while the server reads, the waiting counts can be read in dark mode, and a plan that waits on the person says so by its sign. - Read: account of SAL-PL-70a - Read: account of SAL-PL-70b - Read: account of SAL-PL-70d
  - and would be: - [ ] [[e]] {after a, b, d, f; gate} **Review faults mended.** The plane opens in view, a finished task opens while the server reads, the waiting counts can be read in dark mode, and a plan that waits on the person says so by its sign. - Read: account of SAL-PL-70a - Read: account of SAL-PL-70b - Read: account of SAL-PL-70d
  - Territory: src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, src/Salon.Core/PlanDoing.cs, src/Salon.Mock/Scenes.cs, tests/**, docs/salon/manual/page.md, docs/salon/manual/architecture.md, docs/salon/styles/visual.md, docs/salon/plans/SAL-PL-70-page-review-fixes.md, which was: src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, src/Salon.Core/PlanDoing.cs, tests/**, docs/salon/manual/page.md, docs/salon/manual/architecture.md, docs/salon/styles/visual.md, docs/salon/plans/SAL-PL-70-page-review-fixes.md
- 2026-12-23T11:54:46Z change 2: approved by cowtrix.

## Escalations

- Task `SAL-TK-745` (Waiting sign on stopped plan): escalated. It stopped at step `implement`, which gave as its reason: "Cannot be done as asked: The step needs a flag on PlanDoing set in src/Salon.Core/PlanDoing.cs (Mended's Stops branch), and that file is not in the plan's territory. Add src/Salon.Core/PlanDoing.cs to the territory and rerun. Owner's mends, which keep the two bars: landing reverted, conflict with t…" It changed no files. It used 16991 weighted tokens. Its agent said the work cannot be done as asked. You may write its brief again: give `retry_task` the new brief as `note`, at most 8000 characters, and the task runs again with it.
  It went as far as the user.
  The plan's owner passed it up, saying: "The task stopped as briefed. Step d needs one flag in src/Salon.Core/PlanDoing.cs, which is outside the territory. Change 1, which adds that file to the territory, is waiting for the person. A retry before change 1 is approved would stop the same way. Once change 1 is approved, retry this task with no note: its brief already says to add the flag when the file is in the territory."
  The Desk passed it up, saying: "The cause is in the plan, not the task: step d needs one flag in src/Salon.Core/PlanDoing.cs, and the plan's territory left that file out. Change 1 adds only that file and leaves every step line as it is. No other unfinished plan names PlanDoing.cs, so it clashes with nothing. I'd approve change 1 first, then retry SAL-TK-745 with no note. Its brief already says to add the flag once the file is in the territory. Retrying before change 1 is approved would stop the same way."
- Task `SAL-TK-745` (Waiting sign on stopped plan): escalated. It stopped at step `implement`, which gave as its reason: "Cannot be done as asked: Salon refused my write to src/Salon.Core/PlanDoing.cs. The exact refusal was: 'Refused: This path is outside where the step may write, or protected.' My 'Where you may write' list this attempt is still src/Salon.UI/**, src/Salon.Host/FolderTaskFeed.cs, tests/**, and some do…" It changed no files. It used 57634 weighted tokens. Its agent said the work cannot be done as asked. You may write its brief again: give `retry_task` the new brief as `note`, at most 8000 characters, and the task runs again with it.
  It went as far as the user.
  The plan's owner passed it up, saying: "Change 1 was approved and added src/Salon.Core/PlanDoing.cs to the territory. I retried with a note saying so, and salon refused the task's write anyway ('outside where the step may write, or protected'). The task's own write list still shows the old territory, so the task seems to keep the territory it started with. Retrying it again won't help. Archive it so that step d starts as a new task, with the brief already recorded and the current territory. If PlanDoing.cs is protected rather than stale, someone with access must allow it."
  The Desk passed it up, saying: "Change 1 did land, but SAL-TK-745 still writes under the territory it started with. The write list it was shown on retry is the old one, and the refusal came from its territory check (StepFiles.Edit.cs:61), not from a protection on PlanDoing.cs. Retrying again would fail the same way. Archive SAL-TK-745 so that step d starts as a new task with the current territory. The cause is in salon itself: an approved territory change doesn't reach a task that is already running. I can propose a fix for that if you want one."

## Budget

946,155 of 1,530,394 weighted tokens used: 665,697 by its tasks, 280,458 by its owner's turns.
- Approved with 1,530,394 weighted tokens by cowtrix.

## Friction

- Task SAL-TK-745 ended unmerged.
- The checks on the plan's branch after it took in main were stopped: the branch moved from 9a26de38cfe2 to e153ceaf476d.
- The checks on the plan's branch after it took in main were stopped: the branch moved from e798a84bba9a to 5e7cb0b1d6b9.
- The checks on the plan's branch after it took in main were stopped: the branch moved from 5e7cb0b1d6b9 to 26bf9a599287.
- The checks on the plan's branch after it took in main were stopped: the branch moved from 26bf9a599287 to 844d595df7d9.

By task, as each task's log shows it:

- SAL-TK-734: refused 1, waited 1, review finding 1.
- SAL-TK-735: refused 2, waited 1, review finding 1.
- SAL-TK-736: waited 1, review finding 1.
- SAL-TK-745: refused 1, repeated 1, waited 3, stopped 3.
- SAL-TK-751: refused 1, waited 1, review finding 1.
- SAL-TK-760: none.
