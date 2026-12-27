---
task: 20261227-2001-reviewed
address: SAL-TK-1038
workflow: reviewed
steps: SAL-PL-95b
stopped: reviewed
started: 2026-12-27T09:01:34Z
ended: 2026-12-27T10:24:46Z
branch: sal/tk-1038
base: 8111a51527468c1286fcecf8b500582818e2c4d8
tokens: 1264249
by-model: claude-opus-5-6=322122, claude-sonnet-5-6=620005
budget: 0
---

# Task 20261227-2001-reviewed

## Task

> SAL-PL-95a is merged into the plan's branch, and this step rests on what it added. The plan's document is `docs/salon/plans/SAL-PL-95-specialist-gaps-get-a-desk-turn.md`; read "Decided" and "The author's choices". What follows was read from the code; nothing was run.
>
> ## Where to start, and why
>
> - `src/Salon.Core/Escalations.cs`: `Standing(desk, key, held)` gives a `MatterStanding` (`State`, `Turn`, `Reason`). Use it and define no second rule. It gives `Waiting` for a key the Desk was never told, so the case "never told, and no longer waits" is yours to tell apart. `GapDeskKey`, `DeskKey`, `SpecialistKeys` and `GapKeys` are here too.
> - `src/Salon.Core/Conversation.cs` (read only, outside this step's files): `PassedAt` gives a pass-up's time by key. `RowOf(turn)` is the last line the agent said in a turn, null where it said nothing: that is the "Reply" button's target.
> - `src/Salon.Core/SpecialistPicture.cs` and `src/Salon.Engine/SpecialistPictures.cs`: `SpecialistQuestion` has no time. `SpecialistPictures.Conversation` builds it from `state.Passed`; `state.PassedAt` has the time under the same key.
> - `src/Salon.Host/DeskFeed.cs`: `PassedToDesk` makes the item and takes `LastTurn` or now as its time, which is the fault. `Conversation` orders the Desk's own items by their number in the log, then appends the escalations and the passed matters. `RefreshAbandoned` keeps `_abandoned`, the node ids whose open turn no process holds. `Asks` and `Shown` make the Desk's node wait on the person.
> - `src/Salon.Core/WaitRule.cs`: `OpenItems` counts open forks and proposals; `Counted` is what the repository's count uses.
> - `src/Salon.UI/IWorldFeed.cs`: the widget records, with `EscalationWidget` as the nearest one to copy, and `Conversation.OpenWidgets`, which picks the open items.
> - `src/Salon.UI/ConversationRows.cs`: joins neighbouring rows that have no message and the same `Belongs`, before it sorts by time. That is why the feed has to place the item among the messages by time.
> - `src/Salon.UI/World/Widgets/`: `EscalationView.razor` is the view to copy. `PendingItem.razor` draws the folded line and has `BadgeText`, `BadgeKind`, `Said`, and `Actions` with `ActionsBesideLine` for a button beside the line. `WidgetTable.cs` maps a tool's name to its view.
> - `src/Salon.UI/World/ConversationView.razor` (`MessageItem`, `WidgetItem`, `Parameters`, `FocusAsync`) and `src/Salon.UI/wwwroot/chat.js` (`focusAction`), for the "Reply" button.
>
> ## Settled
>
> - **Which key.** A Specialist's `Passed` holds three forms. `gap:<n>` becomes `GapDeskKey(name, key)`, where the name is the Specialist's folder name, in lower case (`SpecialistRoom.Folder`); a picture's name may have capitals. `specialist:task:...` is the Desk's key as it stands. `task:<id>:...` is a matter of a plan's task and holds no plan: find the task by its id, take its `Plan`, and use `DeskKey`.
> - **Whether a task's matter still waits.** `Owner.TaskKey(task)` in `src/Salon.Core/Owner.cs` changes when the task moves on, so compare it with the key that was passed up.
> - **`held`** is that the Desk's node id is not in `_abandoned`.
> - **Only "not answered" is open.** The other standings are folded lines. `PendingState` has no value for waiting on the Desk; whatever you choose, such an item must not count as waiting on the person, and its line must not read "Ended".
> - **Counting.** A card for a task's or a plan's matter that is not answered is drawn open, but must add nothing to the closed bar's count, the Desk's mark or the repository's count. `OpenWidgets` would count it as it is now. Count gaps from the same matters the items are made from, so that nothing is counted that the person cannot see.
> - **A matter not answered whose task has since moved on.** The step's line does not name this case. The card's words that it waits at its task or escalation would then be false, so show it ended.
> - **Reply.** `focusAction` finds only elements with `data-item`. The `li` of a message has neither that mark nor a `tabindex`, so it needs a mark of its own and must be able to take the focus. Do not give it `data-open-action`, which the markers above and below the list count. Message items have the id `m<number of the line>`. Take the line from the state the page is shown (`Visible`): where the reply is hidden there, there is no button.
>
> ## Tests
>
> - In `tests/Salon.Host.Tests/DeskTests.cs`, copy `An_escalation_stands_at_the_time_and_beside_the_message_of_the_Desks_turn_that_passed_it_up_whichever_server_draws_it` and its helper `DeskPassesUp`, which writes events with set times to an `EventStore`.
> - The fixture is that of `tests/Salon.Host.Tests/SpecialistFeedTests.cs`: a feed with two active Specialists and a hand-set clock. Its `Look()` moves the clock past `DeskFeed.SpecialistLook`; without that the Specialists are not read again. `A_desk_or_a_specialist_with_something_open_waits_on_the_person_and_no_other_does` shows how the counted nodes are asserted.
> - `A_question_one_specialist_passed_to_the_desk_is_on_the_desks_conversation_and_in_its_own_picture_only` in that file expects an `OtherWidget` and passes up under the key `k1`, which is none of the three forms. Change it to the new widget and a real key.
> - `tests/Salon.UI.Tests/EscalationItemsTests.cs` and `ConversationRowsViewTests.cs` cover the neighbouring items and rows.
>
> ## The mock and the documents
>
> - In `src/Salon.Mock/Scenes.cs`, the scene `specialists` raises a matter by the tool name "passed to the Desk" through `MockWorld.Raise`, as an unknown tool. Move it to the new widget as well, so that the mock shows what the server shows. The mock does not go through `DeskFeed`, so `passed-up` sets each standing itself.
> - `docs/salon/styles/layout.md`: the rule "Every pending item has one shape", and the lines above it that say a question a Specialist passes up is in the Desk's conversation, if they no longer hold.
> - `docs/salon/manual/page.md`: the three places the step names. The sentence on a question a Specialist passed up is near the top, and "The closed bar's sign" is worth checking against what is now counted.
>
> ## Done when
>
> Each standing shows its words on the folded line or card, the tests the step names pass, and the account gives the words shown for each standing and what the pictures showed in light and dark at both sizes. The person judges the step from that account, so say plainly in it anything that could not be looked at.
>
> The step's line, as the user approved it: **Show how a passed matter stands.** This is the plan's main step: it mends the fault the person met. By the person's report of 27 December 2026 from the conversation of project-nova's Desk, a matter of its Specialist Interface was told to the Desk at 18:20:01Z on 26 December 2026, the Desk's turn began at 18:20:13Z, it answered at 18:20:26Z and put a choice to the person at 18:20:35Z, and the page did not show that the Desk had answered. This takes the place of what "Open" says of a fault not known and of what "The author's choices" says of the person not being asked: the Desk replied, and no turn was lost there. The lost turns and the unreadable plans that SAL-PL-95a mends were found by reading the code, and the person did not report them. SAL-PL-95a comes first because the item shows the standing that `Escalations` gives, which rests on the tries and the answering turn that SAL-PL-95a has the conversation keep. In the command bar, in the Desk's conversation, each matter a Specialist passed up (`DeskFeed.PassedToDesk`, drawn now by `OtherView` with the badge "Ended") becomes an item of its own kind, with its widget in `src/Salon.UI/IWorldFeed.cs` and its view under `src/Salon.UI/World/Widgets`. The item's time is the pass-up's (`ConversationState.PassedAt` of the Specialist's conversation, as `EscalationWidgets` uses the Desk's), and no later turn of the Specialist or the Desk moves it. The feed places the item among the conversation's messages by that time, so that `ConversationRows` joins items into one row only where no message lies between them. The item's standing is the one `Escalations` gives for the Desk's key of the matter: `GapDeskKey` for a gap, the same key for a matter of a task of no plan, and `DeskKey` with its plan for a matter of a plan's task. The standing is read on the folded line without opening it: "Waiting for the Desk's turn", "Being answered", "Answered" or "Not answered: the turn failed". A turn whose process is gone is not "Being answered". An answered item has a "Reply" button beside its line, which scrolls to the last message of the Desk's turn that answered and focuses it; where that turn said nothing, the item has no button. An item not answered is an open card with the reason. A gap not answered says "Send the Desk a message to try again." and waits on the person: in the closed bar's count, as a sign on the Desk's mark and in the repository's count (`DeskFeed.Asks`, `WaitRule`). No button on the card answers a gap. A matter of a task or a plan not answered says that it waits on the person at its task or escalation, and is not counted a second time. A matter of a task or a plan that the Desk was never told of, and that no longer waits, is shown ended. In `docs/salon/styles/layout.md`, the rule that every pending item has one shape says what this item does while it waits for the Desk, when it is answered and when it is not. In `docs/salon/manual/page.md`, update what the Specialists part says of a matter passed to the Desk, the bullet "Every pending item has one shape", which names the item views and says when an item is open, answered or ended, and the list of scenes in the bullet "`serve --mock <scene>`". Add a scene `passed-up` to `src/Salon.Mock/Scenes.cs` with a matter in each state and the Desk's reply, and look at it in light and dark, at 1280 x 720 and 390 x 844, saying in the account the words shown for each standing and what the pictures showed. Tests: in `tests/Salon.Host.Tests`, copying the `PassedAt` tests of an escalation's time in `DeskTests.cs`, an item keeps its time and place after the Specialist takes a later turn, it does not say answered while the Desk's turn runs or after one failed, and a gap not answered makes the Desk wait on the person until a later turn ends well.
>
> This is step SAL-PL-95b of the plan in docs/salon/plans/SAL-PL-95-specialist-gaps-get-a-desk-turn.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-95b` is built and ticked: each matter a Specialist passes to the Desk now has its own item, which keeps the time of the pass-up and shows how it stands.  **Words shown for each standing**  \| Standing \| What the page shows \| \|---\|---\| \| Waiting \| "Waiting for the Desk's turn", on a folded line \| \| Being answered \| "Being answered", on a folded line \| \| Answered \| "Answered", on a folded line, with a "Reply" button (tooltip "Go to the Desk's reply") \| \| Not answered \| "Not answered: the turn failed", as an open card with the reason \| \| No longer waiting, and the Desk never told of it or never answered it \| "Ended", greyed \|  A card that wasn't answered also says what to do: - **A Specialist's own matter:** "Send the Desk a message to try again." - **A task's matter:** "It waits on you at its task." - **A plan's matter:** "It waits on you at its escalation."  Only the Specialist's own matter is counted as waiting on you. A task's or plan's matter that has since moved on shows "Ended", because "it waits at its task" would no longer be true.  **What the pictures of the new `passed-up` scene showed** - **1280 x 720, light and dark:** waiting and being-answered lines showed title and standing on one line, and the unanswered cards showed their reason and sentence. The answered line had "Reply" beside it. - **390 x 844, light and dark:** at first the long standings cut titles down to "Old…". I changed the style so the standing now wraps under the title, and "Reply" sits below "Answered". - **Counting:** the closed bar, the Desk's mark and the repository each showed 1, for the one unanswered matter of a Specialist's own. I checked the closed bar and mark at 1280 light. - **Reply:** pressing it scrolled to the Desk's message and gave it a blue focus outline. I pressed it in the light pictures at both sizes.  I also fixed the "Reply" tooltip, which first showed `Desk&apos;s`. The `long-conversation` and `actions` scenes, checked at 1280 x 720 light, looked unaffected.  **Tests:** the build passes, and so do the test classes I selected, including the new ones. They cover the item's time and place after later turns, the standings while the Desk's turn runs and after it fails, and the "Reply" button. I didn't run the whole suite; the check step does that.  **Not verified** - No test passes up the matter of a real escalated task or plan. How those find their standing has only been read through, not run. - I didn't reproduce your project-nova case on a live server. The mock scene sets each standing itself, so the pictures don't exercise the server's part. | 483458 | 66c7b682 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: An archived plan task's answered matter shows "Ended"   `DeskFeed.Passed` (src/Salon.Host/DeskFeed.cs) finds the task of a `task:<id>:...` key in `_tasks.Tasks`. That list leaves out archived tasks (`ITaskFeed.Tasks`: "The tasks of every repository that are not archived"), and `ITaskCommands.MayArchive` lets any finished task be archived. Once the person archives the plan's task, `task` is null, so `key` stays the bare `task:...` key. The Desk was never told under that key; it was told under `plan:<address>:task:...`. `Escalations.Standing` then gives `Waiting`, `waits` is false and `Told` does not hold the key, so the item goes from "Answered" with "Reply" to "Ended" with no way to the Desk's answer. The Desk did answer, and that is the fault this step is to mend. A matter being answered or waiting for its turn is misread in the same way.      Take the plan from `_tasks.Find(repository, taskId)`, which finds a task "archived or not" and is used elsewhere in this class. Keep `waits` false for an archived task (one not in `_tasks.Tasks`), or an escalated task that was archived would be drawn as an open card saying it waits on the person.      No test reaches the `DeskKey` branch, as the author's account says. Add one in `SpecialistFeedTests` or `DeskTests`: a matter of a plan's task, told to the Desk under `Escalations.DeskKey` and answered by a turn that ended well, reads `Answered` with its `Reply`, and still does once the task is archived. Found by reading the code; not reproduced. - to fix: New UI test took the doc comment of `FocusedOn`   In tests/Salon.UI.Tests/ConversationRowsViewTests.cs:402 the new test `Reply_goes_to_the_desks_message_and_a_tasks_matter_left_unanswered_is_not_marked_as_waiting` was inserted between `/// <summary>The script was last asked to focus this item, or the box to write in where none is given.</summary>` and the helper it describes, `FocusedOn` (now line 421). The summary now describes the wrong member and the helper has none. Move the test below `FocusedOn`, or above the comment.      Two comments in src are also no longer true, now that a task's or a plan's matter is drawn open without being counted: `RowAction.Open` in src/Salon.UI/ConversationRows.cs says "It waits on the person now.", and the summary of `OpenCards` in src/Salon.UI/World/ConversationView.razor says `data-open-action` marks each open action. Correct both in the same pass. - follow-up: Left edge of the "Reply" focus outline is cut off   After "Reply" is pressed, the outline round the Desk's message lacks its left side, at 1280 x 720 dark and at 390 x 844 light. `.conversation li[data-message]:focus` in salon.css sets `outline-offset: 2px`, and the scrolling list clips what falls outside its left edge. A negative offset, or an inset shadow, would show it whole. The message is still plainly marked. - unverified: The project-nova case on a running server   The scene `passed-up` sets each standing itself, so no picture exercises `DeskFeed`. The feed's tests cover a gap answered, being answered, failed and answered later. Once the build is installed, open the conversation of project-nova's Desk: the matter that its Specialist Interface passed up on 26 December 2026 should stand at the time it was passed up, before the Desk's answer of 18:20:26Z, read "Answered", and have a "Reply" that goes to the last message of that turn. | 320818 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-95b` is built and ticked. Each matter a Specialist passes to the Desk has its own item, which keeps the time of the pass-up and shows how it stands. The review's two faults and its outline follow-up are fixed.  **Words shown for each standing**  \| Standing \| What the page shows \| \|---\|---\| \| Waiting \| "Waiting for the Desk's turn", on a folded line \| \| Being answered \| "Being answered", on a folded line \| \| Answered \| "Answered", on a folded line, with a "Reply" button (tip "Go to the Desk's reply") \| \| Not answered \| "Not answered: the turn failed", as an open card with the reason \| \| A task's or plan's matter that no longer waits, and that the Desk was never told of or failed to answer \| "Ended", greyed \|  A card that was not answered also says what to do: - **A Specialist's own matter:** "Send the Desk a message to try again." Only this one is counted as waiting on you. - **A task's matter:** "It waits on you at its task." - **A plan's matter:** "It waits on you at its escalation."  **Fixed in this attempt** - **Archived plan task:** an answered matter showed "Ended" and lost its "Reply" once you archived the task. It now stays "Answered". An archived task is never drawn as an open card. - **Tests:** new ones cover a task's matter with and without a plan, answered or failed, before and after archiving. They use an escalated task written for the test. - **"Reply" outline:** its left edge was cut off, and it now shows whole. - **Comments:** I put a test's misplaced summary back and corrected two comments that were no longer true.  **What the pictures of the `passed-up` scene showed** - **1280 x 720 and 390 x 844, light and dark (last attempt):**   - At 1280, waiting and being-answered lines fitted title and standing on one line.   - Unanswered cards showed their reason and sentence, and the answered line had "Reply" beside it.   - At 390, long standings first cut titles to "Old…", so the standing now wraps under the title, with "Reply" below "Answered". - **Counting:** the closed bar, the Desk's mark and the repository each showed 1, for the one unanswered matter of a Specialist's own. The closed bar and mark were checked at 1280 light. - **After the outline change:** I pressed "Reply" at 1280 dark and 390 light only. It scrolled to the Desk's message, focused it and drew a whole outline. - **Other scenes:** `long-conversation` and `actions`, checked last attempt at 1280 x 720 light, looked unaffected.  **Tests:** the build passes. The first-tier tests in `SpecialistFeedTests`, `ConversationRowsViewTests`, `EscalationItemsTests`, `DeskTests` and `SkinSeamTests` pass. I did not run the whole suite; the check step does that.  **Not verified:** I did not reproduce your project-nova case on a running server, and the mock scene does not use the server's code. After installing, open that Desk's conversation. The Specialist Interface matter of 26 December 2026 should stand before the Desk's 18:20:26Z answer, read "Answered", and have a working "Reply". | 136547 | 5bbb9db7 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: The project-nova matter on a running server   The scene `passed-up` sets each standing itself, so no picture goes through `DeskFeed`; only the feed's tests do. After installing the build, open the conversation of project-nova's Desk. The matter its Specialist Interface passed up on 26 December 2026 should stand at the time it was passed up, before the Desk's answer of 18:20:26Z, read "Answered", and have a "Reply" that scrolls to the last message of that turn and focuses it. | 323426 |  |

## Stopped attempts

- review attempt 2: began anew

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,948 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,951 tests passed

## Tool calls

- implement attempt 1: `read_file` 67, `search_files` 60, `list_files` 4, `build` 3, `look` 14, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 26, `build` 1, `search_files` 11, `look` 5, `test` 1
- implement attempt 2: `search_files` 20, `read_file` 11, `test` 4, `build` 1, `look` 7
- review attempt 2: `read_file` 28, `build` 2, `search_files` 8, `look` 11, `test` 2

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- compressed: implement attempt 1: session compressed 2 times; tokens before each: 170393, 168470
- waited: 16 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- unverified: The project-nova matter on a running server   The scene `passed-up` sets each standing itself, so no picture goes through `DeskFeed`; only the feed's tests do. After installing the build, open the conversation of project-nova's Desk. The matter its Specialist Interface passed up on 26 December 2026 should stand at the time it was passed up, before the Desk's answer of 18:20:26Z, read "Answered", and have a "Reply" that scrolls to the last message of that turn and focuses it."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/SpecialistPicture.cs`
- `src/Salon.Engine/SpecialistPictures.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/ConversationRows.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/Widgets/PassedView.razor`
- `src/Salon.UI/World/Widgets/WidgetTable.cs`
- `src/Salon.UI/wwwroot/chat.js`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/SpecialistFeedTests.cs`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
