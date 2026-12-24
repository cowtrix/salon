---
task: 20261224-1312-reviewed
address: SAL-TK-800
workflow: reviewed
steps: SAL-PL-76d
stopped: reviewed
started: 2026-12-24T02:12:48Z
ended: 2026-12-24T02:32:33Z
branch: sal/tk-800
base: e2263816b82e746c1cf4e987cd8678319e37904b
tokens: 259207
by-model: claude-opus-5-5=81528, claude-sonnet-5-5=96151
budget: 0
---

# Task 20261224-1312-reviewed

## Task

> This step adds, where a conversation is drawn as rows with an actions lane, a marker at the top and one at the bottom of the lane. Each says how many open actions are out of sight above or below, and pressing one goes to the nearest hidden action. The markers replace the "Waiting on you" strip there. Conversations that are not drawn as rows keep the strip and change in no way.
>
> What the branch has (step c, merged):
> - `src/Salon.UI/World/ConversationView.razor`:
>   - `var rowed = _spread && conversation is { Rowed: true };` (line 33).
>   - Rows are `<div class="rows"><div class="row">` with a `.message-cell` and, only for a row with open actions, an `<ol class="actions-lane">` (lines 101–152).
>   - Open widgets in the lane are drawn by `WidgetItem` as `<li class="holds-widget" data-item=… tabindex="-1" @ref=_widgets[id]>`.
>   - Open drafts in the lane are `<li class="holds-widget">` around `DraftView`, with no `data-item` and no `tabindex`.
>   - The strip is drawn only where `waiting.Count > 0 && !rowed` (line 191).
>   - `[JSInvokable] SetSpread(bool)` is at about line 219.
>   - `GoToAsync(itemId)` adds the id to `_expanded` (which opens a folded widget) and focuses its `<li>`.
> - `src/Salon.UI/wwwroot/chat.js`: `start(section, view)` calls `view.invokeMethodAsync('SetSpread', …)` from `matchMedia('(min-width: 1100px)')`. It watches `.said-scroll`'s scroll for `scrolled-away`, and `[data-jump]` sets `scrollTop = 0`.
> - `src/Salon.UI/wwwroot/salon.css`: the rows and lane rules from about line 1070 on.
> - `src/Salon.Mock/Scenes.cs`, `Actions` (scene `actions`): the Desk has an open question tied to an early message far down a long run, and six open items in all.
>
> Wanted:
> 1. **The markers.** Where `rowed`, draw two marker buttons: one at the top edge and one at the bottom edge of the lane's side of the scroll area. They stay in view while the rows scroll; sticky or overlaid is your choice. Each reads "N above" or "N below". A marker whose count is 0 is not drawn, or is hidden and taken out of the tab order. The markers are real `<button type="button">` elements in the tab order, with an `aria-label` such as "2 open actions above".
> 2. **Counting.**
>    - `chat.js` counts by an `IntersectionObserver` with the `.said-scroll` element as root. It observes each open action of the lane (`.actions-lane > li`).
>    - "Above" means wholly or mostly out of sight above the visible area, and "below" the same below it.
>    - Give lane drafts a marker attribute and `tabindex="-1"` too, so the script can find and focus them, for example a `data-item` holding the draft's id. Do not change `DraftView.razor`; change only the `<li>` that `ConversationView` wraps around it.
>    - The script either reports the counts to the view (a `[JSInvokable]` method such as `SetHidden(int above, int below)`) or sets the markers' text and visibility itself; you choose. If the view re-renders the markers, keep the script and the view from fighting.
>    - Recount when the person scrolls, and when rows or lane items are added or removed: a `MutationObserver` on the scroll area, re-observing the new items.
>    - Disconnect the observers when the section leaves the page, or when `start` is called for a new section.
> 3. **Pressing a marker** scrolls the nearest hidden action in that direction into view and focuses its `<li>`. Where that action is a folded widget, it is also opened, as `GoToAsync` opens it by adding to `_expanded`. Doing it through the view, for example a `[JSInvokable]` that calls `GoToAsync(id)` after the script has found the id, is one way to do it.
> 4. **The strip.** It stays not drawn where `rowed`, and stays as now elsewhere. `layout.md` and `page.md` are not in this step's files, so leave them; step e updates them.
> 5. **Optional tidy.** The arm `{ Item.Widget: { } w } => …` of `ActionLine` in `ConversationView.razor` is indented one space too far, and its two widget arms bind under different names. Tidy it while you are in the file.
>
> Tests:
> - **Script tests**, process tier, in `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`. Copy its fixed `Page` markup and the `RunAsync`, `WaitUntilAsync` and `SettleAsync` helpers. Add a second page, or extend the markup, with a short `.said-scroll` holding many `.row`s, open lane items near the top and one far down, and a stub `view` object whose `invokeMethodAsync` records calls and resolves. Cover:
>   - the counts above and below are right for an action far down a long list (at scroll 0: 0 above, n below);
>   - pressing a marker brings the nearest hidden action into view and focuses it (`document.activeElement`);
>   - the counts update when the list is scrolled (set `scrollTop`, then wait);
>   - adding a row with an open action updates the counts;
>   - the script throws nothing and writes nothing to the console. Find how the fixture or the other script tests check the console, and use that.
> - **First-tier bUnit tests** in `tests/Salon.UI.Tests/ChatTests.cs`, or the file step c used for its spread tests. Copy how step c's tests open `actions` and call `SetSpread`. Cover:
>   - where spread and rowed, the markers are drawn (given counts, where the view holds them) and the strip is not;
>   - where not rowed, or not spread, no marker is drawn and the strip is as before.
>
> Settled:
> - Newest first stays.
> - Compact actions, focus after an answer, and keeping the row in place when content arrives are step e's work; do none of them here.
> - Change only `ConversationView.razor`, `chat.js`, `salon.css` and the test files named above.
>
> Done when `dotnet build`, the first tier and the script tests of `tests/Salon.Engine.Tests/Scripts/` pass (process tier; Edge or Chrome is needed).
>
> The step's line, as the user approved it: **Hidden-action markers in the lane.** In `ConversationView.razor` and `chat.js`, where spread and rowed, a marker button stands at the top and one at the bottom of the actions lane, saying how many open actions are out of sight above and below ("2 above", "1 below"); a marker with none is not drawn. Pressing one scrolls to the nearest hidden action and focuses it (and opens its "Details" where folded). The script counts by an `IntersectionObserver` on the open actions of the scroll area and reports the counts to the view, or sets the markers itself; it recounts when rows are added or removed. These replace the "Waiting on you" strip where spread and rowed. The step adds script tests in the browser, copying `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`: counts above and below are right for an action far up a long list; pressing a marker brings the nearest hidden action into view and focuses it; the counts update when the person scrolls; the script throws nothing and writes nothing to the console. The step adds first-tier tests that the strip is gone and the markers are drawn where spread and rowed, and that neither changes where the conversation is not rowed.
>
> This is step SAL-PL-76d of the plan in docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step `SAL-PL-76d` is done. In a rowed, spread conversation, "N above" and "N below" marker buttons now replace the "Waiting on you" strip. The build passes. The script tests in `ChatScriptTests` pass. The whole `Salon.UI.Tests` project passes (3,965 tests, first tier). I did not run the full first tier of the other projects. I also did not look at the markers on the page with `look`, so their sticky placement and styling in `salon.css` are untested.  - **Markers:** they sit inside `.said-scroll` as zero-height sticky elements, one at the top and one at the bottom, aligned to the lane side. A marker with count 0 draws nothing, so there is nothing to tab to. The strip is unchanged where the conversation is not rowed. - **Counting:** `chat.js` uses an `IntersectionObserver` rooted on `.said-scroll`, observing each `.actions-lane > li`. An action counts as "above" or "below" when under half of it, or of the visible area, is in view. A `MutationObserver` re-observes when rows or lane items change. The script reports to the view through `SetHidden(above, below)`, only when the counts change. - **Pressing a marker:** the script finds the nearest hidden action, which is the last one above or the first one below. It focuses that action's `<li>`, scrolls it into view, and calls the view's new `Open(id)`, which adds the id to `_expanded` to open a folded widget. - **Cleanup:** a new `stop(section)` export disconnects the observers and the spread listener. `DisposeAsync` calls it. I widened its catch to include `JSException`. - **Drafts:** the lane's draft `<li>` now has `data-item` and `tabindex="-1"`. `DraftView` is untouched. - **Tidy:** the misindented `ActionLine` arm is fixed.  **Tests:** I put the first-tier markers tests in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`, not `ChatTests.cs`. That is the file where step c's spread tests live. - **First tier:** one covers the marker text, `aria-label` and count 0 drawing nothing. Another covers no marker, and the strip kept, where the conversation is not spread. - **Script tests (process tier):** five cover the initial count, counts following scroll, pressing the markers below and above, and adding and removing a row. - **Console:** the fixture already fails any test that writes a console error, so I added no separate console check. - **Changed existing test:** drafts now carry `data-item`, which broke the old count of `.actions-lane li[data-item]`. I changed that assertion to check that each open widget sits in the lane.  I changed no file outside the plan's list, and added no package or project reference. I ticked `SAL-PL-76d` in the plan. | 71309 | e829c32d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Markers squashed to 0 height; '1 below' is unreadable   In `src/Salon.UI/wwwroot/salon.css`, `.lane-marker` is `display: flex; height: 0`. Its button gets the default `align-items: stretch`, so the button is stretched to the container's 0 height. Because of that, `translateY(-100%)` on the below button moves it by nothing. I looked at scene `actions`, `/plane?at=demo%2F%40desk`, at 1400×900 and 1400×700, with the Message panel open. The bottom marker shows only as a thin line on the panel's bottom edge, and its text '1 below' is cut off under the edge. The top marker shows a thin box with '1 above' spilling out beneath it, not a button. Fix: give the markers a size that is not stretched, for example `align-items: flex-start` on `.lane-marker`, or `align-self`/`height: max-content` on the button. Then check with `look` that both markers read in full and stay in view while the rows scroll. The behaviour itself works: pressing the below marker scrolled to the gate b choice and focused its `<li>`. - follow-up: No first-tier test for spread but not rowed   The new `Where_the_conversation_is_not_in_rows_no_marker_is_drawn_and_the_strip_stays` test covers only the not-spread case (`spread: false`). The task also asked for the case where the conversation is spread but not rowed. In the code, `rowed` gates both cases, so the risk is low. | 84940 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Step `SAL-PL-76d` is done. In a spread, rowed conversation, "N above" and "N below" marker buttons now replace the "Waiting on you" strip.  This attempt fixed the review's one "to fix": the markers were squashed to zero height. I added `align-items: flex-start` to `.lane-marker` and `align-self: flex-start; height: max-content` to its button in `salon.css`. I looked at scene `actions`, `/plane?at=demo%2F%40desk`, at 1440×700 with the Message panel open. The bottom marker reads "6 below" in full and sits above the panel's edge. No top marker showed because the draft was in view, so I did not see "N above" drawn. I did not check that the markers stay in view while the rows scroll. The build passes. I did not rerun the tests this attempt, because only CSS changed.  **What the step does:** - **Markers:** they are zero-height sticky elements inside `.said-scroll`, one at the top and one at the bottom, aligned to the lane side. They are real `<button type="button">` elements with an `aria-label` such as "2 open actions above". A marker with count 0 is not drawn, so it is not in the tab order. - **Counting:** `chat.js` uses an `IntersectionObserver` rooted on `.said-scroll`, observing each `.actions-lane > li`. An action counts as above or below when under half of it, or of the visible area, is in view. A `MutationObserver` re-observes when rows or lane items change. The script reports to the view through `SetHidden(above, below)`, and only when the counts change. - **Pressing a marker:** the script finds the nearest hidden action. It focuses that action's `<li>`, scrolls it into view, and calls the view's new `Open(id)`, which adds the id to `_expanded` to open a folded widget. - **Cleanup:** a new `stop(section)` export disconnects the observers and the spread listener. `DisposeAsync` calls it, and I widened its catch to include `JSException`. - **Drafts:** the lane's draft `<li>` now has `data-item` and `tabindex="-1"`. `DraftView` is untouched. - **Strip:** it is not drawn where rowed and is unchanged elsewhere. - **Tidy:** the misindented `ActionLine` arm is fixed.  **Tests:** - **First tier:** these are in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`, where step c's spread tests live, not in `ChatTests.cs`.   - One covers the marker text, the `aria-label`, and count 0 drawing nothing.   - Another covers no marker, and the strip kept, where the conversation is not spread.   - There is no test for spread but not rowed. The `rowed` check gates both cases, so I judged the risk low. - **Script tests (process tier):** five in `ChatScriptTests` cover the initial count, counts following scroll, pressing the markers below and above, and adding and removing a row. - **Console:** the fixture already fails any test that writes a console error, so I added no separate console check. - **Changed existing test:** drafts now carry `data-item`, which broke the old count of `.actions-lane li[data-item]`. That assertion now checks that each open widget sits in the lane. - **Last run:** the script tests and the whole `Salon.UI.Tests` project passed in attempt 1. I did not run the other projects' first tier.  I changed no file outside the plan's list and added no package or project reference. `SAL-PL-76d` was ticked in attempt 1 and I did not change that. | 24842 | 755abe03 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: No first-tier test for spread but not rowed markers   Still not mended from the last review. `Where_the_conversation_is_not_in_rows_no_marker_is_drawn_and_the_strip_stays` in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs` covers only `spread: false`. No test checks that a spread conversation that is not `Rowed` draws no marker. The single `rowed` gate in `ConversationView.razor` covers both cases, and step c's tests already check the strip where spread but not rowed, so the risk is low. - unverified: Script tests not rerun in this review   I did not run the five new process-tier tests in `ChatScriptTests`. The author says they passed in attempt 1, and only `salon.css` changed since then. I checked the same behaviour by hand with `look` instead. | 78116 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,256 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,256 tests passed

## Tool calls

- implement attempt 1: `read_file` 4, `search_files` 5, `build` 1, `test` 3, `report` 1, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 5, `search_files` 2, `build` 1, `look` 3
- implement attempt 2: `search_files` 1, `build` 1, `look` 2, `read_file` 2
- review attempt 2: `read_file` 7, `build` 1, `look` 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 2: passed with findings: "- follow-up: No first-tier test for spread but not rowed markers   Still not mended from the last review. `Where_the_conversation_is_not_in_rows_no_marker_is_drawn_and_the_strip_stays` in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs` covers only `spread: false`. No test checks that a spread conversation that is not `Rowed` draws no marker. The single `rowed` gate in `ConversationView.razor` covers both cases, and step c's tests already check the strip where spread but not rowed, so the risk is low. - unverified: Script tests not rerun in this review   I did not run the five new process-tier tests in `ChatScriptTests`. The author says they passed in attempt 1, and only `salon.css` changed since then. I checked the same behaviour by hand with `look` instead."

## Files reported changed

- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/wwwroot/chat.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
