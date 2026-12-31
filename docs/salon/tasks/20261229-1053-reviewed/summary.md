---
task: 20261229-1053-reviewed
address: SAL-TK-1131
workflow: reviewed
steps: SAL-PL-103b
stopped: reviewed
started: 2026-12-28T23:53:10Z
ended: 2026-12-29T00:21:21Z
branch: sal/tk-1131
base: f8937fb32426cb88738bdc847338eb75232fa686
tokens: 741131
by-model: claude-opus-5-6=164090, claude-sonnet-5-6=412951
budget: 0
---

# Task 20261229-1053-reviewed

## Task

> SAL-PL-103a is merged into this branch: a Desk's `pass_up` with a step's address records an offer in the Desk's conversation. This step draws that offer. Read "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md` first; what they say is settled.
>
> **What SAL-PL-103a left for you**
> - `src/Salon.Core/Escalations.cs`: `PassedOffer` (plan, letter, commit for a gate, failure number for a step) and `PassedOffer.Read(key)`, which gives null for a key that is no offer. `Escalations.Offered(PlanView, PassedOffer)` gives an `OfferState`: `Stands`, or what became of it. It is the one rule; do not judge the matter a second way. It gives a state and no words, so the words of the ended line are yours to write. An approval that is recorded but not landed yet reads as `NoLongerWaiting`, and `Landed` comes later.
> - `Offer` in `src/Salon.Engine/DeskRoom.cs`: what is recorded. The suggestion is `approve` or `complete step`, with an empty reason. The title may be empty.
> - `ConversationState` in `src/Salon.Core/Conversation.cs`: `Passed` (key to line), `PassedAt` (time and turn) and `PassedWith` (title and suggestion), all by the offer's key. This is the whole record the item needs.
>
> **Building the item**
> - `Conversation(id, chats)` in `src/Salon.Host/DeskFeed.cs` puts the Desk's items together, `EscalationWidgets.Items` among them. The offers join there, from `state` and `_tasks.Plans`. Its local `RowOf` shows how an item gets the row of its turn. An item with no row says in `Belongs` what it belongs to.
> - `src/Salon.UI/EscalationWidgets.cs`: `Items` keeps what it has drawn in `seen`. That is the memory the offer must not rely on. `ItemOf` shows row and `Belongs`.
> - The conversation outlives what the page lists. Settle what an offer says when its plan is not among `_tasks.Plans`: it must not stay open with a button, and must not throw.
> - `src/Salon.UI/IWorldFeed.cs`: `EscalationWidget`, `Widget.WaitsHere`, and `PassedWidget.WaitsHere` as the precedent for a card that is open and not counted. `Conversation.OpenWidgets` filters on `WaitsHere`, and `src/Salon.Host/PhoneNotices.cs` goes over `OpenWidgets`, so a false `WaitsHere` should be all the notices need. `ConversationView.razor` uses it for the markers. Whether the offer is an `EscalationWidget` with more on it or a record of its own is yours to choose; it is drawn by `EscalationView` either way (`WidgetTable.cs` maps widgets to views).
>
> **Drawing it**
> - `src/Salon.UI/World/Widgets/EscalationView.razor`: today it is headed and labelled "Escalation", its badge says "Waiting on you" or "Ended", and `Suggested` gives the `Toolbar` no `Step`. The offer is headed by what it asks. `Subject` is what "Details" selects: for an offer, its step or gate.
> - `PlanStepView` in `src/Salon.Core/PlanView.cs` has `Text`, `Standing` (the failure that stands), `Build` with its words in `Said`, and `Parts`. `Build` is set only where the step is `YourTurn`, so a failed step has none. `src/Salon.UI/Components/PlanCommands.razor` already draws the build line and a failure in the column; use the same words and classes.
> - `Acts.OfSuggestion` in `src/Salon.UI/Acts.cs`: `AttemptReport.razor` calls it too. A report still cannot suggest `complete step`, because `AgentReports.Suggestible` does not change.
>
> **The toolbar, where most of the risk is** (`src/Salon.UI/Components/Toolbar.razor`)
> - `PlanStands` finds the step by `Letter == Step` among the plan's top steps, so `Step` must be the step that holds an offered part, never the part's own letter.
> - `PlanRow` with `Only` filters by the kind of act alone. For a step with several parts to complete it would draw every part's button, so it also has to be told which part is offered.
> - `PlanRow` takes the commit from `plan.Landing` as it is now. It has to take the commit the item showed, draw Approve only while that commit waits, and send that commit in `ApproveLandingAsync`. `ApproveLandingAsync` in `src/Salon.Host/PlanMoves.cs` already refuses another commit; that check stays as it is.
> - With `Only`, `PlanRow` leaves out an act that is `Disabled`, so today a held-off Approve vanishes with no word. In `Acts.For(PlanActState)`, Approve is off where `Unanswered > 0` (its label then counts the choices) or `ForkHeld`. No text there says that a fork holds the landing, so that reason needs words; the task gate's tip "A fork holds this task" is the nearest pattern. Take the reason from the toolbar's own state, so that the item and the toolbar cannot disagree.
> - The other callers of `Toolbar`, and the suggested act of an ordinary escalation, behave as before.
>
> **Tests**
> - `tests/Salon.Host.Tests/DeskTests.cs`: copy `An_escalation_stands_at_the_time_and_beside_the_message_of_the_Desks_turn_that_passed_it_up_whichever_server_draws_it` and its helper `DeskPassesUp`. They write the Desk's log by hand and build a second `DeskFeed` over the same folder, which is how to show that an ended item is still ended after a restart.
> - `tests/Salon.UI.Tests/EscalationItemsTests.cs`: the pattern for the item and its state.
> - For the outdated landing, test both halves: the item drawn after another landing waits has no Approve, and a press from the earlier drawing sends the earlier commit.
> - For the wrong part, use a step with two parts that may both be completed, and offer the second.
> - For the double count, check that `OpenWidgets` leaves the offer out while the item is still drawn open.
>
> **Mock**
> - `src/Salon.Mock/Scenes.cs`: the scene `passed-up` and its method `PassedUp` are the pattern. `src/Salon.Mock/MockWorld.cs` calls `EscalationWidgets.Items` for its Desk, so the offers have to be put in there as well.
>
> **Documents**
> - `docs/salon/styles/layout.md`: under "Where each thing is read and answered", the list that begins "What an agent asks the person"; under "The command bar", the lines beginning "In the command bar, markers above and below" and "The closed bar always shows the count"; under "The right-hand column", the line on a report's suggested act, which also holds the escalation's.
> - `docs/salon/manual/page.md`: beside the paragraph "An escalation shows its detail in the column and is answered in the bar".
>
> In your account, say for each of these how it was shown: that a press reaches only the landing or the part the item showed, that a settled matter ends its item also after a restart, and that the wait is counted once. The gate after this step is judged from it. Say plainly what you did not check.
>
> The step's line, as the user approved it: **The item draws the toolbar's button.** The Desk's conversation in the command bar shows each offer of SAL-PL-103a as a pending item, at the turn that made it. `DeskFeed` builds the item from the conversation's record, not from the memory `EscalationWidgets` keeps, so an ended item is still ended after a restart. An open item shows the Desk's title, or else "Approve the landing at" or "Complete step" with the step's address, the plan, the Desk's line, "Details", and the toolbar's button. An item for a `human` step also shows the step's own text, a failure that stands on it, the build line where the plan view carries one, and salon's words to press only once the person has tried the step. `Acts.OfSuggestion` (`src/Salon.UI/Acts.cs`) takes the offer's `complete step` for Complete step. `EscalationView` passes the `Toolbar` the step that holds the offered step or part, and only the offered part's Complete step is drawn. For a landing, the toolbar is given the commit the item showed, draws Approve only while that commit waits, and sends that commit. Where the toolbar holds Approve off, for an unanswered choice or a fork that holds the landing, the item stays open and says the toolbar's reason in place of the button. An item whose matter no longer stands has no button and is one greyed line saying what became of it. An offer is neither counted nor marked again and sends no phone notice, because the plan's gate or step already shows the wait: the `WaitsHere` of the offer's widget is false. The step changes two lines of `docs/salon/styles/layout.md` to say that a Desk's offer is left out: the line that says the closed bar always shows the count of the listener's open items, and the line that says the markers above and below the list count the open actions out of sight. `docs/salon/styles/layout.md` under "what an agent asks" also gains the Desk's offer as an item of the bar, and the line saying an escalation's suggested act asks before it acts gains that an offer's button acts as the toolbar's does. `docs/salon/manual/page.md` says what the item is. A mock scene in `src/Salon.Mock/Scenes.cs` shows an open landing, an open step and an ended item. Tests copy `tests/Salon.UI.Tests/EscalationItemsTests.cs` and the Desk's item tests in `tests/Salon.Host.Tests/DeskTests.cs`. A test for a button that acts on an outdated landing: once another landing waits, the item offers no Approve, and a press made from the earlier drawing sends the earlier commit. A test for an item that stays open after its matter is settled: a landing approved, and a step completed, from the column each end the item, also in a new `DeskFeed`. Other tests catch Complete step drawn for the wrong part, and one wait counted twice.
>
> This is step SAL-PL-103b of the plan in docs/salon/plans/SAL-PL-103-desk-offers-approve-and-complete-step.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-103b` is built and ticked: the Desk's conversation now draws each offer as a pending item with the toolbar's button.  **The three things the gate judges** - **A press reaches only the landing or part shown.**   - A UI test draws a landing offer, changes which landing waits, then presses the button from the old drawing. It sends the earlier commit, and `PlanMoves` still refuses a commit that isn't the waiting one. Once redrawn, the item has no Approve.   - With two parts that could both be completed, only the offered second part gets a button, and pressing it completes that part. - **A settled matter ends its item, also after a restart.** A Host test approves a landing and completes a step through the real `PlanMoves`. Each item ends, and a new `DeskFeed` over the same folder still shows it ended. - **The wait is counted once.** A UI test shows that `OpenWidgets` leaves the offer out while its item is still drawn open.  **One limit:** a step's press carries no failure number. If a newer failure arrives, a press from the older drawing still completes the step, as the column's button would. A landing's press does carry its commit.  **Checks** - All of `Salon.UI.Tests` and `DeskFeedTests` ran, and one test failed because my new `offers` mock scene had no task. - After I added a task, `MockTests` and `PlanColumnTests` passed (215 tests). I didn't repeat the rest, and the other tests are left to the check step. - I looked at the scene before adding that task. The open, held-off and failed-step items and the ended line drew correctly.  **Not checked** - Phone notices, the markers and the closed bar's count weren't tested directly; they rest on the offer not counting as waiting. - I didn't run a real Desk end to end, look at a dark or narrow window, or open the ended item. - The reason shown when a fork holds a landing was only seen in a UI test.  All the files I changed are within the plan's `Files:` list. | 412951 | 557ab329 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Approve in an offer drops the keyboard focus to the page   In the scene `offers`, pressing Approve on DEM-PL-1b ends the item, its button goes, and `look` then reports that nothing is focused but the page's body. `docs/salon/styles/layout.md` says that once an open action is answered the focus goes to the next open action, else to the box. `FocusAfter` in `src/Salon.UI/World/ConversationView.razor` serves answers sent through the conversation, and a toolbar's press inside `EscalationView` does not pass there. From the code, an escalation's suggested act has the same gap, so one mend can serve both. - follow-up: A refused press is drawn without the answer's styles   `EscalationView.razor` draws `PlanAnswer` inside the offer, but the rules for `.plan-answer` in `src/Salon.UI/wwwroot/salon.css` (lines 1136 to 1143) reach only `.column .plan-moves` and `.bar-answer`. In the scene `offers`, a refused Complete step on DEM-PL-4a shows "This server cannot do that." as plain text with no border or status colour. An answer with facts or warnings would lose its grid and spacing too. The words are readable, and the answer has the role `alert`. Adding `.widget.offer` to those selectors would mend it. - unverified: Both buttons with a real Desk and on a paired phone   Only the made-up scene, the unit tests and the simulated repository were used here. SAL-PL-103d has the person do the rest on the installed build: ask the Desk to offer Approve for a waiting landing and Complete step for a tried `human` step, and press one of each on the computer and one of each on a paired phone. Expect each item to end with one greyed line, the bar's count not to rise for the offer, and no second phone notice. Expect a landing whose approval is not yet merged to read "No longer waiting" first and "Landed" later. | 328180 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `D6FCBA3692F9235D`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,684 tests passed

## Tool calls

- implement attempt 1: `read_file` 60, `search_files` 54, `build` 3, `test` 5, `look` 3, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 23, `build` 1, `search_files` 13, `list_files` 1, `look` 9, `test` 1

## Session compressions

- implement attempt 1: 2

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "part and whole do not go with offset and count. Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `edit_file` refused once: "Give text that occurs exactly once in this file."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 169541, 171129
- review finding: review attempt 1: passed with findings: "- follow-up: Approve in an offer drops the keyboard focus to the page   In the scene `offers`, pressing Approve on DEM-PL-1b ends the item, its button goes, and `look` then reports that nothing is focused but the page's body. `docs/salon/styles/layout.md` says that once an open action is answered the focus goes to the next open action, else to the box. `FocusAfter` in `src/Salon.UI/World/ConversationView.razor` serves answers sent through the conversation, and a toolbar's press inside `EscalationView` does not pass there. From the code, an escalation's suggested act has the same gap, so one mend can serve both. - follow-up: A refused press is drawn without the answer's styles   `EscalationView.razor` draws `PlanAnswer` inside the offer, but the rules for `.plan-answer` in `src/Salon.UI/wwwroot/salon.css` (lines 1136 to 1143) reach only `.column .plan-moves` and `.bar-answer`. In the scene `offers`, a refused Complete step on DEM-PL-4a shows "This server cannot do that." as plain text with no border or status colour. An answer with facts or warnings would lose its grid and spacing too. The words are readable, and the answer has the role `alert`. Adding `.widget.offer` to those selectors would mend it. - unverified: Both buttons with a real Desk and on a paired phone   Only the made-up scene, the unit tests and the simulated repository were used here. SAL-PL-103d has the person do the rest on the installed build: ask the Desk to offer Approve for a waiting landing and Complete step for a tried `human` step, and press one of each on the computer and one of each on a paired phone. Expect each item to end with one greyed line, the bar's count not to rise for the offer, and no second phone notice. Expect a landing whose approval is not yet merged to read "No longer waiting" first and "Landed" later."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/OfferWidgets.cs`
- `src/Salon.UI/World/Widgets/EscalationView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
