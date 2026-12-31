---
task: 20261231-0322-reviewed
address: SAL-TK-1179
workflow: reviewed
steps: SAL-PL-109c
stopped: reviewed
started: 2026-12-30T16:22:47Z
ended: 2026-12-30T17:09:00Z
branch: sal/tk-1179
base: 91a55ecff95e6ca26e25b268fbf7d33f1dc41fc6
tokens: 510937
by-model: claude-opus-5-6=124032, claude-sonnet-5-6=262873
budget: 0
---

# Task 20261231-0322-reviewed

## Task

> The records are made and the command works; this step only shows them. Where to start, read from the plan's branch:
>
> **The records**
> - `src/Salon.Core/Conversation.cs`: `HandoverRecord` and `HandoverRequest`, and `ConversationState.Handovers` (oldest first) and `.HandoverRequest` (the one still open, or null). A record's `Seq` is the number of the request it ends, or of the note where nobody asked. `At` is when it was asked or made. `Ended` says whether the session ended; `Reason` says why not, and is empty where it did.
> - `ConversationState.ToldTo` already blanks the `Note` of a record that another checkout's quotation reached, and keeps the record. `Another_checkout_is_told_nothing_said_proposed_or_handed_over_after_evidence_was_read` in `tests/Salon.Core.Tests/ConversationTests.cs` shows it. So a note is offered only where the record's note is not empty, and it must be read from the state after `ToldTo`, never from the raw one.
> - `HandoverRequest.Keep` is what the person asked the agent to keep. `ToldTo` does not filter it, so do not draw it.
>
> **Where the page gets them**
> - `src/Salon.Host/DeskFeed.cs`, `Conversation(string id, Chats)`: one method builds the items of a Desk, a plan's owner and a Specialist, from the state `Visible` gives (already through `ToldTo`), as pairs of a sequence number and an item. Add the records and the open request there, so that all three agents get them. `HandoverRefusal` in the same file shows how an abandoned turn is told from one that runs: a request whose turn was abandoned is not under way.
> - `src/Salon.UI/IWorldFeed.cs`: `Widgets` (the names), `Widget`, and `OtherWidget`, the precedent for an item that is never open. `Conversation.OpenWidgets` counts what waits on the person, and `src/Salon.Host/PhoneNotices.cs` makes phone notices from it, so the new item must not be in it.
> - `src/Salon.UI/ConversationRows.cs`, `Of`: an item with neither `Row` nor `Belongs` gets a row of its own, placed by its widget's `At`. That seems to be all the line needs; check it before changing the grouping.
> - Give the request and the record that ends it the same item id, for instance from `Seq`, so that the row stays the same row when its state changes.
>
> **How it is drawn**
> - `src/Salon.UI/World/ConversationView.razor`: the rows, `EndedCards`, `WidgetItem` and `RowKey`. `src/Salon.UI/World/Widgets/WidgetTable.cs` maps a widget's name to its component.
> - An ended item is drawn today through `Widgets/PendingItem.razor` as a greyed line that is a button with a badge. That is the shape of a pending item. A hand-over is none, and a line with nothing to open must not be a button, so check what the conversation wraps round the new item.
> - `src/Salon.UI/Components/LongText.razor` opens a text in a dialog. With `ClosedLabel` it is only a button, whatever the text's length. `src/Salon.UI/World/EvidenceView.razor` uses it so in a conversation, with `OnOpenChanged`; follow it for the note. The note is an agent's words.
>
> **Settled**
> - The outcome is judged from the record's `Ended`, never from whether it has a note: a failed one may hold a note, and a done one may have its note withheld. The step asks for the note only on a line that says the session ended.
> - A failed one is told apart by its words, not by colour alone. `Reason` is shown as recorded; do not reword it.
> - A record that nobody asked for (`Asked` false) is a line too.
> - One asking can leave two failed records: the agent wrote its note, its process died, salon closed the request, and the cut-off turn was closed later. Each is a line, with an id of its own. Do not merge them, and do not change the fold.
> - A done line stays in the conversation after later messages, so its words about the next message must still read true then.
> - The command itself, and when a request is closed, are finished work of other steps.
>
> **The mock**
> - `src/Salon.Mock/Scenes.cs`: copy `Actions`, which has a Desk and a plan's owner that may be talked to, and its entry in `Known`. `LongConversation` is the other scene to look at.
> - `src/Salon.Mock/MockWorld.cs`: `Passed` and the private `Raise` it calls show how a widget is put into a conversation. `HandOverAsync` there adds no line today, and the step does not ask it to.
> - Many tests run over every scene, for example `tests/Salon.UI.Tests/PlaneSceneTests.cs`, so the new scene must hold in them.
>
> **Documents**
> - `docs/salon/styles/layout.md`, "The command bar".
> - `docs/salon/manual/page.md`: the scenes under **`serve --mock <scene>`**, and what it says of `/handover`, which must stay true.
>
> **Tests to copy**
> - `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`: `Open(scene)`, `Draw(id)` and `DrawOf(...)`, for how each outcome is drawn, that the note opens, and that a done record with an empty note offers none.
> - `tests/Salon.Host.Tests/DeskSourceTests.cs`: its fixture writes a Desk's log with `Write(...)` and a turn that quotes another checkout, for a note told to one checkout and not to the other, through the real feed.
> - `tests/Salon.Host.Tests/PlanChangeChatTests.cs` (`Asked()`, `Page()`) and `SpecialistTurnTests.cs` (`Offered()`), for the line on a plan's owner and on a Specialist.
>
> Done means that all three outcomes show on all three agents from a real log, a request that ends turns its own row into the outcome, and nothing about a hand-over is counted as waiting on the person.
>
> The step's line, as the user approved it: **Show each hand-over in the conversation.** A conversation in the command bar shows each record of SAL-PL-109a as one line, in its place among the rows of `ConversationRows`, on a Desk, a plan's owner and a Specialist. The line says one of three things: that the hand-over waits or is under way; that the session ended and a new one begins with the next message; or that it did not, and why. The line of a hand-over that ended the session opens the note. A checkout that may not be told the note is offered no note. The line is no pending item and has no count and no sign that waits on the person. `docs/salon/styles/layout.md` under "The command bar" says that rows run "newest first by time", that "An action no message prompted has a row of its own", and that messages arriving above do not move the rows being read in a scrolled list. The step keeps these rules: the line is a row of its own, placed by the time of the record. The step adds to that section that a hand-over has such a row also where a message prompted the turn, and says what the line opens. The step adds the mock scene `handovers` to `src/Salon.Mock/Scenes.cs`, with a Desk's conversation after a hand-over and a plan owner's after one that failed, and `docs/salon/manual/page.md` names the scene among its scenes. The author and the reviewer look at `handovers` and `long-conversation` at 1280 x 720 and 390 x 844, in light and dark, and say in the account what they saw. Tests catch a failed hand-over drawn as done, a note that cannot be opened, and a note shown to a checkout that must not be told it.
>
> This is step SAL-PL-109c of the plan in docs/salon/plans/SAL-PL-109-handover-command.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-109c` is built and ticked: each hand-over now shows as one line in the conversation of a Desk, a plan's owner and a Specialist. The build passes and the tests I ran pass.  **What the line shows** - **Not yet ended:** it says the hand-over is waiting for the agent's turn, or "Handing over…". The same row then turns into the outcome. - **Session ended:** "Handed over. A new session begins with the first message after this." A **Hand-over note** button opens the note in a dialog, unless there is no note or this checkout may not be told it. - **Session not ended:** "Not handed over." followed by the recorded reason, and no note button.  Nothing about a hand-over counts as waiting on you.  I also added the `handovers` mock scene and updated `layout.md` and the manual. The note button doesn't use `OnOpenChanged`, unlike the evidence view, because the line already holds the note.  **One difference from the task text:** it says the feed already filters each conversation by checkout before building it. That is only true for Desks, so I filter the hand-overs for plan owners and Specialists myself. I didn't check whether their other items (messages, proposals, forks) need the same filter.  **Tests:** they cover a failed hand-over drawn as done, a note that can't be opened, and a note shown to the wrong checkout. I ran only the affected test classes; the full run is left to the check step.  **What I saw at 1280 × 720 and 390 × 844, light and dark** - **`handovers`:**   - The Desk's done line sits between the messages in muted text, with its note button. On the narrow screen the button wraps below the text.   - The plan owner's line reads "Not handed over. The agent wrote no note." with no button.   - At 1280 wide in dark, the note opened in a readable dialog, and closing it returned focus to the button. - **`long-conversation`:** it has no hand-over, and the conversation looked normal, with "9 below" and scrolling. No load or step was reported as slow, though one look waited in the queue for over 5 minutes without starting. I reported that as friction.  I didn't see the waiting or under-way lines, or any Specialist's line, in a browser. | 262873 | c5e7a5b7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - unverified: Waiting and under-way lines not seen drawn   No mock scene holds a hand-over that is waiting or under way, so neither the author nor I saw "Hand-over waiting for the agent's turn." or "Handing over…" in a browser. No UI test draws them either: the theory in ConversationRowsViewTests has rows for Done and Failed only. The feed's states are tested through a real log in DeskSourceTests, and I read the markup in HandoverView.razor. To check: on a running salon, type /handover to a Desk with a session. One muted line should read "Handing over…" while the turn runs, and the same row should then become "Handed over. …" with the "Hand-over note" button. No count should appear at any point. - follow-up: "First message after this" can point at the wrong message   HandoverView.razor says "A new session begins with the first message after this." The line stands at the time the hand-over was asked for (or the note was made), so anything the agent says later in that same turn is drawn after the line, though it belongs to the old session. server.md says that turn also answers what is unanswered. Words that name the person's message, such as "A new session begins with your next message after this", would avoid the misreading. - follow-up: Owners' and Specialists' other items skip ToldTo   In DeskFeed.Conversation, only a Desk's state goes through Visible. The change rightly filters the hand-overs of a plan's owner and a Specialist, but their messages, proposals and forks are still built from the unfiltered state, as before this change. The task's text assumed all three were already filtered. Someone should decide whether these items may be shown to another checkout that takes the repository's key; server.md says questions, proposals and forks are withheld from it. | 248064 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,974 tests passed

## Tool calls

- implement attempt 1: `search_files` 39, `read_file` 43, `list_files` 1, `build` 2, `look` 11, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 24, `build` 1, `search_files` 9, `look` 11, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 24 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- unverified: Waiting and under-way lines not seen drawn   No mock scene holds a hand-over that is waiting or under way, so neither the author nor I saw "Hand-over waiting for the agent's turn." or "Handing over…" in a browser. No UI test draws them either: the theory in ConversationRowsViewTests has rows for Done and Failed only. The feed's states are tested through a real log in DeskSourceTests, and I read the markup in HandoverView.razor. To check: on a running salon, type /handover to a Desk with a session. One muted line should read "Handing over…" while the turn runs, and the same row should then become "Handed over. …" with the "Hand-over note" button. No count should appear at any point. - follow-up: "First message after this" can point at the wrong message   HandoverView.razor says "A new session begins with the first message after this." The line stands at the time the hand-over was asked for (or the note was made), so anything the agent says later in that same turn is drawn after the line, though it belongs to the old session. server.md says that turn also answers what is unanswered. Words that name the person's message, such as "A new session begins with your next message after this", would avoid the misreading. - follow-up: Owners' and Specialists' other items skip ToldTo   In DeskFeed.Conversation, only a Desk's state goes through Visible. The change rightly filters the hand-overs of a plan's owner and a Specialist, but their messages, proposals and forks are still built from the unfiltered state, as before this change. The task's text assumed all three were already filtered. Someone should decide whether these items may be shown to another checkout that takes the repository's key; server.md says questions, proposals and forks are withheld from it."

Said by agents, in their own words:

- implement attempt 1:
  > A look call waited in line for the machine's memory and processors for over 5 minutes and had still not started, out of a 30-minute step that requires eight or more views. A second call cost the same wait again. A shorter queue for look, or time in line not counting against the step's limit, would have spared it.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/Widgets/HandoverView.razor`
- `src/Salon.UI/World/Widgets/WidgetTable.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/DeskSourceTests.cs`
- `tests/Salon.Host.Tests/PlanChangeChatTests.cs`
- `tests/Salon.Host.Tests/SpecialistTurnTests.cs`
- `tests/Salon.UI.Tests/ConversationRowsViewTests.cs`
