---
task: 20261217-1532-reviewed-2
address: SAL-TK-518
workflow: reviewed
steps: SAL-PL-45d
stopped: reviewed
started: 2026-12-17T04:32:24Z
ended: 2026-12-17T04:41:50Z
branch: sal/tk-518
base: c018bbedd80b4596c5de30dfb2206176e979e8c4
tokens: 147474
by-model: claude-opus-5-5=36625, claude-sonnet-5-5=74224
budget: 0
---

# Task 20261217-1532-reviewed-2

## Task

> Make `salon plan show` list the checks of the plan's latest run.
>
> Where: src/Salon.Cli/PlanCheck.cs (it prints the gate's line, the landing's diff and the decide commands). The view is built (SAL-PL-45b): src/Salon.Core/PlanChecksRun.cs (`PlanChecksRun`, `PlanCheckRow`, `PlanCheckState`); use it, do not recompute from the log.
>
> Make: print a section listing the latest run's checks, one a line, in order: name, state (passed, failed, carried, running, waiting its turn, still to run) and time where known. Head it with why the run is, the gate and the short commit. For a failed check, say where its output can be read (on the page at the gate's Checks section; name the exact place the page draws it, after reading what SAL-PL-45c does if it is merged, else say the plan's page) — do not print the output itself. Print nothing for a plan with no run. Match the command's existing style and wording.
>
> Docs: update docs/salon/manual/commands.md for `salon plan show`.
>
> Tests: add to the existing CLI/Core tests of this command (find where `PlanCheck` is tested, in tests/Salon.Core.Tests or Salon.Engine.Tests) for a run part way, a failed one, a carried one, and no run. Follow AGENTS.md. Stay inside the plan's territory. Tick the step when built; in your account say what was tested.
>
> The step's line, as the user approved it: **`salon plan show` lists the checks.** In Salon.Cli/PlanCheck.cs, list the checks of the plan's latest run, one a line, with their state and time, and say where to read a failed one's output. Update commands.md.
>
> This is step SAL-PL-45d of the plan in docs/salon/plans/SAL-PL-45-gate-checks.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `salon plan show` now lists the checks of the plan's latest run. The first-tier tests I selected pass: `PlanChecksBegunTests` and `PlanShowTests`. I did not run the whole suite or a full `build`, so the compile and analyzer check is left to salon's own check.  **What it prints** - **Where:** `WriteChecks` in `src/Salon.Cli/PlanCheck.cs` reads `state.LatestRun`, the `PlanChecksRun` view from SAL-PL-45b. It prints after the passed-unchanged lines and before the escalation and landing blocks. - **Head line:** it gives why the run was made, which is for the landing at gate X, after a task was merged, or after main was taken in. It adds "run again" for a recheck, then the commit in the command's usual 12-character form. - **Check lines:** one line per check, in the view's order. The states are passed, failed with its exit code, carried (from which commit and how many paths changed), running, waiting its turn, and still to run. - **Time:** it is shown only where the log recorded it, as `4.2s` or `1m 15s`. - **Failed checks:** a failed check is followed by "Its output is on the plan's page." The output itself is not printed. - **No run:** a plan with no run prints no section.  **Docs and plan** - `docs/salon/manual/commands.md` has the `salon plan show` row updated and a short paragraph under the block. - I ticked SAL-PL-45d.  **What was tested** - I added four tests to `PlanChecksBegunTests`, built on log events on the simulated repository:   - a landing part way, with order and time;   - a failed check, with a pointer to its output and none of the output printed;   - a carried check;   - a plan with no run.  **Not done** - SAL-PL-45c is not merged, so the pointer says "the plan's page" rather than naming the gate's Checks section. Once 45c lands, that line should name the section. - A running check shows no elapsed time, because the view carries a time only for checks that ended. - I did not add a test for the "after a task was merged" and "run again" head variants.  No package or project references were added. | 74224 | dd4b166f |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Use ReportText.Duration, not a new Took formatter   `PlanCheck.Took` (src/Salon.Cli/PlanCheck.cs) adds a second way to format a duration, though `Salon.Core.ReportText.Duration(TimeSpan)` is public and already formats check times as `4.2s` / `1m 15s`. The two differ at the edges: Took prints `4.0s` where ReportText prints `4s`, and `0.3s` where it prints `300ms`. One formatter would keep the CLI and the reports alike. The tests' values (4.2s, 1m 15s) would hold under either. - note: Landing run with no gate known prints 'at gate '   In `PlanChecksRun.Ended(BranchRechecked…)`, `Gate` can be null for a ForLanding recheck whose begin record and latest run are both missing. `WriteChecks` would then print "for the landing at gate , at …". This is unlikely and does no harm, but `run.Gate is { } g ? … : "for a landing"` would cover it. - note: Failed-output pointer says the plan's page, as asked   SAL-PL-45c is still unticked in docs/salon/plans/SAL-PL-45-gate-checks.md, so "Its output is on the plan's page." is what the task asks for. Once 45c lands, the line should name the gate's Checks section. - note: What I checked   `WriteChecks` reads `state.LatestRun` (the SAL-PL-45b view) and recomputes nothing from the log. It prints the reason for the run, the gate or task, the recheck, the short commit, and one line per check in the view's order with all six states, plus the time where the view has it. A plan with no run prints nothing. The four new tests in PlanChecksBegunTests cover a run part way (order and time), a failed check (pointer given, output not printed), a carried check and no run. Their expected lines come from the task, and they pass (17 tests in the selection). commands.md has the row and a paragraph. The tick on SAL-PL-45d matches what was built. The "run again" and "after a task was merged" head lines are not tested; the implement step says so. | 73250 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `3FE7465EEBEB6627`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,314 tests passed

## Tool calls

- implement attempt 1: `read_file` 9, `search_files` 9, `test` 2, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 3, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: Use ReportText.Duration, not a new Took formatter   `PlanCheck.Took` (src/Salon.Cli/PlanCheck.cs) adds a second way to format a duration, though `Salon.Core.ReportText.Duration(TimeSpan)` is public and already formats check times as `4.2s` / `1m 15s`. The two differ at the edges: Took prints `4.0s` where ReportText prints `4s`, and `0.3s` where it prints `300ms`. One formatter would keep the CLI and the reports alike. The tests' values (4.2s, 1m 15s) would hold under either. - note: Landing run with no gate known prints 'at gate '   In `PlanChecksRun.Ended(BranchRechecked…)`, `Gate` can be null for a ForLanding recheck whose begin record and latest run are both missing. `WriteChecks` would then print "for the landing at gate , at …". This is unlikely and does no harm, but `run.Gate is { } g ? … : "for a landing"` would cover it. - note: Failed-output pointer says the plan's page, as asked   SAL-PL-45c is still unticked in docs/salon/plans/SAL-PL-45-gate-checks.md, so "Its output is on the plan's page." is what the task asks for. Once 45c lands, the line should name the gate's Checks section. - note: What I checked   `WriteChecks` reads `state.LatestRun` (the SAL-PL-45b view) and recomputes nothing from the log. It prints the reason for the run, the gate or task, the recheck, the short commit, and one line per check in the view's order with all six states, plus the time where the view has it. A plan with no run prints nothing. The four new tests in PlanChecksBegunTests cover a run part way (order and time), a failed check (pointer given, output not printed), a carried check and no run. Their expected lines come from the task, and they pass (17 tests in the selection). commands.md has the row and a paragraph. The tick on SAL-PL-45d matches what was built. The "run again" and "after a task was merged" head lines are not tested; the implement step says so."

## Files reported changed

- `docs/salon/manual/commands.md`
- `src/Salon.Cli/PlanCheck.cs`
- `tests/Salon.Engine.Tests/PlanChecksBegunTests.cs`
