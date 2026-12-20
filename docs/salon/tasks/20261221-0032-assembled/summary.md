---
task: 20261221-0032-assembled
address: SAL-TK-638
workflow: assembled
stopped: gate
started: 2026-12-20T13:32:11Z
ended: 2026-12-20T14:02:44Z
branch: sal/tk-638
base: 6e9702db3b3f10a5f79d03a44ad84281dd79087a
tokens: 762112
by-model: claude-opus-5-5=244398, claude-sonnet-5-5=273316
budget: 0
---

# Task 20261221-0032-assembled

## Task

> When the person answers a fork that the repository's Desk put with `choose`, give the Desk a turn, so that it acts on the answer without the person having to write a message as well.
>
> ## The friction
> On 2026-12-21 the person answered the Desk's fork SAL-PR-11 in words, and nothing happened until they also sent the Desk a message. In their words: "answering your question did not directly give you a turn." This replaces an earlier decision (Choice 94 of SAL-TK-440, in `docs/salon/plans/done/SAL-PL-37-command-bar-chat-holds-what-agents-ask.md`) that a fork's answer waits for the Desk's next turn. Leave that finished plan as it is.
>
> ## Where the code stands
> - `src/Salon.Cli/MachineCommands.cs`: `AnswerFork` (about line 477) records the answer with `ForkAnswers.Record(..., ConversationState.Salon)` and starts no turn. A Specialist's answer, in the same file (about lines 450 to 474), is recorded as `ConversationState.Human` and then given a turn with `GiveSpecialistTurnAsync`.
> - `src/Salon.Engine/ForkAnswers.cs`: `Record` says that salon's line waits for the agent's next turn, and that the person's gives it one.
> - `src/Salon.Core/Desk.cs`, about line 99, says that the Desk is not woken by an answer.
> - Find how a message the person writes to the Desk starts its turn, and use that same path.
>
> ## What is wanted
> - An answer by option, by words or by both gives the Desk one turn, which is told the answer.
> - The answer is recorded first, and stands whatever becomes of the turn. Where the Desk cannot take a turn now, because it is paused, at a limit or has a failed turn waiting, the person is told that the answer is kept and why no turn was taken, as is done for a Specialist.
> - An answer given during a turn of the Desk is not lost and starts no turn beside it. It is told at the next one, as a message written during a turn is.
> - Answering does not hold the page until the Desk's turn ends.
> - The rule that another checkout holding the repository's key can neither see nor answer the fork stays as it is. Check that recording the line as the person's does not change who is shown it (`tests/Salon.Host.Tests/ProposalCheckoutTests.cs`).
> - The decision on a proposal, approved or turned down, behaves as it does today.
>
> ## Tests
> With simulated or scripted providers and no new process test: an answer starts one turn that is told it; an answer during a turn is told afterwards and starts no turn beside it; a paused Desk keeps the answer and the person is told; a second answer to the same fork is refused and starts no turn; a proposal's decision still starts none. Change any existing test that holds the old rule, and say which.
>
> ## Documents
> Correct `docs/salon/manual/commands.md` (line 5, its last sentence) and `docs/salon/manual/page.md` (about line 473), which say that the answer is told at the Desk's next turn, and the comments in the code that say the Desk is not woken. Look in `docs/salon/manual/server.md`, "The Desk", for the same claim.
>
> Another plan, SAL-PL-57, is changing `Desk.cs`, `DeskRoom.cs`, `desk.md`, `page.md` and `server.md` on its own branch. Keep the edits to those files small and to the point.
>
> Done when answering a Desk's fork from the page leads to a reply from the Desk with no further act of the person's, the tests pass and the manual agrees. In the final message, say what was not tried on a running page.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Answering a Desk's fork, by option, words or both, now gives the Desk one turn that is told the answer. The build passes, and the selected tests, process-tier ones included, passed. I did not run the whole suite.  **What changed** - The answer is recorded first, as the person's word, and then starts a turn the same way a message does (`src/Salon.Cli/MachineCommands.cs`). The page doesn't wait for the turn to finish. - If the Desk is paused, at the spending or provider limit, or has a failed turn waiting, the person sees "Answered. The Desk has not taken its turn: …". A paused Desk gets its turn after Resume. - An answer given during a turn is told at the next one. - A second answer is still refused, and a proposal's decision still starts no turn. - I corrected `commands.md`, `page.md`, `server.md` ("The Desk") and the code comments. `desk.md` is unchanged, since what it tells the Desk is still true. - The edits to the files SAL-PL-57 is also changing are small.  **Behaviour you might not expect** - **Failed turn:** an answer doesn't retry it, although a message would. The person is told to send a message. - **Provider limit:** a turn cut off by the limit doesn't count as failed once the limit has passed. Where the provider gave no reset time, the answer ends the wait, as a message does. - **Attribution:** the "user answered fork" line now shows in the Desk's conversation as the person's, not salon's, as a Specialist's already does. Who can see it is unchanged, and the `ProposalCheckoutTests` pass.  **Tests** - **Changed for the old rule:** `The_next_turn_of_the_desk_is_told_an_answer_to_a_fork_and_the_turn_after_is_not` is now `An_answer_to_a_fork_starts_one_turn_of_the_desk_that_is_told_it`. - **Adjusted:** the second-answer test now also checks that only one turn was started. The words-only test no longer uses the `TurnsTell` helper, which I removed. - **Added:** three first-tier tests in `DeskForkTurnTests`, for an answer during a turn, a paused Desk and a failed turn. There are no new process tests. - **Not tested:** nothing covers the message shown at a spending or provider limit.  **Not tried on a running page:** I didn't see a reply arrive after answering from the page, the "not taken its turn" message, or the held turn being given after Resume. | 180646 | fab62a4d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: The reason no turn was taken lands in a closed fold   The task asks that the person is told that the answer is kept and why no turn was taken. `AnswerForkAsync` returns `CommandOutcome(true, "Answered. The Desk has not taken its turn: …")`, but on the page that text ends up hidden.      The path: `ConversationView.AnswerAsync` (src/Salon.UI/World/ConversationView.razor:274) returns the message to `ChooseView`, which keeps it in `_refusal` and draws it as the last thing in its `<ChildContent>` (src/Salon.UI/World/Widgets/ChooseView.razor:172). The answer has just been recorded, so as soon as the feed reads the log the fork is no longer open. `PendingItem.razor:17-27` then draws `ChildContent` inside `<details class="fold">`, with no `open`, under the summary "Details". The item also moves from the top to its place in time order. Nothing else shows the message: the banner under the message box and the command bar read only `SentMoves.MessageTo(...)`, not the answer's key.      So with a paused Desk or a limit, the person presses Choose, the item folds to "Chosen", and the reason is out of sight. For a Desk with no recorded problem the page says only "Not answered yet." after 15 seconds. That is close to the friction this task is to end. A failed turn does still show its old "No answer." banner, but not that the answer was kept.      Wanted: a done answer that carries a message shows it where it can be seen once the item is answered, for example outside the fold in `PendingItem`/`ChooseView`, or in the conversation as a done message is (`told` in ConversationView). A Specialist's answer goes through the same view and has the same fault, so one mend serves both. Add a first-tier UI test: answer a fork with a reply of `CommandOutcome(true, "Answered. …")`, let the feed show the fork as answered, and assert that the text is drawn outside the closed `details`. The present tests named `…_and_the_person_is_told` assert only the returned outcome, so they cannot catch this. - unverified: Limit branches of DeskWithheld have no test   `DeskWithheld` (src/Salon.Cli/MachineCommands.cs:509) has separate branches for the spending limit and for the provider's usage limit, and an exception for a limit that has passed (`state.Limited is null && …`). I read them and found them right, but no test runs them: the new tests cover a pause, a failed turn and a turn under way. The task names "at a limit" as a case in which the person is told. One first-tier row for each limit in `DeskForkTurnTests` would settle it. - unverified: No answer was tried on a running page   I found the hidden message by reading the components, not in a browser: I did not take pictures, and did not look for a mock scene that gives this outcome. Nor did I see a Desk's reply arrive after a click, or the held turn being given after Resume. In tests, the launch of `desk turn` after an answer, the turn that is told it, and an answer during a turn all pass, including the process-tier `DeskMachineCommandsTests` and `DeskTurnTests`, which salon's check leaves out. | 328220 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Answering a Desk's fork, by option, words or both, now gives the Desk one turn that is told the answer. If no turn can be taken, the reason now stays visible on the page. The build passes. The selected tests also passed, process-tier ones included; I did not run the whole suite.  **What changed** - The answer is recorded first, as the person's word, and then starts a turn the same way a message does (`src/Salon.Cli/MachineCommands.cs`). The page doesn't wait for the turn to finish. - If the Desk is paused, at the spending or provider limit, or has a failed turn waiting, the person sees "Answered. The Desk has not taken its turn: …". A paused Desk gets its turn after Resume. - That message was hidden inside the answered item's closed "Details" fold, which is why review sent the work back. `PendingItem` now draws it below the fold. This also fixes it for a Specialist's fork. - An answer given during a turn is told at the next one. A second answer is still refused, and a proposal's decision still starts no turn. - I corrected `commands.md`, `page.md`, `server.md` ("The Desk") and the code comments. `desk.md` is unchanged, since what it tells the Desk is still true. The edits to files SAL-PL-57 is also changing are small.  **Behaviour you might not expect** - **Failed turn:** an answer doesn't retry it, although a message would. The person is told to send a message. - **Provider limit:** once the limit has passed, a turn it cut off doesn't count as failed. Where the provider gave no reset time, the answer ends the wait, as a message does. - **Attribution:** the "user answered fork" line now shows in the Desk's conversation as the person's, not salon's, as a Specialist's already does. Who can see it is unchanged, and `ProposalCheckoutTests` pass.  **Tests** - **Changed for the old rule:** `The_next_turn_of_the_desk_is_told_an_answer_to_a_fork_and_the_turn_after_is_not` is now `An_answer_to_a_fork_starts_one_turn_of_the_desk_that_is_told_it`. - **Adjusted:** the second-answer test also checks that only one turn was started. The words-only test no longer uses the `TurnsTell` helper, which I removed. - **Added:** first-tier tests for an answer during a turn, a paused Desk, a failed turn, the spending limit and the provider limit. A UI test checks that the message stays outside the fold once the fork shows as answered. There are no new process tests.  **Left undone** - A proposal's refusal or message still folds away once it is decided. I left it because proposals were to behave as they do today. - The kept-answer message is gone if you select something else and come back.  **Not tried on a running page:** I didn't see a reply arrive after answering, the "has not taken its turn" message, or the held turn being given after Resume. | 92670 | ad3bf3c4 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: A Specialist's question still folds its message away   src/Salon.UI/World/Widgets/AskView.razor still draws `_refusal ?? Move?.Refusal` as the last thing in its ChildContent, so once a Specialist's question is answered, "Answered. <name> has not taken its turn: ..." ends up inside the closed Details fold. This is the fault just mended in ChooseView. Passing it as PendingItem's new `Told` would mend it. It is outside this task: the Desk's `choose` puts forks with options, which ChooseView draws, and only a Specialist puts a question without options. - unverified: The Desk's reply and kept-answer banner not seen live   On the mock page (scene specialist-asks) I chose an option of a Specialist's fork in the command bar. The item folded to "Chosen" and moved to its place below the open question, with no stray banner. The mock's answer carried no message, so I did not see the "has not taken its turn" banner in a browser; the new UI test covers where it is drawn. I also did not see a real Desk reply arrive after a click, or a held turn given after Resume. Tests cover the launch of `desk turn`, the turn told the answer, and the record that holds a paused answer. | 160576 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `69C1F07D949D5FB8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,379 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,382 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 31, `build` 2, `test` 1, 3 refused
- review attempt 1: `read_file` 18, `search_files` 24, `test` 2, 1 refused
- implement attempt 2: `read_file` 11, `search_files` 18, `list_files` 1, `build` 2, `test` 1, 1 refused
- review attempt 2: `read_file` 10, `build` 1, `search_files` 11, `test` 1, `look` 2, 1 refused

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused once: "More than one match. The first two start on lines 508 and 521. Give a longer anchor or read by line."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `read_file` refused once: "Give a path listed by list_files."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 7 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: A Specialist's question still folds its message away   src/Salon.UI/World/Widgets/AskView.razor still draws `_refusal ?? Move?.Refusal` as the last thing in its ChildContent, so once a Specialist's question is answered, "Answered. <name> has not taken its turn: ..." ends up inside the closed Details fold. This is the fault just mended in ChooseView. Passing it as PendingItem's new `Told` would mend it. It is outside this task: the Desk's `choose` puts forks with options, which ChooseView draws, and only a Specialist puts a question without options. - unverified: The Desk's reply and kept-answer banner not seen live   On the mock page (scene specialist-asks) I chose an option of a Specialist's fork in the command bar. The item folded to "Chosen" and moved to its place below the open question, with no stray banner. The mock's answer carried no message, so I did not see the "has not taken its turn" banner in a browser; the new UI test covers where it is drawn. I also did not see a real Desk reply arrive after a click, or a held turn given after Resume. Tests cover the launch of `desk turn`, the turn told the answer, and the record that holds a paused answer."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/ForkAnswers.cs`
- `src/Salon.UI/World/Widgets/ChooseView.razor`
- `src/Salon.UI/World/Widgets/PendingItem.razor`
- `tests/Salon.Host.Tests/AskDeskTests.cs`
- `tests/Salon.Host.Tests/DeskCommandTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.UI.Tests/ChatStateTests.cs`
