# The Desk puts Approve and Complete step buttons in its conversation

Two things wait on the person that the Desk can only describe in prose: a plan's landing at a
gate, and a `human` step for the person to finish. The Desk gets a way to put each in its
conversation as an item with the toolbar's own button. The person, 2026-12-28: "Let's note the
friction here. You should be able to present a widget for both scenarios I think."

Territory: src/**, tests/**, docs/salon/manual/**, docs/salon/styles/layout.md, docs/salon/concepts/**

Icon: 🔘

## What is there already

- `pass_up` takes `about`, `line`, `title` and `act`. For the Desk, `PassUp` in
  `src/Salon.Engine/DeskRoom.cs` accepts a plan's escalation or a Specialist's matter that
  salon has told it of. A gate's address such as `SAL-PL-100/b` is refused.
- `Escalations.DeskNews` (`src/Salon.Core/Escalations.cs`) tells the Desk, as news and with no
  turn, that a plan waits at a gate. It tells the Desk of no `human` step.
- `WaysToAct.Offers` (`src/Salon.Core/Conversation.cs`) counts a `PassedUp` as a way to act
  only where it carries a suggestion. The suggested acts (`AgentReports.Suggestible`) hold no
  act for Complete step.
- `EscalationView.razor` draws a suggested act as the `Toolbar` with `Only`. It passes no
  `Step`, so the toolbar draws no Complete step there.
- `Toolbar.razor` sends the commit of the landing as it is drawn now, and salon refuses a
  landing approval for another commit (`ApproveLandingAsync` in `src/Salon.Host/PlanMoves.cs`).
  Approve for a landing acts on one press. Complete step opens a field for a note first. With
  `Only`, an act that is off is not drawn.
- `EscalationWidgets.Items` builds items from escalations, and keeps ended ones in memory only.
- `Widget.WaitsHere` (`src/Salon.UI/IWorldFeed.cs`) says whether an item is counted by the
  closed bar, the markers of the list and the column. A matter passed to the Desk counts only
  where it is a gap.
- `PairedPage` already lets a paired device approve a landing and complete a step.

## Decided

- The person, 2026-12-28: "Let's note the friction here. You should be able to present a
  widget for both scenarios I think." The two scenarios are Approve for a landing that waits at
  a gate, and Complete step for a `human` step that the person is to finish.
- The request, 2026-12-28: the person presses and salon acts. The Desk gets no power to
  approve a landing or to complete a step.
- The request, 2026-12-28: the button is the toolbar's own act, with the same checks and
  refusals. A press approves only the landing that the item showed.
- The request, 2026-12-28: Decline, Revert and Drop step are never offered this way.
- The request, 2026-12-28: keep it small, reuse the item and the toolbar that exist, and add no
  general system of widgets.
- **Choice 141 of SAL-TK-1106: Which `human` steps get Complete step.** The person, 2026-12-28,
  took option a, "Any the toolbar would let you complete". As the option was put: a step whose
  turn has come, tried or not, failed or not. The item shows the step's own text, says a
  standing failure where there is one, and says to press only once the person has tried the
  step.

## The author's choices

- **One wait on another plan.** The plan waits on `SAL-PL-98h`, as SAL-PL-98 changes the same
  code: the conversation's records, `Escalations.cs`, the pending items and the toolbar's
  Approve. Other open plans list some of the same files for other behaviour, as the `Same file:`
  item of each step says, and the plan waits on none of them.
- **`pass_up`, and no new tool.** The Desk already calls `pass_up` to put a matter before the
  person with a button. The matter is named by the step's full address, such as `SAL-PL-100b`
  or `SAL-PL-90j`. An address with no stroke cannot be mistaken for an escalation's name. The
  call takes no `act`, because the step says which button it waits for.
- **No need to have been told.** Salon checks the plan as it stands at the call. A gate is only
  news, and a `human` step is not told at all.
- **The offer is a record.** It is a `PassedUp` in the Desk's conversation with a key of its
  own, so it is still there after a restart. It is bound to the landing's commit, or to the
  step's last failure. A newer landing or a newer failure ends the item.
- **One item view.** The offer is drawn by `EscalationView`, headed by what it asks and not as
  an escalation. A failed step may then have two items: its escalation, and the offer with the
  button.
- **Pressed as on the toolbar.** Approve acts on one press and Complete step opens the note
  field. The item adds no question of its own.
- **Counted once.** The plan's gate or step already shows the wait and sends the phone notice.
  The offer adds to no count or marker and sends no notice, as a task's or a plan's matter
  passed to the Desk does. `layout.md` says that the closed bar always shows the count of the
  listener's open items, so SAL-PL-103b changes that line and the line on the markers.
- **A paired phone.** The item's button is the toolbar's, and a paired device may already
  press both acts. Nothing changes there.
- **What a gate shows** stays in the column. The item's "Details" selects the gate's step, and
  SAL-PL-102 changes what that place shows. The plan waits on no step of SAL-PL-102.
- **Reports keep their acts.** `send_report` shares the list of suggested acts with `pass_up`.
  The list gains nothing.

## Open

Nothing.

## Steps

- [x] [[a]] {after SAL-PL-98h; by SAL-TK-1128} **Desk offers a press with pass_up.** `pass_up` from a Desk takes a step's full address as `about`, such as `SAL-PL-100b`, without having been told of it. A gate is accepted only while its landing waits for the person's approval. A `human` step or part is accepted while `HumanSteps.Refusal` (`src/Salon.Core/PlanRun.cs`) is null for it, which is where the toolbar would let the person complete it, tried or not and with a failure standing or not. The call is refused, with the reason, where nothing waits at the step, where the step is neither a gate nor the person's, where an `act` is given, and where the same matter is already offered. A plan's owner and a Specialist are refused a step address. The call records a `PassedUp` in the Desk's conversation, with a key of a new kind holding the plan, the step, and the landing's commit or the step's last failure. The record carries a suggestion of `approve` or `complete step`, so `WaysToAct.Offers` counts the turn as giving the person a way to act. `AgentReports.Suggestible` gains nothing. One rule in `Salon.Core`, over the plan's view, says whether an offer's matter still stands, and if not what became of it: landed, another landing waits, step done, step failed since the offer, step dropped, plan declined, or else no longer waiting. A landing sent back is said to be sent back where the plan's log records it. `pass_up` and the item of SAL-PL-103b both ask that rule. This step tells the Desk of the new use in `src/Salon.Core/Texts/desk.md`, in the descriptions of `pass_up` in `McpToolServer.cs`, in `docs/salon/manual/server.md` and in `SAL-CN-3`. The Desk's text says to offer Complete step only where the person has tried the step or is being asked to. Tests copy `tests/Salon.Engine.Tests/EscalationTests.cs` (`PassUp`, `DeskTurn`), with the landing set up as in `PlanMovesTests.cs`. They catch an offer accepted for a landing that does not wait or a step whose turn has not come, a second item for the same matter, and a matter said still to stand after the landing was replaced or the step was done, failed or dropped.
  - Files: `src/Salon.Core/Escalations.cs`, `src/Salon.Core/PlanView.cs`, `src/Salon.Core/Texts/desk.md`, `src/Salon.Engine/DeskRoom.cs`, `src/Salon.Tools.Mcp/McpToolServer.cs`, `tests/Salon.Core.Tests/**`, `tests/Salon.Engine.Tests/**`, `docs/salon/manual/server.md`, `docs/salon/concepts/SAL-CN-3-escalation.md`
  - Same file: this step adds a step address to `pass_up`, a rule on whether an offer's matter still stands, and the Desk's words on the offer. The open steps of other plans that list these files, apart from those of SAL-PL-98, change other things: authors' sessions (`SAL-PL-85j`, `SAL-PL-85k`, `SAL-PL-85m`, `SAL-PL-86w`), a Desk's `withdraw` and a Specialist's recorded wait (`SAL-PL-86p`, `SAL-PL-86s`), test scripts and a Specialist's icon (SAL-PL-96), pauses (SAL-PL-99), test guards and test cost (SAL-PL-100), submodule libraries (SAL-PL-101), and kept pictures and approval summaries (SAL-PL-102). None changes `pass_up` or the address it takes, so a merge settles neighbouring edits.
- [x] [[b]] {after a; by SAL-TK-1131} **The item draws the toolbar's button.** The Desk's conversation in the command bar shows each offer of SAL-PL-103a as a pending item, at the turn that made it. `DeskFeed` builds the item from the conversation's record, not from the memory `EscalationWidgets` keeps, so an ended item is still ended after a restart. An open item shows the Desk's title, or else "Approve the landing at" or "Complete step" with the step's address, the plan, the Desk's line, "Details", and the toolbar's button. An item for a `human` step also shows the step's own text, a failure that stands on it, the build line where the plan view carries one, and salon's words to press only once the person has tried the step. `Acts.OfSuggestion` (`src/Salon.UI/Acts.cs`) takes the offer's `complete step` for Complete step. `EscalationView` passes the `Toolbar` the step that holds the offered step or part, and only the offered part's Complete step is drawn. For a landing, the toolbar is given the commit the item showed, draws Approve only while that commit waits, and sends that commit. Where the toolbar holds Approve off, for an unanswered choice or a fork that holds the landing, the item stays open and says the toolbar's reason in place of the button. An item whose matter no longer stands has no button and is one greyed line saying what became of it. An offer is neither counted nor marked again and sends no phone notice, because the plan's gate or step already shows the wait: the `WaitsHere` of the offer's widget is false. The step changes two lines of `docs/salon/styles/layout.md` to say that a Desk's offer is left out: the line that says the closed bar always shows the count of the listener's open items, and the line that says the markers above and below the list count the open actions out of sight. `docs/salon/styles/layout.md` under "what an agent asks" also gains the Desk's offer as an item of the bar, and the line saying an escalation's suggested act asks before it acts gains that an offer's button acts as the toolbar's does. `docs/salon/manual/page.md` says what the item is. A mock scene in `src/Salon.Mock/Scenes.cs` shows an open landing, an open step and an ended item. Tests copy `tests/Salon.UI.Tests/EscalationItemsTests.cs` and the Desk's item tests in `tests/Salon.Host.Tests/DeskTests.cs`. A test for a button that acts on an outdated landing: once another landing waits, the item offers no Approve, and a press made from the earlier drawing sends the earlier commit. A test for an item that stays open after its matter is settled: a landing approved, and a step completed, from the column each end the item, also in a new `DeskFeed`. Other tests catch Complete step drawn for the wrong part, and one wait counted twice.
  - Files: `src/Salon.UI/**`, `src/Salon.Host/DeskFeed.cs`, `src/Salon.Mock/**`, `tests/Salon.UI.Tests/**`, `tests/Salon.Host.Tests/**`, `docs/salon/manual/page.md`, `docs/salon/styles/layout.md`
  - Same file: this step adds the item for the Desk's offer and draws the toolbar's button in the item. The open steps of other plans that list these files, apart from those of SAL-PL-98, change other things: a Specialist's recorded wait (`SAL-PL-86s`), the Archive dialog and agents' marks and icons (SAL-PL-96), pauses (SAL-PL-99), what the manual says of submodule libraries (SAL-PL-101), and kept pictures and what a waiting approval shows (SAL-PL-102). None adds an item to the Desk's conversation or changes what the toolbar's Approve and Complete step do, so a merge settles neighbouring edits.
- [x] [[e]] {after b; by SAL-TK-1155; small} **Focus and refusal style of an offer.** Two faults that the review of SAL-PL-103b found in the Desk's offer in the command bar are mended. When Approve or Complete step is pressed in an offer and salon says it was done, the keyboard focus goes on as `docs/salon/styles/layout.md` says for an answered action: to the next open action, else to the box to write in, and where there is no box to the item's own line. A refused press leaves the focus in the item. `EscalationView` uses the `SendFromItem` that `ConversationView` already gives its items and `ChangeItemView` already uses, and adds no second way to move the focus. Salon's answer to a press, drawn in the offer by `PlanAnswer`, gets the border, status colour, grid and spacing that the same answer has in the column and in the bar (the `.plan-answer` rules of `src/Salon.UI/wwwroot/salon.css`). The toolbar in the column, and an ordinary escalation's suggested act, behave as before. Tests in `tests/Salon.UI.Tests` catch the focus lost after each of the two presses, and the focus moved by a refused press. The refused answer is looked at in the mock scene `offers`.
  - Files: `src/Salon.UI/World/Widgets/EscalationView.razor`, `src/Salon.UI/Components/Toolbar.razor`, `src/Salon.UI/wwwroot/salon.css`, `tests/Salon.UI.Tests/**`
  - Same file: this step changes only where the focus goes after a press in a Desk's offer, and the style of the answer drawn there. No step of another plan changes the offer, so a merge settles neighbouring edits.
- [x] [[c]] {after b, e; gate} **Land the Desk's two buttons.** Judge from the accounts whether the Desk can offer both presses, whether a press reaches only what the item showed, and whether a settled matter ends its item.
  - Read: account of SAL-PL-103a
  - Read: account of SAL-PL-103b
  - Read: account of SAL-PL-103e
- [ ] [[d]] {after c; human} **Press both buttons.** On the installed build, when a landing waits at a gate, ask the Desk to offer Approve, and when a `human` step is yours and you have tried it, ask the Desk to offer Complete step. Press one of each on the computer, and one of each on a paired phone. Say whether the item showed enough to decide, whether it ended as you expected, and what got in the way.
