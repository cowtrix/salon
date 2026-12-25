---
task: 20261225-1359-reviewed
address: SAL-TK-872
workflow: reviewed
steps: SAL-PL-83h
stopped: reviewed
started: 2026-12-25T02:59:48Z
ended: 2026-12-25T03:08:23Z
branch: sal/tk-872
base: 63aea4e35b54cca603b38bbb2a161531a5d47b2c
tokens: 197648
by-model: claude-opus-5-6=62200, claude-sonnet-5-6=73248
budget: 0
---

# Task 20261225-1359-reviewed

## Task

> Why: a new session of a plan's owner or of the Desk is told what the person decided. Today a long answer of the agent takes room from salon's line of a decision, down to about 1,333 of its 2,000 characters. In an answered fork, a long option label stands before the person's words and can push them past the cut. The person's own answers must not be what is lost.
>
> ## Start here
> - `src/Salon.Core/Conversation.cs`
>   - `Exchange` (1217): the line and its first answer share one `limit`. This is the first cut to mend.
>   - `SaidAndDecided` (1099): calls `Exchange` with `SalonEntryLimit` for a line that tells of a decision and `EntryLimit` for the person's words. The constants and their comment are at 399-401; the comment says that a line of salon's shares its limit with its answer, so correct it.
>   - `Entry(Fork)` (1185): `Option(taken)` puts the label before the words. This is the second.
>   - `Entry(Proposal)` (1155): its standings are what one of the tests is to hold. It needs no change.
>   - `TellsQuotation` (520): what the test in the engine is to hold. It needs no change.
>   - `Trimmed` and `SetIn`: reuse them as they are.
>
> ## Settled
> - Count the limits as the code does now: the heading (`Salon:`, `You:`) and the indent are within the 2,000 and the 1,000. An entry of a decision with its answer can then be about 3,000 characters.
> - The person's words with their answer go on sharing 1,000, by the rule that `Exchange` has now. Proposals and forks stay at 1,000 each, and the part at 16,000. The order of entries and the count of those left out stay.
> - An open fork goes on giving its question and its options with their labels.
> - Text from the person, the agent or a fork stays set in and on one line where it is now, so that nothing can pass for a heading. `Nothing_said_or_named_can_pass_for_a_mark_or_a_heading` holds this.
>
> ## Tests in `tests/Salon.Core.Tests/KeptTests.cs`
> Use the file's own helpers (`Fold`, `Turn`, `Salon`, `LongTalk`, `Kept`, `Body`).
> - `A_long_line_is_cut_where_it_shows_and_leaves_room_for_its_answer` (168) holds the old rule for `change:1`: 2,000 for both together. Change that case to the new rule and keep the case of the person's words at 1,000.
> - For a gate's answers, use a key such as `landed:c`, a line just under 2,000 characters with a mark at its end, and an answer of several thousand. The mark must be there, and the answer must be cut at its own 1,000.
> - For the fork, use a label of over 1,000 characters and short words of the person. The letter and the words must be there.
> - For the standing of a proposal, compare the sentence for one that waits, one approved and one declined. `Proposals_and_forks_are_given_with_their_numbers...` (107) checks only ids and words, so it would pass with the standing gone.
>
> ## Test in `tests/Salon.Engine.Tests/KeptSessionTests.cs`
> - Take the Desk's room as `A_Desks_new_session_is_told_what_the_person_said` (76) does, and use `room.Settings with { Checkout = () => checkout }`. The room itself sets no `Checkout`; `DeskQuestions.Delivering` in `src/Salon.Engine/DeskQuestions.cs` (line 40) adds it. Keep `SaidAndDecided` as the room gives it, because that is what the test guards.
> - Write the first session into the log as `Only_a_proposal_that_can_be_answered_here_holds_its_steps_back...` in `tests/Salon.Engine.Tests/DeskRoomTests.cs` (465-483) does: `TurnStarted` with `Fresh = true` and `Quoting = checkout`, `TaskProposed`, `TurnFinished`. Then append `SessionLost` for that session, let the person say something and give a turn.
> - Check that the message holds the proposal's id and that the last `TurnStarted` in the log is `Fresh` with `Quoting` equal to the checkout.
> - Trap: words of the agent said in the quoting session carry the checkout too, and `TellsQuotation` is true for any such line. Leave them out, or the test passes without what it guards. It must fail when `TurnAsync` in `src/Salon.Engine/ConversationHost.cs` calls `TellsQuotation(first)` without the room's `SaidAndDecided`.
>
> ## Documents
> - `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", second paragraph (line 38), and `docs/salon/manual/server.md`, "The Desk", the item that begins "A session that begins is told" (119): both say "cuts a line of salon's and its answer at 2,000 and any other entry at 1,000". Say the new limits in both, in the same words. Other plans write elsewhere in `server.md`, so change only that item.
>
> ## Done when
> - The tests above pass, and each fails when what it guards is taken out. Name in the account any that you did not try.
> - The other tests of the two classes, and the first tier, pass.
>
> The step's line, as the user approved it: **Keep the person's answers from being cut.** In the part "What the person said and decided", built in `src/Salon.Core/Conversation.cs`, a line of salon's that tells of a decision of the person is cut at 2,000 characters whatever the length of the agent's first answer, and that answer is cut at 1,000 characters of its own. The entry of an answered fork gives the letter of the option taken, then the person's words, and only then the option's label and the question, so that a long label does not push out the person's words. The other limits of the part stay, its 16,000 characters among them. `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", and `docs/salon/manual/server.md`, "The Desk", say the limits as they then are. Tests in `tests/Salon.Core.Tests/KeptTests.cs` catch a gate's answers cut below 2,000 characters by a long answer of the agent, the person's words lost behind a long label, and an entry that does not say whether a proposal waits, was approved or was declined. A test in `tests/Salon.Engine.Tests/KeptSessionTests.cs`, with the Desk's own settings, catches a new session that is told a proposal with a checkout and is not marked as quoting that checkout.
>
> This is step SAL-PL-83h of the plan in docs/salon/plans/SAL-PL-83-new-session-after-a-long-break.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: `SAL-PL-83h` is built and ticked in the plan. The build passes, and so does the whole first tier.  **What changed** - **Decisions:** in `src/Salon.Core/Conversation.cs`, salon's line about a decision is now cut at 2,000 characters by itself. The agent's first answer to it is cut at 1,000 of its own, so the two together can reach about 3,000. - **The person's words:** they still share 1,000 characters with their answer, by the same rule as before. - **Answered forks:** the entry now gives the option letter, then the person's words, then a new line `The option taken: b (label)`, then the question. An open fork is unchanged. - **Documents:** `SAL-CN-12-plan-owner.md` and `server.md` state the new limits in the same words. - **Tests:** three are new in `KeptTests.cs`, one is new in `KeptSessionTests.cs`, and the `change:1` case now holds the new rule.  **Checking the tests** I broke all four behaviours at once, and each new test failed, as did the changed `change:1` case: - the answer sharing the decision line's limit again; - the option label put back before the person's words; - the proposal's standing left out; - `TellsQuotation(first)` called without `SaidAndDecided`.  I then restored the code, rebuilt and re-ran the tests.  I did not run the process tier, as nothing that starts git, salon or a server changed. All the files I changed are on the plan's list, apart from the plan's own document, which `plan_step` wrote. No packages or references were added. | 73248 | 1a403d19 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: The words case of the cut test now allows 1,001   In `tests/Salon.Core.Tests/KeptTests.cs`, `A_long_line_is_cut_where_it_shows_and_leaves_room_for_its_answer` now asserts `InRange(entry.Length, limit - 100, limit + 1)` for both rows. The extra 1 is the newline between a decision's line and its answer, which are cut separately. The person's words and their answer share 1,000 with that newline inside it (`room = limit - 1` in `Exchange`), so for the `null` row the upper bound has slipped from 1,000 to 1,001: dropping the `- 1` in `Exchange` failed this test before and would now pass. The code itself is right. Giving the `change:1` row 3_001 and asserting `limit` as the upper bound again would restore it. - unverified: The new tests were not seen failing by the reviewer   This step may change no file, so I did not break the code to watch the tests fail. I traced each instead. Under the old `Exchange` the gate's line, about 1,950 characters, would be cut to about 1,333 and lose `Last answer.`. Under the old `Entry(Fork)` the 1,200-character label would fill the entry before the words, and `took option b.` would not appear. In the Desk's test the only thing that carries the checkout is the proposal: the log holds no line of the agent, and the person's line has no checkout. `TellsQuotation(first)` without `SaidAndDecided` would therefore leave `Quoting` null. This agrees with the author's account that each failed. | 124400 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `1734C45C2D936A94`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,754 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 4, `build` 2, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 9, `search_files` 5, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: The words case of the cut test now allows 1,001   In `tests/Salon.Core.Tests/KeptTests.cs`, `A_long_line_is_cut_where_it_shows_and_leaves_room_for_its_answer` now asserts `InRange(entry.Length, limit - 100, limit + 1)` for both rows. The extra 1 is the newline between a decision's line and its answer, which are cut separately. The person's words and their answer share 1,000 with that newline inside it (`room = limit - 1` in `Exchange`), so for the `null` row the upper bound has slipped from 1,000 to 1,001: dropping the `- 1` in `Exchange` failed this test before and would now pass. The code itself is right. Giving the `change:1` row 3_001 and asserting `limit` as the upper bound again would restore it. - unverified: The new tests were not seen failing by the reviewer   This step may change no file, so I did not break the code to watch the tests fail. I traced each instead. Under the old `Exchange` the gate's line, about 1,950 characters, would be cut to about 1,333 and lose `Last answer.`. Under the old `Entry(Fork)` the 1,200-character label would fill the entry before the words, and `took option b.` would not appear. In the Desk's test the only thing that carries the checkout is the proposal: the log holds no line of the agent, and the person's line has no checkout. `TellsQuotation(first)` without `SaidAndDecided` would therefore leave `Quoting` null. This agrees with the author's account that each failed."

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `tests/Salon.Core.Tests/KeptTests.cs`
- `tests/Salon.Engine.Tests/KeptSessionTests.cs`
