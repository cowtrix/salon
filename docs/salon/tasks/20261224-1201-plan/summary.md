---
task: 20261224-1201-plan
address: SAL-TK-796
workflow: plan
stopped: gate
started: 2026-12-24T01:01:02Z
ended: 2026-12-24T01:07:38Z
branch: sal/tk-796
base: 35d43036252f7c8fbfc1865d982924879858f27b
tokens: 406596
by-model: claude-opus-5-5=97542, claude-sonnet-5-5=211512
budget: 0
---

# Task 20261224-1201-plan

## Task

> Write a plan that puts each pending action of an agent's conversation beside the message that prompted it.
>
> ## What the person asked, 24 December 2026
>
> - "Let's also consider how we could make actions embed more naturally in conversations with agents. Currently they can be a little floating at the top and contextless from their original invokation"
> - "I'd consider the possibility of extending the chat window over to the right, and having a separate scrolling column with pending actions that sit beside the conversation message that prompted it. Both scroll views scroll together, and we can show a hidden actions below/above in the UX"
> - "On a decent sized screen we have space, and dealing with responsive layout is a future task in and of itself"
>
> ## The design the person agreed to
>
> 1. While something is pending, the command bar's panel extends to the right with a column of pending actions. Each stands beside the message that prompted it. With nothing pending there is no column, and the panel has its present width.
> 2. Messages and actions scroll together as one. One scroll area, with a message and its actions in one row, is suggested over two areas kept in step.
> 3. Pending actions out of sight are shown at the top and the bottom of the column, with how many are above and below. Pressing one goes to the nearest. These replace the "Waiting on you" strip in the panel.
> 4. An action is compact: a title, a line and its buttons, with the rest behind "Details". Several actions of one message stack.
> 5. An answered or ended action is one line under its message, and no longer in the column.
> 6. A message says in a few words what prompted it, such as the task that escalated, where salon knows.
> 7. It holds for every agent's conversation: Desks, plans' owners, Specialists and a planning task's agent, and for the Desk's drafts. An action that no message prompted, such as a plan's choice at a gate, says what it belongs to, such as the gate.
>
> Narrow windows are not part of this. They keep today's arrangement, and the plan spends no step on them.
>
> ## What is known, read from the code at 7f641954
>
> - `docs/salon/styles/layout.md`, "The command bar", says open items stand first, above the messages. This design replaces that rule. `src/Salon.UI/World/ConversationView.razor` draws it so, with drafts above the items.
> - An item holds no link to the turn or message it came from. Proposals and forks are placed by their number in the log (`DeskFeed.cs`).
> - In the logs of the two Desks and a Specialist, 137 of 217 turns made a proposal, a fork or an escalation. In all 137 the agent's last words came after the act was recorded, and 42 made more than one.
> - An escalation's item is made from the plan's log and set after all that was said. Its time is when the server first saw it, so a restart changes it (`EscalationWidgets.Items`). The Desk's own log holds a `PassedUp` for it.
> - SAL-PL-75 records why salon gave a turn (`TurnStarted.Cause`), but not which task or plan.
> - Older logs lack whatever the plan adds, and must still read.
>
> ## What the plan should do
>
> - Build the panel first on made-up conversations, and end that part at a gate where the person tries it on the page before it is joined to real ones. The scenes hold: several actions of one message, an action far up a long conversation, a tall action beside a short message, an action that no message prompted, and answered ones.
> - Any step that changes the conversation view comes after SAL-TK-795, which changes it now. Write that in the step's braces.
> - Weigh keyboard use, focus after an answer, and a new message arriving while the person reads.
> - Change `layout.md` and `docs/salon/manual/page.md` with the code.
> - Put a choice to the person only where these words leave it open.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote plan SAL-PL-76 in `docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md`. I had no shell, so I did not run `salon plan check` or build anything. I read what the plan says of the code from source at `35d43036`.  - **Steps a–f:** build the column on made-up conversations. They cover the row grouping, the `actions` mock scene (your five cases), the view and panel extension, the hidden-action markers, compact actions, focus after an answer, and messages arriving while someone reads. Step f is a gate where you try it on the page, and no real conversation is joined to it before then. - **Steps g–k:** join it to real conversations. They cover the log's turn links, the Desk, owner and Specialist feeds, escalations with a stable time, the planning task's agent and drafts, and a closing gate k. - **Order after SAL-TK-795:** steps c, d and e change `ConversationView.razor`, and c is written `{after b, SAL-TK-795}`. Step j also changes the view, and it comes after c, d and e through the chain. - **Documents:** `layout.md` and `docs/salon/manual/page.md` change inside steps c and e. `SAL-CN-3-escalation.md` changes in step i. - **Where an action stands:** beside the agent's last message of the turn that raised it, since in all 137 logged act turns the agent's last words came after the act. A turn with an act and no message gives the action a row of its own, headed by what it belongs to. - **The link:** read from log order through `OpenTurn`, so older logs read without a new field. Only `TurnStarted` gains an optional `Subject`, for the task or plan that prompted the turn. - **Narrow windows:** `ConversationView` takes a `Spread` flag from a media query in `chat.js`, and keeps today's arrangement until the script reports. CSS alone cannot keep today's order. I'd rework this if you'd rather use CSS only. - **Two things left open for steps to find out:** whether the Desk's `PassedUp.Key` matches the escalation item's key (step i), and what owners and Specialists record for what they put up (step h). - **No question or choice for you:** your words settled everything else, so no choice line is in the plan.  I also left a note for the plan's owner and posted nothing to the board. | 116240 | 81a0e1e7 |
| check | 1 | driver | failed: check failed: plans | 0 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I fixed the plan check's complaints in `docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md`. I had no shell, so I did not run `salon plan check` on the result. I checked title lengths by hand.  **What I changed this attempt** - **Titles:** I shortened the titles of steps c, e, g, h, i, j and k to 40 characters or fewer. - **Letters:** The old step `i` used a letter that new steps may not take. The steps after h are now j, k and m. The old i, j and k became j, k and m. I updated the `after` waits, the gate's `Read:` lines and the "Open" and "Verification" references to match. - **Wrong reference:** One line said the `layout.md` rule is replaced in step d. It is replaced in step c, and I corrected it.  **The plan as it stands** - **Steps a–f** build the column on made-up conversations:   - Step a groups messages and their actions into rows.   - Step b adds the `actions` mock scene with your five cases.   - Steps c, d and e build the view with rows and the column, the hidden-action markers, and compact actions with focus and arrivals.   - Step f is the gate where you try it on the page. No real conversation uses the column before then. - **Steps g–m** join it to real conversations:   - Step g makes the log fold remember each line's turn, and adds an optional `Subject` to `TurnStarted`.   - Step h makes the Desk, owner and Specialist feeds set each action's row.   - Step j ties an escalation to the Desk's turn and gives it a stable time.   - Step k covers the planning task's agent and the Desk's drafts.   - Step m is the closing gate. - **Order after SAL-TK-795:** Step c waits on `SAL-TK-795`, and steps d and e follow c. - **Documents:** `layout.md` and `docs/salon/manual/page.md` change inside steps c and e, and the page manual also changes in step b. The escalation concept `SAL-CN-3-escalation.md` changes in step j. - **Where an action stands:** Each action stands beside the agent's last message of the turn that raised it. A turn with an action and no message gives the action a row of its own, headed by what it belongs to. - **Narrow windows:** `ConversationView` takes a `Spread` flag set from a media query in `chat.js`. Until the script reports, the view keeps today's arrangement. A stylesheet alone cannot keep today's order, so I used the script. - **Open for steps to find out:**   - Whether the Desk's `PassedUp.Key` matches the escalation item's key (step j).   - What owners and Specialists record for what they put up (step h). - **Choices:** The plan has no choice line, because your words settled the rest.  I left the note for the plan's owner and posted nothing to the board. I made no code changes. | 43970 | bb488fc4 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Drafts are placed by turn, but rows are keyed by message   SAL-PL-76a keys a row by a message's id: `ConversationItem.Row` is "the id of the message the item stands beside", and `ConversationRows.Of` groups by it. SAL-PL-76c then says "Drafts join the rows by `DraftItem` turn (a field the step adds as optional)", and SAL-PL-76k gives each draft "its `Turn` from `DraftMade` … and so its row". Messages carry no turn on the page (`WorldMessage` has none, and DeskFeed names them `m{seq}`), so the view cannot map a draft's turn to a row. Two further problems follow. The scene of SAL-PL-76b "holds a draft", but the draft's field only exists from SAL-PL-76c. SAL-PL-76c's `Files:` leaves out `src/Salon.Mock/MockWorld.cs`, so the made-up draft never gets a place before the gate SAL-PL-76f. Fix: in SAL-PL-76a, give `DraftItem` the same `Row` (message id) as the other items, so `ConversationRows.Of` places drafts. Have SAL-PL-76b set it in the scene. Have SAL-PL-76k fill `Row` from `ConversationState.RowOf` of the `DraftMade` turn, as SAL-PL-76h does for proposals. - to fix: Step b tests the shape of made-up data   SAL-PL-76b adds `tests/Salon.UI.Tests/ActionsSceneTests.cs`, which checks that the scene's Desk conversation "groups into the five cases of `ConversationRows.Of`". That test only restates the mock data the same step writes. Nothing outside the code reads that shape. AGENTS.md says "A test of a fake or a made-up scene is no test". `ConversationRows.Of` is already tested by its own cases in SAL-PL-76a, and the person checks the scene at the gate SAL-PL-76f. Fix: drop the test from step b and from its `Files:`. - to fix: "The column" already names the right-hand column   In `docs/salon/styles/layout.md`, "the column" means the right-hand column ("## The right-hand column"). The same file holds rules such as "The column draws no draft" (line 52) and "The column draws neither the exchange nor a copy". SAL-PL-76c says drafts "are drawn in the column" and writes the new rule of rows and the column into the same file. As written, the new rule seems to break "The column draws no draft", and the step does not say which column that rule means. Fix: have SAL-PL-76c give the new place a name that is not "the column" in `layout.md` and `page.md` (for example "the actions lane of the panel"), and say that the rule "The column draws no draft" is about the right-hand column and still holds. Do the same in the text of SAL-PL-76c, SAL-PL-76d, SAL-PL-76e and SAL-PL-76k. - unverified: Log facts quoted from the request were not rechecked   I took the figures about the logs from the request and did not recount them: 137 of 217 turns, last words after the act, and 42 turns with more than one act. The plan leaves the `PassedUp.Key` match to SAL-PL-76j. I did not check whether the key matches `EscalationWidgets.ItemId`'s key. | 121182 |  |
| plan | 3 | claude-sonnet-5-5 | passed: I fixed the three problems the reviewer found in `docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md`. I had no shell, so I did not run `salon plan check`. I made no code changes.  **What I changed this attempt** - **Drafts are placed by message id, not by turn.**   - `SAL-PL-76a` now gives `DraftItem` the same `Row` as the other items, so `ConversationRows.Of` places drafts. It adds a test that a draft with a `Row` stands in that row.   - `SAL-PL-76b` sets the made-up draft's `Row` in the scene.   - `SAL-PL-76k` fills a draft's `Row` from `ConversationState.RowOf` of the turn of its `DraftMade`, as `SAL-PL-76h` does for proposals.   - `SAL-PL-76c` no longer mentions a draft's turn, and the "Drafts" entry under "The author's choices" now says the view never matches turns. - **`SAL-PL-76b` adds no test.** I removed `ActionsSceneTests.cs` and its `Files:` entry. The step says why: a test of a made-up scene is no test, `ConversationRows.Of` is tested in `SAL-PL-76a`, and you look at the scene at the gate `SAL-PL-76f`. - **The new place is "the actions lane".**   - It is `.actions-lane` and `:has(.actions-lane)` in the CSS, so it no longer clashes with `layout.md`'s right-hand column.   - The plan's opening says that the rule "The column draws no draft", and the other rules of the right-hand column, still hold.   - Steps `SAL-PL-76c`, `d`, `e`, `f`, `k` and `m` use the new name. `SAL-PL-76c` writes "the actions lane of the panel" into `layout.md` and `page.md` and leaves the right-hand column's rules unchanged.   - The gate's `Read:` line now holds `actions-lane`.  **The plan as it stands** - **Steps a–f** build the lane on made-up conversations:   - Step a groups messages and their actions into rows.   - Step b adds the `actions` mock scene with your five cases.   - Steps c, d and e build the view with rows and the lane, the hidden-action markers, and compact actions with focus and arrivals.   - Step f is the gate where you try it on the page. No real conversation uses the lane before then. - **Steps g–m** join it to real conversations:   - Step g makes the log fold remember each line's turn, and adds an optional `Subject` to `TurnStarted`.   - Step h makes the Desk, owner and Specialist feeds set each action's row.   - Step j ties an escalation to the Desk's turn and gives it a stable time.   - Step k covers the planning task's agent and the Desk's drafts.   - Step m is the closing gate. - **Order after SAL-TK-795:** Step c waits on `SAL-TK-795`, and steps d and e follow c. - **Where an action stands:** Each action stands beside the agent's last message of the turn that raised it. A turn with an action and no message gives the action a row of its own, headed by what it belongs to. - **Narrow windows:** `ConversationView` takes a `Spread` flag set from a media query in `chat.js`. Until the script reports, the view keeps today's arrangement. - **Documents:** `layout.md` and `docs/salon/manual/page.md` change inside steps b, c and e. `SAL-CN-3-escalation.md` changes in step j. - **Choices:** The plan has no choice line, because your words settled the rest.  **Not verified** - I did not run `salon plan check`. I checked title lengths and waits by hand. - I did not recount the log figures from the request: 137 of 217 turns, and 42 with more than one act. - Whether the Desk's `PassedUp.Key` matches the escalation key is still open. `EscalationWidgets.ItemId` builds its key as `escalation {plan} {escalation.Key}`. Step `SAL-PL-76j` finds out. - What plan owners and Specialists record for what they put up is also open, for step `SAL-PL-76h`.  I left a note for the plan's owner and posted nothing to the board. | 51302 | 6303eca4 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Log figures and PassedUp key match not rechecked   I took the log figures from the request and did not recount them: 137 of 217 turns, the last words coming after the act, and 42 turns with more than one act. I also did not check whether the `Key` of a Desk `PassedUp` matches the escalation key that `EscalationWidgets.ItemId` uses. The plan leaves that to SAL-PL-76j under "Open", and that is a matter for the code, not for the person. | 73902 |  |

## Texts that judged

- review attempt 2: role `FEDD2CB87A00D9A5`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `plans` exited 1
- check attempt 2: `plans` exited 0
- check attempt 3: `plans` exited 0

## Tool calls

- plan attempt 1: `list_files` 5, `read_file` 10, `search_files` 19, `plan_note` 1
- plan attempt 2: `list_files` 1, `read_file` 1, `plan_note` 1
- review attempt 1: `read_file` 4, `search_files` 10, `list_files` 3
- plan attempt 3: `read_file` 1, `search_files` 2, `plan_note` 1, 1 refused
- review attempt 2: `read_file` 3, `search_files` 6

## Loops

- check back to plan, iteration 1
- review back to plan, iteration 1

## Friction

- refused: plan attempt 3: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 2: passed with findings: "- unverified: Log figures and PassedUp key match not rechecked   I took the log figures from the request and did not recount them: 137 of 217 turns, the last words coming after the act, and 42 turns with more than one act. I also did not check whether the `Key` of a Desk `PassedUp` matches the escalation key that `EscalationWidgets.ItemId` uses. The plan leaves that to SAL-PL-76j under "Open", and that is a matter for the code, not for the person."

## Files reported changed

- `docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md`
