---
task: 20261224-2318-reviewed
address: SAL-TK-829
workflow: reviewed
steps: SAL-PL-78e
stopped: reviewed
started: 2026-12-24T12:18:16Z
ended: 2026-12-24T13:06:19Z
branch: sal/tk-829
base: 11817e9230bbb40cd5a1e0cc23bce4cabcf29c01
tokens: 699010
by-model: claude-opus-5-6=185951, claude-sonnet-5-6=327108
budget: 0
---

# Task 20261224-2318-reviewed

## Task

> **Goal.** The Desk can propose a named workflow, such as `plan`, and add rights to its steps for that one task. The person sees the added rights in the preview, and approval starts the task with exactly those rights. Today `propose_task` has no way to add one: a named workflow is proposed as its file has it.
>
> An example of the new argument: `rights: { "plan": [ { "name": "search" } ] }`. The list is written as an assembled step writes `rights` (`name`, and for `web-read` either `hosts` or `any`).
>
> ## Where to start
>
> - `src/Salon.Tools.Mcp/McpToolServer.cs`, `ProposeTask`: add the `rights` argument. Optional arguments reach the Desk's tools by their place in an array, and trailing empty ones are cut. Put the new one last, after `after`, so that no present call changes meaning.
> - `src/Salon.Engine/DeskRoom.cs`: the `Desk.ProposeTask when select is [...]` arms in the tools' `CallAsync` (one arm per count of arguments, so a new one is needed), and `Propose`. `ReadNamed` and `BindNamed` beside them read and bind the named workflow. The `stepModels` handling in `Propose` is the pattern for parsing an object argument and refusing a bad one.
> - `src/Salon.Core/Desk.cs`: the record `TaskProposed` (its optional fields show how one is left out of the log when null), and `OfferedRights` and `Assembling`, which build what the Desk is told.
> - `src/Salon.Core/Rights.cs`: `Refusals(Step, SalonConfig)` is the check to use, and `SameGrants` is the comparison made at approval.
> - `src/Salon.Cli/TaskLauncher.cs`, `AsShown`: rereads the workflow file at approval and refuses one whose grants differ from those shown.
> - `src/Salon.Cli/MachineCommands.cs`: three calls of `AsShown`. Two are for the Desk's proposals: `StartHeldAsync` (a proposal that waited, or "start now") and the `Widgets.Approve` case. Both must pass the added rights. The third, in `AnswerSpecialistAsync`, is for a Specialist's proposal, which gets no added rights.
> - `src/Salon.Core/Workflow.cs`, `StepRight`: the shape of one right.
>
> ## Settled
>
> - `TaskProposed` records the added rights in a field of their own, and `Named` holds the copy with those rights applied. The card draws rights from `Named` already (`src/Salon.UI/World/Widgets/ProposalView.razor`, the list "Rights this workflow grants"; `src/Salon.Host/DeskFeed.cs` passes `Named` on). I expect no change to the card.
> - The copy keeps the workflow's `Id`. `src/Salon.Engine/Driver.cs` allots a plan address by `workflow.Id == Plans.Workflow`.
> - `AsShown` adds the recorded rights to the file as it is now, then compares.
> - The built-in `plan` workflow file gets no right, and a Specialist's `propose_plan` is unchanged.
> - An old proposal in a log, without the new field, must read and be approved as today.
>
> ## Easy to get wrong
>
> - `BindNamed` runs `Preflight.Check` but passes on only `UnmappedModel` and `VerifierSharesModel`. It drops `RightNotOffered`, so relying on it accepts an unoffered right. Call `Rights.Refusals` on the copy's steps.
> - `Rights.SameGrants` compares sets. If the file gains, after the preview, the same right that the proposal adds, the step then holds it twice and the sets still match. That file changed since the preview, so it must be refused.
> - A step that got added rights may be gone from the file at approval. That is refused, not skipped.
> - If a step's file already grants a right and the Desk adds it again, `Rights.Refusals` reports "more than once". Keep the file's own rights and append the added ones, so that this check sees both.
> - `rights` given while the configuration or the named workflow could not be read must be refused. Without a configuration `Propose` can otherwise go on, and the rights would be lost silently.
> - Refuse malformed input with a reason: not an object, a step id given twice, a null, a right without a name. A misspelt key in a right, such as `host` for `hosts`, should not be ignored silently.
> - `rights` with assembled `steps` is refused. Assembled steps carry their own.
> - Every refusal comes before the proposal's address is minted, as the comment in `Propose` says.
>
> ## Texts
>
> - `src/Salon.Core/Texts/desk-rights.md` tells the Desk how to give a right with a named workflow, beside how an assembled step is given one.
> - That template reaches the Desk only through `Assembling`, so only where the repository names territories. `tests/Salon.Core.Tests/AssemblyTests.cs` pins this in `A_desk_of_a_repository_with_no_territories_is_told_nothing_of_assembling`. This repository names territories. The step does not ask to change that condition: leave it, and report it as a follow-up.
> - `docs/salon/manual/server.md`, "The Desk": say what the Desk may add, who sees it and what approval does. Leave "Rights" alone, as SAL-PL-78c and SAL-PL-78d write it.
> - For the card's place, see "Where each thing is read and answered" in `docs/salon/styles/layout.md`: a Desk's proposal stays in the Desk's conversation in the command bar.
>
> ## Tests
>
> Copy `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`: its `Save`, `With`, `Web` and `Launcher` helpers cover `AsShown`, and its `MachineCommands` test covers a refused approval. The step names three faults that the tests must catch:
>
> 1. An approved task that starts without a right the preview showed.
> 2. A task that starts with a right the preview did not show. Include the file that gained the same right.
> 3. An unoffered right accepted.
>
> For 1, check the workflow the task was really started with. `Approving_a_proposal_with_a_workflow_assembled_for_it_runs_that_workflow` in `tests/Salon.Host.Tests/DeskTests.cs` shows how: it approves, runs the launched command and reads the task's workflow from `TaskArchive`. Cover the path of a proposal that waited too.
>
> For the refusals at the proposal, `DeskAssembledProposalTests` in `tests/Salon.Engine.Tests/DeskRoomTests.cs` is the pattern: `A_bad_step_choice_creates_no_proposal` calls the tool with positional arguments and asserts that nothing was proposed. Cover an unoffered right, a host off the list, a step that is not an author, an unknown step id, and `rights` with assembled steps. Also assert that a `plan` proposal with an added right keeps the id `plan`.
>
> The configurations these tests use may offer no right, so add a `Rights` section to the test's own copy. `search` gives a step no tool yet (SAL-PL-78c does that). Here it only has to be granted, shown and carried into the task.
>
> ## Limits
>
> Change only paths under `src/**`, `tests/**` and `docs/salon/manual/server.md`. `docs/salon/salon.json` offers no right today, and the person adds that later: do not edit it. In `McpToolServer.cs` change only `propose_task`, since SAL-PL-78c and SAL-PL-78d change other parts of that file.
>
> Done when the build and the tests pass, the three faults above each have a test that fails without the change, and the two texts are written.
>
> The step's line, as the user approved it: **Rights given with a named workflow.** The Desk's `propose_task` takes a `rights` object with a named workflow, from a step's id to rights written as an assembled step writes rights. `DeskRoom` adds the rights to a copy of the named workflow and checks the copy with `Rights.Refusals`, so a right that `salon.json` does not offer, a host off the offered list and a right for a step that is not an author are refused with the reason. A step id that the workflow lacks is refused, and so is `rights` given with assembled steps. `TaskProposed` records the added rights, and the proposal card shows the added rights as the card shows a named workflow's own rights today, in the Desk's conversation in the command bar, as "Where each thing is read and answered" of `docs/salon/styles/layout.md` has it. `TaskLauncher.AsShown` reads the workflow file again, adds the recorded rights and then compares, so a file changed since the preview still needs a new proposal. The copy keeps the workflow's name, so `Driver` still gives a task proposed as `plan` a plan address. The template `src/Salon.Core/Texts/desk-rights.md` tells the Desk how to give a right with a named workflow, and "The Desk" in `docs/salon/manual/server.md` tells a reader. Tests copy `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs` and catch an approved task that starts without a right the preview showed, a task that starts with a right the preview did not show, and an unoffered right accepted.
>
> This is step SAL-PL-78e of the plan in docs/salon/plans/SAL-PL-78-web-search-for-steps.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: The Desk can now add rights to a named workflow's steps when it proposes one, for that task only. This builds all of `SAL-PL-78e`, and I ticked it in the plan.  **How it works** - `propose_task` takes a new `rights` argument, such as `{ "plan": [ { "name": "search" } ] }`. - The proposal shows a copy of the workflow with the added rights, and the copy keeps the workflow's id. - Approval rereads the workflow file and adds those rights to it. It refuses if the file's rights changed, a named step is gone, or a step already grants an added right. - At proposal, it refuses rights the repository doesn't offer, malformed input, and `rights` sent with assembled `steps`. - The Desk's rights text and "The Desk" section of the server manual describe this.  **Files changed outside the plan's list** - `src/Salon.Core/Rights.cs`: one shared method that adds the rights, used both at proposal and at approval. - `src/Salon.Core/SalonJson.cs`: strict parsing of the argument, so a misspelt key like `host` is refused rather than ignored. - `tests/Salon.Engine.Tests/DeskRoomTests.cs`: tests for the refusals at proposal.  **Checks** - The build passes, and the last run of the test classes I selected passed (93 tests, all tiers). I did not run the whole suite. - I broke the new checks on purpose, and tests for each of your three faults failed. The code is restored. - The test that approves a proposal and checks the started task runs the stand-in, so it is marked `process`. The `check` step skips it.  **Left open** - **Repositories without territories:** the Desk's rights text is only sent where a repository names territories. Elsewhere the Desk learns of `rights` from the tool's own description, and isn't told which rights are offered. I reported this as a follow-up. - **Proposal card:** I didn't look at it on screen. I left it unchanged, since it draws rights from the copy. - **Using it here:** `docs/salon/salon.json` offers no rights yet, so this repository can't grant one until you add it. | 234496 | 98d3a6de |
| check | 1 | driver | failed: check failed: test: 1 test failed: `Salon.Engine.Tests.DeskProposalTests.A_proposal_that_is_not…` | 0 |  |
| implement | 2 | claude-sonnet-5-6 (high) | passed: The Desk can now add rights to a named workflow's steps when it proposes one, for that task only. This builds all of `SAL-PL-78e`, and it is ticked in the plan.  **How it works** - `propose_task` takes a new last argument, `rights`, such as `{ "plan": [ { "name": "search" } ] }`. - The proposal shows a copy of the workflow with the added rights. The copy keeps the workflow's id, and `TaskProposed.AddedRights` records what was added. - Approval rereads the workflow file and adds those rights to it. It refuses if the file's rights changed, a named step is gone, or a step now grants an added right itself. - A proposal is refused for rights the repository doesn't offer, a right on a step that isn't an author, an unknown step, malformed input, or `rights` sent with assembled `steps`. - The Desk's rights text and "The Desk" section of the server manual describe this.  **Fixed after the failed check:** one test row meant to send too many arguments to `propose_task` sent twelve, which is now a valid count. It now sends thirteen.  **Files changed outside the plan's list** - `src/Salon.Core/Rights.cs`: one method that adds the rights, used both at proposal and at approval. - `src/Salon.Core/SalonJson.cs`: strict parsing of the argument, so a misspelt key like `host` is refused rather than ignored. - `tests/Salon.Engine.Tests/DeskRoomTests.cs`: tests for the refusals at proposal, and the row above.  **Checks** - The build passes. The test classes I selected passed in all tiers (141 tests). I did not rerun the whole suite; in the check's run, the fixed row was the only failure. - In the first attempt I broke the new checks on purpose, and tests for each of your three faults failed. The code was restored. - The test that approves a proposal and checks the started task is marked `process`, because it runs the stand-in. The `check` step skips it.  **Left open** - **Repositories without territories:** the Desk's rights text is only sent where a repository names territories. Elsewhere the Desk learns of `rights` from the tool's description alone, and isn't told which rights are offered. I reported this as a follow-up. - **Proposal card:** I didn't look at it on screen. It is unchanged, since it draws rights from the copy. - **Using it here:** `docs/salon/salon.json` offers no rights yet, so the Desk can't add one in this repository until you add it there. | 55152 | 3346ca77 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | failed: - to fix: The change breaks a ServerTests test of propose_task   `The_desks_tools_are_listed_with_their_parameters` in tests/Salon.Tools.Mcp.Tests/ServerTests.cs:317 lists the parameters of `propose_task` exactly. It fails now because `rights` is served and is not in the list. I ran the class with everyTier: 30 passed, 1 failed (expected "rewrites", "stepModels"; actual "rewrites", "rights", "stepModels"). The class is Tier=process, so the `check` step does not run it. Add "rights" between "rewrites" and "stepModels", then run ServerTests with everyTier true. - to fix: No test sends `rights` through the MCP tool   Every new test calls `CallAsync` with a positional array, so the change in McpToolServer.ProposeTask that puts `rights` last, after `after`, is not tested. If it were dropped or put in another place, the Desk's rights would be lost or read as another argument, and all the new tests would still pass. `A_proposal_passes_on_a_workflows_name_or_the_steps_and_loops_as_one_document` in tests/Salon.Tools.Mcp.Tests/ServerTests.cs already does this for `stepModels`, `builds`, `rewrites` and `reshapes`. Add a call there with workflow `plan` and rights {"plan":[{"name":"search"}]}, and assert that the JSON arrives as the twelfth argument, with the empty ones before it kept. That test already starts the server, so no new process test is needed. - follow-up: Desk without territories is not told the offered rights   desk-rights.md reaches the Desk only through `Assembling`, so only where the repository names territories. Elsewhere the Desk learns of `rights` from the description of `propose_task` alone, and is not told which rights and hosts are offered. The task said to leave this condition and report it. | 244614 |  |
| implement | 3 | claude-sonnet-5-6 (high) | passed: The Desk can now add rights to a named workflow's steps when it proposes one, for that task only. This builds all of `SAL-PL-78e`, and it is ticked in the plan.  **How it works** - `propose_task` takes a new last argument, `rights`, such as `{ "plan": [ { "name": "search" } ] }`. - The proposal shows a copy of the workflow with the added rights. The copy keeps the workflow's id, and `TaskProposed.AddedRights` records what was added. - Approval rereads the workflow file and adds those rights to it. It refuses if the file's rights changed, a named step is gone, or a step now grants an added right itself. - A proposal is refused for rights the repository doesn't offer, a right on a step that isn't an author, an unknown step, malformed input, or `rights` sent with assembled `steps`. - The Desk's rights text and "The Desk" section of the server manual describe this.  **Fixed after the review** - The test that lists `propose_task`'s parameters now includes `rights`. - A test now sends `rights` through the MCP tool and checks that it arrives as the twelfth argument, with the empty ones before it kept.  **Files changed outside the plan's list** - `src/Salon.Core/Rights.cs`: one method that adds the rights, used both at proposal and at approval. - `src/Salon.Core/SalonJson.cs`: strict parsing of the argument, so a misspelt key like `host` is refused rather than ignored. - `tests/Salon.Engine.Tests/DeskRoomTests.cs`: tests for the refusals at proposal. - `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`: the two review fixes.  **Checks** - The build passes. - The test classes I selected, including `ServerTests`, passed in all tiers (168 tests). I did not run the whole suite. - In the first attempt I broke the new checks on purpose, and tests for each of the task's three faults failed. The code was restored. - The `check` step skips `process` tests. These include `ServerTests` and the test that approves a proposal and checks the started task, so run them by hand to repeat those checks.  **Left open** - **Repositories without territories:** the Desk's rights text is only sent where a repository names territories. Elsewhere the Desk learns of `rights` from the tool's description alone, and isn't told which rights are offered. I left the condition as the task asked and reported it as a follow-up. - **Proposal card:** I didn't look at it on screen. It is unchanged, since it draws rights from the copy. - **Using it here:** `docs/salon/salon.json` offers no rights yet, so the Desk can't add one in this repository until you add it there. | 37460 | 78e9c11b |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-6 (high) | passed: - follow-up: Desk without territories is not told the offered rights   desk-rights.md reaches the Desk only through `Assembling`, so only where the repository names territories. Elsewhere the Desk learns of `rights` from the description of `propose_task` alone and is not told which rights and hosts are offered; it finds out only from a refusal. `A_desk_of_a_repository_with_no_territories_is_told_nothing_of_assembling` in tests/Salon.Core.Tests/AssemblyTests.cs pins this. The task said to leave the condition and report it. | 127288 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3553F84D2A70BF19`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 1: 1 test failed: `Salon.Engine.Tests.DeskProposalTests.A_proposal_that_is_not…`. It was run twice: Salon.Engine.Tests.DeskProposalTests.A_proposal_that_is_not_in_order_is_refused_and_nothing_is_appended_but_the_call alone did not pass when run again.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,334 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 10,334 tests passed

## Tool calls

- implement attempt 1: `read_file` 30, `search_files` 31, `build` 3, `test` 5, `plan_step` 1, 4 refused
- implement attempt 2: `search_files` 7, `read_file` 4, `build` 1, `test` 1, 1 refused
- review attempt 1: `read_file` 9, `search_files` 15, `test` 3, 1 refused
- implement attempt 3: `search_files` 4, `read_file` 2, `build` 1, `test` 1
- review attempt 2: `read_file` 9, `test` 2, `search_files` 4

## Session compressions

- implement attempt 1: 1

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Budget

- stopped at twice its step's estimate: 534262 of 390030 weighted tokens

## What the human did

- raised the budget by 390000 weighted tokens

## Friction

- refused: implement attempt 1: `search_files` refused 4 times: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 2: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- stopped: stopped at twice its step's estimate
- waited: the budget stop stood 10 min until it was acted on
- waited: 6 min in all to start or for the machine's resources
- review finding: review attempt 2: passed with findings: "- follow-up: Desk without territories is not told the offered rights   desk-rights.md reaches the Desk only through `Assembling`, so only where the repository names territories. Elsewhere the Desk learns of `rights` from the description of `propose_task` alone and is not told which rights and hosts are offered; it finds out only from a refusal. `A_desk_of_a_repository_with_no_territories_is_told_nothing_of_assembling` in tests/Salon.Core.Tests/AssemblyTests.cs pins this. The task said to leave the condition and report it."

## Files reported changed

- `docs/salon/manual/server.md`
- `src/Salon.Cli/MachineCommands.cs`
- `src/Salon.Cli/TaskLauncher.cs`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Rights.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/Texts/desk-rights.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/DeskRoomTests.cs`
- `tests/Salon.Host.Tests/ProposalApprovalRightsTests.cs`
- `tests/Salon.Tools.Mcp.Tests/ServerTests.cs`
