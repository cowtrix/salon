---
task: 20261221-0123-reviewed
address: SAL-TK-642
workflow: reviewed
steps: SAL-PL-57c
stopped: reviewed
started: 2026-12-20T14:23:50Z
ended: 2026-12-20T14:51:40Z
branch: sal/tk-642
base: 5495b68a643581fbb853300c8ed0f74aa31aacc2
tokens: 784835
by-model: claude-opus-5-5=211437, claude-sonnet-5-5=361961
budget: 0
---

# Task 20261221-0123-reviewed

## Task

> Read first: the plan, `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md` ("The author's choices"), `docs/salon/concepts/SAL-CN-16-reference.md`, and "Where each thing is read and answered" in `docs/salon/styles/layout.md`. Steps a and b are merged: the reference, its reader and `step_evidence` exist. Add no reference type and no index. File and line numbers below are from reading the branch; nothing was run.
>
> ## 1. Record the link
> - `DeskTools.Evidence` in `src/Salon.Engine/DeskRoom.cs` (about 630) answers `step_evidence`. When it gives evidence, append one new event to the Desk's conversation log holding the turn and a full `RecordReference` (repository key, `GateSources.CheckoutOf`, task id, log identity, `Seq`) to the `StepStarted` of each start given. This is the `shown` link of SAL-CN-16. The log identity must be the one `SavedIdentified` returned with the events that were read.
> - Record nothing for a refusal, or for an answer with no start (a gate, a step never run). Another part of the same attempt in the same turn makes no second link to the same start.
> - The turn is found as `CallAsync` (about 387) finds it for `TurnToolCall`. Append as the other events are, under the log's lock. Older logs must fold as before.
>
> ## 2. Mark the session
> In `ConversationState` (`src/Salon.Core/Conversation.cs`) the new event sets `SessionCheckout` from the moment it is folded, so that later replies, proposals, forks and the hand-over of that session carry the checkout and `ToldTo` withholds them. `TurnStarted.Quoting` does this today for a quoted passage; evidence arrives in the middle of a turn.
> - Keep the links on the turn's last reply, as `Answers` is kept there. Only text said after the evidence is marked, so a turn whose last text came before the evidence has an unmarked reply: its links must still be withheld by their own checkout.
> - Decide, and test, what a turn that failed or was cut shows. Never attach its links to another turn's reply.
>
> ## 3. Show them
> - `src/Salon.Host/DeskFeed.cs`: `SourcesOf` and `Source` (about 499-523) are the pattern. Buttons come from the recorded links only. The page opens one by naming the conversation and the recorded link. The host looks the reference up in the log and never takes a reference the page sends. An old open page is told why it cannot read, as `Source` does.
> - `src/Salon.UI/IWorldFeed.cs`: the message gains its links. `Source` is a default interface member, so `src/Salon.Mock` compiles without it; do the same, or change `MockWorld.cs`, which is in the territory. The mock scene itself is SAL-PL-57g's.
> - `src/Salon.UI/World/ConversationView.razor` (about 92) and `QuoteSourceView.razor` are the pattern for the button, the reading dialog and the return of focus. Label each button with task, step and attempt, and tell two starts of one attempt apart.
>
> ## 4. The dialog
> Make it a component of its own: SAL-PL-57d will open it on references to a `StepFinished`, from a landing, with no conversation. Do not build that button here.
> - Resolve with `RecordReader.OfTask` (`src/Salon.Engine/RecordReader.cs`), then draw from `AttemptEvidence.Read`. Do not parse the text the Desk was given.
> - `AttemptEvidence.Read` selects by attempt number, and two starts can share one number. Show only the start whose `Seq` the reference names. If it cannot be shown, say why; never put another start or attempt in its place.
> - Give each report its own words: unknown repository, another checkout, unreadable, replaced, missing.
> - Keep the four kinds apart: check results, reviewers' verdicts, author's claims, recorded tool use. Show the commit each check and review began from, a mark where it differs from the attempt's, and every doubt the reader gives. Agents' words are plain quoted text, not markup. Nothing the plan leaves out may appear.
> - Reading works with the Desk busy or paused, and gives no agent a turn.
>
> ## 5. A fault of step b to mend
> `AttemptEvidenceText.Paged` (`src/Salon.Core/AttemptEvidenceText.cs`, about 362-366): where an empty quoted line meets the end of a part, `Turn(); continue;` goes to the loop's test, which is `0 < 0`, so the blank line is never written. `docs/salon/manual/server.md` says nothing is dropped between parts. Mend it, with a test that fails without the mend.
>
> ## Tests
> Model on `AttemptEvidenceTests` (Core), `DeskEvidenceTests` (Engine) and `DeskSourceTests` (Host). First tier only: no live provider and no new process test.
> - The links after a restart, and still the same start after a further attempt.
> - A clone that takes the key sees none of the replies, proposals, forks, hand-over or links, and is refused on opening an old one; the first checkout sees them again when it has the key back.
> - A reply whose words name a task it never read has no button for it.
> - Replaced, missing and unreadable records; two starts under one attempt; two parts read in one turn; a refused call; evidence given after the turn's last text.
>
> ## Docs
> Update the rule in `docs/salon/styles/layout.md`, `docs/salon/manual/server.md`, and `docs/salon/manual/page.md` under a new heading spelled exactly `Follow a claim to its evidence`: the plan's gate quotes it by that name. Say there that the buttons show what the Desk was given, not that it used it well.
>
> Done when the above holds, the repository's checks pass, and your closing words say what you tried in a page and what you did not.
>
> The step's line, as the user approved it: **Open the evidence from the reply.** salon records in the Desk's conversation log which starts `step_evidence` gave during a turn, as the `shown` link of `SAL-CN-16`: a full reference, of the form `SAL-PL-57a` defines, to each `StepStarted`. The step adds no reference type. The reply shows a button for each, made from the record and never from the reply's words. The button opens the evidence in the page's reading dialog, drawn from the reader of `SAL-PL-57b`, and closing returns focus to the button. The dialog, which `SAL-PL-57d` uses, says when the record is replaced, missing or unreadable, or the key names another checkout, and shows no other attempt in place of the one named. A session that was given evidence is marked with its checkout, as a session told of a quoted passage is, so another checkout holding the key sees neither the replies, proposals, forks nor evidence. The step changes `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Host` and `src/Salon.UI`. Tests: the links after a restart and after a further attempt, a key reused by a clone, and a reply whose words name a task it never read. Where the buttons stand follows "Where each thing is read and answered" in `docs/salon/styles/layout.md`; the step updates that rule, `docs/salon/manual/server.md` and, under a new heading `Follow a claim to its evidence`, `docs/salon/manual/page.md`.
>
> This is step SAL-PL-57c of the plan in docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The Desk's replies now have "Evidence:" buttons that open the records the Desk was given. The build and the repository's first-tier tests pass, and I ticked `SAL-PL-57c`.  **What it does** - When `step_evidence` returns a start, salon records a link to it and marks the Desk's session with the checkout. Another checkout that takes the repository's key sees no buttons, nor anything the Desk said after reading. - Each button names the task, step and attempt, and tells apart two starts of one attempt. Its dialog shows only that start, or says why it can't. - A failed or stopped turn keeps its buttons on its own words. A turn that said nothing, or has no recorded end, shows none. - I fixed the dropped blank line in long evidence answers. Its test fails without the fix. - I updated `layout.md`, `server.md` and `page.md`.  **Tried in a page:** nothing. The buttons and dialog were tested only by rendering the components against the real host feed. Layout, the new styles, Escape and focus return haven't been seen in a browser, and the mock scene has no evidence to show (that is `SAL-PL-57g`'s job). No live provider was run.  **For later:** `SAL-PL-57d` can reuse the dialog, but the evidence reader only accepts references to a step's start. It will need to handle references to a finish as well. | 294360 | fc38ad2b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: A report sent after evidence leaks to another checkout   In `src/Salon.Core/Conversation.cs`, the `MessageReported` case of `Apply` (about line 506) puts the report on the turn's last agent line with `Lines[at] with { Report = ... }` and leaves that line's `Checkout` as it was. The Desk has `send_report`. Order of events: the Desk says something (line unmarked), calls `step_evidence` (`EvidenceShown` sets `SessionCheckout`), then calls `send_report` and says nothing more. The report's findings were written after the evidence and may repeat it, but they hang on a line whose `Checkout` is null. `ToldTo` then removes only `Evidence` from that line, so a clone that takes the key is shown the report on the page (`DeskFeed.Conversation` passes `line.Report`).      This did not arise with `TurnStarted.Quoting`, which marks the session before anything in the turn is said. The task asks that what the Desk says after the evidence be withheld, and `page.md` now promises that the conversation shows none of "what the Desk said after it read the records".      Keep the checkout the report was sent under and withhold the report by it in `ToldTo`, leaving the earlier words visible. Add a fold test with the order: agent words, `EvidenceShown`, `MessageReported`, `TurnFinished`; another checkout sees the words and no report, the first sees both. Found by reading the fold; I could not run such a test. - to fix: Test names a step with no start but never tries one   `DeskEvidenceTests.What_the_desk_was_given_is_recorded_and_a_refusal_or_a_step_with_no_start_is_not` makes two calls before the assertion that nothing was recorded: step `nowhere` and attempt `7`. Both are refusals. No call is made for a gate or for a step that never ran, which are answers with no start, and which the task names as a case that must record nothing. Add such a call, and assert that it was answered and not refused. - to fix: Forks after evidence are not tested for another checkout   The task's test list asks that a clone see none of the replies, proposals, forks, hand-over or links. `ConversationFoldTests.Another_checkout_is_told_nothing_said_proposed_or_handed_over_after_evidence_was_read` covers replies, a proposal, the hand-over and links, and puts no fork. Add a `ForkPut` after the `EvidenceShown`, and assert it is gone for the other checkout and there for the first. The code itself looks right: `ForkPut` takes `SessionCheckout`. - unverified: Buttons and dialog not seen in a browser   No mock scene holds evidence links (that is SAL-PL-57g's), so I took no picture. The layout of `.evidence` and `.agent-words`, long labels at narrow widths, Escape, and the return of focus to the button were judged only by reading `EvidenceView.razor` and `LongText.razor`, which the quotation dialog already uses. - follow-up: Most of what the dialog draws has no test   `DeskEvidencePageTests` checks the start line, the heading "Check results" and the refusals for replaced, missing, unreadable and another checkout. Nothing tests that `EvidenceView.razor` marks a check or review begun from a commit that differs, shows a reviewer's verdict and an author's claim under their own headings, lists the doubts, or draws markup in an agent's words as plain text. The component words these itself, apart from `AttemptEvidenceText`, so the Core tests do not cover them. SAL-PL-57d reuses the dialog, so a rendering test of it would serve both steps. - follow-up: The evidence reader takes only references to a start   `EvidenceReader.Read` resolves the reference as a `StepStarted`. SAL-PL-57d opens the dialog on references to a `StepFinished`, so it has to find the start that the finish ended before it can use this reader. `EvidenceView` itself takes a `Func<StartEvidence?>` and needs no change for that. | 269324 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The Desk's replies now have "Evidence:" buttons that open the records the Desk was given. Both review failures are mended. The build passes, the tests I selected pass, and `SAL-PL-57c` is ticked.  **What it does** - When `step_evidence` returns a start, salon records a link to it and marks the Desk's session with the checkout. Another checkout that takes the repository's key sees no buttons, and nothing the Desk said or reported after reading. - Each button names the task, step and attempt, and tells apart two starts of one attempt. Its dialog shows only that start, or says why it can't. - A failed or stopped turn keeps its buttons on its own words. A turn that said nothing, or has no recorded end, shows none. - I fixed the dropped blank line in long evidence answers, with a test that fails without the fix. - I updated `layout.md`, `server.md` and `page.md`.  **Since the review** - **Report leak:** a report sent after evidence, on words said before it, is now withheld from another checkout. The words themselves stay. A new fold test covers this. - **Tests:** the no-start test now calls a gate and checks that it is answered and records nothing. The other-checkout test now includes a fork.  **Tried in a page:** nothing. The buttons and dialog were only tested by rendering the components against the real host feed. Layout, the new styles, Escape and focus return haven't been seen in a browser, and the mock scene has no evidence to show (that is `SAL-PL-57g`'s job). No live provider was run.  **For later** - Much of what the dialog draws, such as verdicts, claims, doubts and differing commits, has no rendering test. - `SAL-PL-57d` can reuse the dialog, but the evidence reader only accepts references to a step's start. It will need to handle references to a finish as well. | 67601 | 7b08d452 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Evidence buttons and dialog not seen in a browser   No mock scene holds evidence links (that is SAL-PL-57g's), so neither the author nor this review saw them drawn. The layout of `.evidence` and `.agent-words`, long labels at narrow widths, Escape, and the return of focus to the button were judged only by reading `EvidenceView.razor` and `LongText.razor`, which the quotation dialog already uses. SAL-PL-57g should look at these once its scene exists. - follow-up: Verdicts, claims and doubts in the dialog lack tests   `DeskEvidencePageTests` checks the start line, the heading "Check results" and the refusals. No test renders `EvidenceView.razor` with a check or review begun from a differing commit, a reviewer's verdict, an author's claim, a doubt, or markup in an agent's words. The component words most of these itself, so the tests of `AttemptEvidenceText` do not cover them. By reading, all are drawn and the words go through Blazor's escaping. SAL-PL-57d reuses the dialog, so a rendering test there would serve both steps. - follow-up: The evidence reader takes only references to a start   `EvidenceReader.Read` resolves the reference as a `StepStarted` and picks the start whose `Seq` it names. SAL-PL-57d opens the dialog on references to a `StepFinished`, so it must first find the start that the finish ended. `EvidenceView` takes a `Func<StartEvidence?>` and needs no change for that. | 153550 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `69C1F07D949D5FB8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,428 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,429 tests passed

## Tool calls

- implement attempt 1: `read_file` 43, `search_files` 28, `build` 4, `test` 9, `report` 3, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 22, `build` 1, `search_files` 9, `list_files` 1, `test` 1, 3 refused
- implement attempt 2: `search_files` 13, `read_file` 5, `test` 1, `build` 1, 1 refused
- review attempt 2: `read_file` 12, `test` 1, `search_files` 5

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `read_file` refused 3 times: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: Evidence buttons and dialog not seen in a browser   No mock scene holds evidence links (that is SAL-PL-57g's), so neither the author nor this review saw them drawn. The layout of `.evidence` and `.agent-words`, long labels at narrow widths, Escape, and the return of focus to the button were judged only by reading `EvidenceView.razor` and `LongText.razor`, which the quotation dialog already uses. SAL-PL-57g should look at these once its scene exists. - follow-up: Verdicts, claims and doubts in the dialog lack tests   `DeskEvidencePageTests` checks the start line, the heading "Check results" and the refusals. No test renders `EvidenceView.razor` with a check or review begun from a differing commit, a reviewer's verdict, an author's claim, a doubt, or markup in an agent's words. The component words most of these itself, so the tests of `AttemptEvidenceText` do not cover them. By reading, all are drawn and the words go through Blazor's escaping. SAL-PL-57d reuses the dialog, so a rendering test there would serve both steps. - follow-up: The evidence reader takes only references to a start   `EvidenceReader.Read` resolves the reference as a `StepStarted` and picks the start whose `Seq` it names. SAL-PL-57d opens the dialog on references to a `StepFinished`, so it must first find the start that the finish ended. `EvidenceView` takes a `Func<StartEvidence?>` and needs no change for that."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/AttemptEvidenceText.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/Events.cs`
- `src/Salon.Core/StartEvidence.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/EvidenceReader.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/EvidenceView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/AttemptEvidenceTests.cs`
- `tests/Salon.Core.Tests/ConversationTests.cs`
- `tests/Salon.Engine.Tests/DeskEvidenceTests.cs`
- `tests/Salon.Host.Tests/DeskEvidencePageTests.cs`
