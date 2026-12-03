---
task: 20261203-2027-reviewed
address: SAL-TK-128
workflow: reviewed
steps: SAL-PL-10c
stopped: reviewed
started: 2026-12-03T09:27:18Z
ended: 2026-12-03T09:59:23Z
branch: sal/tk-128
base: b82d6e6205055edcfd6852343b3a38202e706744
tokens: 198887
budget: 0
---

# Task 20261203-2027-reviewed

## Task

> Wanted: it is said. `salon plan show`, the plan's summary and the landing on the page say which checks were carried and the commit they passed at. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
>
> Read docs/salon/plans/SAL-PL-10-checks-carried-over.md. Its point here: a landing that ran nothing must not be taken for one that ran. Carrying is built and merged already; this step only reports it, and changes no rule of when a check is carried.
>
> What the log holds:
> - `CarriedCheck(Check, From, Changed)` in `src/Salon.Core/PlanRun.cs`: the check, the commit it was run and passed at, and how many paths differ between that commit and the one checked. `BranchChecked` and `LandingChecked` each have `Carried` beside `Passed` (the checks run there that passed). A task's merge carries none. `src/Salon.Engine/PlanCarry.cs` decides it.
> - `PlanState` keeps nothing of what was carried, so what reports it must read the events or have the state keep it.
> - A run may carry some checks and run others, or carry all. It may also fail with some carried. A landing's gate can be shown by a recheck (`BranchRechecked`) after a `LandingChecked` that failed: the checks that run carried are still carried for that landing (see `Unpassed` in `PlanRechecks.cs`). A run recorded late, for a commit the branch has passed, must not be taken for how the newer commit stands.
>
> Where:
> - `salon plan show`: `src/Salon.Cli/PlanCheck.cs`, around what it prints of a failed check and of a waiting or approved landing, which now says the commit "passed the landing's checks".
> - The summary: `src/Salon.Core/PlanSummary.cs`, which is built from the log's events (its Landings section is one place).
> - The page: `PlanView` and `PlanLandingView` in `src/Salon.Core/PlanView.cs`, and the Landing section of `src/Salon.UI/Components/PlanCommands.razor`. `src/Salon.Host/FolderTaskFeed.cs` builds the view and compares old and new to see whether it moved (`a.Landing == b.Landing`): a list in a record compares by reference, so keep that comparison true.
>
> Done when: tests in `Salon.Core.Tests` and `Salon.UI.Tests` show that carried checks are named with the commit each passed at, in the summary and on the page's landing, including where every check was carried, and that a landing whose checks all ran says nothing of carrying. `salon plan show` says the same. Build and tests pass.
>
> The step's line, as the user approved it: It is said. `salon plan show`, the plan's summary and the landing on the page say which checks were carried and the commit they passed at. Tests in `Salon.Core.Tests` and `Salon.UI.Tests`.
>
> This is step SAL-PL-10c of the plan in docs/salon/plans/SAL-PL-10-checks-carried-over.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step SAL-PL-10c and ticked it: `salon plan show`, the plan summary and the landing on the page now name each carried check and the commit it passed at. No rule about when a check is carried has changed.  **How it works** - `PlanState` now keeps what was carried to each commit, separately for landing checks and for checks after taking in. It is matched by commit, so a run recorded late for an older commit isn't shown for a newer one. A recheck leaves the carried checks in place. - **`salon plan show`:** it lists carried checks under a failed check and under a waiting or approved landing, with how many paths changed since each passed. Where every check was carried, it no longer says the branch "passed the landing's checks". It says the checks were carried to it, then "No check was run there. Carried: …". - **Summary:** carried landing checks appear under "Landings". Checks carried after taking in get a new section, "Carried after taking in". - **Page:** the Landing section shows "Carried checks:", or "No check run. All carried:", with one line per check. The number of changed paths is in a tip on each line. - **Page refresh:** `PlanLandingView` has a new `Same` method, which `FolderTaskFeed` uses so that comparing the carried list doesn't make the page look changed every time.  Where all checks ran, none of the three says anything about carrying. I added no packages or project references.  **Tests** - The new tests are in `Salon.Core.Tests` (`PlanCarriedTests`) and `Salon.UI.Tests` (`PlanColumnTests`), plus one for `salon plan show` in `Salon.Engine.Tests`. - The build passes, as do the 113 tests in the classes I ran by name.  **Not verified** - I didn't run the process-tier tests, including any that exercise the server's feed. - I didn't take a picture of the page, so the new list's styling hasn't been checked by eye. | 126476 | f2aec3ae |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.UI.Tests.NoNativeTitleTests.No_razor_file_keeps_a_tit…` | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The check failed because the page's list of carried checks used a native `title` hint. It now uses `data-tip`, the project's tooltip, in `src/Salon.UI/Components/PlanCommands.razor`. That is the only change in this attempt.  **What the step reports (built in attempt 1):** - **`salon plan show`** lists carried checks with the commit each passed at, for a failed check and for a waiting or approved landing. Where no check was run there, it no longer says the commit "passed the landing's checks". - **The plan's summary** names carried checks under Landings, and under "Carried after taking in". - **The page's landing** shows "Carried checks:", or "No check run. All carried:", with each check and its commit. The number of paths changed since is in the tip. - **State:** `PlanState` now keeps what was carried to each commit. `PlanLandingView.Same` compares the carried checks one by one, and `FolderTaskFeed` uses it to tell whether the view moved.  Step `c` was already ticked in the plan's document, so I did not call `plan_step` again.  **Verification:** the build passes. `NoNativeTitleTests`, `PlanColumnTests`, `PlanCarriedTests` and `TooltipComponentTests` pass (41 tests), and so does `PlanCarryTests` (14 tests), which includes what `salon plan show` prints. I did not run the whole suite, which salon's checks do next. I did not look at the page in a browser. | 42355 | 717fbbfe |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. The change does what SAL-PL-10c asks. `PlanState` now keeps what was carried, per commit, in `LandingCarried` and `TookInCarried`, and `CarriedAt` looks it up by the commit being shown. So a run recorded late for an older commit is not read as how the newer one stands. A recheck after a failed `LandingChecked` keeps what that run carried. A task's merge carries none. - `salon plan show` (`src/Salon.Cli/PlanCheck.cs`) names the carried checks under a failed check. The order it picks the failure in (taking in, then landing, then task) matches `PlanState.Escalation`. It also names them under a waiting landing, which says 'has the landing's checks carried to it' where no check ran, and under an approved landing. - The summary (`src/Salon.Core/PlanSummary.cs`) names carried checks, with the commit each passed at, in the Landings section and in a new 'Carried after taking in' section. A run in which every check ran adds no line about carrying. - The page: `PlanLandingView` gains `Carried`. `FolderTaskFeed.Same` now compares the landing through `PlanLandingView.Same`, which compares the carried checks one by one, so a fresh read of the same log still counts as unchanged. - Tests: `PlanCarriedTests` in `Salon.Core.Tests` covers some checks carried, every check carried, a failed run, a recheck, carrying at another commit or on the branch not shown as the landing's, landings that ran every check, and the `Same` comparison. `PlanColumnTests` in `Salon.UI.Tests` covers the landing section with some or all checks carried, and with none. An Engine test covers `salon plan show`. Ticking c in the plan is right: the step is built whole. - Minor, not blocking: `LandingCarried` and `TookInCarried` gain an entry for each commit that had checks carried, and none is ever removed. The lists stay small in practice. - Not verified by me: my own run of the new tests was still waiting for the machine when this step's time ran short. `PlanCarryTests` carries no tier trait, so it is in the first tier, and the task's `test` check (6,350 passed) included it and the other new tests. I did not look at the rendered page. | 30056 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.UI.Tests.NoNativeTitleTests.No_razor_file_keeps_a_tit…`
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,350 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- implement attempt 2: `build` 3, `test` 2
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Host/FolderTaskFeed.cs`
- `src/Salon.UI/Components/PlanCommands.razor`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Core.Tests/PlanCarriedTests.cs`
- `tests/Salon.Engine.Tests/PlanCarryTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
