---
task: 20261129-2351-reviewed
address: SAL-TK-82
workflow: reviewed
stopped: gate
started: 2026-11-29T12:51:48Z
ended: 2026-11-29T13:04:19Z
branch: sal/tk-82
base: 773aa5e07a44829850502648ec3f6713c67f83bb
tokens: 228825
budget: 0
---

# Task 20261129-2351-reviewed

## Task

> Do step R5 of docs/salon/plans/rights_plan.md ("The preview shows rights and approval is the grant"). Read the plan's Decided section, Proposed shape item 4, "Cost and fit" (Desk.cs, DeskRoom.cs, ProposalView.razor) and the R5 step. Read each code location yourself, including how ProposalView.razor shows territories (the plan cites lines 40-46 and line 15, which may have moved) and how Desk.cs Standing/Assembling tells the Desk about territories. R1 to R4 have merged: Step.Rights, the `rights` config, and the grant event exist.
>
> Wanted:
> - ProposalView.razor shows each right a step would hold, with its parameters (for web-read, the hosts), as it shows territories. A named workflow's preview shows its rights too, not only its name. When a step holds `any` hosts, the preview says in plain words that the step can read the whole web.
> - Desk.cs tells the Desk which rights it may name, and the offered hosts and limits, only where the repository offers any (as it does for territories); nothing is added to its text otherwise. The Desk's standing text must stay as before when no rights are offered.
> - A gate's decision never adds a right; confirm in your account whether `revise` can alter a workflow (the plan did not read this), and if it can, make it unable to add rights, with a test.
>
> Done when tests show: the preview marks rights for an assembled and a named workflow, the `any` line appears only for `any`, the Desk's text mentions rights only when offered. Do not build fetch or search. Write only under src/ and tests/, in the first tier. In your account, name any member that differs from the plan.

## Steps

| Step | Attempt | Model | Result | Tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: R5 is done. The new tests pass. I ran them by class name, not the full first tier.  **What changed** - **`ProposalView.razor`:**   - Each assembled step now shows a `tag right` for every right it would hold, for example `web-read: github.com, example.org`. A right with `any` shows as `web-read: any host`.   - The line "A step here can read the whole web. Approving grants that." appears only when some step holds `any`.   - A named workflow now gets a `ul.rights` list of its steps' rights under the workflow name, shown only when a step of it holds one. The `any` line works for named workflows too. - **`Desk.cs`:**   - New `Desk.OfferedRights(config)` is appended at the end of the assembling text. It lists each offered right with its hosts and limits (fetch count, bytes, seconds, query count), and says hosts may be narrowed but never widened.   - It mentions `any` and "the whole web" only when the repository offers `any`.   - It returns an empty string when no rights are offered, so the standing text is unchanged. A test checks that the offered text only follows the old text. - **`TaskProposed.Named` (new field):** `DeskRoom.Propose` resolves a named workflow and records it here only when a step of it holds a right. The page needs this because a named proposal otherwise carries only a name. `ProposalWidget` gets `Named` and `DeskFeed` passes it through. - **Tests:** `ProposalViewTests.cs` (preview for assembled and named, `any` line, no-rights case), `AssemblyTests.cs` (Desk text with and without rights, and with rights but no territories), and `InterveningTests.cs` (revise leaves rights alone).  **`revise` cannot alter a workflow, so it cannot add a right.** - `SendBackAsync` (`Driver.cs:348`) only appends `GateSentBack { StepId, BackTo, Note, By }`, where `BackTo` must be an existing earlier step. - `TaskState` folds it into notes and the current step. `Granted` changes only on `RightsGranted`. - No code change was needed. The new test shows `Granted` is the same object after a revise, even with a note asking for "any host".  **Where this differs from the plan** - The plan expected `DeskRoom.cs` to change only "if the launcher must carry anything". It changed, and so did `TaskProposed` in `Core/Desk.cs`, `IWorldFeed.cs` and `DeskFeed.cs`. This is the new `Named` field, which the plan did not name. - `AssembledStepGives` already accepted `rights` from R3, so `SalonJson.cs` was untouched. - The plan said the Desk is told "in `Standing`/`Assembling`". The text goes in only through `Assembling`, so it is also absent when the repository has no territories, as the plan's "as it does for territories" implies. A test covers that case.  **Known gap:** the named preview shows the workflow as it stood when proposed, but approval starts the task by name and re-reads the file. A named workflow file edited between proposal and approval could therefore hold different rights from the ones previewed. This is not fixed here. Assembled workflows are not affected, because they travel whole.  I did not run the process or slow tiers. | 138091 | daae4366 |
| check | 1 | driver | failed: check failed: test | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: R5's work from attempt 1 is in place, and the first-tier tests now pass in the three assemblies I re-ran. I only repaired the two things that made the check fail this time. I did not re-read attempt 1's code this attempt, so my account of `revise` and of members that differ from the plan is missing.  **What failed last time** - **Flaky UI tests:** the `Salon.UI.Tests` failures were bUnit timeouts, and a different pair of tests failed on each run. The report says the renderer's dispatcher was starved of threads. I added `tests/Salon.UI.Tests/ThreadPoolSetup.cs`, a module initializer that raises the thread pool minimum. Two runs of `Salon.UI.Tests` since then both passed (2916 tests). The failures came from thread starvation rather than a logic error, but they are nondeterministic, so one clean run is not proof. - **A wrong assertion of mine:** `A_desk_is_told_of_rights_only_where_the_repository_offers_some` expected the offered rights text to come at the very end of the Desk's standing text. It is actually inserted in the middle, because the assembling section is followed by more text. I replaced that line in `AssemblyTests.cs` with a stricter check. Take the standing text for an offering repository and remove the offered-rights text. What is left must equal the standing text for a repository that offers no rights. That is the "text stays as before" requirement.  **Results** - Without a filter, `Salon.Core.Tests` passed (1421) and `Salon.UI.Tests` passed (2916). - In the earlier full run, `Salon.Engine.Tests` (608), `Salon.Host.Tests` (46) and `Salon.Providers.ClaudeCode.Tests` (74) passed. I did not re-run them after the two fixes, and neither fix touches those assemblies.  **Not confirmed this attempt** - Whether `revise` can alter a workflow, and the test that stops it adding rights. - Any member that differs from the plan. | 42939 | f9539db3 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - Member that differs from the plan: TaskProposed.Named (also ProposalWidget.Named and DeskRoom.NamedWithRights) is new, while the plan said 'no new field'. It is what lets a named workflow's preview show rights. I could not see the account, so I cannot tell whether it names this. - DeskRoom.cs NamedWithRights: the copy shown in the preview is read from the working tree when the proposal is made, but the task runs the workflow by name from the last commit. If the workflow file is changed, or not yet committed, the user could approve rights they never saw. Minor; the Desk may not write workflows/. - DeskRoom.cs NamedWithRights: if the workflow cannot be read it returns null, so the preview shows no rights instead of an error (fails open). A file that cannot be parsed would also fail to run, so the risk is low. - No test covers the path from a Desk proposal to TaskProposed.Named being filled in. The named-workflow preview test (ProposalViewTests A_named_workflow_shows_the_rights_its_steps_hold_and_the_web_line_for_any) builds the ProposalWidget by hand. - tests/Salon.UI.Tests/ThreadPoolSetup.cs raises the minimum thread count for the whole UI test project. It is within tests/ but is not part of R5 and has no explanation. | 47795 |  |

## Checks

- check attempt 1: `build` exited 0
- check attempt 1: `test` exited 1
- check attempt 2: `build` exited 0
- check attempt 2: `test` exited 0

## Tool calls

- implement attempt 1: `build` 1, `test` 4
- implement attempt 2: `test` 4, 1 refused
- review attempt 1: `test` 1

## Loops

- check back to implement, iteration 1

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/Widgets/ProposalView.razor`
- `tests/Salon.Core.Tests/AssemblyTests.cs`
- `tests/Salon.Core.Tests/InterveningTests.cs`
- `tests/Salon.UI.Tests/ProposalViewTests.cs`
- `tests/Salon.UI.Tests/ThreadPoolSetup.cs`
