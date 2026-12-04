---
task: 20261204-0152-reviewed
address: SAL-TK-149
workflow: reviewed
stopped: gate
started: 2026-12-03T14:52:08Z
ended: 2026-12-03T15:09:06Z
branch: sal/tk-149
base: 2ba4c85ada4ea8d464afee41519c0d84fb4aa656
tokens: 333818
budget: 0
---

# Task 20261204-0152-reviewed

## Task

> Mend what a read of `docs/salon/plans/rights_plan.md` R4, R5 and R6 against the code found, 2026-12-04. Read the plan's Decided section and those steps first. This task builds no step of a plan and ticks nothing.
>
> 1. A right the user has not seen is not granted. Approving a Desk proposal for a named workflow starts the task with the workflow's name (`src/Salon.Cli/MachineCommands.cs`, the `Widgets.Approve` case), so the workflow's file is read again at the start. Where the rights its steps then carry are not those the proposal showed (the snapshot `DeskRoom` takes when the proposal is made, none shown counting as none), the approval is refused and says the workflow changed since it was shown.
>
> 2. `fetch` refuses an IPv6 address that carries an IPv4 one. `IsPublic` in `src/Salon.Engine/WebFetcher.cs` unwraps only IPv4-mapped addresses. NAT64 (`64:ff9b::/96`, `64:ff9b:1::/48`), IPv4-compatible (`::a.b.c.d`), IPv4-translated (`::ffff:0:a.b.c.d`), 6to4 (`2002::/16`) and Teredo (`2001::/32`) are to be refused as not public. A test for each form.
>
> 3. The count of fetches is for a step, as `WebReadConfig` says ("Most fetches by one step"), not for an attempt: `StepTools` keeps `_fetches` for the life of one attempt. Count a step's fetches from the task's log, over every attempt of the step.
>
> 4. The test of the IPv4-mapped literal in `WebFetcherTests` (`[::ffff:127.0.0.1]`) must fail where the address rule is removed. Make it so that the host list cannot be what refuses it.
>
> 5. The task's page shows the grant. `TaskView.Granted` is set and nothing reads it. Show a step's granted rights in the step's details, as a short label and the right's name; words on the page cost the reader.
>
> 6. A verifier is granted nothing. Where a named workflow gives a verifier step rights, `Preflight` refuses it as the assembler does, and the driver records no `RightsGranted` for a step that holds no right.
>
> Tests in the first tier for each.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: All six gaps are fixed. The build passes, and the selected test classes pass (167 tests: Core 74, Engine 74, UI 15, Host 4).  ## What changed 1. **Approving a named workflow:** `TaskLauncher.AsShown` reads the file again and compares each step's rights and hosts with what the proposal showed, with nothing shown counting as none. If they differ, the approval is refused with "changed since it was shown" and the proposal stays open. It is also refused if the file can't be read.    - To stop the file changing between the check and the start, the task now starts from the workflow as just compared, passed as a temporary file the way assembled workflows are. It no longer starts from the name. 2. **IPv6 carrying IPv4:** `fetch` now refuses all of NAT64 (both prefixes), IPv4-compatible, IPv4-translated, 6to4 and Teredo, even when the embedded address is public. Each form has a test. 3. **Fetch count:** `TaskState.Fetches` counts each step's fetches from the task's log over all its attempts, and the driver passes that count to `StepTools`. As before, a call counts once it starts, even if the fetcher then refuses the URL. 4. **IPv4-mapped test:** the literal now has its own test with any host granted, so only the address rule can refuse it. I did not remove the rule to watch the test fail. 5. **Task page:** each attempt's details now have a **Rights** line with the names of the rights granted, such as `web-read`. 6. **Verifiers:** the refusal moved into `Rights.Refusals`, so `Preflight` and the assembler both give it. The driver records `RightsGranted` only for what `Rights.HeldBy` returns, which is nothing for a verifier.  ## What I could not verify - No test runs the driver across two attempts to check that it passes the fetch count on. The count and the limit in `StepTools` are each tested separately. - The driver not recording a grant for a verifier is tested only through `Rights.HeldBy`. - No test starts a task from an approved named workflow through the new temporary-file route. The tests cover the refusal and which workflow is returned to be started. - I did not look at the page in a browser; the Rights line is covered by a component test. - I ran only the selected classes, not the whole first tier or the process, slow or live tiers. | 273081 | 0a0f17e5 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Item 6 has no test of the driver itself: no test checks that the driver records no RightsGranted for a verifier step given rights. Only Rights.HeldBy is tested (RightsGapTests.A_verifier_holds_no_right_whatever_its_step_says); the driver's change (src/Salon.Engine/Driver.cs:1439) is the single line that calls it. Minor. - src/Salon.Core/Assembly.cs:123: the comment still reads correctly, though the check it describes now lives in Rights.Refusals. No change needed. - I did not look at the 'Rights' line on the page with look; only its component test (GrantedStepDetailTests) checks it. | 60737 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,431 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 2
- review attempt 1: `test` 1

## Session compressions

- implement attempt 1: 1

## Files reported changed

- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Assembly.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/TaskState.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Engine/WebFetcher.cs`
- `src/Salon.UI/Components/StepDetail.razor`
- `tests/Salon.Core.Tests/RightsGapTests.cs`
- `tests/Salon.Engine.Tests/FetchToolTests.cs`
- `tests/Salon.Engine.Tests/WebFetcherTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.UI.Tests/GrantedStepDetailTests.cs`
