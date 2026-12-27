---
task: 20261228-0123-reviewed
address: SAL-TK-1057
workflow: reviewed
stopped: gate
started: 2026-12-27T14:23:06Z
ended: 2026-12-27T14:52:41Z
branch: sal/tk-1057
base: 8b012b3b06345a19dfd6875f54df4dc433a9c4aa
tokens: 172050
by-model: claude-opus-5-6=50183, claude-sonnet-5-6=71684
budget: 0
---

# Task 20261228-0123-reviewed

## Task

> The person reported (feedback 8, 2026-12-27): "Selecting the feedback button to submit feedback always puts that button as the focused and recorded element." The feedback dialog of salon's page records where the person was, including the focused element, so that a reader of the feedback knows what it is about. The feedback button itself says nothing about that.
>
> The cause, by reading `src/Salon.UI/wwwroot/feedback.js`:
> - `read(byButton)` records `focus: describe(document.activeElement)`.
> - `back(button)` gives the focus to the button when the dialog closes, unless the key opened it from somewhere else. So the next press of the button finds the button focused already and records it.
> - A press by Enter or Space always has the focus on the button, and `held.click` reads the place then.
> - `held.key` (Alt+Shift+F) reads the place too, and records the button where the button has the focus.
> Confirm this by a failing test before you change it.
>
> Wanted:
> 1. The feedback button is never recorded as the focused element, whether the dialog is opened by pointer, by Enter or Space on the button, or by Alt+Shift+F.
> 2. Where the button has the focus, the place records the element that had the focus before the button did, if it is still on the page. Otherwise it records no focused element, as when nothing has the focus. An element inside the feedback dialog is never recorded as that earlier focus.
> 3. Where the focus goes when the dialog closes stays as it is, for keyboard users: back to where the key was pressed, or to the button.
> 4. What else the place records is unchanged, and so are the draft, the pictures and the marked areas. A listener that is added is removed in `stop`.
>
> Tests in `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`, which run the script in a browser:
> - open by the button, close, and open by the button again: the button is not the recorded focus;
> - focus an element, move to the button by keyboard and open by Enter: that element is recorded;
> - the same with the element removed from the page before the press: no focus is recorded;
> - Alt+Shift+F while the button has the focus: the button is not recorded.
> The present test that the place holds the focus as it was before the press still passes.
>
> It is done when these tests pass. The manual (`docs/salon/manual/page.md`, "Give feedback") says that the focused element is recorded, which stays true, so it needs no change.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The feedback button is no longer recorded as the focused element, whether the dialog is opened by pointer, Enter or Space, or Alt+Shift+F. All 47 tests in `FeedbackScriptTests` pass, run in the browser.  **Cause:** as the task described. Before changing the script I wrote five tests, and all five failed with the button recorded as the focus.  **Change** (`src/Salon.UI/wwwroot/feedback.js`): - A `focusout` listener notes which element gave the button its focus, and forgets it when the focus leaves the button. `stop` removes the listener. - While the button has the focus, the place records that element if it is still on the page and outside the feedback dialog. Otherwise it records no focus. - Where the focus goes when the dialog closes is unchanged, as is everything else the place records.  **Tests** (`FeedbackScriptTests.cs`): they cover the four cases you listed, plus focus moving to the button from inside the dialog. The test page's `server` stand-in is now on `window`, so a test can open the dialog after a click as the component does.  **One behaviour to know about:** after the dialog closes and hands the focus back to the button, pressing it again records no focused element. It does not record what was focused before the first opening, because the focus passed through the dialog in between.  **Not verified:** - No test covers switching to another window and back while the button has the focus. To check it, click into the message box, Tab to the Feedback button, switch away and back, then press Enter. The dialog should list the message box as the focus. - Space has no test of its own; it goes through the same click handler as Enter.  The manual needs no change. | 71684 | 121934a7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Switching windows while the button has the focus   `held.moved` in `src/Salon.UI/wwwroot/feedback.js` keeps the earlier element when the window, and not the button, loses the focus (`document.activeElement !== button`). By reading, this is right, but no test covers it and `look` cannot switch windows. To check: click into the message box, press Tab until the Feedback button has the focus, switch to another window and back with Alt+Tab, then press Enter. Under Recorded, Focus should name what had the focus just before the button, and not be missing. | 100366 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,029 tests passed

## Tool calls

- implement attempt 1: `read_file` 2, `test` 3
- review attempt 1: `read_file` 6, `test` 1, `search_files` 4, `build` 1, `look` 1

## Friction

- waited: 16 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Switching windows while the button has the focus   `held.moved` in `src/Salon.UI/wwwroot/feedback.js` keeps the earlier element when the window, and not the button, loses the focus (`document.activeElement !== button`). By reading, this is right, but no test covers it and `look` cannot switch windows. To check: click into the message box, press Tab until the Feedback button has the focus, switch to another window and back with Alt+Tab, then press Enter. Under Recorded, Focus should name what had the focus just before the button, and not be missing."

## Files reported changed

- `src/Salon.UI/wwwroot/feedback.js`
- `tests/Salon.Engine.Tests/Scripts/FeedbackScriptTests.cs`
