---
task: 20261227-2237-assembled
address: SAL-TK-1049
workflow: assembled
stopped: gate
started: 2026-12-27T11:37:35Z
ended: 2026-12-27T12:57:11Z
branch: sal/tk-1049
base: 9ae00ed041c9016dcdfc1edd0d818c30c4c00206
tokens: 388839
by-model: claude-opus-5-6=85813, claude-sonnet-5-6=217213
budget: 0
---

# Task 20261227-2237-assembled

## Task

> The person's feedback, given on the Usage page at `/usage` in a window 414 pixels wide: "When displaying very large numbers, we should format like "12.4M" instead of 12,478,532."
>
> Make the page draw a token count of a million or more in a short form, keep the exact figure in the tip, and change the style rule that asks for the full figure.
>
> ## Settled
> - **The form.** Below 1,000,000 a count reads as now: "999,999". From 1,000,000 it reads in millions with one decimal: "12.4M", "2.0M". From 1,000,000,000 it reads in billions: "1.2B". The decimal is cut, not rounded, so 12,478,532 is "12.4M" and 999,999,999 is "999.9M". Use the invariant culture.
> - **The exact figure is in the tip** of every shortened count, with thousands separators. The tip opens under the pointer, by keyboard focus and by a long press on touch. Where the count already has a tip that says "Weighted tokens", the tip says that as well as the exact figure.
> - **`Format.Tokens` keeps its result.** `src/Salon.Cli/ProposalText.cs` prints with it, and tips use it for the exact figure. The short form is a separate member.
> - **These stay exact:**
>   - all text inside a tip, and all text only for a screen reader, such as the label of `UsageMeter` in `PlanCommands.razor`
>   - an amount that a button adds or a field takes: the budget buttons and `Amount` in `Toolbar.razor`, and the options summary in `StartTask.razor`
>   - text built outside `src/Salon.UI`, such as `PlanBudget`, `SpecialistComparison` and `SpendingLimit`, which agents and the command line read too
> - **These are not tokens and do not change:** searches (`TaskFacts.razor` and "Web searches" in `UsagePage.razor` use `Format.Tokens` for a count of searches), Tavily's credits, tests, the characters in `GateQuoteList.razor`, and the megabytes and processors in `MachineBlock.razor`.
>
> ## Where to start
> - `src/Salon.UI/Format.cs`, `Tokens`: put the short form beside it.
> - `src/Salon.UI/Tip.cs`: `Tip.On` and `Tip.Titled` are the only way to put a tip on an element. `src/Salon.UI/wwwroot/tooltip.js` shows the tip of the nearest element that has one, so a tip on a count hides the tip of the element round it. The script needs no change.
> - One small component that draws a count, with its tip where it is shortened, would keep the callers short. A count that is not shortened gets no new tip and no new tab stop.
> - The places that draw a token count:
>   - `src/Salon.UI/Pages/UsagePage.razor`: "This period" with its limit, "By model" with its total, "By repository", "By day". `Number` there rounds a weighted figure and calls `Format.Tokens`.
>   - `src/Salon.UI/Components/`: `BudgetPanel.razor`, `TaskFacts.razor`, `TaskDetail.razor`, `StepDetail.razor`, `FrictionItems.razor`, and `PlanCommands.razor` (the budget, "Worked out", its summary, and the steps over their estimate).
>   - `src/Salon.UI/World/`: `SpecialistPanel.razor` (it formats with "N0" itself, in the server's culture), `TurnFigures.razor`, `WorldColumn.razor` and `Widgets/ProposalView.razor`.
>   - `src/Salon.UI/ReportFigures.cs` gives a report's figures as plain strings, which `Components/AttemptReport.razor` draws. The shortened tokens there need their exact figures in a tip too.
> - Search `src/Salon.UI` for `Format.Tokens` and `"N0"` before you finish, and account for each use that is left.
>
> ## Points to get right
> - `PlanCommands.razor` draws one count inside a `<summary>`. Put no second tab stop inside a control: give the exact figure in a way that leaves the control as one stop.
> - A count over its limit can read the same as the limit, such as "2.0M of 2.0M". That is accepted: the state beside it says that it is over, and the tip has both figures.
> - SAL-TK-1048 is changing `PlanCommands.razor` (the section on a plan change), `WorldColumn.razor` (what waits) and `page.md` on another branch. Keep the edits to those files small and only on the lines that draw a count.
>
> ## Documents
> - `docs/salon/styles/language.md`, part 1, rule 23 under "Numbers and time": say the new rule in the style of the rules round it, with the form below a million, the forms from a million and from a billion, that the decimal is cut, that the exact figure is in the tip, and that an amount a button adds or a field takes is exact. Change no other rule.
> - `docs/salon/manual/page.md`: the item that starts "**Usage** (`/usage`) is read from the top" describes the page. Add how a large count reads there, in a sentence or two.
>
> ## Tests
> - The form, as a theory: 0, 999,999, 1,000,000, 1,999,999, 12,478,532, 999,999,999, 1,000,000,000 and 1,234,567,890.
> - `tests/Salon.UI.Tests/UsagePageTests.cs`: copy `Spending_by_model_gives_each_provider_and_model_its_tokens_weight_and_weighted_total` for counts above a million, and assert the text, the exact figure in the tip and that the count can take the focus. Assert that a count below a million has none of these.
> - `tests/Salon.UI.Tests/WeightedBudgetUiTests.cs`: copy `A_task_on_two_models_shows_totals_weighted_and_in_and_out_unweighted` for a large budget.
> - One test that a large amount offered by a budget button stays exact.
> - `tests/Salon.UI.Tests/SpecialistTests.cs` expects "420,000 of 2,000,000", and `tests/Salon.Host.Tests/UsageHostTests.cs` looks for "1,000,000" in the page's HTML. Change what the new form changes and nothing else they guard.
>
> ## Look at the page
> Look at the mock scene `usage`, which has totals in the billions, at 1280 x 720 and 390 x 844, in light and dark. Look at `specialist-states` once. Open one tip by keyboard focus. Say in the account what the pictures showed, and list the uses of `Format.Tokens` and "N0" that you left exact, with the reason for each.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The page now draws a token count of a million or more in the short form ("12.4M", "1.2B"), cut rather than rounded, with the exact figure in its tip. Smaller counts look as before.  **What changed** - `Format.ShortTokens` is new, and a small `TokenCount` component draws the count in the places you listed. `Format.Tokens` returns what it did. - A shortened count can take keyboard focus. Where the tip already said "Weighted tokens", it reads "Weighted tokens: 12,478,532". - In the plan column's `<summary>`, the tip is on the summary itself, so it stays one tab stop. - Rule 23 in `language.md`, the Usage item in the manual and the tests are updated. I added no packages.  **Tests** The build passes. The selected tests for the touched areas passed (815 UI, 48 Core, 1 Engine, 31 Host), and so did `UsageHostTests`, which your check step's filter leaves out. I did not run the whole suite.  **What the pictures showed** - **`usage`, 1280 x 720 and 390 x 844, light and dark:** large counts read "1.3B", "123.4M" and "2.0M", and small ones such as "40,000" stay exact. At 390 the "By repository" table scrolls sideways; its demo data has a very long repository name. - **Keyboard focus:** tabbing to "2.0M" opened a tip reading "2,000,000". - **`specialist-states`:** the Resting specialist's panel reads "420,000 of 2.0M tokens".  **`Format.Tokens` and "N0" left exact**  \| Use \| Reason \| \|---\|---\| \| "Web searches" in `UsagePage`, Searches in `TaskFacts` \| counts of searches, not tokens \| \| Tokens row in `NodeTips`, exact figures in `ReportFigures` \| text inside a tip \| \| `Number()` in `PlanCommands` \| the `UsageMeter` screen reader label and tip rows \| \| `Amount` and the "Adds N tokens" tip in `Toolbar` \| what a budget button adds, and its tip \| \| Options summary in `StartTask` \| the amount a field takes \| \| `ReportWords` \| test and item counts \| \| `GateQuoteList`, `MachineBlock` \| characters, megabytes and processors \| \| `ShortTokens`, `TokensTip`, `TokenCount` \| they use it to draw small counts and exact figures \|  **Not verified, and one follow-up** - No tool here can long press, so touch is untested. - I saw no large count pictured in the task panel, budget panel, plan column, proposal card, friction items, turn figures or agent report. - **Follow-up:** when Tab has to scroll a count into view, its tip does not show, though the focus outline does. The likely cause is that `tooltip.js` hides tips on any scroll. I left the script alone, as the task asked. | 217213 | 4163bef9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Tab that scrolls to a count shows no tip   On the scene `usage` at 1280 x 720, tabbing to "2.0M" in "This period" opens the tip "2,000,000". Tabbing on to "1.2B" under "By model", which the browser scrolls into view, shows the focus outline and no tip. The likely cause is in `src/Salon.UI/wwwroot/tooltip.js`: `focusin` reveals the tip, then the `scroll` listener hides it. The script is unchanged and the task said to leave it, so this is not a fault of the change. It matters more now, because the exact figure is only in the tip. A fix would keep or place again a tip that keyboard focus opened when that same focus causes the scroll. - unverified: Long press on a shortened count   `look` cannot make a touch press. By reading, `tooltip.js` opens the tip of any `[data-tip]` element after 500 ms of touch, and a shortened count is one. To check: open `/usage` on a phone and hold a count such as "12.4M". The exact figure should appear and stay after the finger lifts. Also hold "How it is worked out" on an unapproved plan with a worked-out budget of a million or more: the tip should show the exact figure. - unverified: Large counts not pictured outside Usage and Specialist   I saw shortened counts drawn on `/usage` and in the Specialist panel only. The budget panel and an agent's report have tests with large counts. The task facts and banners, step detail, friction items, turn figures, proposal card, the plan's budget lines and the step over its estimate in the plan column were checked by reading only. To check: open a task or plan with a budget over 1,000,000. The count should read as "12.4M", with "Weighted tokens: 12,478,532" in its tip. | 171626 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `FF0C2B128DD70566`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,987 tests passed

## Tool calls

- implement attempt 1: `search_files` 28, `read_file` 38, `list_files` 3, `build` 3, `test` 3, `look` 10
- review attempt 1: `read_file` 12, `search_files` 8, `build` 1, `look` 5, `test` 1

## Session compressions

- implement attempt 1: 1

## Friction

- waited: 55 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Tab that scrolls to a count shows no tip   On the scene `usage` at 1280 x 720, tabbing to "2.0M" in "This period" opens the tip "2,000,000". Tabbing on to "1.2B" under "By model", which the browser scrolls into view, shows the focus outline and no tip. The likely cause is in `src/Salon.UI/wwwroot/tooltip.js`: `focusin` reveals the tip, then the `scroll` listener hides it. The script is unchanged and the task said to leave it, so this is not a fault of the change. It matters more now, because the exact figure is only in the tip. A fix would keep or place again a tip that keyboard focus opened when that same focus causes the scroll. - unverified: Long press on a shortened count   `look` cannot make a touch press. By reading, `tooltip.js` opens the tip of any `[data-tip]` element after 500 ms of touch, and a shortened count is one. To check: open `/usage` on a phone and hold a count such as "12.4M". The exact figure should appear and stay after the finger lifts. Also hold "How it is worked out" on an unapproved plan with a worked-out budget of a million or more: the tip should show the exact figure. - unverified: Large counts not pictured outside Usage and Specialist   I saw shortened counts drawn on `/usage` and in the Specialist panel only. The budget panel and an agent's report have tests with large counts. The task facts and banners, step detail, friction items, turn figures, proposal card, the plan's budget lines and the step over its estimate in the plan column were checked by reading only. To check: open a task or plan with a budget over 1,000,000. The count should read as "12.4M", with "Weighted tokens: 12,478,532" in its tip."

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/language.md`
- `src/Salon.UI/Components/AgentReport.razor`
- `src/Salon.UI/Components/AttemptReport.razor`
- `src/Salon.UI/Components/BudgetPanel.razor`
- `src/Salon.UI/Components/FrictionItems.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/Components/StepDetail.razor`
- `src/Salon.UI/Components/TaskDetail.razor`
- `src/Salon.UI/Components/TaskFacts.razor`
- `src/Salon.UI/Components/TokenCount.razor`
- `src/Salon.UI/Format.cs`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/ReportFigures.cs`
- `src/Salon.UI/World/SpecialistPanel.razor`
- `src/Salon.UI/World/TurnFigures.razor`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Host.Tests/UsageHostTests.cs`
- `tests/Salon.UI.Tests/SpecialistTests.cs`
- `tests/Salon.UI.Tests/TokenCountTests.cs`
- `tests/Salon.UI.Tests/UsagePageTests.cs`
- `tests/Salon.UI.Tests/WeightedBudgetUiTests.cs`
