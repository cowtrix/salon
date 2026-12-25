---
task: 20261225-1204-reviewed
address: SAL-TK-862
workflow: reviewed
steps: SAL-PL-81h
stopped: reviewed
started: 2026-12-25T01:04:34Z
ended: 2026-12-25T01:40:21Z
branch: sal/tk-862
base: 32320c28d2208d131fdb509dc1c381c859773e69
tokens: 270738
by-model: claude-opus-5-6=83438, claude-sonnet-5-6=103862
budget: 0
---

# Task 20261225-1204-reviewed

## Task

> No conversation uses the compact form since `SAL-PL-81g`: `ConversationView` cascades `Compact` as `false` always. This step takes the form out. What a person sees does not change.
>
> Where to start; the list is no limit.
>
> - `src/Salon.UI/World/Widgets/PendingItem.razor`: the branch `State == PendingState.Open && Compact` and the parameters `Compact`, `Line`, `Buttons`, `Expanded` and `OnExpand`. The last two serve only that branch in this component, so they go from it. The local `line`, the cascading `Ended` and `ActionsBesideLine` are the one-line form of an answered item, and stay.
> - `AskView.razor`, `ChooseView.razor`, `ProposalView.razor` and `EscalationView.razor`, in the same folder: the local `compact`, the `<Buttons>` part, the arguments given to `PendingItem`, the cascading parameter, and every `!compact` condition, whose content is now always drawn. Four places to take care with:
>   - `ProposalView`: `toldOutside` keeps its second half (`Ended is not null && …`), which the line of a waiting proposal uses. `inFull` becomes `open`.
>   - `AskView`: `Told` was given only for the compact form; the refusal in the body stays.
>   - `EscalationView`: the button to the column keeps the word "Details", not "Open in column".
>   - `ChooseView`: ticks were never compact, and their drawing does not change.
> - `Expanded` and `OnExpand` stay as parameters on every widget view, also where a view no longer reads them: `ConversationView.Parameters` gives them to each view through `DynamicComponent`, which throws on a parameter that a component lacks. Look at `OtherView.razor` too, for what it passes to `PendingItem`.
> - `src/Salon.UI/World/ConversationView.razor`: the cascading `Compact` value (about line 296) and `Open` (about line 158). `_expanded` stays.
> - `src/Salon.UI/wwwroot/chat.js`: in `watchLane`, `go` calls `Open` after it scrolls. Only that call goes; the focus and the scroll stay.
> - `src/Salon.UI/wwwroot/salon.css`: a search for `compact` and `details-toggle` finds nothing now, as `SAL-PL-81g` took those rules out. Look only for a rule left without a user by this step.
>
> Tests
>
> - `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`, about line 260, asserts that a marker's press calls `Open` with `row15`. That assertion goes; what the test says of the focus and the scroll stays. The file is not in the step's `Files:` item but is in the plan's territory. It is of the process tier and needs a browser, so run it by name.
> - A search of the main test files of `tests/Salon.UI.Tests` for `compact` and `details-toggle` found nothing. If a test elsewhere sets `Compact`, it goes too.
>
> Done when a search of `src` and `tests` for `Compact`, `compact-` and `details-toggle` finds nothing of this form, the build and the existing tests pass, and the scene `actions` (paths `/plane?at=demo%2F%40desk` and `/plane?at=demo%2F%40plan%2FDEM-PL-2`) looks as before at widths 1400 and 390, with a marker's press still going to the hidden action. `AGENTS.md`, "Looking at the page", asks for `long-conversation` as well.
>
> Left to `SAL-PL-81j`: the flags `Rowed` and `Inline`, and the words of the scenes. Left to `SAL-PL-81q`: known flaws of markers, focus and answer words.
>
> The person reads this step's account at gate `SAL-PL-81k`: say what was removed and whether anything on the page changed.
>
> The step's line, as the user approved it: **The compact form of an action goes.** `PendingItem.razor` loses its compact form (`Compact`, `Line`, `Buttons` and the "Details" button that opened it), and `AskView`, `ChooseView`, `ProposalView` and `EscalationView` lose what only that form drew. `ConversationView` loses the cascading `Compact` value and the `Open` method, and `chat.js` no longer calls `Open` when a marker is pressed. `Expanded` and `OnExpand` stay on the widget views, which use them for reply threads. The rules of `salon.css` for the compact form and its tests are removed. No new test: what the full form does is already tested, and a fault of the removal shows as a failing build or an existing failing test.
>
> This is step SAL-PL-81h of the plan in docs/salon/plans/SAL-PL-81-actions-inline-in-their-messages.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The compact form of an action is gone, and nothing on the page should look or behave differently, since no conversation had used the form since `SAL-PL-81g`.  **Removed** - **`PendingItem.razor`:** the compact branch with its "Details" button, and the `Compact`, `Line`, `Buttons`, `Expanded` and `OnExpand` parameters. - **The question, choice, proposal and escalation views:** what only the compact form drew, their `Compact` value, and each `!compact` condition. In `ProposalView`, `inFull` is now `open`. The escalation's button still says "Details". - **`ConversationView.razor`:** the cascading `Compact` value and the `Open` method. - **`chat.js`:** the call to `Open` when a marker is pressed. The press still focuses the hidden action and scrolls to it. - **`ChatScriptTests.cs`:** the assertion that the press calls `Open`. This file is outside the step's `Files:` list; it changed because it tested the removed call.  `salon.css` is unchanged, as I found no rule that this step leaves unused. The manual needed no change. `Expanded` and `OnExpand` stay on every widget view. I ticked `SAL-PL-81h` in the plan.  **Checked** - The build passes. - All 4,037 tests in `Salon.UI.Tests` in the first tier pass. - The 19 `ChatScriptTests` pass in a real browser. - A search of `src/Salon.UI` finds nothing left of the form. The other "compact" matches in `src` and `tests` are about something else, such as session compaction. - On the `actions` scene, at both paths and at widths 1400 and 390, a marker's press moved the focus to a hidden action. - `long-conversation` opened with no report of a slow load or step.  **Not verified** - I took no pictures before the change, so "looks as before" rests on the code (`Compact` was always `false`) and on the pictures afterwards showing whole cards. - None of the pictures I opened showed an escalation card, so that view is covered only by the build and the UI tests. | 103862 | 2f86392e |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A marker's press no longer unfolds earlier replies   The author's account says nothing on the page should behave differently. One small thing does, by reading the code. Before this step `chat.js` called `ConversationView.Open`, which added the item to `_expanded`. The full form reads `Expanded` too: an open question with replies (`AskView`) and an open choice with replies or a follow-up box (`ChooseView`) then drew their thread unfolded after a marker's press. Now the thread stays folded until its own button is pressed. The approved step asks for exactly this removal, so the code is right. Gate SAL-PL-81k should be told of it, as the person reads there whether anything on the page changed. I did not reproduce the old behaviour in a browser. - follow-up: A comment in ProposalView stands over the wrong line   `src/Salon.UI/World/Widgets/ProposalView.razor`, lines 9 to 11: "An open proposal folds the workflow's steps and the description, and keeps what is approved in sight" described the local `inFull`, which is gone. It now runs straight into the comment on `toldOutside`, which it does not describe. A later step that edits this file could move it to the `proposal-details` fold or drop it. - unverified: No escalation card was seen in a browser   The pictures I took of the scenes `actions` and `long-conversation` show no escalation card. For `EscalationView.razor` I rely on the diff, where the title with its plan tag, the passing text, the suggested act and the button "Details" are what the branch for a card that was not compact drew, and on the first-tier tests of `Salon.UI.Tests`, which pass. | 166876 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,535 tests passed

## Tool calls

- implement attempt 1: `search_files` 14, `read_file` 21, `build` 2, `test` 2, `look` 5, `plan_step` 1
- review attempt 1: `read_file` 14, `search_files` 11, `build` 2, `test` 2, `look` 3

## Friction

- waited: 18 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A marker's press no longer unfolds earlier replies   The author's account says nothing on the page should behave differently. One small thing does, by reading the code. Before this step `chat.js` called `ConversationView.Open`, which added the item to `_expanded`. The full form reads `Expanded` too: an open question with replies (`AskView`) and an open choice with replies or a follow-up box (`ChooseView`) then drew their thread unfolded after a marker's press. Now the thread stays folded until its own button is pressed. The approved step asks for exactly this removal, so the code is right. Gate SAL-PL-81k should be told of it, as the person reads there whether anything on the page changed. I did not reproduce the old behaviour in a browser. - follow-up: A comment in ProposalView stands over the wrong line   `src/Salon.UI/World/Widgets/ProposalView.razor`, lines 9 to 11: "An open proposal folds the workflow's steps and the description, and keeps what is approved in sight" described the local `inFull`, which is gone. It now runs straight into the comment on `toldOutside`, which it does not describe. A later step that edits this file could move it to the `proposal-details` fold or drop it. - unverified: No escalation card was seen in a browser   The pictures I took of the scenes `actions` and `long-conversation` show no escalation card. For `EscalationView.razor` I rely on the diff, where the title with its plan tag, the passing text, the suggested act and the button "Details" are what the branch for a card that was not compact drew, and on the first-tier tests of `Salon.UI.Tests`, which pass."

## Files reported changed

- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/AskView.razor`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/World/Widgets/EscalationView.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/wwwroot/chat.js`
- `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`
