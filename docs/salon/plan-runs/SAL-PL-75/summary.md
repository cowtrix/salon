---
plan: SAL-PL-75
outcome: finished
approved: 2026-12-23T12:35:33Z
ended: 2026-12-24T00:37:59Z
branch: sal/pl-75
into: main
base: 07c033adf28655e4da46c9a27e1979849e99b587
tokens: 823455
budget: 1455060
---

# Plan SAL-PL-75

Finished: its last gate, d, landed in main.

## Steps

- **a** **Conversation fold counts a turn's acts.** In `src/Salon.Core/Conversation.cs`: `TurnStarted` gains an optional `Cause` (null where none, and in older logs; written only where set). The cause words are defined once in a static class beside it, `ActCauses` (`Escalation`, `Gate`, `Specialist`, `Nudge`). The step adds new events `ActNudged` (the turn warned, and the number of the follow-up turn) and `NoActionNeeded` (the turn and the line), both registered in `src/Salon.Core/Events.cs` with their discriminators. The step defines the static class `WaysToAct` beside `ConversationState`, with the one test `WaysToAct.Offers(event)`, true for a `TaskProposed`, a `ForkPut`, a `DraftMade` and a `PassedUp` with a `Suggestion`; no other code lists these kinds for this purpose. `ConversationState.Apply` counts, while a turn is open, each event for which `WaysToAct.Offers` is true, and a `NoActionNeeded` of that turn. At a `TurnFinished` that succeeded, was not aborted and did not hit a limit, the fold sets `ActGap` (the turn and its cause) where the turn's cause is `Escalation`, `Gate` or `Specialist`, the count of ways to act is zero, no `NoActionNeeded` came and no `ActNudged` names the turn; `ActNudged` clears it. The fold keeps a list `ActOutcomes` with one entry for each warned turn and its outcome (`Offered`, `Confirmed` with the line, or `Unanswered`), settled when the follow-up turn finishes: `Offered` where it left a way to act, `Confirmed` where it left a `NoActionNeeded`, otherwise `Unanswered`. A turn whose cause is `Nudge` never sets `ActGap`. The step adds tests in the first tier, in `tests/Salon.Core.Tests/`, beside the tests of `ConversationState.Fold`, built from events: a succeeded escalation turn with no way to act sets `ActGap`; the same turn with a proposal, a fork, a draft or a suggestion on a pass-up does not; a pass-up with no suggestion does not; a report does not; a turn on the person's words (no cause) does not; a failed, aborted or limited turn does not; a turn that wrote `NoActionNeeded` does not; the follow-up cannot set it again; and each of the three outcomes is settled. A log line of `TurnStarted` without `Cause` reads as before.
  Size: large. SAL-TK-791 (176,183 weighted tokens): merged.
- **b** **Desk follow-up turn, `no_action_needed`.** `src/Salon.Core/Desk.cs` defines the tool name `Desk.NoActionNeeded` (`no_action_needed`) and lists it in `Desk.Tools`; `src/Salon.Tools.Mcp/McpToolServer.cs` declares it for the Desk with one parameter, `why`. In `src/Salon.Engine/DeskRoom.cs`, `DeskRoom.ActCause()` gives the cause of the turn about to be given (the words of `ActCauses`, or null), by the rules under "The author's choices", and `DeskTools` serves `no_action_needed`: refused where no turn is open or `why` is empty or longer than `Escalations.LineLimit`, otherwise it records `NoActionNeeded` through `host.Record`. In `src/Salon.Engine/ConversationHost.cs`, `RunTurnAsync` takes an optional `needsAct` (a `Func<string?>`), asked beside `wakes` and before `first`, and `TurnAsync` writes its answer on `TurnStarted.Cause`. After a `TurnAsync` that succeeded, where the fold gives `ActGap`, the host appends `ActNudged`, says the warning as salon (a template of `src/Salon.Core/Texts/` with exactly the words recorded under "Decided", Question 234, and no list of the kinds of item) and gives one more turn with the cause `Nudge`. `ConversationHost.Record` and `RecordIf` refuse `ActNudged`, as they refuse the other events of a turn. `src/Salon.Cli/Program.cs` passes `needsAct: room.ActCause` in the Desk loop. `desk.md` gains a line on `no_action_needed`. The step updates `docs/salon/manual/server.md`, where the Desk's turns and tools are described, with the causes, what counts, the one follow-up and `no_action_needed`. It also updates the paragraph of `docs/salon/concepts/SAL-CN-3-escalation.md` that says what the Desk's turn on an escalation does (about lines 93 to 95): a turn that ends in words now gets the warning and one more turn before the matter is passed to the user. The step adds tests in the first tier, copying `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`, with the fake provider scripted and the simulated repository: an escalation turn that ends in words gets a second turn in the same call, whose message carries the warning; where that turn proposes a task the outcome is `Offered` and no third turn runs; where it calls `no_action_needed` the outcome is `Confirmed` with the line and no third turn runs; where it says words only the outcome is `Unanswered` and no third turn runs; an escalation turn that already put a fork, or called `no_action_needed`, gets no second turn; a turn on the person's words gets none; a failed turn gets none; a refused `no_action_needed` (empty line, no turn open) leaves the gap and the follow-up runs; a rerun after `ActNudged` was written does not warn again. A test of `DeskRoom.ActCause` over a simulated repository covers each cause and the person's word.
  Size: large. SAL-TK-793 (240,827 weighted tokens): merged.
- **c** **Desk reply shows how its warning ended.** In `src/Salon.UI/IWorldFeed.cs`, `WorldMessage` gains an optional `ActOutcome` (the outcome, and the Desk's line for `Confirmed`); `src/Salon.Host/DeskFeed.cs` fills it from `ConversationState.ActOutcomes` on the Desk's reply that was warned. `src/Salon.UI/World/ConversationView.razor` draws it on that reply in the command bar, beside the evidence buttons of a reply, as a tip with the labels recorded under "Decided" (Question 234), "No action needed" with the Desk's line behind it and "No action offered", and nothing for `Offered`, because the way to act is in the conversation. The rule kept is "A conversation with an agent takes place in the command bar" of `docs/salon/styles/layout.md`; no sentence stands on the view and nothing is drawn in the right-hand column. The step adds a line to `layout.md` and to `docs/salon/manual/page.md` that says where the mark is. It adds a case to the scene `escalation-chat` of `src/Salon.Mock/Scenes.cs` and `look`s at the path `/plane?at=demo%2F%40desk` of that scene at the width of 1280 and of 640 pixels, and says in the last message what was seen. The step adds tests in `tests/Salon.UI.Tests/` and `tests/Salon.Host.Tests/`, copying a test of the evidence buttons: a reply whose warning ended `Confirmed` shows the Desk's line, one that ended `Unanswered` shows the other tip, one with no warning shows none, and a page that only reads shows the same.
  Size: unmarked. SAL-TK-794 (179,527 weighted tokens): merged.
- **d** **Desk turns end with an act or a reason.** The Desk is warned once where an escalation, a gate or a Specialist starts a turn that ends in words, and the person sees how it ended.
  Landed 2026-12-24T00:37:59Z.

## Landings

- 2026-12-24T00:37:53Z gate d: approved by cowtrix.
- 2026-12-24T00:37:59Z gate d: landed.

## Carried after a task's merge

- 2026-12-24T00:12:18Z checks of task 20261224-1014-reviewed's merge at 1570db8408dc. No check was run there. Carried: 'build' passed at 9ee826aad3bb in task 20261224-1014-reviewed's check step (3 paths changed since); 'test' passed at 9ee826aad3bb in task 20261224-1014-reviewed's check step (3 paths changed since).
- 2026-12-24T00:27:39Z checks of task 20261224-1116-reviewed's merge at 3b8eb126c0f9. No check was run there. Carried: 'build' passed at 4a1c1630e99a in task 20261224-1116-reviewed's check step (2 paths changed since); 'test' passed at 4a1c1630e99a in task 20261224-1116-reviewed's check step (2 paths changed since).

## Changes

- 2026-12-23T23:14:56Z change 1 proposed: Step SAL-PL-75a must register ActNudged and NoActionNeeded in src/Salon.Core/Events.cs, which the approved territory left out.
  - Territory: docs/salon/concepts/SAL-CN-3-escalation.md, src/Salon.Core/Conversation.cs, src/Salon.Core/Desk.cs, src/Salon.Core/Events.cs, src/Salon.Core/Texts/**, src/Salon.Engine/ConversationHost.cs, src/Salon.Engine/DeskRoom.cs, src/Salon.Cli/Program.cs, src/Salon.Tools.Mcp/McpToolServer.cs, src/Salon.Host/DeskFeed.cs, src/Salon.UI/IWorldFeed.cs, src/Salon.UI/World/**, src/Salon.UI/wwwroot/**, src/Salon.Mock/**, tests/**, docs/salon/manual/server.md, docs/salon/manual/page.md, docs/salon/styles/layout.md, which was: docs/salon/concepts/SAL-CN-3-escalation.md, src/Salon.Core/Conversation.cs, src/Salon.Core/Desk.cs, src/Salon.Core/Texts/**, src/Salon.Engine/ConversationHost.cs, src/Salon.Engine/DeskRoom.cs, src/Salon.Cli/Program.cs, src/Salon.Tools.Mcp/McpToolServer.cs, src/Salon.Host/DeskFeed.cs, src/Salon.UI/IWorldFeed.cs, src/Salon.UI/World/**, src/Salon.UI/wwwroot/**, src/Salon.Mock/**, tests/**, docs/salon/manual/server.md, docs/salon/manual/page.md, docs/salon/styles/layout.md
- 2026-12-24T00:02:58Z change 1: approved by cowtrix.

## Escalations

- Task `SAL-TK-791` (Conversation fold counts acts): escalated. It stopped at step `implement`, which gave as its reason: "Cannot be done as asked: The task needs `ActNudged` and `NoActionNeeded` registered in `src/Salon.Core/Events.cs` with `[JsonDerivedType(..., 'actNudged')]` and `'noActionNeeded'`. I may not write that file. The plan's territory does not list it, and my edit was refused. Without the registration, s…" It changed no files. It used 48572 weighted tokens. Its agent said the work cannot be done as asked. You may write its brief again: give `retry_task` the new brief as `note`, at most 8000 characters, and the task runs again with it.
  It went as far as the user.
  The plan's owner passed it up, saying: "The task can't register ActNudged and NoActionNeeded in src/Salon.Core/Events.cs because that file isn't in the territory yet. Change 1 adds it and still waits on your approval. A retry before then would be refused the same way. Once change 1 is approved, retry the task; it then has the new territory."
  The Desk passed it up, saying: "The task stopped because Events.cs, where its two new events must be registered, was left out of SAL-PL-75's territory. Change 1 to SAL-PL-75 adds only that file, and it's sound. Since SAL-PL-74 landed, a retried task takes up its plan's current territory, so approve change 1 and then retry. No new note is needed. The cause lies outside this plan: planners keep leaving out the file a new event or record needs (Conversation.cs for SAL-PL-68, now Events.cs)."

## Budget

823,455 of 1,455,060 weighted tokens used: 596,537 by its tasks, 226,918 by its owner's turns.
- Approved with 1,455,060 weighted tokens by cowtrix.

## Friction

By task, as each task's log shows it:

- SAL-TK-791: refused 2, waited 1, stopped 1, review finding 1.
- SAL-TK-793: refused 3, review finding 1.
- SAL-TK-794: refused 2, review finding 1.
