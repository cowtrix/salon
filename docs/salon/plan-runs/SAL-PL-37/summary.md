---
plan: SAL-PL-37
outcome: finished
approved: 2026-12-15T12:21:14Z
ended: 2026-12-16T00:52:36Z
branch: sal/pl-37
into: main
base: 92933a0c47dab0ec3207b92ed654feae0f1b1ebd
tokens: 3035709
budget: 8364586
---

# Plan SAL-PL-37

Finished: its last gate, m, landed in main.

## Steps

- **a** **Planner's rule for page behaviour.** `src/Salon.Core/Texts/plan.md` tells a planner that a step which draws behaviour on the page names where on the page it appears, and reads `docs/salon/design.md` for a rule about that place before the step is written; where design.md has a rule, the step says which and keeps it, and where the step would break the rule, the plan changes the rule's line in the same step and says so. `src/Salon.Core/Texts/review-plan.md` has the reviewer check that each such step names its place and the rule it checked, and that none draws a conversation in the column. The changed texts pass `TextRulesTests` and `docs/salon/styles/language.md`. No new test.
  Size: small. SAL-TK-450 (144,774 weighted tokens): merged.
- **b** **Desk `choose` tool and its record.** `src/Salon.Core/Desk.cs` adds `Questions.Choose` to `Desk.Tools`. `src/Salon.Tools.Mcp/McpToolServer.cs` offers it to a Desk. `src/Salon.Engine/DeskRoom.cs` takes the call, refuses it by `Questions.Fork` with the message the task author gets, and records a new event `ForkPut` (defined in `src/Salon.Core/Desk.cs` beside `TaskProposed`, registered in `src/Salon.Core/Events.cs`) carrying the fork, the options, the elevated option, the reason, the stake and an id; the result says the fork is put to the person and that the Desk is told at its next turn. `ConversationState` in `src/Salon.Core/Conversation.cs` holds a list `Forks` with the event and its answer, as it holds `Proposals`. `src/Salon.Core/Texts/desk.md` and the text of the Desk's tools say when to use `choose` and not `propose_task`: a fork of what to do, where a proposal is a task to start. SAL-CN-12 is not touched here. Tests on the simulated repository and the fake provider check that a Desk's call with one option, or with an elevated option and no reason, is refused, that a good call is recorded, and that the conversation read again holds it open.
  Size: large. SAL-TK-451 (191,965 weighted tokens): merged.
- **c** **A Desk's fork is answered and told.** A new event `ForkAnswered` (defined in `src/Salon.Core/Desk.cs`) closes a `Forks` entry in `ConversationState` with an option's letter, words, or both, and who answered. `src/Salon.Cli/MachineCommands.cs` takes the answer from the widget's move as it takes a proposal's approve and decline, and refuses an answer to a fork that is closed or unknown. The Desk's next turn is told each answer made since its last turn, in `src/Salon.Core/Desk.cs` where the proposals' decisions are told. `src/Salon.Host/DeskFeed.cs` draws an entry of `Forks` as a `ChooseWidget` in the Desk's Conversation, using `QuestionWidgets`, open until answered. Tests check that an answer is recorded once, that a second answer is refused and says why, that the Desk's next turn is told the answer and the one after is not, and that an answer in words only is told as words.
  Size: unmarked. SAL-TK-453 (222,374 weighted tokens): merged.
- **d** **Plan's questions in the owner's chat.** `src/Salon.Host/DeskFeed.cs` adds to a plan owner's Conversation one widget for each open or answered question and choice of the plan, away from a gate and at a gate, made by `QuestionWidgets.Of(PlanChoiceView, Address)`; the widget's answer is `IPlanMoves.AnswerChoiceAsync`, the move that `PlanChoiceList.razor` makes now, so a chat answer and `salon plan answer` change the same record. A choice that is dropped, or whose plan landed or was declined, is drawn as ended and not open. `Conversation.OpenWidgets` counts them. Tests check that a choice asked at a gate and one asked away from it are in the owner's conversation, that answering from the conversation is the same as `salon plan answer` (a later `salon plan show` prints it), that an answer is refused once a task has begun on a step waiting on the choice, and that a landed plan's choices are not open.
  Size: unmarked. SAL-TK-457 (415,063 weighted tokens): merged.
- **e** **Column drops the plan's choices.** `src/Salon.UI/Components/PlanChoiceList.razor` is deleted, and `PlanCommands.razor` draws no choice. The column keeps the `.waits` buttons of `WorldColumn.razor` as they are (Choice 91); the plan owner's open choices now appear among them, each pointing the bar at the owner. `Toolbar.razor` is unchanged: Approve stays disabled while a gate's choice is unanswered. `src/Salon.Mock/Scenes.cs` scene `gate-asks` keeps its choices, now in the owner's conversation. The step looks at the scene with `look` with the bar's panel opened, in light, dark and below 640px. Tests check that the button of a plan with an open choice points the bar at the owner, and that Approve stays disabled until the choice is answered in the bar. Tests that answered in `PlanChoiceList` are removed with it.
  Size: unmarked. SAL-TK-458 (259,727 weighted tokens): merged.
- **f** **A planning task's questions in the bar.** `src/Salon.Host/DeskFeed.cs` makes a Conversation for a task node, with one widget for each thread of the task's `Questions` made by `QuestionWidgets.Of(thread)`, open while the thread is open; answers, withdrawals and follow-ups go through `ITaskCommands.AnswerQuestionAsync` as `TaskQuestions.razor` does, and a question the task's process has not yet recorded or seen keeps its tag. `src/Salon.UI/Components/TaskDetail.razor` no longer draws `TaskQuestions`, and `TaskQuestions.razor` is deleted; the task's `.waits` buttons in the column point the bar at the task. `docs/salon/design.md` lines that say the task's page shows each question as a thread and the person replies there ("The task's page shows each as a thread …", near line 576), and that the newest widget is drawn in a part of the column under the detail (near line 570), are left to `SAL-PL-37k`. Where no commands are offered, the bar's item says what to type in a terminal, as `TaskQuestions` does. The step looks at a scene with an open task question in the bar. Tests check that an open question of a task is in the task's conversation and counts as open, that answering there records the same answer as `salon answer`, and that a finished task's question is not open.
  Size: unmarked. SAL-TK-459 (576,226 weighted tokens): merged.
- **g** **Escalation in the chat.** A new widget `EscalationWidget` (`src/Salon.UI/IWorldFeed.cs`) and component `EscalationView.razor` (`src/Salon.UI/World/Widgets/`), added to `WidgetTable.Default` under the tool name of `pass_up`, draw an escalation that waits on the person as a pending item: who passed it up, the reason, and the suggested act as a button that carries out the same move the toolbar's act does (`Acts.OfSuggestion`), and nothing when there is no suggestion except a way to the column's detail. `src/Salon.Host/DeskFeed.cs` adds the item to the conversation of the one who passed the escalation up, the owner or the Desk, open while `WaitsOnYou` and ended once answered elsewhere. `src/Salon.UI/World/WorldColumn.razor` keeps the "Escalations" detail (what stopped, why, the attempts) and drops the `Suggested(...)` toolbar there; `Components/AttemptReport.razor` keeps the suggested act of an attempt only as a way to the bar. The step looks at the scene `failing-checks` and a scene with a suggested act, in the bar. Tests check that an escalation waiting on the person is open in the conversation of the agent that passed it up, that its button carries out the suggested act once, and that it is ended after the same act is made in the toolbar.
  Size: unmarked. SAL-TK-460 (386,296 weighted tokens): merged.
- **h** **Pending items: states and the bar's sign.** `src/Salon.UI/World/Widgets/` draws every pending item (`AskView`, `ChooseView`, `ProposalView`, `EscalationView`) in one shape, with one state line for open, answered and ended, by a component that the four share and `src/Salon.UI/wwwroot/salon.css` styles. `src/Salon.UI/Layout/CommandBar.razor` shows on its closed stand-in the count of the listener's open items, also while a command is typed, and when other agents have open items, their total beside the first one's name; pressing it points the bar at that agent (Choice 97). `World/ConversationView.razor` puts open items last, below the messages, as the bar reads bottom-up. The step looks at `questions` and `gate-asks` with the panel closed and open, light, dark and below 640px. Tests check the count with the bar pointed at another agent and with a command typed, that pointing away answers and hides nothing, and that an item is open, answered or ended by the state of its record.
  Size: unmarked. SAL-TK-461 (389,780 weighted tokens): merged.
- **j** **Agent texts name the bar as the place.** `src/Salon.Core/Texts/owner.md`, `owner-tool-pass-up.md` and `owner-tool-show-at-gate.md` tell the owner that its questions, choices at a gate and escalations appear in its conversation in the command bar and are answered there, and that an answer is told to it as before. `desk.md` and `pass-up-suggest.md` say the same of the Desk's fork and of an escalation it passes up. `plan.md` and `questions.md` say that a planning task's question or choice reaches the person in the bar. The changed texts pass `TextRulesTests` and `docs/salon/styles/language.md`. No new test.
  Size: unmarked. SAL-TK-462 (136,589 weighted tokens): merged.
- **k** **Documents: chat holds what agents ask.** `docs/salon/design.md` adds, under the bar's section, a point stating where each item appears: the lines of "The author's choices" under "What moves to the chat" and "What stays on the page", with the reason of each. It states how a pending item is drawn, what an answer, an ending and pointing the bar elsewhere do, and that the Desk has `choose`, and it removes the lines that say the column answers a choice (the section "one toolbar" point on a choice beside its question, and the plan choices of SAL-PL-30 described there). `docs/salon/manual/page.md` describes the column's `.waits` buttons, the bar's sign and the item's states, and the scenes. The step also changes these lines, which `SAL-PL-37f` and `SAL-PL-37g` made stale, to say what the code then does: `design.md` near lines 1173 to 1177 (a suggested act "is drawn as the toolbar's own button, marked as suggested with the reason beside it": it is now the button of a pending item in the chat, with the reason beside it, and the column draws no `Suggested(...)` toolbar); `design.md` near lines 576 to 578 ("The task's page shows each as a thread, and the person replies, takes an option, follows up or withdraws there": the thread is a widget in the task's conversation in the bar); `design.md` near lines 570 and 571 (the newest widget "in a part of the column of its own under the detail": the widget is in the bar's chat); `docs/salon/manual/page.md` near lines 59 to 63 (an escalation shows a title, who has it and a suggested act, "the same button the toolbar has is drawn": the column shows the escalation's detail and a way to the bar); and `page.md` near lines 79 to 84 (a suggested act drawn under the step's report as the toolbar's own button: `AttemptReport` draws a way to the bar). The step reads each file again and corrects any other line that still says the column answers or draws a suggested act. `docs/salon/manual/` pages on the Desk's tools and commands say `choose` and `salon plan answer`. SAL-CN-3 (escalation), SAL-CN-10 (gate), SAL-CN-12 (plan owner) and SAL-CN-7 (plan) say where the person answers. No test.
  Size: unmarked. SAL-TK-463 (259,659 weighted tokens): merged.
- **m** **Answers given in the command bar.** The person answers a plan's choice, a task's question, an escalation and a Desk's fork in the command bar on live work, to say whether the closed bar's sign is enough to notice a waiting item and whether the column's buttons to the bar suffice.
  Landed 2026-12-16T00:52:36Z.

## Landings

- 2026-12-16T00:52:31Z gate m: approved by cowtrix.
- 2026-12-16T00:52:36Z gate m: landed.

## Escalations

Nothing went above the plan's owner.

## Budget

3,035,709 of 8,364,586 weighted tokens used: 2,982,453 by its tasks, 53,256 by its owner's turns.
- Approved with 8,364,586 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-450: nothing new 1, waited 1, review finding 1.
- SAL-TK-451: waited 1, review finding 1.
- SAL-TK-453: waited 1, review finding 1.
- SAL-TK-457: refused 1, waited 1, review finding 1.
- SAL-TK-458: review finding 1.
- SAL-TK-459: refused 1, nothing new 1, review finding 1, said 1.
- SAL-TK-460: refused 1, review finding 1.
- SAL-TK-461: refused 1, review finding 1.
- SAL-TK-462: nothing new 1, review finding 1.
- SAL-TK-463: nothing new 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-459 review attempt 2:
  > look at 600px: clicking a task row by its spoken name ("Plan how a broken export is resumed") said "not in view" even though the picture showed it on screen, and a wheel first didn't help. Selecting with ?at=demo%2FDEM-TK-1 did nothing (the node id is an internal task id that /list doesn't show). Five calls spent and the narrow view still not seen. What would have spared it: /list showing each node's id, or look's click scrolling the target into view.
