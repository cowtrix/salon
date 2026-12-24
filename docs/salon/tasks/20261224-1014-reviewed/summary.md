---
task: 20261224-1014-reviewed
address: SAL-TK-791
workflow: reviewed
steps: SAL-PL-75a
stopped: reviewed
started: 2026-12-23T23:14:49Z
ended: 2026-12-24T00:12:11Z
branch: sal/tk-791
base: ae03a3694f9b4f4d13c33d0e3b9f4f73dc1fe525
tokens: 176183
by-model: claude-opus-5-5=34859, claude-sonnet-5-5=106465
budget: 0
---

# Task 20261224-1014-reviewed

## Task

> Wanted: the conversation fold notices a Desk turn that salon gave on its own word (an escalation, a gate, a Specialist) and that ended well with no way for the person to act, and records how a warned turn ended. This step is the Core model only: no engine, Desk tool, text template or UI (later steps SAL-PL-75b and SAL-PL-75c do those).
>
> Starting files:
> - `src/Salon.Core/Conversation.cs`
>   - `TurnStarted` (about line 38): add `string? Cause`, with `[JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]` like `Quoting`, so an older log line without it reads as before and a line without a cause is written as before. Put a static class `ActCauses` beside it with the constants `Escalation`, `Gate`, `Specialist`, `Nudge` (short lowercase words, e.g. "escalation", "gate", "specialist", "nudge"). Those words are defined nowhere else.
>   - Add the events `ActNudged` (`Turn`, the turn warned; `FollowUp`, the number of the follow-up turn) and `NoActionNeeded` (`Turn`, `Line`), with doc comments in the style of the file.
>   - `ConversationState.Apply` (about line 523) and its `TurnStarted` / `TurnFinished` arms (about lines 543 to 616). Note that `TaskProposed`, `ForkPut` and `DraftMade` (defined in `src/Salon.Core/Desk.cs`) and `PassedUp` (about line 224 of Conversation.cs) carry no turn number: count them by whether a turn is open (`OpenTurn` not null) when they arrive. `NoActionNeeded` counts where its `Turn` is the open turn. Reset the counts at `TurnStarted` and keep the open turn's cause there.
>   - Add a static class `WaysToAct` beside `ConversationState`, with one method `Offers(TaskEvent e)`: true for `TaskProposed`, `ForkPut`, `DraftMade`, and `PassedUp` with a non-null `Suggestion`; false for everything else (a `PassedUp` with no suggestion, a `MessageReported`, anything else). The fold calls this and lists no kind itself; no other code lists these kinds for this purpose.
>   - State: `ActGap` (null, or the turn and its cause), set at a `TurnFinished` of the open turn that is `Succeeded` and neither `Aborted` nor `AtLimit` (the same test as the block at about line 696), where the cause is `Escalation`, `Gate` or `Specialist`, the count of ways to act is zero, no `NoActionNeeded` of the turn came and no `ActNudged` names the turn. `ActNudged` clears it (and records the turn so it can never be set again for that turn). A turn whose cause is `Nudge` never sets it. Also clear `ActGap` when a new turn starts that is not the follow-up? Not required: keep it simple, but it must not survive an `ActNudged` and must not be set by a later turn without a cause.
>   - `ActOutcomes`: an immutable list, one entry per `ActNudged`, with the turn warned, the follow-up turn and an outcome (an enum `Offered`, `Confirmed`, `Unanswered`, plus the line for `Confirmed`), settled when the follow-up turn's `TurnFinished` comes: `Offered` where that turn left a way to act, `Confirmed` where it left a `NoActionNeeded` (if it left both, `Offered`), otherwise `Unanswered` (a failed, aborted or limited follow-up is `Unanswered` too). Before the follow-up finishes the entry is unsettled (e.g. a null outcome). Initialize new collections in `ConversationState.Initial` like the other lists.
> - `src/Salon.Core/Events.cs`: register `ActNudged` and `NoActionNeeded` with `[JsonDerivedType(..., "actNudged")]` and `"noActionNeeded"`, beside `TurnStarted` (line 77) and `MessageReported` (line 114).
> - `tests/Salon.Core.Tests/ConversationTests.cs`: copy the `Events` member data and `Each_conversation_event_is_one_line_with_its_discriminator_and_comes_back_whole` (about line 40) by adding the two new events and a `TurnStarted` with a `Cause` to that data. Write the fold tests in `ConversationFoldTests` (from about line 62), using its helpers `Fold`, `Begin`, `End`, `Agent`, `Salon`, `Reported`, `Draft`; add a `Begin` overload or parameter for the cause.
>
> Tests to add, built from events: a succeeded escalation turn that only says words sets `ActGap` with the turn and cause (also for `Gate` and `Specialist`); the same turn with a `TaskProposed`, a `ForkPut`, a `DraftMade`, or a `PassedUp` with a suggestion does not; a `PassedUp` with no suggestion does; a `MessageReported` alone does; a turn with no cause does not; a failed, an aborted and an at-limit escalation turn do not; a turn that wrote `NoActionNeeded` does not; `ActNudged` clears it and a `Nudge` follow-up that says words cannot set it again; each of `Offered`, `Confirmed` (with the line) and `Unanswered` is settled at the follow-up's end; a JSON line of `TurnStarted` without `cause` parses with `Cause` null and a `TurnStarted` with no cause serializes with no `cause` property. A unit test of `WaysToAct.Offers` over each kind is welcome.
>
> Settled: names `Cause`, `ActCauses`, `ActNudged`, `NoActionNeeded`, `WaysToAct.Offers`, `ActGap`, `ActOutcomes`, and outcomes `Offered`/`Confirmed`/`Unanswered`. Do not touch `Desk.Tools`, `DeskRoom`, `ConversationHost` or texts. Done when `dotnet build` passes and the first tier (the Core tests) passes with the new tests; run no server, git or provider.
>
> The step's line, as the user approved it: **Conversation fold counts a turn's acts.** In `src/Salon.Core/Conversation.cs`: `TurnStarted` gains an optional `Cause` (null where none, and in older logs; written only where set). The cause words are defined once in a static class beside it, `ActCauses` (`Escalation`, `Gate`, `Specialist`, `Nudge`). The step adds new events `ActNudged` (the turn warned, and the number of the follow-up turn) and `NoActionNeeded` (the turn and the line), both registered in `src/Salon.Core/Events.cs` with their discriminators. The step defines the static class `WaysToAct` beside `ConversationState`, with the one test `WaysToAct.Offers(event)`, true for a `TaskProposed`, a `ForkPut`, a `DraftMade` and a `PassedUp` with a `Suggestion`; no other code lists these kinds for this purpose. `ConversationState.Apply` counts, while a turn is open, each event for which `WaysToAct.Offers` is true, and a `NoActionNeeded` of that turn. At a `TurnFinished` that succeeded, was not aborted and did not hit a limit, the fold sets `ActGap` (the turn and its cause) where the turn's cause is `Escalation`, `Gate` or `Specialist`, the count of ways to act is zero, no `NoActionNeeded` came and no `ActNudged` names the turn; `ActNudged` clears it. The fold keeps a list `ActOutcomes` with one entry for each warned turn and its outcome (`Offered`, `Confirmed` with the line, or `Unanswered`), settled when the follow-up turn finishes: `Offered` where it left a way to act, `Confirmed` where it left a `NoActionNeeded`, otherwise `Unanswered`. A turn whose cause is `Nudge` never sets `ActGap`. The step adds tests in the first tier, in `tests/Salon.Core.Tests/`, beside the tests of `ConversationState.Fold`, built from events: a succeeded escalation turn with no way to act sets `ActGap`; the same turn with a proposal, a fork, a draft or a suggestion on a pass-up does not; a pass-up with no suggestion does not; a report does not; a turn on the person's words (no cause) does not; a failed, aborted or limited turn does not; a turn that wrote `NoActionNeeded` does not; the follow-up cannot set it again; and each of the three outcomes is settled. A log line of `TurnStarted` without `Cause` reads as before.
>
> This is step SAL-PL-75a of the plan in docs/salon/plans/SAL-PL-75-desk-turns-end-with-an-act.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-74c: Should merge, give-up and other non-continue actions also take up the plan's current territory, as built?
>   Answer: Option a (cowtrix, 2026-12-23): "Keep as built: every action on a task uses the current territory". Leads to: After you narrow a plan's territory, a task merged later is held to the narrower territory, the same as a retry
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | failed: The task needs `ActNudged` and `NoActionNeeded` registered in `src/Salon.Core/Events.cs` with `[JsonDerivedType(..., "actNudged")]` and `"noActionNeeded"`. I may not write that file. The plan's territory does not list it, and my edit was refused. Without the registration, serializing either event throws, so the round-trip tests the task asks for cannot pass. To proceed, add `src/Salon.Core/Events.cs` to the territory of SAL-PL-75, or register the two events there some other way, then rerun this step. | 48572 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Core model for SAL-PL-75a is in. The `ConversationEventTests` and `ConversationFoldTests` selection passed (65 tests). I did not run the full first tier or a build on its own.  - **Events:** `TurnStarted` has an optional `Cause`, which is not written when null. `ActCauses` holds the four words. `ActNudged` and `NoActionNeeded` are new, and both are registered in `Events.cs` as `actNudged` and `noActionNeeded`. - **`WaysToAct.Offers`:** this is the only place that lists `TaskProposed`, `ForkPut`, `DraftMade` and `PassedUp` with a suggestion. - **Fold:** while a turn is open it counts those events and records any `NoActionNeeded` of that turn. At the end of a turn that succeeded and was neither aborted nor at its limit, it sets `ActGap` when all of these hold:   - the cause is escalation, gate or specialist;   - no way to act was counted;   - no `NoActionNeeded` came;   - the turn was not already warned. - **`ActNudged`:** it clears `ActGap` and adds an unsettled entry to `ActOutcomes`. The follow-up's end settles that entry as `Offered`, `Confirmed` (with the line) or `Unanswered`. A follow-up that failed, was aborted or hit its limit is `Unanswered`. - **Tests:** the new events and a `TurnStarted` with a cause are in the round-trip data. A line without a cause reads as before, and a `TurnStarted` with no cause is written without one. Each case from the brief has a fold test, and one test covers `WaysToAct.Offers`.  I left `ActGap` alone when a later, unrelated turn starts, as the brief allowed. A later turn without a cause cannot set it, and an `ActNudged` clears it. I ticked `SAL-PL-75a` in the plan. I added no packages or references. | 57893 | 9ee826aa |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: At-limit case of the gap test repeats the failed case   In `A_turn_that_failed_was_aborted_or_hit_the_limit_leaves_no_gap` (tests/Salon.Core.Tests/ConversationTests.cs), the at-limit row uses `End(1, ok: false) with { AtLimit = true }`. It would pass even if the fold ignored `AtLimit`, because `Succeeded` is already false. This matches what the host writes: `ConversationHost.cs:421` sets `AtLimit` only on a turn that did not succeed. So the row adds nothing, but it is no fault. | 69718 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `637FD942B5E592EA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,210 tests passed

## Tool calls

- implement attempt 1: `search_files` 4, `read_file` 6, 1 refused
- implement attempt 2: `search_files` 3, `read_file` 6, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 1, `search_files` 1, `test` 1

## Escalations

- implement: Cannot be done as asked: The task needs `ActNudged` and `NoActionNeeded` registered in `src/Salon.Core/Events.cs` with `[JsonDerivedType(..., "actNudged")]` and `"noActionNeeded"`. I may not write that file. The plan's territory does not list it, and my edit was refused. Without the registration, serializing either event throws, so the round-trip tests the task asks for cannot pass. To proceed, add `src/Salon.Core/Events.cs` to the territory of SAL-PL-75, or register the two events there some other way, then rerun this step.

## What the human did

- after implement escalated, had implement run again: src/Salon.Core/Events.cs is now in the plan's territory (change 1, approved). Register the two events there as the step says.

## Friction

- refused: implement attempt 1: `edit_file` refused once: "This path is outside where the step may write, or protected."
- stopped: implement attempt 1: escalated: "Cannot be done as asked: The task needs `ActNudged` and `NoActionNeeded` registered in `src/Salon.Core/Events.cs` with `[JsonDerivedType(..., "actNudged")]` and `"noActionNeeded"`. I may not write that file. The plan's territory does not list it, and my edit was refused. Without the registration, serializing either event throws, so the round-trip tests the task asks for cannot pass. To proceed, add `src/Salon.Core/Events.cs` to the territory of SAL-PL-75, or register the two events there some other way, then rerun this step."
- waited: implement attempt 1: the escalation stood 50 min until it was acted on
- refused: implement attempt 2: `edit_file` refused once: "Give text that occurs exactly once in this file."
- review finding: review attempt 1: passed with findings: "- follow-up: At-limit case of the gap test repeats the failed case   In `A_turn_that_failed_was_aborted_or_hit_the_limit_leaves_no_gap` (tests/Salon.Core.Tests/ConversationTests.cs), the at-limit row uses `End(1, ok: false) with { AtLimit = true }`. It would pass even if the fold ignored `AtLimit`, because `Succeeded` is already false. This matches what the host writes: `ConversationHost.cs:421` sets `AtLimit` only on a turn that did not succeed. So the row adds nothing, but it is no fault."

## Files reported changed

- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Events.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
