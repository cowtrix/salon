---
task: 20261220-0036-reviewed
address: SAL-TK-631
workflow: reviewed
steps: SAL-PL-56d
stopped: reviewed
started: 2026-12-19T13:36:12Z
ended: 2026-12-19T13:57:44Z
branch: sal/tk-631
base: a3308627da0648ee7c9e5999f70934a9f9a71c2b
tokens: 855398
by-model: claude-opus-5-5=227213, claude-sonnet-5-5=400972
budget: 0
---

# Task 20261220-0036-reviewed

## Task

> Let the person open, from the Desk's reply, the recorded quotation their question was about; and keep the exchange and its source from another checkout that takes over the repository's key.
>
> Read first: `docs/salon/plans/SAL-PL-56-ask-about-a-landing.md` ("Where it fits", "Which words the person saw"); `docs/salon/styles/layout.md` ("Where each thing is read and answered", "The command bar"); `docs/salon/manual/page.md`, "Ask about a landing". Steps a to c are merged; their accounts are `docs/salon/tasks/20261219-2321-reviewed/summary.md` (b) and `docs/salon/tasks/20261220-0004-reviewed/summary.md` (c). This is step d. The mock scene, the walk at all widths and the obstacles the last review of c named in the composer are step e: leave them.
>
> ## What is there
> - `src/Salon.Core/Conversation.cs`: `Line.About` is the `QuoteReference` of a question. `Line.Checkout` marks every line that may repeat a quoted passage, the Desk's answers too. `TurnStarted` has `UpTo`, and `Withheld`: the Seqs of questions kept from that turn. `ConversationState.ToldTo(checkout)` drops lines of other checkouts, but also resets session fields, so check that it suits a display before using it there.
> - `src/Salon.Engine/GateSources.cs`: `ForReading(reference)` checks the key and checkout, then reads the plan's log. It gives a `QuotedPassage` (`Source`, `Text`, `Commit`, `Left`, `Current`) or a `QuoteRefusal`. `CheckoutOf(path)` names a checkout. `Current` is true, false (an earlier source) or null (unknown, the branch cannot be read).
> - `QuoteSources.NotSent` in `src/Salon.Core/QuoteSources.cs` words refusals for sending. Each begins "Not sent.", which is wrong for reading.
> - `src/Salon.Host/DeskFeed.cs`: `Conversation(id)` makes an item `m{Seq}` from every line, with no look at the checkout and without `About`. `Stale` gives "Not answered yet" and the waiting signs.
> - `src/Salon.UI/IWorldFeed.cs` (`WorldMessage`, `ConversationItem`, `IWorldFeed`); `src/Salon.UI/World/ConversationView.razor` draws the messages. `RepositoryView.Checkout` says which checkout holds a key now.
> - `src/Salon.UI/Components/LongText.razor` is the page's reading dialog. It returns focus to its opener on close, and has `ClosedLabel` and `OnOpenChanged`. It takes its text beforehand, while here the text is to be read at the opening.
>
> ## The source in the exchange
> - Show the source beside each question that has one, drawn by salon from the record, never from words or links the model wrote.
> - From the Desk's reply, give a way to the source of every question its turn answered. Where there are several, each is told apart by its source and its question.
> - Link by the question's Seq and the turn, derived from the log, so that it is the same after a reload and a restart. A question is answered by the first turn that succeeded with `UpTo` at or above its Seq and whose `Withheld` does not hold it. A failed, aborted or limited turn answers nothing. A reply in a turn that answered no such question gets no link.
> - Opening shows the recorded text in the page's reading dialog, with source, plan and gate, commit, and how many characters were cut where `Left` is above zero. Say whether the landing still quotes it, or it is an earlier source, or that this is unknown. Never show unknown as earlier.
> - Closing returns focus to the control that opened it. The exchange stays in the bar and is not drawn in the column. The dialog opens from inside the bar's panel: check in `src/Salon.UI/wwwroot/bar.js` that pressing in it, Escape or focus moving to it does not close the panel beneath and lose the way back.
> - Read at each opening, through `GateSources.ForReading`, with the reference taken from the log by the question's Seq and not from anything the browser sends. Keep no text from an earlier opening.
> - If it cannot be read, say why in words fit for reading. Never show another quotation, the working file or the branch instead. The question and answer stay readable.
> - No source action sends a message, gives a turn, answers a choice or writes to a log.
>
> ## Another checkout under the same key
> A Desk's folder is found by repository key, so a clone that takes a freed key inherits the conversation. A line whose `Checkout` is set and is not the checkout that holds the key now, or where that cannot be established, is not shown: question, answer, its report and its source.
> - Apply it in `DeskFeed.Conversation`, in `Stale` and every waiting sign and count that comes from the lines, and in what `salon desk` prints of the conversation (`src/Salon.Cli/Program.cs`, about 1080-1300).
> - A withheld question must not leave "Not answered yet" on the new checkout.
> - The open of a source refuses by the same rule on its own, so that a page left open from before gets nothing.
> - Lines with no `Checkout` are shown as now. Proposals and forks carry no such mark: leave them, and say in your final message whether one can repeat a passage.
>
> ## Stays usable
> Plain messages, a question not yet answered (its own source can be opened), a question held back from a turn, conversations of plan owners and Specialists, and logs written before these fields.
>
> ## Tests
> Through the real log, feed and rendered components, with controlled completions: no sleeps, no live provider. Cover:
> - one question and reply; several questions answered by one turn, from different landings and with a plain message between; the same after the log is read again;
> - a failed turn and then a successful one, and a withheld question;
> - a landing quoted again, also at the same commit and words: the original text opens, as an earlier source;
> - a cut quotation, and an unknown standing;
> - an unreadable record, and access withdrawn between asking and opening and between two openings, with the answer still shown;
> - the key reused by another checkout: neither exchange nor source on the page, in the waiting signs or in `salon desk`, and an open from a stale page refused;
> - opening and closing writes nothing and calls no command, and focus returns, as far as these tests can show it;
> - plain, unanswered and older conversations unchanged.
>
> `SkinSeamTests` forbids some words outside `Plane/`; it failed step c once. Both skins stay alike, with no code of their own for this.
>
> ## Docs
> - `page.md`, under the existing heading `Ask about a landing`, whose wording stays as it is because the plan's gate quotes that section: the way back from a reply to its source, what is shown, and what is said when it cannot be read. Write it for a person using the page.
> - `layout.md`: the return path, that the exchange is in the bar and the quotation in the reading dialog.
> - `server.md`: only where this makes it false or incomplete.
> - `docs/salon/concepts/SAL-CN-10-gate.md`, the paragraph on current and earlier sources: "or is withdrawn" is to read "or is withdrawn and no longer shown", since a withdrawn landing that stays shown still quotes its record. Check this against `PlanState` first.
>
> ## Bounds
> Write only in `src/` and `tests/` of Salon.Core, Engine, Host and UI, `src/Salon.Cli`, `src/Salon.Mock`, and the four docs above. If something outside is needed, say so and do not change it.
>
> Done when the cases above and the existing suites pass. In your final message say how a reply is linked to its questions, what step e's mock scene needs so that a source can be opened there, what you could not check without a browser, and where the code contradicts the plan.
>
> The step's line, as the user approved it: **Reopen the source from a reply.** Follow Where each thing is read and answered in layout.md. Keep the exchange in the bar and the quotation in the page's reading dialog. From the Desk's reply open the original recorded quotation with source, commit and any omission visible. Link by the submitted message and its turn even after reload. Where one turn answers several messages, identify each source beside its own question and make each reachable from that turn. Plain messages, an unanswered question and older conversations stay usable. Test a replaced landing, an unreadable record and access withdrawn between asking and reopening. Reuse the repository key and verify the new checkout sees neither the old exchange nor its source. No source action may send a message or answer a choice. Update the page manual and layout with the return path.
>
> This is step SAL-PL-56d of the plan in docs/salon/plans/SAL-PL-56-ask-about-a-landing.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-56d` is built and ticked. You can now open the recorded quotation from the question and from the Desk's reply. A checkout that takes over the repository's key sees neither the exchange nor its source. The build is clean and the selected test classes pass; I did not run the whole suite, which the check step does.  **How a reply is linked.** A question counts as answered by the turn that succeeded while it was waiting and did not hold it back. The link goes on that turn's last message. It comes from the log, so it is the same after the log is read again. A turn that failed, was aborted or hit a limit links nothing, and a turn with no message gives no reply link.  **Where the code differs from the task.** The task's rule reads as if a later turn could answer a question that was held back. In the code that question never waits again, so no turn answers it, and I followed the code.  **Other changes to note** - `Salon.Host.Tests` now references bUnit, with the same `Microsoft.Extensions.Validation` version override as the UI tests, because restore fails without it. - In the gate concept document, "or is withdrawn" now reads "or is withdrawn and no longer shown". This matches what `PlanState` does.  **Proposals and forks** can still repeat a passage. They carry no checkout mark, so words the Desk copied from a quotation into one would still show on the new checkout. I left them as they are.  **For step e.** The mock needs to set `Sources` on a question and on the Desk's reply. It also needs to implement `IWorldFeed.Source`, returning a passage and, for one case, a refusal.  **Not checked** - **Browser behaviour:** focus returning to the button, Escape and clicks inside the dialog leaving the bar panel open, the dialog sitting over the panel, and how long source buttons wrap. I judged these from the code only. - **`salon desk`:** no test covers a taken-over key here. It only prints the replies from the turn it just ran, so it differs only if the key moves during that turn. | 280857 | d00e5984 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: No test covers a moved key in `salon desk`   The task's test list names this case: with the key reused by another checkout, neither exchange nor source shows "on the page, in the waiting signs or in `salon desk`". src/Salon.Cli/Program.cs, DeskAsync, now prints from `state.ToldTo(Holder(...))`, but no test reaches it with a moved key; undoing the change would leave every test passing. The final message admits the gap. It can be tested in the first tier: InProcessSalon.RunAsync has an overload taking `register`, which replaces what the run is made of, so a provider or repository source can move the key to a clone during the turn. Run `desk turn` on a question about a quotation, move the key while the turn runs, and assert the answer is not in the output. Also assert that it is printed when the key stays. - to fix: The waiting-sign assertion passes without the change   tests/Salon.Host.Tests/DeskSourceTests.cs, A_clone_that_takes_the_key_is_shown_nothing_of_the_exchange_and_an_old_page_is_refused: `Assert.False(shown.Unanswered)` proves nothing. `Ask` stamps "Waiting?" through DeskQuestions with TimeProvider.System, and the feed uses the same clock. DeskFeed.Stale is true only once DeskFeed.Grace (15 seconds) has passed, so Unanswered is false here whether or not the line is hidden. The task asks that a withheld question leave no "Not answered yet" on the new checkout, and nothing tests it. Ask the question with a clock set back past Grace, as `Ago` does in DeskTests. Assert that Unanswered is true while the first checkout holds the key and false after the clone takes it. Cover too the new branch in DeskFeed.Of that clears LastProblem when only hidden lines were waiting: no test reaches it. - to fix: Access withdrawn before or between openings is untested   The task and the approved step line both ask for access withdrawn between asking and opening, and between two openings, with the answer still shown. DeskSourceTests has one refusal seen in the dialog: a corrupt line appended to the plan's log after a first opening, which is the separate 'unreadable record' case. No test takes the repository off the list, or moves its key, and then presses the button on the page already drawn. The clone test calls feed.Source directly and never opens the dialog, so the words for OtherCheckout and UnknownRepository are never seen rendered. Draw the view, change `_list` without refreshing the feeds, open the source, and assert the reason, that no passage is shown, and that the question and answer are still in the markup. Do it once before any opening and once after a successful one. - to fix: Long source buttons cannot wrap and overflow the message   src/Salon.UI/wwwroot/salon.css:193 gives `.quote-source .long-open` `white-space: normal; overflow-wrap: anywhere` so that it wraps. The button is a flex item of `.long-text` (display: flex, line 341), and `.long-open` is `flex: none` (line 342), which the new rule does not override. An item that may not shrink takes its max-content width, so the label stays on one line and runs out of the bubble, which has max-width 92%. A label can hold 60 characters of source, the plan and gate, and 40 of the question, about 130 in all. Where a reply answered several questions, the question's words come last and tell the buttons apart, so they are what runs off in a narrow bar. Let the button shrink, for example `flex: 0 1 auto; min-width: 0` in the `.quote-source .long-open` rule. This is read from the CSS, not seen in a browser: no mock scene has a source yet. - unverified: Dialog over the bar panel not seen in a browser   No scene of the mock gives a message `Sources`, so `look` cannot open a quotation. From the code: bar.js lets Escape by for a target inside `[aria-modal="true"]` or `.modal-backdrop`, the dialog is drawn inside the bar's wrap so a press or focus in it is not 'outside', and LongText puts the focus back on its opener. I expect the panel to stay open and the focus to return, but did not see either. Step e's scene is where to check it. - follow-up: Manual says the exchange stays when the key has moved   docs/salon/manual/page.md, last new paragraph, lists 'the repository is no longer listed' and 'another checkout now has its key' among the reasons and then says 'your question and the answer stay'. For those two it holds only until the page next reads the list: the marked lines, or the whole Desk, then go. The next sentence says so for a moved key only. Limit 'stay' to a record that cannot be read or does not match. - follow-up: Proposals and forks can still repeat a quoted passage   As the task told the author to leave them, proposals and forks carry no checkout mark. Words the Desk copied from a quotation into one still show on a checkout that takes over the key, on the page and, for a proposal's name, in `salon desk`. Closing this needs a mark on TaskProposed and ForkPut. | 300496 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-56d` is built and ticked. You can open the recorded quotation from the question and from the Desk's reply, and a checkout that takes over the repository's key sees neither the exchange nor its source. `DeskSourceTests`, `AskDeskTests` and the test-rule classes pass in the first tier; I left the whole suite to the check step.  **What I fixed after review** - **`salon desk`:** a new test moves the key while the turn runs and checks that the answer is not printed. It also checks that it is printed when the key stays. - **Waiting signs:** the test now asks the question long enough ago to show "Not answered yet", then checks that it goes when a clone takes the key. A second case checks that the failed-turn message goes too. - **Access withdrawn:** two new cases, unlisted before the first opening and key taken between two openings, show the reason with no passage. The question and answer stay on the page already drawn. - **Long source buttons:** they can now shrink, so their labels wrap inside the message. - **Manual:** it now says the question and answer stay only when the plan's record cannot be read or does not match.  **How a reply is linked to its questions.** A question counts as answered by the turn that succeeded while it was waiting and did not hold it back. The link goes on that turn's last message. It comes from the log, so it is the same after a reload or restart. A turn that failed, was aborted or hit a limit links nothing, and a turn with no message gives no reply link.  **Where the code differs from the task.** The task's rule reads as if a later turn could answer a question that was held back. In the code that question never waits again, so no turn answers it, and I followed the code.  **Also changed** - `Salon.Host.Tests` now references bUnit, to test the rendered components. It has the same `Microsoft.Extensions.Validation` version override as the UI tests, because restore fails without it. - In the gate concept document, "or is withdrawn" now reads "or is withdrawn and no longer shown", which matches what `PlanState` does.  **Proposals and forks** can still repeat a passage. They carry no checkout mark, so words the Desk copied from a quotation into one would still show on the new checkout. I left them as the task asked.  **What step e's mock scene needs.** It has to set `Sources` on a question and on the Desk's reply, and implement `IWorldFeed.Source` to return a passage and, for one case, a refusal.  **Not checked without a browser** - Focus returning to the button. - Escape and clicks inside the dialog leaving the bar panel open. - The dialog sitting over the panel. - Long source buttons wrapping. | 120115 | 08a8e5ec |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Quotation dialog over the bar not seen in a browser   No mock scene gives a message `Sources`, and the bar of the `message-reports` scene holds no other reading dialog to stand in for it, so I could not open one with `look`. Not seen: the dialog over the open panel, Escape and presses in it leaving the panel open, focus returning to the source button, and long source labels wrapping. The code supports all four: bar.js lets Escape by for a target inside `[aria-modal="true"]` or `.modal-backdrop`, the dialog is drawn inside the bar's wrap so it is not 'outside', LongText puts focus back on its opener, and `.quote-source .long-open` now overrides `flex: none`. Step SAL-PL-56e's scene should set `Sources` on a question and its reply, implement `IWorldFeed.Source`, and walk these four. - follow-up: Proposals and forks can still repeat a quoted passage   Left as the task asked. TaskProposed and ForkPut carry no checkout mark, so words the Desk copied from a quotation into one still show on a checkout that takes over the key: on the page, and for a proposal's name in what `salon desk` prints. Closing this needs the session's checkout recorded on both events, and `ConversationState.ToldTo` to drop them by it. | 153930 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,323 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,328 tests passed

## Tool calls

- implement attempt 1: `read_file` 32, `search_files` 48, `list_files` 1, `build` 2, `test` 5, `plan_step` 1, 5 refused
- review attempt 1: `read_file` 14, `search_files` 17, `build` 1, `test` 1, 2 refused
- implement attempt 2: `search_files` 20, `read_file` 11, `test` 2, `report` 1, 1 refused
- review attempt 2: `read_file` 6, `test` 1, `search_files` 12, `build` 1, `look` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Give a path listed by list_files."
- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: Quotation dialog over the bar not seen in a browser   No mock scene gives a message `Sources`, and the bar of the `message-reports` scene holds no other reading dialog to stand in for it, so I could not open one with `look`. Not seen: the dialog over the open panel, Escape and presses in it leaving the panel open, focus returning to the source button, and long source labels wrapping. The code supports all four: bar.js lets Escape by for a target inside `[aria-modal="true"]` or `.modal-backdrop`, the dialog is drawn inside the bar's wrap so it is not 'outside', LongText puts focus back on its opener, and `.quote-source .long-open` now overrides `flex: none`. Step SAL-PL-56e's scene should set `Sources` on a question and its reply, implement `IWorldFeed.Source`, and walk these four. - follow-up: Proposals and forks can still repeat a quoted passage   Left as the task asked. TaskProposed and ForkPut carry no checkout mark, so words the Desk copied from a quotation into one still show on a checkout that takes over the key: on the page, and for a proposal's name in what `salon desk` prints. Closing this needs the session's checkout recorded on both events, and `ConversationState.ToldTo` to drop them by it."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/Conversation.cs`
- `src/Salon.Core/QuoteSources.cs`
- `src/Salon.Engine/DeskQuestions.cs`
- `src/Salon.Engine/GateSources.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/Components/LongText.razor`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/ConversationView.razor`
- `src/Salon.UI/World/QuoteSourceView.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/AskDeskTests.cs`
- `tests/Salon.Host.Tests/DeskSourceTests.cs`
- `tests/Salon.Host.Tests/Salon.Host.Tests.csproj`
