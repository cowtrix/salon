---
task: 20261226-2326-assembled
address: SAL-TK-955
workflow: assembled
stopped: gate
started: 2026-12-26T12:26:27Z
ended: 2026-12-26T13:47:43Z
branch: sal/tk-955
base: 910d385fd29d1b64c52294cf1c90cab6daf04757
tokens: 908075
by-model: claude-opus-5-6=254938, claude-sonnet-5-6=398199
budget: 0
---

# Task 20261226-2326-assembled

## Task

> WHAT IS WANTED
> When the server ends in the middle of the checks of a plan's branch, the next run on the same commit goes on from what had already passed. Today it begins again with nothing passed. The person restarts the server for each new build and expects it to recover at little cost.
>
> SEEN
> In a plan's log of another repository, all on one commit after main was taken in: `checksBegun` events recorded build, test and web-test as passed and web-tours as running. The server was then started again, and the next `checksBegun` on the same commit had an empty `passed` and ran build again. About 24 minutes were lost.
>
> WHERE IT IS
> - `src/Salon.Engine/PlanBranches.cs`: `CheckAsync` (after a taking in), `CheckLandingAsync` (at a gate), `RunAsync`, `RunInWorktreeAsync` and `RunChecksAsync`. `RunChecksAsync` always starts with empty `passed`, `took` and `advised`, and records each pass in the next `ChecksBegun`.
> - `src/Salon.Engine/Driver.cs`, `CheckPlanBranchAsync`: the checks after a task's merge. It is a separate loop with its own `passed` and `took`, and its own `BranchChecked`.
> - `src/Salon.Engine/RunningChecks.cs`: `Lives` tells whether the process that began a run still lives. A server that stops in order leaves a `ChecksCutOff`. A killed one leaves only the `ChecksBegun`. `PlanState.Checking` is null after a cut-off, so read the log's events and do not rely on that member alone.
> - `src/Salon.Engine/PlanCarry.cs` holds the rule that carries a passed check from one commit to another. It reads `Passed` of the result events.
> - `src/Salon.Engine/PlanRechecks.cs`: a run the person asked for again. It shares `RunInWorktreeAsync`.
> - `src/Salon.Core/PlanChecks.cs` (`ChecksBegun`, `ChecksCutOff`), `src/Salon.Core/PlanRun.cs` (`BranchChecked`, `LandingChecked`, `Checking`, `LatestRun`, `BegunOf`), `src/Salon.Core/PlanChecksRun.cs` (the rows that are shown).
>
> THE RULE (settled)
> 1. One place in the engine decides what is kept. The three runs (taking in, task's merge, landing) all use it.
> 2. The source is the latest run on that very commit and of the same kind (`Why`, gate, task) that ended with no result, by a `ChecksCutOff` or because its runner no longer lives. A result recorded since then for that run ends it as a source. A run marked `Rechecked` is never a source.
> 3. Kept: a check the log says passed, and an advisory check whose recorded outcome is passed. Each is kept only if its command and its configuration are the same as when it passed.
> 4. The configuration is read from the main checkout's disk and not from the commit, so the same commit does not prove the same command. No event records this today. Record with each run a mark of each check's command and of the settings that affect its outcome, and compare it. An older log without the mark keeps nothing.
> 5. Not kept: the check that was running, which runs again whole; one that failed, timed out or gave no result; and salon's own plans check (`Plans.CheckName`), whose rule may have changed with the new build.
> 6. A recheck keeps nothing and begins as it does now.
> 7. Kept passes last over several restarts: the new run's `ChecksBegun` events hold them from its first event.
> 8. Where every check left is kept, no worktree is made and the result is recorded at once.
> 9. A kept check is in `Passed` of the result with its first `Took`, so that carrying and landing read it as passed. It is not "carried" in the sense of `PlanCarry`. It is also named in a field of its own, on the begin and on the result, absent in older logs.
> 10. The result says which checks were kept from before the restart, so that nobody takes them for a new run: in the Checks section of the page (`src/Salon.UI/Components/PlanChecksSection.razor`) and in `salon plan show` (`WriteChecks` in `src/Salon.Cli/PlanCheck.cs`). Do the same in `src/Salon.Core/PlanSummary.cs` and `src/Salon.Core/CitedLogs.cs` where they name the checks of a run.
>
> A kept build leaves no output in the new worktree. That is accepted: a recheck already runs from the failed check on in a new worktree without the earlier ones. The manual should say that each check must stand alone.
>
> NOT IN THIS TASK
> - A task's own check step (`Driver.RunChecks`) has the same loss. Leave it.
> - The time before the checks begin after a start. Leave `PlanScheduler.cs` and `PlanRunner.cs` as they are; another plan changes them.
>
> TESTS
> Copy the fixture of `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`: `A_begin_is_recorded_with_why_and_reads_as_under_way_until_the_run_is_cut_off` cancels a run part way, and `A_begin_whose_runner_is_gone_does_not_read_as_under_way` uses `new ChecksRunner(int.MaxValue, null)` for a killed server. `tests/Salon.Engine.Tests/PlanCarryTests.cs` has a config with landing-only and advisory checks. Show that:
> - after a killed runner, and after a cut-off, the run goes on from the first check that had not passed, for a taking in, a task's merge and a landing;
> - the check that was running runs again whole;
> - an advisory check that passed is kept, and one that failed or timed out runs again;
> - a changed command or setting makes that check run again, and another commit keeps nothing;
> - a log without the mark keeps nothing;
> - a recheck runs everything it runs today;
> - two restarts in a row keep the passes of both runs;
> - with everything kept, the result is recorded and no worktree is made;
> - the result, `salon plan show` and the Checks section name the kept checks as kept from before the restart.
>
> DOCUMENTS
> - `docs/salon/manual/workflows.md`, beside "A check's `ignores`": what is kept, what is not, and that each check must stand alone.
> - `docs/salon/manual/page.md`, the paragraph on the Checks section: how a kept check is shown.
> - `docs/salon/concepts/SAL-CN-10-gate.md`, "Rules": the rule in a line or two.
>
> DONE when the tests above pass with the repository's checks, and the three documents say what the code does.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: When the server ends during a plan branch's checks, the next run on the same commit now carries on from what had already passed. This works after taking in main, after a task's merge and at a landing. The solution built, and the test classes I selected passed. The final run included the new tests and the summary change. `PlanCarry`, `PlanRecheck` and the other checks-begun tests passed on the run before that last change.  **What was done** - **One rule:** `src/Salon.Engine/PlanKept.cs` decides what is kept, and all three runs use it. Each run records a mark of each check's command and settings, so a changed check runs again. A log without marks keeps nothing. - **Display:** kept checks are named in the Checks section, `salon plan show`, the plan summary (in a new "Kept over a restart" section, or on the landing's line) and cited logs. - **Documents:** `workflows.md`, `page.md` and `SAL-CN-10-gate.md` now describe it, including that each check must stand alone.  **Choices to check** - **What the mark covers:** the command, report reader, time limit, whether the check is advisory, and `tools.test` for .NET test checks. I left out `claims` and `ignores` on the assumption that they don't change how a check ends. - **When an earlier run no longer counts:** a later recheck result for the same commit and reason rules it out. So does a run that stopped because the branch moved. - **One check can still run twice:** if the server is killed after the last check passes but before the result is written, that check runs again.  **Not verified** - I didn't restart a real server. The tests cancel runs in a simulated repository and imitate a kill with a record whose process is gone. - I didn't look at the page in a browser; the new label has a component test only. - No test covers the rule that salon's own plans check is never kept. - I didn't run the whole test suite; the `check` step does that.  As the task asked, a task's own check step is unchanged and still starts over after a restart. No packages or project references were added. | 322365 | 09a4a068 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: No test holds that the plans check is never kept   Rule 5 says salon's own plans check is not kept, because its rule may have changed with the new build. In src/Salon.Engine/PlanKept.cs, `Resumed`, only `name != Plans.CheckName` in `Unchanged` holds this. The mark cannot catch it: `plans` may not be defined in salon.json's checks, so its command and reader are null and its mark is the same before and after a new build. If that condition were removed, a stale pass would be kept over exactly the restart this task is about, and no test in PlanChecksKeptTests would fail. The implement result says itself that this is untested. Add one case: a run whose checks include `plans` (a task's workflow may name it in a check step, as Templates/plan.json does) is cut short after `plans` and another check passed. In the next run, `plans` is not in `Kept` or in the first begin's `Passed`, and the other check is. - to fix: No worktree is not shown for a task's merge   The task asks for a test that with everything kept the result is recorded and no worktree is made. `With_every_check_kept_the_result_is_recorded_and_nothing_runs` (tests/Salon.Engine.Tests/PlanChecksKeptTests.cs) blocks the worktree folder only under `if (why != BranchFailure.AfterTask)`. For AfterTask it asserts only that no command ran, which would hold even if a worktree were made and removed. That path is a separate loop with its own decision, `var worktree = toRun.Count == 0 ? null : Repo.AddWorkingCopy(...)` in Driver.CheckPlanBranchAsync, so the other two rows prove nothing about it. Make the AfterTask row fail where a worktree is made, for instance by blocking the driver's own worktree root or by noting the copies added, and let the test's name say that none is made. - to fix: commands.md leaves out the kept check in plan show   docs/salon/manual/commands.md, line 685, says what `salon plan show` prints for each check of a run: its state and time, and what a carried, failed or advisory check adds. `WriteChecks` in src/Salon.Cli/PlanCheck.cs now also adds ", kept from before the restart" after the time, and the paragraph does not say so. The task names three documents and this is not one of them, but AGENTS.md asks that the part of the manual that says what salon does is changed with the code. One sentence beside the one on carried checks is enough. - unverified: A real server ended part way through a plan's checks   The tests cancel a run in the simulated repository, or append a begin whose runner is gone. No real server was ended. To see it: with the new build installed, let a plan's branch checks pass build and be running test, end the server's process, and start the server again without changing salon.json. Expect the next `checksBegun` on the same commit to have build in `passed` and `kept` from its first event, test to run whole, and both `salon plan show` and the Checks section to say "kept from before the restart" beside build. The run that is cut short must itself be made by the new build, since a log without marks keeps nothing. - follow-up: No made-up scene shows a kept check on the page   The label in PlanChecksSection.razor is covered by a component test, but no change was made to src/Salon.Mock, so `look` cannot show a kept check beside its time and an advisory check's "does not hold the gate". A kept row in the `landing-checks` scene would let it be looked at. | 288384 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: When the server ends during a plan branch's checks, the next run on the same commit now goes on from what had already passed. This works after taking in main, after a task's merge and at a landing. The three review findings are fixed.  **What the work does** - **One rule:** `src/Salon.Engine/PlanKept.cs` decides what is kept, and all three runs use it. Each run records a mark of each check's command and settings, so a changed check runs again. A log without marks keeps nothing. - **Never kept:** salon's own plans check, a check that failed, timed out or was still running, and anything from a recheck. - **Display:** kept checks are named in the result, the Checks section, `salon plan show`, the plan summary and cited logs. - **Documents:** `workflows.md`, `page.md` and `SAL-CN-10-gate.md` describe the rule, including that each check must stand alone. `commands.md` now says what `salon plan show` prints for a kept check.  **Fixed since the review** - **Plans check:** a new test cuts short a task's merge run after `plans` and `build` passed. Only `build` is kept. - **No worktree:** the everything-kept test now blocks the worktree folder for a task's merge as well as for the other two runs. - **Proof the tests work:** with each guard temporarily removed, its new test failed. Both guards are restored.  **Test results** The last run passed, with the guards restored. It covered the kept, checks-begun, carry, recheck, Checks section, test-tier and real-use tests. I didn't run the whole suite; the `check` step does that.  **Choices to check** - **What the mark covers:** the command, report reader, time limit, whether the check is advisory, and `tools.test` for .NET test checks. I left out `claims` and `ignores`, assuming they don't change how a check ends. - **When an earlier run no longer counts:** a later recheck result for the same commit and reason rules it out. So does a run that stopped because the branch moved. - **One check can still run twice:** if the server is killed after the last check passes but before the result is written, that check runs again.  **Not verified** - I didn't restart a real server. The tests cancel runs in a simulated repository, or imitate a kill with a record whose process is gone. The report says how to try it. - I didn't look at the page in a browser. The new label has a component test only, and no made-up scene shows a kept check.  As the task asked, a task's own check step still starts over after a restart. No packages or project references were added. | 75834 | 963642ed |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - unverified: A real server ended part way through a plan's checks   The tests cancel a run in the simulated repository, or append a begin whose runner is gone. No real server was ended. To see it: with the new build installed, let a plan's branch checks pass build and be running test, end the server's process, and start the server again without changing salon.json. Expect the next `checksBegun` on the same commit to have build in `passed` and `kept` from its first event, test to run whole, and both `salon plan show` and the Checks section to say "kept from before the restart" beside build. The run that is cut short must itself be made by the new build, since a log without marks keeps nothing. - follow-up: No made-up scene shows a kept check on the page   The label in src/Salon.UI/Components/PlanChecksSection.razor is covered by a component test only. src/Salon.Mock has no row with `KeptFromBefore`, so `look` cannot show the label beside a time and an advisory check's "does not hold the gate". A kept row in the `landing-checks` scene would let it be looked at. - follow-up: No test reads the kept checks in a cited log   src/Salon.Core/CitedLogs.cs now adds "kept from before the restart, not run again: …" to the lines of BranchChecked and LandingChecked. PlanChecksKeptTests covers `salon plan show` and the plan's summary, and PlanChecksSectionTests the page, but nothing reads a cited log of a run with kept checks. The task's list of tests does not ask for it and the code reads right, so this does not hold the change. | 221492 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `BE48C48AD796AF3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 11,479 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 11,480 tests passed

## Tool calls

- implement attempt 1: `read_file` 36, `search_files` 42, `build` 1, `test` 4
- review attempt 1: `read_file` 20, `search_files` 15, `test` 1, 1 refused
- implement attempt 2: `read_file` 6, `search_files` 9, `test` 6
- review attempt 2: `read_file` 15, `search_files` 11, `test` 1, `list_files` 1, 1 refused

## Session compressions

- implement attempt 1: 1

## Loops

- review back to implement, iteration 1

## Friction

- waited: 48 min in all to start or for the machine's resources
- refused: review attempt 1: `read_file` refused once: "This file has 1 part(s). Give part from 1."
- refused: review attempt 2: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- unverified: A real server ended part way through a plan's checks   The tests cancel a run in the simulated repository, or append a begin whose runner is gone. No real server was ended. To see it: with the new build installed, let a plan's branch checks pass build and be running test, end the server's process, and start the server again without changing salon.json. Expect the next `checksBegun` on the same commit to have build in `passed` and `kept` from its first event, test to run whole, and both `salon plan show` and the Checks section to say "kept from before the restart" beside build. The run that is cut short must itself be made by the new build, since a log without marks keeps nothing. - follow-up: No made-up scene shows a kept check on the page   The label in src/Salon.UI/Components/PlanChecksSection.razor is covered by a component test only. src/Salon.Mock has no row with `KeptFromBefore`, so `look` cannot show the label beside a time and an advisory check's "does not hold the gate". A kept row in the `landing-checks` scene would let it be looked at. - follow-up: No test reads the kept checks in a cited log   src/Salon.Core/CitedLogs.cs now adds "kept from before the restart, not run again: …" to the lines of BranchChecked and LandingChecked. PlanChecksKeptTests covers `salon plan show` and the plan's summary, and PlanChecksSectionTests the page, but nothing reads a cited log of a run with kept checks. The task's list of tests does not ask for it and the code reads right, so this does not hold the change."

## Files reported changed

- `docs/salon/concepts/SAL-CN-10-gate.md`
- `docs/salon/manual/commands.md`
- `docs/salon/manual/page.md`
- `docs/salon/manual/workflows.md`
- `src/Salon.Cli/PlanCheck.cs`
- `src/Salon.Core/CitedLogs.cs`
- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/PlanChecksRun.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanSummary.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanKept.cs`
- `src/Salon.UI/Components/PlanChecksSection.razor`
- `tests/Salon.Engine.Tests/PlanChecksKeptTests.cs`
- `tests/Salon.UI.Tests/PlanChecksSectionTests.cs`
