---
task: 20261202-2354-reviewed-2
address: SAL-TK-110
workflow: reviewed
steps: SAL-PL-6c
stopped: reviewed
started: 2026-12-02T12:54:06Z
ended: 2026-12-02T12:59:37Z
branch: sal/tk-110
base: 7c3a39c06f295d49ae4391e79a1bf678747e82f1
tokens: 62574
budget: 0
---

# Task 20261202-2354-reviewed-2

## Task

> Wanted: the repository Desk's standing text says that a task which stopped for want of another's work may be retried after that task, and that the Desk is to say so to the person in place of proposing the work again.
>
> Where: src/Salon.Core/Desk.cs, `Desk.Standing` (its fixed text in `Fixed`), by the paragraph that begins "A task that escalated waits on the user, who may have it go on with a note, or decline it. You can do neither." The Desk cannot set the wait itself; it tells the person. The command is `salon retry <task> --after <address> [--note ...]`, where the address is another task's, such as SAL-TK-7; only a task can be waited on, not a proposal or a plan step. The server's retrying on that wait, and the page's control for it, are being built by other tasks of the same plan (docs/salon/plans/SAL-PL-6-retry-after.md), and both cover tasks of no plan only. Keep the text short and plain, in the manner of what surrounds it.
>
> Done when a test finds the words in `Desk.Standing` (tests/Salon.Core.Tests/AssemblyTests.cs shows how it is asserted on, with whitespace collapsed) and all tests pass. Change nothing else.
>
> The step's line, as the user approved it: The Desk is told. Its standing text says that a task which stopped for want of another's work may be retried after it, and to say so to the person in place of proposing the work again. Tests find the words.
>
> This is step SAL-PL-6c of the plan in docs/salon/plans/SAL-PL-6-retry-after.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Step c is built and ticked: the Desk's standing text now covers retrying after a task, and `Salon.Core.Tests` passed (1924 tests). I'm writing up the result now.  I added one paragraph to `Desk.Standing` in `src/Salon.Core/Desk.cs`, straight after the one about escalated tasks. It says:  - A task of no plan that stopped for want of another task's work may be retried after that task, once it is merged. - The Desk is to tell the user this instead of proposing the work again. - The Desk can't set the wait itself, so it gives the user `salon retry <task> --after <address>`, adding `--note` where the step's agent needs to be told something. - The address is the other task's. A proposal or a plan step can't be waited on.  I added a test for those words in `tests/Salon.Core.Tests/DeskTests.cs`. I ran only `Salon.Core.Tests`; salon's `check` step runs the build and the first test tier next.  The text limits this to tasks of no plan because the server and page work in steps a and b covers only those. The paragraph describes behaviour that step a is building, so it will only be true once that step lands with this one. | 40611 | 1e1e2444 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: pass | 21963 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,213 tests passed

## Tool calls

- implement attempt 1: `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `test` 1

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `tests/Salon.Core.Tests/DeskTests.cs`
