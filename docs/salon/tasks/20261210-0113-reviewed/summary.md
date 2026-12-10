---
task: 20261210-0113-reviewed
address: SAL-TK-259
workflow: reviewed
steps: SAL-PL-21c
stopped: reviewed
started: 2026-12-09T14:13:57Z
ended: 2026-12-09T14:32:49Z
branch: sal/tk-259
base: bf3d63ec7f6a0c5fe7753752ca9098678d645cae
tokens: 257628
by-model: claude-opus-5-5=64945, claude-sonnet-5-5=127738
budget: 0
---

# Task 20261210-0113-reviewed

## Task

> Plan SAL-PL-21 (docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md) cuts salon's tests to those that earn their place. This step replaces tests that quote the page's scripts as text with tests that RUN them. Read the plan's parts "The ten questions", "What stays, though it looks like a pin" and "How a deletion is checked".
>
> Do:
> 1. In tests/Salon.Engine.Tests/Scripts/ (scripts run in a browser, SAL-PL-16; follow the existing tests there for how a page and browser are driven), add tests that run `chat.js` and `tooltip.js` in the browser. First read the tests in tests/Salon.UI.Tests/ChatTests.cs (and any for tooltip.js, found by search for "tooltip.js") that quote those scripts as text; the new tests cover what those claim, as behaviour a person sees or does. Also a test that the `data-jump` markup the component writes (render it) is what `chat.js` acts on (clicking/using it does the jump).
> 2. Then remove the quoting tests from ChatTests.cs and any like them for tooltip.js, as "How a deletion is checked" says: each removed test by file and name, the question number, and the new test that now catches the fault. Keep markup that a script or screen reader depends on (data-enter-sends, data-bar-open, data-bar-close, textarea.bar-input, data-passage, aria-*), asserted once, with a line in the test saying what depends on it. Do not remove a test whose behaviour the new tests do not hold.
> 3. In SkinSeamTests (tests/Salon.UI.Tests/SkinContractTests.cs) add a test that no file of src/Salon.UI outside Plane/, other than Pages/PlanePage.razor, names `Salon.UI.Plane`; it must check it found the files (a scan that found nothing fails). Keep the existing word list.
> Leave tests/Salon.Eval.Tests and src/Salon.Eval alone.
>
> Done when `build` and `test` pass, the new Engine script tests are run through the `test` tool's selection (they are not in the first tier), and your last message lists removals/stand-ins and counts before/after by tier ([Fact]/[Theory]/[InlineData] by source search; first tier total from `test`).
>
> The step's line, as the user approved it: **Run the page's other scripts.** New tests in `tests/Salon.Engine.Tests/Scripts/` run `chat.js` and `tooltip.js` in the browser and cover what the tests that quote those scripts as text claim, and that the `data-jump` markup the component writes is what `chat.js` acts on. The quoting tests in `tests/Salon.UI.Tests/ChatTests.cs`, and any like them for `tooltip.js`, are then removed as "How a deletion is checked" says. `SkinSeamTests` gains a test that no file of `src/Salon.UI` outside `Plane/`, other than `Pages/PlanePage.razor`, names `Salon.UI.Plane`.
>
> This is step SAL-PL-21c of the plan in docs/salon/plans/SAL-PL-21-tests-that-earn-their-place.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `chat.js` and `tooltip.js` now have tests that run them in the browser, the three quoting tests are removed, and `SkinSeamTests` has its new test. `build` passes and the first tier passes with 7738 tests. I also ran the new and changed Engine script classes through the `test` selection, and they pass (26 tests). I did not run the other `process`-tier classes.  ## Added - **`ChatScriptTests.cs`** runs `chat.js` on a fixture page:   - Enter sends once, Shift+Enter makes a new line, and a blank box (3 rows) sends nothing.   - Enter while composing is left to the browser.   - A box not marked `data-enter-sends` keeps Enter as a new line.   - Scrolled-away is set above 40 and cleared at 0.   - The jump control scrolls to the top, and a click elsewhere does not.   - Starting twice acts as starting once. - **`ChatPageTests.cs`** holds the `data-jump` test, run on the component's own markup. It serves the `questions` scene, docks the conversation in the bar's panel, scrolls it away, and clicks "Go to the newest". The `loops` scene has no conversation, so `MockPageServer` takes an optional scene and is no longer `sealed`. This adds a `QuestionsPageServer` fixture. - **`TooltipScriptTests`** gains a test that a shown tip sits next to its element and inside the window. It stands in for the removed test's `.tooltip` stylesheet check. - **`SkinSeamTests`** gains `Only_the_plane_page_outside_the_plane_names_its_namespace`, which checks it found `PlanePage.razor` and `WorldFrame.razor` before scanning for `Salon.UI.Plane`. The existing word list is untouched.  ## Removed \| Test \| Question \| Now caught by \| \|---\|---\|---\| \| `ChatTests.The_script_sends_on_enter_without_shift_or_composing_and_tells_when_the_list_is_scrolled_away` \| 7 \| `ChatScriptTests` (Enter, Shift+Enter, scrolled-away and jump tests) and `ChatPageTests` \| \| `ChatTests.The_script_tells_scrolled_away_by_a_positive_position_starts_a_section_once_and_sends_only_what_is_not_blank` \| 7 \| `ChatScriptTests`: the 40/41 threshold test, `Starting_twice_does_what_starting_once_does`, and the blank-box theory \| \| `TooltipTests.The_script_and_the_styles_exist_for_the_tooltip` (in class `NoNativeTitleTests`) \| 1 and 7 \| The `TooltipScriptTests` tests (a missing `start` makes the page throw) and the new placement test for the stylesheet half \|  I kept the other `ChatTests` tests. The `data-enter-sends` markup test now carries a line saying `chat.js` depends on it, and the test that the script is imported once and started with its section stays.  I dropped the `keyCode: 229` composing row from the new tests. `chat.js` only checks `isComposing`, so that row would have claimed behaviour the script doesn't have.  ## Counts \| Tier \| Before \| After \| \|---\|---\|---\| \| First \| 7740 \| 7738 \| \| `process` \| – \| +8 `[Fact]`, +1 `[Theory]` with 3 rows \| \| `slow` \| no change \| no change \| \| `live` \| no change \| no change \|  The first-tier "before" is the "after" plus the 3 removed tests minus the 1 added. I did not count the `process` baseline by source search, only the change.  No package or project references were added. | 127738 | 113c8d7c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - What the new tests cover. Everything the two removed tests in `ChatTests.cs` that quoted `chat.js` claimed is now caught by a test that runs the script (`tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`). Enter sends; Shift+Enter makes a new line; Enter while composing sends nothing; a box not marked `data-enter-sends` keeps Enter as a new line; a blank box sends nothing (3 rows); `scrolled-away` turns on above 40 and off at 0, tried at 40 and 41; the jump control scrolls the list back to the newest and a click elsewhere does not; starting twice sends once. - The `data-jump` markup. `ChatPageTests` serves the built salon with the `questions` scene and clicks the conversation's own 'Go to the newest' button. In `ConversationView.razor:99` that button has no Blazor handler, so the jump can only be `chat.js` acting on `data-jump`. - The tooltip removal. `TooltipTests.The_script_and_the_styles_exist_for_the_tooltip` is replaced by `A_shown_tip_is_drawn_by_the_stylesheet_next_to_its_element_and_within_the_window`. If the `.tooltip` rule (`position: fixed`) were gone, the tip would sit at the foot of the body, far from the button, and the test would fail. If `tooltip.js` were gone, the page would never start and every tooltip test would fail. - Markup kept. The `data-enter-sends` assertion stays in `ChatTests.cs`, with a comment saying `chat.js` depends on it. - Minor: the new `SkinSeamTests.Only_the_plane_page_outside_the_plane_names_its_namespace` (`tests/Salon.UI.Tests/SkinContractTests.cs`) looks only at `.cs` and `.razor` files, although `Outside()` also lists `.css`, `.js` and `.html`. Only C# and Razor can name the namespace, so the behaviour holds, but it reads narrower than 'no file'. It does check that it found `PlanePage.razor` and `WorldFrame.razor`, so a scan that finds nothing fails. The existing word list is unchanged. - Plan document: step c is ticked by SAL-TK-259 and the code builds the whole step. - Not checked: the removal list and before/after counts by tier belong in the implement step's last message, which is not in the diff and which I could not read. | 129890 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,738 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 4, `look` 1, `plan_step` 1, 1 refused
- review attempt 1: `test` 2

## Friction

- refused: implement attempt 1: `look` refused once: "Give a view: the name of what the project is to serve."
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- What the new tests cover. Everything the two removed tests in `ChatTests.cs` that quoted `chat.js` claimed is now caught by a test that runs the script (`tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`). Enter sends; Shift+Enter makes a new line; Enter while composing sends nothing; a box not marked `data-enter-sends` keeps Enter as a new line; a blank box sends nothing (3 rows); `scrolled-away` turns on above 40 and off at 0, tried at 40 and 41; the jump control scrolls the list back to the newest and a click elsewhere does not; starting twice sends once. - The `data-jump` markup. `ChatPageTests` serves the built salon with the `questions` scene and clicks the conversation's own 'Go to the newest' button. In `ConversationView.razor:99` that button has no Blazor handler, so the jump can only be `chat.js` acting on `data-jump`. - The tooltip removal. `TooltipTests.The_script_and_the_styles_exist_for_the_tooltip` is replaced by `A_shown_tip_is_drawn_by_the_stylesheet_next_to_its_element_and_within_the_window`. If the `.tooltip` rule (`position: fixed`) were gone, the tip would sit at the foot of the body, far from the button, and the test would fail. If `tooltip.js` were gone, the page would never start and every tooltip test would fail. - Markup kept. The `data-enter-sends` assertion stays in `ChatTests.cs`, with a comment saying `chat.js` depends on it. - Minor: the new `SkinSeamTests.Only_the_plane_page_outside_the_plane_names_its_namespace` (`tests/Salon.UI.Tests/SkinContractTests.cs`) looks only at `.cs` and `.razor` files, although `Outside()` also lists `.css`, `.js` and `.html`. Only C# and Razor can name the namespace, so the behaviour holds, but it reads narrower than 'no file'. It does check that it found `PlanePage.razor` and `WorldFrame.razor`, so a scan that finds nothing fails. The existing word list is unchanged. - Plan document: step c is ticked by SAL-TK-259 and the code builds the whole step. - Not checked: the removal list and before/after counts by tier belong in the implement step's last message, which is not in the diff and which I could not read."

## Files reported changed

- `tests/Salon.Engine.Tests/Scripts/ChatPageTests.cs`
- `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`
- `tests/Salon.Engine.Tests/Scripts/MockPageServer.cs`
- `tests/Salon.Engine.Tests/Scripts/MockPageTests.cs`
- `tests/Salon.Engine.Tests/Scripts/TooltipScriptTests.cs`
- `tests/Salon.UI.Tests/ChatTests.cs`
- `tests/Salon.UI.Tests/SkinContractTests.cs`
- `tests/Salon.UI.Tests/TooltipTests.cs`
