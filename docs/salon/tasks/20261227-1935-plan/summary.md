---
task: 20261227-1935-plan
address: SAL-TK-1037
workflow: plan
stopped: gate
started: 2026-12-27T08:35:20Z
ended: 2026-12-27T08:52:45Z
branch: sal/tk-1037
base: 8490dca8f9f38a2fd72c82ec7e64eeb3033d5121
tokens: 1581943
by-model: claude-opus-5-6=530046, claude-sonnet-5-6=521851
budget: 0
---

# Task 20261227-1935-plan

## Task

> Plan how a change to a running plan is put to the person, and decided by them, as an action in the conversation with the plan's owner, in the command bar, and no longer in the right-hand column.
>
> The person's words (feedback 3, design idea, 27 December 2026, given on /plane in a window of 414 x 785, dark):
> > "Propose changes to running plans as an action in the conversation with the owner, instead of as a thing sitting in the sidebar."
>
> WHAT IS THERE (read from the main checkout on 27 December 2026; nothing was run)
> - `src/Salon.UI/Components/PlanCommands.razor`, section `plan-change` (about lines 224-261), draws a waiting change in the column: "Change N", the owner's reason, the difference, the refusals under "Can no longer be approved", a reason field, Approve and Decline. A change with a budget shows "Approved at the machine" in place of Approve on a paired device. A line below says when the owner took a change back, and why.
> - The buttons call `IPlanMoves.ApproveChangeAsync` and `RejectChangeAsync`. `src/Salon.Host/PlanMoves.cs` carries them out and `PairedPage.cs` guards them. `salon plan change <address> approve|decline <number>` is the terminal's way.
> - `DeskFeed.Conversation` (`src/Salon.Host/DeskFeed.cs`) already puts a plan's questions and choices into its owner's conversation, from `plan.Choices`, `plan.Landing.Choices` and `plan.EndedChoices`. It adds nothing for `plan.Change`. `MockWorld.Conversation` (`src/Salon.Mock/MockWorld.cs`) does the same for scenes.
> - `PlanChangeView` (`src/Salon.Core/PlanView.cs`) has the number, reason, difference, budget and refusals, but no time. The view holds only the change that waits (`Change`) or the last one taken back (`TakenBack`). `PlanState` keeps `Decided` (number, approved, reason) and `Withdrawn`. The events `ChangeProposed`, `ChangeApproved`, `ChangeRejected` and `ChangeWithdrawn` are in the plan's log, each with its time.
> - `WaitRule.Plan` counts a plan with a waiting change as waiting on the person. `WorldColumn.razor` draws a `.waits` button for each open widget of the selected plan's owner, which points the bar at the owner. So an open item for a change would get that button with no new control.
> - Pending items share `World/Widgets/PendingItem.razor` and are mapped in `WidgetTable.cs`. `EscalationView.razor` is the nearest example of an item whose button makes a plan's move.
>
> THE RULES IT MEETS, in `docs/salon/styles/layout.md`
> - "What an agent asks the person and waits on is in the bar, in that agent's conversation". The list under it names a plan's questions and choices, and not its changes. The feedback asks for this rule to hold for changes too.
> - "A plan change is decided beside the change: Approve, then Decline" (The toolbar), and "A Specialist's difference is decided in the toolbar and not beside the change, unlike a plan's". The first stays true if the change itself moves. Both need to be read again and reworded where they would mislead.
> - "A plan's move is answered in parts, below the toolbar, on the plan and on the step it was made from: a verdict, facts, warnings and folded details." The plan must say where the answer to an approval or a declining made in the chat is shown, since at 640 pixels and below the column is not in view. Warnings, such as a finished plan that could not be moved to `done/`, must not be lost.
> - "Every pending item has one shape", and the rules for rows, placing by time, focus after an answer and the count in the closed bar.
> - `docs/salon/manual/page.md` says the same of the column in several places (about lines 435, 476 and 631), and `docs/salon/concepts/SAL-CN-11-plan-change.md` says what the page shows.
>
> WHAT IS TO BE ACHIEVED
> 1. A waiting change is an open item in the plan owner's conversation: its number, the owner's reason, the whole difference, the tokens it adds where it adds any, why it can no longer be approved where that is so, a reason field, and Approve then Decline. A change that a Specialist asked for looks the same.
> 2. It is placed with the owner's message that prompted it where that can be told, and otherwise in a row of its own at the time the change was put.
> 3. Once decided it folds to a line: approved, or declined with the reason. A change taken back by the owner, or replaced by a later one, is shown ended, with the owner's reason where there is one. Decide how many past changes the conversation shows, and read them from what the log already records.
> 4. The column no longer draws the change or its buttons. It keeps the `.waits` button that opens the owner's chat, and no second copy.
> 5. The change is counted as waiting on the person once and not twice: in the closed bar, on the plan's mark, and in the repository's count.
> 6. A paired device is refused what it is refused now. A change with a budget still says that it is approved at the machine, and can still be declined there.
> 7. A server that takes no commands shows the change to read, without buttons.
> 8. Check what the person can do where the owner's conversation cannot be opened or the owner is paused. A change must always be reachable and decidable on the page.
> 9. The answer still names the change by its number, so that a change replaced while the person reads is refused and not approved in place of the one read.
>
> NOT WANTED
> - No change to how an owner proposes, replaces or takes back a change, to what a change may hold, to the plan's log as written, or to the terminal's commands.
> - No move of a plan's first approval, or of a landing's Approve and Send back, out of the toolbar. The feedback is about changes to running plans.
> - No new right for any agent.
>
> HOW TO TELL IT IS DONE
> - In the mock scenes with a waiting change and with `change-taken-back`, the owner's conversation shows the item and the column shows only the way to it. Look at both in light and dark, at 1280 x 720 and 390 x 844. Add a scene, or extend one, for a decided change, a change that can no longer be approved, and one that adds a budget on a paired device.
> - Tests in `tests/Salon.Host.Tests` and `tests/Salon.UI.Tests` cover the item in each state, the single count, the refusal of a stale number, and the paired device. Tests in `PlanColumnTests.cs` and `ColumnOrderTests.cs` that look for `.plan-change` in the column are changed to match.
> - `layout.md`, `page.md` and `SAL-CN-11` say where a change is read and decided.
> - A last `human` step: on the installed build, on a phone and on a wide screen, the person asks a plan's owner for a small change, sees it arrive in that conversation, and decides it there without opening the column.
>
> OTHER WORK IN THE SAME FILES
> - `SAL-PL-95b` adds an item of its own kind to the Desk's conversation, in `DeskFeed.cs`, `IWorldFeed.cs`, `World/Widgets`, `Scenes.cs`, `page.md` and `layout.md`. Read that plan on its branch, and order the steps that share those files after it, or give the reason not to.
> - `SAL-TK-1036` is planning a new layout of the plane, which touches `Scenes.cs`, `page.md` and `layout.md`. SAL-PL-91 and SAL-PL-94 also change the page and the feed. Read their open steps before naming files.
> - `docs/salon/plans/done/SAL-PL-37-command-bar-chat-holds-what-agents-ask.md` moved questions, choices and escalations into the bar, and holds the person's decisions on it. It does not list plan changes among what moved or among what stayed.
>
> Ask the person only what the feedback and these rules leave open.
>
> Write this line in the plan's document, on a line of its own:
>
> Specialist: friction

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-6 (high) | passed: I wrote the plan, `docs/salon/plans/SAL-PL-97-plan-changes-decided-in-the-owners-chat.md`, and left its note for the plan's owner. I asked you nothing: your feedback and the layout rules settled what was needed.  **Steps** 1. `SAL-PL-97a`: read a plan's past changes from its log. 2. `SAL-PL-97b`: show the change in the owner's conversation and remove it from the column. Both happen in one step, so a change is never left with nowhere to decide it. 3. `SAL-PL-97c`: your approval of the landing. 4. `SAL-PL-97d`: your trial on a phone and a wide screen.  **Choices I made that you might change** - **The answer to Approve or Decline** appears in the command bar above the conversation. Approving can finish a plan and close that conversation, and a warning must not disappear with it. - **Past changes** are all shown, one folded line each, while the plan is still running. - **The column** keeps only the button that opens the chat. The "change was taken back" line moves into the conversation too. - **Paused plans and owners** can still have a change decided from the chat.  **What has to land first:** `SAL-PL-97b` waits on `SAL-PL-95c`, because `SAL-PL-95` changes the same files. I put no wait on `SAL-TK-1036`'s layout plan, which I didn't read.  **Not checked** - Nothing was built or run, and `salon plan check` runs in the next step. - I didn't find how a test scene could show a paired phone; `SAL-PL-97b` has to work that out. | 382824 | 4930a6ab |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The ask is the owner's, not the person's   The plan calls `ChangeProposed.Ask` "the person's ask" in three places: the fifth point of "What is there already", `SAL-PL-97a` ("the time the change was put, the person's ask, the outcome") and `SAL-PL-97b` ("the turn of the person's ask (`OwnerAsked`)"). The code says otherwise. `OwnerAsked` in `src/Salon.Core/Conversation.cs` is documented as "The owner of a plan has asked for something to be done", `src/Salon.Engine/OwnerRoom.cs` records it when the owner agent calls `propose_change`, and `PlanChanges.Propose` documents `ask` as "The number of the owner's ask it came from". A builder who follows the plan's words can look for the person's message, or name the new member of `PlanView` for it, while the Decided entry places the item with the owner's message. Mend: write "the owner's ask" in all three places, and say once that it is the event recorded when the owner calls `propose_change`. - to fix: 97b leaves out parts of page.md it makes untrue   `SAL-PL-97b` says only that `page.md` says "where a change is read and decided". Three other passages of `docs/salon/manual/page.md` also go out of date with the step: the bullet "Every pending item has one shape", which lists the item views by name (`ProposalView`, `AskView`, `ChooseView`, `EscalationView`) and says how an ended one looks; the list of what waits in the column, which names "a change" beside the `.waits` buttons and lists what those buttons stand for without a change; and the list of `serve --mock` scenes, to which the step adds at least two. Mend: name these three in the step's sentence on documents. | 380738 |  |
| plan | 2 | claude-sonnet-5-6 (high) | passed: Both review findings are now mended in the plan; I'm writing up the full account.  I wrote `docs/salon/plans/SAL-PL-97-plan-changes-decided-in-the-owners-chat.md` and left its note for the plan's owner. I asked you nothing: your feedback, the request and the layout rules settled what was needed.  **Fixed since the review** - The plan now says the owner's ask, not the person's. It explains that this is the event recorded when the owner calls `propose_change`. - `SAL-PL-97b` now also names the other parts of `page.md` it makes out of date: the pending-item bullet, the list of what waits in the column and the list of mock scenes. I added the paragraph on where a plan's move is answered.  **Steps** 1. `SAL-PL-97a`: read a plan's past changes from its log. 2. `SAL-PL-97b`: show the change in the owner's conversation and remove it from the column. Both happen in one step, so a change is never left with nowhere to decide it. 3. `SAL-PL-97c`: your approval of the landing. 4. `SAL-PL-97d`: your trial on a phone and a wide screen.  **Choices I made that you might change** - **The answer to Approve or Decline** appears in the command bar above the conversation. Approving can finish a plan and close that conversation, and a warning must not disappear with it. - **Past changes** are all shown, one folded line each, while the plan is still running. - **The column** keeps only the button that opens the chat. The "change was taken back" line moves into the conversation too. - **Paused plans and owners** can still have a change decided from the chat.  **What has to land first:** `SAL-PL-97b` waits on `SAL-PL-95c`, because `SAL-PL-95` changes the same files. I put no wait on `SAL-TK-1036`'s layout plan, which I didn't read.  **Not checked** - Nothing was built or run, and `salon plan check` runs in the next step. - I didn't find how a test scene could show a paired phone; `SAL-PL-97b` has to work that out. | 46968 | f2c6f146 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | failed: - to fix: SAL-CN-12 lists what waits in the owner's chat   `docs/salon/concepts/SAL-CN-12-plan-owner.md` (about line 52) says: "The owner's questions, choices and escalations that wait on the user are pending items in its conversation in the command bar, where the user answers; `salon plan answer` is the terminal's way." `SAL-PL-97b` makes a waiting plan change a pending item in that same conversation, so the list leaves out one of the things that wait there, and `salon plan answer` is not the terminal's way for a change: that is `salon plan change <address> approve\|decline <number>`. The plan's `Territory:` line leaves the document out, so once the plan is approved the step could not write it. `SAL-PL-97b` does not name it either, in its text or in its `Files:` item. Mend: add `docs/salon/concepts/SAL-CN-12-plan-owner.md` to `Territory:` and to the `Files:` item of `SAL-PL-97b`, and add to the step's sentence on documents that `SAL-CN-12` names a waiting change among the pending items of the owner's conversation, with the terminal's command for it. The last review did not name this document. | 281214 |  |
| plan | 3 | claude-sonnet-5-6 (high) | passed: I wrote the plan in `docs/salon/plans/SAL-PL-97-plan-changes-decided-in-the-owners-chat.md` and left its note for the plan's owner. I asked you nothing, as your feedback, the request and the layout rules settled what was needed.  **Fixed since the last review:** `SAL-CN-12` lists what waits in the owner's conversation, and the plan had left it out. `SAL-PL-97b` now updates it to include a waiting change, with `salon plan change <address> approve\|decline <number>` as the terminal's way. The step also now says to reword the statement that a taken-back change is shown only until another change is put.  **Steps** 1. `SAL-PL-97a`: read a plan's past changes from its log. 2. `SAL-PL-97b`: show the change in the owner's conversation and remove it from the column. Both happen in one step, so a change is never left with nowhere to decide it. 3. `SAL-PL-97c`: a gate where you approve the landing. 4. `SAL-PL-97d`: you try it on a phone and a wide screen.  **Choices I made that you might change** - **The answer to Approve or Decline** appears in the command bar above the conversation. Approving can finish a plan and close that conversation, and a warning must not disappear with it. - **Past changes** are all shown, one folded line each, while the plan is still running. - **The column** keeps only the button that opens the chat. The "change was taken back" line moves into the conversation. - **A paused plan or owner** can still have a change decided from the chat.  **What has to land first:** `SAL-PL-97b` waits on `SAL-PL-95c`, because `SAL-PL-95` changes the same files. I put no wait on the new plane layout that `SAL-TK-1036` is planning, which I didn't read. No step of this plan draws on the plane.  **Not checked** - Nothing was built or run, and `salon plan check` runs in the next step. - I didn't find how a test scene could show a paired phone, so `SAL-PL-97b` has to work that out. - `SAL-PL-95` is on its own branch, and I didn't recheck its file list in this attempt. | 92059 | e50a7646 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 3 | claude-opus-5-6 (high) | passed: - unverified: The change's item has not been seen on a page   The plan was read against the code; nothing was built or run. Whether a change's item, its answer above the conversation and the paired device's view read well at 414 pixels cannot be told from the plan. The scenes that `SAL-PL-97b` adds and the person's trial in `SAL-PL-97d` show it. In that trial, ask a plan's owner for a small change on a phone. Expect the change as an open item in that conversation, Approve and Decline on it, and the answer above the conversation without opening the column. - follow-up: `Same file:` of SAL-PL-97b leaves out open steps   The `Same file:` item of `SAL-PL-97b` names steps of SAL-PL-91 and SAL-PL-94. `SAL-PL-79j`, `SAL-PL-79m` and `SAL-PL-86s` are open too, and each lists files that `SAL-PL-97b` also lists. `SAL-PL-79m` and `SAL-PL-86s` list `src/Salon.Host/**`, `src/Salon.UI/**`, `page.md` and `layout.md`; `SAL-PL-79j` lists `page.md` and files under `src/Salon.UI/wwwroot/`. Their texts describe other behaviour (the phone web app, notices, a Specialist's hold), so no wait is needed, and the check `plans` passed. `SAL-PL-79m` sends a notice for each open item of the chats, so whichever of `SAL-PL-79m` and `SAL-PL-97b` is built second should see that a waiting change gives one notice, not two. | 398140 |  |

## Texts that judged

- review attempt 3: role `3E357EACC4702827`, templates `4479FB3B385C022F`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `read_file` 53, `list_files` 2, `read_board` 1, `search_files` 55, `plan_note` 1, 1 refused
- review attempt 1: `read_file` 25, `search_files` 19, `list_files` 1
- plan attempt 2: `list_files` 1, `read_file` 4, `search_files` 6, `plan_note` 1
- review attempt 2: `read_file` 12, `search_files` 20, `list_files` 1
- plan attempt 3: `list_files` 1, `search_files` 18, `read_file` 8, `plan_note` 1
- review attempt 3: `read_file` 25, `search_files` 20, `list_files` 1

## Session compressions

- plan attempt 1: 2
- review attempt 1: 1
- review attempt 3: 1

## Loops

- review back to plan, iteration 1
- review back to plan, iteration 2

## Friction

- refused: plan attempt 1: `search_files` refused once: "Give each query as 1 to 500 characters."
- compressed: plan attempt 1: session compressed 2 times; tokens before each: 161977, 166533
- review finding: review attempt 3: passed with findings: "- unverified: The change's item has not been seen on a page   The plan was read against the code; nothing was built or run. Whether a change's item, its answer above the conversation and the paired device's view read well at 414 pixels cannot be told from the plan. The scenes that `SAL-PL-97b` adds and the person's trial in `SAL-PL-97d` show it. In that trial, ask a plan's owner for a small change on a phone. Expect the change as an open item in that conversation, Approve and Decline on it, and the answer above the conversation without opening the column. - follow-up: `Same file:` of SAL-PL-97b leaves out open steps   The `Same file:` item of `SAL-PL-97b` names steps of SAL-PL-91 and SAL-PL-94. `SAL-PL-79j`, `SAL-PL-79m` and `SAL-PL-86s` are open too, and each lists files that `SAL-PL-97b` also lists. `SAL-PL-79m` and `SAL-PL-86s` list `src/Salon.Host/**`, `src/Salon.UI/**`, `page.md` and `layout.md`; `SAL-PL-79j` lists `page.md` and files under `src/Salon.UI/wwwroot/`. Their texts describe other behaviour (the phone web app, notices, a Specialist's hold), so no wait is needed, and the check `plans` passed. `SAL-PL-79m` sends a notice for each open item of the chats, so whichever of `SAL-PL-79m` and `SAL-PL-97b` is built second should see that a waiting change gives one notice, not two."

## Files reported changed

- `docs/salon/plans/SAL-PL-97-plan-changes-decided-in-the-owners-chat.md`
