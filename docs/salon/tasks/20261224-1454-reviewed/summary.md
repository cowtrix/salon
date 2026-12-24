---
task: 20261224-1454-reviewed
address: SAL-TK-805
workflow: reviewed
steps: SAL-PL-76g
stopped: reviewed
started: 2026-12-24T03:54:33Z
ended: 2026-12-24T04:09:19Z
branch: sal/tk-805
base: 94fd9c8980733965e4ab69ea8a41483694c57bcc
tokens: 302994
by-model: claude-opus-5-5=75609, claude-sonnet-5-5=151776
budget: 0
---

# Task 20261224-1454-reviewed

## Task

> This step makes a conversation's log say, for every message and act, which turn it came from, and makes each turn record what it was about (its subject). A later step uses these to set each pending action beside the agent message that prompted it, and to word a message's "Escalated by SAL-TK-745". The page does not change in this step.
>
> Starting files and members:
> - `src/Salon.Core/Conversation.cs`:
>   - `TurnStarted` (about line 38). Add `Subject` (string?) beside `Cause`, with the same `[JsonIgnore(Condition = WhenWritingNull)]`, so that older logs read and null is not written.
>   - `Line` (about line 302). It may gain `Turn` (int?).
>   - `ConversationState` (about line 362). It has `OpenTurn`, the private `OpenCause`, `OpenFrom`, `Proposals`, `Forks`, `Drafts`, `Passed` and `PassedWith`.
>   - `Apply` (about line 593): the `Said` arms (lines 597–604) and the `TurnStarted` arm (about line 613); `PassedUp` is at about line 715 and `DraftMade` at about line 729.
>   - `WaysToAct.Offers` (about line 340) and the `ActGap` logic (about lines 769–812), which is set from `OpenCause` alone.
> - `src/Salon.Engine/ConversationHost.cs`:
>   - `RunTurnAsync` (about line 197) computes `var cause = asked ? null : needsAct?.Invoke();` (about line 238) and passes `cause` to `TurnAsync`, which writes `TurnStarted`.
>   - The nudge turn (about line 292) passes `ActCauses.Nudge`.
> - `src/Salon.Engine/DeskRoom.cs`, `ActCause()` (about line 286). It picks escalation, then gate, then Specialist, from `Desk.EscalationsDue(tasks, state)`, `Desk.GatesDue(tasks, state)` and `state.Told` keys with `Owner.Waits`.
> - `src/Salon.Cli/Program.cs`:
>   - about line 1238 gives the Desk's turn (`needsAct: room.ActCause`);
>   - about line 1143 gives an owner's turn through `OwnerRoom.RunTurnAsync`.
> - `src/Salon.Engine/OwnerRoom.cs`, `RunTurnAsync` (about line 94).
> - `src/Salon.Engine/SpecialistRoom.cs`, the two `host.RunTurnAsync` calls (about lines 185 and 221).
>
> Settled:
> - **Where the turn is kept.** `Proposal`, `Fork` and `Draft` live in `src/Salon.Core/Desk.cs`, and `PassedNote` in `src/Salon.Core/Escalations.cs`. Both files are outside this plan's territory: do not change them. Keep the turn inside `Conversation.cs`:
>   - `Line` gains `Turn`.
>   - `ConversationState` gains a map from an event's log number to its turn, filled in `Apply` for each `Said`, `TaskProposed`, `ForkPut`, `DraftMade` and `PassedUp` appended while `OpenTurn` is set, with a public lookup such as `TurnOf(long seq)` (null where no turn was open). Callers find a proposal's turn by `TurnOf(proposal.Asked.Seq)`, a fork's by `Put.Seq` and a draft's by `Made.Seq`.
>   - Pass-ups gain a map by key to their log number, time and turn, because the later step needs the pass-up's time and row. Name it, for example `PassedAt`.
>   - No event other than `TurnStarted` gains a field.
>   - Older logs gain turns by the same fold, from `OpenTurn`.
> - **`RowOf`.** `ConversationState.RowOf(int turn)` returns the `Line` of the last agent message said in that turn, else null.
> - **The subject in the host.**
>   - `RunTurnAsync` gains `Func<string?>? subject = null`, asked at the same point as `needsAct` and only where `!asked`, so a turn on the person's words has none. Pass it to `TurnAsync`, which writes it on `TurnStarted.Subject`.
>   - The nudge turn carries the same subject as the turn it follows up.
>   - `Subject` must never set `ActGap` or count as a cause: `OpenCause` stays fed by `Cause` alone.
> - **What the rooms pass.**
>   - `DeskRoom` gains a subject function beside `ActCause` that names the task or plan address behind the same choice `ActCause` makes: the first due escalation's task (or plan), the gate's plan or task, or the Specialist's matter. Read what `Desk.EscalationsDue`, `Desk.GatesDue` and the `Told` keys hold to get an address. Where none can be named, it gives null.
>   - `Program.cs` passes it to the Desk's turn beside `needsAct`.
>   - `OwnerRoom` and `SpecialistRoom` pass a subject where the room knows what the turn is about (for an owner, perhaps the plan's own address, or the task salon is telling it of), and no `needsAct`.
>   - Read each room. Say in your last message what each passes and why, and where none is known.
>
> Tests, first tier:
> - **Fold tests** in `tests/Salon.Core.Tests/ConversationTests.cs`, copying how its tests build events and call `ConversationState.Fold`; its `ActGap` tests show the turn events. Cover:
>   - an act and a message of one turn share its number, and `RowOf` gives the last agent line;
>   - two acts of one turn give the same row;
>   - a turn with an act and no agent message gives a null `RowOf`;
>   - an act appended with no turn open has no turn;
>   - a log of events with no `Subject` (written as before this step) folds and gives the same rows;
>   - `Subject` round-trips through the event's JSON, and is absent from the JSON when null.
> - **Host tests** in `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`. Copy the host setup of that file and the follow-up setup of `tests/Salon.Engine.Tests/DeskActFollowUpTests.cs`, which drives `needsAct` and `ActGap`. Cover:
>   - a turn with a cause and a subject writes both on `TurnStarted`;
>   - a turn on the person's words writes neither;
>   - a turn with a subject and no cause that ends with no act is not warned (no `ActNudged`, no warning line), while a turn with an escalation cause that ends with no act still is.
>
> Done when `dotnet build` and the first tier pass.
>
> The step's line, as the user approved it: **Conversation fold: turn and subject.** In `src/Salon.Core/Conversation.cs`, `TurnStarted` gains optional `Subject` (the address of the task or plan that caused the turn; null where none, written only where set, and absent in older logs). `ConversationState.Apply` records, for each `Said`, `TaskProposed`, `ForkPut`, `DraftMade` and `PassedUp` appended while a turn is open, that turn's number on the line, proposal, fork, draft and pass-up entries (null where no turn is open, and for all entries of older logs: the fold works out the turn from `OpenTurn`, so older logs gain it too). It gives a function `ConversationState.RowOf(turn)` that returns the line to which the acts of a turn belong: the last agent line of that turn, else null. Only the Desk's turns have a `Cause` today (`needsAct: room.ActCause`, passed where the Desk's turn is given in `src/Salon.Cli/Program.cs`); `OwnerRoom` and `SpecialistRoom` pass none, and `ConversationHost` sets `ActGap` by the cause alone. So the subject is a value of its own: `ConversationHost.RunTurnAsync` takes a `subject` beside the cause and writes it on `TurnStarted`, and never uses it to set `ActGap`. `DeskRoom` and `Program.cs` pass the Desk's subject with its cause. `OwnerRoom` and `SpecialistRoom` pass a subject where the room knows what the turn is about (the step reads each room and says what it found) and no cause; where none is known the subject is null. First-tier tests copying the fold tests of `tests/Salon.Core.Tests/` and `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`: an act and a message of one turn share its number, and `RowOf` gives the last agent line; two acts of one turn give the same row; a turn with an act and no message gives none; an act with no turn open gives none; a log written before this step reads, and gives the same rows; the subject is on `TurnStarted` for an escalation turn and absent for a turn on the person's words; an owner's turn that has a subject and no cause, and ends with no act, is not warned (no `ActGap`), where the Desk's turn from an escalation that ends with no act still is.
>
> This is step SAL-PL-76g of the plan in docs/salon/plans/SAL-PL-76-actions-beside-the-message-that-prompted-them.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The fold now records which turn each message and act came from, and `TurnStarted` carries an optional `Subject`. `dotnet build` passes. The new tests and the neighbouring conversation test classes pass, 129 tests in all across UI, Core and Engine. I did not run the whole first tier.  **Fold (`src/Salon.Core/Conversation.cs`)** - `Line` gains `Turn`. `ConversationState` gains `TurnOf(seq)`, set for each `Said`, `TaskProposed`, `ForkPut`, `DraftMade` and `PassedUp` appended while a turn is open. It is null otherwise, and older logs get it from `OpenTurn`. - `PassedAt` maps a pass-up's key to a new `PassedAtEntry(Seq, At, Turn)`. - `RowOf(turn)` returns the last agent line of that turn, else null. - `TurnStarted.Subject` is not written when null. `OpenCause` is still fed by `Cause` alone, so a subject never sets `ActGap`.  **Host and rooms** - `ConversationHost.RunTurnAsync` takes `Func<string?>? subject`, asked only where the turn is not on the person's words. It is written on `TurnStarted`, and the nudge turn carries the same subject. - `DeskRoom.ActSubject()` follows `ActCause`'s order:   - A due escalation gives its task id.   - Otherwise the plan address from a waiting `plan:<addr>:…` key.   - Otherwise the gate's task id.   - Otherwise a Specialist's matter, which is the third part of a `specialist:<name>:<key>` key. A Specialist's own `gap:N` matter has no address, so it gives null. - `Program.cs` passes it as `subject: room.ActSubject` beside `needsAct`. - `OwnerRoom` passes the plan's own address: its turns are salon telling the owner of that plan, and there is no cause. - `SpecialistRoom` passes none. Its subject would be evaluated before `first` takes the batch, so no matter is known then, and a batch can span several matters. A later step could name it if it moves that choice.  **Tests** - **Fold:** the fold tests are in `ConversationTests.cs`. They cover the shared turn number, `RowOf` giving the last agent line, two acts sharing a row, an act with no agent message giving no row, an act with no turn open, `PassedAt`, a log with no `Subject` giving the same rows, `Subject` round-tripping through JSON and being absent when null, and a subject alone leaving no gap. - **Host:** the host tests are in `ConversationHostChecksTests.cs`. They cover cause and subject written on the escalation turn and neither on a turn on the person's words, a subject with no cause that ends with no act not being warned, and an escalation cause that does get the `ActNudged` warning.  I added no packages or project references.  The plan step is ticked and the report is sent. | 92829 | 54348ebe |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: ActSubject gives a key's tail for a Specialist's task   `DeskRoom.ActSubject` (src/Salon.Engine/DeskRoom.cs:327-330) takes the Specialist's matter as the third part of `specialist:<name>:<key>`. That is not the only shape a Desk is told a Specialist's matter under. A Specialist's task is told to the Desk as `Escalations.SpecialistKeys + Owner.TaskKey(task)` (DeskRoom.cs:510, OwnerNews.cs:867, SpecialistRoom.cs:491). `Owner.TaskKey` is `task:{TaskId}:{standing}:{attempts}` (Owner.cs:73), so the key is `specialist:task:SAL-TK-5:<standing>:<attempts>`. `Split(':', 3)` then gives `SAL-TK-5:<standing>:<attempts>` as the subject, which is no address. Only `GapDeskKey`, `specialist:<name>:gap:N`, has the shape the code assumes, and that one rightly gives null. Fix: tell the two shapes apart. For `specialist:task:…`, give the task id, the segment after `task`. For `specialist:<name>:gap:N`, give null. Add a first-tier test of `ActSubject` for each branch it has: escalated task, plan key, gate, Specialist task and Specialist gap. No test calls `ActSubject` now, which is how this got through. - follow-up: ActSubject picks from Told.Keys in hash order   `state.Told.Keys.FirstOrDefault(...)` on an ImmutableDictionary picks by hash order. Where several plan escalations or Specialist matters wait, the subject named is arbitrary. It is still one of them. `ActCause` only uses `Any`, so it never had this question. Ordering by the seq they were told at would name the oldest. | 80306 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The fold now records which turn each message and act came from, and `TurnStarted` carries an optional `Subject`. This attempt fixes the two things the review flagged in `DeskRoom.ActSubject`. The build passes. `DeskActSubjectTests` (6 tests), `ConversationHostChecksTests` and `ConversationTests` pass. I did not run the whole first tier.  **Fold (`src/Salon.Core/Conversation.cs`)** - `Line` gains `Turn`. - `ConversationState.TurnOf(seq)` gives the turn of each `Said`, `TaskProposed`, `ForkPut`, `DraftMade` and `PassedUp` appended while a turn is open. It is null otherwise. Older logs get turns from the same fold, through `OpenTurn`. - `PassedAt` maps a pass-up's key to a new `PassedAtEntry(Seq, At, Turn)`. - `RowOf(turn)` returns the last agent line of that turn, else null. - `TurnStarted.Subject` is not written when null. `OpenCause` is still fed by `Cause` alone, so a subject never sets `ActGap`.  **Host and rooms** - `ConversationHost.RunTurnAsync` takes `Func<string?>? subject`, asked only where the turn is not on the person's words. It is written on `TurnStarted`, and the nudge turn carries the same subject as the turn it follows up. - **`DeskRoom.ActSubject()`** follows `ActCause`'s order and is passed from `Program.cs` as `subject: room.ActSubject` beside `needsAct`. The review's fixes:   - A due escalation gives its task id.   - A waiting `plan:<addr>:…` key gives the plan address.   - A gate gives its task id.   - A Specialist's task is told as `specialist:task:<id>:<standing>:<attempts>`. It now gives the task id, where before it gave the key's tail.   - A Specialist's own `specialist:<name>:gap:N` matter gives null, as does nothing being due.   - Where several plan keys or Specialist matters wait, the oldest told is named, ordered by the line each was told at. That was the review's follow-up. - **`OwnerRoom`** passes the plan's own address and no cause. Its turns are salon telling the owner of that plan. - **`SpecialistRoom`** passes none. The subject would be asked before `first` takes the batch, so no matter is known then, and a batch can span several matters. A later step could name one if it moves that choice.  **Tests** - **Fold tests** in `ConversationTests.cs`:   - an act and a message of one turn share its number, and `RowOf` gives the last agent line;   - two acts of one turn give the same row;   - a turn with an act and no agent message gives a null `RowOf`;   - an act with no turn open has no turn;   - `PassedAt` records the pass-up's seq, time and turn;   - a log with no `Subject` folds and gives the same rows;   - `Subject` round-trips through JSON and is absent when null;   - a subject alone leaves no `ActGap`. - **Host tests** in `ConversationHostChecksTests.cs`:   - a turn with a cause and a subject writes both on `TurnStarted`;   - a turn on the person's words writes neither;   - a subject with no cause that ends with no act is not warned;   - an escalation cause that ends with no act still gets the `ActNudged` warning. - **New this attempt**, `tests/Salon.Engine.Tests/DeskActSubjectTests.cs`, one test for each branch of `ActSubject`: escalated task, plan key, oldest plan first, gate, Specialist task, and Specialist gap or nothing due.  The plan step was ticked in the earlier attempt. I added no packages or project references. I changed no file outside the plan's list, apart from the new test file, which `tests/**` covers. | 58947 | f285fc48 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Oldest-plan test may pass without the ordering   `DeskActSubjectTests.The_oldest_plan_told_is_the_one_named` tells only two plan keys. Hash order on `ImmutableDictionary` may happen to put SAL-PL-8 first, so the test could pass without `OrderBy`. More keys, or keys whose hash order is known to be the reverse of their told order, would make the test hold the ordering. | 70912 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,275 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,281 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 13, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `search_files` 4, 2 refused
- implement attempt 2: `read_file` 4, `search_files` 16, `test` 3, `build` 1
- review attempt 2: `read_file` 2, `search_files` 1, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `send_report` refused once: "The title of finding 1 is 61 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 2: passed with findings: "- follow-up: Oldest-plan test may pass without the ordering   `DeskActSubjectTests.The_oldest_plan_told_is_the_one_named` tells only two plan keys. Hash order on `ImmutableDictionary` may happen to put SAL-PL-8 first, so the test could pass without `OrderBy`. More keys, or keys whose hash order is known to be the reverse of their told order, would make the test hold the ordering."

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`
- `tests/Salon.Engine.Tests/DeskActSubjectTests.cs`
