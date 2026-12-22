---
task: 20261222-1836-assembled
address: SAL-TK-660
workflow: assembled
stopped: gate
started: 2026-12-22T07:36:04Z
ended: 2026-12-22T07:57:53Z
branch: sal/tk-660
base: 8cc67884742f01598650f3391ae4800a0315ed1a
tokens: 251032
by-model: claude-opus-5-5=72054, claude-sonnet-5-5=106924
budget: 0
---

# Task 20261222-1836-assembled

## Task

> Let an author take back a tick it gave too early with `plan_step`, so the plan never claims more than was built.
>
> ## The problem
> `plan_step` (`src/Salon.Core/PlanStepTool.cs`, called from `PlanStep` in `src/Salon.Engine/StepTools.cs`, around line 1264) has two actions, `tick` and `split`. Once a step is ticked, it refuses to split it, and nothing can untick it. In SAL-TK-658 an author ticked SAL-PL-58e in its first attempt. Later attempts found part of the step undone, but could neither untick nor split it, so the plan claimed more than was built.
>
> ## What is wanted
> 1. **New action `untick`.** It takes one of the task's own steps or parts, and removes a tick only where this task gave it: the tick names this task, as in `Ticking`. It refuses with a reason in these cases:
>    - a tick given by another task;
>    - a step or part that is not the task's own;
>    - a step or part that is not ticked.
>    Unticking a part that ticked its parent step "with its last" also unticks the parent. Unticking something that is not ticked by this task changes nothing and says so.
> 2. **Split after untick.** Once unticked, the step can be split as any unticked step can. Check that the rules for what a task may change in its plan's document (`document.Refusals` and `PlanDocumentChange.cs`) allow the task to remove its own tick. Today they may treat any removed tick as a forbidden change. They must still refuse removing a tick that another task gave, or one present when the task began.
> 3. **Words.** These must name `untick`:
>    - the action check and refusal text in `StepTools.cs`;
>    - the tool's description in `src/Salon.Tools.Mcp/McpToolServer.cs`;
>    - the author's prompt in `src/Salon.Core/PromptBuilder.cs`, around lines 381 to 386. Add one sentence there: where an earlier attempt ticked what is not built whole, untick it and split it.
>    - any manual page that lists `plan_step`'s actions.
>
> ## Tests
> Copy the existing tests of `PlanStepTool.Ticking` and `Splitting`. Test:
> - untick of the task's own tick, then a split of that step;
> - untick refused for another task's tick;
> - untick refused for a step that isn't the task's;
> - untick of the last ticked part, which also unticks the parent;
> - the document-change rules accepting the untick in a worktree, and still refusing to remove another task's tick.
>
> ## Done when
> An author who ticked a step can untick and split it in a later attempt, the build and first-tier tests pass, and the tool's description and prompt say how.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added an `untick` action to `plan_step`. The build passes. My one full first-tier run passed except for two tests in `PlanTaskTests.cs`. I fixed both afterwards and could not re-run them, because `test` with `select` failed every time with "An error occurred invoking 'test'".  **What I changed** - **New action:**   - `PlanStepTool.Unticking` in `src/Salon.Core/PlanStepTool.cs` takes back a tick this task gave. The edit itself is `Plans.UntickBy` in `src/Salon.Core/Plans.cs`, a line-level edit that leaves the step's other lines as written.   - Unticking a part whose last tick also ticked its parent unticks the parent too.   - It refuses another task's tick, a step that isn't the task's, and a step that has parts.   - On a step that isn't ticked it changes nothing and says so. - **Split after untick:** an unticked step splits as any unticked step does. - **Document-change rules:** I made no change to `TaskPlanChanges` or `PlanDocumentChange`. They compare the document against its state when the task began, so the task's own tick, taken back, matches that state. Removing a tick that was there at the start is still refused. - **Words:**   - The action check and its refusal text in `StepTools.cs` now name `untick`.   - So do the tool's description in `McpToolServer.cs` and the author's prompt in `PromptBuilder.cs`, which gets the one sentence you asked for.   - No manual page lists `plan_step`'s actions, so I edited none.  **Tests** - **Added in `PlanStepToolTests.cs`:**   - untick then split;   - the last part unticking its parent;   - a theory over the refusals;   - untick of a step that isn't ticked;   - the rules refusing removal of a tick present at the start. - **Added in `DriverTests.cs`:** one test that the worktree rules accept the task's own untick and still refuse removing a tick present at the start. - **Updated:** `PlanTaskTests.cs`, which expected the old "tick or split" wording. One test also used `untick` as its example of an invalid action, so I changed that to `remove`.  **Left undone** - **Other task's tick:** the rules cannot tell a tick another task gave mid-task from the task's own, because they compare against the start. The tool catches that case by the `by` mark. - **Untested:** I added no direct test of the tool refusing another task's tick after the document has moved on.  No package or project references were added. | 79962 | 8f18fcb9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: SAL-CN-8 still lists only tick and split   `docs/salon/concepts/SAL-CN-8-plan-step.md`, section "Kept in step with the code", lists `plan_step`'s actions: "`tick` ticks one of the task's steps or parts, with `by`. `split` writes one as parts…". It also says "A task's change to its plan's document is kept only where it is such ticks and splits; any other is refused." Both now leave out `untick`. The author's result says no page lists the actions, but this concept does. AGENTS.md says to change a concept along with the code where the step may write it, and otherwise to say in the last message what it should now say. Add a sentence such as: "`untick` takes back a tick the task gave, and the tick of the step that part completed, so an earlier attempt's tick can be split." Also widen the "kept only where" sentence so that taking back the task's own tick is kept. If this step may not write `docs/`, give that wording in the last message. - follow-up: Tick-rule test repeats itself and DriverTests   In `PlanStepToolTests.A_tick_that_was_in_the_document_when_the_task_began_may_not_be_taken_back_but_the_tasks_own_may`, the first assertion, `Refusals(One, Text, Text, …)` is empty, holds for any unchanged document. It tests nothing about unticking. The third assertion, that removing c.1's tick by SAL-TK-3 is refused, states the same fact as `DriverTests.A_task_may_take_back_its_own_tick_in_its_worktree_but_not_one_the_plan_had_when_it_began`. AGENTS.md asks for one fact in one place, so one of the two could be dropped. | 88476 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `plan_step` now has an `untick` action. One review point is open: SAL-CN-8 still lists only `tick` and `split`. That file is outside what this step may write (`src/**`, `tests/**`, `docs/salon/manual/**`).  `PlanStepToolTests` and `PlanTaskTests` pass when run by name. I did not re-run the whole first tier after the last edit. The `DriverTests` test for the worktree rules was not re-run either.  **What untick does** - `PlanStepTool.Unticking` (`src/Salon.Core/PlanStepTool.cs`) takes back a tick only where this task gave it. The edit is `Plans.UntickBy` in `src/Salon.Core/Plans.cs`, which changes only the tick line. - Unticking a part whose last tick also ticked its parent unticks the parent too. - It refuses another task's tick, a step or part that isn't the task's, and a step that has parts. - On a step that isn't ticked it changes nothing and says so. - An unticked step then splits as any unticked step does.  **Document-change rules** - I made no change to `TaskPlanChanges` or `PlanDocumentChange`. They compare the document with its state when the task began, so a task's own tick, taken back, matches that state. - Removing a tick that was there at the start is still refused. - The rules cannot tell a tick another task gave mid-task from the task's own, because they compare against the start. The tool refuses that case by the `by` mark. The refusal theory covers it, but no test checks the rules for it.  **Words** - The action check and refusal text in `StepTools.cs` name `untick`. - The tool's description in `McpToolServer.cs` names `untick`. - `PromptBuilder.cs` has the one sentence you asked for. - No manual page lists `plan_step`'s actions, so I changed none.  **Tests** - `PlanStepToolTests.cs` covers:   - untick then split;   - the last part unticking its parent;   - refusals for another task's tick and for a step that isn't the task's;   - untick of a step that isn't ticked;   - the rules refusing removal of a tick present at the start. - `DriverTests.cs` covers the worktree rules accepting the task's own untick and still refusing removal of a tick present at the start. - `PlanTaskTests.cs` was updated for the new "tick, untick or split" wording. One test there used `untick` as its example of an invalid action, so it now uses `remove`. - From the review: in `A_tick_that_was_in_the_document_when_the_task_began_may_not_be_taken_back` I dropped the empty-refusals assertion and the c.1 assertion, which `DriverTests` already holds. I renamed the test to match.  **Wording for SAL-CN-8** (`docs/salon/concepts/SAL-CN-8-plan-step.md`, "Kept in step with the code"): - Add: "`untick` takes back a tick the task gave, and the tick of the step that part completed, so an earlier attempt's tick can be split." - Widen "A task's change to its plan's document is kept only where it is such ticks and splits" so that taking back the task's own tick is kept.  I added no package or project references. | 26962 | 962e1111 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: SAL-CN-8 still names only tick and split   `docs/salon/concepts/SAL-CN-8-plan-step.md` line 70 ("Kept in step with the code") still lists only `tick` and `split`. It also says a task's change to its plan's document is kept only where it is ticks and splits. This step's write scope did not include concepts, and the task asked only for manual pages. The author's result gives the wording, as the last review asked: add "`untick` takes back a tick the task gave, and the tick of the step that part completed, so an earlier attempt's tick can be split." and widen the "kept only where" sentence. Someone who may write concepts should apply it. - follow-up: No rules test for a mid-task tick by another task   `TaskPlanChanges`/`PlanDocumentChange` compare against the document where the task began. Only the `by` check in `PlanStepTool.Unticking` refuses removing a tick another task gave after this task began; the document rules do not. The author says so in their result. The tool's refusal is tested (`What_is_not_the_tasks_tick_to_take_back_is_refused_and_said`, row c.1). | 55632 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `4BC194015DCE37BC`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,528 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,528 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 9, `build` 1, `test` 1, 5 refused
- review attempt 1: `read_file` 5, `search_files` 1, 1 refused
- implement attempt 2: `search_files` 1, `read_file` 1, `test` 2, 1 refused
- review attempt 2: `read_file` 2, `search_files` 2, `test` 1, 1 refused

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused 3 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `read_file` refused 2 times: "Give a path listed by list_files."
- refused: review attempt 1: `read_log` refused once: "The task's description does not cite SAL-TK-660, so its log is not given."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- waited: 5 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: SAL-CN-8 still names only tick and split   `docs/salon/concepts/SAL-CN-8-plan-step.md` line 70 ("Kept in step with the code") still lists only `tick` and `split`. It also says a task's change to its plan's document is kept only where it is ticks and splits. This step's write scope did not include concepts, and the task asked only for manual pages. The author's result gives the wording, as the last review asked: add "`untick` takes back a tick the task gave, and the tick of the step that part completed, so an earlier attempt's tick can be split." and widen the "kept only where" sentence. Someone who may write concepts should apply it. - follow-up: No rules test for a mid-task tick by another task   `TaskPlanChanges`/`PlanDocumentChange` compare against the document where the task began. Only the `by` check in `PlanStepTool.Unticking` refuses removing a tick another task gave after this task began; the document rules do not. The author says so in their result. The tool's refusal is tested (`What_is_not_the_tasks_tick_to_take_back_is_refused_and_said`, row c.1)."

## Files reported changed

- `src/Salon.Core/PlanStepTool.cs`
- `src/Salon.Core/Plans.cs`
- `src/Salon.Core/PromptBuilder.cs`
- `src/Salon.Engine/StepTools.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Core.Tests/PlanStepToolTests.cs`
- `tests/Salon.Engine.Tests/DriverTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskTests.cs`
