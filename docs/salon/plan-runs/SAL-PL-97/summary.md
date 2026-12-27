---
plan: SAL-PL-97
outcome: landed
approved: 2026-12-27T09:08:06Z
ended: 2026-12-27T15:24:47Z
branch: sal/pl-97
into: main
base: a5987fcc1f7aad5e55dcb5bd9ac0226dc2f33407
tokens: 2177025
budget: 4000000
---

# Plan SAL-PL-97

Landed: its last gate, c, landed in main. At that landing these waited on the person to be marked done: SAL-PL-97d.

## Steps

- **a** **Read a plan's past changes from its log.** `PlanView` gains the list of a plan's past changes, and the waiting change gains its time and its ask, so that a conversation can show each change. `Salon.Core` defines the list from the events the plan's log already holds: the number, the time the change was put, the owner's ask, the outcome (approved, declined with the reason, taken back with the owner's reason, or replaced by a later number) and the time of the outcome. A new `ChangeProposed` while a change waits replaces the waiting one. A declined or landed plan has an empty list. `PlanView.TakenBack` stays until `SAL-PL-97b` stops reading it, and `PlanState.TakenBack` stays as it is. The method `Same` in `FolderTaskFeed.cs` compares the new list and the waiting change's time and ask, so that a page is told when the history moves. Tests copy the change cases in `tests/Salon.Core.Tests/PlanViewTests.cs` and cover each outcome, a replacement and a finished plan.
  Size: large. SAL-TK-1039 (196,016 weighted tokens): merged.
- **b** **Decide plan changes in the owner's chat.** The command bar shows each change in the conversation with the plan's owner, and the right-hand column stops drawing the `plan-change` section and the line about a change taken back. The item: `IWorldFeed.cs` defines a change item that `DeskFeed.Conversation` and `MockWorld.Conversation` fill from the waiting change and the past changes that `SAL-PL-97a` defines. A view under `World/Widgets`, mapped in `WidgetTable.cs`, draws the item with `PendingItem`, copying `EscalationView.razor`. An open item shows the number, the reason, the difference, the tokens added where the budget is above zero, the refusals, a reason field, Approve and then Decline. A decided item is one line. A change taken back or replaced is an ended line with the owner's reason where there is one, and a replaced change names the later number. The item's id holds the change's number. `Conversation.cs` records the turn of the owner's ask (`OwnerAsked`) in `TurnsOf`, so that the item sits beside the owner's message of that turn; without such a message the item has a row of its own at the time the change was put. Deciding: the buttons call `IPlanMoves.ApproveChangeAsync` and `RejectChangeAsync` with the number. A paired device sees "Approved at the machine" in place of Approve for a change with a budget, and keeps Decline. A server that takes no commands draws the item without buttons. Once the change is decided, the focus moves as `layout.md` says for any answered item. The answer of the move is drawn by `PlanAnswer` in the command bar above the conversation, naming the plan, from the held answer under the plan's key in `SentMoves`; the answer stays when the item folds and when the listener changes because the plan finished. The styles of `.plan-answer`, scoped to the column today, cover the bar as well. The column: `PlanCommands.razor` loses the section and the line, and `PlanView.TakenBack` goes once nothing reads it. `WorldColumn.razor` keeps the one `.waits` button and draws it for a waiting change also where the server takes no commands. Scenes: the scenes with a waiting change make their plan's owner talkable. The scenes `change-taken-back` and `change-refused` show the item in the conversation, and new scenes show a decided change and a change with a budget on a paired device. Documents: `layout.md` adds plan changes to the list of what is asked in the bar, rewords "A plan change is decided beside the change" to say that a change is decided on its item in the owner's conversation and never in the toolbar, rereads the sentence about a Specialist's difference, and says that the answer to a change decided in the bar is shown in the bar. `page.md` and `SAL-CN-11` say where a change is read and decided, and no longer say that the page shows a change taken back only until another change is put, since the owner's conversation keeps every past change while the plan runs. `SAL-CN-12` names a waiting plan change among the pending items of the owner's conversation, with `salon plan change <address> approve|decline <number>` as the terminal's way for a change. `page.md` also adds the change's view to the bullet "Every pending item has one shape", with how an ended change looks; rewrites the list of what waits in the column, so that a change is no longer drawn there and the `.waits` buttons count it among what they stand for; adds the new scenes to the list of `serve --mock` scenes; and says in "A plan's move is answered below the toolbar" that the answer to a change decided in the bar is shown in the bar. Proof: Host tests copying `tests/Salon.Host.Tests/PlanChoiceChatTests.cs` cover the item in each state, its row, a single count in the closed bar and the repository, and a refused stale number. `PairedPageTests.cs` keeps the refusal of a change with a budget. UI tests cover the item with and without commands and paired, the answer with its warnings after the plan finished, and a replaced change that cannot be approved in place of the one read. The tests in `PlanColumnTests.cs` and `ColumnOrderTests.cs` that look for `.plan-change` in the column change to match. The author and the reviewer look at the scenes `change-taken-back`, `change-refused`, the decided one and the paired one, in light and dark, at 1280 x 720 and 390 x 844, and at the scenes `actions` and `long-conversation`. The account quotes the words the item shows in each state, says where the answer to a decision appears, and says what the pictures showed.
  Size: large. SAL-TK-1048 (1,207,348 weighted tokens): merged.
- **c** **Land changes decided in the chat.** Judge from the two accounts whether the words on a change's item, the place where the answer to a decision appears and what the pictures showed are what you want.
  Landed 2026-12-27T15:24:47Z.
- **d** **Try a plan change on phone and desk.** On the installed build, on a phone and on a wide screen, ask a plan's owner for a small change to its running plan. The step passes where the change arrives in that conversation, is decided there without opening the column, and the answer can be read. It fails where the change cannot be found, decided or its answer read without the column.
  Not done.

## Mends

- SAL-TK-1060: merged.

## Landings

- 2026-12-27T15:22:44Z gate c: checks at 74c51c333320. Carried, not run there: 'build' passed at 74c51c333320 (0 paths changed since); 'test' passed at 74c51c333320 (0 paths changed since).
- 2026-12-27T15:24:19Z gate c: approved by cowtrix.
- 2026-12-27T15:24:47Z gate c: landed.

## Carried after a task's merge

- 2026-12-27T09:22:05Z checks of task 20261227-2008-reviewed's merge at f263f4cc0854. No check was run there. Carried: 'build' passed at 51314f188616 in task 20261227-2008-reviewed's check step (2 paths changed since); 'test' passed at 51314f188616 in task 20261227-2008-reviewed's check step (2 paths changed since).
- 2026-12-27T14:45:07Z checks of task 20261227-2215-reviewed's merge at d4bc032896dd. No check was run there. Carried: 'build' passed at 2f6df08ad6f3 in task 20261227-2215-reviewed's check step (2 paths changed since); 'test' passed at 2f6df08ad6f3 in task 20261227-2215-reviewed's check step (2 paths changed since).

## Escalations

Nothing went above the plan's owner.

## Budget

2,177,025 of 4,000,000 weighted tokens used: 1,467,071 by its tasks, 709,954 by its owner's turns.
- Approved with 4,000,000 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in docs/salon/concepts/SAL-CN-11-plan-change.md.

By task, as each task's log shows it:

- SAL-TK-1039: review finding 1.
- SAL-TK-1048: refused 2, waited 1, stopped 1, review finding 1, compressed 1.
- SAL-TK-1060: none.
