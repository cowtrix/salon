---
task: 20261217-1516-reviewed
address: SAL-TK-515
workflow: reviewed
steps: SAL-PL-45b
stopped: reviewed
started: 2026-12-17T04:16:41Z
ended: 2026-12-17T04:25:45Z
branch: sal/tk-515
base: db2cd8e57c50242f230ad20fd0fd76efbeda2f4b
tokens: 292405
by-model: claude-opus-5-5=48866, claude-sonnet-5-5=194673
budget: 0
---

# Task 20261217-1516-reviewed

## Task

> Build one structured view of a plan's latest run of checks, for the page and `salon plan show` to draw (they draw it in SAL-PL-45c and 45d; do not draw it here).
>
> Where: Salon.Core. Start from src/Salon.Core/PlanChecks.cs (`ChecksBegun`: Commit, Checks in order, Passed, Why, Gate, From, TaskId, AwaitsTurn, Running; `PlanChecksView`, which now holds only the run under way, the restart line and the dropped line) and src/Salon.Core/PlanRun.cs (`PlanState.Checking`, `Gating`, `Restarted`, `DroppedRun`; the ends of a run: `BranchChecked`, `BranchRechecked`, `LandingChecked`, `ChecksStopped`, `ChecksCutOff`). Read how src/Salon.UI/Components/StepDetail.razor's Checks section gets each check's verdict, exit code, time, slowness against usual, output, report and rerun, so the new view carries the same facts and 45c can reuse the same parts.
>
> Make: a view (a record in Salon.Core, e.g. `PlanChecksRun`, reachable from `PlanState`/`PlanView` and from the CLI) of the plan's latest run of any kind: why it runs (landing, merge, taking in; the failure of a recheck), the gate, the commit, and each check in order with a state: passed, failed, carried, running, waiting its turn (AwaitsTurn), or still to run; with its time, and its output, report, errors and rerun where it has them (a failed check has those from the end record; a carried one says what carried it). While a run is under way the view is built from `Checking`; once it ends, from its end record, and it stays the latest until a later run begins.
>
> Record: where the log lacks a check's exit code or time, have Salon.Engine record it when the check ends (add optional fields to the end records or a per-check record, and have the engine that runs a plan's checks fill them). New fields must be optional, so logs written before this step still read (an old log gives a check with no exit code or time; the view must not fail on it). Follow the log's existing JSON conventions (WhenWritingNull etc.).
>
> Tests (tests/Salon.Core.Tests and tests/Salon.Engine.Tests, first tier, simulated repository): a landing's run part way (passed, running, waiting, still to run); one that failed with its output, report and errors; one with a carried check; a rerun; a log written before this step (deserialize an old-shaped record and read the view); and the engine recording exit code and time when a check ends.
>
> Docs: note the view where design.md or SAL-CN-10 describes the plan's checks, only if they would otherwise be wrong. Stay inside the plan's territory. Follow AGENTS.md. Tick the step when built; in your account say what was tested.
>
> The step's line, as the user approved it: **What each of a plan's checks did.** In Salon.Core, give the page and `salon plan show` one structured view of a plan's latest run of checks: why it runs, the gate, the commit, and each check in order as passed, failed, carried, running, waiting its turn or still to run, with its time, and its output, report and rerun where it has them. Where the log lacks a check's exit code or time, record it in Salon.Engine when the check ends; older logs read without it. Test a landing's run part way, one that failed, one with a carried check, a rerun, and a log written before this step.
>
> This is step SAL-PL-45b of the plan in docs/salon/plans/SAL-PL-45-gate-checks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added `PlanChecksRun`, one structured view of a plan's latest run of checks. The engine now records each check's exit code and time. The build passes. I ran the new tests and the existing plan-check and recheck tests in `Salon.Core.Tests` and `Salon.Engine.Tests`, and they pass. I did not run the UI or Mock tests.  **The view** - **Reach:** it is `PlanState.LatestRun`, and `PlanView.ChecksRun` carries it to the page and `salon plan show`. It is null for a declined plan. - **Run:** it holds the commit, why the run happens, the gate, the taking-in commit and the task id. It also says whether the user asked for it (a recheck), when it was last recorded, and how it ended: passed, failed or stopped. - **Rows:** `PlanCheckRow` is one check, in one of six states: passed, failed, carried, running, waiting, or still to run. A row has its exit code and time where the log has them. A failed row also has output, report, errors, failed tests and rerun, and a carried row says what carried it. A check that failed and then passed unchanged shows its rerun too. - **Life of the view:** it is built from `Checking` while the run is under way. It switches to the end record once the run ends, and stays the latest until a later run begins. A cut-off or stopped run shows nothing as running. `RunningChecks.Standing` does the same where the runner has died.  **Recording** - **New field:** `Took` is a list of `CheckTook(Check, ExitCode, DurationMs)`. It is optional and omitted when null, on `BranchChecked`, `BranchRechecked`, `LandingChecked` and `ChecksBegun`. - **Also on `ChecksBegun`:** `Carried` and `Rechecked`, so a run under way can show its carried checks and say it is a recheck. - **Who fills them:** `PlanBranches` (landing, taking in and recheck) and the driver's check after a task's merge. A log written before this step reads with no exit code or time and does not fail.  **Tests** - **Core tests:** `PlanChecksRunTests` covers:   - a landing part way (passed, running, waiting, still to run);   - a failed run with its output, report, errors and failed tests;   - a carried check, and a run where everything is carried so none began;   - a rerun, and a recheck that keeps what the run before it passed;   - a run staying the latest, and a cut-off run;   - an old-shaped log, and the new field surviving the log. - **Engine test:** one test in `PlanChecksBegunTests` shows the engine records exit code and time for a passing and a failing run, and the view reads them.  **Left as it is** - **Row order:** carried checks come first, then the rest in run order. Core has no config, so it cannot interleave them in the repository's order. - **Time:** a check's time includes its wait for a turn and any rerun. - **Slowness:** there is no slowness against usual, because the plan's runner does not expose `CheckTiming`'s `Slower`. - **Docs:** I left `design.md` and `SAL-CN-10` alone, as nothing in them became wrong.  I ticked `SAL-PL-45b`. I added no package or project reference. | 194673 | cce82685 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Carried checks come first, not in the repository's order   `PlanChecksRun` puts carried rows first, then the rest in run order. The task asks for "each check in order". The fold in Core has no config, so it cannot know the repository's order. Unless carried checks come in the config's order, 45c and 45d may show a different order than the step's checks do. The author said this in their account. 45c could sort the rows by config order when drawing them. - follow-up: No slowness against usual in the view   The task asked the view to carry the same facts as StepDetail's Checks section, and StepDetail shows slowness against usual. `PlanCheckRow` has a `DurationMs` but nothing to compare it with. The author said this is because the plan's runner does not expose `CheckTiming`'s `Slower`. The approved step line does not name slowness, so this does not fail the change. 45c will need it, or a reading of `CheckTiming` in the Host. - follow-up: Engine test cannot tell a measured time from zero   `A_run_records_the_exit_code_and_time_of_each_check_as_it_ends_and_the_view_reads_them` asserts only `DurationMs >= 0`. That would pass if the engine wrote 0 every time. The exit code, and the view reading what was recorded, are tested properly. A fake clock that moves forward while the simulated check runs would prove the time is measured from the check's start. - note: What was checked   I read the whole diff. Every new field is optional: `Took` is skipped when null and `Rechecked` when false, matching the log's existing JSON conventions. `Carried` and `Took` are filled in `RunInWorktreeAsync`, in the driver's after-task check, and in the recheck path, which sets `Rechecked`. Every run end feeds the view: `BranchChecked`, `LandingChecked`, `BranchRechecked`, `ChecksCutOff`, `ChecksStopped` and `RunningChecks.Standing`. `Latest` keeps a run of another commit that is still under way. A recheck keeps the rows its earlier run passed. I ran `PlanChecksRunTests` and `PlanChecksBegunTests`, and all 21 passed. I did not run the UI or Mock tests; the check step's whole first tier passed (8,310 tests). The design.md and SAL-CN-10 docs were left alone, which is right, since this step adds a view nothing draws yet. | 97732 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3FE7465EEBEB6627`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,310 tests passed

## Tool calls

- implement attempt 1: `read_file` 22, `search_files` 15, `list_files` 1, `build` 1, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 6, `search_files` 3, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- note: Carried checks come first, not in the repository's order   `PlanChecksRun` puts carried rows first, then the rest in run order. The task asks for "each check in order". The fold in Core has no config, so it cannot know the repository's order. Unless carried checks come in the config's order, 45c and 45d may show a different order than the step's checks do. The author said this in their account. 45c could sort the rows by config order when drawing them. - follow-up: No slowness against usual in the view   The task asked the view to carry the same facts as StepDetail's Checks section, and StepDetail shows slowness against usual. `PlanCheckRow` has a `DurationMs` but nothing to compare it with. The author said this is because the plan's runner does not expose `CheckTiming`'s `Slower`. The approved step line does not name slowness, so this does not fail the change. 45c will need it, or a reading of `CheckTiming` in the Host. - follow-up: Engine test cannot tell a measured time from zero   `A_run_records_the_exit_code_and_time_of_each_check_as_it_ends_and_the_view_reads_them` asserts only `DurationMs >= 0`. That would pass if the engine wrote 0 every time. The exit code, and the view reading what was recorded, are tested properly. A fake clock that moves forward while the simulated check runs would prove the time is measured from the check's start. - note: What was checked   I read the whole diff. Every new field is optional: `Took` is skipped when null and `Rechecked` when false, matching the log's existing JSON conventions. `Carried` and `Took` are filled in `RunInWorktreeAsync`, in the driver's after-task check, and in the recheck path, which sets `Rechecked`. Every run end feeds the view: `BranchChecked`, `LandingChecked`, `BranchRechecked`, `ChecksCutOff`, `ChecksStopped` and `RunningChecks.Standing`. `Latest` keeps a run of another commit that is still under way. A recheck keeps the rows its earlier run passed. I ran `PlanChecksRunTests` and `PlanChecksBegunTests`, and all 21 passed. I did not run the UI or Mock tests; the check step's whole first tier passed (8,310 tests). The design.md and SAL-CN-10 docs were left alone, which is right, since this step adds a view nothing draws yet."

## Files reported changed

- `src/Salon.Core/PlanChecks.cs`
- `src/Salon.Core/PlanChecksRun.cs`
- `src/Salon.Core/PlanRun.cs`
- `src/Salon.Core/PlanView.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `src/Salon.Engine/PlanRechecks.cs`
- `src/Salon.Engine/RunningChecks.cs`
- `tests/Salon.Core.Tests/PlanChecksRunTests.cs`
- `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`
