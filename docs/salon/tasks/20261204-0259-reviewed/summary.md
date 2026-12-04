---
task: 20261204-0259-reviewed
address: SAL-TK-153
workflow: reviewed
steps: SAL-PL-11b
stopped: reviewed
started: 2026-12-03T15:59:38Z
ended: 2026-12-03T16:14:34Z
branch: sal/tk-153
base: b541492ff2175f0a3a0e55644209a6614bcf514e
tokens: 123919
budget: 0
---

# Task 20261204-0259-reviewed

## Task

> Build step SAL-PL-11b, "The owner is told the territory", of `docs/salon/plans/SAL-PL-11-steps-that-collide.md`. The step's line as approved is the whole scope.
>
> Why: a plan's owner wrote a brief that also asked for an edit of a file outside the plan's territory. The reviewer failed the task for that edit alone. The owner is shown the territory nowhere in what it is told of a ready step.
>
> How it stands now (re-read the code, since line numbers may move):
> - `src/Salon.Core/Owner.cs`: `ReadyText(step, line, of)` says a step or part is ready, quotes its line, asks for `brief` and says what happens without one. The private `ToolLine` holds the description of `brief` that the owner's standing text gives.
> - `src/Salon.Engine/OwnerNews.cs`: `Holds` calls `Owner.ReadyText` the first time a ready step is put to the owner. `Live(step.Plan)` gives the plan's state there; `PlanState` (`src/Salon.Core/PlanRun.cs`) has the plan's `Territory`.
> - `src/Salon.Engine/OwnerRoom.cs` refuses a brief that is empty, too long, or for a step not ready, done or begun. It looks at no path.
> - `src/Salon.Tools.Mcp/McpToolServer.cs` has a second, shorter description of the `brief` tool.
>
> What is wanted:
> 1. What the owner is told of a ready step, or part, lists the plan's territory as it stands when the owner is told (an approved change to the plan may have altered it).
> 2. The description of `brief` says that a brief asks for no change outside the plan's territory, and that such a change is to be passed up (the owner's tool for that is `pass_up`, `Core.Escalations.Tool`). A brief may still name a file outside the territory to be read: the rule is about changes. The step names `Owner.cs` for this; if the description in `McpToolServer.cs` is also changed, keep the two in agreement.
> 3. No brief is refused for its paths. Add no check of a brief's text.
>
> Where: `src/Salon.Core/Owner.cs` and `src/Salon.Engine/OwnerNews.cs`. Another task of this plan (SAL-PL-11c) may run at the same time and changes `Events.cs`, `TaskState.cs`, `TaskPlanChanges.cs`, `PromptBuilder.cs`, `Texts/` and `Driver.cs`; stay out of those files.
>
> How to tell it is done: tests in `tests/Salon.Core.Tests` (for example beside the `ReadyText` assertions in `PlanScheduleTests.cs`) and in `tests/Salon.Engine.Tests` (for example `OwnerNewsTests.cs`) show that the text told of a ready step and of a ready part lists the territory, that the `brief` description says both things, and that a brief naming a path outside the territory is accepted. Existing tests of both still pass.
>
> The step's line, as the user approved it: **The owner is told the territory.** What the owner is told of a ready step (`Owner.ReadyText`) lists the plan's territory, and the description of `brief` says that a brief asks for no change outside it and that such a change is to be passed up. No brief is refused for its paths. Changes `src/Salon.Core/Owner.cs` and `src/Salon.Engine/OwnerNews.cs`. Tests in `Salon.Core.Tests` and `Salon.Engine.Tests`.
>
> This is step SAL-PL-11b of the plan in docs/salon/plans/SAL-PL-11-steps-that-collide.md.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: SAL-PL-11b is built and ticked; I'm writing up the result now.  **What changed** - `Owner.ReadyText` (`src/Salon.Core/Owner.cs`) now takes the plan's territory. For a ready step or part it says: "The plan's territory, outside which its brief asks for no change: `src/**`, `tests/**`." - `OwnerNews.Holds` (`src/Salon.Engine/OwnerNews.cs`) passes in the territory as the plan's state has it when the owner is told. - The description of `brief` in the owner's standing text now says a brief asks for no change outside the territory, though it may name a file there to be read. It says such a change is to be passed up with `pass_up`. - No brief is checked or refused for its paths. - I left the shorter `brief` description in `McpToolServer.cs` unchanged. It doesn't contradict the new text.  **Tests** - I added tests for the territory in the text for a ready step and a ready part, including after an approved change altered it. - I also added tests for what the `brief` description says, and that a brief naming a path outside the territory is accepted. - The build passed. The selected first-tier run (`PlanScheduleTests`, `OwnerNewsTests`, `OwnerRoomTests`, `PlanChangeTests`, `ConversationTests`) passed with no failures. I didn't run the whole suite or the process tier.  **A gap that needs a decision: `pass_up` won't accept this case** The new text follows the approved line, but the owner can't actually do what it says at the moment it is briefing a ready step. `OwnerRoom.PassUp` only accepts something salon has told the owner of that waits as an escalation, such as a stopped task, the branch, the budget or a stranded step. A ready step is none of these, so a `pass_up` about it is refused with "names nothing of … that salon has told you of and that still waits".  The owner can still use `propose_change` to ask the user to widen the territory, but the new sentence doesn't point there. I see two possible follow-ups, both outside this step: - Let `pass_up` accept a ready step. - Reword the `brief` description to send the owner to `propose_change`. | 78647 | d05e87f8 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - src/Salon.Core/Owner.cs, `ToolLine` (Brief): the new sentence "A brief asks for no change outside the plan's territory, which salon lists when it says a step is ready, though it may name a file there to be read." uses "there" right after "territory, which salon lists", so it most naturally means a file inside the territory. The task says the opposite: a brief may name a file *outside* the territory to be read, because the rule is only about changes. This text is the owner's guidance on exactly this point, so the ambiguity defeats its purpose. Say it outright, for example: "A brief asks for no change outside the plan's territory, which salon lists when it says a step is ready. It may name a file outside it to be read. Such a change is to be passed up with `pass_up`." Then "Such a change" also follows the sentence about changes. Update the assertion `"it may name a file there to be read"` in tests/Salon.Core.Tests/PlanScheduleTests.cs to match. - Everything else is correct and complete. `ReadyText` lists the territory for steps and for parts. OwnerNews.Holds passes `Live(step.Plan).Territory`, which reflects approved changes (`Territory = x.Territory ?? Territory` in PlanRun.cs), and a test covers that. Briefs get no path check, and a test shows a brief naming an outside path is accepted. The McpToolServer.cs description was left alone, which the task allows. The plan tick for b matches what was built. An approved plan always has a non-empty territory (PlanLog refuses one with none), so the list is never empty. Build and the first test tier passed according to the check results; I did not run the tests again myself. | 17152 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I made the one fix the review asked for. The `brief` description in `src/Salon.Core/Owner.cs` now reads: "A brief asks for no change outside the plan's territory, which salon lists when it says a step is ready. It may name a file outside it to be read. Such a change is to be passed up with `pass_up`." A file named only for reading can now plainly be outside the territory, and "Such a change" follows on from the rule about changes. I updated the matching assertion in `tests/Salon.Core.Tests/PlanScheduleTests.cs`.  The `PlanScheduleTests` and `OwnerNewsTests` runs passed: 32 tests in `Salon.Core.Tests` and 24 in `Salon.Engine.Tests`, none failing. I did not run `build` on its own or the whole first tier; salon's checks cover those.  Step b is already ticked in the plan's document, so I did not call `plan_step` again. I left the shorter `brief` description in `McpToolServer.cs` unchanged, which the review accepted. I added no package or project references. | 13090 | c96bcec1 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - What the owner is told of a ready step or part lists the plan's territory. `Owner.ReadyText` (src/Salon.Core/Owner.cs) now takes the territory and names each path before the call for `brief`. `OwnerNews.Holds` passes `Live(step.Plan).Territory`, so the list is the territory as it stands, including after an approved change. A new test, `A_ready_part_is_told_with_the_territory_as_an_approved_change_left_it`, covers that case. - The description of `brief` in `Owner.ToolLine` now says three things. A brief asks for no change outside the plan's territory. It may name a file outside the territory to be read. Such a change is passed up with `Core.Escalations.Tool`, which is `pass_up` (the test asserts this). The shorter description in McpToolServer.cs was left alone; it never described what a brief may ask for, so the two still agree. - No check of a brief's paths was added, and OwnerRoom.cs is unchanged. `A_brief_that_names_a_path_outside_the_territory_is_accepted` shows such a brief is recorded. - Territory can never be empty when this text is built: a plan names no territory cannot be approved (PlanLog.cs:189), so the list always has at least one path. - The task stayed out of the files SAL-PL-11c changes. Step b is ticked in the plan's document, and the step is built whole. | 15030 |  |

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 6,561 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 6,561 tests passed

## Tool calls

- implement attempt 1: `build` 1, `test` 1, `plan_step` 1
- implement attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/Owner.cs`
- `src/Salon.Engine/OwnerNews.cs`
- `tests/Salon.Core.Tests/PlanScheduleTests.cs`
- `tests/Salon.Engine.Tests/OwnerNewsTests.cs`
