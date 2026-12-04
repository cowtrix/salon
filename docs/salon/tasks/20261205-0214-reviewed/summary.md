---
task: 20261205-0214-reviewed
address: SAL-TK-205
workflow: reviewed
steps: SAL-PL-18b
stopped: reviewed
started: 2026-12-04T15:14:53Z
ended: 2026-12-04T15:27:26Z
branch: sal/tk-205
base: 8954d6cac40df2e1c09e21fa40e6570d0dcf1781
tokens: 228871
by-model: claude-opus-5-5=32226, claude-sonnet-5-5=164419
budget: 0
---

# Task 20261205-0214-reviewed

## Task

> Build your step as its line says; the line is the requirement, this is where to look. Read in the plan's branch, nothing run. Line numbers are approximate.
>
> Places that read other plans from the checkout:
> - `src/Salon.Cli/PlanCheck.cs`: `Run` reads with `PlanFiles.Read` and `PlanFiles.Texts` (line 12-23). `OnBranches` (line 94) already reads approved, unended plans from their branches, skipping those `PlanSideBySide.Ended` and saying which cannot be read, but only for the side-by-side lines. `Approve` (line 186) reads the checkout again for those lines.
> - `src/Salon.Engine/PlanLog.cs`, `PlanApprovals.Approve` (line 204): `PlanFiles.Read(root)`, then the loop that refuses uncommitted changes for the document of every needed plan and `salon.json`; `AnsweredOpen.Refusals` reads the named plan's own file.
> - `src/Salon.Engine/PlanChanges.cs`, `Read` (line 71): the changed plan comes from its branch already, the others from the checkout.
> - `PlanView.OfUnapproved` (`src/Salon.Core/PlanView.cs`) is called from `src/Salon.Host/FolderTaskFeed.cs`, `RefreshUnapproved` (line 451-505). Its stamp already includes the tips of the branches it has read; see that a change on a needed plan's branch refreshes the page.
>
> `PlanFiles.Read` has other callers (for example `PlanPricing.cs`, `PlanBranches.cs`, `PlanTasks.cs`, `StepTools.cs`, `Driver.cs`). The step names which must use the one reader; follow where those named readers get their plans from, and do not change others beyond what the line asks. If you see another that reads a stale copy, say so in your last message.
>
> Say in your last message how a plan whose branch or document cannot be read there is treated by each caller. `docs/salon/design.md` says which copy is read.
>
> Tests include an approval that passes because of a change that only the needed plan's branch holds.
>
> The step's line, as the user approved it: **Read plans from their branches.** One reader in `src/Salon.Engine` gives the document of an approved, unended plan from the plan's branch, and every other plan from the checkout. `salon plan check`, `PlanApprovals`, `PlanChanges.Read` and the callers of `PlanView.OfUnapproved` use that reader. An approval is not refused for uncommitted changes to the checkout's copy of a plan read from a branch. `design.md` says which copy is read. Tests cover an approval that passes because of a change that only the needed plan's branch holds.
>
> This is step SAL-PL-18b of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step SAL-PL-18b is built and ticked. The build passes with no errors, and the tests I selected passed in the final runs. One test I added failed once because it expected the wrong message; I corrected it and it passed. I did not run the whole suite, and I ran the process tier only where my selected names reached it.  ## What changed - **The reader:** `CurrentPlans.Read` in the new file `src/Salon.Engine/CurrentPlans.cs` gives an approved, unended plan's document from its branch, and every other plan from the checkout. A plan has ended once it is declined or its last gate has landed. - **Callers:** `salon plan check` (including the side-by-side lines after `plan approve`), `PlanApprovals`, `PlanChanges.Read` and the page's view of unapproved plans (`FolderTaskFeed`) now use it. It replaces `PlanCheck.OnBranches`. - **Uncommitted changes:** an approval no longer refuses them in the checkout's copy of a needed plan that is read from its branch. The check still applies to the named plan, `salon.json` and needed plans read from the checkout. - **Page refresh:** the existing stamp already includes branch tips. A new `FeedTests` test shows the refusals updating when a needed plan's branch changes and when it is deleted. - **Docs:** `design.md` has a new point 11 in section 2 saying which copy is read, and the bullet about the page's view of unapproved plans is adjusted. - **Tests:** they include an approval that passes only because of a change on the needed plan's branch. I also changed one existing test in `PlanTerritoryTests` to pass the simulated source control to `PlanCheck.Run`.  ## When a plan's log, branch or document there cannot be read The reader keeps the checkout's copy, if there is one, and marks the plan as unread.  \| Caller \| What happens \| \|---\|---\| \| `salon plan check` \| Says why, checks the checkout's copy, and names none of its steps as running side by side. This alone does not make the check fail. \| \| `salon plan approve` and the page's Approve (`PlanApprovals`) \| Refused if the named plan needs that plan, directly or through others. Otherwise no effect. \| \| `PlanChanges.Read` (proposing or approving a change) \| Refused in the same case. \| \| The page's view of unapproved plans \| The same reason is listed among the approval's refusals. The unread plan is not counted as running side by side. \|  Refusing in these cases is my choice, since the step line does not cover them. The alternative was to judge against a copy that may be out of date.  ## Other places that still read the checkout or a worktree I left these alone because the step does not name them: - **Budgets:** `PlanPricing.Read` takes plan documents from the checkout, so an approved plan's stale copy can affect a worked-out budget. - **New addresses:** `PlanAddressing.Give` (`salon plan address`) checks a new plan against the checkout's copies of the others. It could refuse a wait on a step that only a branch holds. - **The `plans` check:** `CheckRuns` in `PlanBranches.cs` reads the task's worktree, so it can disagree with `salon plan check` about a wait on an approved plan. Step c touches this check. | 164419 | bf720dfe |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Pass. The change matches the step's line. `CurrentPlans.Read` in `src/Salon.Engine/CurrentPlans.cs` is the one reader. It reads an approved plan that has not ended from its branch (using `PlanSideBySide.Ended`) and every other plan from the checkout. It also lists the plans it could not read, with the reason. - It is used where the line asks: `PlanCheck.Run` and `PlanCheck.Approve`, `PlanApprovals.Approve`, `PlanChanges.Read`, and `FolderTaskFeed.RefreshUnapproved`, which is the caller of `PlanView.OfUnapproved`. The old `OnBranches` in `PlanCheck` is removed and its logic moved into the reader, so nothing is duplicated. - `PlanApprovals.Approve` (src/Salon.Engine/PlanLog.cs:308-310) no longer checks for uncommitted changes in the checkout's copy of a needed plan that is read from its branch. It still checks the plan being approved, `salon.json` and needed plans read from the checkout. - How a plan whose log, branch or document cannot be read is treated, by caller: - `salon plan check` says the plan is left out of what runs side by side, and checks the checkout's copy where there is one. - An approval or a change of a plan that needs it is refused (`CurrentPlansRead.Refusals`). - The page adds the same refusal to the unapproved plan's view. - The page refreshes when a needed plan's branch changes. The stamp in `RefreshUnapproved` already holds each approved plan's branch tip and whether it has ended. A branch that is deleted or cannot be read drops out of `_read`, which also changes the stamp. The new feed test covers a commit on the branch and a deleted branch. - Tests: `A_plan_is_approved_on_a_change_that_only_the_needed_plans_branch_holds` is the approval the line asks for. Other new tests cover uncommitted changes in the checkout's copy, a needed plan that has ended, a branch that cannot be read, `plan check`, `PlanChanges`, and the page. I ran `PlanApprovalTests`, `PlanTerritoryTests`, the `PlanCheck`/`PlanChange` tests and the `FolderTaskFeedTests` cases: all passed. The new feed test is in the process tier, which the workflow's own check does not run, so this was its only run. - `design.md` section 2, point 11 says which copy each caller reads, and the plan's step b is ticked. Both fit the code. - Left as they were, as the design now records: a task's `plans` check reads its worktree's plans, and `PlanPricing` works out budgets from the checkout. Other callers of `PlanFiles.Read` (`PlanBranches`, `PlanTasks`, `StepTools`, `Driver`) were not changed. I did not check each of them for stale reads. | 64452 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,075 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2, `report` 1, `plan_step` 1
- review attempt 1: `test` 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/CurrentPlans.cs`
- `src/Salon.Engine/PlanChanges.cs`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Engine.Tests/PlanApprovalTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
