---
task: 20261231-1754-reviewed
address: SAL-TK-1217
workflow: reviewed
stopped: gate
started: 2026-12-31T06:54:18Z
ended: 2026-12-31T07:12:14Z
branch: sal/tk-1217
base: a49bd204788746ac1db0fa904e6272090adc8da7
tokens: 227882
by-model: claude-opus-5-6=65273, claude-sonnet-5-6=97336
budget: 0
---

# Task 20261231-1754-reviewed

## Task

> A hand-over whose turn was cut off can be recorded twice, so the agent's conversation shows a second failed hand-over that nobody asked for. This was found by reading the code and has not been run. Reproduce it in a test first; if it does not happen, change nothing and say so.
>
> How it comes about, in `ConversationState.Handed` in `src/Salon.Core/Conversation.cs`:
> 1. A person asks for a hand-over (`HandoverAsked`), a turn takes the request, and the agent writes its note (`HandedOver` sets `HandingOver`).
> 2. The process dies before `TurnFinished` is logged.
> 3. Salon closes the request with `HandoverUnmade`, or a `TurnRefused` or `SessionLost` does. `Unmade` adds a record and clears `HandoverRequest`, but leaves `HandingOver`.
> 4. The later `TurnFinished` for the cut-off turn finds no request but a written note, and adds a second `HandoverRecord` with `Asked` false and `Ended` false.
>
> Wanted: one request leaves one record, with the first reason. A hand-over that an agent makes unasked is still recorded when its turn ends. A log already holding this order of events also reads as one record, so mend the fold and not only the writers. Keep the note reaching the next session wherever it does today.
>
> Tests go beside those in `tests/Salon.Engine.Tests/HandoverTests.cs`, such as `A_held_back_Specialist_closes_a_request_no_turn_has_with_its_reason`, or in `tests/Salon.Core.Tests/ConversationTests.cs` where the fold alone is enough. Catch the second record for each way a request can be closed after the note was written, and catch an unasked hand-over that is no longer recorded.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The double record does happen, and it is now fixed: one request leaves one record, with the first reason.  **Reproduced first.** A new test in `HandoverTests.cs`, `A_request_closed_after_its_cut_off_turn_wrote_the_note_leaves_one_record`, failed in all three cases before the fix. Each gave two records, the second unasked with "The turn was cut off before it finished." The cases were a held-back Specialist, a refusal and a lost session.  **One correction to step 3 of the task:** a `TurnRefused` alone cannot close the request here, because the fold ignores it while the cut-off turn is still open. It only happens through `Refuse`, which also writes `HandoverUnmade`; the refusal case covers that.  **Fix.** The change is only to the fold, in `src/Salon.Core/Conversation.cs`, so logs already written also read as one record. When a request is closed, the note written by the turn that took it is marked as already recorded, and that turn's end adds nothing. The note itself is kept, so it reaches the next session wherever it did before.  **Unasked hand-overs** are still recorded. That includes one cut off just before a person asks for another, which correctly gives two records. I added two tests in `ConversationTests.cs`: one for this case, and one for the note still reaching the next session.  **Checks.** The hand-over, conversation and matching Host and UI tests I selected pass. I left the rest of the suite to the `check` step. The manual needs no change. | 97336 | 59190975 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 130546 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `2335C7A7A982841B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,224 tests passed

## Tool calls

- implement attempt 1: `search_files` 9, `read_file` 10, `test` 3
- review attempt 1: `read_file` 10, `search_files` 6, `test` 1

## Friction

None the log has.

## Files reported changed

- `src/Salon.Core/Conversation.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Engine.Tests/HandoverTests.cs`
