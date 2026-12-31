---
task: 20261229-1319-reviewed
address: SAL-TK-1147
workflow: reviewed
steps: SAL-PL-109a
stopped: reviewed
started: 2026-12-29T02:19:38Z
ended: 2026-12-30T11:16:10Z
branch: sal/tk-1147
base: 528f3f48344513a1916c53f0bd301832a3e901eb
tokens: 1642909
by-model: claude-opus-5-6=492679, claude-sonnet-5-6=657551
budget: 0
---

# Task 20261229-1319-reviewed

## Task

> Read "The author's choices" in `docs/salon/plans/SAL-PL-109-handover-command.md` first: they are settled, and this step does all of them except the page and the bar (steps b and c).
>
> **Where to start**
> - `src/Salon.Engine/ConversationHost.cs`, `RunTurnAsync` and `TurnAsync`: whether a turn is due, the one that takes the request, the follow-up. A request alone must pass three tests that want something said: `asked` before `wakes`, `Pending.Any()` after `first`, and `Pending.Any()` in `TurnAsync`. `UpTo` is taken from `Pending.Last()`, which throws with nothing pending. `RecordIf` checks and appends under the log's lock: use its pattern for asking, so that a refusal records nothing.
> - `src/Salon.Core/Conversation.cs`: `HandedOver`, `HandingOver`, `HandoverCheckout`, the `TurnFinished` cases of `Apply`, `ToldTo`, `Message`. The record of hand-overs and the open request belong in this fold. `Message` drops `aside` for a session that begins.
> - `DeskRoom.HandOver` in `src/Salon.Engine/DeskRoom.cs`: the checks and answer that `OwnerRoom.OwnerTools` and `SpecialistRoom.SpecialistTools` need too. Share it.
> - `OwnerRoom.Opening` with `Owner.Opening`, and `Told` in the constructor of `SpecialistRoom`, which is both Aside and Opening: where a new session is told what waits. The opening need not tell a session after a hand-over from any other that begins.
> - `SpecialistRoom.Withheld`: the refusals of a Specialist's turn, for asking. For the Desk and the owner, `DeskAsync` and the owner's turn in `src/Salon.Cli/Program.cs` show what refuses a turn: a pause, no provider, an unfit model, the limit, `OwnerRoom.Ended`, `HeldAtLimit`. Step b calls the way to ask from the server, with a host that has no provider and a room made with an empty model, as `SayToOwnerAsync` in `src/Salon.Cli/MachineCommands.cs` does.
> - `Due` and `SpecialistTurnsDue` in `src/Salon.Engine/OwnerNews.cs` judge from pending lines whether the server gives a turn. Read them when you decide what "due a turn" reaches, and see that one request never gives two turns.
>
> **Traps in the code**
> - A new session begins in four ways, and none may be asked for a note: the provider lost it, the role's provider changed, salon gave it up for age, and `ToldTo` dropped it because it was told of another checkout's quotation. Age is the one that a turn of a request does not apply. The other three end the request with the reason. What was said and is unanswered is still answered by the new session as now, with no word of a hand-over; with nothing said, no further turn is given.
> - Each end closes the request: well, failed, stopped, cut by an abort (`Cut`), closed later as cut off, at the provider's limit, refused (`TurnRefused`), and the early return for `HeldAtLimit`, which records nothing today.
> - `SpecialistTurns.Stopped` reads `FailedUpTo`, which `TurnRefused` and a failed turn move. A failed hand-over with nothing said must not leave the Specialist waiting for a retry.
> - A request is the person's act, so its turn has no `ActCauses` cause, as a turn for the person's word has none. The follow-up for a missing note then does not meet the act warning (`ActNudged`). It runs once, in the same session, and the request stays open until it ends.
> - An owner's proposed change is first an unsettled `OwnerAsked` in `ConversationState.Asks`, and only then `PlanState.Change`. Tell the owner of both. A Specialist's request that a waiting change carries is neither `Open` nor `Closed`, and is still undecided for the Specialist: see `PlanRequests.Unsettled` in Core.
> - A Specialist has no `SaidAndDecided`, and does not get it: tell it only what still waits, from the state that `Opening` is given, which `ToldTo` has already cut. The owner has it, so its opening must not repeat a fork or proposal.
> - The person's words go in as theirs, set in, so that they cannot pass for a mark of salon's.
> - Old logs hold `HandedOver` with no request. They must fold to the same session and note as now, and give a record.
>
> **Tests to copy**
> - `DeskRoomTests.A_desk_that_hands_over_begins_its_next_turn_in_a_new_session_told_the_note_and_a_step_agent_is_refused_the_tool` and the test after it: `DeskFixture` with a `FakeScript` of `FakeToolCall`s.
> - `RenewedSessionTests`: `Room(ConversationRole)` builds the room of each kind, its `Clock` makes a session old, and `Talk.Scripted` with `AgentSessionLost` loses one.
> - What still waits: `PlanRequestTests` (`Ask`, `Proposes`, `OwnerTurn`), `SpecialistAskTests.Put`, and `Events.Wait` in `SpecialistEventsTests`.
> - `ConversationTests` in `tests/Salon.Core.Tests` has the theory for the serialised form of each event, and the folds of `HandedOver`. `DeskTests` and `ServerTests` assert the lists of tools exactly.
>
> **Texts and documents**
> - What the agent is told in the turn of a request takes its list of what a note holds from `desk.md`, "A session grows with every turn". The Desk still hands over by itself, with the same limit. `owner.md` and `specialist.md` say that only the person's `/handover` opens the tool. The description of `HandOver` in `src/Salon.Tools.Mcp/McpToolServer.cs` says it is for the Desk alone.
> - In `docs/salon/manual/server.md`, the bullet after "A session grows with each turn" ends "a Specialist is not", and "A Specialist's conversation" lists the only tools a Specialist has and what its session is told: keep all three true.
>
> `/handover` itself, the page's line and `page.md` are steps b and c. Leave the bar and the page alone, and say in your account which members step b calls to ask and step c reads for the record.
>
> The step's line, as the user approved it: **Agents of all three kinds can hand over.** The conversation gets a recorded request for a hand-over, with the person's words about what to keep. A conversation with an open request is due a turn, with nothing else said. The turn that takes the request is told of it as "The author's choices" of this plan says, and its end closes the request. A turn with no note gets one follow-up in the same session. A turn of a request resumes a large session that salon would otherwise give up for its age. Where the session of a turn of a request is lost, or belongs to another provider than the role's, no new session is asked for a note, and the request ends with that reason. `ConversationState` keeps a record of every hand-over, asked for or not: when it was asked or made, whether the session ended, the note, and otherwise the reason. The record's note is withheld from another checkout as `ToldTo` withholds the kept note today. A plan's owner and a Specialist get the tool `hand_over`, with the limit of `Desk.HandoverLimit`, and salon refuses it outside a turn of a request. The session after a hand-over is told what of the agent's own still waits, as "The author's choices" of this plan says, and nothing already under "What the person said and decided" is told twice. A Specialist's new session is told each wait on a task that `SpecialistEvents.OpenWaits` gives from `SpecialistInbox.Waits`. The step also gives a way to ask for the hand-over of each of the three agents, which refuses as "The author's choices" of this plan says and records nothing when it refuses. The texts `desk.md`, `owner.md` and `specialist.md`, and the tool's description in `McpToolServer.cs`, say who may hand over and when. `desk.md` no longer asks a Desk to tell the person that it has handed over. `docs/salon/manual/server.md` says who may hand over and when, and what the session after a hand-over is told, for the Desk, the owner and the Specialist. "Its turns" of `docs/salon/concepts/SAL-CN-12-plan-owner.md` says the same for the owner. The step also changes each of the following passages, which the step would otherwise make false. "The duties of a conversation" in `docs/salon/manual/providers.md` says that salon gives up a large session for its age, and gives the turn of a lost session again to a new session: the passage gets the exception for a turn of a request in both cases. The paragraph of `docs/salon/manual/server.md` that begins "A session grows with each turn", and "Its turns" of `docs/salon/concepts/SAL-CN-12-plan-owner.md`, get the same exception for age. "Its turns" also says that nothing but what the passage names gives an owner a turn, so the passage names a request for a hand-over. "A Specialist's conversation" in `docs/salon/manual/server.md` lists the only tools salon gives a Specialist, so the list gains `hand_over`. Tests run all three kinds of agent through `Salon.Engine`, after the `hand_over` tests of `tests/Salon.Engine.Tests/DeskRoomTests.cs`. They catch a request that gives no turn, a note that the next session is not told, and a session dropped by a failed turn or a turn with no note. The tests also catch a large old session replaced before it wrote its note, a new session asked for a note after a lost one, and an owner or a Specialist that hands over unasked. The tests also catch an open question, a wait on a task, a change asked of an owner, an owner's proposed change or an unanswered request that the next session no longer knows. A test of a Desk whose own hand-over fails catches a record that says the session ended.
>
> This is step SAL-PL-109a of the plan in docs/salon/plans/SAL-PL-109-handover-command.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-109a` is built and ticked: the Desk, a plan's owner and a Specialist can each be asked to hand over. The build passes, and the selected Core, Engine, Cli and Tools.Mcp tests pass with salon's test filter. My last edit after those runs was one sentence in `server.md`.  **What it does** - A request gives a turn even with nothing else said, and that turn resumes a large old session instead of replacing it. - A turn that ends well with no note gets one follow-up in the same session. - If the session is lost or belongs to another provider, no new session is asked for a note, and the record says why. - An owner or Specialist that calls `hand_over` unasked is refused. - A new session is told what of the agent's own still waits. - `desk.md`, `owner.md`, `specialist.md`, the tool's description, both manual pages and the plan-owner concept are updated.  **For the later steps** - **Step `SAL-PL-109b` asks with:** `DeskRoom.AskHandover(host, keep)`, `OwnerRoom.AskHandover(host, keep)` and `SpecialistRoom.AskHandover(host, keep)`. Null means the request was recorded; otherwise the text is the reason, and nothing is recorded. - **Step `SAL-PL-109c` reads:** `ConversationState.Handovers` for the record (`Seq`, `At`, `Asked`, `Ended`, `Note`, `Reason`) and `ConversationState.HandoverRequest` for a request still waiting.  I left the page and the bar alone.  **Files outside the plan's list** I added three templates in `src/Salon.Core/Texts/`, because agent texts live there as files: `handover-asked.md`, `handover-unwritten.md` and `owner-tool-hand-over.md`.  **Not tested** - A request under a pause or at the usage limit, or one that is stopped or aborted. - A change of provider, or a session holding another checkout's quotation. - The server's own look giving the turn. - The refusals to a request other than "no session".  **Two things to decide or watch** - Asking again while a request is open is refused with "A hand-over is already asked for, and waits for its turn." The plan does not list that case. - If a plan ends between the request and its turn, the request stays open, and step `SAL-PL-109c` would show it as waiting. | 523545 | 78e07476 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: server.md gives the wrong limit for a hand-over note   docs/salon/manual/server.md:416 says a note may have at most 8,000 characters. `Desk.HandoverLimit` (src/Salon.Core/Desk.cs:608) is 20,000, `HandoverMoves.HandOver` enforces that for all three agents, and the plan says 20,000. Write 20,000. - to fix: Specialist asked mid-turn: refusal says it will be answered   `SpecialistRoom.AskHandover` passes `Withheld` as the refusal, and `HandoverMoves.Ask` runs it before `Held`. While the Specialist is answering, `Withheld` returns "A turn is under way, and the next one answers it." (SpecialistRoom.cs:171). That is true of a message, which is kept, but false here: the request is refused and nothing is recorded, so no later turn answers it. SAL-PL-109b shows this reason to the person. The Desk and the owner get the right words, "The agent is answering. Ask when it has finished." Give the Specialist the same, for instance by looking at the turn's lock before the refusal, and test the ask during a turn for the three kinds: the reason, and that no `HandoverAsked` is recorded. - to fix: Owner told a request waits that its open proposal answers   `Owner.Waiting` (src/Salon.Core/Owner.cs) lists every request with `Open` true. A request stays `Open` until salon puts the change, so an unsettled `OwnerAsked` that names it in `Requests` leaves it `Open`. The new session is then told both "You proposed this change, and salon has still to put it to the user" and "Request 1 ... waits for your answer", and may answer it a second time or decline it. The plan asks for the requests the owner "has not answered". `OwnerNews.Due` already treats such a request as being answered (its `answering` set). Leave out the requests that an unsettled proposed change names, and test it. - to fix: Two inserted members split other members' doc comments   In src/Salon.Core/Conversation.cs, `StillWaiting` was put between the doc comment of `SaidAndDecided` and that method. `StillWaiting` now carries two `<summary>` blocks and a `<param name="reached">` it does not have, and `SaidAndDecided` has no comment. In src/Salon.Engine/SpecialistRoom.cs, `AskHandover` was put inside the doc comment of `TakeTurnAsync`. `AskHandover` now carries that method's summary, its `retry` parameter and its `<returns>`, and `TakeTurnAsync` keeps only the `<exception>` line. Move each new member above or below the whole comment of its neighbour. - to fix: server.md: what a Specialist's session is told is stale   Under "A Specialist's conversation" in docs/salon/manual/server.md, the paragraph "A session is told the Specialist's name, its accepted objective, ..." was not changed. It does not name what `SpecialistRoom.Waiting` now adds to every session that begins: open questions and choices, waiting proposals, waits on tasks and undecided changes asked of an owner. It also still says a lost session "is begun again from these and the conversation's log", but the waits come from `specialists.json` and the asked changes from the plans' logs. The task named this passage as one to keep true. Add what still waits, or link to the bullet under "The server" that says it. - to fix: Behaviour the step names has no test   The author's account lists some of these as not tested, and all can be tested from the first tier. (1) A request where the role's provider has changed: the step's line says no new session is asked for a note and the request ends with that reason. `HandoverTests` covers only the lost session. (2) The note in `ConversationState.Handovers` withheld by `ToldTo` for another checkout: SAL-PL-109c relies on it to keep a note from being shown. (3) An owner's change already put to the user (`PlanState.Change`): the owner's test has only the unsettled `OwnerAsked`, so the second branch of `Owner.Waiting` could be dropped unseen. (4) A request ended by the provider's limit and by an abort, which are branches of their own in `Handed` and in `RunTurnAsync`. (5) `OwnerNews.Due`, `SpecialistTurnsDue` and `Pass` giving a turn for a request alone: all three were changed, and the diff adds no test of the changes. - follow-up: A request stays open where the plan ends before its turn   `OwnerNews.Due` passes over an ended plan, and `OwnerAsync` in src/Salon.Cli/Program.cs returns on `Ended()` before the turn is asked for. A request recorded just before the plan ends is therefore never closed, and the line of SAL-PL-109c would say for good that the hand-over waits. SAL-PL-109b closes a request whose turn cannot be started, and can cover this by recording `HandoverUnmade` with the text of `Ended()`. | 339546 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: `SAL-PL-109a` is built and ticked: you can ask a Desk, a plan's owner or a Specialist to hand over. The build passes, and a broad selection of the tests (handover, conversation, owner, Specialist, Desk and architecture among them) passes under salon's test filter.  **What it does** - A request gives a turn even with nothing else said, and that turn resumes a large old session instead of replacing it. - A turn that ends well with no note gets one follow-up in the same session. - If the session is lost or belongs to another provider, no new session is asked for a note, and the record says why. - An owner or Specialist that calls `hand_over` unasked is refused. - A new session is told what of the agent's own still waits. - `desk.md`, `owner.md`, `specialist.md`, the tool's description, both manual pages and the plan-owner concept are updated.  **Fixed since the review** - `server.md` now gives the note limit as 20,000 characters, and says a Specialist's new session is told what still waits. - A Specialist asked while answering now gets "The agent is answering. Ask when it has finished." - An owner's new session no longer lists a request that its own proposed change already answers. - The two split doc comments are back with their members. - There are new tests for each missing behaviour the review listed.  **For the later steps** - **Step `SAL-PL-109b` asks with:** `DeskRoom.AskHandover(host, keep)`, `OwnerRoom.AskHandover(host, keep)` and `SpecialistRoom.AskHandover(host, keep)`. Null means the request was recorded. Otherwise the text is the reason, and nothing is recorded. - **Step `SAL-PL-109c` reads:** `ConversationState.Handovers` for the record (`Seq`, `At`, `Asked`, `Ended`, `Note`, `Reason`) and `ConversationState.HandoverRequest` for a request still waiting.  I left the page and the bar alone.  **Files outside the plan's list** I added three templates in `src/Salon.Core/Texts/`, because agent texts live there as files: `handover-asked.md`, `handover-unwritten.md` and `owner-tool-hand-over.md`.  **Not tested** - A pause keeping a request waiting. - A session told of another checkout's quotation ending the request. - The refusals to ask for a paused agent, a request already open, or an agent held at the usage limit.  The process test tier was not run.  **Two things to decide or watch** - Asking again while a request is open is refused with "A hand-over is already asked for, and waits for its turn." The plan does not list that case. - If a plan ends between a request and its turn, the request stays open, and step `SAL-PL-109c` would show it as waiting. Step `SAL-PL-109b` can close it. | 134006 | 076db016 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A request stays open where the plan ends before its turn   Not mended since the last review, and the author leaves it to SAL-PL-109b. `OwnerNews.Due` passes over an ended plan, and `OwnerAsync` in src/Salon.Cli/Program.cs returns on `room.Ended()` before `RunTurnAsync` is reached. An owner's request recorded just before its plan ends is therefore never closed, and the line of SAL-PL-109c would say for good that the hand-over waits. SAL-PL-109b closes a request whose turn cannot be started, and can record `HandoverUnmade` with the text of `Ended()` there. - follow-up: A held Specialist can close a request a turn is taking   Found by reading, not run. `SpecialistRoom.TakeTurnAsync` records `HandoverUnmade` when `HeldBack` refuses, before it holds the turn's lock and without looking at `TaskLock.Driver`. If `salon specialist say` runs while another process gives the turn of the request, and the spending cap has been reached meanwhile, the request is closed in the middle of its turn. The agent's `hand_over` is then refused as unasked. If the note was already written, the log gives two records: one that says the hand-over failed, and one that says the session ended unasked. The page does not reach this, as `Withheld` stops it first. Record `HandoverUnmade` only where no turn is under way. - follow-up: Four ends and refusals of a request have no test   The author names these as untested, and reading finds them right. (1) A session told of another checkout's quotation ends the request, in `ConversationHost.TurnAsync`. (2) A pause keeps a Specialist's request waiting, where a refusal in `TakeTurnAsync` closes it. (3) `AskHandover` refuses a paused agent, an ended plan, a Specialist at its cap or with a failed turn, and an agent at the usage limit, and records nothing. (4) A second request is refused while one is open. SAL-PL-109b shows these reasons to the person, so its tests are a good place for (3) and (4). | 645812 |  |

## Stopped attempts

- review attempt 2: began anew

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,688 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,699 tests passed

## Tool calls

- implement attempt 1: `read_file` 60, `list_files` 1, `search_files` 80, `build` 4, `test` 6, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 25, `search_files` 7, `test` 1, 1 refused
- implement attempt 2: `search_files` 17, `list_files` 1, `read_file` 19, `test` 3, `build` 1, 1 refused
- review attempt 2: `read_file` 42, `build` 1, `test` 3, `search_files` 17, 2 refused

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- compressed: implement attempt 1: session compressed 2 times; tokens before each: 165357, 171463
- waited: 45 min in all to start or for the machine's resources
- refused: review attempt 1: `send_report` refused once: "The title of finding 5 is 61 characters long, and the most is 60. Put the rest in its detail."
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- refused: review attempt 2: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: A request stays open where the plan ends before its turn   Not mended since the last review, and the author leaves it to SAL-PL-109b. `OwnerNews.Due` passes over an ended plan, and `OwnerAsync` in src/Salon.Cli/Program.cs returns on `room.Ended()` before `RunTurnAsync` is reached. An owner's request recorded just before its plan ends is therefore never closed, and the line of SAL-PL-109c would say for good that the hand-over waits. SAL-PL-109b closes a request whose turn cannot be started, and can record `HandoverUnmade` with the text of `Ended()` there. - follow-up: A held Specialist can close a request a turn is taking   Found by reading, not run. `SpecialistRoom.TakeTurnAsync` records `HandoverUnmade` when `HeldBack` refuses, before it holds the turn's lock and without looking at `TaskLock.Driver`. If `salon specialist say` runs while another process gives the turn of the request, and the spending cap has been reached meanwhile, the request is closed in the middle of its turn. The agent's `hand_over` is then refused as unasked. If the note was already written, the log gives two records: one that says the hand-over failed, and one that says the session ended unasked. The page does not reach this, as `Withheld` stops it first. Record `HandoverUnmade` only where no turn is under way. - follow-up: Four ends and refusals of a request have no test   The author names these as untested, and reading finds them right. (1) A session told of another checkout's quotation ends the request, in `ConversationHost.TurnAsync`. (2) A pause keeps a Specialist's request waiting, where a refusal in `TakeTurnAsync` closes it. (3) `AskHandover` refuses a paused agent, an ended plan, a Specialist at its cap or with a failed turn, and an agent at the usage limit, and records nothing. (4) A second request is refused while one is open. SAL-PL-109b shows these reasons to the person, so its tests are a good place for (3) and (4)."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/manual/providers.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/SpecialistAgent.cs`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/handover-asked.md`
- `src/Salon.Core/Texts/handover-unwritten.md`
- `src/Salon.Core/Texts/owner-tool-hand-over.md`
- `src/Salon.Core/Texts/owner.md`
- `src/Salon.Core/Texts/specialist.md`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Factories.cs`
- `src/Salon.Engine/HandoverMoves.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/SpecialistEvents.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Engine/SpecialistTurns.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Engine.Tests/HandoverTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
