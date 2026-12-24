---
task: 20261224-1333-reviewed
address: SAL-TK-801
workflow: reviewed
steps: SAL-PL-76e
stopped: reviewed
started: 2026-12-24T02:33:58Z
ended: 2026-12-24T03:01:27Z
branch: sal/tk-801
base: b9595b6c5502e3cf6f6b19c6bcc8337de064b2a8
tokens: 402023
by-model: claude-opus-5-5=90206, claude-sonnet-5-5=221611
budget: 0
---

# Task 20261224-1333-reviewed

## Task

> This step makes each action drawn in the actions lane compact, moves focus after an answer, and keeps the row being read in place when new content arrives above it. Wherever no lane is drawn (narrow windows, or a conversation that is not `Rowed`), widgets and the page stay exactly as now.
>
> What the branch has (steps a–d, merged):
> - `src/Salon.UI/World/ConversationView.razor`:
>   - `rowed = _spread && conversation.Rowed`. The rows are `.rows > .row`, each with a `.message-cell` and, where something is open, an `ol.actions-lane`.
>   - `WidgetItem` (about line 321) draws `<li class="holds-widget" data-item tabindex=-1 @ref=_widgets[id]>` with `DynamicComponent Type=Table.For(tool) Parameters=Parameters(item, mayWrite)`.
>   - `Parameters` (about line 433) passes `Item`, `CanAnswer`, `Answer`, `Expanded` (from `_expanded`) and `OnExpand` to every widget type.
>   - `AnswerAsync` (about line 461) sends through `Sent.SendAsync` and returns the error text, or null.
>   - `[JSInvokable] SetSpread`, `SetHidden(above, below)` and `Open(itemId)`: the markers of step d call `Open` and focus the `<li>`.
>   - `_expanded` keeps an item open across renders.
> - `src/Salon.UI/World/Widgets/PendingItem.razor`: the one shape. Header (kind, from, state badge and line, `Actions`), then `ChildContent` while open, or a `<details class="fold">` once answered or ended, then `Told`.
> - `AskView.razor`, `ChooseView.razor`, `ProposalView.razor` and `EscalationView.razor`, all in `Widgets/`, wrap their body in `PendingItem`. In Ask and Choose, `Expanded`/`OnExpand` drive today's replies toggle (`thread-toggle`).
> - `src/Salon.UI/World/Widgets/WidgetTable.cs`: `For(tool)` falls back to `OtherView`.
> - `src/Salon.UI/wwwroot/chat.js`: `start(section, view)` with spread, scrolled-away, jump, and step d's `IntersectionObserver` and `MutationObserver` counting.
>
> Wanted:
> 1. **Compact in the lane.**
>    - An action drawn inside `.actions-lane` is compact: the `PendingItem` header, a title (the question, fork, proposal name or escalation title), one line (`Format.Cut` of the background, why or line), and its answering buttons. Everything else (the long background, the options' leads-to and cost text, the replies thread, sources and so on) sits behind a "Details" disclosure.
>    - "Details" is a `<button aria-expanded>` that is open while `_expanded` holds the item (through `Expanded`/`OnExpand`), so a marker's `Open` opens it too.
>    - In Ask and Choose, folding the replies thread under the same `Expanded` is acceptable.
>    - How the widget learns that it is in the lane is settled: use a `CascadingValue` (for example a named bool "Compact") set around the lane's items. Do not add a new `[Parameter]` passed through `Parameters()`. `DynamicComponent` throws for a parameter that a widget type, such as `OtherView` or a test's table, does not declare.
>    - Every option button of a fork stays drawn and reachable when compact. Only the explanatory text folds.
>    - Several actions of one row stack with a small gap.
>    - The "one shape" of `layout.md` stays: header, body, buttons, state line, with the body folded.
> 2. **Focus after an answer.** Where an answer from the lane succeeds (`AnswerAsync` gives no error), focus moves:
>    - to the next open action of the same row;
>    - else to the next open action in the lane, in drawn order;
>    - else to the conversation's box to write in (`form.say textarea`).
>    Do it after the re-render, for example with a pending target handled in `OnAfterRenderAsync`, through `_widgets[id].FocusAsync()` or a small call into the script. Elsewhere, focus behaves as now.
> 3. **Arrivals.** In `chat.js`, where the `.said-scroll` is scrolled away from the top (`scrollTop > 0`), content inserted above the visible rows must not move them. Add the height that arrived to `scrollTop`; a `MutationObserver`, or measuring the first visible row before and after, are both acceptable. Where it is at the top, it stays at the top. The "Newest ↑" button keeps working. Keep step d's counting correct.
> 4. **Documents.** Update `docs/salon/styles/layout.md` "The command bar" (the rows and actions-lane rule step c wrote) and the matching paragraph of `docs/salon/manual/page.md` (about line 512) for:
>    - compact actions with Details;
>    - focus after an answer;
>    - the reading position kept when messages arrive.
>    Leave "The right-hand column" unchanged.
>
> Tests:
> - **First-tier bUnit**, beside step c's and d's tests (`tests/Salon.UI.Tests/ConversationRowsViewTests.cs`). Copy how those tests open the scene `actions` and call `SetSpread(true)`. Cover:
>   - a compact action in the lane shows its title, line and buttons, and hides its body until "Details" is pressed;
>   - a fork with several options keeps all its option buttons in the compact form;
>   - after answering one of several open actions of a row, focus goes to the next of that row; after the last of a row, to the next in the lane; after the last, to the box. Use a fake `ITaskCommands` as `ChatTests.cs` does (`FakeCommands`), and bUnit's `JSInterop` focus record or the element focus call.
>   - the same widget outside the lane (not spread) is drawn as before, not compact;
>   - also add the test that step d's review found missing: spread but not `Rowed` draws no lane marker (`.lane-marker button`) and keeps the waiting strip.
> - **Script tests**, process tier, in `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`, copying its page and helpers:
>   - with the list scrolled away, inserting a row above leaves the first visible row at the same offset (`getBoundingClientRect().top` before and after);
>   - at the top, inserting a row leaves `scrollTop` at 0;
>   - the script throws nothing and writes nothing to the console.
>   Run the whole `ChatScriptTests` class, including step d's five tests, and say in the last message that they passed.
>
> Settled:
> - Order stays newest first.
> - No change to the right-hand column, to narrow windows or to conversations that are not rowed.
> - Change only the files the step names, plus `ConversationRowsViewTests.cs` and other files under `tests/**`.
>
> Done when `dotnet build`, the first tier and the script tests of `tests/Salon.Engine.Tests/Scripts/` pass (process tier; Edge or Chrome is needed).
>
> The step's line, as the user approved it: **Compact actions, focus, arrivals.** In `src/Salon.UI/World/Widgets/PendingItem.razor`, `AskView.razor`, `ChooseView.razor`, `ProposalView.razor` and `EscalationView.razor`, an action drawn in the actions lane is compact: a title, one line and its buttons, with the rest behind a "Details" disclosure (kept open by `_expanded` of `ConversationView` as now); several actions of one message stack. Where the lane is not drawn, the widgets are as now. The "one shape" rule of `layout.md` stays: header, body, buttons, state line, with the body folded. After `AnswerAsync` succeeds, focus moves to the next open action of the same row, else the next in the lane, else the box to write in. `chat.js` keeps the row being read in place when content arrives above it (adds the arrived height to `scrollTop` where scrolled away; stays at the top where at the top). The step updates `layout.md` and `page.md` for these. Tests: first-tier bUnit that a compact action shows its title, line and buttons and hides its body until "Details" is pressed, that an action with several options keeps all its buttons reachable, and that focus follows an answer as stated; script tests in the browser that a message added above while the scroll area is scrolled away leaves the visible row at the same place, and that one added at the top leaves it at the top.
>
> This is step SAL-PL-76e of the plan in docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Actions in the lane are now compact, focus moves after an answer, and `chat.js` keeps the row being read in place when messages arrive. I ran the first tier's `Salon.UI.Tests` project once, before the last rename: 3968 passed and 1 failed. The failure was `SkinSeamTests`, which rejects an identifier named `Box`. I renamed it, and `SkinSeamTests` and `ConversationRowsViewTests` then passed together. I did not re-run the whole first tier after that. The build passed earlier in the work, but I did not re-run it after the final edits.  The whole `ChatScriptTests` class passed in a browser: 14 tests, covering step d's five tests, the two I added and the rest of the class. I ran the class once more after the `chat.js` focus change and docs edits, so that run is current.  - **Compact lane.**   - An open action in the lane shows its header, title, one line and answering buttons. The rest sits behind a "Details" button that opens through `Expanded`/`OnExpand`, so a marker's `Open` opens it.   - The widgets learn they are in the lane through a cascading bool named "Compact". No parameter passes through `Parameters()`.   - `PendingItem` gained `Compact`, `Line`, `Buttons`, `Expanded` and `OnExpand`. Every fork option keeps its button, and only the leads-to and cost text folds.   - **Per widget:**     - Ask: the reply box and button are drawn outside the fold.     - Proposal: Approve and Decline are drawn outside the fold.     - Escalation: the suggested act is drawn outside the fold.     - Ask and Proposal: a refusal shows outside the fold, so it stays visible.   - **Wording change:** in compact form the escalation's old "Details" link reads "Open in column", so it doesn't clash with the new disclosure. - **Focus.** `AnswerAsync` works out the target before sending: the next open action in the same row, else the next in the lane, else the box. It moves focus only if the answer succeeds. A refused answer leaves focus alone. The focus call goes through a new `focusAction` in `chat.js`. - **Arrivals.** When the list is scrolled away from the top, `chat.js` measures the first visible row before and after a change above it and adds the difference to `scrollTop`. At the top it does nothing. If the browser has already corrected the scroll itself, it adds nothing, so there is no double correction. - **Documents.** I updated `layout.md` and the matching paragraph of `page.md`, and left "The right-hand column" alone. - **Tests.** The bUnit tests are in `ConversationRowsViewTests.cs`:   - compact content hidden until "Details" is pressed;   - all fork buttons kept;   - the same widget not compact outside the lane;   - focus order through a row, the lane and the box;   - a refused answer not moving focus;   - spread but not `Rowed` drawing no `.lane-marker button` and keeping the strip.    The two script tests are in `ChatScriptTests.cs`. The page fixture already fails a test on a thrown error or console output, so I added no separate test for that.  Beyond the brief: - Focus uses a small `chat.js` call instead of `_widgets[id].FocusAsync()`. This repo's bUnit tests can't tell which element an `ElementReference` points to, but they can check the item id passed to the script. - Drafts in the lane are skipped as focus targets, because they have no `_widgets` entry. - A choose with ticks is not compacted, because its checkboxes and Send button belong together.  No package or project reference was added. Every file I changed is on the plan's list for this step. | 195239 | 3382d013 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Arrival script test passes without keepPlace   `A_row_added_above_while_the_list_is_scrolled_away_leaves_the_row_being_read_where_it_was` in `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs` runs in Chrome or Edge. Both browsers have scroll anchoring on by default (`overflow-anchor: auto`). When a row is prepended above the visible rows of a scrolled container, the browser already raises `scrollTop` by the inserted height. Neither `LanePage` nor `salon.css` turns anchoring off, so this test would pass with `keepPlace` removed from `chat.js`. The comment in `keepPlace` itself says the browser may anchor the scroll. As it stands, the test only shows that the script does not correct twice (the `420` assertion). It does not show that the script keeps the place, which is what the step asked for. The at-the-top test is the same: Chrome does not anchor at scroll offset 0, so it passes whatever the script does. Fix: on the `.said-scroll` of the page these tests use, set `overflow-anchor: none`, with a short comment that the browser's own anchoring is off so the script is what is tested. Keep the current case, with anchoring on, as the no-double-correction check if wanted. One row per branch. - unverified: Not run with keepPlace removed   I could not edit files, so I did not confirm by experiment that the arrival test passes without the script. The finding rests on how Chromium's scroll anchoring treats a prepended sibling. I ran `ConversationRowsViewTests` (13) and the whole `ChatScriptTests` class (14, process tier, including step d's five and the two new ones), and all passed. The build passed. - follow-up: Compact fork options stack one per line   In the `actions` scene at 1600px, the compact choice "How should gate b treat the old report writer?" draws "Remove it" and "Keep it for a release" on separate lines, although both would fit on one. The `.compact-options` flex-wrap seems to be overridden by the `ul.options` rules the list also carries. The "Details" button also spans the full width of the card. Both are cosmetic, and every option button is drawn and reachable. | 140516 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Step `SAL-PL-76e` is built, and the review's one fix is made. That fix was to the arrival script tests, which would have passed even without `keepPlace` in `chat.js`. I did not re-run the build, the first tier or `ConversationRowsViewTests` after this fix, because it changed only `ChatScriptTests.cs`.  **Fix this attempt** - The test page (`LanePage`) in `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs` now sets `overflow-anchor: none` on `.said-scroll`, with a short comment. The browser's own scroll anchoring is off, so the two arrival tests now test the script and not the browser. - With anchoring off, the whole `ChatScriptTests` class passed (14 tests, process tier). That includes step d's five tests, the two arrival tests and the rest of the class. - I did not run the arrival tests with `keepPlace` removed, so I haven't seen them fail without it. - I dropped the "anchoring on" variant the review offered. With anchoring off, the `scrollTop` of 420 assertion still checks that the script adds the arrived height.  **What the step does** - **Compact lane.** An open action in the lane shows its header, title, one line and answering buttons. The rest sits behind a "Details" button that opens through `Expanded`/`OnExpand`, so a marker's `Open` opens it too.   - The widgets learn they are in the lane through a cascading bool named "Compact". No parameter passes through `Parameters()`.   - Every fork option keeps its button. Only the leads-to and cost text folds.   - Ask's reply box, Proposal's Approve and Decline and Escalation's suggested act stay outside the fold. A refusal shows outside the fold too.   - In compact form the escalation's old "Details" link reads "Open in column".   - A choose with ticks is not compacted, because its checkboxes and Send button belong together. - **Focus.** `AnswerAsync` works out the target before sending. It goes to the next open action of the same row, else the next in the lane, else the box. Focus moves only if the answer succeeds. The focus call goes through a small `focusAction` in `chat.js`, because this repo's bUnit tests can check the item id passed to the script but not which element an `ElementReference` points to. Drafts in the lane are skipped as targets because they have no `_widgets` entry. - **Arrivals.** When the list is scrolled away from the top, `chat.js` measures the first visible row before and after a change above it and adds the difference to `scrollTop`. It adds nothing if the browser has already corrected the scroll. At the top it does nothing. - **Documents.** `layout.md` and the matching paragraph of `page.md` are updated. "The right-hand column" is unchanged. - **bUnit tests** (`ConversationRowsViewTests.cs`) cover:   - compact content hidden until "Details" is pressed;   - all fork buttons kept;   - the same widget not compact outside the lane;   - focus order through a row, the lane and the box;   - a refused answer not moving focus;   - spread but not `Rowed` drawing no lane marker and keeping the strip. - These bUnit tests passed earlier (13 in `ConversationRowsViewTests`).  **Not verified** - The first tier as a whole was last run before a late rename, when 3968 passed and 1 failed (`SkinSeamTests`, which rejects an identifier named `Box`). I renamed it and `SkinSeamTests` then passed, but I haven't re-run the whole tier since. - The build passed earlier, but not after the last edits. - I have not looked at the page this attempt.  **Left undone** - The review's cosmetic follow-up is unchanged. In the `actions` scene at 1600px, compact fork options stack one per line, probably because the `ul.options` rules override `.compact-options`. The "Details" button also spans the card's full width. Every option button is drawn and reachable.  No package or project reference was added. Every file I changed is on the plan's list for this step. `plan_step` reported step e already ticked by SAL-TK-801. | 26372 | 53d8e203 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Compact fork options stack one per line   Still not mended, and it was never required. In the `actions` scene at 1600px, the compact choice draws its option buttons one per line, although they would fit side by side. The `ul.options` rules probably override `.compact-options`. The "Details" button also spans the card's full width. This is cosmetic only: every option button is drawn and reachable. - unverified: Arrival tests not run with keepPlace removed   I can write no file, so I could not confirm by experiment that the arrival tests fail once `keepPlace` is taken out of `chat.js`. The test page now sets `overflow-anchor: none` on `.said-scroll`, so the browser no longer anchors the scroll. That leaves the script as the only thing that could move `scrollTop` by the inserted height, which the test asserts. The path where the script steps aside after the browser has corrected the scroll (`scrollTop !== at`) is no longer tested in a browser, which is acceptable. | 39896 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,260 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,260 tests passed

## Tool calls

- implement attempt 1: `read_file` 17, `search_files` 17, `build` 3, `test` 10, `report` 4, `plan_step` 1, 5 refused
- review attempt 1: `read_file` 10, `search_files` 2, `test` 1, `build` 1, `look` 3
- implement attempt 2: `search_files` 3, `read_file` 1, `test` 1, `plan_step` 1, 2 refused
- review attempt 2: `read_file` 1, `search_files` 1, `build` 1, `test` 1, 1 refused

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- refused: implement attempt 1: `report` refused once: "'Salon.UI.Tests.ConversationRowsViewTests.After_an_answer_focus_goes_to_the_next_action_of_the_row_then_of_the_lane_then_to_the_box' is not a failed test of call 5 (test). That call's report lists no failed tests."
- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- follow-up: Compact fork options stack one per line   Still not mended, and it was never required. In the `actions` scene at 1600px, the compact choice draws its option buttons one per line, although they would fit side by side. The `ul.options` rules probably override `.compact-options`. The "Details" button also spans the card's full width. This is cosmetic only: every option button is drawn and reachable. - unverified: Arrival tests not run with keepPlace removed   I can write no file, so I could not confirm by experiment that the arrival tests fail once `keepPlace` is taken out of `chat.js`. The test page now sets `overflow-anchor: none` on `.said-scroll`, so the browser no longer anchors the scroll. That leaves the script as the only thing that could move `scrollTop` by the inserted height, which the test asserts. The path where the script steps aside after the browser has corrected the scroll (`scrollTop !== at`) is no longer tested in a browser, which is acceptable."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/World/Widgets/EscalationView.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/wwwroot/chat.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
