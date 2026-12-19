---
task: 20261219-1729-reviewed
address: SAL-TK-621
workflow: reviewed
steps: SAL-PL-55a
stopped: reviewed
started: 2026-12-19T06:29:24Z
ended: 2026-12-19T06:37:34Z
branch: sal/tk-621
base: 7b14ab1e42fffe9135ca4ea8644acdb351a6d7e8
tokens: 268933
by-model: claude-opus-5-5=66945, claude-sonnet-5-5=135043
budget: 0
---

# Task 20261219-1729-reviewed

## Task

> Read the plan first: `docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md`, sections "What a trial means", "Where to compare" and "Verification". Then read "What a profile must explain" in `docs/salon/plugin-design.md`, which holds the findings of SAL-PL-54.
>
> ## Wanted
>
> A description of what ordinary selection gives for one workflow and one configuration, without starting a task. Later steps will put a proposed workflow beside it. This step builds the ordinary side and the Core values to compare. It adds no command, reads no trial document, and has no profile, plugin or override in it.
>
> **In `Salon.Core`**: plain values and a pure function that forms them from a workflow, the configuration and the validation result. They hold:
> - The workflow's source as the caller gives it (built-in name, or file path), its id, and whether it is assembled. Keep source and id apart: a file may declare a built-in's id.
> - The steps in workflow order, with what a comparison needs: kind, what a review judges, inputs, write scope, checks, rights, gate destination; and the loops.
> - For each agent step: the configured name, effective provider, concrete model id, weight, and where the choice came from (the workflow's `StepModels`, the repository's role default, or the step's own model, including a built-in's fallback).
> - The outcome: valid, or refused with the error kind, message and violations.
>
> Two descriptions must be comparable by value. Records holding lists compare those by reference, so deal with that deliberately.
>
> **In `Salon.Engine`**: the function that obtains the ordinary side from a parsed workflow, its source and a `SalonConfig` already read. It calls `ModelSelection.Bind` (not with `preview: true`) and then `ConfigLoader.RequireAtStart` with no territory and no delegation. It does not call the driver, contact a provider, run a check or write anything. Do not copy the rules of either function.
>
> ## What the code does now
>
> - `Driver.StartAsync` (`src/Salon.Engine/Driver.cs`, about 262-288) loads the configuration with `Provider` set to its provider's name, binds, turns a bind refusal into `SalonSetupException(SetupError.UnmappedModel, refusal)`, then calls `RequireAtStart`. `SalonConfig.SelectedModels` depends on `Provider`.
> - `ModelSelection.Bind` (`src/Salon.Core/ModelSelection.cs`) returns the workflow untouched when there are no `StepModels`, role defaults, assignments or provider-qualified names. `Step.Assignment` is then null although the step has an effective model. Such a step runs on `config.Provider` with the id that `ModelSelection.Ids(workflow, config)` gives for `Step.SelectedModel`; its weight is `config.WeightOf(id)`.
> - Precedence in `Bind`: `StepModels`, then the role default, then `Step.Model`. The role default applies only where the step has a `Library` and either `ModelFallback` is set or its `Model` is empty. Only `Templates.Load` sets `ModelFallback` for built-ins, so a repository file's explicit model beats the role default. If origin needs this precedence, share it with `Bind` rather than writing it twice, and leave `Bind`'s behaviour and messages unchanged.
> - An unmapped name is refused in two places: by `Bind` when it came from `StepModels` or a role default, and by `Preflight.Check` (`src/Salon.Core/SalonConfig.cs`) when it is the step's own model. Both reach the caller as `SetupError.UnmappedModel`, with different messages.
> - `Bind` also refuses an assignment that no longer matches the configuration. `Assembly.Build` returns a workflow with assignments where `Bind` made them. Keep them all intact on this side.
> - `Templates.Resolve` (`src/Salon.Engine/Setup.cs`) tells a built-in name from a path. `LoadWorkflow` in `src/Salon.Cli/Program.cs` shows how the CLI uses it.
>
> `StepExplanation` in Core explains a saved task from its records. Reuse its vocabulary where it fits, but do not invent a task, log or attempt to call it.
>
> ## Tests
>
> First tier: simulated source control, no git, process or live agent. The expected side must come from the real driver, never from calling the new function twice. Use `SimulatedTestRepo`, `DriverWithChecks` and `FakeProvider.Requests`. `HardeningTests` (from line 61), `AssembledStartTests` and `StepToolAccountTests` show the pattern. The driver uses the provider name `fake`, so give the description the same configuration with `Provider = "fake"`.
>
> Successful selection: each agent step's described model id equals the model in the driver's captured request, and its provider agrees too. Cover:
> - a built-in by name;
> - a repository workflow by path, including one that declares a built-in's id;
> - an assembly made by `Assembly.Build`, started as the driver would start it;
> - a role default replacing a built-in's own choice;
> - an explicit step choice in `StepModels` beating a role default;
> - a workflow that `Bind` returns with no assignments.
>
> Refusals: the described kind, message and violations equal those of the `SalonSetupException` the driver throws for the same input. Cover an unmapped model by both routes above, a reviewer sharing its author's model, an assembly that breaks `Assembly.Hold`, and a stale assignment.
>
> Also show that the workflow passed in is unchanged afterwards and that describing it creates no task folder or branch.
>
> ## Done when
>
> Those tests pass with the repository's build and checks, existing selection behaves as before, and nothing in the new path refers to a profile, plugin or trial. The manual and design are written in a later step. If the code contradicts this brief, follow the code and say so in your report.
>
> The step's line, as the user approved it: **Describe ordinary selection.** Read the landed explanation and trace a built-in, a repository workflow and a Desk assembly. Form a comparison in Core from ordinary workflow values, model choices, origins and validation results. In Engine obtain the ordinary side through today's binding and start checks. Compare successful choices with requests captured from the real driver and refusals with its setup failures. Cover a role default, an explicit step choice and an unmapped model. Keep this path independent of trial resolution.
>
> This is step SAL-PL-55a of the plan in docs/salon/plans/SAL-PL-55-resolve-profiles-in-preview.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I built `SAL-PL-55a`: salon can now describe what ordinary selection gives for a workflow and configuration without starting a task. The build passes and the 13 new tests pass. The neighbouring tests I selected also passed in an earlier run, in which the only two failures were mistakes in my new tests, since fixed.  **What changed** - **Core** (`src/Salon.Core/SelectionDescription.cs`): the description holds the source, id, assembled flag, steps, loops and any refusal. Each agent step has its model name, where it was chosen, and its provider, id and weight. Lists use a small `ValueList<T>`, so two descriptions compare by value. - **Engine** (`src/Salon.Engine/OrdinarySelection.cs`): `OrdinarySelection.Describe` runs the same binding and start checks a task start does. - **Shared rules:** `ModelSelection.Bind` and the description now use one function for which model name wins. `Driver.StartAsync` and the description share a new `ConfigLoader.Bind` for turning a binding refusal into an error. Behaviour and messages are unchanged. - **Tests** (`OrdinarySelectionTests`): these compare against the real driver's requests and errors, including a second provider. To do that I made `PlanWorkflowTests.SecondProvider` internal.  **Things the next steps should know** - **Error kind:** it is stored as the name of the `SetupError` (a string), because that enum lives in Engine and Core can't reference it. - **Refused selections:** each step shows the model today's configuration gives. For a stale assignment, that is not the old assigned model. Where a name isn't mapped, the provider, id and weight are empty. - **Provider availability:** the driver also refuses a start when a step's provider isn't registered. The description doesn't, as the plan puts live provider availability outside the answer. - **Assemblies:** assignments record a provider. An assembly built under one provider and described or started under another is refused as stale, so preview must load the configuration with the provider the task would use.  I did not run the full suite or the process tests; salon's checks run the first tier next. The manual and design are left for `SAL-PL-55f`. `SAL-PL-55a` is ticked in the plan. | 135043 | 4776cb87 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Preview must set the provider as a task start would   OrdinarySelection.Describe takes SalonConfig.Provider as given, while Driver.StartAsync overwrites it with its provider's name, and Program.cs does the same at line 927 before it binds. SalonConfig.SelectedModels and the provider kept in an assembly's assignments both depend on it. If SAL-PL-55e passes a configuration straight from ConfigLoader.Load, it describes the default provider, and an assembly made for another provider is refused as stale. SAL-PL-55e should set the provider as `salon task` does and say which one it used. | 133890 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `6BC0426A1CE66984`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,139 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 21, `list_files` 2, `build` 1, `test` 2, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 8, `search_files` 6, `test` 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 1: passed with findings: "- follow-up: Preview must set the provider as a task start would   OrdinarySelection.Describe takes SalonConfig.Provider as given, while Driver.StartAsync overwrites it with its provider's name, and Program.cs does the same at line 927 before it binds. SalonConfig.SelectedModels and the provider kept in an assembly's assignments both depend on it. If SAL-PL-55e passes a configuration straight from ConfigLoader.Load, it describes the default provider, and an assembly made for another provider is refused as stale. SAL-PL-55e should set the provider as `salon task` does and say which one it used."

## Files reported changed

- `src/Salon.Core/ModelSelection.cs`
- `src/Salon.Core/SelectionDescription.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OrdinarySelection.cs`
- `src/Salon.Engine/Setup.cs`
- `tests/Salon.Engine.Tests/OrdinarySelectionTests.cs`
- `tests/Salon.Engine.Tests/PlanWorkflowTests.cs`
