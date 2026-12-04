---
task: 20261204-1731-reviewed
address: SAL-TK-183
workflow: reviewed
stopped: reviewed
started: 2026-12-04T06:31:43Z
ended: 2026-12-04T06:41:30Z
branch: sal/tk-183
base: 7d194dec0cd22e24e32e5601abfd4fc16b008b31
tokens: 40001
budget: 0
---

# Task 20261204-1731-reviewed

## Task

> The landing's check `process` fails on `sal/pl-17` for one test: `Salon.Engine.Tests.CommandReportWordingTests.A_crashed_build_is_run_once_more_then_escalates_as_a_fault_with_its_reason_told`, at `tests/Salon.Engine.Tests/CommandReportWordingTests.cs` line 97.
>
> The cause is known. The line calls `SummaryWriter.Write(events, config)`. Since the plan's branch took in `main`, the method is `Write(IReadOnlyList<TaskEvent> log, SalonConfig? weights, SalonConfig? config = null)`, so the test's configuration is taken as the weights and the summary is written with no configuration. The test must call `SummaryWriter.Write(events, config, config)`, as the test after it in the same file does.
>
> Make that change. Then look through `tests/**` for any other call of `SummaryWriter.Write` with two arguments that means the second as the configuration whose check readers the summary uses, and mend those the same way. Change nothing else. Run that test class by name with `test`; it is in the process tier, which salon's `test` check does not run.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made the one-line fix at `tests/Salon.Engine.Tests/CommandReportWordingTests.cs:97`: the test now calls `SummaryWriter.Write(events, config, config)`, so its configuration reaches the parameter whose check readers the summary uses.  I searched for other calls of `SummaryWriter.Write` and found none under `tests/**` that needs the same change:  - **Configurations without check readers:** the other two-argument calls that pass `new SalonConfig()`, `Weighing`, `SimulatedTestRepo.DefaultConfig` or `null` set no `CheckReaders`, so I left them. - **The deliberate exception:** `SummaryWriter.Write(events, Reading)` at line 108 of the same file does pass a configuration with readers. That is intentional, because the test asserts what the summary says when it is given no configuration.  I ran `CommandReportWordingTests` by name, and all 6 tests passed. I did not run the first-tier suite or the rest of the process tier, so I haven't confirmed that the landing's `process` check now passes as a whole. | 27505 | ca3f6bb3 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - The change does what the task asked, and only that. `tests/Salon.Engine.Tests/CommandReportWordingTests.cs:97` now calls `SummaryWriter.Write(events, config, config)`, the same way the test after it does at line 107. - I ran `CommandReportWordingTests` by name with `test`: all 6 tests passed, including `A_crashed_build_is_run_once_more_then_escalates_as_a_fault_with_its_reason_told`. Its tests are in the process tier, which salon's own `test` check does not run. - I looked at every other two-argument call of `SummaryWriter.Write` in `tests/**`, in `HumanMovesSummaryTests`, `RetryAfterTests`, `RetryWaitTests`, `RightsGrantSummaryTests`, `SummaryAndCliTests` and `ToolsTests`. None of them checks text that comes from a check's reader, so leaving them alone is right. Most pass a configuration to count tokens with, or pass `new SalonConfig()` where the configuration makes no difference. Line 108 of `CommandReportWordingTests` leaves the configuration out on purpose: it builds the summary without one to compare against. - One borderline call: `SummaryAndCliTests.cs:218` passes `SimulatedTestRepo.DefaultConfig` as the weights only. It compares against a summary the driver wrote with that same configuration. The run's checks pass, so no check's reader adds any text, the comparison holds, and the test passes in the first tier. Changing it was not required. | 12496 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,740 tests passed

## Tool calls

- implement attempt 1: `test` 1
- review attempt 1: `test` 1

## Files reported changed

- `tests/Salon.Engine.Tests/CommandReportWordingTests.cs`
