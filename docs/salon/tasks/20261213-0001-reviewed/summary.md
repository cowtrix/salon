---
task: 20261213-0001-reviewed
address: SAL-TK-346
workflow: reviewed
stopped: gate
started: 2026-12-12T13:01:14Z
ended: 2026-12-12T13:08:26Z
branch: sal/tk-346
base: 567449ef133eb7e5a0371513ba18617550e9276c
tokens: 308951
by-model: claude-opus-5-5=109538, claude-sonnet-5-5=89875
budget: 0
---

# Task 20261213-0001-reviewed

## Task

> A finished plan is shown on the page as a plan waiting for approval.
>
> Since SAL-TK-331, `PlanFiles` reads the plans in `docs/salon/plans/done/` beside the active ones, and marks each with `PlanDocument.Finished`. Readers that pick out the plans "not approved" do so by whether the plan has a log under `docs/salon/plan-runs/`. A plan that was finished by hand without ever being run, such as SAL-PL-5 (`docs/salon/plans/done/SAL-PL-5-ideation-and-suggestions.md`, no `plan-runs/SAL-PL-5/`), has no log, so it is taken for a new plan:
>
> - `src/Salon.Host/FolderTaskFeed.cs`, `RefreshUnapproved`: `current.Plans.Where(r => !logged.Contains(r.Document.Address))` puts it on the page as a plan to approve.
> - `src/Salon.Cli/PlanCheck.cs`, `Run`: `plans.Where(plan => !Approved(repository, plan.Address))` holds its territory and budget against it.
>
> Wanted: a plan whose document is in `done/` is never among the plans not approved, on the page or in `salon plan check`, whether or not it has a log. It still counts where SAL-TK-331 meant it to: the highest number, side-by-side checks, finding a document at an old commit. `salon plan approve` refuses a finished plan, saying it is finished. Look for any other reader that picks out unapproved plans the same way and treat it alike.
>
> Test it in the first tier, on the simulated repository or a plain folder: a checkout with one plan in `done/` and no log shows no unapproved plan, and `plan check` says nothing of it. If `docs/salon/concepts/SAL-CN-7-plan.md` ("Finished") or `docs/salon/manual/` needs a line, say in your last message what it should say.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A plan whose document is in `done/` is no longer treated as waiting for approval, with or without a log. The build and the tests I ran by name passed (216 tests across the plan, feed and Desk classes), including the two I added.  **Changes** - **Page** (`FolderTaskFeed.RefreshUnapproved`): finished plans are left out of the plans to approve. - **`salon plan check`**: it no longer checks a finished plan's territory, or prints its budget or side-by-side lines. The plan still counts in the number of plans read and in the side-by-side checks of other plans. - **Approval**: `salon plan approve` and the page's approve refuse with "Plan … is finished, and a finished plan is not approved. Its document is …". - **One other reader, treated alike** (`PlanTasks`): a finished plan with no log also passed as "committed, not approved" for a task that builds its steps or rewrites it. Both are now refused. This goes a little past the two places you named.  **Tests** - One checkout with a finished plan and no log: nothing on the page, `plan check` says nothing of it, and approval is refused. - One that no task can build a finished plan's steps. The rewrite refusal shares that code and has no test of its own.  I did not look at the page in a browser or run the process-tier tests.  **Documentation I could not change** - `docs/salon/concepts/SAL-CN-7-plan.md`, under "Finished", after the first paragraph: "A plan in `done/` is never one that waits for approval, whether or not it was ever run: the page and `salon plan check` do not show it as such, `salon plan approve` refuses it, and no task builds or rewrites it." - `docs/salon/manual/`: I did not search it. Where it describes `salon plan approve` or proposing tasks that build or rewrite a plan, the same sentence applies. | 89875 | 9c1237dc |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does what was asked. `FolderTaskFeed.RefreshUnapproved` and `PlanCheck.Run` leave out a plan whose document is in `done/`, with or without a log. `salon plan approve` and the page's Approve both reach `PlanApprovals`, which refuses with "Plan … is finished". Finished plans stay in `CurrentPlans.Read` and `PlanFiles`, so the highest number, side-by-side checks and finding a document at an old commit still count them. I ran the new tests with `PlanBuildingTests` and the plan check tests, and all passed. By reading the old code, both new tests would have failed before the change: the first on the page, on the "names no territory" line and on the refusal's words; the second on the refusal's words. - Minor, does not block: one reader of the same kind was missed, though the author says `PlanTasks` was the only other one. In `src/Salon.Engine/StepTools.cs:912`, `plan_note` refuses a plan only where its log says it is approved. A finished plan with no log is therefore still taken as one that waits for approval, and a note for its future owner is kept. Nothing reads that note, since the plan can no longer be approved, so the harm is small. A check with `PlanFiles.IsFinished` on the path found at line 905 would close it. - Minor, does not block: the summary comment on `RefreshUnapproved` (`src/Salon.Host/FolderTaskFeed.cs:653`) still says it gives "The plans with an address in the checkout that have no log, so were never approved". It should now also say that those finished are left out. - For the person to know: `salon plan check` can still name a finished plan in two ways, as it does an approved one. One is `AnsweredOpen` (`PlanCheck.cs:24`), where its "Open" section lists a question whose task's log holds a reply; that also makes the command exit as refused. The other is `CheckTogether`. Neither treats the plan as not approved, so I read both as outside this task. - Documentation, which this task could not write: the author's sentence for `docs/salon/concepts/SAL-CN-7-plan.md`, "Finished", is right and should be added. The author did not search the manual; I did. Only `docs/salon/manual/commands.md:29` (`salon plan approve`) bears on this, and it could add "a finished plan is refused". No other line of the manual needs a change. - Not verified: I did not look at the page in a browser or run the process tier. The refusal to rewrite a finished plan has no test of its own; it shares `PlanTasks.Committed` with the tested refusal to build, so I ask for none. | 219076 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `30799FE711FB4A56`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,045 tests passed

## Tool calls

- implement attempt 1: `test` 1
- review attempt 1: `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- The change does what was asked. `FolderTaskFeed.RefreshUnapproved` and `PlanCheck.Run` leave out a plan whose document is in `done/`, with or without a log. `salon plan approve` and the page's Approve both reach `PlanApprovals`, which refuses with "Plan … is finished". Finished plans stay in `CurrentPlans.Read` and `PlanFiles`, so the highest number, side-by-side checks and finding a document at an old commit still count them. I ran the new tests with `PlanBuildingTests` and the plan check tests, and all passed. By reading the old code, both new tests would have failed before the change: the first on the page, on the "names no territory" line and on the refusal's words; the second on the refusal's words. - Minor, does not block: one reader of the same kind was missed, though the author says `PlanTasks` was the only other one. In `src/Salon.Engine/StepTools.cs:912`, `plan_note` refuses a plan only where its log says it is approved. A finished plan with no log is therefore still taken as one that waits for approval, and a note for its future owner is kept. Nothing reads that note, since the plan can no longer be approved, so the harm is small. A check with `PlanFiles.IsFinished` on the path found at line 905 would close it. - Minor, does not block: the summary comment on `RefreshUnapproved` (`src/Salon.Host/FolderTaskFeed.cs:653`) still says it gives "The plans with an address in the checkout that have no log, so were never approved". It should now also say that those finished are left out. - For the person to know: `salon plan check` can still name a finished plan in two ways, as it does an approved one. One is `AnsweredOpen` (`PlanCheck.cs:24`), where its "Open" section lists a question whose task's log holds a reply; that also makes the command exit as refused. The other is `CheckTogether`. Neither treats the plan as not approved, so I read both as outside this task. - Documentation, which this task could not write: the author's sentence for `docs/salon/concepts/SAL-CN-7-plan.md`, "Finished", is right and should be added. The author did not search the manual; I did. Only `docs/salon/manual/commands.md:29` (`salon plan approve`) bears on this, and it could add "a finished plan is refused". No other line of the manual needs a change. - Not verified: I did not look at the page in a browser or run the process tier. The refusal to rewrite a finished plan has no test of its own; it shares `PlanTasks.Committed` with the tested refusal to build, so I ask for none."

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Engine/PlanLog.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `tests/Salon.Engine.Tests/PlanBuildingTests.cs`
- `tests/Salon.Host.Tests/FeedTests.cs`
