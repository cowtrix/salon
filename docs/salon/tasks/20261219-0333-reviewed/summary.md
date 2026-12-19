---
task: 20261219-0333-reviewed
address: SAL-TK-592
workflow: reviewed
steps: SAL-PL-54c
stopped: reviewed
started: 2026-12-18T16:33:16Z
ended: 2026-12-18T16:55:34Z
branch: sal/tk-592
base: ca462bcb35b88667ea8ed21ce2aea014f0efe3cb
tokens: 268430
by-model: claude-opus-5-5=41200, claude-sonnet-5-5=186030
budget: 0
---

# Task 20261219-0333-reviewed

## Task

> Build on steps a and b, both merged. Step a gave `SavedTask`, `StepSelection` and `StartRecord` in `src/Salon.Core/StepSelection.cs`. Step b gave `StepExplanation` with its Recorded, Today and Unknown facts. This step adds the account of where the selected step could write and which rights it held. Tools offered or called belong to the next step. So do the CLI and the docs. Do not add them here.
>
> Read the plan document `docs/salon/plans/SAL-PL-54-explain-the-present-system.md`: "The command", and the table row "Where could it write?". Extend the same three-way result.
> - **Recorded.** The saved step's write scope and named territories, from `workflow.json`. The plan territory and plan or Specialist identity, from `task.json`, where present. The selected start's `RightsGranted`, with each right's parameters and restrictions as structured fields. Give the source of each fact, down to the start where it matters.
> - **Under today's rules.** Apply today's protected paths (`SalonConfig.ProtectedPaths`/`IsProtected`) and today's Specialist delegation (see `src/Salon.Core/Specialists.cs` and `SpecialistListening.cs`) to those saved facts. Reuse the driver's own decision: `Driver.OutsideScope` (src/Salon.Engine/Driver.cs, around line 1015) and the territory handling beside it. Do not copy it. If it needs moving to Core or exposing to be reusable, do so without changing its behaviour. Say which inputs come from today's repository.
> - **Unknown.** Protected paths and Specialist authority at the time, and any grant the log lacks. A Specialist or setting that is missing today must not be shown as missing at the time.
>
> Show baseline rights, meaning what the step kind and scope give, apart from extra grants. Relate the start's grants to the saved step's `Rights.HeldBy(step)`, which is in `src/Salon.Core/Rights.cs`. Fix a gap that the step a review found. Today `StartRecord.Of` sets `Granted` to null whenever a start has no `RightsGranted`, so "this step holds no rights" and "this log is from before rights were recorded" look the same. The driver appends `RightsGranted` only when `Rights.HeldBy(step)` is non-empty (Driver.cs, around line 2622). Use the saved step to tell the two apart. A step that holds no rights gives an empty recorded list. A step that holds rights but has no grant event gives Unknown.
>
> Never echo raw refusal text, call arguments or environment values.
>
> Tests, first tier, in the simulated repository with the real driver, with no git, live agent or new process:
> 1. A writing author under a plan. Its scope, territories and plan territory are recorded, and a change the driver accepts and a change it refuses agree with the account under today's rules.
> 2. A read-only reviewer, whose empty write scope explains it.
> 3. A delegated author whose Specialist authority is narrower than the task's scope. Compare with the driver's accepted and refused changes.
> 4. Change the Specialist and its settings after the start, then remove them. The recorded facts are unchanged both times. Only the account under today's rules changes, and a delegation missing today is reported as unknown at the time, not as absent then.
> 5. An old log with no `RightsGranted` for a step that holds rights gives Unknown. A step that holds no rights gives an empty recorded list.
>
> Write only within the plan's territory. Done when the build and the tests pass and no existing test breaks.
>
> The step's line, as the user approved it: **Account for writes and grants.** Show how the saved scope, named territories, plan territory, protected paths and Specialist delegation bear on writing. Reuse the driver's decisions where the inputs survive. Show baseline rights separately from extra grants and their restrictions. Relate the selected attempt's grants to the saved step. Exercise a writing step under a plan, a read-only reviewer and a delegated author whose authority is narrower than the task. Compare with changes the driver accepts or refuses. Leave missing historical policy explicit. Change and then remove the Specialist and its settings. The saved facts must survive both changes without implying that a missing current delegation was missing at the time.
>
> This is step SAL-PL-54c of the plan in docs/salon/plans/SAL-PL-54-explain-the-present-system.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I've added the write and grant account for SAL-PL-54c and ticked the step. It builds, and the tests I selected pass. Salon's checks run the full first tier next.  **What the explanation now holds** (in `StepExplanation`) - **Recorded:** the saved write scope, named territories and extra rights from `workflow.json`. The plan, plan territory and Specialist from the task's start. Each start's grants with their hosts, their source, and whether they match what the saved step holds. - **Today:**   - The baseline rights that the step's kind and scope give.   - The scope as the driver would bound it, today's protected paths and the Specialist's territory.   - Whether the delegation still allows the task.   - `Refused(paths)`, which answers with the same decision the driver uses. - **Unknown:** the protected paths and Specialist authority when the step ran, and any grant the log lacks.  **Changes to existing code** - The driver's write decision moved unchanged from `Driver.cs` to `src/Salon.Core/WriteDecision.cs`, so the driver and the account share it. I updated the tests that called it. - A start of a step that holds no rights now shows an empty grant list. One that holds rights but has no grant event shows unknown. I changed one assertion in `StepSelectionTests` to match. - `StepExplanation.Of` now also takes today's write bounds, which `TodaysWriting.Bounds` in the engine reads. A broken `salon.json` leaves only the built-in protected paths, and the account says they came from the build.  **Where this differs from the task text** - The plan territory and Specialist are not in `task.json`. They are in the `TaskStarted` event in `events.jsonl`, so I read them there and cite that as the source. - Baseline rights leave out those that depend on configuration or the task: checks, naming, questions and plan steps. They fit with the tools account in the next step.  **Limits** - A drafting task's extra rule, exactly one definition file, is not in `Refused`. - A plan's own document is judged there by its path alone. The driver also looks at what the change says.  I added no CLI, docs or tool listing, as those belong to later steps. I did not run the process tier; I changed nothing that starts git, salon or a server. | 186030 | 7dbb7741 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Unreadable salon.json fallback has no test   `TodaysWriting.Bounds` (src/Salon.Engine/TodaysWriting.cs) falls back to the built-in protected paths and marks them `TodaysInput.Build` when `ConfigLoader.TryWeights` returns null. No test covers this branch, so the account could wrongly report its source when the repository's configuration is broken. The next step's CLI will show this source, so a test there, run through the command, would be the place to cover it. - follow-up: Account omits drafting and plan-document content rules   `WritingToday.Refused` leaves out the drafting task's rule of exactly one definition file. It also judges the plan's document by its path alone and passes no `IPlanDocumentRule`. Both limits are stated in the doc comment and in the author's result. The next step's CLI output should say so, so that a reader does not take `Refused` as the driver's whole decision for those tasks. | 82400 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `9AAA0C8087A4A285`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,660 tests passed

## Tool calls

- implement attempt 1: `read_file` 25, `search_files` 17, `build` 2, `test` 5, `plan_step` 1, 2 refused
- review attempt 1: `read_file` 3, `search_files` 4, `test` 1, 1 refused

## Friction

- refused: implement attempt 1: `search_files` refused 2 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 10 min in all to start or for the machine's resources
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Unreadable salon.json fallback has no test   `TodaysWriting.Bounds` (src/Salon.Engine/TodaysWriting.cs) falls back to the built-in protected paths and marks them `TodaysInput.Build` when `ConfigLoader.TryWeights` returns null. No test covers this branch, so the account could wrongly report its source when the repository's configuration is broken. The next step's CLI will show this source, so a test there, run through the command, would be the place to cover it. - follow-up: Account omits drafting and plan-document content rules   `WritingToday.Refused` leaves out the drafting task's rule of exactly one definition file. It also judges the plan's document by its path alone and passes no `IPlanDocumentRule`. Both limits are stated in the doc comment and in the author's result. The next step's CLI output should say so, so that a reader does not take `Refused` as the driver's whole decision for those tasks."

## Files reported changed

- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/StepSelection.cs`
- `src/Salon.Core/WriteDecision.cs`
- `src/Salon.Core/WritingAccount.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/PlanDocumentChange.cs`
- `src/Salon.Engine/TodaysWriting.cs`
- `tests/Salon.Core.Tests/StepSelectionTests.cs`
- `tests/Salon.Engine.Tests/DriverTests.cs`
- `tests/Salon.Engine.Tests/PlanTerritoryWriteTests.cs`
- `tests/Salon.Engine.Tests/ReviewFilesTests.cs`
- `tests/Salon.Engine.Tests/StepExplanationTests.cs`
- `tests/Salon.Engine.Tests/StepWritingTests.cs`
- `tests/Salon.Engine.Tests/ToolQueueTests.cs`
- `tests/Salon.Engine.Tests/ToolsTests.cs`
