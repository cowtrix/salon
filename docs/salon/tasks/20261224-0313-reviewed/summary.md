---
task: 20261224-0313-reviewed
address: SAL-TK-784
workflow: reviewed
steps: SAL-PL-72g
stopped: reviewed
started: 2026-12-23T16:13:54Z
ended: 2026-12-23T16:24:24Z
branch: sal/tk-784
base: b09ed1ebcd93c2502d85ad4d21a39db673a7c855
tokens: 133867
by-model: claude-opus-5-5=42377, claude-sonnet-5-5=49113
budget: 0
---

# Task 20261224-0313-reviewed

## Task

> Make two foldouts in a plan's column say what they hold while they are closed. The rule is the new `docs/salon/styles/visual.md` rule 17, under "LongText previews and foldouts". Read it first.
>
> ## Starting files
> - `src/Salon.UI/Components/PlanAnswer.razor`, the `@foreach (var detail in result.Details)` block (about line 43). Today it draws `<details class="about"><summary>@detail.Title</summary><ul>…lines…</ul></details>`.
>   - Each summary carries the detail's line count (`detail.Lines.Count`) beside the title, for example "Territory 40".
>   - Draw the count as `<span class="count">`, the way the Desk's "Waiting on you" heading in `WorldColumn.razor` draws its count.
>   - A detail of five lines or fewer is drawn open.
> - `src/Salon.UI/Components/PlanCommands.razor`, the `<details class="about plan-account">` (about line 92). Its summary reads "How it is worked out".
>   - The summary also carries the reckoned total, `reckoned.Total`, formatted with `Number(...)` as the "Worked out" fact above it is (about line 77).
>   - Where the total is null, the summary says there is none. Copy the "None" of that fact.
>   - The rule for when it is open stays as it is: open only where there is no total and no budget.
>
> ## Tests
> Write the tests in `tests/Salon.UI.Tests/PlanColumnTests.cs`.
> - For `PlanAnswer`, copy `A_long_approval_is_fields_below_the_toolbar_with_territory_and_calculation_folded_and_is_there_on_coming_back` (about line 1020). It builds a `PlanResult` with `Details`.
>   - A detail of two lines is open.
>   - A detail of eight lines is closed, with "8" in its summary.
> - For the budget account, copy `A_plan_not_approved_shows_the_worked_out_budget_and_its_account_and_is_approved_on_it` (about line 252), which uses `WorkedOut(6_000)`. The `.plan-account` summary shows the total, 7,000.
> - Assert counts and totals, not other wording.
> - Existing tests this breaks:
>   - The test at line 1020 gives "Budget calculation" two lines and asserts at lines 1033 and 1034 that every detail is closed and that the summaries are exactly the titles.
>   - Update it to the new behaviour, so that Territory (40 lines) is closed with its count and the two-line calculation is open. Say what you changed.
>   - Keep the tests at lines 252 and 281 passing.
>
> ## Documents
> - Read `docs/salon/styles/layout.md`, "The right-hand column", in particular the lines "then what is folded away" and "Decisions and errors are never folded into it".
>   - The change keeps to that rule: the answer lines and the budget account are what is folded away, no decision or error moves into a foldout, and a short detail is now open.
>   - Do not change `layout.md`.
> - `docs/salon/manual/page.md`, about line 335, says an answer is drawn "with `Territory` and `Budget calculation` folded". If that is no longer true as written, correct only that clause: a detail of five lines or fewer is open, and a folded one gives its count.
>
> ## Settled
> - Do not touch the foldouts in `StartTask`, `ReportView` or `TestName`. Step SAL-PL-72h mends them.
>
> ## Done when
> - Each `PlanAnswer` summary carries its count.
> - A short detail is open.
> - The budget summary carries the total or "None".
> - The new tests and all UI tests pass.
>
> The step's line, as the user approved it: **Plan answer and budget foldout counts.** In `src/Salon.UI/Components/PlanAnswer.razor` each detail's summary carries its line count beside the title, and a detail of up to five lines is drawn open. In `src/Salon.UI/Components/PlanCommands.razor` the "How it is worked out" summary carries the reckoned total, or says there is none. Tests in `tests/Salon.UI.Tests/`, copying the nearest `PlanAnswer` and `PlanCommands` tests: a detail of two lines is open, and a detail of eight is closed with "8" in its summary; the budget summary shows the total. The step checked `docs/salon/styles/layout.md`, "The right-hand column" (the lines "then what is folded away" and "Decisions and errors are never folded into it"): the plan's answer lines and the budget account are what is folded away, no decision or error is moved into a foldout, and a short detail is now open, so the change keeps to the rule. The tests catch a reader who must open a foldout to learn whether it is worth reading.
>
> This is step SAL-PL-72g of the plan in docs/salon/plans/SAL-PL-72-desk-panel-tabs-and-shortcode-badge.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Both foldouts now show what they hold while closed. `PlanColumnTests` passes (104 tests), but I did not run the full UI suite or look at the page.  - **`PlanAnswer.razor`:** each detail's summary carries its line count as `<span class="count">`. A detail of five lines or fewer is drawn open. - **`PlanCommands.razor`:** the "How it is worked out" summary carries the reckoned total, formatted with `Number(...)`, or "None" where there is none. When it opens is unchanged. - **Existing test changed:** in `A_long_approval_is_fields_below_the_toolbar_with_territory_and_calculation_folded_and_is_there_on_coming_back`, Territory (40 lines) is now asserted closed with "40", and the two-line calculation open with "2". I replaced the assertions that every detail is closed and that the summaries are exactly the titles. - **New test:** `An_answer_detail_of_five_lines_or_fewer_is_open_and_a_longer_one_is_closed_with_its_count` covers two lines and five lines (open) and eight lines (closed, count "8"). - **Budget test:** I added an assertion to `A_plan_not_approved_shows_the_worked_out_budget_and_its_account_and_is_approved_on_it` that the `.plan-account` summary count is "7,000". There is no test for the "None" summary text. - **`page.md`:** I corrected only the one clause, so it now says a detail is open at five lines or fewer and otherwise folded with its count. - **Plan step:** I ticked `SAL-PL-72g`. | 28274 | 7ce90c19 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Updated test's name still says calculation is folded   `tests/Salon.UI.Tests/PlanColumnTests.cs` about line 1020: `A_long_approval_is_fields_below_the_toolbar_with_territory_and_calculation_folded_and_is_there_on_coming_back` now asserts that the two-line "Budget calculation" is open (`Assert.True(details[1].HasAttribute("open"))`). The name says the opposite of what the test now holds. AGENTS.md asks that a test's name says what holds. Rename it, for example `..._with_long_territory_folded_and_short_calculation_open_...`, or drop the folding from the name, since the new test `An_answer_detail_of_five_lines_or_fewer_is_open_and_a_longer_one_is_closed_with_its_count` now covers the rule. - to fix: page.md clause no longer wrapped like its paragraph   `docs/salon/manual/page.md` line 335: the new clause makes that line about 150 characters long, while the rest of the bullet wraps at about 90. Rewrap the bullet so the line fits the file's width. The wording is correct. | 44244 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Both review points are fixed. I haven't re-run the build or tests since, and I haven't looked at the page. The two edits this attempt were a test rename and a rewrap of one `page.md` bullet. The only run was `PlanColumnTests` in the last attempt, which passed (104 tests).  **What the work now holds** - **`PlanAnswer.razor`:** each detail's summary carries its line count as `<span class="count">`. A detail of five lines or fewer is drawn open. - **`PlanCommands.razor`:** the "How it is worked out" summary carries the reckoned total, formatted with `Number(...)`, or "None" where there is none. When it opens is unchanged. - **Tests:**   - **Updated:** I changed the long-approval test so Territory (40 lines) is closed with "40" and the two-line calculation is open. This replaces its old assertions that every detail is closed and that the summaries are exactly the titles.   - **New:** `An_answer_detail_of_five_lines_or_fewer_is_open_and_a_longer_one_is_closed_with_its_count` covers two and five lines (open) and eight lines (closed, count "8").   - **Budget test:** I added an assertion to the not-approved budget test that the `.plan-account` summary count is "7,000". Nothing tests the "None" summary. - **Docs:** I corrected only the one clause in `docs/salon/manual/page.md`. The bullet is rewrapped to the file's width this attempt. - **Plan:** I ticked `SAL-PL-72g` last attempt.  **Done this attempt** - Renamed the updated test to `A_long_approval_is_fields_below_the_toolbar_with_long_territory_folded_and_short_calculation_open_and_is_there_on_coming_back`, so its name matches what it asserts. - Rewrapped the `page.md` bullet.  I added no packages or project references. | 20839 | bb192da2 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: No test of the "None" budget summary   `PlanCommands.razor` line 93 shows "None" where `reckoned.Total` is null. No test covers that branch. The task asked only for the total, so this is not a fault. I did not look at the page with `look`. | 40510 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,051 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,051 tests passed

## Tool calls

- implement attempt 1: `search_files` 3, `read_file` 4, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 1, `search_files` 2
- implement attempt 2: `search_files` 2, `read_file` 1
- review attempt 2: `read_file` 1, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- unverified: No test of the "None" budget summary   `PlanCommands.razor` line 93 shows "None" where `reckoned.Total` is null. No test covers that branch. The task asked only for the total, so this is not a fault. I did not look at the page with `look`."

## Files reported changed

- `docs/salon/manual/page.md`
- `src/Salon.UI/Components/PlanAnswer.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
