---
task: 20261223-2109-reviewed
address: SAL-TK-741
workflow: reviewed
steps: SAL-PL-67i
stopped: reviewed
started: 2026-12-23T10:09:34Z
ended: 2026-12-23T10:20:37Z
branch: sal/tk-741
base: a492ed2e53e0458468fd5fd6a7b16ef055c938fc
tokens: 83187
by-model: claude-opus-5-5=23293, claude-sonnet-5-5=36601
budget: 0
---

# Task 20261223-2109-reviewed

## Task

> Have a check run of selected tests claim, forecast and record under a kind of its own. Today such a run is filed as the whole check, so one rerun of one test is expected to take as long as the whole suite. It is also not recorded at all.
>
> Starting files and why:
> - `src/Salon.Core/ClaimEstimate.cs`, `CommandKinds` (lines 14-20). `Tool(string tool, bool selected = false)` already gives `"{tool} selected"`. `Check(string name)` gives only `"check {name}"`. Give `Check` the same `selected` parameter, and keep the name of the whole check's kind unchanged, so that runs already kept stay valid.
> - `src/Salon.Engine/PlanBranches.cs`, `CheckRuns.RunAsync` (lines 19-112). Here `kind` is `CommandKinds.Check(name)` whatever `selected` is (line 56). The claim (`MeasuredClaims.For`, line 57) and the expected time (`MeasuredClaims.Takes`, line 71) come from the whole check's runs. `MeasuredClaims.Record` and `timing?.Ran` run only when `selected is null` (lines 94-98). The `Recent` times quoted for a stopped run also come only from whole runs (line 106).
> - `src/Salon.Engine/MeasuredClaims.cs`. `For`, `Takes`, `Recent` and `Record` all work by kind. `For` falls back to `ClaimEstimate.Of(budget, [], declared)`, which is a third of the budget when nothing is measured. Add what you need here, for example a way to ask whether a kind has kept runs.
> - `src/Salon.Engine/StepTools.cs:442-443`. This is how the agent's `test` tool already picks the selected kind. It is the pattern to follow.
>
> Wanted, in `CheckRuns.RunAsync`:
> - **A selected run with measured runs:** where `selected` is not null and runs of `CommandKinds.Check(name, selected: true)` are kept in that repository, it claims and forecasts (`Takes`) from those runs.
> - **A selected run with none measured:** its claim and expected time are those of the whole check. That is the whole check's measured runs, or its declared `config.CheckClaims[name]`, as a whole run would claim. It is never the third of the budget that a command with no runs claims.
> - **A selected run that ran to its end:** it is recorded under the selected kind with `MeasuredClaims.Record`.
> - **A selected run does not touch the whole check's numbers.** It does not change the whole check's kind, its runs, or what the whole check claims.
> - **`CheckTiming` goes on recording whole runs only,** so `timing?.Begin()` and `timing?.Ran` stay as they are for `selected is null`.
> - **A stopped selected run** quotes the recent times of selected runs, or none. Choose which, and say which in your last message.
> - **A declared claim** (`config.CheckClaims`) still wins over any estimate, for both kinds, as now.
>
> Settled: the order of the queue (`QueueOrder`, from step SAL-PL-67a) is unchanged. The selected kind's string should read like `Tool`'s (`"check {name} selected"`) unless there is a reason not to.
>
> Tests, first tier, in `tests/Salon.Engine.Tests/CheckQueueTests.cs`. Copy `A_check_with_no_claim_declared_claims_the_estimate_from_its_runs_and_records_what_it_took` (lines 131-153): a `CommandRuns` in a temporary data folder, a `FakeQueue { Runs = runs }`, `SimulatedChecks` with `usage:`, and assertions on `queue.Requests` and `runs.Of(...)`. To run a selected check, call `CheckRuns.RunAsync(..., selected: "<command>")` directly, as `tests/Salon.Engine.Tests/CheckRerunTests.cs:44` does, or go through `CheckReruns` where that is simpler. The cases:
> - A selected run, once a selected run has been measured, claims what selected runs took: `ClaimEstimate.Of` of those runs. Its request's `Takes` is theirs.
> - A selected run never measured claims as the whole check. Cover both a measured whole check and a declared claim, and in neither case a third of the budget.
> - After a selected run, the whole check's kept runs are unchanged in count, and a following whole run claims the same as before.
> - A selected run that completes is recorded under the selected kind.
>
> Docs: under "Rules" in `docs/salon/concepts/SAL-CN-6-claim.md`, say that a check's run of selected tests is a kind apart from the whole check, and that before it is measured it claims as the whole check.
>
> Done when the cases above pass and the existing tests in `CheckQueueTests.cs`, `CheckRerunTests.cs` and `StoppedCheckTests.cs` still pass. Leave the record of what a wait was for, and the step name of branch checks, alone; those belong to later steps.
>
> The step's line, as the user approved it: **Selected checks measured on their own.** In `src/Salon.Core/ClaimEstimate.cs`, `CommandKinds.Check` tells a check of selected tests from the whole check, as `CommandKinds.Tool` does. `CheckRuns.RunAsync` in `src/Salon.Engine/PlanBranches.cs` claims, forecasts and records a selected run under its own kind. Until a selected run of that check has been measured, the claim and the expected time are those of the whole check, never the third of the budget that an unmeasured command claims, because a third of the memory would hold the line for long. `CheckTiming` goes on recording whole runs only. Tests in the first tier, in `tests/Salon.Engine.Tests/CheckQueueTests.cs`: a selected run once measured claims what selected runs took; one never measured claims as the whole check; a selected run does not change what the whole check claims. Updates `docs/salon/concepts/SAL-CN-6-claim.md`.
>
> This is step SAL-PL-67i of the plan in docs/salon/plans/SAL-PL-67-queue-order-and-server-memory.md.
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A check's run of selected tests now has its own kind, `"check {name} selected"`, and claims, forecasts and records under it. The tests in `CheckQueueTests`, `CheckRerunTests` and `StoppedCheckTests` pass (43 passed, first tier). I did not run the full suite or the process tier.  - **Kind:** `CommandKinds.Check(name, selected = false)` in `ClaimEstimate.cs` gives that string. The whole check's kind is unchanged, so runs already kept stay valid. - **Claim and forecast:** In `CheckRuns.RunAsync`, a selected run uses its own kept runs once there are any. Until then it uses the whole check's runs for both claim and `Takes`, and a declared `config.CheckClaims[name]` still wins. It never falls back to a third of the budget. I added `MeasuredClaims.HasRuns` to ask whether a kind has kept runs. - **Recording:** A selected run that ran to its end is recorded under the selected kind. `CheckTiming` still records whole runs only. - **Stopped selected run:** It quotes the recent times of selected runs, and none when there are none. It does not borrow the whole check's times, because those would misstate how long selected runs take. - **Tests:** Four new first-tier tests in `CheckQueueTests.cs` cover your four cases, with the declared-claim case separate from the measured whole check.   - A selected run claims, and takes, what selected runs took.   - A selected run never measured claims as a measured whole check, and as a declared claim.   - A selected run that completes is recorded under the selected kind, and the whole check's kept runs stay at one.   - A following whole run claims the same as before. - **Docs:** `SAL-CN-6-claim.md` says under "Rules" that selected runs are a kind apart and claim as the whole check until measured. - **Plan:** `SAL-PL-67i` is ticked.  I added no package or project reference. | 36601 | 21e207c7 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - unverified: Process tier and full suite not run by the reviewer   I ran CheckQueueTests, CheckRerunTests and StoppedCheckTests, first tier (43 passed). The change starts no process, so the process tier is not needed. The workflow's check ran the whole first tier (9,974 passed). | 46586 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,974 tests passed

## Tool calls

- implement attempt 1: `read_file` 5, `search_files` 3, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `search_files` 1, `test` 1

## Friction

- review finding: review attempt 1: passed with findings: "- unverified: Process tier and full suite not run by the reviewer   I ran CheckQueueTests, CheckRerunTests and StoppedCheckTests, first tier (43 passed). The change starts no process, so the process tier is not needed. The workflow's check ran the whole first tier (9,974 passed)."

## Files reported changed

- `docs/salon/concepts/SAL-CN-6-claim.md`
- `src/Salon.Core/ClaimEstimate.cs`
- `src/Salon.Engine/MeasuredClaims.cs`
- `src/Salon.Engine/PlanBranches.cs`
- `tests/Salon.Engine.Tests/CheckQueueTests.cs`
