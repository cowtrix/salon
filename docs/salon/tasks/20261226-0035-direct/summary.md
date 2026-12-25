---
task: 20261226-0035-direct
address: SAL-TK-899
workflow: direct
stopped: escalated
started: 2026-12-25T13:35:01Z
ended: 2026-12-25T14:32:43Z
branch: sal/tk-899
base: b8984ae7eb8480d35aac9eb8a7f0bc0def708e44
tokens: 281357
by-model: claude-opus-5-6=55273, claude-sonnet-5-6=170811
budget: 0
---

# Task 20261226-0035-direct

## Task

> On a phone or any touch screen, two fingers on the plane must zoom it in and out. Today only the wheel changes the zoom by hand, so a phone at the largest zoom has no way back out.
>
> Cause, found by reading the code:
> - In `src/Salon.UI/wwwroot/plane.js` the user's zoom is changed only in `state.onWheel`. `state.onDown`, `onMove` and `onUp` follow one pointer in `state.drag`, and a second finger's `pointerdown` overwrites the first's.
> - `.plane` in `src/Salon.UI/wwwroot/salon.css` has `touch-action: none`, so the browser does not zoom either. That is right and stays.
>
> What is wanted:
> - Two fingers zoom by the ratio of their distances. The point of the plane that was between the fingers stays between them, so moving both fingers also pans.
> - The zoom keeps to the limits the wheel keeps to (`minZoom()` and `state.maxZoom`), and follows the fingers directly, with no easing.
> - A pinch counts as the wheel does for stepping out. `ViewSettled` in `src/Salon.UI/Plane/Plane.razor` calls `StepOut()` only where the view zoomed out and `byWheel` is true. So a pinch out leaves a scene for the one above, and a one-finger drag still does not.
> - A pinch reports its view as other moves by hand do, through `settle()`, and the view then counts as the person's own (`state.fitted = null`).
> - When one finger lifts, the other goes on panning from where it is, with no jump. When both have lifted, or a pointer is cancelled, nothing is left held.
> - A pinch never selects anything: no click that comes from it reaches a mark. The next tap does, also where the browser made no click at the end of the pinch.
> - A pinch that starts while the view is gliding stops the glide, as a press does now. Fingers on the key (`.plane-key`) are left to the key.
> - The wheel, the mouse drag, a one-finger drag and a tap behave as they do now.
>
> Start here:
> - `src/Salon.UI/wwwroot/plane.js`: `onWheel` for zooming about a point, `onDown` for what a press does to a glide or an unreported turn of the wheel, `onClick` for swallowing the click that ends a drag, `report()` for `byWheel`.
> - `src/Salon.UI/Plane/Plane.razor`: `ViewSettled` and `StepOut`.
> - `tests/Salon.Engine.Tests/Scripts/PlanePointerTests.cs`: copy its shape. It runs the real script in a browser on the page of `PlaneFixturePage.cs`, which gives `At`, `NextToldAsync`, `AssertView` and `AssertZoomedAboutTheSpot`.
> - `src/Salon.Engine/HeadlessBrowser.cs`: `BrowserTab` has `WheelAsync` and `DragAsync` and nothing for touch. A test needs real touch input with two points, for which the browser's protocol has `Input.dispatchTouchEvent`.
>
> Done when tests in the browser would catch each of these faults: two fingers moving apart or together do not zoom about the point between them; a pinch out is not reported as the wheel is; a pinch ends in a click on a mark, or eats the next tap; the view jumps when one finger lifts. The existing plane script tests still pass. These tests are in the `process` tier, which the task's check leaves out, so say in your last message which were run and which were not.
>
> Not part of this: zoom buttons, a new largest zoom, and what a selection shows on a narrow window, which is planned separately.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: Two fingers on the plane now zoom it in and out, and the browser tests for it pass.  **What changed** - **Zoom (`plane.js`):** it follows the ratio of the fingers' distances, with no easing and within the wheel's limits. The point between the fingers stays between them. After hitting a limit, it turns back as soon as the fingers do. - **Stepping out:** a pinch counts as the wheel does. It is reported only once every finger has lifted, so the scene can't change under a finger. - **After a pinch:** the remaining finger pans from where it is, and a cancelled pointer is not left held. No click from a pinch reaches a mark, and the next tap does. Clicks on the key are never swallowed. - **Fitted view:** any finger pan now marks the view as your own. This covers resting two fingers without moving, lifting one and panning, which would otherwise be undone at the next resize. - **Tests:** `BrowserTab` in `HeadlessBrowser.cs` gained `TouchAsync` for touch input, and the new tests are in `PlanePinchTests.cs`. No packages or references were added.  **Tests run** - The build passed. - After the final edit, the pinch, plane script and mock page tests passed (122 in total), including the `process` tier ones the task's check leaves out. - `BrowserInputTests` and `BrowserTargetTests` also passed, run before that last edit, which did not touch what they test. - A selection of first-tier architecture and test-tier tests passed. - I broke the lifting of one finger and the click swallowing on purpose, and the tests caught both.  **Not run:** the other `process` tier tests, and the full first tier, which the task's check runs.  **Not verified** - I did not try it on a real phone or in Safari. - The test browser makes no click after a two-finger gesture, so the test creates that click in the page.  **Manual:** I couldn't edit docs. `docs/salon/manual/page.md` should say: "On a touch screen two fingers zoom the plane, within the wheel's limits, and the point between them stays between them. A pinch out leaves a scene or lets go of a selection as the wheel does. One finger pans." | 170811 | 756fa647 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Two-finger pan at the largest zoom zooms the plane out   `pinch` in `src/Salon.UI/wwwroot/plane.js` clamps the zoom after each finger's `pointermove` and takes the next ratio from that clamped zoom. The browser sends one `pointermove` per finger, so moving both fingers together passes through a state where only one has moved. At a limit the first half is clamped away and the second half is not.      Worked example from the code: zoom 2 (`maxZoom`), fingers level at x = 155 and 355, both moved 40 to the left, finger 1's event first. Finger 1: apart 200 -> 240, zoom clamp(2 * 240/200) = 2. Finger 2: apart 240 -> 200, zoom 2 * 200/240 = 1.667. The fingers are as far apart as before, yet the plane has zoomed out. It adds up on every frame: a 100 px pan in 10 px steps ends near 2 * (200/210)^10 = 1.23. To the right, with the same event order, nothing drifts, so it depends on the direction. At `minZoom()` the same thing zooms in, for the opposite direction.      This breaks 'two fingers zoom by the ratio of their distances ... moving both fingers also pans', in the very case the task is about, a phone at the largest zoom. It also reaches the page: the view is told as zoomed out with `byWheel` true, so `ViewSettled` calls `StepOut()`, and once the drift is enough a mere pan can let go of the selection or leave the scene.      The zoom must depend on where both fingers are, not on the order their moves arrive in. One way is to take it from the zoom and distance at the start of the pinch (started again when the set of fingers changes) and clamp only the result. If turning back at once from a limit is to be kept, start again from the limit only once both fingers' moves of a frame are in.      Add a test that fails today: at zoom 2, move both fingers the same way by the same amount, in several steps, once to the left and once to the right, and assert that the zoom is still 2 and the point between the fingers is still between them. The same at the smallest zoom is worth a row. The existing limit test only moves the fingers symmetrically apart and together, and the pan row of the first test never touches a limit, so neither sees this. - unverified: The drift at a limit was worked out, not run   `look` has no touch input and this step may not add a test, so the two-finger drift at a limit comes from following `onMove`, `pinch` and `clamp` by hand. The numbers assume finger 1's `pointermove` comes first; with the other order the drift is in the opposite direction. - unverified: No real phone or Safari, and pinch clicks are made up   The pinch was tried only through `Input.dispatchTouchEvent` in headless Edge or Chrome. That browser makes no click after two fingers, so `No_click_from_a_pinch_reaches_a_mark_and_the_next_tap_does` calls `click()` on the mark itself. Whether a phone's own click after a pinch comes in the order the test assumes is not shown. - follow-up: The page's manual does not mention the pinch   `docs/salon/manual/page.md` speaks of leaving a scene by zooming the plane out (about line 320) and of a view kept until you pan or zoom (about line 349), but not of two fingers. The author could not write docs and gave the sentences to add in the last message of `implement`. | 110546 |  |
| review | 2 | claude-opus-5-6 (high) | failed: Declined while it was paused, by cowtrix. | 0 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `758FC2A2AAB7693E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,028 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 7, `list_files` 1, `test` 8, `report` 2, `delete` 1, `build` 1, 1 refused
- review attempt 1: `read_file` 5, `search_files` 6, `test` 2, `build` 1
- review attempt 2: `read_file` 3, `search_files` 2, `test` 1

## Escalations

- review: No loop to retry
- review: Declined while it was paused, by cowtrix.

## What the human did

- after review escalated, had review run again: Mend the review's one finding in pinch() of src/Salon.UI/wwwroot/plane.js. At a zoom limit, moving both fingers the same way must not change the zoom, whichever finger's move arrives first. The zoom must depend on where both fingers are and not on the order of their moves, and only the result is clamped. Turning back at once after a limit is to be kept if it can be had without that fault. Start again when the set of fingers changes. Add the tests the review names: at the largest and at the smallest zoom, move both fingers the same way by the same amount in several steps, once to the left and once to the right, and assert that the zoom is unchanged and that the point between the fingers stays between them. Check that such a pan is not reported as zooming out, so that it neither lets go of the selection nor leaves the scene. Change nothing else.
- declined the task: SAL-PR-64 takes its place: this task's workflow has no way back to the author, so the review's finding could not be mended here.

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 6 min in all to start or for the machine's resources
- stopped: review attempt 1: escalated: "No loop to retry"
- waited: review attempt 1: the escalation stood 12 min until it was acted on
- stopped: review attempt 2: escalated: "Declined while it was paused, by cowtrix."
- waited: review attempt 2: the escalation stood under a minute until it was acted on

## Files reported changed

- `src/Salon.Engine/HeadlessBrowser.cs`
- `src/Salon.UI/Plane/Plane.razor`
- `src/Salon.UI/wwwroot/plane.js`
- `tests/Salon.Engine.Tests/Scripts/PlanePinchTests.cs`
