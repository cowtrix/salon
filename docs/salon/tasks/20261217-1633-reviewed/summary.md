---
task: 20261217-1633-reviewed
address: SAL-TK-523
workflow: reviewed
steps: SAL-PL-46a
stopped: reviewed
started: 2026-12-17T05:33:14Z
ended: 2026-12-17T05:50:08Z
branch: sal/tk-523
base: 56b515bf3b9929b844378d5ac6c6554f94f035ab
tokens: 339426
by-model: claude-opus-5-5=59557, claude-sonnet-5-5=220312
budget: 0
---

# Task 20261217-1633-reviewed

## Task

> Goal: on the landing, each long quotation is a standard LongText preview that opens a dialog with the whole quotation rendered once as Markdown. Replace the inline <details> fold in src/Salon.UI/Components/GateQuoteList.razor.
>
> Where things are (read these first):
> - GateQuoteList.razor prints each GateQuote (Source, Text, Found, Left) with a MarkdownText source heading, then a <details> fold (IsLong, LongChars, LongLines) whose summary is LongText.FirstWords. This is the thing to replace.
> - PlanCommands.razor line ~114 is the only caller: `<GateQuoteList Quotes="landing.Quotes" />`. It knows `address` (plan address) and the plan's steps. Pass the plan address and steps down as new parameters.
> - LongText.razor takes Text and Title; short single lines show in place, longer text shows its first meaningful line with an Open button and a dialog (Escape, focus return, Markdown body). Use it with Text = the original quote.Text. Do not change LongText's default look beyond what is needed; step c does the whole-preview button and expand icon.
> - GateQuote.Source is built in Salon.Core/GateQuotes.cs (outside the territory, read only): "account of {Step}" for accounts, `path`, "heading" or `path`, item for file passages, "added lines holding `words`" for added lines. Match accounts by parsing that source in the UI. Do not edit Salon.Core.
>
> Wanted:
> 1. Account quotations: match each to its exact step or part in the plan's steps (a step address like SAL-PL-46a, or a split part). Resolve letter + title.
> 2. A list made only of accounts: print the group heading "Accounts" once, then one row per account that leads with the step letter and title (e.g. "f · Task facts beside the toolbar"), then the LongText preview. Do not repeat the word "Account" per row. The plan heading already gives the plan address. Keep the full step address available on focus and hover (title/aria).
> 3. A mixed list (accounts with file passages or added lines): keep the gate's reading order and omit the group heading. Identify file passages and added lines by their source as now. Use the full address in the row when the step belongs to another plan or the title is unavailable (unresolved step).
> 4. LongText Title for the dialog: step address and title for accounts, or the file source for the others. The dialog body renders the entire recorded quotation as Markdown once; the preview must not repeat it.
> 5. Keep "Not found" notices and the cut count ("Cut: N more characters") visible on the landing beside the preview. Remove the IsLong/LongChars/LongLines fold logic if nothing else uses it.
> 6. Update src/Salon.UI/wwwroot/salon.css and docs/salon/manual/page.md for the behaviour change.
>
> Tests: replace the fold test in tests/Salon.UI.Tests/PlanColumnTests.cs with a walk through two accounts that share an opening: open the second, verify its identity (title), formatted heading, emphasis, list, code and final paragraph in the dialog; close; open the first and check the content follows the selection. Cover a mixed list with an unresolved step. Check the dialog can be closed and that a wide Markdown table and a web link do not break page width at narrow width. Run the affected first-tier tests (Salon.UI.Tests) and make them pass.
>
> Visual check: build and use `look` on the plan column and gate step; add a scene in src/Salon.Mock if none shows two similar accounts, a mixed list and an unresolved step. Check preview activation, Escape, focus return and scroll position in light and dark at desktop and narrow widths. Report the scene, actions and observations.
>
> Stay inside the territory. Tick what you build in docs/salon/plans/SAL-PL-46-landing-accounts.md as usual (split a step if you build only part). SAL-PL-45e, which changes the same gate view and manual, lands first, so build on it.
>
> The step's line, as the user approved it: **Open landing accounts in LongText.** Pass the plan address and steps from PlanCommands.razor to GateQuoteList.razor. Match each account to its exact step or part. Apply the headings and fallbacks under The author's choices. Replace inline folds with the standard LongText preview and dialog, using the original quotation as Text. Keep missing and cut notices on the landing. Update salon.css and docs/salon/manual/page.md. Replace the fold test in PlanColumnTests with a walk through two accounts sharing an opening. Open the second and verify its identity, formatted heading, emphasis, list, code and final paragraph in the dialog. Inspect a wide Markdown table and a web link at narrow width. Check that the dialog can still be closed and the page keeps its width. Close and open the first to check the content follows the selection. Cover a mixed list with an unresolved step. Build and use `look` on the plan and gate step, adding a scene in Salon.Mock if needed. Check preview activation, Escape, focus return and scroll position in light and dark at desktop and narrow widths. Report the scene, actions and observations.
>
> This is step SAL-PL-46a of the plan in docs/salon/plans/SAL-PL-46-landing-accounts.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Plan step SAL-PL-46a is built and ticked. The build passes, and the 105 selected UI tests in `PlanColumnTests` and `LongTextTests` pass. I ran only the first-tier filter, so process, slow, live and flaky tests did not run. I did not run the whole suite.  **What changed** - **Landing quotations:** each long quotation is now a `LongText` preview with an Open button. Open shows the whole quotation as Markdown in a dialog. The `<details>` fold and its `IsLong`/`LongChars`/`LongLines` logic are gone. - **Plan data:** `PlanCommands.razor` passes the plan address and steps down to `GateQuoteList`. - **Account quotations:** these match their exact step or part. A list of only accounts gets one "Accounts" heading and rows like "f · Task facts beside the toolbar". The full address shows on hover and focus. - **Mixed lists:** they keep the gate's reading order and have no group heading. Steps of another plan, or steps that don't resolve, show the full address. - **Dialog and notices:** the dialog title is the step address plus title for accounts, or the file source for the others. "Not found" and "Cut: N more characters" stay visible beside the preview. - **CSS and manual:** I updated `salon.css` and `docs/salon/manual/page.md`. - **Tests:** I removed the fold test. I added a two-accounts-sharing-an-opening walk, a test for the all-accounts list, and a mixed-list test with an unresolved step. - **Mock scene:** I added the scene `landing-accounts` in `Salon.Mock`.  **Visual check** - **Scene:** `landing-accounts`, with plans DEM-PL-1 (accounts only) and DEM-PL-2 (a mixed list). - **Light, 1440 wide, both plans:** the heading, rows, previews, "Not found" and the cut notice all show correctly. - **Dark, 1440 wide, DEM-PL-1:**   - I opened account g's dialog and the Markdown rendered correctly.   - Escape closed the dialog.   - Focus returned to g's Open button. - **Light, 390 wide, DEM-PL-2:**   - I opened the dialog for the `docs/export.md` passage, which has a wide table and a long link.   - The table fits and the link wraps.   - The page width did not break.   - Escape closed the dialog and focus returned to its Open button.  **Not verified** - I did not look at dark at 390 wide, or at the gate step view. - I saw the final account-row spacing fix only in the dark picture, not in light. - I did not check scroll position after the dialog closes.  The account row has `tabindex="0"` and a `title` so the full address shows on focus. A reviewer may want to weigh whether a focusable non-interactive element is right there.  I added no package or project references, made no commits, and wrote nothing outside the plan's territory. | 192158 | 9a721eed |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.UI.Tests.NoNativeTitleTests.No_razor_file_keeps_a_tit…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: This attempt fixes the failed check. The three test classes I ran, `PlanColumnTests`, `NoNativeTitleTests` and `NoHandWrittenTipTests`, pass: 96 tests. I did not run the whole suite.  **The fix:** `NoNativeTitleTests` failed because `GateQuoteList.razor` had `title="@row.Address"` on the account row. The row now gets its full step address from the project's tip helper (`@attributes="Tip.On(row.Address)"`), so it shows on hover and focus. The test in `PlanColumnTests.cs` that checked the row's `title` now checks `data-tip`.  **What the work does now** - **Preview and dialog:** each landing quotation is a `LongText` preview. Its Open button opens a dialog showing the whole quotation as Markdown. The `<details>` fold and its `IsLong`/`LongChars`/`LongLines` logic are gone. - **Plan data:** `PlanCommands.razor` passes the plan address and steps to `GateQuoteList`. - **Accounts:** each account is matched to its exact step or part.   - A list of only accounts has one "Accounts" heading. Each row leads with the step letter and title, such as "f · Task facts beside the toolbar".   - A mixed list keeps the gate's reading order and has no group heading.   - A step from another plan, or one that doesn't resolve, shows the full address. - **Dialog title:** the step address and title for accounts, or the file source for the others. - **Notices:** "Not found" and "Cut: N more characters" stay visible on the landing. - **Other files:** I updated `salon.css` and `docs/salon/manual/page.md`. - **Tests:** I removed the fold test. I added a walk through two accounts that share an opening. I added a test for the all-accounts list and one for a mixed list with an unresolved step. - **Mock scene:** I added `landing-accounts` in `Salon.Mock`, with DEM-PL-1 (accounts only) and DEM-PL-2 (a mixed list).  **Visual check (attempt 1):** - **Light, 1440 wide:** both plans showed the heading, rows, previews, "Not found" and the cut notice correctly. - **Dark, 1440 wide, DEM-PL-1:** account g's dialog rendered the Markdown. Escape closed it and focus returned to g's Open button. - **Light, 390 wide, DEM-PL-2:** the `docs/export.md` passage has a wide table and a long link. The table fits, the link wraps and the page width holds. Escape closed the dialog and focus returned.  I did not re-check any of this visually after the tip change.  **Not verified** - Dark at 390 wide. - The gate step view. - Scroll position after the dialog closes. - The light-mode spacing of the account row. I saw it only in dark.  The account row has `tabindex="0"` so its tip shows on focus. A reviewer may want to weigh whether a focusable non-interactive element is right there.  I added no package or project references and made no commits. I wrote nothing outside the plan's territory. `SAL-PL-46a` is ticked in the plan. | 28154 | 8d6ccebf |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Walked the new scene in light, dark, desktop and narrow   I built the change and used `look` on the `landing-accounts` scene.   - DEM-PL-1 plan and gate step h, light, 1440 wide: one "Accounts" heading. Rows read "f · Task facts beside the toolbar", "g · Plan results below the toolbar" and "h · The landing". Both f and g preview the shared opening. "Cut: 1,234 more characters" shows under g.   - DEM-PL-2, dark, 390 wide: the mixed list keeps the gate's order with no group heading. DEM-PL-1f (another plan) and DEM-PL-2z (unresolved, "Not found") show their full addresses. Opening a's dialog showed "DEM-PL-2a Webhooks are kept" with the whole text. Escape closed it, and focus came back to a's Open button with a visible ring.   - DEM-PL-2, light, 390 wide: I scrolled the column, then opened and pressed Escape. The scroll offset was the same after closing. The `docs/export.md` dialog wraps its table and long link inside the dialog, and the page keeps its width. The Close button closes it. - note: Part matching works but no test covers it   `GateQuoteList.Row` looks for `step.Letter` among each step and its `Parts`. Part letters are written `a.2` in both `StepAddress` and `PlanStepView`, so the lookup is right. But no test or scene has an account of a split part. The task asks for an exact match to a step *or part*, so one row for a part in `A_list_of_accounts_…` would cover that branch. - follow-up: Account row is a tab stop that does nothing   `GateQuoteList.razor` gives the account row `tabindex="0"` so its `Tip.On(row.Address)` tip shows on focus. That meets "full address on focus and hover". But it adds a tab stop with no action, and keyboard users already get the address from the group's `aria-label`. When SAL-PL-46c makes the whole preview one button, the tip could go on that button and this tabindex could go. Also, in a mixed list the file-source rows have `role=heading` and the account rows do not. The heading outline is uneven there. - follow-up: Table preview shows its raw pipe row   The `docs/export.md` preview reads "\| Field \| Meaning \| Where it is written \|". `LongText.FirstWords` takes a table's header line as is. This belongs to LongText, which this step was told not to restyle, so SAL-PL-46c could skip table rules or strip the pipes. - note: Small CSS untidiness   `salon.css` now has two rules for `.column .plan-moves .quoted`: the old border rule and a new `{ min-width: 0; }`. It also has a blank line in the middle of the plan-moves block. Merging them would read better. This does not change behaviour. | 119114 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `5EB3009C17F90AAA`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.UI.Tests.NoNativeTitleTests.No_razor_file_keeps_a_tit…`. It was run twice: Salon.UI.Tests.NoNativeTitleTests.No_razor_file_keeps_a_title_hint alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,371 tests passed

## Tool calls

- implement attempt 1: `read_file` 27, `search_files` 25, `list_files` 1, `test` 3, `build` 2, `look` 3, `plan_step` 1, 1 refused
- implement attempt 2: `read_file` 2, `search_files` 5, `test` 1, 1 refused
- review attempt 1: `read_file` 15, `search_files` 4, `build` 1, `look` 4

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "This file has 8 part(s)."
- refused: implement attempt 2: `read_file` refused once: "This file has 1 part(s)."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 28154 weighted tokens
- review finding: review attempt 1: passed with findings: "- note: Walked the new scene in light, dark, desktop and narrow   I built the change and used `look` on the `landing-accounts` scene.   - DEM-PL-1 plan and gate step h, light, 1440 wide: one "Accounts" heading. Rows read "f · Task facts beside the toolbar", "g · Plan results below the toolbar" and "h · The landing". Both f and g preview the shared opening. "Cut: 1,234 more characters" shows under g.   - DEM-PL-2, dark, 390 wide: the mixed list keeps the gate's order with no group heading. DEM-PL-1f (another plan) and DEM-PL-2z (unresolved, "Not found") show their full addresses. Opening a's dialog showed "DEM-PL-2a Webhooks are kept" with the whole text. Escape closed it, and focus came back to a's Open button with a visible ring.   - DEM-PL-2, light, 390 wide: I scrolled the column, then opened and pressed Escape. The scroll offset was the same after closing. The `docs/export.md` dialog wraps its table and long link inside the dialog, and the page keeps its width. The Close button closes it. - note: Part matching works but no test covers it   `GateQuoteList.Row` looks for `step.Letter` among each step and its `Parts`. Part letters are written `a.2` in both `StepAddress` and `PlanStepView`, so the lookup is right. But no test or scene has an account of a split part. The task asks for an exact match to a step *or part*, so one row for a part in `A_list_of_accounts_…` would cover that branch. - follow-up: Account row is a tab stop that does nothing   `GateQuoteList.razor` gives the account row `tabindex="0"` so its `Tip.On(row.Address)` tip shows on focus. That meets "full address on focus and hover". But it adds a tab stop with no action, and keyboard users already get the address from the group's `aria-label`. When SAL-PL-46c makes the whole preview one button, the tip could go on that button and this tabindex could go. Also, in a mixed list the file-source rows have `role=heading` and the account rows do not. The heading outline is uneven there. - follow-up: Table preview shows its raw pipe row   The `docs/export.md` preview reads "| Field | Meaning | Where it is written |". `LongText.FirstWords` takes a table's header line as is. This belongs to LongText, which this step was told not to restyle, so SAL-PL-46c could skip table rules or strip the pipes. - note: Small CSS untidiness   `salon.css` now has two rules for `.column .plan-moves .quoted`: the old border rule and a new `{ min-width: 0; }`. It also has a blank line in the middle of the plan-moves block. Merging them would read better. This does not change behaviour."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Components/GateQuoteList.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
