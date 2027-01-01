---
task: 20270101-1452-reviewed
address: SAL-TK-1271
workflow: reviewed
steps: SAL-PL-112g
stopped: reviewed
started: 2027-01-01T03:53:02Z
ended: 2027-01-01T04:07:53Z
branch: sal/tk-1271
base: 97e7bb4b08d71e41a0dca97770f54bffab05b349
tokens: 279050
by-model: claude-opus-5-6=74745, claude-sonnet-5-6=129560
budget: 0
---

# Task 20270101-1452-reviewed

## Task

> Two small, separate pieces of work: a figure added to a fold, and the removal of code that nothing uses.
>
> ## The steps' total
>
> Start in `src/Salon.UI/Components/PlanCommands.razor`, in `div.plan-budget`. The line above the fold shows `plan.Budget ?? plan.WorkedOut?.Total`. The fold is `details.plan-account`, and its summary already tells the two cases apart by `plan.Budget is null`. The total is `PlanBudget.Total` (`src/Salon.Core/PlanBudget.cs`), which includes the owner's share; `PlanBudget` needs no change.
>
> - The figure goes in the summary, so it is in view while the fold is closed. It is for the case where `plan.Budget` is set and `worked.Total` is not null, also where the two happen to be equal.
> - A summary is a control, so `TokenCount` may not stand in it: a shortened count there takes the focus and makes a second stop. Write the figure as text in the same form as the budget above it (`Format.ShortTokens` or `Format.Tokens`, as `TokenCount.razor` chooses), so that the two compare at a glance. The exact figure must stay reachable by pointer and keyboard, for example as a tip on the summary itself, which takes the focus already (`Format.TokensTip`).
> - Keep `SkipLast(1)`. The account's closing line calls the total "Budget:", which is untrue beside a budget the document names.
> - Unchanged: the fold "How it is worked out" where no budget is named, and the case with no total, where the account says why.
>
> ## The removal
>
> Besides the members the line names, these use them:
>
> - `src/Salon.UI/wwwroot/salon.css`: the two rules for `.plan-answer details.about` and `.plan-answer details li`. The general `details.about` rules are used elsewhere and stay.
> - `tests/Salon.Host.Tests/PlanResultTests.cs`: one assertion that `Details` is empty, in `An_approval_answers_with_a_verdict_alone_and_keeps_its_parts_in_its_message_and_a_refusal_gives_why`. Only that line goes.
> - `tests/Salon.UI.Tests/PlanColumnTests.cs`: `An_answer_detail_of_five_lines_or_fewer_is_open_and_a_longer_one_is_closed_with_its_count` tests only the removed fold, and goes with it.
>
> ## Tests
>
> In `tests/Salon.UI.Tests/PlanColumnTests.cs`, with the helpers `Unapproved(budget)` and `WorkedOut(past)`:
>
> - `A_documents_budget_is_the_one_shown_with_the_working_of_the_steps_and_a_number_may_be_given_in_its_place` has a named budget of 5,000 and a worked total of 7,000. It asserts the summary's whole text, which changes. This is the test to extend or copy for the missing total. Assert the figure in the `summary`, not only in the fold.
> - `A_plan_not_approved_shows_the_worked_out_budget_and_its_account_and_is_approved_on_it` already asserts that the fold does not repeat the total where it is the budget. Keep that.
>
> ## Docs
>
> - `docs/salon/manual/page.md`: the sentence to remove begins "A detail is open where it has five lines or fewer", in the passage on a move's answer. The sentences round it speak of "no fields or details"; make them agree. In the item "The column leads with the person", the passage on the fold says it "leaves out the total"; that is now true only where the total is the budget.
> - `docs/salon/styles/layout.md`, "The right-hand column": the one-home rule's item on a plan's budget, and the item "A plan's move is answered in parts", which lists "folded details" and says that an approval's answer has "no details".
>
> ## Looking at it
>
> The scene `plan-budget` in `src/Salon.Mock/Scenes.cs` has the three cases: a plan whose document names 20,000,000 and has a worked total, one on the worked total alone, and one with neither. Look at all three in light and dark, at desk width and 390 pixels, with the fold closed and open. Look also at a move's answer, for example in the scene `plan-results`.
>
> The gate SAL-PL-112e is judged from your account. Say what the summary reads in each of the three cases, and which themes and widths you looked at, and name any you did not.
>
> The step's line, as the user approved it: **Steps' total beside a named budget.** In `PlanCommands.razor`, where a plan not approved names its own budget and a total is worked out from its steps, the fold "What its steps come to" gives that total, the owner's share included, in view in its summary, so that the person need not add two lines to compare it with the budget asked. Where the budget is the worked total itself, the fold does not repeat it, as now. No move's answer gives details any more, so `PlanResult.Details` and `PlanDetail` are removed from `src/Salon.UI/ITaskCommands.cs`, with the fold that draws them in `PlanAnswer.razor` and its styles in `salon.css`; facts, warnings and the next step stay. `docs/salon/manual/page.md` loses its sentence on when a detail is open, and it and `docs/salon/styles/layout.md` say that the fold gives the steps' total beside a budget the document names. Tests in `tests/Salon.UI.Tests/PlanColumnTests.cs` catch the total missing beside a named budget and the total shown twice where it is the budget.
>
> This is step SAL-PL-112g of the plan in docs/salon/plans/SAL-PL-112-plan-column-shows-each-fact-once.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The work is finished and the report is sent; I'm writing up the result now.  When a plan not yet approved names its own budget, the closed fold now shows the steps' total, owner's share included, in its summary. `PlanResult.Details` and `PlanDetail` are gone. The build passed, and the selected `PlanColumnTests` and `PlanResultTests` passed (151 UI and 12 Host tests ran); `check` runs the full first tier.  **Changes** - **Summary figure** (`PlanCommands.razor`): written as plain text, shortened the same way as the budget above it. The summary's tip gives the exact figure ("Weighted tokens: 14,466,667"), so there is no second stop for the keyboard. `SkipLast(1)` is kept. - **Removal:** the unused members, their fold in `PlanAnswer.razor`, the two CSS rules, the one Host assertion and the test for the removed fold. - **Tests:** the named-budget test now asserts the whole summary. One new test covers a shortened total: exact figure in the tip, nothing focusable inside the summary. The existing test still checks that the total is not repeated where it is the budget. - **Docs:** `page.md` and `layout.md` updated as the task described. SAL-PL-112g is ticked.  I changed no files beyond those the plan lists.  **What the summary reads in scene `plan-budget`**  \| Case \| Budget line \| Fold summary \| \|---\|---\|---\| \| Document names 20,000,000 (DEM-PL-1) \| Budget 20.0M tokens \| What its steps come to: 14.4M tokens \| \| Worked total only (DEM-PL-2) \| Budget 14.4M tokens \| How it is worked out \| \| Neither (DEM-PL-3) \| Budget None \| How it is worked out (starts open and says why) \|  **What I looked at** - **Budget cases:** all three, fold closed and open, in light and dark, at 1440 pixels (desk width) and 390 pixels. - **Tip:** by pointer and by keyboard, on desk width in light only. The next Tab went straight to "Territory". - **Move answers** (scene `plan-results`): an approval and a refusal, at desk width in light and at 390 pixels in dark. Both show a verdict, plus the warning for the refusal, and no folds. - **Not looked at:** a landing's answer, and move answers in desk-width dark or 390-pixel light. | 129560 | 0d43cf5a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: pass | 149490 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `ACF917A978FD6256`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 13,837 tests passed

## Tool calls

- implement attempt 1: `read_file` 43, `search_files` 12, `build` 1, `test` 1, `look` 7, `plan_step` 1
- review attempt 1: `read_file` 17, `search_files` 8, `build` 1, `look` 9, `test` 1

## Friction

None the log has.

## Files reported changed

- `docs/salon/manual/page.md`
- `docs/salon/styles/layout.md`
- `src/Salon.UI/Components/PlanAnswer.razor`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/ITaskCommands.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Host.Tests/PlanResultTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
