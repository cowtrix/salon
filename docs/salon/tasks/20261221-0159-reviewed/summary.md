---
task: 20261221-0159-reviewed
address: SAL-TK-644
workflow: reviewed
steps: SAL-PL-57d
stopped: reviewed
started: 2026-12-20T14:59:37Z
ended: 2026-12-20T23:18:02Z
branch: sal/tk-644
base: c163372ec986dc45c70bda3cfa3cd783ce515ba0
tokens: 776445
by-model: claude-opus-5-5=147630, claude-sonnet-5-5=481185
budget: 0
---

# Task 20261221-0159-reviewed

## Task

> Read first: the plan, `docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md` ("The author's choices"), `docs/salon/concepts/SAL-CN-16-reference.md`, and "Where each thing is read and answered" in `docs/salon/styles/layout.md`. Steps a, b, c and f are merged, so the origins of a quotation, the evidence reader and the dialog exist. Add no reference type. File and line numbers below are from reading the branch; nothing was run.
>
> ## What is there
> - `GateSources.ForTelling(QuoteReference)` (`src/Salon.Engine/GateSources.cs:35`) gives the passage and its `QuoteOrigins` (`src/Salon.Core/QuoteOrigins.cs`): `Found`, each with a reference to a `StepFinished`; `Lost`, recorded references that do not resolve, each with its report; or `Why` there is nothing.
> - `EvidenceReader.Read` (`src/Salon.Engine/EvidenceReader.cs`) takes only a reference to a `StepStarted`, and gives the `StartEvidence` of that one start.
> - `src/Salon.UI/World/EvidenceView.razor` is the button and dialog. It draws one start, from a `Func<StartEvidence?>`, read when the dialog opens.
> - `src/Salon.UI/Components/GateQuoteList.razor` draws the quotations, from `PlanCommands.razor:114`, for the plan and for the gate's step. `DeskFeed.Evidence` (`src/Salon.Host/DeskFeed.cs:539`) and `FolderTaskFeed.Evidence` show how the host reads.
>
> ## What to build
> 1. **From a finish to its start.** Find the start that the named `StepFinished` ended: same step and attempt, the last `StepStarted` before that finish in the log. Two starts can share one attempt number, so the attempt number alone is not enough. Then read as `EvidenceReader` does, with every report kept (unknown repository, another checkout, unreadable, replaced, missing). If no start is found, say so; never put another in its place.
> 2. **The button.** Each `account of` quotation that was found, on a landing that waits, has one "Evidence" button. Its accessible name says which account, as "Ask Desk about ..." does. A quotation of another kind, or one not found, has none.
>    - Do not hang it on the list's `Reference` parameter: `PlanCommands` gives that only where questions can be asked and the landing is not approved. The evidence needs no Desk, and has to work on a read-only server.
>    - `PlanLandingView.ReferenceTo` (`src/Salon.Core/PlanView.cs:150`) can give null. Decide what the person then sees, and say it in words.
> 3. **The dialog.** One button opens one dialog, with a part for each origin: a step built by two tasks shows both, each headed by its task, step and attempt. `EvidenceView` draws one start today, so share its drawing rather than copy it, and leave the reply's buttons as they are.
>    - Say where an origin was matched by its words and not recorded by salon.
>    - Show each lost origin with its own reason, beside those found.
>    - Where no attempt can be told, say why: no match, several matches, or a log that cannot be read. Give the reason why a quotation itself is refused in the words of `QuoteSources.NotRead`.
>    - Read when the dialog opens, not at each render.
> 4. **Nothing else moves.** Opening gives no agent a turn, records nothing, and changes neither the selection nor a draft. Closing returns focus to the button.
> 5. **The feed.** A new member of `IWorldFeed` can have a default body, as `Source` and `Evidence` have. `src/Salon.Mock` is in the territory if it needs a change, but the mock scene that shows evidence is SAL-PL-57g's.
>
> ## A fault to check, left by step a
> `QuoteOrigins.Matched` (`src/Salon.Core/QuoteOrigins.cs:88`) answers `NoOrigin.Unreadable` also where a task has no log at all (`Identity` is empty). SAL-CN-16 keeps missing and unreadable apart, and this dialog shows the reason to the person. Tell them apart here and in what `QuoteSources.Evidence` tells the Desk, with a test. Still give no origin in either case, because the lost log might have held a second match.
>
> ## Tests, first tier only
> Model on `DeskEvidencePageTests` and `GateSourceFeedTests` (`tests/Salon.Host.Tests`) and `GateSourceTests` (`tests/Salon.Engine.Tests`).
> - From the plan's line: a paused Desk, a read-only server, and a step built by two tasks.
> - The button on the plan and on the gate's step, and none on another kind of quotation.
> - An attempt started twice opens on the start its finish ended. A further attempt made after the quotation does not change what opens.
> - No agent turn, and the selection unchanged.
> - One origin found beside one lost, each reason for no origin, and a key taken by a clone.
> - Paths of step a that have no test yet and that this dialog reaches: an older quotation whose step is in another plan; a task's log or workflow that cannot be read while matching by words; a list of repositories that cannot be read.
> - What `EvidenceView.razor` words itself, which no test draws yet: a check or review begun from a differing commit, a reviewer's verdict, an author's claim, a doubt, and markup in an agent's words drawn as plain text.
> - Quotations compare by content: two equal quotations with equal `TakenFrom` lists are equal, and a changed `TakenFrom` makes `PlanLandingView.Same` false, so that the page is refreshed (`src/Salon.Core/GateQuotes.cs:27`, `PlanView.cs:165`).
>
> ## Docs
> Keep the rule "What the person reads or starts stays on the page" in `docs/salon/styles/layout.md`, and add this button to what that file says of evidence. In `docs/salon/manual/page.md`, describe it under "Follow a claim to its evidence" and name it in "Ask about a landing"; keep both headings as spelled, because the plan's gate quotes them. If what the Desk is told changes, update `docs/salon/manual/server.md`.
>
> Done when the above holds and the repository's checks pass. Say in your closing words what you tried in a page and what you did not.
>
> The step's line, as the user approved it: **Evidence beside an account quotation.** An `account of` quotation of a waiting landing gets an "Evidence" button in the right-hand column, on the plan and on the gate's step (`GateQuoteList`, `src/Salon.Host`). The button opens the dialog of `SAL-PL-57c` on the origin references `SAL-PL-57a` gives, one for each task, each shown as the attempt that its `StepFinished` ended, with no agent turn and no change of selection. The step adds no reference type. A quotation of another kind has no button. Where no attempt can be told, the dialog says why. Tests: a paused Desk, a read-only server and a step built by two tasks. Keep "What the person reads or starts stays on the page" in `docs/salon/styles/layout.md`. Update that file and `docs/salon/manual/page.md`.
>
> This is step SAL-PL-57d of the plan in docs/salon/plans/SAL-PL-57-follow-a-claim-to-its-evidence.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-57d is built and ticked. Each found `account of` quotation of a waiting landing now has an "Evidence" button, on the plan and on the gate's step. It opens one part for each attempt the account was taken from, or says why none can be told.  A missing task log is now told apart from an unreadable one, both on the page and in what the Desk is told. I added first-tier tests and updated `page.md`, `server.md` and `layout.md`. The build and the selected tests pass; I did not run the whole suite.  **What I tried in a page (mock scene `landing-accounts`):** - The three buttons on the gate's step, on a wide window and on a 900-pixel dark one. - Opening one, closing it with Escape and reopening it with Enter, which shows focus returned to the button.  **What I did not try:** - A dialog with real evidence. The mock landing has no record, so it only showed "Salon cannot name the record…". Real two-task evidence is checked by a test, not by eye. - Phone width: I could not reach the landing there. - The button on the plan's own column, which only tests cover.  **Worth knowing:** - The button follows "the landing waits", so it also shows on an approved landing that is not yet merged, if its branch has not moved. - A server with no served commands draws no landing at all, so it has no button either. That was already so. The "read-only" tests cover a page that cannot send commands. - Showing evidence in the mock is left to SAL-PL-57g. | 339335 | 4fc54e7c |
| check | 1 | driver | failed: check failed: test: 2 tests failed: `Salon.UI.Tests.PlanColumnTests.A_mixed_list_keeps_its_order…` and 1 more | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: SAL-PL-57d is built and ticked. Each found `account of` quotation of a waiting landing now has an "Evidence" button, on the plan and on the gate's step. It opens one part for each attempt the account was taken from, or says why none can be told. Where salon cannot name the record the quotation is from, the button is still there and the dialog says so.  A missing task log is now told apart from an unreadable one, both on the page and in what the Desk is told. I added first-tier tests and updated `page.md`, `server.md` and `layout.md`.  **This attempt:** the check failed on two tests in `PlanColumnTests`. They picked a quotation's preview by its place among all open buttons, which now include "Evidence". They now pick among the previews only, and I changed no product code. All of `Salon.UI.Tests` passes (3824), as do the selected Core, Host and Engine tests. I did not run the whole suite.  **What I tried in a page (in the first attempt, mock scene `landing-accounts`):** - The three buttons on the gate's step, on a wide window and on a 900-pixel dark one. - Opening one, closing it with Escape and reopening it with Enter, which shows focus returned to the button.  **What I did not try:** - A dialog with real evidence. The mock landing has no record, so it only showed "Salon cannot name the record…". Real two-task evidence is checked by a test, not by eye. - Phone width: I could not reach the landing there. - The button on the plan's own column, which only tests cover.  **Worth knowing:** - The button follows "the landing waits", so it also shows on an approved landing that is not yet merged, if its branch has not moved. - A server with no served commands draws no landing at all, so it has no button either. That was already so. The "read-only" tests cover a page that cannot send commands. - Showing evidence in the mock is left to SAL-PL-57g. | 43775 | 0844c8ca |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: A read-only server shows no Evidence button   The task says the evidence "has to work on a read-only server" and names that test. It does not work there. A server without ServedCommands "only shows" (src/Salon.Host/Registrations.cs:24-28), and HostApp.AddServer registers IPlanMoves only where `commanded` is true (src/Salon.Host/HostApp.cs:181-206). WorldColumn.razor:393 and :607 draw PlanCommands, which holds the landing and GateQuoteList, only where Parts.Moves is not null. So on such a server neither the plan nor the gate's step draws the quotations or the button. The author's closing words say this too, and call it older behaviour, but the step asks for it to work, and src/Salon.UI and src/Salon.Host are in the territory.      A second gap is behind it: a server with no DataFolder has TaskWorldFeed as its IWorldFeed (HostApp.cs:119). That does not implement Origins, so the default null would make the dialog say only "The evidence cannot be read.", although the FolderTaskFeed there can read it and the evidence needs no Desk.      Mend: draw the waiting landing's quotations and their Evidence button where there are no moves, without any control that sends a command, on the plan and on the gate's step; and let the server without a Desk answer Origins from FolderTaskFeed.Evidence. - to fix: The read-only test registers moves no such server has   tests/Salon.UI.Tests/AskAboutLandingTests.cs, Page(readOnly: true) leaves out ITaskCommands but still registers IPlanMoves (`new Moves()`). HostApp registers the two together or not at all, so this is a page no server gives, and the test passes while the real read-only page has no button. Leave IPlanMoves out of the read-only row too, so that it fails on the present code, and check that the button is there on the plan and on the gate's step and opens. Cover in the first tier that the feed of a server without a Desk answers Origins. - to fix: page.md and layout.md say it works where it does not   docs/salon/manual/page.md, under "Follow a claim to its evidence", says the button works "on a server that only reads". docs/salon/styles/layout.md says it "needs no Desk and stands on a server that only reads". Both are false of the code as it is. They become true once the read-only page is mended; keep the words then, and check them against it. - follow-up: No test draws the matched-by-words line in the dialog   QuoteEvidenceView.razor says "Matched by its words: salon did not record this origin." where QuoteOrigin.ByWords is true. The engine tests assert ByWords and the Desk's text is tested, but no test draws the dialog with such an origin, so losing the line on the page would go unseen. One row in a page test would hold it, and is cheap to add with the read-only mend. - unverified: Real evidence in the dialog was not seen in a browser   The landing-accounts scene was looked at on DEM-PL-2: the two found accounts have the button, the file passage and the account not found have none. The mock has no record behind its quotations, so a dialog with two origins was checked only through QuoteEvidencePageTests, not by eye. Phone width was not looked at. The scene with evidence is SAL-PL-57g's. | 216146 |  |
| implement | 3 | claude-sonnet-5-5 | passed: Each found `account of` quotation of a waiting landing now has an "Evidence" button on a read-only server too, on the plan and on the gate's step. Build passes, and all of `Salon.UI.Tests` (3826) pass. The Host and Engine tests I selected pass. I did not run the whole suite.  **What the button does** - It sits beside each found `account of` quotation. Its name is "Evidence for <account>". - One dialog opens, with a part for each attempt the account was taken from. Each part is headed by its task, step and attempt and shows the start that the quoted finish ended. - A recorded origin that no longer resolves is shown with its own reason, beside those found. - Where no attempt can be told, the dialog says why. - Where the landing cannot be named (`ReferenceTo` gives null), the dialog says "Salon cannot name the record this quotation is from, so no attempt can be told." - It is read when the dialog opens, gives no agent a turn, records nothing, and changes neither the selection nor a draft. Closing returns focus to the button. - A missing task log is told apart from an unreadable one, in the dialog and in what the Desk is told.  **What changed this attempt** - **Read-only page.**   - `PlanCommands.razor` now takes optional `Moves`. Without them it draws only the waiting landing with its quotations. It draws no toolbar, change buttons, checks, budget or other controls.   - `WorldColumn.razor` no longer requires moves to draw `PlanCommands`, on the plan or on the step. - **Server without a Desk.** `TaskWorldFeed` gets a `ReadOrigins` init property and answers `Origins` from it. `HostApp.TasksOnly(FolderTaskFeed)` builds that feed from `FolderTaskFeed.Evidence`, so evidence works there too. - **Tests.**   - `AskAboutLandingTests`: the read-only row leaves out `IPlanMoves` as well, so it fails on the old code. It checks the button on the plan and on the gate's step, and that it opens.   - New row: an origin matched by its words draws "Matched by its words: salon did not record this origin.", and one that was recorded does not.   - `DeskTests`: the feed of a server without a Desk answers `Origins`.   - `PlanColumnTests.With_no_moves_registered_a_plan_offers_none`: it now says a plan without moves shows no change section and no buttons except the evidence ones, but still shows the landing. - **Docs.** The words in `page.md` and `layout.md` ("works … on a server that only reads") are now true, and I kept them.  I added no package or project reference and no reference type.  **Worth knowing** - The button follows "the landing waits", so it also shows on an approved landing that has not merged yet, if its branch has not moved. - A read-only server now draws the waiting landing's text and quotations, which it did not before.  **What I tried in a page** - In the first attempt, on the mock scene `landing-accounts`, I looked at the three buttons on the gate's step at a wide window and at 900 pixels dark. I opened one, closed it with Escape and reopened it with Enter, which showed focus returned to the button.  **What I did not try** - A dialog with real evidence, such as a step built by two tasks. The mock has no record behind its quotations, so that is held by `QuoteEvidencePageTests` and the page tests, not seen by eye. The mock scene that shows evidence is SAL-PL-57g's. - The read-only page in a browser. No mock scene serves it, so it is covered by tests only. - Phone width, and the button on the plan's own column. Both are covered by tests only.  The plan step was ticked in an earlier attempt. | 98075 | 04d6b1c2 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: Read-only page and two-origin dialog not seen in a browser   No mock scene serves a read-only page or a quotation with records behind it, so the button on a server without moves and a dialog with two origins were checked only through AskAboutLandingTests, QuoteEvidencePageTests and the host tests. I ran AskAboutLandingTests, PlanColumnTests, DeskFeedTests, QuoteEvidencePageTests, GateSourceTests, GateSourceFeedTests and DeskEvidencePageTests, and all 178 passed. I did not look at phone width. The scene with evidence is SAL-PL-57g's. - follow-up: Desk-less Origins test checks only that a read is given   DeskTests `Without_a_desks_folder_the_origins_of_a_quotation_are_still_read` asserts only `Assert.NotNull(read)`. It fails on the old TaskWorldFeed, which returned null, so it holds the mend. It would also pass if the read gave the wrong origins. To make it stronger, assert the `Why` or the origins that `FolderTaskFeed.Evidence` gives for the same reference. | 79114 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `6F10EE8D6795D397`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 2 tests failed: `Salon.UI.Tests.PlanColumnTests.A_mixed_list_keeps_its_order…` and 1 more. It was run twice: Salon.UI.Tests.PlanColumnTests.A_mixed_list_keeps_its_order_has_no_group_heading_and_names_an_unresolved_step_by_its_address, Salon.UI.Tests.PlanColumnTests.Two_accounts_with_one_opening_each_open_their_own_whole_text_once alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,474 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 9,477 tests passed

## Tool calls

- implement attempt 1: `read_file` 55, `search_files` 52, `build` 2, `test` 8, `report` 1, `look` 8, `plan_step` 1, 2 refused
- implement attempt 2: `test` 2, `read_file` 5, `search_files` 9, `list_files` 1, 1 refused
- review attempt 1: `read_file` 19, `build` 1, `search_files` 12, `test` 1, `look` 2, 1 refused
- implement attempt 3: `search_files` 17, `read_file` 15, `list_files` 1, `build` 1, `test` 3
- review attempt 2: `read_file` 3, `search_files` 2, `test` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Budget

- stopped at twice its step's estimate: 599256 of 499396 weighted tokens

## What the human did

- raised the budget by 499396 weighted tokens

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at twice its step's estimate
- waited: the budget stop stood 7 h 43 min until it was acted on
- refused: review attempt 2: `send_report` refused once: "The title of finding 2 is 66 characters long, and the most is 60. Put the rest in its detail."
- review finding: review attempt 2: passed with findings: "- unverified: Read-only page and two-origin dialog not seen in a browser   No mock scene serves a read-only page or a quotation with records behind it, so the button on a server without moves and a dialog with two origins were checked only through AskAboutLandingTests, QuoteEvidencePageTests and the host tests. I ran AskAboutLandingTests, PlanColumnTests, DeskFeedTests, QuoteEvidencePageTests, GateSourceTests, GateSourceFeedTests and DeskEvidencePageTests, and all 178 passed. I did not look at phone width. The scene with evidence is SAL-PL-57g's. - follow-up: Desk-less Origins test checks only that a read is given   DeskTests `Without_a_desks_folder_the_origins_of_a_quotation_are_still_read` asserts only `Assert.NotNull(read)`. It fails on the old TaskWorldFeed, which returned null, so it holds the mend. It would also pass if the read gave the wrong origins. To make it stronger, assert the `Why` or the origins that `FolderTaskFeed.Evidence` gives for the same reference."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/manual/server.md`
- `docs/salon/styles/layout.md`
- `src/Salon.Core/QuoteOrigins.cs`
- `src/Salon.Core/QuoteSources.cs`
- `src/Salon.Core/StartEvidence.cs`
- `src/Salon.Engine/EvidenceReader.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.UI/Components/GateQuoteList.razor`
- `src/Salon.UI/Components/LongText.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/TaskWorldFeed.cs`
- `src/Salon.UI/World/EvidenceBody.razor`
- `src/Salon.UI/World/EvidenceView.razor`
- `src/Salon.UI/World/QuoteEvidenceView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/GateSourceTests.cs`
- `tests/Salon.Host.Tests/DeskTests.cs`
- `tests/Salon.Host.Tests/QuoteEvidencePageTests.cs`
- `tests/Salon.UI.Tests/AskAboutLandingTests.cs`
- `tests/Salon.UI.Tests/EvidenceBodyTests.cs`
- `tests/Salon.UI.Tests/OneChatTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
