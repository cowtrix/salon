---
task: 20261220-0104-reviewed
address: SAL-TK-633
workflow: reviewed
steps: SAL-PL-56g
stopped: reviewed
started: 2026-12-19T14:04:48Z
ended: 2026-12-19T14:22:34Z
branch: sal/tk-633
base: 505739d1381a4bf2af887aa31c4bc322be852607
tokens: 482332
by-model: claude-opus-5-5=117917, claude-sonnet-5-5=246498
budget: 0
---

# Task 20261220-0104-reviewed

## Task

> A Desk's conversation folder is found by repository key. When a repository is removed and another checkout takes its key, that checkout inherits the folder. What may repeat a passage quoted to the earlier checkout is already hidden from it, except proposals and forks. Close that gap.
>
> Read first: `docs/salon/plans/SAL-PL-56-ask-about-a-landing.md`, "Which words the person saw"; `docs/salon/manual/server.md`, "A question about a quoted passage"; the account of step d, `docs/salon/tasks/20261220-0036-reviewed/summary.md`.
>
> ## What is there
> - `src/Salon.Core/Conversation.cs`: when the log is folded, an agent's `Line` gets `Checkout` from the private `SessionCheckout`, which comes from `TurnStarted.Quoting`. `ToldTo(checkout)` drops the lines and hand-over of another checkout; a null checkout drops every marked one. `TaskProposed` and `ForkPut` (about line 581) are folded into `Proposals` and `Forks` with no mark, and `ToldTo` leaves both alone.
> - `src/Salon.Core/Desk.cs`: the events, and the `Proposal` and `Fork` records that the state holds.
> - `DeskQuestions.Holder(repository, root)` (`src/Salon.Engine/DeskQuestions.cs`) gives the checkout holding the key, or null where that cannot be told.
> - `src/Salon.Host/DeskFeed.cs`: `Visible` applies `ToldTo`. `Conversation` draws the items. `WaitRule.OpenItems` (`src/Salon.Core/WaitRule.cs`) counts open ones for the signs, at about lines 87 and 849; check which state each of these reads, since `_desks` holds the unfiltered one.
> - `src/Salon.Cli/Program.cs`, about 1220-1226: `salon desk` prints replies from the filtered state, but its proposals from the unfiltered one.
> - `src/Salon.Cli/MachineCommands.cs`, `AnswerAsync` (about 304) and `AnswerFork`: the person's answer, from an unfiltered read. `src/Salon.Engine/ForkAnswers.cs` records a fork's answer under the log's lock with `RecordIf`.
> - `src/Salon.Engine/DeskRoom.cs`: `MintProposalAddress` (about 318) and the overlap check on `Builds` (about 935) read the proposals too.
>
> ## Wanted
> - Mark a proposal and a fork with the checkout of the session that put it, as an agent's line is marked. Deriving it in the fold, as for lines, also covers logs already written, and needs no new field on the events.
> - A marked one that is not for the checkout now holding the key, or where that cannot be established, is absent, open or answered: from the page, every waiting sign and count, `salon desk`, and what the Desk is told.
> - No answer to such a one is accepted, also from a page left open from before. Approving must start no task, and neither approving, declining nor answering a fork may write to the log. The refusal repeats none of its words. Check the holder at the time of the answer, not from the page.
> - What salon says after an answer can repeat the words too: `Desk.ForkAnswerLine` quotes the fork and the option, and a declined proposal's line holds the person's note. These lines are from `salon` and carry no `Checkout`. A line telling of a marked proposal or fork must be hidden with it. If that needs a mark in the log, make it optional, so that older logs read as before.
> - `TellsQuotation` decides whether a turn's session is marked. Where such a line is told to the right checkout's Desk, the session must be marked by it.
> - Addresses must still be minted above those of hidden proposals and forks, so that none is given twice. But a hidden open proposal, which nobody there can answer, must not block the new Desk from proposing to build the same steps, nor be named to it.
> - When the first checkout holds the key again, it sees its own again and may answer.
>
> ## Stays as it is
> - Proposals and forks with no mark, and older logs: shown and answered as now.
> - Plan owners' and Specialists' conversations. A Specialist's share the events and `ForkAnswers`; they are told no quoted passage, so nothing of theirs may be hidden.
> - A task that an approved proposal already started, the board and the Desk's notes are not part of this step. If you find that one of them repeats quoted words, say so and do not change it.
>
> ## Tests
> Use the real conversation log and the repository list, with no sleeps and no live provider. `DeskSourceTests` and `AskDeskTests` in `tests/Salon.Host.Tests` show a key moved to a clone, and step d's test of `salon desk` moves it while a turn runs. Cover:
> - a proposal and a fork put in a session told of a passage, then the key taken by a clone: absent from the page, its signs and counts, `salon desk` and what the clone's Desk is told;
> - the same where the holder cannot be established;
> - approving, declining and answering from a stale page: refused, with no task started and the log unchanged;
> - an answered fork and a declined proposal: salon's line about each is hidden too;
> - the first checkout, throughout and after it takes the key back: shown and answerable;
> - an unmarked proposal and fork, an older log, and a Specialist's fork: unchanged;
> - a new address after hidden ones, and a new proposal for the same steps as a hidden open one.
>
> ## Docs
> - `server.md`: the paragraph that begins "Where another checkout takes the repository's key" is to say proposals and forks too, and that no answer to them is taken.
> - `page.md`, under `Ask about a landing`: the last sentence, on what another checkout sees. Keep that heading exactly, because the plan's gate quotes the section to the person.
>
> ## Bounds
> Step SAL-PL-56e may be under way at the same time. It adds a mock scene and changes the question composer, and may touch `page.md` and the same Host test files. Keep your edits there small and leave the composer and the mock alone.
>
> Write only in `src/Salon.Core`, `Salon.Engine`, `Salon.Host`, `Salon.UI`, `Salon.Cli` and `Salon.Mock`; `tests/Salon.Core.Tests`, `Salon.Engine.Tests`, `Salon.Host.Tests` and `Salon.UI.Tests`; and `docs/salon/manual/page.md`, `docs/salon/manual/server.md`, `docs/salon/styles/layout.md` and `docs/salon/concepts/SAL-CN-10-gate.md`. If something outside is needed, say so and do not change it.
>
> Done when the cases above and the existing suites pass. In your final message say where the mark is made, every place that still reads the unfiltered proposals and forks and why, and what another checkout can still inherit.
>
> The step's line, as the user approved it: **Hide proposals from another checkout.** A proposal or a fork that the Desk put in a session told of a quoted passage may repeat that passage. Mark both with that session's checkout, as the Desk's messages are marked. Where another checkout holds the repository's key, or which one holds it cannot be established, show neither on the page, in the waiting signs and counts, in `salon desk` or to the Desk, and accept no answer to one. Older logs and proposals with no mark stay as they are. Test with a key reused by a clone, on the page and in `salon desk`. Update `docs/salon/manual/server.md`, and `docs/salon/manual/page.md` where it says what another checkout sees.
>
> This is step SAL-PL-56g of the plan in docs/salon/plans/SAL-PL-56-ask-about-a-landing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-56g` is built and ticked. A Desk's proposals and forks from a session told of a quoted passage are now hidden from another checkout that takes the repository's key, and also when the holder can't be established. No answer to one is accepted. The build and the full first-tier tests pass. I did not run the process, slow or live tiers.  **Where the mark is made** - It is made in the fold, `ConversationState.Apply` in `Conversation.cs`: a proposal or fork takes the session's checkout. Logs already written are covered. - salon's lines about an approval, a decline or a fork answer take the same mark, through a new optional `Said.Tells` field. Older lines without it read as before, so any already written about a marked proposal or fork stay visible.  **Filtered now:** the page and its signs and counts (`DeskFeed`), `salon desk`, what the Desk is told, answers (checked against the holder at that moment), and the check for proposals that already build the same steps.  **Still reading unfiltered proposals and forks** - **New addresses** (`DeskRoom`): hidden ones must still count, so no address is given twice. - **Writing an answer** (`ForkAnswers`): it rereads the log. For a Desk it is only reached after the filtered check. - **Specialists** (`AnswerSpecialistAsync`, `ForkAnswers.Record` and `Withdraw`, `ProposalAnswers`, their counts): nothing of theirs is marked.  **What another checkout can still inherit (unchanged, as out of scope)** - Tasks that approved proposals already started, with their names and descriptions. - salon's lines that tell the Desk about those tasks. They carry task names and escalation reasons, so they could repeat quoted words. - Board posts and the Desk's notes.  **Two limits** - The check for proposals building the same steps uses the checkout the Desk's turn is running in. If the list becomes unreadable mid-turn, that checkout's own open proposals still block; the refusal gives only the proposal's address and the steps. - A clone's turn still counts hidden salon lines as answered, as it already does for hidden questions.  The new tests are in `ProposalCheckoutTests.cs`, with additions to `AskDeskTests.cs` and `DeskRoomTests.cs`. | 246498 | d81fcf20 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Salon's task reports still show to another checkout   DeskRoom.ReportTasks writes Desk.Report and Desk.GateLine through host.Say with no `tells`, so those lines carry no checkout. When the task came from a marked proposal, its name or escalation reason can repeat quoted words, and the line stays in the conversation a clone sees on the page and in the recap its Desk is told. The task put started tasks outside this step, and the author says so too. A later step could give the line the checkout of the proposal whose ProposalDecided.TaskId is that task. - follow-up: First Desk may never be told of a decision   If the person declines a marked proposal or answers a marked fork and the key moves before the Desk's next turn, a turn of the clone's Desk advances AnsweredUpTo past salon's hidden line (ConversationHost.TurnAsync, UpTo and Withheld). When the first checkout takes the key back, the page shows the answer, but the line is no longer pending. The Desk then resumes the clone's session, which was never told it. Hidden questions already behave this way and the author names the limit; server.md does not mention it for decisions. - unverified: Salon's older lines on marked items stay visible   Said.Tells exists only from this change. A decline note or fork answer about a marked proposal or fork, written by a build that had step d but not this one, has no mark and still shows to another checkout. The task asked that older logs read as before, so this follows it. I could not tell whether any real log holds such a line. - unverified: Holder unknown only at the moment of the answer   In ProposalCheckoutTests the unreadable case is refused by DeskOf, whose own read of the list fails, before AnswerAsync reaches DeskQuestions.Holder. The path where the first read succeeds and Holder's read then fails is covered by reading only: Holder returns null, ToldTo(null) drops every marked item, and the answer is refused before anything is started or written. The taken-key case does go through Holder and is asserted. I did not run the process tier or look at the page in a browser. | 235834 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,335 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `search_files` 28, `build` 1, `test` 3, `delete` 1, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 16, `search_files` 9, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Salon's task reports still show to another checkout   DeskRoom.ReportTasks writes Desk.Report and Desk.GateLine through host.Say with no `tells`, so those lines carry no checkout. When the task came from a marked proposal, its name or escalation reason can repeat quoted words, and the line stays in the conversation a clone sees on the page and in the recap its Desk is told. The task put started tasks outside this step, and the author says so too. A later step could give the line the checkout of the proposal whose ProposalDecided.TaskId is that task. - follow-up: First Desk may never be told of a decision   If the person declines a marked proposal or answers a marked fork and the key moves before the Desk's next turn, a turn of the clone's Desk advances AnsweredUpTo past salon's hidden line (ConversationHost.TurnAsync, UpTo and Withheld). When the first checkout takes the key back, the page shows the answer, but the line is no longer pending. The Desk then resumes the clone's session, which was never told it. Hidden questions already behave this way and the author names the limit; server.md does not mention it for decisions. - unverified: Salon's older lines on marked items stay visible   Said.Tells exists only from this change. A decline note or fork answer about a marked proposal or fork, written by a build that had step d but not this one, has no mark and still shows to another checkout. The task asked that older logs read as before, so this follows it. I could not tell whether any real log holds such a line. - unverified: Holder unknown only at the moment of the answer   In ProposalCheckoutTests the unreadable case is refused by DeskOf, whose own read of the list fails, before AnswerAsync reaches DeskQuestions.Holder. The path where the first read succeeds and Holder's read then fails is covered by reading only: Holder returns null, ToldTo(null) drops every marked item, and the answer is refused before anything is started or written. The taken-key case does go through Holder and is asserted. I did not run the process tier or look at the page in a browser."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Host/DeskFeed.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Host.Tests/AskDeskTests.cs`
- `tests/Salon.Host.Tests/DeskProposalTests.cs`
- `tests/Salon.Host.Tests/ProposalCheckoutTests.cs`
