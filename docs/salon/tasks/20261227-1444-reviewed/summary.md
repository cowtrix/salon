---
task: 20261227-1444-reviewed
address: SAL-TK-1012
workflow: reviewed
steps: SAL-PL-93g
stopped: reviewed
started: 2026-12-27T03:44:14Z
ended: 2026-12-27T04:00:06Z
branch: sal/tk-1012
base: 41c75cff0c830679693d734c792709c1c4acbcb0
tokens: 153881
by-model: claude-opus-5-6=46340, claude-sonnet-5-6=61201
budget: 0
---

# Task 20261227-1444-reviewed

## Task

> Start here; this is a start, not a limit on where to look:
> - `src/Salon.Core/Conversation.cs`, the fold of `ConversationState`:
>   - `ForkWithdrawn` and `ProposalWithdrawn` mark the item withdrawn and leave `OpenActs` as it was. This is the fault.
>   - `DraftWithdrawn`, just above them, takes off `ActsTakenBack(...)`. That is the pattern: it counts only what `TurnOf(seq)` places in the open turn, and is 0 where no turn is open.
>   - `WaysToAct.Offers` says which events add to `OpenActs`. It stays as it is.
>   - Where a turn finishes, `OpenActs` decides `ActGap`, and also whether the follow-up to a warned turn ends as `Offered`. Both read the same count, so the correction holds for both.
> - `src/Salon.Core/Desk.cs`, to read: `Withdrawable` and `Open` say when a withdrawal takes effect. One that has no effect, such as a second withdrawal of the same item, must take nothing off.
>
> Settled: a choice and a proposal each count as one act. Drafts replace each other by target and act, which is why their count is longer; choices and proposals need no such rule. The warning itself, in `ConversationHost`, needs no change: it follows `ActGap`.
>
> Tests: in `tests/Salon.Core.Tests/ConversationTests.cs`, copy `A_turn_that_withdrew_every_draft_it_made_leaves_a_gap`. It uses the file's helpers `Fold`, `Caused` and `End`, and `Acts` holds ready events that are ways to act. For the earlier turn's choice, put it in turn 1, then in turn 2 offer one act and withdraw the choice of turn 1: turn 2 must leave no gap.
>
> The step's line, as the user approved it: **A withdrawn choice is no way to act.** In a Desk's turn that an escalation, a gate or a Specialist gave, a choice or a proposal that the Desk puts and withdraws in that same turn no longer counts as a way for the person to act. Where the turn leaves no other, salon warns the Desk as it does where the turn offered nothing. A withdrawal of one put in an earlier turn takes nothing off the count. Withdrawn drafts are counted this way already. Tests catch: a turn whose only choice, or only proposal, was withdrawn in it and that leaves no gap; a withdrawal of an earlier turn's choice that hides an act the turn did offer.
>
> This is step SAL-PL-93g of the plan in docs/salon/plans/SAL-PL-93-settled-questions-and-recorded-waits.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The change is built, tested and ticked in the plan, so I'm writing up the result.  **Done (SAL-PL-93g):** a choice or proposal that the Desk puts and then withdraws in the same turn no longer counts as a way for the person to act.  - **Fix:** in `src/Salon.Core/Conversation.cs`, `ForkWithdrawn` and `ProposalWithdrawn` now take one off the open turn's count, but only if that turn made the item. A withdrawal of an earlier turn's item takes nothing off, and neither does one that has no effect, such as a second withdrawal. The warning and the follow-up's `Offered` result both read this count, so both are corrected. - **Tests:** I added tests in `tests/Salon.Core.Tests/ConversationTests.cs` for a turn whose only proposal or only choice was withdrawn, and for withdrawing an earlier turn's choice. - **One file outside the plan's list:** I added a clause to `docs/salon/manual/server.md`, because it says what counts as a way to act. It covers drafts too, which already behaved this way.  The build passed. `ConversationFoldTests`, which holds the new tests, passed (60 of 60), as did the other related tests I selected. I didn't run the whole first tier, which the workflow's `check` step does, or the process tier, since nothing here starts git, salon or a server. Nothing is left undone. | 61201 | 9074f774 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 92680 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6AC869F870C4D1CC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,827 tests passed

## Tool calls

- implement attempt 1: `search_files` 8, `read_file` 8, `build` 1, `test` 3, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 5, `search_files` 4, `test` 1, 2 refused

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."
- refused: review attempt 1: `read_file` refused 2 times: "whole does not go with line and lines. Choose part (optionally whole), line with lines, or after or offset with count."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
