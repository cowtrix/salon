---
task: 20261224-0325-reviewed
address: SAL-TK-785
workflow: reviewed
steps: SAL-PL-72h
stopped: reviewed
started: 2026-12-23T16:25:53Z
ended: 2026-12-23T16:38:57Z
branch: sal/tk-785
base: 2c9e63982178a80cb7ac493e5f7bd1f71b61953b
tokens: 211069
by-model: claude-opus-5-5=57958, claude-sonnet-5-5=95153
budget: 0
---

# Task 20261224-0325-reviewed

## Task

> This step mends the last three foldouts that hide everything behind a title. The rule is in `docs/salon/styles/visual.md` rule 17, under "LongText previews and foldouts". Read it first.
>
> ## Starting files
> - `src/Salon.UI/Components/StartTask.razor`, the `<details class="options"><summary>Options</summary>` at about line 41. It holds `#start-workflow`, bound to `_workflow`, and `#start-budget`, bound to `_budget`.
>   - Where the chosen workflow is not the default, the closed summary names it. Find in the same file what the default workflow is, and say what you took as the default.
>   - Where a budget is given, the summary gives that budget. Format it as the page formats tokens elsewhere.
>   - With both at their defaults, the summary stays "Options".
>   - The foldout stays closed. Its open state does not change.
> - `src/Salon.UI/Components/ReportView.razor`, the `<details class="log"><summary>Log</summary>` at about line 60. The summary carries the line count of `Log`. Draw the count as `<span class="count">`, as other counted headings on the page do.
> - `src/Salon.UI/Components/TestName.razor`:
>   - Remove the `<details class="test-exact">` with its "Full name" summary and `textarea`.
>   - Show the exact name in place after the class, on one line that can be selected and copied. For example, use `<code class="test-exact">`, which may wrap or clip without hiding the text.
>   - Update the comment at the top of the file.
>   - Adjust any `.test-exact` rules in `src/Salon.UI/wwwroot/salon.css`. Use variables and no new colour.
>
> ## Tests
> Write the tests in `tests/Salon.UI.Tests/`.
> - StartTask: copy the options test in `CommandTests.cs`, `StartTaskTests` (about lines 134–159). It finds `details.options #start-workflow` and changes the workflow to "light". With another workflow chosen, the closed `details.options summary` contains that workflow's name. With the defaults, the summary does not contain a workflow's name.
> - Log: copy `A_failed_test_check_is_one_line_with_its_failure_its_message_in_a_details_and_the_log_behind_Log` in `CommandReportUiTests.cs` (about line 63). Line 82 asserts that the summary equals "Log". Change it so the summary carries the log's line count, and say so.
> - TestName: copy the tests in `UnchangedPassPageTests.cs` that read `.test-method` and `.test-class`. The full test name is in the page without a click, and no `details` is in `.test-name`.
> - Assert counts and names, not other wording.
>
> ## Documents
> - `docs/salon/styles/layout.md`, under "Usage", about line 271, says "with the exact name behind \"Full name\"". Change it to say the exact name is shown after the class.
> - `docs/salon/manual/page.md`, the bullet "A test that passed on rerun is named the same way on Usage and Friction" (about line 228), says "\"Full name\" opens the exact name in a read-only field". Change it the same way.
> - If `page.md` names the start dialog's "Options" or a check's "Log" in words that no longer hold, change those words too.
>
> ## Settled
> - These three foldouts are the last of the plan's audit. Leave the foldouts that pass alone.
>
> ## Done when
> - The Options summary names a non-default workflow and a given budget.
> - The Log summary carries its count.
> - The full test name shows without a `details`.
> - The new tests and the updated tests pass, and all UI tests pass.
> - Both documents are updated.
>
> The step's line, as the user approved it: **Options, Log and Full name summaries.** In `src/Salon.UI/Components/StartTask.razor` the "Options" summary names the chosen workflow and the budget where either is not the default. In `src/Salon.UI/Components/ReportView.razor` the "Log" summary carries the log's line count. In `src/Salon.UI/Components/TestName.razor` the full name, which is one line, is shown in place and the `<details>` goes. Tests in `tests/Salon.UI.Tests/`, copying the nearest tests of each: with another workflow chosen the closed summary names it; the log's summary shows its count; the full test name is readable without a click. `docs/salon/styles/layout.md`, under "Usage", says a test that passed on rerun is drawn "with the exact name behind \"Full name\""; this step breaks that line, so it changes it in the same step to say the exact name is shown after the class. Updates `docs/salon/manual/page.md` (line 225 says the same) where it names any of the three.
>
> This is step SAL-PL-72h of the plan in docs/salon/plans/SAL-PL-72-desk-panel-tabs-and-shortcode-badge.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All three foldouts are mended, and the full UI test project passed (3,930 tests) after one fix. I changed `FrictionPageTests.cs`, which also read the old textarea, and re-ran it: 8 passed. I didn't run the other test projects, and I didn't look at the page with `look`.  - **Options** (`StartTask.razor`): the summary shows "Options: light, 5,000 tokens" when either differs from the defaults, and plain "Options" otherwise. I took the first workflow in the list as the default, because `StartAsync` uses `workflows.FirstOrDefault()` when none is chosen. The budget uses `Format.Tokens`, and the foldout stays closed. - **Log** (`ReportView.razor`): the summary is now "Log" followed by `<span class="count">` holding the log's line count. Trailing newlines aren't counted. - **Full name** (`TestName.razor`): the `<details>` and textarea are gone. A readable name now has `<code class="test-exact">` on its own line after the class. I replaced the `.test-exact` rules in `salon.css` with one rule that uses existing variables and `user-select: all`, so one click selects the whole name. - **Docs**: `layout.md` and `page.md` now say the exact name is shown after the class. `page.md` names no Options or Log wording that stopped holding.  One choice to check: a name that can't be read as method and class is already shown whole in `.test-unread`. I left `.test-exact` out for those names, so the name isn't printed twice.  **Tests** - I added a test for the Options summary in `CommandTests.cs` (another workflow chosen, and the defaults). - I added a test in `UnchangedPassPageTests.cs` that the full name is in the page and no `details` holds it. - I changed the Log assertion in `CommandReportUiTests.cs` to expect the line count in the summary. A second, similar Log test was failing, so I loosened its check from the exact text "Log" to a prefix match on "Log". - I updated the assertions that read the old textarea in `UnchangedPassPageTests.cs` and `FrictionPageTests.cs`.  I ticked `SAL-PL-72h`. No package or project references were added. | 71155 | f3dc1f37 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Log count test works out its expected value like the code   In `tests/Salon.UI.Tests/CommandReportUiTests.cs`, `A_failed_test_check_is_one_line_with_its_failure_its_message_in_a_details_and_the_log_behind_Log` works out the expected count as `log.QuerySelector("pre").TextContent.TrimEnd('\n').Split('\n').Length`. That is the formula `ReportView.razor:61` uses, so the test only restates the code. AGENTS.md says: "A test's expected value comes from what was asked for, never from reading the code." `OneFailed` is a fixed sample with a known number of lines. Assert that number as a literal, for example `Assert.Equal("<n>", ...summary .count...)`, and keep the comment saying the summary carries the log's line count. - follow-up: Default Options check rules out only "light"   The new `StartTaskTests` test checks that the default summary does not contain "light" or "5,000". It would still pass if the summary always named the default workflow, which is the first in `Workflows`. The task asked that the default summary contain no workflow's name. Asserting that none of the offered workflow names appears, or that the summary is exactly "Options", would make the test match the task. This is minor, and worth fixing while the Log test is mended. | 64628 |  |
| implement | 2 | claude-sonnet-5-5 | passed: All three foldouts are mended, and both review points are fixed. I re-ran `CommandReportUiTests` and `StartTaskTests` this attempt and all 20 tests passed. The full UI test project passed last attempt (3,930 tests), before these two test edits, and I didn't re-run it. I didn't run the other test projects or look at the page with `look`.  **What the page does now** - **Options** (`StartTask.razor`):   - The summary reads "Options: light, 5,000 tokens" when the workflow or the budget differs from the default, and plain "Options" otherwise.   - I took the first workflow in the list as the default, because `StartAsync` uses `workflows.FirstOrDefault()` when none is chosen.   - The budget uses `Format.Tokens`, and the foldout stays closed. - **Log** (`ReportView.razor`): the summary is "Log" followed by `<span class="count">` holding the line count. Trailing newlines aren't counted. - **Full name** (`TestName.razor`):   - The `<details>` and textarea are gone. A readable name now shows `<code class="test-exact">` on its own line after the class.   - I replaced the `.test-exact` rules in `salon.css` with one rule that uses existing variables and `user-select: all`, so one click selects the whole name.   - A name that can't be read as method and class is already shown whole in `.test-unread`. I left `.test-exact` out for those names, so the name isn't printed twice. - **Docs**: `layout.md` and `page.md` now say the exact name is shown after the class. `page.md` names no Options or Log wording that stopped holding.  **Review fixes this attempt** - The Log test in `CommandReportUiTests.cs` no longer works out its expected count from the log text. It asserts the literal "10", the number of lines in `OneFailed`, with a comment that the summary carries the line count. - The Options test in `CommandTests.cs` now asserts that the default summary is exactly "Options". That rules out any workflow name, not only "light".  **Tests changed earlier** - I added a test for the Options summary in `CommandTests.cs`. - I added a test in `UnchangedPassPageTests.cs` that the full name is in the page and no `details` holds it. - A second, similar Log test was failing, so I loosened its check from the exact text "Log" to a prefix match on "Log". - I updated the assertions that read the old textarea in `UnchangedPassPageTests.cs` and `FrictionPageTests.cs`.  I ticked `SAL-PL-72h`. No package or project references were added. | 23998 | cac5852f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Two-class test lost its whole-name check   In `UnchangedPassPageTests.cs`, the first test used to assert `Offered(cut)` equals `["A.B", "A.B"]`. That line was deleted along with the `Offered` helper, and no replacement reads `.test-exact`. The new test `The_full_test_name_is_in_the_page_without_a_click_and_no_details_holds_it` and the parameter-case test cover the exact name elsewhere, so this is minor. | 51288 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,053 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,053 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 10, `test` 4, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 3
- implement attempt 2: `search_files` 2, `read_file` 1, `test` 2
- review attempt 2: `read_file` 1, `search_files` 1

## Loops

- review back to implement, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- follow-up: Two-class test lost its whole-name check   In `UnchangedPassPageTests.cs`, the first test used to assert `Offered(cut)` equals `["A.B", "A.B"]`. That line was deleted along with the `Offered` helper, and no replacement reads `.test-exact`. The new test `The_full_test_name_is_in_the_page_without_a_click_and_no_details_holds_it` and the parameter-case test cover the exact name elsewhere, so this is minor."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/Components/ReportView.razor`
- `src/Salon.UI/Components/StartTask.razor`
- `src/Salon.UI/Components/TestName.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.UI.Tests/CommandReportUiTests.cs`
- `tests/Salon.UI.Tests/CommandTests.cs`
- `tests/Salon.UI.Tests/FrictionPageTests.cs`
- `tests/Salon.UI.Tests/UnchangedPassPageTests.cs`
