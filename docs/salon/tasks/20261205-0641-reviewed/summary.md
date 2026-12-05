---
task: 20261205-0641-reviewed
address: SAL-TK-217
workflow: reviewed
steps: SAL-PL-18u
stopped: reviewed
started: 2026-12-04T19:41:08Z
ended: 2026-12-04T19:59:01Z
branch: sal/tk-217
base: 2913e8bd3f9498c04c5dcd75f0e10845951b901b
tokens: 371459
by-model: claude-opus-5-5=55362, claude-sonnet-5-5=260735
budget: 0
---

# Task 20261205-0641-reviewed

## Task

> Build your step as its line says. The line is the requirement; this is where to look. Read in the plan's branch, nothing run; line numbers are approximate.
>
> ## Where checks run
> - Every run goes through `CheckRuns.RunAsync` (`src/Salon.Engine/PlanBranches.cs` ~17-95). It estimates the claim, calls `queue.ClaimAsync`, then runs the command with `timeout`, so the limit already starts after the claim. `queue` is null when there are no resources or the claim is empty; a turn must not depend on there being a claim. `Plans.CheckName` returns early and is not a configured check.
> - Callers: plan checks and rechecks in `PlanBranches.RunInWorktreeAsync` (~401-445; rechecks arrive from `PlanRechecks.cs` ~156-213); a task's check step, `Driver.RunChecks` (`Driver.cs` ~2051) through `RunCheckAsync` (~2017); and a task's checks after its merge (`Driver.cs` ~1730-1794), which call `RunCheckAsync` with `of: null`, so today nothing is recorded of a wait there, though they record `ChecksBegun` on the plan's log.
> - `CheckReruns.RunAsync` may call `CheckRuns.RunAsync` again for named tests (`selected`). The line says "a run". Decide whether a rerun keeps its turn or asks again, and say which.
>
> ## The turn
> - Take it before the claim is asked for, so a waiting run has no entry in the resource queue. The check's time limit must start after both are held. Release it however the run ends, including a refused claim.
> - One per repository and check name, across all salon processes on the machine. `ResourceQueue.cs` shows the pattern to follow: a small file in salon's data folder changed under a short lock (`QueueFiles.Hold` / `Replace`), waiters in the order they asked, entries dropped by whoever next reads once `ProcessIdentity.IsAlive` is false, a waiter removed on cancel, and a waiter dropped by mistake asking again. See `Wanted` (~217) too: away from Windows a killed driver's command can live on, which is why a claim also records its command. Decide the same for a held turn.
> - Identify the repository by its main root (`repositoryRoot`), not a worktree, and mind path case and form on Windows. Two runs in one process must also take turns.
> - `ChecksLock` (`PlanRechecks.cs` ~9) is per plan and stays held while a run waits. A waiting run must still be stopped by what stops a running one, including `WatchAsync` (`PlanBranches.cs` ~362) when the branch leaves the commit.
> - `docs/salon/salon.json` is outside your territory and needs no edit: `process` is already `"landing": true`.
>
> ## The mark
> - `SalonJson.cs` ~468-520 reads a check given as an object; ~475-480 lists the allowed keys and its message names them. `landing` is the model (~482-493). `Serialize` (~614-661) must write the new key back, including in the early-return condition and the list of names written as objects. `SalonConfig.cs` ~29-57 and ~138 holds `LandingOnly`. Every landing-only check takes turns whether or not it also carries the new mark.
>
> ## Showing the wait
> - `ChecksBegun` (`src/Salon.Core/PlanChecks.cs` ~12-48) is recorded before the worktree is made and `Said` calls the check "running since". While it waits for its turn the page and `salon plan check` must say it waits and since when, and show it running once it has the turn. The time shown for the wait is when it began waiting.
> - The page is `src/Salon.UI/Components/PlanCommands.razor` ~87-103; the CLI is `src/Salon.Cli/PlanCheck.cs` ~297-311. `PlanChecksView.Same` (~84) compares only `UnderWay.Seq`, and `Standing` (`RunningChecks.cs`) clears checks whose process is gone. Keep both right for a waiting run, and check that `FolderTaskFeed` (~366) notices the change.
> - `PlanHolds.WaitsOnLanding` and other readers of `state.Checking` treat it as a run under way. A waiting run is still under way for them unless you find a reason otherwise.
> - A claim wait of a plan's run is shown as running today. That is context in the line; the line asks only for the turn's wait to be shown.
> - A task's check step records claim waits as `ResourceQueued` / `ResourceGranted` (`Driver.cs` ~2022-2043, shown through `TaskView.cs` ~368). A turn wait must not be recorded as a claim wait that reads wrongly. Say in your last message what a waiting task shows.
> - Scene: `MockWorld.CheckingLanding` (`src/Salon.Mock/MockWorld.cs` ~483) is the existing one for checks under way; add one for a waiting check, register it as the others are, and `look` at it.
>
> ## Design and tests
> - `docs/salon/design.md`, "Sharing the machine" (from ~1550). Also correct anything else there that says the checks of different plans always run side by side.
> - Tests in `Salon.Engine.Tests`, as the line lists: two plans' runs of one check take turns in the order asked; different checks run side by side; a waiting run that is stopped leaves the line; a holder whose process is gone is passed over. Cover too that a waiting run holds no claim and that the mark survives reading and writing the config. Tests must not touch the real machine's data folder.
>
> In your last message, say what you chose where this leaves it open, and whether anything outside your territory (such as `CLAUDE.md` on `salon.json`'s check keys) should change.
>
> DONE: build and tests pass, the scene has been looked at, and what the line says holds. Change nothing outside `src/**`, `tests/**` and `docs/salon/design.md`.
>
> The step's line, as the user approved it: **Take turns at the same check.** Read in the code on 2026-12-04, nothing run: `PlanRunner.cs` starts the checks of each plan that is owed them beside those of the others. `ChecksLock` (`PlanRechecks.cs`) allows one run at a time for each plan only. `CheckRuns` (`PlanBranches.cs`) claims memory and processors for each check, as declared in `salon.json` or else estimated from its last runs, and `ResourceQueue` admits every claim that fits, whatever check it is for. `salon.json` declares no claim for `process` and marks it `"landing": true`. The check's time limit starts once the claim is held, and a plan's run that waits for a claim is shown as running. The person, 2026-12-04, of which checks take turns: "3 sounds reasonable." So every landing-only check (`"landing": true`), and any other check that `salon.json` marks, for example `"alone": true`, never runs beside another run of itself. For these checks, a run waits while another run of the check of that name in the same repository is under way in any salon process on the machine, a recheck included, and waiting runs go in the order they asked. A waiting run holds no claim, holds back no other command in the queue, and its wait is not counted against the check's time limit. It leaves its turn when it is stopped or its process is gone. The plan's page and `salon plan check` show that the check waits, and since when; a scene in `src/Salon.Mock` shows it, to `look` at. The mark is read in `SalonJson.cs` and `SalonConfig.cs`, and a task's run of a marked check waits the same way. `design.md`, under "Sharing the machine", says what holds. Tests in `Salon.Engine.Tests` cover two plans' runs of one check, different checks side by side, a waiting run that is stopped, and a holder whose process is gone.
>
> This is step SAL-PL-18u of the plan in docs/salon/plans/SAL-PL-18-loose-faults.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've built SAL-PL-18u: landing-only checks, and any check marked `"alone": true`, now take turns, so two runs of the same one never run side by side. The step is ticked.  ## What I did - **Turns:** the new `src/Salon.Engine/CheckTurn.cs` keeps them in `check-turns.json` in the data folder. There is one line per repository and check name, in the order asked. A run takes its turn before it asks for a resource claim, so a waiting run holds no claim and its time limit hasn't started. A stopped run leaves the line, and so does one whose process is gone. - **Mark:** `alone` is read and written back in `SalonJson.cs` and `SalonConfig.cs`. - **What you see:** the plan's page and `salon plan check` show, for example, "process waiting its turn since 19:57". I added a `waiting-check` mock scene and looked at it on the plan's page. - **Docs and tests:** I added a paragraph to `design.md` under "Sharing the machine", added `CheckTurnTests.cs` and added a test that the mark survives writing the config back. - **Scene lists:** I added the new scene to the two tests that list scene names. The one in `ServeTests.cs` also lacked `provider-limit`, so from reading it, it was already failing before this change.  ## Choices where the step left it open - A check's automatic rerun keeps the turn, since both runs make one result. - A held turn records its command, so it stays held while that command is alive even if the salon process that started it is gone. - A task's own check step that is waiting for a turn **shows only as running, with no result yet**. I didn't record it as a claim wait, which would read wrongly. Checks run on a plan's branch after a task's merge do show the wait on the plan. - While a run waits, the "since" time is when it began waiting. Once it has the turn, it is when it started running. - Repositories are told apart by the full path of their main folder, ignoring case. Two different spellings through a junction or a short 8.3 name would count as two repositories. - Without a data folder, which only happens in tests and the mock, no turns are taken.  ## Verification The last build passed. I ran selected test classes, not the whole suite. The first run had three failures (the two scene lists and a mistake in my new config test); after fixing them, reruns of those classes passed.  I did **not** test: - two real salon processes competing for a turn; - a turn being kept because its command is still alive; - a rerun keeping its turn; - a task's own check step waiting.  ## Outside my territory `CLAUDE.md` (around line 206) describes `"landing": true` but not turns. I suggest adding: "A check marked `"landing": true` or `"alone": true` never runs beside another run of itself; other runs wait their turn." `salon.json` needs no change, because its landing-only checks take turns already. | 260735 | 64ca8219 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No defects found. The change builds what the line asks. `CheckTurn` (src/Salon.Engine/CheckTurn.cs) keeps a file in the data folder, changed under the `QueueFiles` lock. Runs are kept per repository key and check name. `Driver.RepositoryKey` takes the main root, made full and upper-case, so path case and form on Windows do not matter. Waiters keep the order they asked in. An entry whose owner process and recorded command are both gone is dropped, a waiter dropped by mistake is added again, and a cancelled waiter leaves the line. Two runs in one process have separate entries, so they also take turns. - `CheckRuns.RunAsync` (src/Salon.Engine/PlanBranches.cs:48-52) takes the turn before the claim is estimated or asked for, so a waiting run has no place in the resource queue. The command's time limit starts only after both the turn and the claim are held. Every caller wraps the turn in a `using` around `CheckReruns.RunAsync`: plan checks and rechecks through `RunInWorktreeAsync`, a task's checks after its merge, and a task's check step. So the turn is let go however the run ends, a refused claim included. A rerun keeps its turn, and design.md says so. - Every production place that runs checks gives the data folder: the driver in `Program.cs:463`, `PlanScheduler` through `PlanRunner`, `PlanMoves`, and the CLI recheck at `PlanCheck.cs:378`. The `PlanBranches` built in `PlanScheduler.Branches()` has no data folder, but it only takes in and compares commits and runs no checks. - Showing the wait: `ChecksBegun.AwaitsTurn` is recorded again at each change, so its `At` is when the wait began. `PlanChecksView.Same` notices the change through the new `Seq`. `Said` now reads 'waiting its turn since'. The page (`PlanCommands.razor:100`) and the CLI (`PlanCheck.cs:310`) both use `Said`, so neither needed an edit. A test checks the CLI output. I looked at the `waiting-check` scene: it reads 'Checking on 867d777: build passed, process waiting its turn since 19:57'. - What a waiting task shows: a task's check step that waits its turn is shown as running. No `ResourceQueued` is recorded for a turn wait, so nothing is misreported as a claim wait. After a merge, a task's checks record the wait on the plan's log. design.md says all this. - The new key, `alone`: `SalonJson` reads it, lists it in the error message for unknown keys, and writes it back, including in the early-return condition of `Serialize`. `SalonConfig.TakesTurns` covers both landing-only and `alone` checks. A test in Salon.Core.Tests checks the key survives reading and writing back. - Tests: `CheckTurnTests` covers order, different checks and repositories side by side, a stopped waiter, a dead holder passed over, two plans' runs with the waiting one holding no claim, and a waiting run stopped when its branch moves. They use a temporary data folder, never the machine's. I ran CheckTurnTests, CheckIgnoresTests, MockTests and the PlanBranches, PlanRecheck and CheckRerun tests, and all passed. `ServeTests` also gains `provider-limit`, which was already missing from its expected list of scenes. That test is in the process tier, which I did not run. - Plan step u is ticked, and it is built whole. - Outside the territory: CLAUDE.md, if it lists `salon.json`'s check keys, could name the new `alone` key. The author could not write that file. No package or project references were added. | 110724 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,219 tests passed

## Tool calls

- implement attempt 1: `build` 3, `test` 3, `look` 2, `report` 1, `plan_step` 1
- review attempt 1: `build` 1, `look` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `docs/salon/design.md`
- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Engine/CheckTurn.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/QueueFiles.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `tests/Salon.Core.Tests/CheckIgnoresTests.cs`
- `tests/Salon.Engine.Tests/CheckTurnTests.cs`
- `tests/Salon.Host.Tests/ServeTests.cs`
- `tests/Salon.UI.Tests/MockTests.cs`
