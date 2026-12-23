---
task: 20261222-2203-reviewed
address: SAL-TK-675
workflow: reviewed
steps: SAL-PL-64a
stopped: reviewed
started: 2026-12-22T11:03:50Z
ended: 2026-12-22T11:20:51Z
branch: sal/tk-675
base: 45cb6b206787298ad595716316f78ae101d25831
tokens: 111612
by-model: claude-opus-5-5=36275, claude-sonnet-5-5=39062
budget: 0
---

# Task 20261222-2203-reviewed

## Task

> Make salon read documents in `docs/salon/plans/declined/` as plans that are declined. Later steps add the refusals, the move itself and the page. This step only reads the folder and checks against it.
>
> Where, as the plan's branch stands now:
> - `src/Salon.Engine/PlanFiles.cs`: add `DeclinedFolder = Plans.Folder + "/declined"` next to `DoneFolder` (line 12). Add `IsDeclined(path)`, modelled on `IsFinished` (line 58). Add `Declined(path)`, modelled on `Finished(path)` (line 68), which gives the path in `declined/` with the same file name. Add `DeclinedFolder` to the folders that `Documents` enumerates (line 71). That way `PathsOf`, `HighestNumber`, `Texts`, `Stamp` and `Read` all see it. `Read` (line 47) sets `Declined = IsDeclined(file.path)` beside `Finished`. Update the class summary. Leave `ReadAt` as it is.
> - `src/Salon.Engine/CurrentPlans.cs` line 114: set `Declined = PlanFiles.IsDeclined(path)` beside `Finished`.
> - `src/Salon.Core/Plans.cs`: `PlanDocument` gains `public bool Declined { get; init; }` beside `Finished` (line 120), with a summary saying its document is in `declined/`. `Binding` (line 935) returns nothing for a declined plan either. Add `DeclinedPlan` to `PlanProblemCode` (near `UnknownPlan`, line 76). In `CheckTogether` (about line 1130), the plan that is waited on is found in `byAddress`. Where that plan is `Declined` and the waiting step is not ticked (dropped steps are already skipped by the loop), add `PlanProblemCode.DeclinedPlan` with the message `$"{Called(step)} comes after {after}, which was declined."`, then `continue`. This yields e.g. "Step b comes after SAL-PL-62, which was declined." A ticked step gets no problem from that wait. A wait on a plan with no document keeps the current `UnknownPlan` message. Check whether any switch over `PlanProblemCode` elsewhere needs the new member.
> - `src/Salon.Core/PlanChoices.cs` lines 229, 235 and 267: these test `!plan.Approved && !plan.Finished`. Each test also excludes `plan.Declined`, so a declined plan is not held as an unapproved one.
>
> Tests:
> - In `tests/Salon.Core.Tests/` (find the existing `CheckTogether`/`UnknownPlan` tests and add tests beside them):
>   - A step of an unapproved plan that comes after a declined plan is refused with `DeclinedPlan` and that exact message.
>   - The same step, ticked, is not refused.
>   - An approved plan's step that waits on a plan with no document is still reported as `UnknownPlan`.
> - In `tests/Salon.Engine.Tests/` (beside the existing `PlanFiles` tests):
>   - A document in `docs/salon/plans/declined/` is found by `PathsOf`.
>   - `Read` marks it `Declined` and not `Finished`.
>   - It counts in `HighestNumber`, so the next address is above it.
>
> The tests catch a declined plan's address being handed to a new plan, and a plan that waits on a declined one passing its check.
>
> Do not touch `PlanLog`, `PlanTasks`, `PlanFinishing`, `StepTools` or the Specialist files. Those refusals are step b. Do not change or delete `docs/salon/plans/SAL-PL-62*` or any other plan document. No docs change in this step.
>
> Done when the build passes, the new tests and the existing Core and Engine tests pass, and each of the three files listed above reads and sets `Declined`.
>
> The step's line, as the user approved it: **Reading `plans/declined/` as plans.** In `src/Salon.Core/Plans.cs`, `PlanDocument` gains `Declined`, `Plans.Binding` holds nothing against a declined plan, and `Plans.CheckTogether` gives a step that is neither ticked nor dropped and comes after a declined plan a new `PlanProblemCode.DeclinedPlan` with the message "Step b comes after SAL-PL-62, which was declined.", in place of the "there is no plan" message. In `src/Salon.Core/PlanChoices.cs`, a declined plan is not held as an unapproved one (the three places that test `!plan.Approved && !plan.Finished`). In `src/Salon.Engine/PlanFiles.cs`, this step defines `DeclinedFolder`, `IsDeclined(path)` and `Declined(path)`, and `Documents` reads the folder, so `PathsOf`, `HighestNumber`, `Texts` and `Read` find a declined document and `Read` sets `Declined`. `src/Salon.Engine/CurrentPlans.cs` sets `Declined` as it sets `Finished`. Tests: in `tests/Salon.Core.Tests/`, a step of an unapproved plan that comes after a declined plan is refused with the new message and the same step ticked is not; an approved plan's steps waiting on a plan with no document are still refused as unknown. In `tests/Salon.Engine.Tests/`, a document in `declined/` is found by `PathsOf` and counts in `HighestNumber`, so the next address is above it. The fault they catch is a declined plan's address being given to a new plan, or a plan that waits on a declined one passing its check.
>
> This is step SAL-PL-64a of the plan in docs/salon/plans/SAL-PL-64-decline-a-plan-not-approved.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Salon now reads `docs/salon/plans/declined/` as declined plans. The build passes. I ran the three new tests, and `PlanTests`, `PlanFinishingTests` and `PlanChoices` through a selected run. I did not run the whole Core and Engine suites.  - **`PlanFiles.cs`:** I added `DeclinedFolder`, `IsDeclined` and `Declined`, and `Documents` now includes the folder. `Read` sets `Declined`. `ReadAt` is unchanged, and the class summary is updated. - **`CurrentPlans.cs`:** it sets `Declined` beside `Finished`. - **`Plans.cs`:**   - `PlanDocument` has `Declined`.   - `Binding` returns nothing for a declined plan.   - `PlanProblemCode.DeclinedPlan` is added.   - `CheckTogether` gives `DeclinedPlan` to an unticked step that waits on a declined plan, then continues. A ticked step gets no problem. A wait on a plan with no document still gives `UnknownPlan`.   - No other switch over `PlanProblemCode` needed the new member. - **`PlanChoices.cs`:** the three `!plan.Approved && !plan.Finished` tests also exclude `plan.Declined`.  The message is "Step b on line 2 comes after SAL-PL-62, which was declined." It includes "on line 2" because `PlanChoices.Called(step)` always adds the line, as your snippet used it. The approved wording in the task omits that part, so later steps' tests should expect the line.  I added three tests: - **Core, step after a declined plan:** one test covers the refusal with the exact message and the ticked step not being refused. - **Core, unknown plan:** an approved plan waiting on a plan with no document is still refused as `UnknownPlan`. - **Engine, declined document:** `PathsOf` finds it, `Read` marks it `Declined` and not `Finished`, and `HighestNumber` counts it.  I ticked `SAL-PL-64a`. No docs changed, and I added no packages or project references. | 39062 | 6498111a |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: PlanFiles summary has lost its comma or 'and'   `src/Salon.Engine/PlanFiles.cs:7-8` now reads "those in the plans folder the finished ones in its <c>done/</c> and the declined ones in its <c>declined/</c>". The 'and' was removed and no comma replaced it. It should read "those in the plans folder, the finished ones in its <c>done/</c> and the declined ones in its <c>declined/</c>". A step that touches this file next, such as SAL-PL-64c, can mend it. - follow-up: The message carries 'on line N', unlike the plan's wording   `CheckTogether` gives "Step b on line 2 comes after SAL-PL-2, which was declined." This is because `Called(step)` adds the line. The task asked for `Called(step)`, and the `UnknownPlan` message beside it uses `Called(step)` too, so the code is right. SAL-PL-64a and SAL-PL-64c in the plan quote the message without the line, so SAL-PL-64c's test of the plan check should expect the line. | 72550 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,666 tests passed

## Tool calls

- implement attempt 1: `read_file` 5, `search_files` 9, `test` 3, `build` 1, `plan_step` 1
- review attempt 1: `read_file` 3, `search_files` 2

## Friction

- waited: 9 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: PlanFiles summary has lost its comma or 'and'   `src/Salon.Engine/PlanFiles.cs:7-8` now reads "those in the plans folder the finished ones in its <c>done/</c> and the declined ones in its <c>declined/</c>". The 'and' was removed and no comma replaced it. It should read "those in the plans folder, the finished ones in its <c>done/</c> and the declined ones in its <c>declined/</c>". A step that touches this file next, such as SAL-PL-64c, can mend it. - follow-up: The message carries 'on line N', unlike the plan's wording   `CheckTogether` gives "Step b on line 2 comes after SAL-PL-2, which was declined." This is because `Called(step)` adds the line. The task asked for `Called(step)`, and the `UnknownPlan` message beside it uses `Called(step)` too, so the code is right. SAL-PL-64a and SAL-PL-64c in the plan quote the message without the line, so SAL-PL-64c's test of the plan check should expect the line."

## Files reported changed

- `src/Salon.Core/PlanChoices.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Engine/CurrentPlans.cs`
- `src/Salon.Engine/PlanFiles.cs`
- `tests/Salon.Core.Tests/PlanTests.cs`
- `tests/Salon.Engine.Tests/PlanFinishingTests.cs`
