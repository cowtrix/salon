---
task: 20261218-1505-reviewed-2
address: SAL-TK-541
workflow: reviewed
steps: SAL-PL-48c
stopped: reviewed
started: 2026-12-18T04:05:46Z
ended: 2026-12-18T04:15:03Z
branch: sal/tk-541
base: 4920c7f8b415766836172877985bd594b519fa23
tokens: 157298
by-model: claude-opus-5-5=35734, claude-sonnet-5-5=85830
budget: 0
---

# Task 20261218-1505-reviewed-2

## Task

> Make a task's repeat of its own tick succeed without changing anything. Agents call `plan_step` with `tick` again on a later attempt and are refused, though what they ask is already done.
>
> In `src/Salon.Core/PlanStepTool.cs`, `Ticking` (about line 28): where the step or part is ticked and `PlanStep.By` is the calling task, succeed: return the document's text unchanged and say it was ticked already (by that task). A step or part ticked by another task, or by hand (no `By`), is still refused. `Splitting` still refuses any ticked step or part, whoever ticked it. A step that is split into parts keeps the answer it gets now.
>
> The caller is in `src/Salon.Engine/StepTools.cs` (about line 1205). It treats a null `Text` as a refusal and otherwise writes the text. Make sure the repeat is logged and answered as a successful call, that the document is left as it was, and that the answer does not claim something was newly written into it. A check that would refuse the write because the document holds other changes should not turn a repeat that changes nothing into a misleading result.
>
> Tests in `tests/Salon.Core.Tests/PlanStepToolTests.cs` cover the same task (succeeds, text unchanged) and another task (refused); keep a case for a tick by hand. Existing cases there that expect "is ticked already." as a refusal may need their documents to name another task or none.
>
> The step's line, as the user approved it: **Let a task tick its own step twice.** In `src/Salon.Core/PlanStepTool.cs`, `plan_step` with `tick` on a step or part that is ticked and names the calling task succeeds, says it was ticked already, and leaves the document as it was. A tick of a step ticked by another task or by hand is still refused, and `split` on any ticked step is still refused. Tests in `tests/Salon.Core.Tests/PlanStepToolTests.cs` cover the same task and another task.
>
> This is step SAL-PL-48c of the plan in docs/salon/plans/SAL-PL-48-quieter-friction.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: A task that ticks its own tick again now succeeds and changes nothing, which is what `SAL-PL-48c` asks. The selected tests in `PlanStepToolTests`, `PlanTaskTests`, `PlanBuildingTests` and `PlanTickConflictTests` passed (35 Core, 61 Engine).  **What changed** - `src/Salon.Core/PlanStepTool.cs`: where the step or part is ticked and `By` is the calling task, `Ticking` returns the text unchanged and says "Step b was ticked already, by …". A tick by another task or by hand is still refused, `split` still refuses any ticked step, and a split step gets the same answer as before. - `src/Salon.Engine/StepTools.cs`: when the text is unchanged, the call skips both the check for other changes in the document and the write. It is logged as successful, and the answer leaves out "Written in …". - **Tests:** one Core test covers the same task's repeat tick and its refused split. One Engine test runs two ticks through the tool. The existing cases already cover a tick by another task (`c.1`) and by hand (`a`); I added a comment saying so.  I ticked `SAL-PL-48c` in the plan.  **Left undone:** `docs/salon/concepts/SAL-CN-8-plan-step.md` should mention this, but this step may not write there. Under "Kept in step with the code", after the sentence on `tick`, it should add: "A tick of what the task ticked already succeeds and changes nothing; a step or part ticked by another task or by hand is refused."  **Not verified:** I ran no `process`-tier tests; the change starts no git, salon or server. | 85830 | af10b382 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Repeat tick succeeds, writes nothing, says no 'Written in'   `PlanStepTool.Ticking` now returns the text unchanged when `By` is the calling task. A tick by another task or by hand is still refused. `Splitting` still refuses any ticked step or part. A step split into parts keeps its answer, because that check runs before the ticked check. In `StepTools.PlanStep`, an unchanged text skips both the check for other changes in the document and the write. The call is logged as completed, and the answer leaves out 'Written in …'. The new Core test and the new Engine test pass when run by name. The Engine test asserts the exact answer, that nothing was refused and that the document is unchanged, so it would fail without either half of the change. The tick of `SAL-PL-48c` in the plan matches the work. - follow-up: SAL-CN-8-plan-step.md should mention the repeat tick   The author could not write `docs/salon/concepts/SAL-CN-8-plan-step.md`. It should say that a tick of what the task ticked already succeeds and changes nothing, and that a tick of a step or part ticked by another task or by hand is refused. The author's result gives the exact sentence. | 71468 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,514 tests passed

## Tool calls

- implement attempt 1: `read_file` 11, `search_files` 13, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 1, `test` 1, 1 refused

## Friction

- refused: review attempt 1: `read_file` refused once: "This file has 4 part(s)."
- review finding: review attempt 1: passed with findings: "- note: Repeat tick succeeds, writes nothing, says no 'Written in'   `PlanStepTool.Ticking` now returns the text unchanged when `By` is the calling task. A tick by another task or by hand is still refused. `Splitting` still refuses any ticked step or part. A step split into parts keeps its answer, because that check runs before the ticked check. In `StepTools.PlanStep`, an unchanged text skips both the check for other changes in the document and the write. The call is logged as completed, and the answer leaves out 'Written in …'. The new Core test and the new Engine test pass when run by name. The Engine test asserts the exact answer, that nothing was refused and that the document is unchanged, so it would fail without either half of the change. The tick of `SAL-PL-48c` in the plan matches the work. - follow-up: SAL-CN-8-plan-step.md should mention the repeat tick   The author could not write `docs/salon/concepts/SAL-CN-8-plan-step.md`. It should say that a tick of what the task ticked already succeeds and changes nothing, and that a tick of a step or part ticked by another task or by hand is refused. The author's result gives the exact sentence."

## Files reported changed

- `src/Salon.Core/PlanStepTool.cs`
- `src/Salon.Engine/StepTools.cs`
- `tests/Salon.Core.Tests/PlanStepToolTests.cs`
- `tests/Salon.Engine.Tests/PlanTaskTests.cs`
