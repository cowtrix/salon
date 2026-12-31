---
plan: SAL-PL-103
outcome: landed
approved: 2026-12-28T13:18:14Z
ended: 2026-12-31T08:52:23Z
branch: sal/pl-103
into: main
base: 6c756217fd88ed096bed5e6f42073de6b698684b
tokens: 3752885
budget: 3927046
---

# Plan SAL-PL-103

Landed: its last gate, c, landed in main. At that landing these waited on the person to be marked done: SAL-PL-103d.

## Steps

- **a** **Desk offers a press with pass_up.** `pass_up` from a Desk takes a step's full address as `about`, such as `SAL-PL-100b`, without having been told of it. A gate is accepted only while its landing waits for the person's approval. A `human` step or part is accepted while `HumanSteps.Refusal` (`src/Salon.Core/PlanRun.cs`) is null for it, which is where the toolbar would let the person complete it, tried or not and with a failure standing or not. The call is refused, with the reason, where nothing waits at the step, where the step is neither a gate nor the person's, where an `act` is given, and where the same matter is already offered. A plan's owner and a Specialist are refused a step address. The call records a `PassedUp` in the Desk's conversation, with a key of a new kind holding the plan, the step, and the landing's commit or the step's last failure. The record carries a suggestion of `approve` or `complete step`, so `WaysToAct.Offers` counts the turn as giving the person a way to act. `AgentReports.Suggestible` gains nothing. One rule in `Salon.Core`, over the plan's view, says whether an offer's matter still stands, and if not what became of it: landed, another landing waits, step done, step failed since the offer, step dropped, plan declined, or else no longer waiting. A landing sent back is said to be sent back where the plan's log records it. `pass_up` and the item of SAL-PL-103b both ask that rule. This step tells the Desk of the new use in `src/Salon.Core/Texts/desk.md`, in the descriptions of `pass_up` in `McpToolServer.cs`, in `docs/salon/manual/server.md` and in `SAL-CN-3`. The Desk's text says to offer Complete step only where the person has tried the step or is being asked to. Tests copy `tests/Salon.Engine.Tests/EscalationTests.cs` (`PassUp`, `DeskTurn`), with the landing set up as in `PlanMovesTests.cs`. They catch an offer accepted for a landing that does not wait or a step whose turn has not come, a second item for the same matter, and a matter said still to stand after the landing was replaced or the step was done, failed or dropped.
  Size: unmarked. SAL-TK-1128 (967,993 weighted tokens): merged.
- **b** **The item draws the toolbar's button.** The Desk's conversation in the command bar shows each offer of SAL-PL-103a as a pending item, at the turn that made it. `DeskFeed` builds the item from the conversation's record, not from the memory `EscalationWidgets` keeps, so an ended item is still ended after a restart. An open item shows the Desk's title, or else "Approve the landing at" or "Complete step" with the step's address, the plan, the Desk's line, "Details", and the toolbar's button. An item for a `human` step also shows the step's own text, a failure that stands on it, the build line where the plan view carries one, and salon's words to press only once the person has tried the step. `Acts.OfSuggestion` (`src/Salon.UI/Acts.cs`) takes the offer's `complete step` for Complete step. `EscalationView` passes the `Toolbar` the step that holds the offered step or part, and only the offered part's Complete step is drawn. For a landing, the toolbar is given the commit the item showed, draws Approve only while that commit waits, and sends that commit. Where the toolbar holds Approve off, for an unanswered choice or a fork that holds the landing, the item stays open and says the toolbar's reason in place of the button. An item whose matter no longer stands has no button and is one greyed line saying what became of it. An offer is neither counted nor marked again and sends no phone notice, because the plan's gate or step already shows the wait: the `WaitsHere` of the offer's widget is false. The step changes two lines of `docs/salon/styles/layout.md` to say that a Desk's offer is left out: the line that says the closed bar always shows the count of the listener's open items, and the line that says the markers above and below the list count the open actions out of sight. `docs/salon/styles/layout.md` under "what an agent asks" also gains the Desk's offer as an item of the bar, and the line saying an escalation's suggested act asks before it acts gains that an offer's button acts as the toolbar's does. `docs/salon/manual/page.md` says what the item is. A mock scene in `src/Salon.Mock/Scenes.cs` shows an open landing, an open step and an ended item. Tests copy `tests/Salon.UI.Tests/EscalationItemsTests.cs` and the Desk's item tests in `tests/Salon.Host.Tests/DeskTests.cs`. A test for a button that acts on an outdated landing: once another landing waits, the item offers no Approve, and a press made from the earlier drawing sends the earlier commit. A test for an item that stays open after its matter is settled: a landing approved, and a step completed, from the column each end the item, also in a new `DeskFeed`. Other tests catch Complete step drawn for the wrong part, and one wait counted twice.
  Size: unmarked. SAL-TK-1131 (741,131 weighted tokens): merged.
- **e** **Focus and refusal style of an offer.** Two faults that the review of SAL-PL-103b found in the Desk's offer in the command bar are mended. When Approve or Complete step is pressed in an offer and salon says it was done, the keyboard focus goes on as `docs/salon/styles/layout.md` says for an answered action: to the next open action, else to the box to write in, and where there is no box to the item's own line. A refused press leaves the focus in the item. `EscalationView` uses the `SendFromItem` that `ConversationView` already gives its items and `ChangeItemView` already uses, and adds no second way to move the focus. Salon's answer to a press, drawn in the offer by `PlanAnswer`, gets the border, status colour, grid and spacing that the same answer has in the column and in the bar (the `.plan-answer` rules of `src/Salon.UI/wwwroot/salon.css`). The toolbar in the column, and an ordinary escalation's suggested act, behave as before. Tests in `tests/Salon.UI.Tests` catch the focus lost after each of the two presses, and the focus moved by a refused press. The refused answer is looked at in the mock scene `offers`.
  Size: small. SAL-TK-1155 (374,624 weighted tokens): merged.
- **c** **Land the Desk's two buttons.** Judge from the accounts whether the Desk can offer both presses, whether a press reaches only what the item showed, and whether a settled matter ends its item.
  Landed 2026-12-31T08:52:23Z.
- **d** **Press both buttons.** On the installed build, when a landing waits at a gate, ask the Desk to offer Approve, and when a `human` step is yours and you have tried it, ask the Desk to offer Complete step. Press one of each on the computer, and one of each on a paired phone. Say whether the item showed enough to decide, whether it ended as you expected, and what got in the way.
  Not done.

## Mends

- SAL-TK-1152: merged.
- SAL-TK-1212: merged.
- SAL-TK-1226: merged.

## Landings

- 2026-12-30T14:14:18Z gate c: checks at 34ea0e0b2c05. Carried, not run there: 'build' passed at 34ea0e0b2c05 (0 paths changed since); 'test' passed at 34ea0e0b2c05 (0 paths changed since).
- 2026-12-31T01:49:14Z gate c: approved by cowtrix.
- 2026-12-31T08:51:06Z gate c: checks at d93765aac936. Carried, not run there: 'build' passed at d93765aac936 (0 paths changed since); 'test' passed at d93765aac936 (0 paths changed since).
- 2026-12-31T08:52:23Z gate c: landed.

## Carried after taking in

- 2026-12-29T01:08:15Z checks at 61918037290c. No check was run there. Carried: 'build' passed at 4168ffbb23ec (3 paths changed since); 'test' passed at 4168ffbb23ec (3 paths changed since).
- 2026-12-29T01:52:04Z checks at d9124a9ca298. No check was run there. Carried: 'build' passed at 4168ffbb23ec (6 paths changed since); 'test' passed at 4168ffbb23ec (6 paths changed since).
- 2026-12-29T02:16:12Z checks at d4af4fc0cf21. No check was run there. Carried: 'build' passed at 4168ffbb23ec (9 paths changed since); 'test' passed at 4168ffbb23ec (9 paths changed since).
- 2026-12-29T04:36:41Z checks at 21555675bd5d. No check was run there. Carried: 'build' passed at 45f6c6ec3d25 (3 paths changed since); 'test' passed at 45f6c6ec3d25 (3 paths changed since).

## Carried after a task's merge

- 2026-12-28T23:51:20Z checks of task 20261229-1007-reviewed's merge at f8937fb32426. No check was run there. Carried: 'build' passed at 95da00562b9f in task 20261229-1007-reviewed's check step (2 paths changed since); 'test' passed at 95da00562b9f in task 20261229-1007-reviewed's check step (2 paths changed since).
- 2026-12-29T00:21:44Z checks of task 20261229-1053-reviewed's merge at 4b0c316ff976. No check was run there. Carried: 'build' passed at 557ab329e989 in task 20261229-1053-reviewed's check step (2 paths changed since); 'test' passed at 557ab329e989 in task 20261229-1053-reviewed's check step (2 paths changed since).
- 2026-12-30T10:18:15Z checks of task 20261230-2004-reviewed's merge at 70ecdf6a7a22. No check was run there. Carried: 'build' passed at 401b93789a7b in task 20261230-2004-reviewed's check step (2 paths changed since); 'test' passed at 401b93789a7b in task 20261230-2004-reviewed's check step (2 paths changed since).
- 2026-12-31T08:32:13Z checks of task 20261231-1556-reviewed's merge at e4f71b4e3974. No check was run there. Carried: 'build' passed at 71308e1b7492 in task 20261231-1556-reviewed's check step (2 paths changed since); 'test' passed at 71308e1b7492 in task 20261231-1556-reviewed's check step (2 paths changed since).

## Changes

- 2026-12-29T00:22:34Z change 1 proposed: The review of SAL-PL-103b found that a press in an offer loses the keyboard focus, and that a refusal there is drawn unstyled. One small step mends both before the gate.
  - Added: - [ ] [[e]] {after b; small} **Focus and refusal style of an offer.** Two faults that the review of SAL-PL-103b found in the Desk's offer in the command bar are mended. When Approve or Complete step is pressed in an offer and salon says it was done, the keyboard focus goes on as `docs/salon/styles/layout.md` says for an answered action: to the next open action, else to the box to write in, and where there is no box to the item's own line. A refused press leaves the focus in the item. `EscalationView` uses the `SendFromItem` that `ConversationView` already gives its items and `ChangeItemView` already uses, and adds no second way to move the focus. Salon's answer to a press, drawn in the offer by `PlanAnswer`, gets the border, status colour, grid and spacing that the same answer has in the column and in the bar (the `.plan-answer` rules of `src/Salon.UI/wwwroot/salon.css`). The toolbar in the column, and an ordinary escalation's suggested act, behave as before. Tests in `tests/Salon.UI.Tests` catch the focus lost after each of the two presses, and the focus moved by a refused press. The refused answer is looked at in the mock scene `offers`. - Files: `src/Salon.UI/World/Widgets/EscalationView.razor`, `src/Salon.UI/Components/Toolbar.razor`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/**` - Same file: this step changes only where the focus goes after a press in a Desk's offer, and the style of the answer drawn there. No step of another plan changes the offer, so a merge settles neighbouring edits.
  - Changed c, which was: - [ ] [[c]] {after b; gate} **Land the Desk's two buttons.** Judge from the two accounts whether the Desk can offer both presses, whether a press reaches only what the item showed, and whether a settled matter ends its item. - Read: account of SAL-PL-103a - Read: account of SAL-PL-103b
  - and would be: - [ ] [[c]] {after b, e; gate} **Land the Desk's two buttons.** Judge from the accounts whether the Desk can offer both presses, whether a press reaches only what the item showed, and whether a settled matter ends its item. - Read: account of SAL-PL-103a - Read: account of SAL-PL-103b - Read: account of SAL-PL-103e
- 2026-12-30T09:03:02Z change 1: approved by cowtrix.

## Escalations

- The plan has used 2836426 weighted tokens of its budget of 2741637: 1811276 by its tasks and 1025150 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, from the plan's page, and you have no tool for it.
  It went as far as the Desk.
  The plan's owner passed it up, saying: "The plan is 94,799 tokens over its budget, and only the user can raise it. My own turns used 1,025,150, more than a third of the total. SAL-PL-103a and SAL-PL-103b are merged; SAL-PL-103e, the approved focus and style mend, stopped before it used anything. I suggest 900,000, a rough estimate: about 95,000 for the overrun, 450,000 for SAL-PL-103e with its review, and 350,000 for my turns up to the landing and a possible mend."
- The plan has used 3496538 weighted tokens of its budget of 3427046: 2256674 by its tasks and 1239864 by your turns. Each of its tasks stops before its next agent step, and no step starts, until the budget is raised. Raising it is the user's to do, from the plan's page, and you have no tool for it.
  It went as far as the user.
  The plan's owner passed it up, saying: "Only the person can raise the budget. The plan is 60,532 tokens over, and all its building steps are merged. What is left is to finish the mend of the conflict with the repository's branch (SAL-TK-1212), then the gate SAL-PL-103c. A rough estimate of 500,000: 61,000 for the overrun, 150,000 for the rest of the mend and its review, 225,000 for the owner's turns up to the landing, and the rest spare."
  The Desk passed it up, saying: "You approved this landing (gate c) at 12:49. Its turn to merge came at 15:56, and by then main had changed three files the plan also changes. The cause is outside the plan: all its building is done. The mend, SAL-TK-1212, is written and in its checks, but it stops before its review unless you add budget. If it stops, the plan gives up its place in the merge queue and may need another mend later. Your approval stands through the mend. The owner's 500,000 looks right: about 61,000 overrun, 150,000 for the mend and review, 225,000 for its own turns, the rest spare. My one raise is spent."

## Budget

3,752,885 of 3,927,046 weighted tokens used: 2,424,937 by its tasks, 1,327,948 by its owner's turns.
- Approved with 2,741,637 weighted tokens by cowtrix.
- 685,409 weighted tokens added by the Desk.
- 500,000 weighted tokens added by cowtrix.

## Friction

- main conflicted with the plan's branch in docs/salon/manual/page.md.
- The budget was added to by the Desk.
- The checks for the landing at gate c were stopped: the branch moved from b73b05946a47 to cf37b0818e2d.
- The checks for the landing at gate c were stopped: the branch moved from c9017fe62785 to 34ea0e0b2c05.
- main conflicted with the plan's branch in docs/salon/styles/layout.md, src/Salon.Core/PlanRun.cs, src/Salon.Mock/Scenes.cs.
- The budget was added to.
- main conflicted with the plan's branch in docs/salon/styles/layout.md.

By task, as each task's log shows it:

- SAL-TK-1128: waited 1, review finding 1.
- SAL-TK-1131: refused 2, review finding 1, compressed 1.
- SAL-TK-1152: review finding 1.
- SAL-TK-1155: waited 2, stopped 1, review finding 1, said 1.
- SAL-TK-1212: waited 1, stopped 1, review finding 1.
- SAL-TK-1226: none.

Said by agents, in their own words:

- SAL-TK-1155 implement attempt 1:
  > The mock answers every move at once, so `look` cannot show what a page does while a move is under way, such as a browser dropping focus from a disabled button. A first look showed focus kept, which was false. I had to add temporary delays to MockWorld and IPlanMoves, rebuild, and revert them. A scene or query switch that delays moves by a second or two would have spared that.
