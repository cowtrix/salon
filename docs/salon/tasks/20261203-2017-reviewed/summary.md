---
task: 20261203-2017-reviewed
address: SAL-TK-125
workflow: reviewed
steps: SAL-PL-8c
stopped: reviewed
started: 2026-12-03T09:17:23Z
ended: 2026-12-03T09:30:31Z
branch: sal/tk-125
base: 554cff3992dd7a0c5f0aaa451641a0aa52254079
tokens: 233633
budget: 0
---

# Task 20261203-2017-reviewed

## Task

> Have a plan's approval use the budget worked out from its steps. This is step c of plan SAL-PL-8 (docs/salon/plans/SAL-PL-8-budget-from-steps.md; read its "Decided"). Steps a, b and d are merged. The calculation is `PlanBudget.Of(plan, plans, past)` in src/Salon.Core/PlanBudget.cs: it takes `PastTask` records, gives `Total` or a `Refusal`, and `Account()` says how it was reached. Nothing calls it from the engine as far as the owner of the plan has seen.
>
> Wanted:
> - The repository's past tasks and plan documents gathered for it. A `PastTask` is what a task's committed summary gives (docs/salon/tasks/<id>/summary.md; src/Salon.Engine/SummaryWriter.cs writes `workflow`, `tokens`, `ended` and `steps`). The plan documents must include those of finished plans moved to `docs/salon/plans/done/`, or their sized tasks are lost; check what `PlanFiles.Read` (src/Salon.Engine/PlanFiles.cs) reads. A summary that cannot be read or lacks what is needed is passed over, not a failure.
> - `salon plan approve` and the page's Approve use `--budget` (or the number entered on the page) where given, else the document's `Budget:` line, else the worked-out total. The human decided that the first two are used in place of the sum, and that the sum is said beside either. So in every case the person is told the worked-out budget and how it was reached, and where another is used, that one beside it. Where none of the three can be had, the plan is refused, saying why none was worked out and how to give one.
> - `salon plan check` says the worked-out budget, and how it was reached or why there is none, for each plan not approved. That none can be worked out is not by itself a problem the check counts.
>
> Where:
> - src/Salon.Engine/PlanLog.cs, `PlanApprovals.AsWritten` (and `Approve`): today it refuses a plan that names no budget when none is given.
> - src/Salon.Cli/PlanCheck.cs: `Run` and `Approve`, whose usage text says a budget is needed where the document names none. Look for other help text that says the same.
> - The page: src/Salon.UI/Components/PlanCommands.razor shows an unapproved plan's budget, and disables Approve when the document has none and nothing is entered. It should show the worked-out budget and its account before the approval, beside the document's where there is one, and let Approve go ahead on the worked-out one, with a number still able to be given in its place. The view comes from `PlanView.OfUnapproved` (src/Salon.Core/PlanView.cs); the move is src/Salon.UI/IPlanMoves.cs and src/Salon.Host/PlanMoves.cs, whose answer to the person should say it too.
> - The page and the approval should agree: the same figures from the same inputs.
>
> Not in this task: changing how a figure is reached (step b), the planner's prompts (step d), a plan's summary (step e).
>
> Done when: tests cover approval with neither given (worked-out total used and said), with `--budget`, with a `Budget:` line, with nothing able to be worked out, the gathering of past tasks including a plan in `done/`, `plan check` for approved and unapproved plans, and the page; the project builds and its tests pass. Write only within `src/**` and `tests/**`, apart from ticking or splitting this task's own step in the plan's document. CLAUDE.md is outside that: leave it as it is, even though it describes the approval's budget; a finding that asks only for it to be updated cannot be acted on here.
>
> The step's line, as the user approved it: The approval uses it. `salon plan approve` and the page's Approve take the worked-out budget where neither `--budget` nor the document gives one, and say it and how it was reached, beside the one used where one is given; `salon plan check` says it for a plan not approved. Tests.
>
> This is step SAL-PL-8c of the plan in docs/salon/plans/SAL-PL-8-budget-from-steps.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A plan's approval now uses the budget worked out from its steps when neither `--budget` nor the document's `Budget:` line gives one. The build passes, as do the tests I ran by name, including the server's feed tests. I did not run the whole suite. I ticked SAL-PL-8c.  ## What changed  - **Gathering the history** (`src/Salon.Engine/PlanPricing.cs`, new): past tasks come from the checkout's `docs/salon/tasks/*/summary.md`. Plan documents come from `docs/salon/plans/` and `done/`. A summary is passed over if it is not committed, has no head, or has a missing or garbled `workflow`, `tokens`, `ended` or `steps`. - **Approval** (`PlanApprovals.AsWritten`): it takes the budget given, else the document's, else the worked-out one. The command and the page's answer both say whose figure was used, and how the worked-out one was reached or why there is none. With none of the three, the plan is refused with the reason and how to give one. - **`salon plan check`**: for each plan not approved, it says the worked-out budget and its account, or why there is none. This is not counted as a problem. I updated the help text in `Program.cs` and the approve usage line. - **Page**:   - An unapproved plan shows the document's budget (if any) and a "Worked out" figure.   - The account sits behind "How it is worked out", which is open when there is no other budget to approve with.   - The number field is now always there, as an optional replacement. It is cleared when you move to another plan.   - The feed also re-reads when a document in `done/` changes.  ## For the reviewer  - **Which summaries count:** "committed" means the file is on disk and git does not list it as changed or new. This leaves out the uncommitted summaries salon writes for escalated tasks. A committed summary that has since been edited locally is also left out. - **Outside a git repository:** `plan check` treats it as having no past tasks. - **`CLAUDE.md`:** I left it as the task said, although it describes the old approval budget. `docs/salon/design.md` is outside what I may write, and I did not check it. - **Not verified:** I did not look at the page in a browser. The new page behaviour is covered only by component tests.  No package or project references were added. | 195774 | 5388fd62 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Minor, not blocking: in src/Salon.Engine/PlanLog.cs `AsWritten`, when there is no committed document it calls `Approve(...)` and then throws. This depends on `Approve` always refusing a plan with no committed document. As far as I can trace, it always does: it either refuses for uncommitted changes or throws from `PathsOf`/`Single`, so the throw after it is only a safety net. Even so, if `Approve` ever let such a plan through, the plan would be approved and then reported as refused. - Minor wording: the refusal in PlanLog.cs tells the person to use 'the page's Budget field', but the page's field now shows 'Other budget' (its aria-label is 'Budget in tokens'). The comment 'Nor a budget typed for one plan.' in PlanCommands.razor `OnParametersSet` begins with 'Nor' but comes before the comment it seems to follow on from. - Checked: `PlanPricing` collects only committed `summary.md` files and skips any that cannot be read or lack what is needed. It reads plans with `PlanFiles.ReadWithFinished`, which includes `done/`. It parses `ended` and `steps` in the format `SummaryWriter` writes them. The CLI, the page's move and the feed's `PlanView.OfUnapproved` all get their figures from the same `PlanPricing`, and the FeedTests test checks that the page and the approval agree. The order of precedence is --budget, then the `Budget:` line, then the worked-out total, and the worked-out figure and how it was reached are said in every case. Where no budget can be had, the plan is refused, saying why none was worked out and how to give one. `plan check` gives the worked-out budget for each unapproved plan and does not count a missing one as a problem. The usage and help text are updated. - Every case the task lists has a test: neither given, --budget, a `Budget:` line, nothing worked out, gathering past tasks including a plan in `done/`, `plan check` before and after approval, and the page in three states. Ticking step c is right: the whole step is built. When I ran the new and affected test classes by name, all 62 tests passed. | 37859 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,340 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 2, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/PlanFiles.cs`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Engine/PlanPricing.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/PlanMovesTests.cs`
- `tests/Salon.Engine.Tests/PlanPricingTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
