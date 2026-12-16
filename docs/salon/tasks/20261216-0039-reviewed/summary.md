---
task: 20261216-0039-reviewed
address: SAL-TK-458
workflow: reviewed
steps: SAL-PL-37e
stopped: reviewed
started: 2026-12-15T13:39:12Z
ended: 2026-12-15T13:50:59Z
branch: sal/tk-458
base: 2c345589f13db69cab9e692136ef24dc4e0826ad
tokens: 259727
by-model: claude-opus-5-5=52297, claude-sonnet-5-5=155133
budget: 0
---

# Task 20261216-0039-reviewed

## Task

> Remove the plan's choices from the column; they are now answered in the owner's chat in the bar (step d did that in src/Salon.Host/DeskFeed.cs).
> - Delete src/Salon.UI/Components/PlanChoiceList.razor and remove its uses: PlanCommands.razor draws no choice, neither away from a gate nor for a landing at a gate. Remove any now-unused code, CSS or parameters left only for it.
> - Keep src/Salon.UI/World/WorldColumn.razor's `.waits` buttons (about lines 160-172) as they are (Choice 91): the plan owner's open choices now appear among them, each calling Session.Talk to point the bar at the owner. Add no new column line.
> - Toolbar.razor is unchanged: Approve stays disabled while a gate's choice is unanswered. Check that this still works with answers made in the bar.
> - src/Salon.Mock/Scenes.cs scene `gate-asks` keeps its choices, now in the owner's conversation; make the scene work with that.
> - Look at scene `gate-asks` with the `look` tool with the bar's panel opened, in light, dark and below 640px width; fix what looks wrong.
> - Do not draw a conversation in the column (design.md: "Conversations with agents take place in the command bar and never in the column"). Do not edit docs other than where needed; design.md/manual updates are left to step k.
> Tests: the button of a plan with an open choice points the bar at the owner; Approve stays disabled until the choice is answered in the bar. Remove tests that answered through PlanChoiceList. Run build and tests. Write only inside src/**, tests/**, docs/salon/design.md, docs/salon/manual/**, docs/salon/concepts/**.
>
> The step's line, as the user approved it: **Column drops the plan's choices.** `src/Salon.UI/Components/PlanChoiceList.razor` is deleted, and `PlanCommands.razor` draws no choice. The column keeps the `.waits` buttons of `WorldColumn.razor` as they are (Choice 91); the plan owner's open choices now appear among them, each pointing the bar at the owner. `Toolbar.razor` is unchanged: Approve stays disabled while a gate's choice is unanswered. `src/Salon.Mock/Scenes.cs` scene `gate-asks` keeps its choices, now in the owner's conversation. The step looks at the scene with `look` with the bar's panel opened, in light, dark and below 640px. Tests check that the button of a plan with an open choice points the bar at the owner, and that Approve stays disabled until the choice is answered in the bar. Tests that answered in `PlanChoiceList` are removed with it.
>
> This is step SAL-PL-37e of the plan in docs/salon/plans/SAL-PL-37-command-bar-chat-holds-what-agents-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The column no longer draws a plan's choices, and the step is ticked. The build passes and the UI, Core architecture and RealUse tests pass. I did not run the whole suite.  **What changed** - **Column:** I deleted `PlanChoiceList.razor` and removed both uses in `PlanCommands.razor`. - **Dead code:** I removed the unused `choice` parameter and the `Choice` property from `PlanMoveState.cs`. - **Kept as asked:** `WorldColumn.razor`'s `.waits` buttons and `Toolbar.razor` are unchanged. `.waits` already took its items from the speaker's conversation, so the owner's open choices appear there and call `Session.Talk`. - **Mock world:** `MockWorld.Conversation` now includes a plan's choices in the owner's conversation, ended where they can no longer be answered, as `DeskFeed` does. `MockWorld.AnswerAsync` sends an answer to such a choice to `AnswerChoiceAsync`, as `FreshCommands` does. Scene `gate-asks` now makes its plan talkable. - **Tests removed:** `PlanColumnTests` tests that answered through the list are gone, and the other choice tests there are reworded. `ColumnOrderTests` no longer lists `.plan-choices`. - **Test added:** `PlanChoiceBarTests` runs against `gate-asks`. It checks that there is one `.waits` button for each open choice and that a click asks the session to talk to the owner. It also checks that Approve reads "4 choices to answer" and stays disabled until the bar answers the four gate choices. - **Approve and the away choice:** The fifth choice is asked away from the gate, so Approve does not wait for it.  **Looking at the scene:** I opened the bar's panel on `gate-asks` in light, dark and at 600px wide. The panel lists the choices, the column shows five `.waits` buttons, and nothing looked wrong.  **Left for step k:** `design.md` and the manual may still say the column draws and answers a plan's choices. I did not edit them.  I added no package or project reference. | 155133 | 61f48318 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Column and bar checked on gate-asks   I built and looked at `/plane?at=demo%2F%40plan%2FDEM-PL-1` in scene `gate-asks`. The column draws no choice and shows five `.waits` buttons. Approve reads "4 choices to answer" and is disabled. Clicking a button opens the bar at "Owner of DEM-PL-1", where each choice is a ChooseView, with ticks for the tick choice and no Withdraw. I looked only in light at 1440px. The author's dark and below-640px looks I did not repeat. - note: MockWorld mirrors DeskFeed and FreshCommands   `MockWorld.Conversation` adds the plan's choices as `DeskFeed.Conversation`/`Asking` do: the same concat order, and Withdrawn for a choice that has no answer and may no longer be answered. `MockWorld.AnswerAsync` sends an item id with the plan's address as prefix to `AnswerChoiceAsync`, as `FreshCommands.AnswerAsync` does. `PlanMoveState.Choice` and its parameter, used only by PlanChoiceList, are removed. No CSS for `.plan-choices` or `.holds` remained to remove. - follow-up: ChooseView ticks and refusals lost their UI tests   The removed `PlanColumnTests` cases were the only UI tests of these ChooseView behaviours: picking ticks and sending them together, changing a sent set to "Send none" with words, showing a refused answer in the choice, and offering no answer once a choice can no longer change. The approved line removes them, but the bar still uses these behaviours for a plan's tick choices. A later step (SAL-PL-37h, which reworks the pending items) could test them again through `ConversationView`. - follow-up: What a choice holds is no longer shown   PlanChoiceList drew "Holds d The moves", the steps a choice held. The bar's widget from `QuestionWidgets.Of(PlanChoiceView, Address)` does not carry it, so the page now shows it only as the plane's holds links. This was not asked for in SAL-PL-37e. It may be worth adding to the widget. - note: New test answers via the feed, not by clicking   `PlanChoiceBarTests` answers through `World.AnswerAsync(plan, itemId, …)`. That is the call `ConversationView` makes when a choice is answered in the bar, but the test does not click in a rendered bar, and in the test the routing is the mock's. The real routing is tested in step d's `PlanChoiceChatTests`. The test does hold the asked behaviour from the UI side: the button points the bar at the owner, and Approve stays disabled until the gate's four choices are answered. One test asserts both, which is acceptable. - follow-up: design.md and manual still describe column choices   As the brief says, these are left to SAL-PL-37k. The author's result says so too. | 104594 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,752 tests passed

## Tool calls

- implement attempt 1: `delete` 1, `build` 1, `test` 5, `report` 3, `look` 6, `plan_step` 1
- review attempt 1: `build` 1, `look` 2

## Friction

- review finding: review attempt 1: passed with findings: "- note: Column and bar checked on gate-asks   I built and looked at `/plane?at=demo%2F%40plan%2FDEM-PL-1` in scene `gate-asks`. The column draws no choice and shows five `.waits` buttons. Approve reads "4 choices to answer" and is disabled. Clicking a button opens the bar at "Owner of DEM-PL-1", where each choice is a ChooseView, with ticks for the tick choice and no Withdraw. I looked only in light at 1440px. The author's dark and below-640px looks I did not repeat. - note: MockWorld mirrors DeskFeed and FreshCommands   `MockWorld.Conversation` adds the plan's choices as `DeskFeed.Conversation`/`Asking` do: the same concat order, and Withdrawn for a choice that has no answer and may no longer be answered. `MockWorld.AnswerAsync` sends an item id with the plan's address as prefix to `AnswerChoiceAsync`, as `FreshCommands.AnswerAsync` does. `PlanMoveState.Choice` and its parameter, used only by PlanChoiceList, are removed. No CSS for `.plan-choices` or `.holds` remained to remove. - follow-up: ChooseView ticks and refusals lost their UI tests   The removed `PlanColumnTests` cases were the only UI tests of these ChooseView behaviours: picking ticks and sending them together, changing a sent set to "Send none" with words, showing a refused answer in the choice, and offering no answer once a choice can no longer change. The approved line removes them, but the bar still uses these behaviours for a plan's tick choices. A later step (SAL-PL-37h, which reworks the pending items) could test them again through `ConversationView`. - follow-up: What a choice holds is no longer shown   PlanChoiceList drew "Holds d The moves", the steps a choice held. The bar's widget from `QuestionWidgets.Of(PlanChoiceView, Address)` does not carry it, so the page now shows it only as the plane's holds links. This was not asked for in SAL-PL-37e. It may be worth adding to the widget. - note: New test answers via the feed, not by clicking   `PlanChoiceBarTests` answers through `World.AnswerAsync(plan, itemId, …)`. That is the call `ConversationView` makes when a choice is answered in the bar, but the test does not click in a rendered bar, and in the test the routing is the mock's. The real routing is tested in step d's `PlanChoiceChatTests`. The test does hold the asked behaviour from the UI side: the button points the bar at the owner, and Approve stays disabled until the gate's four choices are answered. One test asserts both, which is acceptable. - follow-up: design.md and manual still describe column choices   As the brief says, these are left to SAL-PL-37k. The author's result says so too."

## Files reported changed

- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanMoveState.cs`
- `tests/Salon.UI.Tests/ColumnOrderTests.cs`
- `tests/Salon.UI.Tests/OneChatTests.cs`
- `tests/Salon.UI.Tests/PlanChoiceBarTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
