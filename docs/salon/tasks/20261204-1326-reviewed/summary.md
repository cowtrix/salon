---
task: 20261204-1326-reviewed
address: SAL-TK-175
workflow: reviewed
steps: SAL-PL-17f
stopped: reviewed
started: 2026-12-04T02:26:52Z
ended: 2026-12-04T03:13:33Z
branch: sal/tk-175
base: 9c72c4541b7efbcc8715ed022b9768655a7e164f
tokens: 336377
budget: 0
---

# Task 20261204-1326-reviewed

## Task

> Plan SAL-PL-17, "A failed check says why", step f. The plan is docs/salon/plans/SAL-PL-17-failed-checks-say-why.md. This is R6 of docs/salon/plans/desk_and_dogfooding_plan.md (about line 550).
>
> WANTED (the step's line)
> "Salon keeps in the machine's data folder each test that failed a check and passed unchanged, on d's or e's rerun or on `salon plan recheck`: the repository, check, test, commit and time. `/usage` lists them by test with the count and the last time, and `task_status` names those of its task. A store that cannot be read or written never fails a check."
>
> WHAT IS THERE
> - The rerun: src/Salon.Engine/CheckReruns.cs (RunAsync, CheckOutcome.PassedUnchanged) and src/Salon.Core/CheckFaults.cs. CheckRerun (src/Salon.Core/PlanRun.cs, about line 192) holds Check, Fault, Tests (the tests run again alone; empty where the whole check was), and First and Second, which are CUT output (CheckOutput.Kept).
> - On a plan's branch (d): PlanBranches.cs (about line 384) and Driver.CheckPlanBranchAsync (about line 1462) append CheckPassedUnchanged { Commit, Rerun }.
> - In a task's check step (e): Driver.RunChecks (about line 1721); CheckResult (src/Salon.Core/Events.cs, about line 357) carries Rerun and Commit where run twice, and PassedUnchanged.
> - Recheck: src/Salon.Engine/PlanRechecks.cs runs through RunInWorktreeAsync (about line 169) and records BranchRechecked.
> - A model for a machine-wide file: src/Salon.Engine/CommandRuns.cs (command-runs.json in salon's data folder, changed under the queue's lock, repository keyed by Driver.RepositoryKey). Note that it throws ResourceQueueException on a file it cannot read or write; the new store must never let that, or anything like it, fail or change the outcome of a check. Driver.DataFolder is nullable; see which of the paths above have the data folder at hand, the command line's recheck among them.
> - The page: src/Salon.UI/Pages/UsagePage.razor ("/usage") reads the feed and IUsageFeed; find the implementations in Salon.Host and Salon.Mock.
> - task_status: the Desk's tool; see src/Salon.Core/Desk.cs, src/Salon.Engine/DeskRoom.cs and src/Salon.Tools.Mcp/McpToolServer.cs.
>
> HOW IT MUST BEHAVE
> - One entry for each test that failed and then passed with nothing changed, with repository, check, test, commit and time. The cases: a second run that passes, in a task's check step, after a task's merge, after the repository's branch is taken in, for a landing or within a recheck; and `salon plan recheck` passing a check that had failed on the same commit before, for the tests that failed then.
> - Where the named tests were run again alone, they are CheckRerun.Tests. Where the whole check was run again after a fault, only tests the first run actually named as failed count; do not invent names for a run that broke off or timed out and named none. Read names from the whole output while it is at hand, since what is kept is cut. A test that failed again, or a check whose second run did not pass, records nothing.
> - One pass is counted once: not again when a log is read again, a run resumes or a page is loaded.
> - /usage lists them by test with the count and the last time. Entries of different repositories or checks must be tellable apart. Say something sensible, or show nothing, where there are none or the store cannot be read. Look at the page with the `look` tool if the project serves it.
> - task_status names the tests of the task asked about (what its own checks saw, including the run on the plan's branch after its merge where that can be told), and says nothing where there are none.
> - A store that is missing, damaged, locked or unwritable never fails a check, a task, a recheck or a landing, and does not break /usage or task_status. Do not silently overwrite a damaged file's contents with an empty list.
> - Tests in the existing test projects, in the simulation for the check paths: each way an entry is made, nothing recorded for a second failure, counting by test, and a store that cannot be read or written leaving the check's outcome as it was.
>
> LIMITS
> - Write only under src/ and tests/. Do NOT edit docs/salon/design.md, even where this makes it untrue or leaves it incomplete: step j writes it. Say at your end what it should now say. Do not edit docs/salon/salon.json.
> - Step j (design.md and the process-tier test) is not yours. R5 and R7 are not part of this plan.
> - When built, tick step f with plan_step, or split it if only part is built.
>
> The step's line, as the user approved it: Salon keeps in the machine's data folder each test that failed a check and passed unchanged, on d's or e's rerun or on `salon plan recheck`: the repository, check, test, commit and time. `/usage` lists them by test with the count and the last time, and `task_status` names those of its task. A store that cannot be read or written never fails a check. This is R6 of `desk_and_dogfooding_plan.md`.
>
> This is step SAL-PL-17f of the plan in docs/salon/plans/SAL-PL-17-failed-checks-say-why.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built step f, ticked it in the plan, and am now writing up the result.  **`SAL-PL-17f` is built and ticked.** Salon now keeps each test that failed a check and passed unchanged, `/usage` lists them, and `task_status` names a task's own. The last build passed, and the selected test run after it passed (77 tests across Core, UI, Host and Engine, including the new ones). I did not run the whole suite.  ## What was built - **Store:** `passed-unchanged.json` in the data folder (`UnchangedPassStore.cs`), changed under the queue's lock. Each entry holds the repository key, check, test, commit, time and, where there is one, the task. A store that can't be read or written loses the entry and leaves the check's result alone. A damaged file is left as it is. It keeps the newest 5000 entries. - **When an entry is made:** on a passing second run in a task's check step, after a task's merge, after taking in, for a landing and within a recheck. A recheck also records the tests that failed earlier on the same commit, once each. A run that names no test records nothing, as does a check that fails again. - **Plan log:** `BranchChecked`, `LandingChecked` and `BranchRechecked` gain an optional `FailedTests`, read from the whole output, so a later recheck knows the names. - **`/usage`:** a "Passed on rerun" table showing test, check, repository, count and last time. It covers all time, whatever range tab is chosen, and shows the top 20 with a count of the rest. It is hidden when empty and says "Cannot be read." when the store can't be read. I checked it with `look` using made-up entries I added to the mock's `failing-checks` scene. - **`task_status`:** names up to 10 of the task's tests, including those from the run on the plan's branch after its merge and from rechecks of that failure.  No packages or project references were added.  ## Limits and what wasn't verified - **Older failures:** a failure recorded before this change has no `FailedTests`, so rechecking it records only tests that flake during the recheck itself. I chose not to recover names from the shortened output kept in old logs. - **Lost entries:** nothing retries a failed write, and a crash between logging a result and saving the entry loses it. - **Untested wiring:** no test covers the data folder being passed through the server's plan runner, the page's recheck or `salon plan recheck`. None covers the Desk tool or the server's `/usage` feed reading the real store; the tests cover the store, the status text and the page separately. - **Page appearance:** I didn't look at the dark version.  ## For step j: what `docs/salon/design.md` should say > Each test that fails a check and then passes with nothing changed (on the second run of a check, or on a recheck of a commit it failed on) is kept in `passed-unchanged.json` in salon's data folder, with the repository, check, test, commit, time and task. Only tests a run names are kept. The file is a record beside the checks: failing to read or write it changes no result, and a file that cannot be understood is not overwritten. It holds the newest 5000. `/usage` lists the tests with their count and last time, and `task_status` names those of its task. The plan's events for a failed check record the tests it named. | 276661 | 5da7c627 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - No blocking findings. Every way an entry is made is covered: a task's check step (Driver.RunChecks), the plan's branch after a merge (Driver.CheckPlanBranchAsync), taking in, a landing and a rerun within a recheck (PlanBranches.RunInWorktreeAsync), and `salon plan recheck` (FailedBefore, reading the FailedTests now recorded on BranchChecked, LandingChecked and BranchRechecked). The data folder is passed to the command line's recheck, the page's recheck, the plan runner and the driver. - Names are read from the full output: tests run again alone where they were, otherwise only those the first run named as failed. A run that named none records nothing, and neither does a second failure. A rerun within a recheck merges with the earlier failures, so a test counts once; tests cover each case. - UnchangedPassStore never fails a check: errors from a damaged, locked or unwritable store are caught. A damaged file is left as it was, not overwritten with an empty list. Reading returns null, so /usage shows 'Cannot be read.' and task_status says nothing. Tests cover a damaged store and one that cannot be written. - I looked at /usage in the failing-checks scene: the 'Passed on rerun' table lists each test with its check, repository, count and last time, and shows nothing where there are none. - Minor: the task_status test calls Desk.Status directly. The filtering by task id in DeskRoom (src/Salon.Engine/DeskRoom.cs:535) has no test of its own. - Minor: UnchangedPassStore.Unusable catches only certain errors. Any other failure from the store would still escape into the check path, though I found nothing likely to cause one. - Not verified: whether implement's last message says what docs/salon/design.md should now say. The diff cannot show it. | 59716 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,687 tests passed

## Tool calls

- implement attempt 1: `build` 2, `test` 5, `look` 1, `plan_step` 1
- review attempt 1: `build` 1, `look` 1, `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/CheckFaults.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/UnchangedPasses.cs`
- `src/Salon.Engine/CheckReruns.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `src/Salon.Engine/PlanScheduler.cs`
- `src/Salon.Engine/QueueFiles.cs`
- `src/Salon.Engine/UnchangedPassStore.cs`
- `src/Salon.Host/HostApp.cs`
- `src/Salon.Host/PlanMoves.cs`
- `src/Salon.Host/PlanRunner.cs`
- `src/Salon.Host/UnchangedPassFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.Mock/Scenes.cs`
- `src/Salon.UI/Pages/UsagePage.razor`
- `src/Salon.UI/Usage.cs`
- `src/Salon.UI/wwwroot/salon.css`
- `tests/Salon.Engine.Tests/UnchangedPassStoreTests.cs`
- `tests/Salon.UI.Tests/UnchangedPassPageTests.cs`
