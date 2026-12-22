---
task: 20261222-2018-reviewed
address: SAL-TK-668
workflow: reviewed
steps: SAL-PL-63c
stopped: reviewed
started: 2026-12-22T09:18:34Z
ended: 2026-12-22T09:32:20Z
branch: sal/tk-668
base: 21cc5559ef328bc2adca7962f1fcf8e5bf42ef65
tokens: 115035
by-model: claude-opus-5-5=30600, claude-sonnet-5-5=53835
budget: 0
---

# Task 20261222-2018-reviewed

## Task

> Goal: a `plan` task started with `Rewrites = "TST-PL-3, TST-PL-4"` rewrites both plans in place and is given no new plan address. If any one of the plans may not be rewritten, the whole start is refused before anything is made.
>
> Already on the branch:
> - `Plans.Named(string?)` in `src/Salon.Core/Plans.cs`: splits, trims, upper-cases and dedupes, in order. It does not validate.
> - `RewrittenPlanStart(Plan, Document)`, and `TaskStarted.RewrittenPlans` (nullable) in `src/Salon.Core/Events.cs`.
> - `TaskState.RewrittenPlans` (non-null; an old log falls back to `WritesPlan` and `RewrittenDocument`).
> - The plan check already runs on every plan in `State.RewrittenPlans`. That was step b, through `Driver.RunCheckAsync`.
>
> Where to change:
> 1. `src/Salon.Engine/PlanTasks.cs`, `ForRewriting` (about lines 133–176).
>    - It takes the list from `Plans.Named` in place of one string, and returns a list of `(Address Plan, string Document)`, in order.
>    - Run the existing checks on each plan in turn: workflow, address, prefix, approved, committed document, unfinished tasks. Throw on the first failure with exactly the message the single plan gets today.
>    - Refuse an empty list as text that is not a plan address.
>    - For unfinished tasks, a plan counts as held where it equals `state.WritesPlan` or any plan in `state.RewrittenPlans`. The message says "rewritten" where the task rewrites it (`RewrittenPlans` non-empty or `RewrittenDocument` set) and "written" otherwise. So a task that rewrites A and B refuses a later rewrite of B with "Plan B is being rewritten by …".
>    - The step-being-built check stays as it is, applied to each plan.
> 2. `src/Salon.Engine/DeskRoom.cs` line 987 calls `ForRewriting(...).Plan`. Adapt only that call so it compiles and behaves as today for one plan, for example by passing `Plans.Named(rewrites)` and recording the lead.
>    - The Desk's full handling of several plans is step SAL-PL-63d. Do not do it here, and do not change `DeskRoom.cs` further.
> 3. `src/Salon.Engine/Driver.cs`.
>    - `StartAsync` (about lines 330–480):
>      - `plansAnew` is false when `Plans.Named(options.Rewrites)` is non-empty.
>      - `ForRewriting` gets that list, before `Directory.CreateDirectory` as now.
>      - No `PL` is minted when the list is non-empty (about line 375).
>      - `writes` is the lead's address.
>      - `TaskStarted.WritesPlan` and `RewrittenDocument`, and so `task.json`'s `WritesPlan`, are the lead's.
>      - `TaskStarted.RewrittenPlans` holds every plan and document, for one plan or several.
>    - `RequestAddress` (about line 3518): where `State.RewrittenPlans` has more than one plan, answer with all of them, the first named as the lead. Keep the single-plan answer "The plan this task writes is X." unchanged.
>    - The doc comment of `TaskOptions.Rewrites` (line 36) says it is one plan or a comma-separated list, the first the lead.
>    - Change nothing else in `Driver.cs`.
>
> Tests, in `tests/Salon.Engine.Tests/PlanRewritingTests.cs`:
> - Add a helper that commits a second unapproved plan, `TST-PL-4`, beside `TST-PL-3`. The `Rewrite` and `Refused` helpers may gain a parameter, but the existing single-plan tests must keep their assertions unchanged.
> - A task rewriting "TST-PL-3, TST-PL-4":
>   - takes no address: the catalogue holds no `PL`;
>   - `TaskStarted.WritesPlan` and `Driver.ReadTaskInfo(...).WritesPlan` are `TST-PL-3`;
>   - `RewrittenPlans` has both, in order;
>   - both documents on the task's branch are the planner's rewritten text, with ticked steps as before.
> - A two-plan rewrite whose planner changes a ticked step of `TST-PL-4` is refused by the check and goes back to the planner. Its output starts with "TST-PL-4: Ticked step …", as the existing single-plan test does for `TST-PL-3`.
> - These batches are each refused with that plan's own message, and leave no task folder, branch or catalogue entry, as `Refused` checks:
>   - one plan approved;
>   - one missing;
>   - one of another prefix;
>   - one being rewritten by an unfinished task.
> - While a task rewriting both is unfinished, a later task rewriting `TST-PL-4` alone is refused with "Plan TST-PL-4 is being rewritten by TST-TK-1."
>
> Done when: `dotnet build` passes; `tests/Salon.Engine.Tests`, `tests/Salon.Core.Tests` and `tests/Salon.Host.Tests` pass; and the existing single-plan tests pass unchanged. Tick SAL-PL-63c in `docs/salon/plans/SAL-PL-63-rewrite-several-plans-in-place.md` when it is built.
>
> The step's line, as the user approved it: **Driver starts a rewrite of several plans.** In `src/Salon.Engine/PlanTasks.cs`, `ForRewriting` takes the list that `Plans.Named` gives and returns each plan's address and document, refusing the whole batch on the first plan that fails with the message the single plan gets, and reading an unfinished task's plans through `TaskState.RewrittenPlans`. In `src/Salon.Engine/Driver.cs`, `StartAsync` treats `options.Rewrites` as the list: `plansAnew` is false for any non-empty list, no `PL` address is minted for it, `WritesPlan` and `RewrittenDocument` of `TaskStarted` and `task.json` are the lead's, and `RewrittenPlans` holds all; `RequestAddress` answers a request for a plan address with the plans the task rewrites. `TaskOptions.Rewrites`'s comment says a list. Tests in `tests/Salon.Engine.Tests/PlanRewritingTests.cs`, using a repository with `TST-PL-3` and `TST-PL-4`: a task that rewrites both takes no address (the catalogue holds no `PL`, `Driver.ReadTaskInfo` and `TaskStarted` name the lead, `RewrittenPlans` has both, and both documents on the task's branch are the rewritten text with their ticked steps as before); a rewrite that changes a tick of the second plan goes back to the planner, as the single-plan test does for the first; and a batch of which one plan is approved, missing, of another prefix or being rewritten by an unfinished task is refused with that plan's message and leaves no task folder, branch or catalogue entry, as `Refused` in that file checks. A later task that rewrites the second plan only is refused while the first task is unfinished. The fault they catch is a task that edits two plans being given a new plan address, or one plan of two being left unchecked or half started.
>
> This is step SAL-PL-63c of the plan in docs/salon/plans/SAL-PL-63-rewrite-several-plans-in-place.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A `plan` task started with `Rewrites = "TST-PL-3, TST-PL-4"` now rewrites both plans in place and takes no new plan address. `PlanRewritingTests` passes (19 tests). I did not run `Salon.Core.Tests` or `Salon.Host.Tests`, and I did not run a full `dotnet build`. The tests did compile the changes. I ticked SAL-PL-63c.  **One deviation from your brief:** `ForRewriting` still takes the raw string and calls `Plans.Named` itself, instead of taking the list. `Plans.Named` upper-cases, so a list from the callers turned `'a plan'` into `'A PLAN'` in the "not the address of a plan" message. That broke two existing tests, and your brief says the single plan keeps its message. Taking the raw text lets the message quote what the caller gave. Because of this, `DeskRoom.cs` only changed to take `[0].Plan` of the result.  - **`PlanTasks.cs`:**   - `ForRewriting` returns each plan's address and document, in order.   - It runs the existing checks on each plan in turn and refuses the whole batch on the first failure, with the single plan's message.   - An empty list is refused as text that is not a plan address.   - A plan counts as held where it is the `WritesPlan` or in `RewrittenPlans` of an unfinished task. The message says "rewritten" where that task rewrites plans. - **`Driver.cs`:**   - `plansAnew` is false for any non-empty list, and no `PL` is minted for it.   - `WritesPlan`, `RewrittenDocument` and `task.json` carry the lead's values.   - `TaskStarted.RewrittenPlans` holds all the plans, for one plan or several.   - `RequestAddress` lists all the plans, naming the first as the lead, where there are two or more. The single-plan answer is unchanged.   - The `TaskOptions.Rewrites` comment now says it can be a list. - **`PlanRewritingTests.cs`:**   - A two-plan rewrite takes no address, names `TST-PL-3` as the lead, has both plans in order, and leaves both rewritten documents on the task's branch.   - A changed tick of `TST-PL-4` is refused by the check, with output starting "TST-PL-4: Ticked step a is changed.", and goes back to the planner.   - Batches with a plan that is approved, missing, of another prefix or held by an unfinished task are refused whole and leave nothing behind.   - While the two-plan task is unfinished, a later rewrite of `TST-PL-4` alone is refused with "Plan TST-PL-4 is being rewritten by TST-TK-1."   - The existing single-plan tests are unchanged and pass.  I added no package or project reference. | 53835 | 13afd8d0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Two-plan RequestAddress answer has no test   `Driver.RequestAddress` (src/Salon.Engine/Driver.cs ~3520) now answers "The plans this task rewrites are …. The first, …, is the lead." when `State.RewrittenPlans` has more than one plan. No test covers that branch, and the brief did not ask for one. Step SAL-PL-63d or a later step could add a test where a planner of a two-plan rewrite asks for a plan address. - follow-up: ForRewriting still takes the raw text, not the list   The brief said `PlanTasks.ForRewriting` should take the list from `Plans.Named`. The author kept a string parameter and calls `Plans.Named` inside the method. Their reason holds: `Plans.Named` upper-cases, so a refusal would have quoted 'A PLAN' in place of 'a plan', and two existing single-plan tests would have broken. A refusal now quotes the caller's own text through a case-insensitive lookup back into `given`. The step's behaviour is the same either way. SAL-PL-63d's line says the Desk "calls `PlanTasks.ForRewriting` on it", and that works with the string. The planner of SAL-PL-63d should know about this choice. | 61200 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,656 tests passed

## Tool calls

- implement attempt 1: `read_file` 8, `search_files` 5, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 1, `search_files` 2

## Friction

- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Two-plan RequestAddress answer has no test   `Driver.RequestAddress` (src/Salon.Engine/Driver.cs ~3520) now answers "The plans this task rewrites are …. The first, …, is the lead." when `State.RewrittenPlans` has more than one plan. No test covers that branch, and the brief did not ask for one. Step SAL-PL-63d or a later step could add a test where a planner of a two-plan rewrite asks for a plan address. - follow-up: ForRewriting still takes the raw text, not the list   The brief said `PlanTasks.ForRewriting` should take the list from `Plans.Named`. The author kept a string parameter and calls `Plans.Named` inside the method. Their reason holds: `Plans.Named` upper-cases, so a refusal would have quoted 'A PLAN' in place of 'a plan', and two existing single-plan tests would have broken. A refusal now quotes the caller's own text through a case-insensitive lookup back into `given`. The step's behaviour is the same either way. SAL-PL-63d's line says the Desk "calls `PlanTasks.ForRewriting` on it", and that works with the string. The planner of SAL-PL-63d should know about this choice."

## Files reported changed

- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanTasks.cs`
- `tests/Salon.Engine.Tests/PlanRewritingTests.cs`
