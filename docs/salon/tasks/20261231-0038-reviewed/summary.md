---
task: 20261231-0038-reviewed
address: SAL-TK-1171
workflow: reviewed
steps: SAL-PL-109f
stopped: reviewed
started: 2026-12-30T13:38:28Z
ended: 2026-12-30T16:10:01Z
branch: sal/tk-1171
base: 2bd7ed0ed42f0c390ac2d3afeb555e00f2242c32
tokens: 574286
by-model: claude-opus-5-6=205020, claude-sonnet-5-6=164246
budget: 0
---

# Task 20261231-0038-reviewed

## Task

> All paths are from the repository's root. Line numbers are of the plan's branch as this was written.
>
> ## How a request lives
>
> `HandoverAsked` opens a request in the conversation's log. `HandedOver`, `HandoverUnmade { Why }` or a `TurnRefused` ends it: see `Handed` in `src/Salon.Core/Conversation.cs` (1033). There, `HandoverUnmade` closes any open request, and `TurnRefused` closes one only where the log has no open turn. The fold sees only the log. It cannot know whether a process holds the turn, so the mends belong in `src/Salon.Engine`, not in the fold.
>
> There are two locks. The lock of the log is what `ConversationHost.RecordIf` (`src/Salon.Engine/ConversationHost.cs`, 124) folds and records under. The lock of the turn is separate: `TaskLock.Driver(directory)` in `src/Salon.Engine/TaskLock.cs` is non-null while a live process holds it, this process included.
>
> Settled: "under way" is judged by `TaskLock.Driver`, not by `OpenTurn` alone. A turn whose process died leaves `OpenTurn` set, and must not hold a request open for ever.
>
> ## The faults to mend
>
> 1. **`SpecialistRoom.TakeTurnAsync`** (`src/Salon.Engine/SpecialistRoom.cs`, 249). It reads `before` with no lock, and where the turn is held back it records `HandoverUnmade` with a plain `host.Record` (267). So a second process that is held back closes the request a running turn has taken. Record through `RecordIf`, and only where the log still holds the same request (compare its `Seq` with the one in `before`) and no process holds the turn. Keep the exception for a pause, which leaves the request waiting.
>
> 2. **`ConversationHost.Refuse`** (100). It appends `TurnRefused` for a caller that never held the turn, with no check. The fold protects the request while a turn is open in the log, but there are two short times when a turn is held and none is open: before its `TurnStarted` is written, and between a first turn that brought no note and the turn that asks for it again (322). A refusal then closes the running turn's request. Make the check and the record together under the log's lock here too. `RecordIf` refuses `TurnRefused` as it stands. Two things must stay true: a refusal written by the turn's own holder (276) still closes the request, and a refusal with no turn under way still closes it. `OwnerNews` calls `Refuse` for launched turns that failed (`Refused` 737, `DeskRefused` 1097, `SpecialistRefused` 1116), so what those record when no turn runs must not change.
>
> 3. **`OwnerNews.Due`** (`src/Salon.Engine/OwnerNews.cs`, 290). `if (Live(plan) is not { } state) continue;` (298) passes over an ended plan, so its owner's request stays open for ever. This is the place to close it.
>    - `Live` (740) also gives null for a plan that is not approved or names no branch or document. That alone is no proof of an end. Use `Owner.Ended` (`src/Salon.Core/Owner.cs`, 622), which says declined or landed, and record its text as the reason.
>    - Close it through `RecordIf`, for the same request, and only where no process holds the turn. A turn running when the plan ends closes the request itself. A pause on the owner does not matter once the plan has ended.
>    - `Approved()` gives every plan that ever ran, and `Due` runs every round of the server. `CountedOverEndedPlans` in `tests/Salon.Host.Tests/OwnerNewsCountsTests.cs` (212) counts the plan folds, conversation reads and git calls of a quiet round over ended plans, and must hold as it is. So look at the conversation first, through `Heard` (90), which is cached by the log's length and write time, and go on to the plan only where a request waits.
>    - Make no folder for a plan whose owner has no conversation. `RecordIf` creates the directory, so call it only where a request waits.
>
> `src/Salon.Engine/HandoverMoves.cs` holds the asking (`Ask`, 16; `Held`, 33). Its reasons are shown to the user as they stand: keep the words. Change it only if a test you write shows a fault.
>
> ## The tests
>
> Copy the fixture of `tests/Salon.Engine.Tests/HandoverTests.cs` itself: `Start(role, replies)`, `Agent.Log`, `Agent.State`, `Agent.Left`, `Approve()`, `Clock`.
>
> - For a Specialist, the fixture's `Turn` calls `RunTurnAsync`, not `TakeTurnAsync`. The hold is in `TakeTurnAsync`, so call that on a room, as the test at 290 does.
> - **A held-back Specialist against a running turn**: use `Meddled.During`, which runs something in the middle of a turn, to call a second `TakeTurnAsync` that is held back. Assert that the request is open after it, and that the running turn's own end closes it, once. Do the same for `Refuse` in the times named under 2, as far as the fixture can reach them. Say in your account which it cannot.
> - **A cut-off turn**: with a turn left open in the log and no process, a held-back Specialist still closes the request.
> - **An owner's request at its plan's end**: end the plan, call `news.Due()`, and assert the reason, that the owner is not among those due, and that a second `Due()` records nothing more. `The_server_gives_a_turn_for_a_request_alone_…` (275) shows the news in this fixture.
> - **Another checkout's quotation**: the end is in `ConversationHost.TurnAsync` (387-396). `KeptSessionTests.cs` (87), in the same folder, shows the way: settings with `Checkout = () => …`, and a `TurnStarted` with `Quoting` set. Here `Quoting` names a different checkout from the settings'.
> - **Pause and refusal of a Specialist**: `new PauseFile(data).Pause(repository, node)` is used in `DeskRoomTests.cs` (79), in the same folder. After a pause the request still waits. After a refusal it is closed with the refusal's words.
> - **The refused asks**: `A_hand_over_asked_while_the_agent_answers_is_refused_and_not_recorded` (213) is the pattern. For each case assert the reason given and that the log is unchanged. A failed turn is what `SpecialistTurns.Stopped` (`src/Salon.Engine/SpecialistTurns.cs`, 15) reads: a pending line at or below `FailedUpTo`. For the cap, the fixture's Specialist has `"cap": 800`, and `Turn` in `SpecialistSpendingTests.cs` (78) shows how recorded usage spends it. The limit is shown by the test at 241.
>
> Each test of a mended fault must fail without its mend. Check that by undoing the mend, and say so in your account.
>
> ## Left to other steps
>
> The command and the window that ask for a hand-over (`src/Salon.Cli`, `src/Salon.UI`), and the line that shows a hand-over in the conversation, are other steps' work. One of them closes, in the command, the request it recorded itself when its turn could not be started. Leave that to it.
>
> ## Done when
>
> The three faults are mended, the tests above pass, and the existing tests of `Salon.Engine.Tests` and `OwnerNewsCountsTests` pass unchanged.
>
> The step's line, as the user approved it: **Close each hand-over request truly.** A request for a hand-over is closed once, and only by what truly ended it. A Specialist's turn that `SpecialistRoom.TakeTurnAsync` holds back closes a request only where no turn is under way. A request that a running turn has taken stays open until that turn ends, whatever a second process is refused meanwhile. The check and the record are made together, under the lock of the conversation's log. An owner's request that still waits when its plan ends is closed by salon with that reason, though the owner is given no further turn. Tests in `tests/Salon.Engine.Tests/HandoverTests.cs` catch a held-back Specialist that closes the request of a running turn, and an owner's request left open by an ended plan. The tests also cover the ends and refusals that SAL-PL-109a left without a test. A session that was told another checkout's quotation ends the request. A pause keeps a Specialist's request waiting, where a refusal closes it. Asking is refused, and records nothing, for a paused agent, an ended plan, a Specialist at its cap or with a failed turn, an agent at the usage limit, and a second request while one waits.
>
> This is step SAL-PL-109f of the plan in docs/salon/plans/SAL-PL-109-handover-command.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The three faults are mended and `SAL-PL-109f` is ticked. All 3997 first-tier tests in `Salon.Engine.Tests` pass, as do the 9 in `OwnerNewsCountsTests`.  **The mends** - **A held-back Specialist** (`SpecialistRoom.TakeTurnAsync`) now closes a request only through `RecordIf`: the same request, with no process holding the turn. A pause still keeps it waiting. - **A refused second process** (`ConversationHost.Refuse`) checks and records under the log's lock. It records nothing while a request waits and the turn is held with none open in the log. With no turn under way, and for the turn holder's own refusal, behaviour is unchanged. - **An ended plan** (`OwnerNews.Due`): salon now closes the owner's waiting request, with the text from `Owner.Ended` as the reason. It reads the conversation first and looks at the plan only if a request waits. To share the ending check, I split it out of `Live` into an `Ended` method.  In the second case the refusal's own words are not kept anywhere, because the process holding the turn is already answering.  **Tests** (`HandoverTests.cs`) - They cover the three faults, another checkout's quotation, pause and refusal, and each refused ask. - With all three mends undone together, exactly five tests failed: the held-back Specialist, both `Refuse` times, and both ways a plan can end. I then restored the mends and ran the suites again. - Both of the times named for `Refuse` could be reached, by calling it from the settings' `Checkout` callback: before the first turn opens, and before the turn that asks for the note again. - No new test covers the turn holder's own refusal. That code did not change.  **Files** - I also changed `docs/salon/concepts/SAL-CN-12-plan-owner.md`, which the step does not list. It now says salon closes a waiting request when the plan ends. - `HandoverMoves.cs` is listed but needed no change. | 103636 | 244eb4ce |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: Refuse leaves a request open after a turn that died   `ConversationHost.Refuse` (src/Salon.Engine/ConversationHost.cs, 104-116) looks at `TaskLock.Driver` only where the log has no open turn. Where the log has an open turn whose process died, it stamps `TurnRefused`, and the fold closes a request on `TurnRefused` only where `OpenTurn is null` (src/Salon.Core/Conversation.cs, 1067). So the request stays open although no process holds the turn.      The task settles this case: under way is judged by `TaskLock.Driver`, not by `OpenTurn` alone, and a turn whose process died must not hold a request open for ever. Under fault 2 it also says that a refusal with no turn under way closes the request. `TakeTurnAsync` and `CloseHandover` do this right; `Refuse` does not.      How it is met: a process dies in the middle of a turn while a request waits or is taken, and the turn the server launches next fails before `RunTurnAsync` closes the cut-off turn. Examples are a `salon.json` that cannot be read, a launch that fails, or a provider that cannot hold a conversation (`Unable()` is thrown before the lock is taken). From reading the code, not from a run:   - Owner: `PlanRunner.WakeAsync` keys what it asked by `(UpTo, OpenTurn, Limited)`. The refusal changes none of the three, so that server does not ask again. The request waits, and a new `/handover` is refused with "A hand-over is already asked for".   - Desk: `OwnerNews.Pass` gives a turn for as long as `HandoverRequest` is set, and its state counts `FailedTries`, which each refusal raises. So each round launches again, fails again and appends another `TurnRefused`, for as long as the cause lasts.      Mend: in `Refuse`, under the same hold of the log's lock, also close the request with the refusal's words where a request is open, the log has an open turn and `TaskLock.Driver` is null. Keep the `TurnRefused` that is recorded today, as `OwnerNews` depends on it. The fold stays as it is.      Test: `A_refusal_with_no_turn_under_way_closes_the_request_with_its_words` in HandoverTests.cs covers only a log with no open turn. Give it the second row that `A_held_back_Specialist_closes_a_request_no_turn_has_with_its_reason` has (`cutOff`), with a `TurnStarted` left in the log and no process. Assert that the request is closed with the refusal's words. That row fails on the code as it stands. - follow-up: A cut-off turn that wrote its note can be recorded twice   Where a process dies after `hand_over` was called and before `TurnFinished`, the log holds both `HandingOver` and the open request. If `HandoverUnmade` then closes the request (a held-back Specialist, or an ended plan), a later `TurnFinished` for the cut-off turn finds `taken` null and `written` true in `Handed` (src/Salon.Core/Conversation.cs, 1042-1064). It adds a second `HandoverRecord`, with `Asked` false and `Ended` false. The request is closed once, but the conversation would show a second, unasked hand-over that failed. The plain `Record` before this change did the same, and the fold is outside what the task asked to change. It matters once SAL-PL-109c draws a line for each record. | 253502 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The three faults are mended, and so is the case the review sent back. `SAL-PL-109f` is ticked. The hand-over tests, their related classes in `Salon.Engine.Tests` (87 tests) and `OwnerNewsCountsTests` (9) pass. I did not run the whole suite this attempt; the `check` step does.  **The mends** - **A held-back Specialist** (`SpecialistRoom.TakeTurnAsync`) closes a request only through `RecordIf`: the same request, with no process holding the turn. A pause still keeps it waiting. - **A refused second process** (`ConversationHost.Refuse`) checks and records under the log's lock. It records nothing while a request waits and the turn is held with none open in the log. The second process's words are then not kept anywhere. - **A refusal after a turn that died**, the review's finding: where the log has an open turn that no process holds, `Refuse` still records `TurnRefused`. It now also closes the request with the refusal's words. - **An ended plan** (`OwnerNews.Due`): salon closes the owner's waiting request, with the text from `Owner.Ended` as the reason. It looks at the plan only if a request waits. I split that ending check out of `Live` into an `Ended` method so both can use it.  **Tests** (`HandoverTests.cs`) - They cover the three faults, another checkout's quotation, pause and refusal, and each refused ask. - The refusal test now has a second row for a turn that died. With the new mend undone, only that row fails. - With the three first mends undone together (checked in the first attempt), exactly five tests failed: the held-back Specialist, both `Refuse` times and both ways a plan can end. - Both times named for `Refuse` could be reached, by calling it from the settings' `Checkout` callback: before the first turn opens, and before the turn that asks for the note again. - No new test covers the turn holder's own refusal, which behaves as before.  **Files** - I also changed `docs/salon/concepts/SAL-CN-12-plan-owner.md`, which the step does not list. It now says salon closes a waiting request when the plan ends. - `HandoverMoves.cs` is listed but needed no change.  **Left for later:** if a turn dies after writing its note and the request is then closed by salon, a later turn records that hand-over a second time, as unasked and failed. The new refusal mend is one more way to reach this. Mending it means changing how the log is read in `src/Salon.Core/Conversation.cs`, which this task did not ask for. It will show once `SAL-PL-109c` draws a line for each hand-over. | 60610 | c7766ba6 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: A cut-off turn that wrote its note is still recorded twice   This stands from the first review, where it was already a follow-up. It lies in the fold, which this task leaves alone.      Where a process dies after `hand_over` was called and before `TurnFinished`, the log holds both `HandingOver` and the open request. If salon then closes the request with `HandoverUnmade`, the later `TurnFinished` for the cut-off turn finds `taken` null and `written` true in `Handed` (src/Salon.Core/Conversation.cs, 1042-1064). It adds a second `HandoverRecord`, with `Asked` false and `Ended` false.      Three ways lead there: a held-back Specialist, an ended plan followed by a close of the cut-off turn, and now `ConversationHost.Refuse` after a turn that died (src/Salon.Engine/ConversationHost.cs, 117-120). The request itself is closed once. Read from the code, not run.      It matters once SAL-PL-109c draws a line for each record: the conversation would show a second hand-over that nobody asked for. Settle it in SAL-PL-109c or before it. | 156538 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,912 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 12,913 tests passed

## Tool calls

- implement attempt 1: `read_file` 28, `search_files` 28, `build` 5, `test` 9, `list_files` 1, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 7, `test` 1, 2 refused
- implement attempt 2: `read_file` 4, `search_files` 4, `test` 5
- review attempt 2: `read_file` 14, `search_files` 3, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 1 h 25 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: A cut-off turn that wrote its note is still recorded twice   This stands from the first review, where it was already a follow-up. It lies in the fold, which this task leaves alone.      Where a process dies after `hand_over` was called and before `TurnFinished`, the log holds both `HandingOver` and the open request. If salon then closes the request with `HandoverUnmade`, the later `TurnFinished` for the cut-off turn finds `taken` null and `written` true in `Handed` (src/Salon.Core/Conversation.cs, 1042-1064). It adds a second `HandoverRecord`, with `Asked` false and `Ended` false.      Three ways lead there: a held-back Specialist, an ended plan followed by a close of the cut-off turn, and now `ConversationHost.Refuse` after a turn that died (src/Salon.Engine/ConversationHost.cs, 117-120). The request itself is closed once. Read from the code, not run.      It matters once SAL-PL-109c draws a line for each record: the conversation would show a second hand-over that nobody asked for. Settle it in SAL-PL-109c or before it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Engine.Tests/HandoverTests.cs`
