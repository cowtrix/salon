---
task: 20261215-2344-reviewed
address: SAL-TK-453
workflow: reviewed
steps: SAL-PL-37c
stopped: reviewed
started: 2026-12-15T12:44:54Z
ended: 2026-12-15T13:02:12Z
branch: sal/tk-453
base: 0f0fc5a1fb0649a24f4a7199b40edcb161a9b784
tokens: 222374
by-model: claude-opus-5-5=40985, claude-sonnet-5-5=140404
budget: 0
---

# Task 20261215-2344-reviewed

## Task

> Build on step b (ForkPut and ConversationState.Forks already exist on this branch; read them first in src/Salon.Core/Desk.cs, Conversation.cs, src/Salon.Engine/DeskRoom.cs).
> - src/Salon.Core/Desk.cs: define event `ForkAnswered` (fork id, option letter and/or words, who answered); register it in Events.cs. ConversationState closes the matching Forks entry with it, as ProposalDecided closes a proposal.
> - src/Salon.Cli/MachineCommands.cs: take an answer to a fork as approve/decline of a proposal is taken. Accept a letter, words, or both. Refuse an answer to a fork that is closed or unknown, with a message saying why. Record the answer once.
> - The Desk's next turn is told each answer made since its last turn, in src/Salon.Core/Desk.cs where proposals' decisions are told; the turn after is not told again. An answer in words only is told as words. A fork does not wake the Desk.
> - src/Salon.Host/DeskFeed.cs: draw each Forks entry as a ChooseWidget in the Desk's Conversation using QuestionWidgets, open until answered (answered afterwards, showing the answer). The widget's answer calls the same MachineCommands path. Do not touch the column, the bar, or PlanChoiceList.
> Tests: an answer is recorded once; a second answer is refused and says why; the Desk's next turn is told the answer and the one after is not; a words-only answer is told as words; the feed shows the fork open, then answered. Run build and tests. Write only inside src/**, tests/**, docs/salon/design.md, docs/salon/manual/**, docs/salon/concepts/**.
>
> The step's line, as the user approved it: **A Desk's fork is answered and told.** A new event `ForkAnswered` (defined in `src/Salon.Core/Desk.cs`) closes a `Forks` entry in `ConversationState` with an option's letter, words, or both, and who answered. `src/Salon.Cli/MachineCommands.cs` takes the answer from the widget's move as it takes a proposal's approve and decline, and refuses an answer to a fork that is closed or unknown. The Desk's next turn is told each answer made since its last turn, in `src/Salon.Core/Desk.cs` where the proposals' decisions are told. `src/Salon.Host/DeskFeed.cs` draws an entry of `Forks` as a `ChooseWidget` in the Desk's Conversation, using `QuestionWidgets`, open until answered. Tests check that an answer is recorded once, that a second answer is refused and says why, that the Desk's next turn is told the answer and the one after is not, and that an answer in words only is told as words.
>
> This is step SAL-PL-37c of the plan in docs/salon/plans/SAL-PL-37-command-bar-chat-holds-what-agents-ask.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A Desk's fork can now be answered, and the Desk is told the answer on its next turn. The build passes, and the tests I added or touched pass, but I did not run the whole suite.  **What changed** - **Event:** `ForkAnswered` is defined in `src/Salon.Core/Desk.cs` with the fork id, option letter, words and who answered. It is registered in `Events.cs`. `ConversationState` closes the matching `Forks` entry with it. `Fork.Answer` is now a `ForkAnswered?` instead of a string. - **Command:** `MachineCommands.AnswerAsync` takes a fork's answer when the item id names a fork. It accepts a letter, words or both. It refuses these cases and writes nothing:   - A closed fork: "Fork X is already answered."   - An unknown option: "Fork X has no option c." This includes the widget's Withdraw.   - An answer with neither option nor words. - **Telling the Desk:** After recording, it adds a salon line built by `Desk.ForkAnswerLine`. The Desk gets it on its next turn and not on the turn after. A words-only answer reads "answered in words, taking none of the options: …". It does not wake the Desk, the same as a declined proposal. - **Feed:** `DeskFeed` draws each fork as a `ChooseWidget` through a new `QuestionWidgets.Of(Fork)`. It is open until answered, then shows the answer. Words given with a letter appear as a reply. - **Tests:**   - **Machine tests:** `DeskForkAnswerTests` covers recording once, the second answer refused with its reason, the bad-option and empty refusals, being told once, and words-only.   - **Feed test:** `A_fork_is_drawn_as_an_open_choice_until_it_is_answered_and_then_shows_the_answer` is in `DeskFeedTests`.  **To know** - `DeskForkAnswerTests` is marked process tier. `TestTierTests` counts anything built on `DeskWorld` and `MachineCommands` as starting a process, so I could not keep it in the first tier. I ran it with `everyTier`, together with `TestTierTests`, `RealUseTests`, `ConversationEventTests` and the feed test, and all pass. The feed test is first tier. - An unknown fork id gets the existing proposal refusal, "That is not a proposal that waits on you." I kept that wording because existing tests assert it. - I did not run the process tier more widely, and I did not check the page itself with `look`. - No docs mention forks, so I changed none. I added no packages or project references. - `SAL-PL-37c` is ticked. | 140404 | 21cb62fc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Fork-answer tests run only in the process tier   DeskForkAnswerTests in tests/Salon.Host.Tests/DeskTests.cs is marked Tier=process because TestTierTests counts DeskWorld/MachineCommands as starting a process. The fork path itself starts no process, so the class comment 'which a test of them starts' is not quite true for these tests. As a result, no task or landing check runs the four tests the step asked for. I ran them with everyTier, together with the feed test and TestTierTests, and all 11 passed. A follow-up could move the refusal and telling logic somewhere the first tier can reach. - note: Unknown fork id gets the proposal refusal   MachineCommands.AnswerAsync answers an item id that names neither a fork nor an open proposal with 'That is not a proposal that waits on you.' An unknown id cannot be told apart from a stale proposal, so this is defensible, but the wording does not mention forks. No test covers the unknown-fork case. The step's listed tests did not ask for one. - follow-up: Manual does not describe forks   No document under docs/salon/manual or concepts describes a Desk's fork, its answer, or how the Desk is told of it. server.md describes ProposalDecided but not ForkPut or ForkAnswered. A line belongs there, perhaps when SAL-PL-37 lands. - unverified: Fork widget not seen on the page   No mock scene holds a fork, and the author did not use look. DeskFeedTests checks the widget's state, options, chosen letter, who chose and the reply. I checked by reading that ConversationView sends the widget's take and say moves to MachineCommands.AnswerAsync with the item id, and that Withdraw is not offered there, since CanWithdraw is not set. | 81970 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `56D428D1E571B8BA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,740 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 4, `plan_step` 1
- review attempt 1: `test` 1

## Friction

- waited: 8 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Fork-answer tests run only in the process tier   DeskForkAnswerTests in tests/Salon.Host.Tests/DeskTests.cs is marked Tier=process because TestTierTests counts DeskWorld/MachineCommands as starting a process. The fork path itself starts no process, so the class comment 'which a test of them starts' is not quite true for these tests. As a result, no task or landing check runs the four tests the step asked for. I ran them with everyTier, together with the feed test and TestTierTests, and all 11 passed. A follow-up could move the refusal and telling logic somewhere the first tier can reach. - note: Unknown fork id gets the proposal refusal   MachineCommands.AnswerAsync answers an item id that names neither a fork nor an open proposal with 'That is not a proposal that waits on you.' An unknown id cannot be told apart from a stale proposal, so this is defensible, but the wording does not mention forks. No test covers the unknown-fork case. The step's listed tests did not ask for one. - follow-up: Manual does not describe forks   No document under docs/salon/manual or concepts describes a Desk's fork, its answer, or how the Desk is told of it. server.md describes ProposalDecided but not ForkPut or ForkAnswered. A line belongs there, perhaps when SAL-PL-37 lands. - unverified: Fork widget not seen on the page   No mock scene holds a fork, and the author did not use look. DeskFeedTests checks the widget's state, options, chosen letter, who chose and the reply. I checked by reading that ConversationView sends the widget's take and say moves to MachineCommands.AnswerAsync with the item id, and that Withdraw is not offered there, since CanWithdraw is not set."

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.UI/QuestionWidgets.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
