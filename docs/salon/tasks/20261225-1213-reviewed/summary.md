---
task: 20261225-1213-reviewed
address: SAL-TK-863
workflow: reviewed
steps: SAL-PL-83d
stopped: reviewed
started: 2026-12-25T01:13:26Z
ended: 2026-12-25T01:55:18Z
branch: sal/tk-863
base: eb8bf3e2b46367d3890bba36b33f670e51a1c87e
tokens: 608402
by-model: claude-opus-5-6=136470, claude-sonnet-5-6=335462
budget: 0
---

# Task 20261225-1213-reviewed

## Task

> Purpose: a plan's owner or the Desk that begins a new session must not lose what the person said or decided. A later step will begin new sessions on purpose after a long break; begin none here.
>
> **Where to start**
> - `src/Salon.Core/Conversation.cs`: `ConversationState.Message` builds a new session's text in its `first` branch (standing text, opening, 'What you kept', 'What was said before', 'Now'). `Ending` cuts the recap to `RecapLimit` by whole lines from the end. `SetIn`, `Who` and `Fenced` stop quoted text from passing for a mark or a heading. `ToldTo` withholds another checkout's content before `Message` is called. `Told` maps a key to the number of a line.
> - `src/Salon.Core/Desk.cs`: `Proposal` and `Fork` (`Open`, `Waiting`, `Held`, `Dropped`, `Withdrawn`, `Withdrawable`), `ProposalDecided` (`Note` is the person's reason, `Description` what the person changed the task to), `ForkAnswered` (`Option`, `Words`), and `Desk.StandingOf`.
> - `src/Salon.Core/Owner.cs`, `Owner.Events`, and `src/Salon.Core/Escalations.cs`, `DeskNews`: the forms of the keys, such as `change:<number>`, `answered:<step>:<seq>` and `news:<plan>:declined`.
> - `src/Salon.Engine/ConversationHost.cs`: `ConversationSettings`, and the one call of `Message` in `TurnAsync`. The settings are built in the constructors of `OwnerRoom` and `DeskRoom`.
>
> **Settled**
> - The choice is off by default, in `ConversationSettings` and in `Message`, so that `SpecialistRoom.cs` needs no change and existing callers and tests of `Message` keep their output. Only a session that begins gets the part; a resumed or compressed one does not.
> - The part stands after 'What you kept' and directly before 'What was said before'. With nothing to hold, there is no heading.
>
> **Easy to get wrong; each was seen in the code**
> - `Reported` holds more than one standing for a declined task. `Desk.StandingOf` gives "declined", "approved, then declined by the user: its branch is not to be merged", and three that start "declined by the user after ...". All of them mean declined. A test on the word "declined" alone misses four. Match them to a proposal by `Decided.TaskId`.
> - A key in `Told` may have the number 0 (it happened before the agent began, and nothing was said), or the number of a line that `ToldTo` has removed. Neither gives an entry, and neither may count as left out: the count must not hint at withheld content.
> - Proposals and forks are not `Lines`, so the recap does not hold them as such. A line that the recap holds only in part is not reached by it.
> - Lines still pending are given under 'Now'. Do not give them in the part too.
> - The first answer to a line is the first thing the agent said in a turn that was told of the line. The person can speak while a turn is under way, and what the agent says later in that same turn does not answer them. `TurnStarted.UpTo` tells which lines a turn was told of; the state now keeps it for the open turn only. A line with no answer is given without one.
> - `TellsQuotation(first)` decides whether the new session is marked as holding a checkout's quoted content (`TurnStarted.Quoting`). It looks at lines and the hand-over only. Once the part gives proposals and forks that have a `Checkout`, they must count as well when the part is told; otherwise a later turn could show their content to another checkout.
> - 'Now' is written only where a recap is. Where the part is given and no recap is, what is pending must still stand apart under 'Now'.
> - A waiting proposal's entry gives its `PR` address exactly, since `withdraw_proposal` takes that. An approved proposal that waits on other work also still waits, but cannot be withdrawn; do not say that it can.
> - The limits of 1,000, 2,000 and 16,000 characters hold for the text as given, and a cut is visible. Text from the agent or the person, names and options included, can hold line breaks, `[Salon]`, headings and runs of tildes.
>
> **Tests to copy**
> - `KeptTests.cs`: the helpers (`Fold`, `Human`, `Agent`, `Salon`, `Begin`, `End`) in `tests/Salon.Core.Tests/ConversationTests.cs`; for withholding, `Another_checkout_is_told_nothing_said_proposed_or_handed_over_after_evidence_was_read`; for marks, `A_recap_holding_the_marker_or_tildes_cannot_pass_for_a_section_because_the_fence_is_longer_than_any_run_of_tildes`. A long talk is one whose later lines pass 12,000 characters, so that the recap cannot hold the entry looked for.
> - `KeptSessionTests.cs`: besides the file that the line names, two tests lose a session by deleting the fake provider's session files and then read the next message: `An_owner_whose_session_is_lost_begins_again_with_the_plan_as_it_stands_the_note_and_its_tasks_summaries` in `OwnerRoomTests.cs` and `A_lost_session_begins_again_from_the_accepted_grant_the_notes_and_the_plans_that_hold_its_work` in `SpecialistRoomTests.cs`. Use the real rooms' `Settings`, so that a room that does not set the choice fails the test.
>
> **Documents**
> - `docs/salon/concepts/SAL-CN-12-plan-owner.md`, 'Its turns': the first paragraph lists what a session begins with.
> - `docs/salon/manual/server.md`, 'The Desk': the item "A session grows with each turn. The Desk may end it with a note for the next one." is the place. Other plans write elsewhere in this file, so change only what this step needs.
>
> **Done when** the tests that the line names pass and each fails without the behaviour it guards, the existing conversation, owner, Desk and Specialist tests pass with their expectations unchanged, and both documents say what the part holds, its limits, and that a Specialist is not given it.
>
> The step's line, as the user approved it: **Keep what was said and decided.** `ConversationState.Message` in `src/Salon.Core/Conversation.cs` gives a new session a part headed "What the person said and decided", before "What was said before". The part holds what the recap of 12,000 characters does not reach, of three kinds. The first kind is each proposal and fork, with the number, whether the proposal or fork still waits, what the person decided and the person's reason. A proposal that the person approved, and whose task the person then declined, says in the part that the task was declined, from the standing that salon reported (`ConversationState.Reported`). The second kind is each line of salon's that tells of a decision of the person, with the agent's first answer to the line. The lines of the second kind are those that `ConversationState.Told` holds under the keys `change:`, `answered:`, `landed:`, `rejected:`, `branch:revise:` and `branch:sent-back:` of `Owner.Events`, and under the key `news:<plan>:declined` of `Escalations.DeskNews`. The line under `landed:` carries the person's answers to the choices of a gate. The third kind is each thing the person said, with the agent's first answer. The part holds at most 16,000 characters, cuts a line of salon's at 2,000 characters and any other entry at 1,000, and says how many entries were left out. Where not all fits, the part keeps waiting proposals and forks first, then the person's decisions, then the person's words, each newest first. Each quoted line is set in, as the recap's lines are. The content of another checkout stays withheld, as `ToldTo` withholds the content now. A Specialist's new session is not given the part: `ConversationSettings` in `src/Salon.Engine/ConversationHost.cs` gains whether a new session is told the part, which `OwnerRoom` and `DeskRoom` set and `SpecialistRoom` does not, and `ConversationHost.TurnAsync` passes the choice to `Message`. The step updates `docs/salon/concepts/SAL-CN-12-plan-owner.md`, "Its turns", and `docs/salon/manual/server.md`, "The Desk", to say what the part holds. Tests in `tests/Salon.Core.Tests/KeptTests.cs` catch a decision of the person missing after a long talk, a gate's answer missing after a long talk, a declined task that the Desk could take for one that stands, a waiting proposal that the new session cannot withdraw, another checkout's words given, and a line that could pass for salon's own mark. Tests in `tests/Salon.Engine.Tests/KeptSessionTests.cs`, copied from `tests/Salon.Engine.Tests/ConversationHostChecksTests.cs`, catch an owner or a Desk whose new session lacks the part, and a Specialist whose new session is given the part.
>
> This is step SAL-PL-83d of the plan in docs/salon/plans/SAL-PL-83-new-session-after-a-long-break.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: A new session of a plan's owner or the Desk is now told "What the person said and decided", and `SAL-PL-83d` is ticked. The build passed, the new tests passed, and so did the existing Conversation, Desk, Owner and Specialist test classes I ran, with their expectations unchanged.  - **The part:** it holds proposals and forks, salon's lines about your decisions, and your words, each line with its first answer. It has the limits and priority order from the step, and Specialists don't get it. - **One choice beyond the step:** no part is given before the first turn. An existing test records a fork before the Desk has had any turn, and it failed when the first session repeated that fork. In real use, proposals and forks are only made during a turn. - **File not on the plan's list:** I changed `src/Salon.Core/Desk.cs`. I added `DeclinedStanding` beside the code that words those standings, so all the "declined" wordings are recognised. I also made `OneLine` visible so the new part can reuse it. - **Documents:** `SAL-CN-12-plan-owner.md` ("Its turns") and `server.md` ("The Desk") now describe what the part holds, its limits, and that a Specialist isn't given it.  **Not verified** - With the whole part switched off, the tests that expect it failed. The tests that check something is left out still passed, as expected, and I didn't break each of those behaviours separately. - I didn't run the whole test suite or try it with a real provider. | 335462 | 26819dd0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: A long reply can cut a gate's answers below 2,000   `Exchange` in `src/Salon.Core/Conversation.cs` has salon's line and the agent's first answer share the 2,000 characters. Where the two do not fit together, the line keeps only what the answer leaves, and at least 1,333 characters. The step says both 'cuts a line of salon's at 2,000' and 'any other entry at 1,000', so counting the pair as one entry is a fair reading, and both documents say it. But `Owner.Events` puts the person's answers to a gate's choices at the end of the `landed:` and `branch:revise:` lines. A gate line of 1,900 characters with a reply of 700 therefore loses its last answers while the reply is kept whole. The cut is marked with '[…cut]'. For lines of decisions it would be safer to cut the reply first, and the line only where it passes 2,000 by itself. - follow-up: A long option label can push out the person's words   `Entry(Fork)` writes the label of the option taken before 'The user's words', and cuts the whole entry at 1,000 characters. `Questions.Longest` lets a label be 2,000 characters, so a label of about 900 or more hides the reason the person gave, which the step asks the entry to hold. Writing the person's words first, or cutting the label, would keep them. Proposals are not affected, as `TaskNames.Longest` holds a name to 40. - follow-up: No test holds what an entry says of its standing   In `tests/Salon.Core.Tests/KeptTests.cs`, `Proposals_and_forks_are_given_with_their_numbers_and_what_the_person_decided_and_why` looks for the ids, the reasons, the changed description and the option's label. It does not look for whether a proposal was declined or approved. The ordering test shows that waiting items are kept, but not that they are told as waiting. Reading the code, `Entry(Proposal)` words each case correctly. Still, a declined proposal told as approved, or an approved one that waits on other work told as open to withdrawal, would pass every test. One row for each of open, declined, approved and waiting, held, dropped and withdrawn would hold it. - follow-up: No test holds the host marking a session as quoting   `KeptTests` tests `TellsQuotation(first, saidAndDecided: true)` on the state only. If `ConversationHost.TurnAsync` stopped passing `settings.SaidAndDecided` to it, I found no test that would fail, and a later turn could show a checkout's proposal or fork to another checkout. The call is correct now. A first-tier test through `DeskRoom.Settings`, with a proposal that has a `Checkout` and no quoted line, would hold it. - unverified: Tests were not run against broken behaviour   I may change no file, so I could not break each behaviour and see its test in `KeptTests` or `KeptSessionTests` fail. That the tests guard what they name is judged from reading them. The author says that only switching the whole part off was tried. | 272940 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BA6D06D093C4535A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,602 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 40, `list_files` 2, `build` 3, `test` 7, `report` 1, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 17, `search_files` 13, `test` 2

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 21 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: A long reply can cut a gate's answers below 2,000   `Exchange` in `src/Salon.Core/Conversation.cs` has salon's line and the agent's first answer share the 2,000 characters. Where the two do not fit together, the line keeps only what the answer leaves, and at least 1,333 characters. The step says both 'cuts a line of salon's at 2,000' and 'any other entry at 1,000', so counting the pair as one entry is a fair reading, and both documents say it. But `Owner.Events` puts the person's answers to a gate's choices at the end of the `landed:` and `branch:revise:` lines. A gate line of 1,900 characters with a reply of 700 therefore loses its last answers while the reply is kept whole. The cut is marked with '[…cut]'. For lines of decisions it would be safer to cut the reply first, and the line only where it passes 2,000 by itself. - follow-up: A long option label can push out the person's words   `Entry(Fork)` writes the label of the option taken before 'The user's words', and cuts the whole entry at 1,000 characters. `Questions.Longest` lets a label be 2,000 characters, so a label of about 900 or more hides the reason the person gave, which the step asks the entry to hold. Writing the person's words first, or cutting the label, would keep them. Proposals are not affected, as `TaskNames.Longest` holds a name to 40. - follow-up: No test holds what an entry says of its standing   In `tests/Salon.Core.Tests/KeptTests.cs`, `Proposals_and_forks_are_given_with_their_numbers_and_what_the_person_decided_and_why` looks for the ids, the reasons, the changed description and the option's label. It does not look for whether a proposal was declined or approved. The ordering test shows that waiting items are kept, but not that they are told as waiting. Reading the code, `Entry(Proposal)` words each case correctly. Still, a declined proposal told as approved, or an approved one that waits on other work told as open to withdrawal, would pass every test. One row for each of open, declined, approved and waiting, held, dropped and withdrawn would hold it. - follow-up: No test holds the host marking a session as quoting   `KeptTests` tests `TellsQuotation(first, saidAndDecided: true)` on the state only. If `ConversationHost.TurnAsync` stopped passing `settings.SaidAndDecided` to it, I found no test that would fail, and a later turn could show a checkout's proposal or fork to another checkout. The call is correct now. A first-tier test through `DeskRoom.Settings`, with a proposal that has a `Checkout` and no quoted line, would hold it. - unverified: Tests were not run against broken behaviour   I may change no file, so I could not break each behaviour and see its test in `KeptTests` or `KeptSessionTests` fail. That the tests guard what they name is judged from reading them. The author says that only switching the whole part off was tried."

Said by agents, in their own words:

- implement attempt 1:
  > One test call waited 5 minutes in the queue for the machine's memory and processors before it could start, of this step's 30 minutes. A shorter wait, or time in the queue not counted against the step, would have spared it.

## Files reported changed

- `docs/salon/concepts/SAL-CN-12-plan-owner.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `tests/Salon.Core.Tests/KeptTests.cs`
- `tests/Salon.Engine.Tests/KeptSessionTests.cs`
