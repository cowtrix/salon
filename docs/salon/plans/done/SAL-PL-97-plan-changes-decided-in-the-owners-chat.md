# A change to a running plan is decided in its owner's conversation, not in the right-hand column

A change that waits on the person becomes an open item in the conversation with the plan's owner,
in the command bar, with Approve and Decline on it. The column keeps only the button that leads
there. The person's words (feedback 3, design idea, 27 December 2026, given on /plane in a window
of 414 x 785, dark): "Propose changes to running plans as an action in the conversation with the
owner, instead of as a thing sitting in the sidebar."

Territory: src/Salon.Core/**, src/Salon.Host/**, src/Salon.UI/**, src/Salon.Mock/**, tests/Salon.Core.Tests/**, tests/Salon.Host.Tests/**, tests/Salon.UI.Tests/**, docs/salon/styles/layout.md, docs/salon/manual/page.md, docs/salon/concepts/SAL-CN-11-plan-change.md, docs/salon/concepts/SAL-CN-12-plan-owner.md

Icon: 🗳️

Specialist: friction

## What is there already

Read on 27 December 2026. Nothing was built or run.

- `src/Salon.UI/Components/PlanCommands.razor` draws the waiting change in its `plan-change`
  section: the number, the reason, the difference, the refusals, a reason field, Approve and
  Decline, and on a paired device "Approved at the machine" for a change with a budget. Below it, a
  line names a change the owner took back. The section is drawn only where the server takes moves.
- The buttons call `IPlanMoves.ApproveChangeAsync` and `RejectChangeAsync` with the number.
  `PlanMoves` carries them out, and `PlanChanges` refuses a number that is not the one waiting.
- The paired guard is on `IPlanMoves`, in `PairedPage.cs`. `ITaskCommands.AnswerAsync` passes
  through `PairedCommands` unguarded.
- `DeskFeed.Conversation` puts a plan's questions and choices into its owner's conversation, and
  nothing for `PlanView.Change`. `MockWorld.Conversation` does the same for scenes. In the mock a
  plan node is talkable only where `MayTalkTo` says so.
- `PlanView.Change` has no time. `PlanView.TakenBack` holds only the last change taken back. The
  plan's log holds `ChangeProposed`, `ChangeApproved`, `ChangeRejected` and `ChangeWithdrawn`, each
  with its time, and `ChangeProposed.Ask` is the number of the owner's ask it came from, or 0.
  The owner's ask is the event `OwnerAsked`, recorded in the owner's conversation when the owner
  calls `propose_change`.
- A conversation item is placed beside a message by the turn that `Conversation.cs` records for an
  event in `TurnsOf`. The event `OwnerAsked` is not among the events recorded there.
- A change waits only on a plan that is approved, not declined and not landed. The node of such a
  plan can always be talked to in the Host, also while the plan or its owner is paused.
- `WaitRule.Plan` already counts a waiting change once for the plan's mark and the repository's
  count. The closed bar counts open items.
- `WorldColumn.razor` draws a `.waits` button for each open item of the selection's speaker, and
  none where the server takes no commands.
- A plan's move is answered by `PlanAnswer` in the column, from the held answer of `SentMoves`
  under the plan's key. At 640 pixels and below the column is not in view.

## Decided

- "Propose changes to running plans as an action in the conversation with the owner, instead of as
  a thing sitting in the sidebar." (the person, 27 December 2026)
- A waiting change is an open item with its number, the owner's reason, the whole difference, the
  tokens it adds where it adds any, why it can no longer be approved where that is so, a reason
  field, then Approve and Decline. A change a Specialist asked for looks the same. (the request,
  27 December 2026)
- The item is placed with the owner's message that prompted it where that can be told, and
  otherwise in a row of its own at the time the change was put. (the request, 27 December 2026)
- Once decided it folds to a line: approved, or declined with the reason. A change taken back or
  replaced is shown ended, with the owner's reason where there is one. (the request, 27 December
  2026)
- The column keeps the `.waits` button and no second copy. The change is counted once. A paired
  device is refused what it is refused now. A server that takes no commands shows the change
  without buttons. A change is always reachable and decidable on the page. A decision names the
  change by its number. (the request, 27 December 2026)
- Proposing, replacing and taking back a change, what a change may hold, the log as written, the
  terminal's commands, the first approval, a landing's Approve and Send back and every agent's
  rights stay as they are. (the request, 27 December 2026)

## The author's choices

- The item decides through `IPlanMoves`, never through `ITaskCommands.AnswerAsync`, which a paired
  device is not guarded on.
- The conversation shows every past change, with no limit. Each is one folded line, and a
  conversation already keeps every message.
- A plan that is declined or landed lists no past changes in its view, because its owner has no
  conversation left to show them in.
- The item of a replaced change says which number replaced it. Each change is an item of its own,
  so a reason typed for one change is not sent with the next.
- The answer to a decision (verdict, facts, warnings, folded details, or the refusal) is drawn in
  the command bar, above the conversation, and names the plan. It is held for the plan and not by
  the conversation, because an approval can finish the plan, and then the owner's conversation
  closes. A warning such as a plan that could not be moved to `done/` stays in view. The column
  shows the same held answer below the toolbar, as now.
- The line in the column that names a change taken back goes with the section. The ended item in
  the conversation says it.
- No copy of the change stays in the column for a case without a conversation. `salon serve` always
  has owner conversations, and a plan with a waiting change can always be talked to. A pause takes
  nothing from the item, and the owner is told at its next turn.
- The `.waits` button for a waiting change is drawn also where the server takes no commands, so the
  change can be reached there.
- The item and the removal of the column's section are one step, so that no landing leaves a change
  with nowhere to decide it.
- No wait on the plane's new layout (`SAL-TK-1036`): no step here draws on the plane, and
  `Scenes.cs`, `page.md` and `layout.md` merge by lines. The steps of `SAL-PL-91` and `SAL-PL-94`
  that share files change other parts of them, so they get no wait either.
- The step that draws waits on `SAL-PL-95c`, because `SAL-PL-95a` and `SAL-PL-95b` change
  `Conversation.cs`, `DeskFeed.cs`, the widgets, the mock, `page.md` and `layout.md`.

## Open

- How a mock scene shows a paired device, to be found by `SAL-PL-97b`.
- How the conversation moves the focus after a decision that the change's item sends itself, to be
  settled by `SAL-PL-97b`.

## Steps

- [x] [[a]] {by SAL-TK-1039; large} **Read a plan's past changes from its log.** `PlanView` gains the list of a plan's past changes, and the waiting change gains its time and its ask, so that a conversation can show each change. `Salon.Core` defines the list from the events the plan's log already holds: the number, the time the change was put, the owner's ask, the outcome (approved, declined with the reason, taken back with the owner's reason, or replaced by a later number) and the time of the outcome. A new `ChangeProposed` while a change waits replaces the waiting one. A declined or landed plan has an empty list. `PlanView.TakenBack` stays until `SAL-PL-97b` stops reading it, and `PlanState.TakenBack` stays as it is. The method `Same` in `FolderTaskFeed.cs` compares the new list and the waiting change's time and ask, so that a page is told when the history moves. Tests copy the change cases in `tests/Salon.Core.Tests/PlanViewTests.cs` and cover each outcome, a replacement and a finished plan.
  - Files: `src/Salon.Core/PlanRun.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Host/FolderTaskFeed.cs`, `tests/Salon.Core.Tests/PlanViewTests.cs`
  - Same file: `SAL-PL-94m` also changes `FolderTaskFeed.cs`, in other members.
- [x] [[b]] {after a, SAL-PL-95c; by SAL-TK-1048; large} **Decide plan changes in the owner's chat.** The command bar shows each change in the conversation with the plan's owner, and the right-hand column stops drawing the `plan-change` section and the line about a change taken back. The item: `IWorldFeed.cs` defines a change item that `DeskFeed.Conversation` and `MockWorld.Conversation` fill from the waiting change and the past changes that `SAL-PL-97a` defines. A view under `World/Widgets`, mapped in `WidgetTable.cs`, draws the item with `PendingItem`, copying `EscalationView.razor`. An open item shows the number, the reason, the difference, the tokens added where the budget is above zero, the refusals, a reason field, Approve and then Decline. A decided item is one line. A change taken back or replaced is an ended line with the owner's reason where there is one, and a replaced change names the later number. The item's id holds the change's number. `Conversation.cs` records the turn of the owner's ask (`OwnerAsked`) in `TurnsOf`, so that the item sits beside the owner's message of that turn; without such a message the item has a row of its own at the time the change was put. Deciding: the buttons call `IPlanMoves.ApproveChangeAsync` and `RejectChangeAsync` with the number. A paired device sees "Approved at the machine" in place of Approve for a change with a budget, and keeps Decline. A server that takes no commands draws the item without buttons. Once the change is decided, the focus moves as `layout.md` says for any answered item. The answer of the move is drawn by `PlanAnswer` in the command bar above the conversation, naming the plan, from the held answer under the plan's key in `SentMoves`; the answer stays when the item folds and when the listener changes because the plan finished. The styles of `.plan-answer`, scoped to the column today, cover the bar as well. The column: `PlanCommands.razor` loses the section and the line, and `PlanView.TakenBack` goes once nothing reads it. `WorldColumn.razor` keeps the one `.waits` button and draws it for a waiting change also where the server takes no commands. Scenes: the scenes with a waiting change make their plan's owner talkable. The scenes `change-taken-back` and `change-refused` show the item in the conversation, and new scenes show a decided change and a change with a budget on a paired device. Documents: `layout.md` adds plan changes to the list of what is asked in the bar, rewords "A plan change is decided beside the change" to say that a change is decided on its item in the owner's conversation and never in the toolbar, rereads the sentence about a Specialist's difference, and says that the answer to a change decided in the bar is shown in the bar. `page.md` and `SAL-CN-11` say where a change is read and decided, and no longer say that the page shows a change taken back only until another change is put, since the owner's conversation keeps every past change while the plan runs. `SAL-CN-12` names a waiting plan change among the pending items of the owner's conversation, with `salon plan change <address> approve|decline <number>` as the terminal's way for a change. `page.md` also adds the change's view to the bullet "Every pending item has one shape", with how an ended change looks; rewrites the list of what waits in the column, so that a change is no longer drawn there and the `.waits` buttons count it among what they stand for; adds the new scenes to the list of `serve --mock` scenes; and says in "A plan's move is answered below the toolbar" that the answer to a change decided in the bar is shown in the bar. Proof: Host tests copying `tests/Salon.Host.Tests/PlanChoiceChatTests.cs` cover the item in each state, its row, a single count in the closed bar and the repository, and a refused stale number. `PairedPageTests.cs` keeps the refusal of a change with a budget. UI tests cover the item with and without commands and paired, the answer with its warnings after the plan finished, and a replaced change that cannot be approved in place of the one read. The tests in `PlanColumnTests.cs` and `ColumnOrderTests.cs` that look for `.plan-change` in the column change to match. The author and the reviewer look at the scenes `change-taken-back`, `change-refused`, the decided one and the paired one, in light and dark, at 1280 x 720 and 390 x 844, and at the scenes `actions` and `long-conversation`. The account quotes the words the item shows in each state, says where the answer to a decision appears, and says what the pictures showed.
  - Files: `src/Salon.Core/Conversation.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Host/**`, `src/Salon.UI/**`, `src/Salon.Mock/**`, `tests/Salon.Core.Tests/**`, `tests/Salon.Host.Tests/**`, `tests/Salon.UI.Tests/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`, `docs/salon/concepts/SAL-CN-11-plan-change.md`, `docs/salon/concepts/SAL-CN-12-plan-owner.md`
  - Same file: `SAL-PL-91g` and `SAL-PL-91h` change other parts of the mock, the styles, `page.md` and `layout.md`; `SAL-PL-94k` and `SAL-PL-94m` change other members of the feed.
- [x] [[c]] {after b; gate} **Land changes decided in the chat.** Judge from the two accounts whether the words on a change's item, the place where the answer to a decision appears and what the pictures showed are what you want.
  - Read: account of SAL-PL-97a
  - Read: account of SAL-PL-97b
- [x] [[d]] {after c; human} **Try a plan change on phone and desk.** On the installed build, on a phone and on a wide screen, ask a plan's owner for a small change to its running plan. The step passes where the change arrives in that conversation, is decided there without opening the column, and the answer can be read. It fails where the change cannot be found, decided or its answer read without the column.
