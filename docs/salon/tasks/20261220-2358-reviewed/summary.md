---
task: 20261220-2358-reviewed
address: SAL-TK-636
workflow: reviewed
steps: SAL-PL-57a
stopped: reviewed
started: 2026-12-20T12:58:42Z
ended: 2026-12-20T13:17:31Z
branch: sal/tk-636
base: 30845631a0521b6480a5c745e8a87640bd12e51e
tokens: 490976
by-model: claude-opus-5-5=142610, claude-sonnet-5-5=205756
budget: 0
---

# Task 20261220-2358-reviewed

## Task

> Build the shared form of reference and use it to keep, and tell the Desk, which attempt a quoted account came from.
>
> Read first: `docs/salon/concepts/SAL-CN-16-reference.md` (the form, the order of its reports and its links; it governs this step), then "Decided" and "The author's choices" in `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md`. Later steps build on this one: 57b reads task logs with your reading, 57c records full references to `StepStarted`, 57d opens the origins. They may add no reference type, so make the form and its reading general: any task or plan record, with the kind of record the link expects. Do not build their parts (`step_evidence`, buttons, dialogs).
>
> ## Where the code stands
> - `src/Salon.Core/QuoteSources.cs`: `QuoteReference`, `QuoteRecord`, `QuoteRefusal`, `ForSending`, `ForReading`, `Evidence`, `NotSent`, `NotRead`. The template is `src/Salon.Core/Texts/quoted-evidence.md`.
> - `src/Salon.Core/GateQuotes.cs`: `GateQuote`. `src/Salon.Core/PlanRun.cs`: `GateQuoted`. `src/Salon.Core/PlanView.cs`: `PlanLandingView.Record`, `Checkout`, `ReferenceTo`.
> - `src/Salon.Engine/GateQuoting.cs`: `SaidBy` finds the `StepFinished` and returns only its words; `Account` joins several tasks' words under `**<task>**` headings; `TasksOf` finds a step's tasks, also for a step of another plan.
> - `src/Salon.Engine/GateSources.cs`: `CheckoutOf`, and `Resolve`, which checks key and checkout. `DeskQuestions.Accept` repeats those checks under the plan log's lock; `DeskQuestions.Delivering` supplies `Evidence`.
> - `src/Salon.Engine/TaskArchive.cs`: `Identity` (hash of the first line), `Saved`, `Events`. `src/Salon.Engine/PlanLog.cs` has no identity.
> - `src/Salon.Host/FolderTaskFeed.cs`, about line 664, puts `Checkout` on the landing after `PlanView.Of`. The plan log's identity has to reach `ReferenceTo` in the same way.
> - `src/Salon.Mock/MockWorld.cs`: `AskDeskAsync`, `Question`, `Askable`.
>
> ## What is wanted
> 1. **The form and its reading.** One reference type in Core with the concept's fields. Engine resolves it against the checkout listed under the key and reports, first failure first: unknown repository, another checkout, unreadable, replaced, missing. A log that is not there is missing, not replaced. A record of another kind than the link names is missing. Check the holder before it is used as a folder name, as `GateSources` and `TaskArchive` do. A citation is written `SAL-TK-632#41`, with the task's address where it has one; nothing resolves a citation.
> 2. **Log identity.** `PlanLog` gives its identity as `TaskArchive.Identity` does; share the hashing rather than copying it.
> 3. **`QuoteReference`.** It gains the plan log's identity as an optional field, so a reference in an older conversation log still reads and resolves as before. The page's new references carry it. `ForSending` (inside the lock in `Accept`) and `ForReading` both refuse a replaced plan log. That is a new refusal, with its own words in both `NotSent` and `NotRead`: the existing `QuoteRefusal.Replaced` means that the landing was quoted again.
> 4. **Recording.** Each `account of` quotation in `GateQuoted` gets an optional field: a reference to the `StepFinished` of every account quoted, one for each task. Repository key and checkout are left out there, and `GateQuoting` is not given the key. They are filled in as the log is read. The quoted words do not change, and `GateQuoting` still throws nothing.
> 5. **Origins.** Core gives a quotation's origins; Engine gathers the logs it needs.
>    - Recorded references where there are any. The step and attempt are read from the `StepFinished` record. Each reference answers for itself, so one that does not resolve is reported and the others are still given.
>    - For an older quotation, the one finish of the step's tasks whose words match the passage, marked as matched by words. `SaidBy` trims the words it quotes. Where `Left` is above nought, match by the passage's start.
>    - None, with the reason, where two finishes match, none matches, the quotation is of another kind, or a reference does not resolve. An older passage that joins several tasks' accounts matches no single finish, so it has none. Never guess, and never offer the latest attempt instead.
> 6. **The Desk.** `QuoteSources.Evidence` and its template tell the Desk each origin (task, step, attempt, citation, and whether it was matched by words), or why there is none. Give it no other content of the task's log. Do not mention `step_evidence`, which does not exist yet.
>
> ## Take care
> - `GateQuote` is a record compared by value. A list field compares by reference, so quotations read afresh could seem changed at each look of the feed. Check how `FolderTaskFeed` and the views compare landings, and keep equality by content.
> - Take the identity and the events so that they belong to the same log.
> - The step's line names Core, Engine, Host and Mock. `src/Salon.UI` also uses `QuoteReference` (`QuestionDrafts`, `QuoteSourceView.razor`); an optional field should let it compile and work unchanged.
> - The mock compares `ReferenceTo(...)` with the reference it was sent, so both must carry the same identity. The mock's landing scenes must still work.
>
> ## Tests
> First-tier tests, with the simulated repository and real task and plan logs; no new process test and no live provider. Extend `GateSourceTests`, `GateQuoteTests` and `DeskQuestionTests` in `tests/Salon.Engine.Tests`, and the Core and Host tests where they fit. Cover:
> - a replaced, a missing and an unreadable record, each reported as such;
> - an older `QuoteReference` without the identity still read;
> - a replaced plan log refused, at sending and at reading, in words apart from those for a landing quoted again;
> - two attempts with the same words: the recorded origin names the right one, and an older quotation gets none;
> - a step built by two tasks: one reference for each;
> - an older plan log with no origins: read without error, and matched by words where one finish holds them, also for a cut passage;
> - a later attempt made after the quotation: the recorded origin still names the earlier one;
> - what the Desk is told with origins, with a match by words, and with none.
>
> ## Documents
> - `docs/salon/concepts/SAL-CN-10-gate.md`: the recorded origins of an account, and the log's identity in a quotation's exact identity.
> - `docs/salon/manual/server.md`, "A question about a quoted passage": what the Desk is given, the refusals, and what the conversation's log keeps.
> - `docs/salon/manual/page.md`, "Ask about a landing": the replaced plan log among the reasons why a quotation cannot be read, and among the cases where the question and the answer stay.
> - `docs/salon/concepts/SAL-CN-16-reference.md`: remove the "Not built yet" line.
> - `docs/salon/README.md`: add SAL-CN-15 (`SAL-CN-15-pause.md`) and SAL-CN-16 to the table of concepts.
>
> ## Done when
> A newly quoted account carries references that resolve to the finishes it was taken from, a question about it tells the Desk those origins or why there are none, older logs and references read as before, the tests above pass with the repository's usual checks, and the five documents agree with the code. In the final message, say what was not tested and any place where the concept and the code could not be made to agree.
>
> The step's line, as the user approved it: **Record references and account origins.** `src/Salon.Core` defines the one reference of `docs/salon/concepts/SAL-CN-16-reference.md` and its reading from values, and `src/Salon.Engine` reads a task's or plan's log for a reference, checking repository and checkout as `GateSources` does. `PlanLog` gives its identity as `TaskArchive.Identity` does. A new `QuoteReference` carries the plan log's identity, an older one is still read, and a replaced plan log is refused in words apart from those for a landing quoted again. `GateQuoting` records, as an optional field of each `account of` quotation in `GateQuoted`, a reference to the `StepFinished` of every account quoted. Core also gives the origins of a quotation: the recorded references, or for an older quotation the one finish of the step's tasks whose recorded words match, marked as matched by words; a cut passage is matched by its start. No origin is given where two finishes match or none does, for another kind of quotation, or where a reference does not resolve, and the answer says which. A question about a quotation tells the Desk the origins, or why there are none (`QuoteSources.Evidence` and its template). The step changes `src/Salon.Core`, `src/Salon.Engine`, `src/Salon.Host` and `src/Salon.Mock`. Tests: a replaced, missing and unreadable record each reported as such, an older quotation reference still read, two attempts with the same words, a step built by two tasks, an older plan log with no origins, and a later attempt made after the quotation. Update `docs/salon/concepts/SAL-CN-10-gate.md`, "A question about a quoted passage" in `docs/salon/manual/server.md`, which says what the Desk is given, `docs/salon/manual/page.md`, "Ask about a landing", whose reasons why a quotation cannot be read, and when the question and the answer stay, gain the replaced plan log, and `docs/salon/concepts/SAL-CN-16-reference.md`, whose "Not built yet" line goes. Add SAL-CN-16, and the missing SAL-CN-15, to the table of concepts in `docs/salon/README.md`.
>
> This is step SAL-PL-57a of the plan in docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've finished SAL-PL-57a and am writing up the result now. The build passed, and the selected first-tier tests passed in every project that had matches.  **What was built** - **Reference form:** `RecordReference` and its reading are in `Salon.Core`, and `RecordReader` in `Salon.Engine` resolves a reference against a task's or plan's log. A caller that follows a position into a list says how many places the record holds. Only tests call `RecordReader` so far; 57b to 57d are its users. - **Log identity:** plan and task logs now share one hashing. A log's identity and its events come from the same read. - **Quotations:** new quotation references carry the plan log's identity, and a replaced plan log is refused in its own words. Older references read as before. - **Recording:** each quoted account now keeps one reference per task to the finish it was taken from. - **Desk:** a question about a quotation now tells the Desk the origins, or why there are none. - **Outside the step's listed folders:** one line in `src/Salon.UI/QuestionDrafts.cs`, so a quotation from a different log counts as a new one. - **Documents:** the five you listed are updated, and SAL-PL-57a is ticked in the plan.  **Choices you might want to change** - When matching an older quotation by its words, a missing log for any of the step's tasks means no origin is given, even if another finish matches. The missing log could hold a second match. - Matching looks at all successful author finishes, including ones made after the quotation. A later attempt with the same words therefore leaves an older quotation with no origin. - A task with no address is cited by its dated id.  **Not tested** - No live Desk, browser or mock-scene check, and I did not run the process-tier tests. - No test covers an older quotation whose step is in another plan. - No test covers an unreadable task log or workflow while matching by words, or an unreadable repository list in `RecordReader`. - The `QuestionDrafts` change has no test of its own.  I found no place where SAL-CN-16 and the code could not be made to agree. | 205756 | b781fcaf |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: "Matched by its words" line can be misread   `QuoteSources.Told` (src/Salon.Core/QuoteSources.cs) tells the Desk "Matched by its words, which salon did not record." The "which" reads as the words, but salon did record the words; it did not record the origin. Something like "Salon recorded no origin: matched by its words." says what is meant. The fact that it is a match is still told, so this need not hold the step. - follow-up: A missing task log is told as one that cannot be read   For an older quotation, `QuoteOrigins.Matched` (src/Salon.Core/QuoteOrigins.cs) gives `NoOrigin.Unreadable` also where a task of the step has no log at all (`Identity.Length == 0`), and the Desk is told that the log "cannot be read". SAL-CN-16 keeps missing and unreadable apart. Giving no origin there is right, since the absent log could hold a second match; only the reason is loose. SAL-PL-57d shows this reason to the person, so it is worth parting the two before then. Recorded references do report missing and unreadable apart. - follow-up: No test holds equality of quotations by content   `GateQuote.Equals` compares `TakenFrom` by content, and `PlanLandingView.Same`, which `FolderTaskFeed` uses, reaches it through `Quotes.SequenceEqual`. I read this and it is right. No test added here reads a landing with recorded origins twice and expects no change, so losing the override would make the feed report a change each time it reads the plan again, unseen. `GateSourceFeedTests` quotes no account with origins. - unverified: Origins of a step in another plan, and unreadable workflows   Read in the code but exercised by no test: matching an older quotation whose step is in another plan (`GateSources.OriginsOf` reads that plan's log), an unreadable task log or workflow while matching by words, and an unreadable repository list in `RecordReader`. The author says the same. The changed line in `QuestionDrafts.QuotedAnew` also has no test of a draft kept across a replaced plan log. | 285220 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `69C1F07D949D5FB8`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,389 tests passed

## Tool calls

- implement attempt 1: `read_file` 29, `search_files` 11, `list_files` 1, `build` 2, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 21, `test` 2, `search_files` 10, `build` 1, `look` 7, 4 refused

## Friction

- refused: review attempt 1: `read_file` refused 3 times: "This file has 5 part(s). Give part from 1."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: "Matched by its words" line can be misread   `QuoteSources.Told` (src/Salon.Core/QuoteSources.cs) tells the Desk "Matched by its words, which salon did not record." The "which" reads as the words, but salon did record the words; it did not record the origin. Something like "Salon recorded no origin: matched by its words." says what is meant. The fact that it is a match is still told, so this need not hold the step. - follow-up: A missing task log is told as one that cannot be read   For an older quotation, `QuoteOrigins.Matched` (src/Salon.Core/QuoteOrigins.cs) gives `NoOrigin.Unreadable` also where a task of the step has no log at all (`Identity.Length == 0`), and the Desk is told that the log "cannot be read". SAL-CN-16 keeps missing and unreadable apart. Giving no origin there is right, since the absent log could hold a second match; only the reason is loose. SAL-PL-57d shows this reason to the person, so it is worth parting the two before then. Recorded references do report missing and unreadable apart. - follow-up: No test holds equality of quotations by content   `GateQuote.Equals` compares `TakenFrom` by content, and `PlanLandingView.Same`, which `FolderTaskFeed` uses, reaches it through `Quotes.SequenceEqual`. I read this and it is right. No test added here reads a landing with recorded origins twice and expects no change, so losing the override would make the feed report a change each time it reads the plan again, unseen. `GateSourceFeedTests` quotes no account with origins. - unverified: Origins of a step in another plan, and unreadable workflows   Read in the code but exercised by no test: matching an older quotation whose step is in another plan (`GateSources.OriginsOf` reads that plan's log), an unreadable task log or workflow while matching by words, and an unreadable repository list in `RecordReader`. The author says the same. The changed line in `QuestionDrafts.QuotedAnew` also has no test of a draft kept across a replaced plan log."

## Files reported changed

- `docs/salon/README.md`
- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/concepts/SAL-CN-16-reference.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `src/Salon.Core/GateQuotes.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Core/QuoteOrigins.cs`
- `src/Salon.Core/QuoteSources.cs`
- `src/Salon.Core/RecordReferences.cs`
- `src/Salon.Core/Texts/quoted-evidence.md`
- `src/Salon.Engine/DeskQuestions.cs`
- `src/Salon.Engine/EventStore.cs`
- `src/Salon.Engine/GateQuoting.cs`
- `src/Salon.Engine/GateSources.cs`
- `src/Salon.Engine/LogIdentity.cs`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Engine/RecordReader.cs`
- `src/Salon.Engine/TaskArchive.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/QuestionDrafts.cs`
- `tests/Salon.Engine.Tests/DeskQuestionTests.cs`
- `tests/Salon.Engine.Tests/GateQuoteTests.cs`
- `tests/Salon.Engine.Tests/GateSourceTests.cs`
- `tests/Salon.Host.Tests/GateSourceFeedTests.cs`
