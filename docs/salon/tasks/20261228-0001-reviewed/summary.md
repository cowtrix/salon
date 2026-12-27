---
task: 20261228-0001-reviewed
address: SAL-TK-1053
workflow: reviewed
stopped: gate
started: 2026-12-27T13:01:16Z
ended: 2026-12-27T14:32:41Z
branch: sal/tk-1053
base: b4dd4b39e6317fc727ffba1c4f0fd3e55fe6f8a3
tokens: 403820
by-model: claude-opus-5-6=120381, claude-sonnet-5-6=163058
budget: 0
---

# Task 20261228-0001-reviewed

## Task

> ## What is wanted
>
> When keyboard focus opens a tip and the browser scrolls to bring the focused element into view, the tip must stand beside that element after the scroll. Today it is gone.
>
> Seen on the mock scene `usage` at 1280 x 720, with a change that is not merged yet: tabbing to "2.0M" under "This period" opened the tip "2,000,000". Tabbing on to "1.2B" under "By model", which the browser scrolled into view, showed the focus outline and no tip. That change puts the exact figure of a large count only in its tip, so a keyboard user would not see it.
>
> The likely cause, read and not run, is in `src/Salon.UI/wwwroot/tooltip.js`: `focus` reveals the tip on `focusin`, and then `scroll`, which only calls `hide`, runs for the scroll that the same focus caused. Confirm this first with a test that fails on the script as it is.
>
> ## What must hold
>
> - After a scroll that the focus itself caused, the tip is shown, has the element's words, describes the element through `aria-describedby`, and is placed beside where the element now is. This holds whether the window scrolls or a scrolling box inside the page does.
> - A scroll that the person makes hides a tip as it does now: by wheel, by a key such as End or Page Down, by dragging a scroll bar and by touch. This also holds for a tip that focus opened, and right after a focus that scrolled.
> - A focus that causes no scroll must leave nothing behind that lets a later scroll keep the tip. A scroll bar can move with no key, wheel or pointer event on the page, so do not rely on such an event alone to end the allowance.
> - A tip opened by hover or by a long press is hidden by any scroll, as now.
> - Escape, a press, a click, a blur and a resize hide a tip as now.
>
> How the script tells the two scrolls apart is yours to settle. Say in the account what you chose and which case it could still judge wrongly.
>
> ## Where to start
>
> - `src/Salon.UI/wwwroot/tooltip.js`: `focus`, `scroll`, `reveal`, `hide`, and `place`, which puts the tip beside its element again. `focus` has a second path: an element with `aria-activedescendant`, such as the plane, goes through `follow`. Check that a focus which scrolls such an element into view behaves the same.
> - `tests/Salon.Engine.Tests/Scripts/TooltipScriptTests.cs`: copy its page, `RunAsync`, `TabToAsync` and `said`. `A_shown_tip_is_drawn_by_the_stylesheet_next_to_its_element_and_within_the_window` shows how to assert the place. Give the new tests a tall page of their own, so that the present tests keep theirs.
> - `BrowserTab` in `src/Salon.Engine/HeadlessBrowser.cs`, which the tests drive: `PressAsync`, `WheelAsync`, `HoverAsync` and `TouchAsync`. `PlanePinchTests.cs` in the same test folder shows touch.
>
> ## Tests
>
> - Tab to an element out of view, in the window and in a scrolling box: wait until the scroll has happened, then assert the words, the description and the place.
> - After such a focus, a wheel turn and the key End each hide the tip.
> - After a focus that scrolled nothing, a later scroll set by script, which stands for a dragged scroll bar, hides the tip.
> - A tip opened by hover is hidden by a scroll.
> - A touch scroll hides a tip, if the headless browser can make one. If it cannot, say so and say what you read in its place.
>
> A scroll event comes after the scroll itself. Wait for the event and for what follows it, so that a test cannot pass before the script has heard the scroll.
>
> These tests carry the trait `Tier=process`, which no check of this task runs. The author and the reviewer must therefore run `TooltipScriptTests` and `FeedbackScriptTests`, which loads the same script, themselves. The account gives their results, and says which new tests failed on the old script.
>
> ## Outside this task
>
> What a tip says, its delays and its looks, and how large counts are drawn.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A tip opened by keyboard focus now stays beside its element after the scroll that the focus causes. `TooltipScriptTests` and `FeedbackScriptTests` pass, 47 of 47, with the process tier included.  **Cause.** It was as you suspected. On the unchanged script, the new tests for the window, a scrolling box and the plane-like element all ended with the tip hidden.  **What I chose** (in `src/Salon.UI/wwwroot/tooltip.js`): - **Telling the scrolls apart:** a scroll heard within two animation frames of the focus moves the tip with its element. Any later scroll hides it. A key or a press ends the wait early, and a wheel turn hides the tip directly. The frames end the wait by themselves, so a focus that scrolls nothing leaves nothing behind. - **Resting mouse pointer:** I found a second way the tip was lost. When the focus scrolled the page under a resting pointer, the browser sent `pointerout` before the `scroll` event, and that hid the keyboard's tip. The script now ignores such events until the pointer really moves. - **Resize:** it now calls `hide` directly, since `scroll` no longer always hides.  **Cases it could still judge wrongly:** - A scroll you make within about two frames of a keyboard focus, with no key, wheel or press (such as a scroll bar already being dragged), keeps the tip and moves it. - An animated focus scroll lasting longer than two frames would still lose the tip. I found no `scroll-behavior` setting in `src/Salon.UI` that would cause one. - If the script has never seen the pointer move since the page loaded, a resting pointer can still hide the tip.  **Tests.** - **Failed on the old script:** the three cases of `A_tip_that_focus_opened_stays_beside_its_element_through_the_scroll_the_focus_made` (window, box, plane), and `A_pointer_left_resting_does_not_take_the_tip_when_the_focus_scrolls_the_page_under_it`. - **Passed on the old script:** the wheel, End, scroll bar, hover and touch tests. They guard behaviour that must not change. - **Touch:** the headless browser does make a touch scroll, so that case is tested for real.  **Not verified.** I did not try the `usage` scene, because the change that puts figures in tips is not merged here. The plane was tested with a stand-in element, not the real plane. A run of a few first-tier guard tests never got a turn in the machine's queue; the `check` step runs them. | 116317 | d95f14f8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: ScrollAsync can count the setup's scroll, not the Tab's   tests/Salon.Engine.Tests/Scripts/TooltipScriptTests.cs. `ScrollAsync(tab, () => TabToAsync(tab, "far"))` reads `scrolls`, then waits for any higher count. But TabToAsync first focuses the element before the target by script, and that focus scrolls too: for `far` it is `boxed`, which scrolls #box; for `plane` it is `far`, which scrolls the window. The page counts captured scrolls of both. If the Tab arrives some four frames or more (about 65 ms) after the script focus, as it can when the machine is busy, `scrolls > heard` is already true from the setup's scroll, and the test goes on before the script has heard the Tab's scroll.      Consequences, found by reading (the tests passed in both of my runs):   - `A_tip_that_focus_opened_stays_beside_...` for `far` and `plane` can read `said` before the Tab's scroll event, so it can pass on the old script. The task asks for a wait that makes this impossible. In the `plane` case `scrollY > 0` is no guard either, as the setup already scrolled the window.   - The `scroll bar` case of `A_scroll_after_the_one_the_focus_made_hides_the_tip` can call `scrollBy` while the focus's two frames are still running. The script then rightly keeps the tip and the test fails on correct code. AGENTS.md: a test fails only where the code is wrong, on a busy machine too.      Mend: make the setup scroll nothing, for example `.focus({ preventScroll: true })` in TabToAsync, as PlaneStopTests and PlanePointerTests do. Then the only scroll counted is the Tab's.      `A_key_that_scrolls_right_after_a_focus_that_scrolled_hides_the_tip` has a smaller gap of the same kind. The count may be met by the focus's scroll, and `scrollY` may be at the end before the End key's scroll event has been sent. Await `fewFrames()` after the wait for the end of the page, before reading `said`. - follow-up: A pointer not yet moved since load can still take the tip   src/Salon.UI/wwwroot/tooltip.js, `unmoved`. `pointer` is set only by `pointermove`, so it is '' until the first move. After a reload with the mouse resting on a hinted element, a Tab that scrolls the page sends a pointerout whose spot is not '', and `out` hides the keyboard's tip. The author names this case. Counting an unknown spot as unmoved while `settling \|\| carried` might close it, but then a first real move straight off an element would be ignored too, so it needs a choice. Read, not run. - unverified: The usage scene's "1.2B" was not tried   The change that puts exact figures in tips on the scene `usage` is not merged here. Once both are merged, open `usage` at 1280 x 720 and Tab from "2.0M" under "This period" to "1.2B" under "By model". Expect the exact figure in a tip beside "1.2B" after the page scrolls. The same behaviour was seen to work on the scene `plans` at 1280 x 400: Tab from "Why" to "Budget" scrolled the plan's panel, and the tip "Weighted tokens" stood just above "Budget". | 159512 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: A tip opened by keyboard focus now stays beside its element after the scroll that the focus causes. `TooltipScriptTests` and `FeedbackScriptTests` passed 47 of 47 in two runs in a row, with the process tier included.  **Cause.** It was as you suspected. On the unchanged script, the new tests for the window, a scrolling box and the plane-like element all ended with the tip hidden.  **What I chose** (in `src/Salon.UI/wwwroot/tooltip.js`): - **Telling the scrolls apart:** a scroll heard within two animation frames of the focus moves the tip with its element. Any later scroll hides it. A key or a press ends the wait early, and a wheel turn hides the tip directly. The wait also ends by itself, so a focus that scrolls nothing leaves nothing behind. - **Resting mouse pointer:** this was a second way to lose the tip. When the focus scrolled the page under a resting pointer, the browser sent `pointerout` before the `scroll` event, which hid the keyboard's tip. The script now ignores such events until the pointer really moves. - **Resize:** it now calls `hide` directly, since `scroll` no longer always hides.  **Cases it could still judge wrongly:** - A scroll made within about two frames of a keyboard focus with no key, wheel or press keeps the tip and moves it. A scroll bar already being dragged is one example. - A focus scroll animated over more than two frames would still lose the tip. I found no `scroll-behavior` setting in `src/Salon.UI` that would cause one. - If the pointer has not moved since the page loaded, a resting pointer can still hide the tip.  **After the review.** - **Setup scroll:** the tests' `TabToAsync` now focuses the starting element without scrolling, so the only scroll a test hears is the one Tab makes. - **End key:** the End test now waits a few more frames before it reads the tip.  **Tests on the old behaviour.** With the changed tests, I temporarily switched off the two new behaviours in the script and ran `TooltipScriptTests`: 4 failed and 18 passed. - **Failed:** the window, box and plane cases of `A_tip_that_focus_opened_stays_beside_its_element_through_the_scroll_the_focus_made`, and `A_pointer_left_resting_does_not_take_the_tip_when_the_focus_scrolls_the_page_under_it`. - **Passed:** the wheel, End, scroll bar, hover and touch tests, which guard behaviour that must not change.  The headless browser does make a touch scroll, so the touch case is tested for real.  **Not verified.** - **`usage` scene:** the change that puts exact figures in tips is not in this worktree. Once both are in one build, open `usage` at 1280 x 720 and Tab from "2.0M" to "1.2B". The exact figure should show in a tip beside "1.2B" after the page scrolls. - **The real plane:** my tests use a stand-in element with `aria-activedescendant`. | 46741 | 68197a27 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The usage scene's "1.2B" was not tried   The change that puts exact figures in tips on the scene `usage` is not merged here. Once both are in one build, open `usage` at 1280 x 720 and Tab from "2.0M" under "This period" to "1.2B" under "By model". Expect the exact figure in a tip beside "1.2B" after the page scrolls. On the scene `plans` at 1280 x 400 the last review saw the same behaviour work, and tooltip.js has not changed since; that look was not repeated in this review, as it was still waiting in the machine's queue after 5 minutes. - follow-up: A pointer not yet moved since load can still take the tip   src/Salon.UI/wwwroot/tooltip.js, `unmoved`. `pointer` is '' until the first `pointermove`. After a reload with the mouse resting on a hinted element, a Tab that scrolls the page sends a pointerout whose spot is not '', and `out` hides the keyboard's tip. The author names this case in the account. Counting an unknown spot as unmoved while `settling \|\| carried` might close it, but would also ignore a first real move straight off an element, so it needs a choice. Read, not run. | 81250 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,996 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,996 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 5, `list_files` 1, `test` 10, `report` 1
- review attempt 1: `read_file` 5, `test` 2, `search_files` 9, `build` 1, `look` 2, 1 refused
- implement attempt 2: `read_file` 2, `test` 5
- review attempt 2: `read_file` 4, `test` 3, `search_files` 2, `look` 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 1 h 0 min in all to start or for the machine's resources
- refused: review attempt 1: `look` refused once: "A call has at most 20 steps; 21 were given."
- review finding: review attempt 2: passed with findings: "- unverified: The usage scene's "1.2B" was not tried   The change that puts exact figures in tips on the scene `usage` is not merged here. Once both are in one build, open `usage` at 1280 x 720 and Tab from "2.0M" under "This period" to "1.2B" under "By model". Expect the exact figure in a tip beside "1.2B" after the page scrolls. On the scene `plans` at 1280 x 400 the last review saw the same behaviour work, and tooltip.js has not changed since; that look was not repeated in this review, as it was still waiting in the machine's queue after 5 minutes. - follow-up: A pointer not yet moved since load can still take the tip   src/Salon.UI/wwwroot/tooltip.js, `unmoved`. `pointer` is '' until the first `pointermove`. After a reload with the mouse resting on a hinted element, a Tab that scrolls the page sends a pointerout whose spot is not '', and `out` hides the keyboard's tip. The author names this case in the account. Counting an unknown spot as unmoved while `settling || carried` might close it, but would also ignore a first real move straight off an element, so it needs a choice. Read, not run."

## Files reported changed

- `src/Salon.UI/wwwroot/tooltip.js`
- `tests/Salon.Engine.Tests/Scripts/TooltipScriptTests.cs`
