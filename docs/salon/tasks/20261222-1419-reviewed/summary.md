---
task: 20261222-1419-reviewed
address: SAL-TK-656
workflow: reviewed
steps: SAL-PL-58d
stopped: reviewed
started: 2026-12-22T03:19:59Z
ended: 2026-12-22T03:47:19Z
branch: sal/tk-656
base: c21438adefcd970bde8ac95b09fa81f2e16f043b
tokens: 597632
by-model: claude-opus-5-5=121836, claude-sonnet-5-5=353960
budget: 0
---

# Task 20261222-1419-reviewed

## Task

> Draw each of the Desk's drafts as a pending item in the Desk's conversation in the command bar. The person can read and edit the text there and send it with one press. The commands exist already. This step draws them, keeps unsent edits, and amends the docs.
>
> What is there, so read it first:
> - `src/Salon.UI/ITaskCommands.cs`: `SendDraftAsync(nodeId, draftId, text)` (line 122), `DismissDraftAsync(nodeId, draftId)` (line 126) and `ReturnDraftAsync(nodeId, draftId, text)` (line 133), built by SAL-PL-58c. `src/Salon.Engine/DraftSends.cs` holds the send logic and its refusals.
> - `src/Salon.Core/Desk.cs`: `DraftMade`, `Draft` and `DraftActs`. `src/Salon.Core/Conversation.cs` holds the fold of drafts (made, replaced, claimed, sent, dismissed, and opened from a fork option) and `ToldTo`.
> - `src/Salon.Host/DeskFeed.cs`: what the page is given of the Desk's conversation. Line 557 already filters through `ToldTo` for the checkout holding the repository's key.
> - `src/Salon.UI/Layout/CommandBar.razor`, `src/Salon.UI/World/Widgets/PendingItem.razor`, and how a Desk's fork and its options are drawn there.
> - `src/Salon.UI/QuestionDrafts.cs`, which keeps unsent text for one page session only. `Skins.cs`, `WorldSession.cs` and `wwwroot/plane.js` show how browser storage is already used.
> - `src/Salon.Mock/MockWorld.cs`, which must carry drafts and the three commands so the item can be drawn in the mock.
> - `docs/salon/styles/layout.md`: "The command bar", "The toolbar", "The right-hand column", "Where each thing is read and answered" and "Width".
> - `tests/Salon.UI.Tests/CommandBarTests.cs`, for the shared-interaction test style.
>
> The item:
> - Each draft is a pending item of the shape "The command bar" in layout.md gives. It has:
>   - a header naming the act and the target;
>   - an editable multi-line text area;
>   - "Return to Desk";
>   - a send button whose label follows the act: "Send back" for a send back at a task gate or a landing's send back, "Retry with a note" for a retry, "Send" for a message;
>   - "Dismiss";
>   - a state line.
> - "Return to Desk" is disabled while the text equals the Desk's text.
> - A sent draft folds to one line.
> - A replaced or ended draft has no buttons and keeps any edited text readable for copying.
> - On the page, a draft ends when its subject moves on, however it moved, including when the person acted from the toolbar. Have `DeskFeed` give the page whether each draft's subject is still the one that waits.
> - A refusal from a command is shown on the item, and the text stays as edited.
> - A fork option that carries a draft says so. Taking that option opens the draft's item with focus in its text area.
> - Unsent edits are held in the browser's storage, keyed by repository, checkout and draft id. Selection changes, Desk replies and reloads keep them. They are removed when the draft is sent or dismissed.
> - A new draft that replaces an earlier one shows the Desk's new text, never the earlier edits. The replaced item still shows its edits for copying.
> - Enter in the text area makes a new line and sends nothing. Each button is reached by keyboard.
> - Another checkout sees no draft and no stored edit.
> - Below 640 pixels the item follows "Width" in layout.md.
>
> Docs:
> - In `docs/salon/styles/layout.md`:
>   - amend the line saying the header's bar is the one place a message is written, and the line saying an answer in words is a reply in the item's thread, to except a draft's text, which is edited in its item;
>   - amend "The toolbar" (every act on a task and its gate is in one toolbar) and "Where each thing is read and answered" (the toolbar's acts stay on the page) to state a Desk's draft as an exception, as "The right-hand column" already allows an escalation's suggested act as a button in the bar;
>   - add drafts under "Where each thing is read and answered".
> - In `docs/salon/desk-design.md`, update "Asking and acting in place".
> - In `docs/salon/manual/page.md`:
>   - add a heading `Send a Desk's draft` that tells the person what the item shows, the three buttons, what is recorded, and when an item ends;
>   - amend the bullet "The bar" (the bar's box is the only place a message is written);
>   - amend the bullet "One toolbar holds every act" to except a Desk's draft.
>
> Tests (first tier, shared interaction, as `CommandBarTests` does). They must catch:
> - an edit lost on a selection change, a Desk reply, or a reload;
> - "Return to Desk" enabled on unchanged text;
> - a send of an ended draft offered or allowed from the item;
> - a refusal that clears the text;
> - Enter that sends;
> - a replaced draft showing the earlier edits as the new draft's text;
> - another checkout shown a draft or a stored edit;
> - the send button's label wrong for an act;
> - a fork option's draft not opened with focus when its option is taken.
>
> Done when: the build and all tests pass, every case above is caught by a test, and the four doc rules and the page manual are amended as described.
>
> The step's line, as the user approved it: **Draft item in the command bar.** The Desk's conversation shows each draft as a pending item of the shape "The command bar" in layout.md gives: a header with the act and target, an editable text area, "Return to Desk", a send button that reads "Send back", "Retry with a note" or "Send", "Dismiss" and a state line. "Return to Desk" is disabled while the text equals the Desk's. A sent draft folds to one line. A replaced or ended draft has no buttons and keeps any edited text readable for copying. A draft ends on the page when its subject moves on, however the subject moved. A refusal is shown on the item and the text stays. A fork option that carries a draft says so, and taking the option opens the item with focus in the text area. Unsent edits are held in the browser's storage for the repository and checkout, and are removed when the draft is sent or dismissed. Enter makes a new line and sends nothing, and each button is reached by keyboard. Another checkout sees no draft and no stored edit. The step changes `src/Salon.UI`, `src/Salon.Host/DeskFeed.cs` and `src/Salon.Mock`. layout.md says that the header's bar is the one place a message is written, and that an answer in words is a reply in the item's thread. This step amends both lines in `docs/salon/styles/layout.md` to except a draft's text, which is edited in its item. layout.md also says under "The toolbar" that every act on a task and on its gate is in one toolbar, and under "Where each thing is read and answered" that the toolbar's acts stay on the page. A draft's send button does such an act from the command bar. This step amends both of those rules to state a Desk's draft as an exception, as "The right-hand column" already has an escalation's suggested act as a button in the bar, and adds drafts under "Where each thing is read and answered". The step also updates "Asking and acting in place" in `docs/salon/desk-design.md`. In `docs/salon/manual/page.md`, the step adds a heading `Send a Desk's draft`, amends the bullet "The bar", which says that the bar's box is the only place a message is written, and amends the bullet "One toolbar holds every act" to except a Desk's draft. Tests of the shared interaction catch an edit lost on a selection change, a Desk reply or a reload, "Return to Desk" enabled on an unchanged text, and a send of an ended draft.
>
> This is step SAL-PL-58d of the plan in docs/salon/plans/SAL-PL-58-send-a-desk-draft-with-one-press.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Each Desk draft is now a pending item in the Desk's conversation in the command bar. The build passes and the full first-tier test run passes (7 projects, 0 failures). I never looked at the page in a browser, so the layout, CSS and 640 px wrapping are untested by sight.  **What's built** - **The item:** a header naming the act and target, an editable text area, and "Return to Desk", the send button and "Dismiss". The send button reads "Send back", "Retry with a note" or "Send" by act. A sent draft folds to one line. A replaced, moved-on or dismissed draft has no buttons, and its text area is read-only so the edits can be copied. - **Refusals:** a refusal shows on the item and the text stays as edited. - **Stored edits:** unsent edits are kept per repository, checkout and draft id. A new selection, a Desk reply and a reload keep them. Sending or dismissing removes them. - **Fork options:** an option that carries a draft shows "Opens a draft". Taking it focuses the draft's text area. - **Subject moved on:** `DeskFeed` now tells the page whether a draft's subject still waits. To allow that, `TaskView` gained `GateRecord` and `EscalationRecord`. - **Mock:** `MockWorld` carries drafts and the three commands. - **Docs:** `layout.md` has the four exceptions, a drafts bullet and a Width line. `desk-design.md` has the new paragraph. `page.md` has a new "Send a Desk's draft" section and two amended bullets. - **Tests:** `tests/Salon.UI.Tests/DraftItemTests.cs` has 17 tests covering every case you listed.  **Not verified** - **`SubjectWaits`:** nothing drives the rule that ends a draft when its subject moves on through `DeskFeed`. The UI tests set the Moved state directly. - **Another checkout's drafts:** they are removed by the existing `ToldTo`, which has a Core test. The new test only checks that storage is read under this checkout's key. - **Focus:** only checked through a bUnit focus call.  **Left undone** - **Mock scene:** no scene draws a draft, because the scene list is documented and tested. `MockWorld.Draft` is there for one to use later.  I ticked SAL-PL-58d in the plan. I called `describe_change` and `send_report` with a verdict of done. | 256476 | 6d99e198 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Nothing tests DeskFeed's rule for a moved-on subject   `DeskFeed.SubjectWaits` (src/Salon.Host/DeskFeed.cs, about line 510), together with the new `TaskView.GateRecord`/`EscalationRecord`, decides whether a draft has ended on the page. The task asks for this, and it is the only thing that ends a draft when the person acts from the toolbar. No test drives it. `DraftItemTests` sets `DraftState.Moved` by hand, and the author says so. If the subject were compared wrongly (for example the record of a different event, or a landing field), every draft would stay sendable after its gate moved on, or would show as ended from the start, and every test would still pass. Add first-tier Host tests through `DeskFeed.Conversation` with a made-up repository, the way `BoardFeedTests`/`ClaimToEvidenceTests` build one. Cover: a send-back draft is Open while its gate waits and Moved once the gate is decided or opened again; the same for a retry and an escalation; the same for a landing's send back. - to fix: New page.md section splits the quotation section   In docs/salon/manual/page.md, `## Send a Desk's draft` is placed inside the section on questions about a quotation. The paragraph "Where the quotation cannot be read, the dialog says why… nor what the Desk proposed or asked you once it had been told of one." now sits under the drafts heading and reads as if it were about drafts. Move the new section so that this paragraph stays with the quotation dialog it describes, for example before `## Follow a claim to its evidence`, after that paragraph. - to fix: page.md says more is recorded than salon records   The new section says "Each of these is recorded with the draft's id, your text and who acted." `DraftDismissed` (src/Salon.Core/Desk.cs:178) holds only the id. A return goes to the Desk as the person's message. `DraftSent`/`DraftClaimed` hold the text and the holder checkout, not a person. Say what is actually recorded: a send records the words sent, and the target's log records the draft's id and whether the text differs; a dismissal records the draft's id; a return reaches the Desk as your message naming the draft. - unverified: Item not seen in a browser at any width   No mock scene draws a draft (that is SAL-PL-58e), so I could not use `look` on the item's layout, its wrapping below 640 px, keyboard reach or real focus. The fork-focus test only checks that some FocusAsync was called and that `DraftToFocus` was cleared. | 124002 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Each Desk draft is now a pending item in the Desk's conversation in the command bar, and this attempt fixes the three review findings. The six new Host tests pass. I did not rerun the full first-tier suite or the build, so salon's checks are the first run of those. No browser has seen the item.  **What the item does** - It has a header naming the act and target, an editable text area, "Return to Desk", the send button and "Dismiss". - The send button reads "Send back", "Retry with a note" or "Send" by act. - "Return to Desk" is off while the text equals the Desk's. - Enter makes a new line and sends nothing. - A sent draft folds to one line. - A replaced, moved-on or dismissed draft has no buttons. Its text area is read-only, so the edits can be copied. - A refusal shows on the item and the text stays as edited. - Unsent edits are kept in browser storage per repository, checkout and draft. A selection change, a Desk reply and a reload keep them, and sending or dismissing removes them. - A new draft that replaces an earlier one shows the Desk's new text, not the earlier edits. - A fork option that carries a draft says "Opens a draft". Taking it focuses the draft's text area. - `DeskFeed` tells the page whether a draft's subject still waits. To allow that, `TaskView` gained `GateRecord` and `EscalationRecord`. - `MockWorld` carries drafts and the three commands. - `docs/salon/styles/layout.md`, `docs/salon/desk-design.md` and `docs/salon/manual/page.md` are amended as asked.  **Fixes this attempt** - **Subject rule tested:** `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs` drives `DeskFeed.Conversation` on real task and plan logs. Each case below is a test:   - A send-back draft is open while its gate waits, and has moved on once the gate is decided.   - It has also moved on once the gate is sent back and opened again.   - A draft written for a different gate opening is not open.   - A retry draft is open while its escalation waits. It has moved on once retried, and stays moved on after a new escalation.   - A landing's send-back draft is open while the landing waits. It has moved on once the landing's checks fail, and a draft written for another commit is not open. - **Section placement:** "Send a Desk's draft" in `docs/salon/manual/page.md` now sits before "Follow a claim to its evidence". The paragraph on a quotation that cannot be read is back with its dialog. - **What is recorded:** the section now says a send records the words sent, and the target's log records the draft's id and whether the text differs. A dismissal records the draft's id. A return reaches the Desk as your message naming the draft.  **Not verified** - No mock scene draws a draft, because the scene list is documented and tested. That is SAL-PL-58e. So I could not use `look` on the layout, the wrapping below 640 px or keyboard reach. - The fork-focus test only checks that a focus call was made. It cannot show real browser focus. - `DraftItemTests` (17 tests) sets the moved-on state by hand. The rule that decides it is now tested through `DeskFeed`.  SAL-PL-58d is already ticked in the plan. | 97484 | cde60beb |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Item not seen in a browser at any width   No mock scene draws a draft yet; that is SAL-PL-58e. So `look` could not show the item's layout, its wrapping at 640 px and below, keyboard reach or real focus. `Taking_a_fork_option_that_carries_a_draft_says_so_and_opens_the_draft_with_focus_in_its_text` checks only that FocusAsync was called and that `DraftToFocus` was cleared. SAL-PL-58e walks this in both skins. - follow-up: No Host test that another checkout gets no draft   `DeskFeed.DraftsOf` reads the state that `Visible` (src/Salon.Host/DeskFeed.cs:587) has passed through `ToldTo`. `ConversationTests` (SAL-PL-58a) covers `ToldTo` dropping a foreign checkout's draft in Core, and `DraftItemTests.Another_checkouts_stored_edit_is_not_read_for_this_one` covers the stored edit. No test goes through `DeskFeed.Conversation` with the key held by another checkout to show its `Drafts` is empty. A row in `DraftSubjectFeedTests` would hold that path if `DraftsOf` is ever fed the unfiltered state. | 119670 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,595 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,601 tests passed

## Tool calls

- implement attempt 1: `read_file` 47, `search_files` 40, `list_files` 2, `build` 4, `test` 4, `plan_step` 1, 7 refused
- review attempt 1: `read_file` 9, `search_files` 7, `test` 1, 1 refused
- implement attempt 2: `search_files` 18, `read_file` 10, `list_files` 1, `test` 1, 2 refused
- review attempt 2: `read_file` 7, `search_files` 4, `test` 1, 3 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 5 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 2: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `read_file` refused 2 times: "Give a path listed by list_files."
- review finding: review attempt 2: passed with findings: "- unverified: Item not seen in a browser at any width   No mock scene draws a draft yet; that is SAL-PL-58e. So `look` could not show the item's layout, its wrapping at 640 px and below, keyboard reach or real focus. `Taking_a_fork_option_that_carries_a_draft_says_so_and_opens_the_draft_with_focus_in_its_text` checks only that FocusAsync was called and that `DraftToFocus` was cleared. SAL-PL-58e walks this in both skins. - follow-up: No Host test that another checkout gets no draft   `DeskFeed.DraftsOf` reads the state that `Visible` (src/Salon.Host/DeskFeed.cs:587) has passed through `ToldTo`. `ConversationTests` (SAL-PL-58a) covers `ToldTo` dropping a foreign checkout's draft in Core, and `DraftItemTests.Another_checkouts_stored_edit_is_not_read_for_this_one` covers the stored edit. No test goes through `DeskFeed.Conversation` with the key held by another checkout to show its `Drafts` is empty. A row in `DraftSubjectFeedTests` would hold that path if `DraftsOf` is ever fed the unfiltered state."

## Files reported changed

- `docs/salon/desk-design.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/TaskView.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/QuestionWidgets.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/World/Widgets/DraftView.razor`
- `src/Salon.UI/WorldSession.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/DraftSubjectFeedTests.cs`
- `tests/Salon.UI.Tests/DraftItemTests.cs`
