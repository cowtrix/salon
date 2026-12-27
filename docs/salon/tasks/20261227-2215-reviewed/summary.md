---
task: 20261227-2215-reviewed
address: SAL-TK-1048
workflow: reviewed
steps: SAL-PL-97b
stopped: reviewed
started: 2026-12-27T11:15:50Z
ended: 2026-12-27T14:44:46Z
branch: sal/tk-1048
base: ddaabcdb9234776fba64f037df2595579178123c
tokens: 1207348
by-model: claude-opus-5-6=285522, claude-sonnet-5-6=636304
budget: 0
---

# Task 20261227-2215-reviewed

## Task

> Read first: "Decided", "The author's choices" and "Open" in `docs/salon/plans/SAL-PL-97-plan-changes-decided-in-the-owners-chat.md`. They are settled except the two points under "Open", which this step settles and names in its account. Line numbers below are from the plan's branch as this was written. The files named are a start, not a limit.
>
> WHAT SAL-PL-97a LEFT YOU
> - `src/Salon.Core/PlanRun.cs`: `PastChange(Number, Put, Ask, Outcome, Ended)` with `Reason` and `ReplacedBy`, and `ChangeOutcomeKind` (Approved, Declined, TakenBack, Replaced).
> - `src/Salon.Core/PlanView.cs`: `PastChanges`, and the waiting `Change` (`PlanChangeView`: Number, Why, Difference, Refusals, Budget, Put, Ask). `PastChanges` is empty on a declined or landed plan.
> - A `PastChange` holds only the outcome's reason: the person's for declining, the owner's for taking back. It does not hold the line or the difference the change was proposed with. A folded item shows what is there; do not invent the rest.
> - `PlanView.TakenBack` goes once nothing reads it, with its comparison in `FolderTaskFeed.Same` and its uses in `PlanViewTests.cs` (:124, :126) and `PlanColumnTests.cs` (:909). `PlanState.TakenBack` stays: `src/Salon.Cli/PlanCheck.cs` and `src/Salon.Engine/PlanChanges.cs` read it.
>
> THE ITEM'S ROW
> - `src/Salon.Core/Conversation.cs`: `TurnsOf` and `TurnOf` (:597-603), and the line that records a turn (about :900, `if (OpenTurn is { } turn && e is Said or TaskProposed ...`). `OwnerAsked` is missing there; add it, and add it to the doc comment that lists the kinds.
> - `src/Salon.Host/DeskFeed.cs`, `Conversation(string id)` (:464): the plan's branch builds `asked` before the local function `RowOf` exists (:499). A change needs `RowOf(change.Ask)`, so add the change items after it, where `state.Proposals` and `state.Forks` are added (:504-507). An `Ask` of 0 means no ask: the item has a row of its own.
> - `src/Salon.UI/ConversationRows.cs`: rows are ordered by the widget's `At`, so `At` is the change's `Put`. Neighbouring rows without a message and with the same `Belongs` are joined, so give each change a `Belongs` that names that change.
> - Do not add a second count. `WaitRule.Plan` already counts a waiting change for the plan's mark and the repository. The closed bar counts `Conversation.OpenWidgets`, which the new item joins by being open.
>
> THE ITEM
> - `src/Salon.UI/IWorldFeed.cs`: the tool names in `Widgets` (:42), `PendingState` (:68), and `EscalationWidget` (:219) and `PassedWidget` (:253) as patterns. Only the waiting change is `Open`.
> - `src/Salon.UI/World/Widgets/EscalationView.razor` is the view to copy: it finds the plan through `Tasks.Plans` and sends through `PlanMoveState(Sent, planNodeId)`. `PendingItem.razor` is the one shape; it already draws an answered or ended item as one line. Map the view in `WidgetTable.Default`.
> - What to move is in `src/Salon.UI/Components/PlanCommands.razor` :224-261: the section, the paired text, the refusals and the two calls with the number. Remove there what only that section used (`_changeReason`, `_change`, the block in `OnParametersSet` at :387-392). Keep its `PlanAnswer` at :42-45.
> - Decide only through `IPlanMoves`, never `ITaskCommands.AnswerAsync`: `PairedCommands` in `src/Salon.Host/PairedPage.cs` passes that one on unguarded, while `PairedPlanMoves` refuses a change with a budget.
> - One item for each change, keyed by its number, so that a reason typed for one change is never sent with the next.
>
> THE ANSWER IN THE BAR
> - `src/Salon.UI/Layout/CommandBar.razor` draws the docked `ConversationView` at :249, keyed by the listener. The answer goes above it and outside it.
> - An approval can finish the plan. The owner's node can then no longer be talked to, and the listener changes. An answer drawn from the current listener alone would vanish then, with its warnings, so the bar has to remember which plan's change was decided there. `SentMoves` (`src/Salon.UI/SentMoves.cs`) holds the answer itself, under the key `PlanMoveState` makes from the plan's node id.
> - That key also holds the answers of the plan's other moves, such as a pause or a landing. The bar shows only the answer to a change decided in it.
> - The styles are at `src/Salon.UI/wwwroot/salon.css` :1087-1094, under `.column .plan-moves`.
>
> THE FOCUS (open, yours to settle)
> - `ConversationView.razor` moves the focus only in its private `AnswerAsync` (:472-513): it asks `FocusAfter(itemId)` before sending, and sets `_focusItem`, `_focusBox` and `_follow` once the answer is done. An item that sends its own move cannot reach that today. The cascading `ShowMessage` delegate (:309) is a pattern for giving a view a callback. After a refusal the focus stays where it is. Say in the account what you chose.
>
> THE COLUMN
> - `src/Salon.UI/World/WorldColumn.razor` :211-232: `open` is empty where `commands is null` (:216). Make the exception for a waiting change only.
>
> THE SCENES
> - `src/Salon.Mock/Scenes.cs`: a waiting change is set at :481, :1128 and :1153 (`ChangeRefused`). `ChangeTakenBack` (:2836) sets `TakenBack` and must use `PastChanges`. `MayTalkTo` in `MockWorld.cs` (:1234) makes a plan's node talkable.
> - `MockWorld` works out what waits, and `Show()` its marks, from `_said` (:1387). Change items filled from the plan must not make a second count there either.
>
> THE PAIRED SCENE (open, yours to settle)
> - Look first whether `MockWorld` has a member `Paired`. SAL-PL-79 built this on its own branch, which may not have reached yours. If it is there, set `world.Paired = true` in your scene and build nothing.
> - If it is not there, use the same names, so that the two branches merge as one way. On that branch `MockWorld` has `public bool Paired { get; internal set; }`; a scene sets `world.Paired = true;`; and `HostApp.BuildShown(IServiceCollection program, int port, bool paired = false)` ends, after its `foreach`, with:
>   `if (paired) { services.AddScoped(provider => PairedPage.Limit(ActivatorUtilities.CreateInstance<OptionalParts>(provider), provider.GetRequiredService<ITaskFeed>())); }`
> - There, `src/Salon.Cli/Program.cs` passes `world.Paired` as the third argument. That file is outside this plan's territory: do not change it. Find a small link inside the territory instead. `BuildShown` is handed the world itself as a registered instance and `Salon.Host` does not reference `Salon.Mock`, so for example a small interface in `Salon.UI` that `MockWorld` implements would let `BuildShown` read it. Say in the account which link you made and that it can go once SAL-PL-79's third argument is there.
>
> THE DOCUMENTS, by heading
> - `layout.md`: "Where each thing is read and answered", "The command bar", "The right-hand column", "The toolbar" (:274 on a Specialist's difference, :285 on a plan change).
> - `page.md`: the bullets at :205, :429 (the change is at :442-446), :483, :549 and :652, and the list of scenes at about :712.
> - `SAL-CN-11` "Rules", :32-34. `SAL-CN-12` "Its turns", :53.
>
> THE TESTS
> - Host: copy the fixture of `tests/Salon.Host.Tests/PlanChoiceChatTests.cs`.
> - One Host test more than the step's line names, left over from the review of SAL-PL-97a: a change that is put and declined between two reads of the feed must reach the page. No test fails today if the comparison of `PastChanges` in `FolderTaskFeed.Same` (:1057) is lost. Check that yours does fail without it.
> - UI: `EscalationItemsTests.cs` and `ConversationRowsViewTests.cs` show how conversation items are drawn in tests. The column's `.plan-change` is looked for in `PlanColumnTests.cs` (:321, :893-919, :1544, :1598) and in the `Waiting` selector of `ColumnOrderTests.cs` (:12).
>
> The step's line, as the user approved it: **Decide plan changes in the owner's chat.** The command bar shows each change in the conversation with the plan's owner, and the right-hand column stops drawing the `plan-change` section and the line about a change taken back. The item: `IWorldFeed.cs` defines a change item that `DeskFeed.Conversation` and `MockWorld.Conversation` fill from the waiting change and the past changes that `SAL-PL-97a` defines. A view under `World/Widgets`, mapped in `WidgetTable.cs`, draws the item with `PendingItem`, copying `EscalationView.razor`. An open item shows the number, the reason, the difference, the tokens added where the budget is above zero, the refusals, a reason field, Approve and then Decline. A decided item is one line. A change taken back or replaced is an ended line with the owner's reason where there is one, and a replaced change names the later number. The item's id holds the change's number. `Conversation.cs` records the turn of the owner's ask (`OwnerAsked`) in `TurnsOf`, so that the item sits beside the owner's message of that turn; without such a message the item has a row of its own at the time the change was put. Deciding: the buttons call `IPlanMoves.ApproveChangeAsync` and `RejectChangeAsync` with the number. A paired device sees "Approved at the machine" in place of Approve for a change with a budget, and keeps Decline. A server that takes no commands draws the item without buttons. Once the change is decided, the focus moves as `layout.md` says for any answered item. The answer of the move is drawn by `PlanAnswer` in the command bar above the conversation, naming the plan, from the held answer under the plan's key in `SentMoves`; the answer stays when the item folds and when the listener changes because the plan finished. The styles of `.plan-answer`, scoped to the column today, cover the bar as well. The column: `PlanCommands.razor` loses the section and the line, and `PlanView.TakenBack` goes once nothing reads it. `WorldColumn.razor` keeps the one `.waits` button and draws it for a waiting change also where the server takes no commands. Scenes: the scenes with a waiting change make their plan's owner talkable. The scenes `change-taken-back` and `change-refused` show the item in the conversation, and new scenes show a decided change and a change with a budget on a paired device. Documents: `layout.md` adds plan changes to the list of what is asked in the bar, rewords "A plan change is decided beside the change" to say that a change is decided on its item in the owner's conversation and never in the toolbar, rereads the sentence about a Specialist's difference, and says that the answer to a change decided in the bar is shown in the bar. `page.md` and `SAL-CN-11` say where a change is read and decided, and no longer say that the page shows a change taken back only until another change is put, since the owner's conversation keeps every past change while the plan runs. `SAL-CN-12` names a waiting plan change among the pending items of the owner's conversation, with `salon plan change <address> approve|decline <number>` as the terminal's way for a change. `page.md` also adds the change's view to the bullet "Every pending item has one shape", with how an ended change looks; rewrites the list of what waits in the column, so that a change is no longer drawn there and the `.waits` buttons count it among what they stand for; adds the new scenes to the list of `serve --mock` scenes; and says in "A plan's move is answered below the toolbar" that the answer to a change decided in the bar is shown in the bar. Proof: Host tests copying `tests/Salon.Host.Tests/PlanChoiceChatTests.cs` cover the item in each state, its row, a single count in the closed bar and the repository, and a refused stale number. `PairedPageTests.cs` keeps the refusal of a change with a budget. UI tests cover the item with and without commands and paired, the answer with its warnings after the plan finished, and a replaced change that cannot be approved in place of the one read. The tests in `PlanColumnTests.cs` and `ColumnOrderTests.cs` that look for `.plan-change` in the column change to match. The author and the reviewer look at the scenes `change-taken-back`, `change-refused`, the decided one and the paired one, in light and dark, at 1280 x 720 and 390 x 844, and at the scenes `actions` and `long-conversation`. The account quotes the words the item shows in each state, says where the answer to a decision appears, and says what the pictures showed.
>
> This is step SAL-PL-97b of the plan in docs/salon/plans/SAL-PL-97-plan-changes-decided-in-the-owners-chat.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | failed: claude was stopped after 30 minutes without finishing. | 437570 | 13344336 |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-97b` is built and ticked. A plan change is now read and decided in the plan owner's conversation in the command bar. The right-hand column keeps only the `.waits` button for a waiting change, also where the server takes no commands. `PlanView.TakenBack` is gone, and the documents, mock scenes and tests are updated. The build and the tests I selected passed.  **What the item shows** (its kind is "Plan change" in every state):  \| State \| Words \| \|---\|---\| \| Waiting \| "Waiting on you", "Change 1" with the plan's address, the reason, the difference, "8,000 tokens added" where budget is added, "Can no longer be approved" with the refusals, the field "Reason, if any", then "Approve" and "Decline" \| \| Waiting, paired device, budget added \| "Approved at the machine" in place of "Approve"; "Decline" stays \| \| Approved \| "Change 3", "Approved" \| \| Declined \| "Change 2", "Declined", and the reason if one was given \| \| Taken back \| "Change 1", "Taken back", and the owner's reason \| \| Replaced \| "Change 1", "Replaced", "By change 2" \|  **Where the answer appears:** in the command bar above the conversation, under the plan's address. It stays when the item folds and when the plan finishes. The column still shows it under the plan's toolbar too, because I kept its `PlanAnswer` as asked.  **The two open points** - **Focus:** `ConversationView` gives the item a callback (`SendFromItem`). It works out the next focus before sending, and moves there only if the move succeeds. After a refusal the focus stays where it is. - **Paired scene:** it uses `world.Paired = true` and `BuildShown(..., bool paired = false)`, as `SAL-PL-79` does. `Program.cs` is outside this plan, so `MockWorld` also implements a small `IShownPaired` that `BuildShown` reads. It can go once `Program.cs` passes `world.Paired`. I posted this on the board for both plan owners.  **What the pictures showed** - I looked at `change-taken-back`, `change-refused`, `change-decided` and `change-paired` in light and dark, at 1280×720 and 390×844. - At 390 wide, a folded item's reason is cut to a few letters, with the whole text in a tip. - The long refused change needs scrolling to reach its buttons, more so on the narrow screen. - Declining in `change-paired` folded the item, showed "Declined" above the conversation and moved focus to the message box. - `actions` and `long-conversation` (light, 1280×720) drew normally, with no slow-load note.  **Tests:** the Host test for a change put and declined between two reads fails without the `PastChanges` comparison in `FolderTaskFeed.Same`, and passes with it. In this attempt I also added the taken-back case to the Host tests.  **Not verified** - I did not see in a browser an approval that finishes the plan and keeps its warnings; only a UI test covers it. - I did not run the process tier, and no check of the task runs it. To run it: `dotnet test -m:1 --filter "Tier=process"`, which should pass.  I know of no changed file outside the step's `Files:` list. | 120700 | 25ee358a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The answer in the bar is clipped when the chat is long   src/Salon.UI/wwwroot/salon.css:1095 gives `.bar-answer` `flex: 0 1 auto; max-height: 40%; min-height: 3rem; overflow-y: auto`. In the bar's flex column it shrinks together with the conversation, so whenever the conversation is taller than the panel the answer collapses to a strip of about 75 px, well under its 40% limit, and its text is cut in mid-line.      Seen in scene `change-refused`, path /plane?at=demo%2F%40plan%2FDEM-PL-1: open the bar and press Approve. At 1280 x 720 (light) and at 390 x 844 (dark) the strip shows the address, the badge "Not done" and the top half of the first line of the reason, "Step a is done, and a step that is done is not changed." The rest is only reached by scrolling inside the strip. At 1440 x 900 everything fits, so the fault does not show there.      The same rule squeezes the case the step names: after an approval that finishes the plan, the bar turns to another listener. Any long conversation there, such as a Desk's, reduces the answer and its warnings to the strip. The plan says that such a warning "stays in view", and layout.md says that warnings are never folded. At 390 wide the column is not in view, so the bar is the only place to read it. SAL-PL-97d fails if the answer cannot be read without the column.      Let the conversation give way and not the answer: for example do not let `.bar-answer` shrink (`flex: none`), and keep the maximum height and its own scroll for a really long answer. Then look at the refused approval in `change-refused` at 1280 x 720 and 390 x 844. The implement account does not mention a picture of a refusal. - to fix: layout.md: a change is not the one plan move in the bar   docs/salon/styles/layout.md:223 now says "The one move made in the bar, deciding a change, is answered there." That is not so. `EscalationView.razor` draws the plan's own `Toolbar` with `PlanMoveState`, so a plan escalation's suggested act (add budget, for example) is also a plan move made in the bar. The same document says so under "Where each thing is read and answered" ("as an escalation's suggested act is") and under "The right-hand column" ("An escalation's suggested act is a button of its item in the bar"). The answer to that act is not drawn by the bar: `PlanMoveState.ChangeAnswer` leaves it out on purpose. A reader would conclude either that the escalation's act does not exist or that it is answered in the bar. Say only what holds, for example: "The answer to a change decided in the bar is shown in the bar as well." The column also still shows the same held answer below the toolbar, as the plan decided, so "is answered there" should not read as "instead of below the toolbar". - follow-up: A finished plan's answer stays over every later chat   src/Salon.UI/Layout/CommandBar.razor:213-224. Once an approval has finished the plan, its owner can no longer be talked to, so the condition `World.Find(node) is not { MayBeTalkedTo: true }` holds for good. `_decided` is only replaced by deciding another change, and `SentMoves` keeps the answer until the next move on that plan. The answer therefore stands above every conversation and board the person opens afterwards, until the page is loaded again, and nothing on it closes it. The step asks that the answer survives the change of listener, and it does. It does not say when the answer goes. A small close control, or letting go once the person points the bar elsewhere, would settle it. - unverified: No browser picture of an approval that finishes a plan   No mock scene finishes a plan by approving a change, so `look` cannot show the answer with its warnings after the listener has changed. Only the UI test `The_answer_keeps_its_warnings_after_the_approval_finished_the_plan` covers it, with made-up moves, and it passes. It says nothing of how the answer is laid out. To check by hand on the installed build: approve in the bar a change that leaves its plan with nothing to do, and expect the plan's address, "Approved" and any warning to stay readable above the conversation the bar turns to. | 342558 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: `SAL-PL-97b` is built and ticked, and both review faults are fixed. A plan change is now read and decided in the plan owner's conversation in the command bar. The right-hand column keeps only the `.waits` button for a waiting change, also where the server takes no commands. `PlanView.TakenBack` is gone, and the documents, mock scenes and tests are updated. The build and the tests I selected passed.  **What changed after the review** - **Clipped answer:** the answer in the bar no longer shrinks, so a long conversation gives way instead. It is capped at 35% of the window's height, with its own scroll. I pressed Approve on the refused change at 1280×720 (light) and 390×844 (dark), and the whole answer was readable in both. - **`layout.md`:** the wrong "one move made in the bar" sentence now says only that the answer to a change decided in the bar is shown there as well. - **Close button:** I also took up the follow-up, which the step didn't ask for. The bar's answer now has a close button, so a finished plan's answer no longer stays over every later chat. Focus goes to the message box. The column's copy of the answer stays. `page.md`, `layout.md` and a UI test cover this.  **What the item shows** (labelled "Plan change" in every state):  \| State \| Words \| \|---\|---\| \| Waiting \| "Waiting on you", "Change 1" with the plan's address, the reason, the difference, "8,000 tokens added" where budget is added, "Can no longer be approved" with the refusals, the field "Reason, if any", then "Approve" and "Decline" \| \| Waiting, paired device, budget added \| "Approved at the machine" in place of "Approve"; "Decline" stays \| \| Approved \| "Change 3", "Approved" \| \| Declined \| "Change 2", "Declined", and the reason if one was given \| \| Taken back \| "Change 1", "Taken back", and the owner's reason \| \| Replaced \| "Change 1", "Replaced", "By change 2" \|  **Where the answer appears:** in the command bar above the conversation, under the plan's address. It stays when the item folds and when the plan finishes, until you close it or decide another change. The column also shows it under the plan's toolbar.  **The two open points** - **Focus:** `ConversationView` gives the item a callback (`SendFromItem`). It works out the next focus before sending, and moves there only if the move succeeds. After a refusal the focus stays where it is. - **Paired scene:** it uses `world.Paired = true` and `BuildShown(..., bool paired = false)`, as `SAL-PL-79` does. `Program.cs` is outside this plan, so `MockWorld` also implements a small `IShownPaired` that `BuildShown` reads. It can go once `Program.cs` passes `world.Paired`. I posted this on the board for both plan owners.  **What the pictures showed** - I looked at `change-taken-back`, `change-refused`, `change-decided` and `change-paired` in light and dark, at 1280×720 and 390×844. Apart from the refused approval, those pictures are from before this last round. - At 390 wide, a folded item's reason is cut to a few letters, with the whole text in a tip. - The long refused change needs scrolling to reach its buttons, more so on the narrow screen, where the difference also scrolls inside the item. - Declining in `change-paired` folded the item, showed "Declined" above the conversation and moved focus to the message box. - `actions` and `long-conversation` (light, 1280×720) drew normally, with no slow-load note.  **Tests:** the Host test for a change put and declined between two reads fails without the `PastChanges` comparison in `FolderTaskFeed.Same`, and passes with it.  **Not verified** - I haven't seen in a browser an approval that finishes the plan and keeps its warnings, because no mock scene does that. Only a UI test covers it. - I did not run the process tier, and no check of the task runs it. To run it: `dotnet test -m:1 --filter "Tier=process"`, which should pass.  I know of no changed file outside the step's `Files:` list. | 78034 | 2f6df08a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: No browser picture of an approval that finishes a plan   No mock scene finishes a plan by approving a change, so `look` cannot show the answer with its warnings after the bar has turned to another listener. The UI test `The_answer_keeps_its_warnings_after_the_approval_finished_the_plan` covers it with made-up moves and passes. The layout is likely right, as `.bar-answer` no longer shrinks: a refused approval in `change-refused` is readable whole at 1280 x 720 (light) and 390 x 844 (dark). To check by hand on the installed build: approve in the bar a change that leaves its plan with nothing to do. Expect the plan's address, "Approved" and any warning to stay readable above the conversation the bar turns to, until the answer is closed. - follow-up: An empty band stands above the answer in the bar   `.bar-answer` is a `section` and sets no margin of its own, so it takes the general `section { margin-top: 1.6rem; }` of src/Salon.UI/wwwroot/salon.css:457. In `change-refused` and `change-paired`, after Approve or Decline, about 30 px stand empty between the bar's header and the plan's address, at both 1280 x 720 and 390 x 844. The conversation below has no such gap, and on the narrow screen it loses that room. `margin-top: 0`, or a small one, on `.bar-answer` would mend it. Nothing is hidden or cut by it. | 228486 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,997 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,997 tests passed

## Tool calls

- implement attempt 1: `read_file` 105, `search_files` 73, `list_files` 1, `build` 15, `test` 7, `look` 21, 1 refused
- implement attempt 2: `build` 1, `search_files` 15, `read_file` 31, `test` 3, `look` 19, `plan_step` 1, `post` 1
- review attempt 1: `read_file` 39, `build` 2, `search_files` 15, `look` 11, `test` 1, 1 refused
- implement attempt 3: `read_file` 9, `search_files` 7, `build` 1, `test` 1, `look` 4
- review attempt 2: `read_file` 25, `build` 1, `look` 9, `test` 1, `search_files` 7

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- waited: 2 h 24 min in all to start or for the machine's resources
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 165435, 171928
- stopped: implement attempt 1: stopped at the step's time
- refused: review attempt 1: `read_file` refused once: "This file has 7 part(s). Give part from 1."
- review finding: review attempt 2: passed with findings: "- unverified: No browser picture of an approval that finishes a plan   No mock scene finishes a plan by approving a change, so `look` cannot show the answer with its warnings after the bar has turned to another listener. The UI test `The_answer_keeps_its_warnings_after_the_approval_finished_the_plan` covers it with made-up moves and passes. The layout is likely right, as `.bar-answer` no longer shrinks: a refused approval in `change-refused` is readable whole at 1280 x 720 (light) and 390 x 844 (dark). To check by hand on the installed build: approve in the bar a change that leaves its plan with nothing to do. Expect the plan's address, "Approved" and any warning to stay readable above the conversation the bar turns to, until the answer is closed. - follow-up: An empty band stands above the answer in the bar   `.bar-answer` is a `section` and sets no margin of its own, so it takes the general `section { margin-top: 1.6rem; }` of src/Salon.UI/wwwroot/salon.css:457. In `change-refused` and `change-paired`, after Approve or Decline, about 30 px stand empty between the bar's header and the plan's address, at both 1280 x 720 and 390 x 844. The conversation below has no such gap, and on the narrow screen it loses that room. `margin-top: 0`, or a small one, on `.bar-answer` would mend it. Nothing is hidden or cut by it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-11-plan-change.md`
- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/ChangeWidgets.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/PlanMoveState.cs`
- `src/Salon.UI/IShownPaired.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/Layout/CommandBar.razor`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/ChangeItemView.razor`
- `src/Salon.UI/World/Widgets/WidgetTable.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanViewTests.cs`
- `tests/Salon.Host.Tests/PlanChangeChatTests.cs`
- `tests/Salon.UI.Tests/ChangeItemsTests.cs`
- `tests/Salon.UI.Tests/ColumnOrderTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
