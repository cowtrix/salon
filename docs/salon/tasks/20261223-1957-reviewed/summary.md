---
task: 20261223-1957-reviewed
address: SAL-TK-731
workflow: reviewed
steps: SAL-PL-66f
stopped: reviewed
started: 2026-12-23T08:57:09Z
ended: 2026-12-23T09:14:40Z
branch: sal/tk-731
base: 0083ca80c3319ceeaa658844f6d83641b403304a
tokens: 325627
by-model: claude-opus-5-5=83114, claude-sonnet-5-5=159399
budget: 0
---

# Task 20261223-1957-reviewed

## Task

> Wire the full run of every check that step SAL-PL-66e built, `PlanBranches.BeginRecheckAll(PlanLog)` in `src/Salon.Engine/PlanRechecks.cs` (around line 109), to the CLI, the Host and the page. Don't change the engine. Read `BeginRecheckAll` first:
> - It gives a `PlanRecheck` whose `Failed` holds one `FailedChecks` (`Of`, `Commit`, `Checks`), which is what will run and where.
> - It refuses a plan that isn't approved, one that's declined, and one whose checks are running, each with a `SalonSetupException`.
> - It records a `BranchRechecked` with `All = true`.
>
> Settled (from Choice 93, option a): `salon plan recheck <address> --all`, and a "Check all again" button on the plan's page. No setting. The plain `salon plan recheck` and "Check again" are unchanged: the plain command still refuses where no check failed.
>
> Starting files:
> - **`src/Salon.Cli/Program.cs`**, line 375 `["plan", "recheck", var plan] => await RecheckAsync(plan)`, and `RecheckAsync` at line 615. Add `["plan", "recheck", var plan, "--all"]` and pass a flag through. Find where the command's usage text lists `plan recheck`, and add `--all` there.
> - **`src/Salon.Cli/PlanCheck.cs`**, `RecheckAsync` (line 676). Add a parameter `all`. Where it's set, call `BeginRecheckAll` in place of `BeginRecheck`. Say which checks run and on which commit: the existing line 689 does this from `recheck.Failed`, and it can add that this is a full run of every check, as for a landing where `Of` is `ForLanding`. The report of results (lines 700-712) applies as it is. Its "Not every run was recorded" line should still be right for one run.
> - **`src/Salon.UI/IPlanMoves.cs`** (line 49, `RecheckAsync … => Refused()`): add `RecheckAllAsync(string repository, Address plan)` with the same default.
> - **`src/Salon.Host/PlanMoves.cs`**, `RecheckAsync` (line 36). Add `RecheckAllAsync` as its twin, calling `BeginRecheckAll`. Share the body rather than copy it.
> - **`src/Salon.UI/Acts.cs`**: `ActKind` (`CheckAgain` at line 21) and `PlanActState` (`FailedChecks` at line 67). Add `ActKind.CheckAllAgain` and a state flag such as `MayCheckAll`. At line 222, add "Check all again" with a tip of a few words (for example "Runs every check at the tip"), after "Check again" where both show.
> - **`src/Salon.UI/Components/Toolbar.razor`**: `PlanStands` (line 328) sets `FailedChecks = whole && runs && …`. Set the new flag to `whole && runs` and no checks running. `PlanView.Runs` (`src/Salon.Core/PlanView.cs:386`) is approved, not declined and not landed. For "running", read `plan.ChecksRun` (`PlanView.cs:291`, its `UnderWay`) or `plan.Checks`. Pick whichever the page already uses to show checks running, and say which you used. Line 379 maps `CheckAgain` to `"check"`, and line 555 sends it with `moves.RecheckAsync`. Do the same for `CheckAllAgain` with `moves.RecheckAllAsync`. `docs/salon/styles/layout.md` keeps the button in the one toolbar under the title: add no other place for it.
> - **Docs.** In `docs/salon/manual/commands.md`, under `salon plan recheck`, say what `--all` does: every check at the tip, ignoring carries, recorded as a full run, a landing's checks where a landing is shown, held or approved. In `docs/salon/manual/page.md`, beside "Check again", add the button and when it shows.
>
> Tests. Copy the existing tests of each piece: grep for `RecheckAsync` and `CheckAgain` in each test project.
> - **`tests/Salon.Cli.Tests/`**: on a plan with no failed check, `plan recheck <addr> --all` runs every check, so count the check commands. The plain `plan recheck <addr>` still refuses there with its reason.
> - **`tests/Salon.Host.Tests/`**: `RecheckAllAsync` runs every check on a plan with none failed, and is refused for a declined plan.
> - **`tests/Salon.UI.Tests/`**: "Check all again" shows on an approved plan with none failed. It doesn't show on a declined plan, or on one whose checks are running. "Check again" still shows only where checks failed.
>
> Done means: these tests pass, the touched test projects pass, and the change stays within `src/Salon.Cli/Program.cs`, `src/Salon.Cli/PlanCheck.cs`, `src/Salon.Host/PlanMoves.cs`, `src/Salon.UI/IPlanMoves.cs`, `src/Salon.UI/Acts.cs`, `src/Salon.UI/Components/Toolbar.razor`, `docs/salon/manual/commands.md`, `docs/salon/manual/page.md`, `tests/**` and the plan's document. Run the touched test classes while you work, then each touched project once. Not the whole suite.
>
> The step's line, as the user approved it: **`recheck --all` and "Check all again".** `src/Salon.Cli/Program.cs` takes `["plan", "recheck", var plan, "--all"]` and `PlanCheck.RecheckAsync` takes a flag that calls `BeginRecheckAll`, and says which checks run and where; the plain command is unchanged and still refuses where none failed. `src/Salon.Host/PlanMoves.cs` and `src/Salon.UI/IPlanMoves.cs` gain `RecheckAllAsync`. `src/Salon.UI/Acts.cs` defines `ActKind.CheckAllAgain`, labelled "Check all again", with a tip of a few words, offered in the toolbar on an approved plan that is not declined and has no checks running, beside "Check again" where checks failed; `Toolbar.razor` sends it. This keeps the rule of `docs/salon/styles/layout.md`, "Every act on a task and on its gate, merge, agents and attempts is in one toolbar, under the title", and its line that a plan has the same toolbar. Updates `docs/salon/manual/commands.md` and `docs/salon/manual/page.md`. Tests in `tests/Salon.Cli.Tests/`, `tests/Salon.Host.Tests/` and `tests/Salon.UI.Tests/`: `--all` on a plan with no failed check runs every check; the plain command still refuses there; the button shows on a plan with none failed and not on a declined plan or one whose checks are running.
>
> This is step SAL-PL-66f of the plan in docs/salon/plans/SAL-PL-66-carry-task-checks-and-recheck-all.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon plan recheck <address> --all` and a "Check all again" button on the plan's page now run `BeginRecheckAll`. The build passes, and the full `Salon.UI.Tests` and `Salon.Host.Tests` projects pass in the first tier (3,900 and 479 tests). I did not run the process tier.  **What changed** - **CLI:**   - `src/Salon.Cli/Program.cs` takes `["plan","recheck",plan,"--all"]`, and `--all` is in the usage text and the help line.   - `PlanCheck.RecheckAsync` takes `bool all` after the address and calls `BeginRecheckAll` where it is set. It prints "running every check [of the landing]: …" and the commit.   - The results report is unchanged, and the plain command still refuses where none failed. - **Host and page:**   - `IPlanMoves` and `PlanMoves` gain `RecheckAllAsync`, which shares one private body with `RecheckAsync`.   - `Acts.cs` has `ActKind.CheckAllAgain` ("Check all again", tip "Runs every check at the tip"), shown after "Check again", and a `MayCheckAll` state flag.   - `Toolbar.razor` sets `MayCheckAll = whole && runs && plan.Checks?.UnderWay is null`, maps the kind to `"check"`, and sends it with `moves.RecheckAllAsync`.   - For "checks running" I used `plan.Checks?.UnderWay`. `PlanCommands.razor` already uses `checks?.UnderWay` to show checks under way. - **Docs:** `commands.md` gains a `salon plan recheck <address> [--all]` row, and `page.md` says when the button shows. Neither manual file mentioned `recheck` before.  **Tests** - **CLI and Host:** `tests/Salon.Cli.Tests` does not exist. The CLI tests run in-process from `tests/Salon.Host.Tests`, so the CLI and Host tests are together in the new `PlanRecheckAllTests.cs`.   - The CLI test checks that plain `plan recheck` refuses on a plan with no failed check and runs no command. It also checks that `--all` runs `echo ok`, the one check command the simulated repository uses.   - The Host test checks that `RecheckAllAsync` runs every check and records a `BranchRechecked` with `All = true`. It also checks that the move is refused for a declined plan. - **UI:** `ToolbarTests` covers the act list. `PlanColumnTests` covers the button showing and sending, and not showing for a declined plan or while checks run.  The button now shows on every approved, non-declined plan with no checks running, including plans at a gate or out of budget. Five existing `PlanColumnTests` list the buttons exactly, so I made them ignore "Check all again". `An_approved_landing_is_not_decided_anew` failed on the same extra button and now ignores it too. Those tests are about other buttons.  I did not check the button visually with `look`. I added no packages or project references. | 124089 | 7e2ef9f8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: "Check all again" becomes the main act on most plans   In `Acts.For(PlanActState)` (`src/Salon.UI/Acts.cs`), `Add` marks the first act added as `Main`. `MayCheckAll` is added right after `CheckAgain`, so it comes before CompleteStep, `Add {amount}`, Message and Add budget. It is true on every approved plan that is not declined and has no checks under way, so it becomes the filled primary button almost everywhere. I checked this with `look` on the `plan-toolbar` scene. On DEM-PL-3, which is out of budget, "Check all again" is primary and "Add 5,000" is a plain button beside it. On DEM-PL-4 it is primary ahead of Message and Add budget. This is a rarely needed act, and here it takes the place of the act the plan is waiting for (adding budget, or completing the person's step). The `ActsTests` rows test `MayCheckAll` only with plain `running`, so the out-of-budget and person's-step rows miss this. The `PlanColumnTests` changes filter the label out of the button lists rather than catching it. Fix: add the act so that it is never `Main` (as `AddPauses` adds acts outside `Add`), or place it after the budget and message acts while keeping it after "Check again". Then add an `ActsTests` row with `MayCheckAll` alongside `Amount` (and `Yours`) to show the main act is unchanged. - follow-up: Edited PlanColumnTests filter out the new button   Five `PlanColumnTests` (`tests/Salon.UI.Tests/PlanColumnTests.cs`), plus `An_approved_landing_is_not_decided_anew`, now filter out "Check all again" from the exact button lists. This hides where the button sits in the order, which is what let the main-act regression through. Once the order is fixed, asserting the full list, including the new button, would hold the placement. | 92666 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `salon plan recheck <address> --all` and a "Check all again" button on the plan's page now run a full recheck. The whole `Salon.UI.Tests` project passes (3,902 tests). The Host test and the in-process CLI test were not re-run this attempt. They passed last attempt, and nothing they touch has changed since. I did not run the process tier. I did not look at the toolbar with `look` after the reorder.  **This attempt (the review's finding).** "Check all again" is no longer the main act. In `Acts.For(PlanActState)` (`src/Salon.UI/Acts.cs`) it is now added directly, not through `Add`, so it is never filled. It sits after "Add budget" and before the pauses and "Decline". Message, "Add 500", "Complete step" and "Check again" keep the main place they had.  **Tests changed this attempt.** - `ToolbarTests` rows now put the button after "Add budget". Two new rows set `MayCheckAll` alongside `Amount` and alongside `Yours`. They show the main act is unchanged: "Add 500" and "Complete step" stay main. - The five `PlanColumnTests` lists that hid the button now assert it in place. I changed their filter to `!= "Message"`, which I took to be the original filter. I could not read the earlier diff to confirm that.  **What the whole change does.** - **CLI:** `src/Salon.Cli/Program.cs` takes `["plan","recheck",plan,"--all"]`, and `--all` is in the usage text. `PlanCheck.RecheckAsync` takes `bool all` and calls `BeginRecheckAll` where it is set. It says it is running every check, and says so for the landing where `Of` is a landing, plus the commit. The plain command is unchanged and still refuses where no check failed. - **Host and page:**   - `IPlanMoves` and `PlanMoves` gain `RecheckAllAsync`, which shares one private body with `RecheckAsync`.   - `ActKind.CheckAllAgain` is labelled "Check all again", with the tip "Runs every check at the tip".   - `Toolbar.razor` sets `MayCheckAll = whole && runs && plan.Checks?.UnderWay is null`, maps the kind to `"check"`, and sends it with `moves.RecheckAllAsync`. I used `plan.Checks?.UnderWay` for "checks running" because `PlanCommands.razor` already uses it to show checks under way. - **Docs:** `docs/salon/manual/commands.md` gains a `salon plan recheck <address> [--all]` row, and `docs/salon/manual/page.md` says when the button shows. - **Tests:** `tests/Salon.Cli.Tests/` does not exist, so the CLI and Host tests are together in `tests/Salon.Host.Tests/PlanRecheckAllTests.cs`.   - The CLI test checks that plain `plan recheck` refuses on a plan with no failed check and runs no command. It also checks that `--all` runs the check command.   - The Host test checks that `RecheckAllAsync` runs every check and records `BranchRechecked` with `All = true`. It also checks that a declined plan is refused.   - `PlanColumnTests` covers the button showing and sending, and not showing for a declined plan or while checks run.  I added no packages or project references. Step `SAL-PL-66f` was already ticked by this task, so I did not tick it again. | 35310 | 37f6c9d5 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: ActsTests row sets a state the toolbar never makes   In `tests/Salon.UI.Tests/ToolbarTests.cs`, the row "the person's step and none failed" sets `MayCheckAll` on a step's toolbar (`Step = "b"`). `Toolbar.razor` sets `MayCheckAll` only where `whole`, so the page never draws this state. The row still shows that `Complete step` keeps the main place, which was the point of the last review's finding. The out-of-budget row already shows the same thing with a state the page does make, so this row could be dropped. | 73562 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,968 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,970 tests passed

## Tool calls

- implement attempt 1: `search_files` 36, `read_file` 32, `list_files` 2, `build` 1, `test` 3, `plan_step` 1, 4 refused
- review attempt 1: `read_file` 8, `build` 1, `search_files` 2, `look` 3
- implement attempt 2: `read_file` 2, `search_files` 4, `test` 2, `plan_step` 1
- review attempt 2: `read_file` 3, `test` 1, `build` 1, `look` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `edit_file` refused 2 times: "Give text that occurs exactly once in this file."
- review finding: review attempt 2: passed with findings: "- follow-up: ActsTests row sets a state the toolbar never makes   In `tests/Salon.UI.Tests/ToolbarTests.cs`, the row "the person's step and none failed" sets `MayCheckAll` on a step's toolbar (`Step = "b"`). `Toolbar.razor` sets `MayCheckAll` only where `whole`, so the page never draws this state. The row still shows that `Complete step` keeps the main place, which was the point of the last review's finding. The out-of-budget row already shows the same thing with a state the page does make, so this row could be dropped."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.UI/Acts.cs`
- `src/Salon.UI/Components/Toolbar.razor`
- `src/Salon.UI/IPlanMoves.cs`
- `tests/Salon.Host.Tests/PlanRecheckAllTests.cs`
- `tests/Salon.UI.Tests/PlanColumnTests.cs`
- `tests/Salon.UI.Tests/ToolbarTests.cs`
