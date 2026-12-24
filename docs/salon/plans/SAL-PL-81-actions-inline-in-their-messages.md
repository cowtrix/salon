# Conversation: actions drawn inline in their messages, in one column

The conversation of the command bar's panel has one column. An action is drawn inside the message
that raised it, and an action that no message raised is drawn inside a message of the agent that
asks it. The person's words (2026-12-24): "creating 2 columns was bad, and that instead we should
perhaps seek to just show the action inline in a parent message".

Territory: src/Salon.UI/**, src/Salon.Mock/**, src/Salon.Host/DeskFeed.cs, src/Salon.Core/PlanView.cs, tests/**, docs/salon/styles/layout.md, docs/salon/manual/page.md, docs/salon/concepts/SAL-CN-3-escalation.md, AGENTS.md

Icon: 📥

## What is there already

Read from the code at `36a724f1`. Nothing was run, and the page was not looked at.

- `src/Salon.UI/World/ConversationView.razor` draws two arrangements. Where the window is at least 1100 px and `Conversation.Rowed` is set, it draws rows, each a message with its open actions in `ol.actions-lane` beside it, and each answered or ended action as a line of plain text (`ActionLine`) under the message. Otherwise it draws one list with the open items first, each answered item as a card with its body folded, and the strip `nav.waiting-strip` ("Waiting on you").
- `src/Salon.UI/ConversationRows.cs` `Of` groups items into rows. An action whose `Row` names a message joins that message. An action with no such message has a row of its own, one row for each action.
- `src/Salon.Host/DeskFeed.cs` sets `Rowed` on every conversation it builds, so every real conversation is drawn in rows in a wide window. It appends a plan's choices after the items ordered by time, so they stand at the top.
- A plan's choice takes its id and `From` from the choice's address (`DEM-PL-2c`). While the choice is open its time is the default value (`QuestionWidgets.Of`), which the older arrangement formats as a time that never was. `src/Salon.Mock/MockWorld.cs` gives a plan's choices no `Belongs`.
- `src/Salon.UI/wwwroot/chat.js` sets `SetSpread` from a media query at 1100 px, keeps the row being read in place (`keepPlace`), keeps a message in view beside its actions (`stickMessages`), and counts the hidden actions of `.actions-lane` for the markers (`watchLane`).
- `src/Salon.UI/wwwroot/salon.css` grows the panel to the right through `.bar-panel:has(.actions-lane)`.
- `PendingItem.razor` has a compact form (title, one line, buttons, "Details") that only the lane uses. In the full form, `ChooseView` shows every option with what it leads to, its cost to undo and a "Choose" button; `AskView` draws the background and the reply box only once the replies are opened; `ProposalView` draws its facts, workflow steps, reason and an open description box.
- `ConversationView` is also the conversation of a task page's Step tab (`World/TaskSubject.razor`).
- SAL-PL-77 has the scene `long-conversation` (about 900 rows), which lands at `SAL-PL-77h` and has not landed. SAL-PL-79 has no document in the repository.

## Decided

- 2026-12-24, the person: "I'd also like to revisit our recent change to move actions to a dedicated right column. It's a bit janky right now, especially when only the action is presented (e.g. as a step plan choice). I think the "indicating active choice above and below" feature was great, but that creating 2 columns was bad, and that instead we should perhaps seek to just show the action inline in a parent message."
- 2026-12-24, the request: there is one column, and the actions lane goes with the panel's growth to the right; an action is drawn inline in its parent message; the markers that say how many open actions are above and below, and go to the nearest when pressed, stay. "This replaces decisions 1 and 2 of SAL-PL-76."
- 2026-12-24, the request: "The person must be able to choose without opening a fold where the options are short." "The order stays newest first unless there is a strong reason."
- 2026-12-24, the request: "end the first stretch at a gate where the person tries it on made-up conversations, a plan's choices at a gate among them, before anything is taken out for good."
- 2026-12-24, the design the person agreed to in SAL-PL-76, parts not replaced: "A message says in a few words what prompted it"; the arrangement "holds for every agent's conversation" and "for the Desk's drafts"; "An action that no message prompted, such as a plan's choice at a gate, says what it belongs to".

## The author's choices

A message with its actions:

```
Desk  14:02  Waiting at a gate of DEM-PL-2
Three things wait on you for the export.
 ┃ Proposed task                             Waiting on you
 ┃ Resume a broken export … [Approve] [Decline]  ▸ Details
 ┃ Choice                                    Waiting on you
 ┃ How should the export resume?
 ┃   From the record (recommended)  leads to … to undo …  [Choose]
 ┃   From the start                 leads to … to undo …  [Choose]
 Question · Is the heading kept? · answered  ▸
```

A gate's choices, which no message raised:

```
Owner of DEM-PL-2  14:10  Gate b of DEM-PL-2
 ┃ Choice  DEM-PL-2c …
 ┃ Choice  DEM-PL-2d …
```

- **One arrangement for every width.** The older arrangement and its strip go. Every real conversation is already `Rowed`, a second arrangement costs a second set of code and tests, and a phone needs the one with a single column. The markers say what the strip counted. This ends SAL-PL-76's "narrow windows keep today's arrangement": in a narrow window open items no longer stand first, and "N below" goes to them. The person can try a narrow window at `SAL-PL-81f`.
- **Built beside the lane first.** Every real conversation draws the lane today, so changing that drawing in place would change real conversations at the first landing. Until the gate `SAL-PL-81f` a flag, `Conversation.Inline`, set only by the scene `actions`, draws the new arrangement. `SAL-PL-81j` removes the flag.
- **An action with no message is a message of the agent.** Its header has the agent's name, the time and what the action belongs to. A gate's choice takes the time at which salon recorded the gate's choices. Where salon knows no time, such as for a choice written away from a gate, none is shown.
- **Actions of one belonging that stand together share a message.** All choices of one gate are one message. Only neighbours are joined, so that old answered actions from far apart in a log are not gathered into one place.
- **Order.** Messages stay newest first. Within one message the actions stand oldest first, so a gate's choices read in the plan's order.
- **Several actions are told apart** from the message's text and from each other as cards below the text, each with its own header and, while open, an edge in the colour `docs/salon/styles/visual.md` gives to what waits on the person. A card does not repeat the name that its message's header shows.
- **What is open at once.** One drawing, the full one, and the compact form goes.
  - A fork: every option, short or long, with what it leads to, its cost to undo and its button. The reason is shown. "Something else" and replies are folded. A limit on length would hide from the person the cost of what they choose.
  - A fork of ticks: every box and the send button, never folded, as now.
  - A question: the question, its background (a long one shows its first line and opens in the text dialog), what it blocks and the reply box. Replies are folded.
  - A proposal: name, facts, the warning about rights, the reason (first line when long), "Approve" and "Decline". The workflow's steps and the description are behind "Details".
  - An escalation: title, plan, the reason passed on, the suggested act and the link to the column, all open.
  - A draft: its box and three buttons, as now.
- **An answered or ended action stays one line under its message, and the line opens.** The line in rows is plain text today, so a follow-up or a changed answer is possible only in the older arrangement, which goes.
- **Where the person lands.** The panel opens at the top, newest first, as now, and "N below" goes to the nearest action that waits far down. After an answer the focus goes to the next open action of the same message, else the next in the list, else the box to write in.
- **Other plans.** `SAL-PL-81g` waits on `SAL-PL-77h`, so that the long scene exists to be looked at and to be changed. SAL-PL-79 is not waited on: it is not in the repository, and it is better built on the one arrangement, after `SAL-PL-81k`.

## Open

- Whether the one arrangement answers within seconds on the 900-row scene `long-conversation`. `SAL-PL-81g` finds out and mends a slow step before the gate `SAL-PL-81k`.

## Steps

- [ ] [[a]] {small} **A gate's choices say when and where.** `PlanLandingView` in `src/Salon.Core/PlanView.cs` defines the time at which the gate's choices were recorded, from the `GateQuoted` record that `LandingOf` already reads. `QuestionWidgets.Of(PlanChoiceView)` uses that time for an open choice of a gate, and `src/Salon.Host/DeskFeed.cs` passes it; an answered choice keeps the time of its answer. `src/Salon.Mock/MockWorld.cs` gives a plan's choices the same `Belongs` words as `DeskFeed` gives them ("Choice c of DEM-PL-2", "Gate b of DEM-PL-2"), so that a made-up conversation shows what a real one shows. A test of the first tier, copying the nearest test of an owner's conversation in `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`, catches an open gate choice that reaches the person with no time or with a made-up one.
  - Files: `src/Salon.Core/PlanView.cs`, `src/Salon.UI/QuestionWidgets.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.Mock/MockWorld.cs`, `tests/Salon.Host.Tests/PlanOwnerHostTests.cs`
- [ ] [[b]] {small} **Actions with no message are grouped.** `ConversationRows.Of` in `src/Salon.UI/ConversationRows.cs` puts actions that have no message, that have the same `Belongs` and that stand next to each other into one row. An action of another belonging, or a message between two actions, ends the row, and an action with no `Belongs` keeps a row of its own. The actions within any row stand oldest first, while the rows keep the order they have today. Tests in `tests/Salon.UI.Tests/ConversationRowsTests.cs`, copying its nearest test of an action with no message, catch a gate's choices split over several rows, two gates joined in one row, actions joined across a message, and a row's actions in reverse order.
  - Files: `src/Salon.UI/ConversationRows.cs`, `tests/Salon.UI.Tests/ConversationRowsTests.cs`, `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
- [ ] [[c]] {after a, b; large} **Actions drawn inside their message.** `src/Salon.UI/IWorldFeed.cs` defines `Conversation.Inline`, false by default, and `MockWorld` sets it the way its `Rowed` method sets `Rowed`. Where `Inline` is set, `ConversationView` draws the rows at every width in one column, in the command bar's panel: the message's text, then its open actions as full cards (not compact), each with the edge that "The author's choices" give an open one, then the answered and ended lines. A row with no message is drawn as a message of the conversation's agent, headed by the agent's name for a Desk, a plan's owner or a Specialist (else the widget's `From`), by the time where one is known, and by the `Belongs` words where there are any. `PendingItem` leaves out its `From` where the message around the card shows the same name. Every open action, in either arrangement, is marked by an attribute that the view defines and that `SAL-PL-81d` uses. The scene `actions` of `src/Salon.Mock/Scenes.cs` sets `Inline` on its conversations and gives the owner of DEM-PL-2 a plan waiting at a gate that asks three choices, one of them of ticks, built as the scene `gate-asks` (`GateAsks`) builds them. The rule "Every pending item has one shape" of `docs/salon/styles/layout.md` is kept. The lines of `layout.md` about rows and the lane still describe every real conversation, and `SAL-PL-81g` rewrites them. A test in `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`, copying its first test of the scene `actions` without `SetSpread`, catches an open action left out or drawn outside its message, a gate's choices not in one message, and a header that shows a time where none is known. The author looks at the scene at widths 1400 and 390.
  - Files: `src/Salon.UI/IWorldFeed.cs`, `src/Salon.UI/World/ConversationView.razor`, `src/Salon.UI/World/Widgets/PendingItem.razor`, `src/Salon.UI/wwwroot/salon.css`, `src/Salon.Mock/MockWorld.cs`, `src/Salon.Mock/Scenes.cs`, `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
- [ ] [[d]] {after c} **Markers, focus and answered lines.** Where `Inline` is set, the command bar's panel draws the markers "N above" and "N below" at every width, and `watchLane` in `src/Salon.UI/wwwroot/chat.js` counts the elements carrying the attribute that `SAL-PL-81c` defines, so that the markers count inline actions and go to the nearest. `FocusAfter` in `ConversationView` moves the focus, after an answer, to the next open action of the same message, else to the next open action in the list, else to the box to write in. The line of an answered or ended action becomes a control that opens to the whole item, so that a question still takes a follow-up and a choice that may be changed can be changed; one press shows the body. The rule of `docs/salon/styles/layout.md` that an answered item "is one line with the answer and who gave it" is kept. A script test in `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`, copying the test of the markers over `LanePage`, catches inline actions that are not counted or not reached (process tier, needs Edge or Chrome). Tests in `ConversationRowsViewTests.cs` catch the focus lost after an answer and an answered question that can no longer take a reply.
  - Files: `src/Salon.UI/wwwroot/chat.js`, `src/Salon.UI/World/ConversationView.razor`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.Engine.Tests/Scripts/ChatScriptTests.cs`, `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
- [ ] [[e]] {after c} **Question and proposal open in full.** In the full drawing of `src/Salon.UI/World/Widgets/AskView.razor`, an open question shows its background (through `LongText`, as `ProposalView` shows its reason) and its reply box before anything is pressed; earlier replies stay behind the toggle that counts them. In the full drawing of `ProposalView.razor`, the workflow's steps and the description box are behind one "Details" disclosure, and the facts, the warning about rights, the reason, "Approve" and "Decline" stay outside. The compact form is not changed. Both views are also drawn in the older arrangement and on a task page's Step tab, which change with them. The rule "Open, it has its buttons" of `docs/salon/styles/layout.md` is kept. `docs/salon/manual/page.md` is updated where it describes a question's thread or a proposal's body. Tests in `tests/Salon.UI.Tests/ChatTests.cs` and `ProposalViewTests.cs` catch an open question that cannot be answered without first opening something, and a proposal that cannot be approved while its details are folded.
  - Files: `src/Salon.UI/World/Widgets/AskView.razor`, `src/Salon.UI/World/Widgets/ProposalView.razor`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/ChatTests.cs`, `tests/Salon.UI.Tests/ProposalViewTests.cs`, `docs/salon/manual/page.md`
  - Same file: `salon.css` is also changed by `SAL-PL-81d`, which edits the rules of markers and answered lines; this step edits the rules of the question and proposal cards.
- [ ] [[f]] {after d, e; gate} **Inline actions on made-up talk.** The scene `actions` shows each action inside its message, in one column, with the markers, a gate's three choices in one message and answered lines that open. No real conversation changes its arrangement yet, and nothing is taken out. To try it, run `salon serve --mock actions` from the plan's branch and open `/plane?at=demo%2F%40desk` for the Desk and `/plane?at=demo%2F%40plan%2FDEM-PL-2` for the plan's owner, once in a wide window and once in a narrow one.
  - Read: account of SAL-PL-81c
  - Read: account of SAL-PL-81d
  - Read: account of SAL-PL-81e
- [ ] [[g]] {after f, SAL-PL-77h; large} **One drawing at every width.** `ConversationView` draws every conversation as `SAL-PL-81c` draws one with `Inline` set, and reads neither `Rowed` nor `Inline`. Removed are the lane, the older list and its strip, `GoToAsync` and the element references it uses, `SetSpread` and its media query, `stickMessages`, and the rules of `salon.css` for `.actions-lane`, the panel's growth to the right, the message held in view and `.waiting-strip`. Tests of removed behaviour are removed. A test of the strip that also covers what waits on the person (`ChatTests.cs`, `ProposalViewTests.cs`, `SkinContractTests.cs`) keeps that cover against the cards. In `ChatScriptTests.cs` the test of the tall message goes with `stickMessages`, and the test of a long conversation shown after being hidden, which reads the place `stickMessages` set, instead catches markers that do not show their counts within seconds. In `docs/salon/styles/layout.md`, "The command bar", the lines from "In a window under 1100 px" to the line on the focus after an answer are replaced by the one arrangement; `docs/salon/manual/page.md`, the place in `docs/salon/concepts/SAL-CN-3-escalation.md` that says an escalation stands beside a message, and what `SAL-PL-77c` wrote in `AGENTS.md` and `page.md` about a width of 1100 pixels and the lane say the same. The author looks at the scenes `actions` and `long-conversation` at widths 1400 and 390, reports the time of each load and step, and mends one that takes more than 10 seconds.
  - Files: `src/Salon.UI/World/ConversationView.razor`, `src/Salon.UI/ConversationRows.cs`, `src/Salon.UI/wwwroot/chat.js`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/**`, `tests/Salon.Engine.Tests/Scripts/**`, `docs/salon/styles/layout.md`, `docs/salon/manual/page.md`, `docs/salon/concepts/SAL-CN-3-escalation.md`, `AGENTS.md`
- [ ] [[h]] {after g} **The compact form of an action goes.** `PendingItem.razor` loses its compact form (`Compact`, `Line`, `Buttons` and the "Details" button that opened it), and `AskView`, `ChooseView`, `ProposalView` and `EscalationView` lose what only that form drew. `ConversationView` loses the cascading `Compact` value and the `Open` method, and `chat.js` no longer calls `Open` when a marker is pressed. `Expanded` and `OnExpand` stay on the widget views, which use them for reply threads. The rules of `salon.css` for the compact form and its tests are removed. No new test: what the full form does is already tested, and a fault of the removal shows as a failing build or an existing failing test.
  - Files: `src/Salon.UI/World/Widgets/**`, `src/Salon.UI/World/ConversationView.razor`, `src/Salon.UI/wwwroot/chat.js`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/**`
- [ ] [[j]] {after h; small} **Feeds drop the two flags.** `Conversation.Rowed` and `Conversation.Inline` are removed, with what sets them in `src/Salon.Host/DeskFeed.cs`, `src/Salon.Mock/MockWorld.cs` and `src/Salon.Mock/Scenes.cs` (the scenes `actions` and `long-conversation`), and the assertions on them in `tests/Salon.Host.Tests` and `tests/Salon.UI.Tests`. The descriptions and comments of those two scenes no longer name a lane or a width of 1100 pixels. The `Row`, `Belongs` and `Prompt` of an item stay, as the arrangement reads them. No new test: nothing a person sees changes.
  - Files: `src/Salon.UI/IWorldFeed.cs`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.Mock/MockWorld.cs`, `src/Salon.Mock/Scenes.cs`, `tests/Salon.Host.Tests/**`, `tests/Salon.UI.Tests/**`
- [ ] [[k]] {after j; gate} **One-column conversations land.** Every agent's conversation and the Desk's drafts are drawn in one column at every width, with each action inside its message. The lane, the older arrangement, the "Waiting on you" strip and the compact form are gone. The scenes `actions` and `long-conversation` show the result under `salon serve --mock` from the plan's branch.
  - Read: account of SAL-PL-81g
  - Read: account of SAL-PL-81h
  - Read: account of SAL-PL-81j
