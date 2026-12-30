---
task: 20261230-2054-reviewed
address: SAL-TK-1160
workflow: reviewed
steps: SAL-PL-108e
stopped: reviewed
started: 2026-12-30T09:54:27Z
ended: 2026-12-30T10:32:28Z
branch: sal/tk-1160
base: 43122542b9c683ebebf9d8780c0ab4a9ad064483
tokens: 336492
by-model: claude-opus-5-6=99739, claude-sonnet-5-6=137014
budget: 0
---

# Task 20261230-2054-reviewed

## Task

> ## Where to start
>
> - `src/Salon.Engine/SpecialistRoom.cs`, `TakeTurnAsync`: gives the turn on everything that waits. The batch is taken, told and recorded in `first`, which `ConversationHost.RunTurnAsync` calls after it was handed `Settings`.
> - `src/Salon.Engine/ConversationHost.cs`: `ConversationSettings` holds `RenewFrom` and `SaidAndDecided`. `TurnAsync` gives up the old session by `RenewFrom` and builds the message with `SaidAndDecided`, both from the conversation as it reads it at that moment (`told`).
> - `src/Salon.Engine/DeskRoom.cs`, where `Settings` is made: how the Desk sets both, with the reason for 40,000.
> - `src/Salon.Core/SpecialistInbox.cs`: `SpecialistBatch.Reasons`; a reason is a sample's where its `Matches` have `Sample`.
> - `src/Salon.Engine/SpecialistTurns.cs`: `Say` words a batch, and `BatchKey` is the key under which its line is in `Told`.
>
> ## The point to get right
>
> Whether a turn is sample-only is not known when `TakeTurnAsync` calls `RunTurnAsync`. `first` rescans, so a commit or a task's end can still join the batch, and the person can say something in between. A choice made before the call could drop the session of a turn that also answers the person.
>
> ## Settled
>
> - Decide from what the turn is really told, after `first` has run and from the conversation that `TurnAsync` reads. `ConversationSettings` holds fixed values today, so this needs a small addition to `ConversationHost.cs`. That file is not in the step's `Files:` item but is inside the plan's territory: change it, keep the change small, and name it in your summary. SAL-PL-109a is changing the same file in another plan, so leave the lines around yours as they are.
> - The Desk, a plan's owner and every other caller of `ConversationSettings` behave as before.
> - A turn is sample-only where every reason of its batch is a sample and the only pending line is the one that told that batch. Anything else keeps the session: a word or an answer of the person's, a matter passed to the Specialist, news of a fork, a reason that earns no turn and only goes along, and the line "Your last turn did not end well" that `first` may add.
> - A sample whose turn failed or was cut off is told by the same line at the next try, so that try is judged by the same rule.
> - `SpecialistRoom.Settings` itself gets neither value, and `SpecialistRoom.RunTurnAsync` stays as it is. The row for a Specialist in `RenewedSessionTests` keeps passing unchanged.
>
> ## Documents
>
> - `docs/salon/manual/server.md`, "A Specialist's turns": which turn may begin a new session, when, and what the new session is told.
> - Two passages under "The Desk" in the same file become false. The bullet "A session grows with each turn" ends by saying that a Specialist's session is not renewed. The bullet after it ends by saying that a Specialist is not told what the person said and decided. Correct both, and point to "A Specialist's turns" instead of describing the rule twice.
>
> ## Tests
>
> - They go in `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`, and take the turn through `TakeTurnAsync`.
> - From `RenewedSessionTests.cs`, copy the `FakeProvider` whose replies give `SessionTokens` and `KeptFor`, the check of `provider.Turns[i].First` and `SessionId`, and the check of `SessionLost` with `ForAge`.
> - From `SpecialistEventsTests.cs`, copy the definition with `samples` (`Sampling`), a landing (`Land`) and `HandTime` with `From`. `TestEngine.SpecialistRoom` takes the time and the random source. Give the same time to `TestEngine.Conversations`. `TakeTurnAsync` draws a due sample itself.
> - The first turn after an activation tells of `activated`, so it is not sample-only. Take it first: it also starts the time from which a draw looks.
> - The person's decision: put a fork, answer it with `SpecialistRoom.Answer`, and have a turn answer that. Then expect it under "What the person said and decided" in the new session's message. A word of the person's in a short talk also stands under "What was said before", so it would not catch `SaidAndDecided` missing.
> - The turn that also answers the person: have the person's message wait beside a drawn sample, with the old session large and no longer kept, and expect the old session to go on. Add a case where another reason, such as a watched commit, joins the batch.
> - One case of a message said only after `TakeTurnAsync` has begun and before the turn starts, if the test can reach that moment simply, such as through the time or the provider it is given. Leave it out otherwise, and say so in your summary.
>
> The step's line, as the user approved it: **New session for a sample-only turn.** Where all that a Specialist's turn is to answer is a sample, with no word of the person's and no other reason or matter waiting, `SpecialistRoom` gives the turn with `RenewFrom` of 40,000 tokens and with `SaidAndDecided`, so that `ConversationHost` begins a new session where the old one is that large and no longer kept. Every other turn keeps its session as before. The step updates "A Specialist's turns" in `docs/salon/manual/server.md`. Tests copy `tests/Salon.Engine.Tests/RenewedSessionTests.cs` and are to catch: a sample turn after a long break reading the old session again; the person's decisions missing from the new session; and a turn that also answers a message of the person's losing its session.
>
> This is step SAL-PL-108e of the plan in docs/salon/plans/SAL-PL-108-sampling-of-landed-work.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I built SAL-PL-108e and ticked it. A Specialist's turn that answers only a sample now starts a new session when the old one holds 40,000 tokens or more and the provider no longer keeps it. The new session is told what the person said and decided. Every other turn keeps its session.  **Changes** - `src/Salon.Engine/SpecialistRoom.cs`: `TakeTurnAsync` passes `RenewFrom` of 40,000 and `SaidAndDecided`. They apply only where every reason in the batch is a sample and that batch's line is the only pending line. - `src/Salon.Engine/ConversationHost.cs`: this file isn't in the step's `Files:` item. It gets one new setting, `RenewsWhere`, asked in `TurnAsync` about what the turn is really told. This was needed because a message or another reason can still arrive after `TakeTurnAsync` has asked for the turn. Callers that leave it unset, including the Desk and plan owners, behave as before. SAL-PL-109a is changing the same file; I only added lines. - `docs/salon/manual/server.md`: "A Specialist's turns" describes the rule, and the two false statements under "The Desk" now point to it. - `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`: the new tests cover:   - a sample alone, including the person's decision showing up in the new session   - a message waiting beside the sample   - a message said after the turn was asked for, timed through the host's clock   - a watched commit joining the batch   - a failed sample turn tried again  **One limit of the rule:** it looks only at what is new in this turn. A matter the Specialist was told of in an earlier turn and hasn't acted on doesn't keep the session, although the step's line says "no other reason or matter waiting". I followed the rule as the task settled it.  **Checks:** the build passed, and the selected first-tier tests passed (167, none failed). I didn't run the process tier, since nothing that starts git, salon or a server changed. I also didn't undo the change to confirm the new tests fail without it. | 137014 | 2542238c |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: SAL-CN-12 still says a Specialist is never given the part   docs/salon/concepts/SAL-CN-12-plan-owner.md, line 42-43, ends its passage on "What the person said and decided" with: "A resumed or compressed session is not given the part, and neither is a Specialist's." That is false from this change on: a session that begins on a Specialist's sample-only turn is given it. The file lies outside what the author could write, and the author's summary does not name it. It should say: "A resumed or compressed session is not given the part. A Specialist's is given it only where the session begins on a turn for a sample alone." | 199478 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8425C62CCAB4854F`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 12,869 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 11, `build` 2, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 15, `search_files` 10, `test` 1, 2 refused

## Friction

- waited: 26 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 1: passed with findings: "- follow-up: SAL-CN-12 still says a Specialist is never given the part   docs/salon/concepts/SAL-CN-12-plan-owner.md, line 42-43, ends its passage on "What the person said and decided" with: "A resumed or compressed session is not given the part, and neither is a Specialist's." That is false from this change on: a session that begins on a Specialist's sample-only turn is given it. The file lies outside what the author could write, and the author's summary does not name it. It should say: "A resumed or compressed session is not given the part. A Specialist's is given it only where the session begins on a turn for a sample alone.""

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `tests/Salon.Engine.Tests/SpecialistRoomTests.cs`
