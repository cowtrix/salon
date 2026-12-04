---
task: 20261204-1244-reviewed-2
address: SAL-TK-174
workflow: reviewed
steps: SAL-PL-12d
stopped: reviewed
started: 2026-12-04T01:44:40Z
ended: 2026-12-04T02:28:55Z
branch: sal/tk-174
base: e8f86ad2180bb1d26a67f66866c3015ca91cd641
tokens: 507532
budget: 0
---

# Task 20261204-1244-reviewed-2

## Task

> Wanted: every sentence salon writes or tells that gives or asks for a budget number (a budget given, held or reported, use against it, an amount to add or allow) says "weighted tokens", as the step's line says. The plan is `docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md`. The counting is already weighted (steps a to c are merged, and e for the page): this step is wording. Change no figure, no parsing and no format of input.
>
> Sentences found in the step's files on the plan's branch, as a starting list. It came from a search for single-line strings, so read each file for multi-line and interpolated ones, and for sentences that give a budget number without the word "tokens" or "budget":
> - `Salon.Core`: `PlanBudget.cs` `Account` (about lines 115-135); `PlanSummary.cs` (about 62-83 and `Tokens(task, used)` near 129); `Plans.cs` the refusals of a `Budget:` line (about 343); `PlanRun.cs` about 1004; `Owner.cs` the news of a used-up plan budget (about 162), outcomes of asks (about 93), and the `add_budget` and `propose_change` lines of the owner's instructions (about 298-300); `Escalations.cs` about 147; `Desk.cs` what the Desk is told of a task's use (about 515 and 548) and any instruction text on `add_plan_budget` and `propose_task`.
> - `Salon.Engine`: `Driver.cs` (about 372-390, 647-670); `SpendingLimit.cs` (about 213-235; line 217 already says it); `DeskRoom.cs` (about 375-420, 632); `OwnerRoom.cs` (about 234-300, 392); `OwnerNews.cs` (about 290-315); `PlanBudgets.cs` (18, 36); `PlanChanges.cs` (54, 86); `PlanLog.cs` (`BudgetAccount` and the "has no budget" refusal near 195); `SummaryWriter.cs` the Budget section and the "raised the budget by" line (about 83-102).
> - `Salon.Cli`: `PlanCheck.cs` (`plan approve`, `plan show`, `plan budget`: about 31, 162, 169, 219, 289, 416-437); `Program.cs` the usage text and refusals of `task`, `start`, `budget` and `allow` (including the `--budget takes a whole number` refusals near 329 and 516); `TaskLauncher.cs` about 125.
> - `Salon.Host/PlanMoves.cs` (about 71, 123-143).
> - `Salon.Tools.Mcp/McpToolServer.cs`: the descriptions of `add_budget`, `add_plan_budget`, `propose_change` and `propose_task` and of their number parameters (about lines 240-320). Where `Owner.cs` or `Desk.cs` repeats such a description, keep the two in agreement.
>
> Stays as it is: the form of a `Budget:` line (its regex in `Plans.cs` still reads an optional `tokens`; the example `Budget: 2,000,000` stays), `--budget`, `salon.json`'s `budget` and a proposal's budget. A `BudgetExceeded` already in a log keeps the figures it recorded; never recount them. A step attempt's in and out, session and context sizes (e.g. `Desk.cs` about 168) and `compressAt` are unweighted and are still said as plain tokens; do not relabel them. Machine-read head lines such as the summaries' `tokens:` and `budget:` keys keep their names, since other code reads them. Edit each listed file only where it holds such a sentence; the page's components are not part of this step.
>
> Done when: every such sentence says "weighted tokens", tests that hold those sentences expect the new words (search the test projects for the old wording), and the build and all tests pass.
>
> The step's line, as the user approved it: **Salon says the unit.** Weighted tokens are the only unit of every budget given, held or reported, and every sentence salon writes or tells that gives or asks for such a number says "weighted tokens". Such sentences are in the usage and refusals of `salon task`, `salon start`, `salon budget`, `salon allow`, `salon plan approve`, `salon plan budget` and `salon plan show`, in the account of a worked-out budget (`PlanBudget.Account`), in the refusal of a `Budget:` line, in the summaries of tasks and plans, in what the owner and the Desk are told, and in the descriptions of `add_budget`, `add_plan_budget`, `propose_change` and `propose_task`. A `Budget:` line, `--budget`, `salon.json`'s `budget` and a proposal's budget keep their form. A `BudgetExceeded` already in a log is shown with the figures it recorded. A step attempt's in and out, the sizes of sessions and contexts, and `compressAt` stay unweighted and are still said as tokens. SAL-PL-12d changes `src/Salon.Core/PlanBudget.cs`, `PlanSummary.cs`, `Plans.cs`, `PlanRun.cs`, `Owner.cs`, `Escalations.cs`, `Desk.cs`, `src/Salon.Engine/Driver.cs`, `SpendingLimit.cs`, `DeskRoom.cs`, `OwnerRoom.cs`, `OwnerNews.cs`, `PlanBudgets.cs`, `PlanChanges.cs`, `PlanLog.cs`, `SummaryWriter.cs`, `src/Salon.Cli/PlanCheck.cs`, `Program.cs`, `TaskLauncher.cs`, `src/Salon.Host/PlanMoves.cs` and `src/Salon.Tools.Mcp/McpToolServer.cs`, in each only where the file holds such a sentence. Tests that hold those sentences expect the new words.
>
> This is step SAL-PL-12d of the plan in docs/salon/plans/SAL-PL-12-budgets-in-weighted-tokens.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step d is built and ticked: the sentences in the listed files that give or ask for a budget number now say "weighted tokens". I changed wording only, with no figures, parsing or input formats.  **What changed** - **Covered:** usage lines and refusals in the CLI, the worked-out budget account, the `Budget:` line refusal, task and plan summaries, what the owner and the Desk are told, the host's replies, and the MCP descriptions of the number parameters. - **Command hints:** the placeholders now read `<weighted tokens>` or `<weighted tokens to add>`. - **Summary table:** the per-attempt column in task summaries is now headed "Weighted tokens", because its figures are weighted. - **Left as plain tokens:** session sizes and the machine-read `tokens:` and `budget:` keys. - **Tests:** I updated the expected wording, including `tests/Salon.Engine.Tests/Approved/summary.md`.  **Verification** The build passed. In the full test run, one test failed on old wording (`PlanColumnTests`, the budget account). I fixed its expected text and re-ran that class, which passed (64 tests). I did not run the full suite again after that one-line test edit.  **Left unchanged** - `src/Salon.UI/Components/InterveneCommands.razor:34` still shows `salon allow <tokens>`, with a "Weighted tokens" tooltip. Page components are not part of this step. The UI tests expect `<tokens>` and `<tokens to add>` on the page, so the page's hints now differ from the CLI's. - `src/Salon.Mock/MockTask.cs:194` ("Raise it by more than N.") and `src/Salon.Core/SalonJson.cs:158` (the refusal of `salon.json`'s limit) were not in the step's files. They may be worth a follow-up.  **One thing to know** A `BudgetExceeded` recorded before weighting keeps its original figures, as required. Task summaries will now label those figures "weighted tokens", although a task or plan stop from that time may have counted them unweighted. | 322826 | 3ea0125b |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Cli/Program.cs:29: the usage line lost the space between two options and now reads `[--budget <weighted tokens>][--claude-path <executable>]`. Before, it was `[--budget <tokens>] [--claude-path ...]`, so this user-visible usage text got worse. Put the space back. - src/Salon.Core/Desk.cs:229-232: the `add_plan_budget` instruction was re-wrapped raggedly, with 'said. Salon does' left alone on a line before 'it after your turn...'. Re-wrap the paragraph the way its neighbours are wrapped. - tests/Salon.Engine.Tests/PlanMovesTests.cs:104: the space after the comma was dropped: `Done("7000 weighted tokens",await Moves(repo)...`. | 89925 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I'm wrapping up: the three review points are fixed, the build and selected tests pass, and step d already shows as ticked, so only the final report is left.  I fixed all three things the review raised on attempt 2:  - **`src/Salon.Cli/Program.cs`:** put back the space between `[--budget <weighted tokens>]` and `[--claude-path <executable>]` in the usage text. - **`src/Salon.Core/Desk.cs`:** re-wrapped the ragged lines in the `add_plan_budget` instruction. - **`tests/Salon.Engine.Tests/PlanMovesTests.cs`:** restored the space after the comma.  I also searched the `.cs` files for similar spacing damage around "weighted tokens" and for a doubled "weighted", and found no matches.  **Verification:** the build passed. The test run I selected passed with no failures or skips:  \| Test project \| Passed \| \|---\|---\| \| Core \| 2069 \| \| Engine \| 210 \| \| Tools.Mcp \| 24 \| \| Host \| 23 \|  I did not run the whole suite; salon's checks do that next.  SAL-PL-12d is already ticked in the plan document (`[x] [[d]]`), so I did not call `plan_step` again. This attempt changed no figure, parsing or input format. | 17021 | b9adb34f |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - Every sentence in the step's listed files that gives or asks for a budget number now says "weighted tokens". That covers the CLI usage and refusals of task, start, budget, allow, plan approve, plan budget and plan show; PlanBudget.Account; the refusal of a bad Budget: line; the task and plan summaries (including the Steps table's column, which is weighted per SummaryWriter.cs:65-66); what the owner and the Desk are told; Escalations.DeskText; and the MCP descriptions of add_budget, add_plan_budget, propose_change and propose_task. The descriptions in Owner.cs and Desk.cs agree with the ones in McpToolServer.cs. - These stay as they were, as the task asks: the Budget: line's regex and its example `Budget: 2,000,000`, the `--budget` flag, the summaries' machine-read `tokens:` and `budget:` head keys, and BudgetExceeded figures (only the label changed, not the numbers). Desk.cs:168 still gives the session size as plain tokens. No figure, parsing or input format changed. - I searched src for leftover "tokens" in string literals outside the UI components. The only hits are Desk.cs:168 (session size, meant to stay unweighted) and SalonJson.cs:158 ("limit must have tokens greater than zero"). SalonJson.cs is not among the step's files, and that message names the salon.json key `tokens`, so it is not a finding. Salon.Mock/MockTask.cs:194 and the .razor components are outside this step. - Tests that held the old wording were updated to expect the new words, including the approved summary.md. The check step's build and test both passed (6,653 tests). Step d is ticked in the plan, and the whole step was built. | 77760 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,653 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,653 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 3, `plan_step` 1
- implement attempt 2: `build` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Escalations.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/PlanBudget.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/PlanBudgets.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Engine/SpendingLimit.cs`
- `src/Salon.Engine/SummaryWriter.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
- `tests/Salon.Core.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/Approved/summary.md`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Engine.Tests/HumanMovesSummaryTests.cs`
- `tests/Salon.Engine.Tests/PlanBudgetTests.cs`
- `tests/Salon.Engine.Tests/PlanChangeTests.cs`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanPricingTests.cs`
- `tests/Salon.Engine.Tests/PlanShowTests.cs`
- `tests/Salon.Engine.Tests/PlanSummaryTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`
- `tests/Salon.Engine.Tests/SummaryAndCliTests.cs`
- `tests/Salon.Engine.Tests/TaskBudgetTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
