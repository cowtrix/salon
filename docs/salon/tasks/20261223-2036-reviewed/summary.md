---
task: 20261223-2036-reviewed
address: SAL-TK-734
workflow: reviewed
steps: SAL-PL-70a
stopped: reviewed
started: 2026-12-23T09:36:13Z
ended: 2026-12-23T10:00:47Z
branch: sal/tk-734
base: 33e5132e1b64237fd3d8ccb889f117b1f0339ee4
tokens: 120216
by-model: claude-opus-5-5=30777, claude-sonnet-5-5=58662
budget: 0
---

# Task 20261223-2036-reviewed

## Task

> The fault: with a plan selected, pressing Usage and then All tasks, or reloading `/plane` after a plan was selected, opens the plane with most of the `salon` circle out of view. The cause: `plane.js` keeps one view and one fitted box per tab whichever scene they belong to, and at the top with nothing selected `Plane.razor` passes no `show`. So the box kept from a plan's scene gets fitted to the top.
>
> Where to start:
> - `src/Salon.UI/wwwroot/plane.js`, `start`. `report` writes `state.key` and `${state.key}.fitted` to sessionStorage. The block near the end reads them back in the order `options.show`, then `fitted`, then `kept`, then `options.first ?? bounds`. `pass` handles a passage to another scene from `data-passage`, so the scene's name must be updated there too. Then a box that is reported or kept after the passage belongs to the new scene.
> - `src/Salon.UI/Plane/Plane.razor`. `OnAfterRenderAsync` makes the `start` call (key `"salon.plane.view"`, `show`, `first`). `Passage(before)` writes `data-passage` as `number|bounds|to|was|now`. `_layout.Scope` (from `PlaneLayout.Scope`, null at the top) is the obvious name for a scene. You choose how the scene goes to the module: a `start` option, plus a field in the passage string or the group's dataset.
>
> Settled:
> - Store the scene's name with the view and with the fitted box. A kept view or box whose scene differs from the one opening is ignored, as if nothing were kept, so the order falls through to `first`/bounds. Treat a stored value with no scene (written by the current build) the same way.
> - `show` still comes first. A reload of the same scene still gives back the user's pan and zoom, or fits the kept box again. The resize behaviour ("A fitted view is fitted again...") is unchanged.
>
> Tests go in `tests/Salon.Engine.Tests/Scripts/PlaneViewTests.cs` (process tier, `[Trait("Tier", "process")]`). Use `PlaneFixturePage` (`With`, `Kept`, `StartedAsync`, `AssertView`) and copy the shape of `A_kept_view_that_was_fitted_is_fitted_to_the_size_the_element_now_has`. The page's `start` options are spliced at `/*options*/`. Add at least these tests:
> 1. A view and fitted box kept for a plan's scene, then the top opening with `first` given, gives the `first` box fitted.
> 2. The same scene opening after the user panned it gives the panned view.
> 3. A kept view with no scene name is not used.
> 4. After a passage (set `data-passage` on `.plane-view`, as `PlanePassageTests.cs` does), the stored view names the new scene.
> Existing tests that seed `trial-view` with no scene (`At`, `Kept`, and the `PlaneStartTests`/`PlaneSizeTests`/`PlaneStopTests` cases) will need their seeds and expected stored JSON updated to the new format. `MockPageTests` reads `salon.plane.view` and parses `x`, `y` and `zoom` from it, so keep those members readable there or update that test.
>
> No task check runs the process tier, so run it yourself: `dotnet test tests/Salon.Engine.Tests --filter "FullyQualifiedName~Scripts.Plane|FullyQualifiedName~MockPageTests"`. Report the result in your last message.
>
> Docs: update the bullet "The plane follows its size" in `docs/salon/manual/page.md`. It should say that a kept view is given back only to the scene it was kept in, and that any other scene opens fitted.
>
> Done when: the new and updated tests pass when you run them, the first tier passes, and the manual bullet says the above.
>
> The step's line, as the user approved it: **Plane view kept for its own scene.** `src/Salon.UI/Plane/Plane.razor` tells `plane.js` which scene opens, and `plane.js` keeps that scene's name with the view and with the box it was fitted to, also after a passage from one scene to another. A kept view or box of another scene is not used. A view kept by an earlier build, which names no scene, is not used either. What holds today stays: a reload of the same scene gives back the user's zoom and place, or fits the view again where the page chose it. Tests in `tests/Salon.Engine.Tests/Scripts/`, in the process tier because only a browser runs the script: the top opens fitted after a plan's scene was left; the same scene opens where the user had panned it. The step runs these tests itself, since no check of a task runs that tier. Updates "The plane follows its size" in `docs/salon/manual/page.md`.
>
> This is step SAL-PL-70a of the plan in docs/salon/plans/SAL-PL-70-page-review-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The plane now keeps its view and fitted box under the scene's name. A view or box kept for another scene, or by an earlier build that named none, is not used, so the top opens fitted.  I ran the process-tier plane and `MockPageTests` tests with `everyTier`. 109 passed, but that run was before the `Salon.UI.Tests` fixes below. I did not run the process tier again after them. The first-tier `Salon.Engine.Tests` ran once, with all 2683 passing. `Salon.UI.Tests` passed in full on its third run, 3892 tests, after my fixes to its passage tests. The final run covered only `PlaneScenePageTests`, and 127 passed. I did not re-run the first tier as a whole after my last edit.  - **`src/Salon.UI/wwwroot/plane.js`:**   - `start` takes a `scene` option, empty at the top. `report` stores it as a `scene` member in both the view and the fitted box.   - The passage string gets a sixth field, the scene. `pass` updates the stored scene from it, so a box reported after a passage belongs to the new scene.   - `show` still comes first, and the resize behaviour is unchanged. - **`src/Salon.UI/Plane/Plane.razor`:** it passes `_layout.Scope ?? ""` to `start` and writes the same value as the last field of `Passage`. - **`docs/salon/manual/page.md`:** "The plane follows its size" now says a kept view is given back only to the scene it was kept in, and any other scene opens fitted. - **`tests/Salon.Engine.Tests/Scripts/PlaneViewTests.cs`:**   - Tests: the other scene opens fitted to `first`; the same scene gives back the user's view; the same scene fits its box again; a view with no scene is ignored; after a passage the stored view and box name the new scene.   - Updated: `Kept` takes a scene, and the existing seeds and expected JSON are updated.   - The "same scene opens where the user had panned it" test seeds the kept view directly, not by dragging. - **First-tier tests:** `PlaneTests.Passage` expected five fields, so it now expects six. One `EndsWith("\|\|")` in `PlaneScenePageTests` now expects the scene id at the end.  I added no packages or project references. | 58662 | e1255362 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Same-scene test seeds the view, not a pan   `The_scene_the_view_was_kept_in_gets_it_back_as_the_user_left_it` in `tests/Salon.Engine.Tests/Scripts/PlaneViewTests.cs` seeds the kept view with `Kept(120, 80, 1.5, "plan-a")` rather than dragging and reloading. It still guards against the new scene filter dropping a matching view, which is the risk this change adds. The pan-to-storage path is already covered by the existing drag test, which now expects `scene` in the JSON. A drag-then-restart test would show the plan's wording end to end, but it is not needed. | 61554 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,926 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 4, `test` 4, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 1, `search_files` 2, `test` 2

## Brought up to date

- 33e5132e on sal/pl-70 merged into its work as 48564d56, and its base from there

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Same-scene test seeds the view, not a pan   `The_scene_the_view_was_kept_in_gets_it_back_as_the_user_left_it` in `tests/Salon.Engine.Tests/Scripts/PlaneViewTests.cs` seeds the kept view with `Kept(120, 80, 1.5, "plan-a")` rather than dragging and reloading. It still guards against the new scene filter dropping a matching view, which is the risk this change adds. The pan-to-storage path is already covered by the existing drag test, which now expects `scene` in the JSON. A drag-then-restart test would show the plan's wording end to end, but it is not needed."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/wwwroot/plane.js`
- `tests/Salon.Engine.Tests/Scripts/PlaneFixturePage.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneSizeTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneStartTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneStopTests.cs`
- `tests/Salon.Engine.Tests/Scripts/PlaneViewTests.cs`
- `tests/Salon.UI.Tests/PlaneScenePageTests.cs`
- `tests/Salon.UI.Tests/PlaneTests.cs`
