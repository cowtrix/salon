---
task: 20261224-0120-reviewed
address: SAL-TK-774
workflow: reviewed
steps: SAL-PL-73c
stopped: reviewed
started: 2026-12-23T14:20:20Z
ended: 2026-12-23T14:39:44Z
branch: sal/tk-774
base: d51f19fc54155d58bb816878a8631d1290eec969
tokens: 366850
by-model: claude-opus-5-5=93987, claude-sonnet-5-5=178876
budget: 0
---

# Task 20261224-0120-reviewed

## Task

> Carry the chosen effort into the requests a provider gets. Out of scope here: the adapters' command lines (SAL-PL-73d, 73e), recording on StepStarted and TurnStarted (73f), and the manual (no page changes).
>
> Settled (do not reopen):
> - `ModelChoice.Effort` and `AgentModel.Effort` (`src/Salon.Core/ModelSelection.cs` lines 4 and 10) already hold the effort. A stepModels `name:effort` wins over the model entry's (SAL-PL-73a). Null means the provider's default: put null in the request, never an empty string.
> - Refusal of an effort a provider cannot take already happens before the run (SAL-PL-73b). Do not add a second check.
>
> Starting files and members:
> - `src/Salon.Providers.Abstractions/IAgentProvider.cs`: `StepRequest` (line 48) and `TurnRequest` (line 95) each gain `public string? Effort { get; init; }`, documented as one of the neutral efforts, or null for the provider's default.
> - `src/Salon.Engine/Driver.cs`: the `StepRequest` built at about line 3332 sets `Model = model`. The model comes from `State.Models[step.SelectedModel]` at about line 2934. Fill `Effort` from the step's `Assignment` (a `ModelChoice`). Watch out: `ModelSelection.Bind` (ModelSelection.cs) returns early, leaving `Assignment` null, when there are no stepModels, no roleModels and no assignments. A step that runs on a level whose model entry has an effort must still get that effort. Either make Bind not return early when an entry it would use has an effort, or fall back to that entry's effort (`config.SelectedEfforts`). Add a test for this case.
> - Conversations: `src/Salon.Engine/ConversationHost.cs`, the `TurnRequest` at about line 358, takes `Model = settings.Model` from `ConversationSettings` (line 13). Add an optional effort to `ConversationSettings` and fill the request from it. Today the model reaches the rooms as a string: `src/Salon.Cli/Program.cs` lines 1103 (owner), 1188 (desk) and 1297 (specialist) take `ModelSelection.ConversationModel(config, role)?.Id`, pass it through `src/Salon.Engine/Factories.cs` (about lines 153, 160, 170), and the rooms build the settings at `DeskRoom.cs` line 58, `OwnerRoom.cs` line 45 and `SpecialistRoom.cs` line 103. Carry the `AgentModel`'s effort alongside, by whichever change is smallest. The `ConversationSettings` built in `MachineCommands.cs` and `DeskQuestions.cs` with an empty model can keep a null effort.
> - Evals: `src/Salon.Eval/PreparedProbe.cs`, the `StepRequest` at line 378 (`Model = settings.Model`), and `src/Salon.Eval/ProbeRunner.cs`, the `TurnRequest` at line 163, both read `ProbeSettings`. Give `ProbeSettings` an effort. `src/Salon.Cli/EvalCommand.cs` builds it at about line 292. At line 223 it already resolves `--model` to a `ModelChoice` (an entry carries its effort, a bare id carries none), so pass that choice's effort. For `salon eval tasks` (the `TaskSettings` at about line 272, whose `Models` maps a level to an id), make sure a level whose entry has an effort runs with it. Read how `TaskEvals` runs the task to find where it reaches a request.
> - `src/Salon.Providers.Fake/FakeProvider.cs`: `Turns` (line 118) already keeps each `TurnRequest`. For steps, keep what `RunStepAsync` (line 176) was given, e.g. a public list of the `StepRequest`s or the effort per (step, attempt), so a test can read the effort of each step.
>
> Tests:
> - Simulated repository: copy a test that runs a task end to end on the fake provider. `A_codex_task_started_with_a_claude_model_id_is_refused_and_nothing_is_recorded` in `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs` (line 87) shows the set-up, and `tests/Salon.Engine.Tests/ModelEffortTests.cs` (from SAL-PL-73a) shows entries with effort. A `direct` task with stepModels `{"review": "deep:high"}` must give the fake provider `high` for `review` and null for the other steps.
> - A step on a level whose entry has `effort` and no stepModels must get that effort (the Bind early return above).
> - A Desk turn gets the effort of the model its role names. Copy a turn test that reads `FakeProvider.Turns`: search `tests/Salon.Engine.Tests/DeskRoomTests.cs` or `ConversationHostRunTests.cs` for `.Turns`.
> - An eval on a model entry with an effort runs with it. Copy a test in `tests/Salon.Eval.Tests/ProbeTests.cs` that reads what the fake provider was given. It must fail for an eval that is accepted and runs with no effort.
>
> Done when `dotnet build` passes, the first tier passes, and the tests above exist and fail without the change.
>
> The step's line, as the user approved it: **Effort in StepRequest and TurnRequest.** `StepRequest` and `TurnRequest` in `IAgentProvider.cs` gain `Effort` (null where none). `Driver.cs` (the request built about line 3269) and `ConversationHost.cs` fill it from the step's `ModelChoice` and from `ConversationModel`. `src/Salon.Eval` builds its own requests (`PreparedProbe.cs`, the `StepRequest` about line 378, and `ProbeRunner.cs`, the `TurnRequest` about line 163), so the step fills `Effort` there too from the eval's model entry: an eval on a model entry with an effort runs with that effort, and a test catches an eval that is accepted and runs without it. `FakeProvider` records the effort it was given on its attempt, so a test can read it. A test on the simulated repository catches an effort that reaches the model but not the request: a `direct` task with `stepModels` `{"review": "deep:high"}` gives the fake provider `high` for `review` and nothing for the other steps, and a Desk turn gets the effort of the model its role names. The step updates no manual page.
>
> This is step SAL-PL-73c of the plan in docs/salon/plans/SAL-PL-73-model-effort-through-the-inference-seam.md.
>
> The choices this step waits on, each with the person's answer:
>
> - SAL-PL-74c: Should merge, give-up and other non-continue actions also take up the plan's current territory, as built?
>   Answer: Option a (cowtrix, 2026-12-23): "Keep as built: every action on a task uses the current territory". Leads to: After you narrow a plan's territory, a task merged later is held to the narrower territory, the same as a retry
>
> Your work may need a choice of the plan that you were not given here. Do not guess it: stop, and say which choice is missing.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The chosen effort now reaches `StepRequest` and `TurnRequest` for tasks, Desk, owner and Specialist turns, and evals. The build passes. I ran `EffortInRequestsTests`, `EvalCommandTests`, `ModelEffortTests` and `HardeningTests`, and they pass. I did not run the whole first tier; the workflow's check does. I ticked `SAL-PL-73c`.  - **Requests:** `StepRequest` and `TurnRequest` have `string? Effort`, null for the provider's default. I did not touch `FakeProvider`: its `Requests` and `Turns` already keep each request, so the tests read `Effort` from them. - **Steps:** `Driver.cs` sets `Effort` from the step's `Assignment`, which holds a `stepModels` `name:effort` that beats the entry's. Where `Bind` returned early and left `Assignment` null, it falls back to `config.SelectedEfforts` for the step's level. I did not change `Bind`. - **Conversations:** `ConversationSettings` has an `Effort` property. `DeskRoom`, `OwnerRoom` and `SpecialistRoom` fill it from `ModelSelection.ConversationModel(config, role)?.Effort`. I added no factory or `Program.cs` parameter. A room built with a null config gets null; `Program.cs` always passes a config. - **Evals:** `ProbeSettings` has `Effort`, read by `PreparedProbe` and `ProbeRunner`. `EvalCommand` passes `choices.Single().Effort`. - **Task evals:** `TaskSettings` has an `Efforts` map from level to effort. `TaskEvals.Configured` writes it as `effort` into the fixture's `salon.json`, so the driver's level fallback picks it up. `EvalCommand` builds the map from the chosen entries. - **Tests added:**   - `EffortInRequestsTests`: a `direct` task with `review` set to `deep:high` gives `high` to `review` and null to `implement`. A level with an effort and no `stepModels` gives that effort. A Desk turn gets its role's model effort.   - `EvalCommandTests`: a `--model` that names an entry with an effort runs with it, and a bare id runs with none.  I did not test `salon eval tasks` with an effort. `TaskEvals.Configured` writes the effort and the driver's level fallback reads it, but no test runs them together. I added no packages or project references. | 116738 | 245d4667 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Continued task reads level effort from live salon.json   `Driver.cs:3347` falls back to `config.SelectedEfforts.GetValueOrDefault(step.SelectedModel)` when `Assignment` is null. On a continue or retry, `Work` gets the config that `Driver.cs:1205` reloads from disk with `ConfigLoader.Load(_repo.RootFolder)`. Unlike launch (`Driver.cs:267`), that config is not given `with { Provider = _provider.Name }`. This causes three problems:   1. The model is pinned to `State.Models` (the comment at 1203 says a task finishes on the models it started with), but the effort is read again from today's salon.json. A task launched at `high` can be retried at a different effort, or at none.   2. `SelectedEfforts` is empty when salon.json names no `provider`. A task run with `--provider` therefore loses its level effort on every continue. Where salon.json names another provider than the run's, the effort comes from that other provider's profile.   3. The continue path runs no `Unfit` check (`ConfigLoader.Require` only runs `Preflight`). An effort the run's provider cannot take can reach the request unrefused, getting round the refusal SAL-PL-73b settled.      The task offered the other route: make `ModelSelection.Bind` not return early when an entry it would use has an effort. The effort then sits in `Assignment`, which is recorded with the launched workflow and so pinned and checked. Another fix is to take the fallback from what the task recorded at launch, not from the reloaded config. Add a test that continues a task after salon.json's effort changes (or with no `provider` in salon.json) and catches the effort changing. - unverified: salon eval tasks with an effort is untested   `TaskEvals.Configured` writes `effort` into the fixture's salon.json. `EvalCommand` builds `TaskSettings.Efforts` (`EvalCommand.cs:276`). No test runs a task eval on an entry with an effort and reads the request. The author says so too. I checked by reading only: at launch the driver's level fallback reads the fixture's config, so it should work. - follow-up: Eval results do not record the effort they ran at   `ProbeSettings.Effort` and `TaskSettings.Efforts` reach the requests, but the saved eval result and the baseline record only the model. Runs of the same model at different efforts cannot be told apart in results. SAL-PL-73f covers `StepStarted` and `TurnStarted`, not eval results. | 91778 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The chosen effort now reaches `StepRequest` and `TurnRequest` for tasks, Desk, owner and Specialist turns, and evals. A continued task keeps the effort it started with. The build passes and the first tier passes (all projects, 0 failed). I ticked `SAL-PL-73c` in the last attempt, and it still holds.  **What changed this attempt** - **Fix for the review's finding:** `ModelSelection.Bind` (`ModelSelection.cs`) no longer returns early when the config has any level efforts. Each agent step's `Assignment` therefore records its effort at launch, with the workflow, pinned like the model. - **Effort in the step request:** `Driver.cs` sets `Effort = step.Assignment?.Effort` and no longer reads `config.SelectedEfforts` on the continue path. A retry, resume or continue can no longer change a task's effort. Nor does it depend on `salon.json` naming a `provider`. It also skips the effort check the continue path never ran. The launch path still checks the effort first. - **New test:** `A_task_that_is_continued_keeps_the_effort_it_started_with_whatever_salon_json_says_now` starts a task with the verifier level at `low` and stops it at `review`. It then changes `salon.json` to `high` and resumes. The `review` request still gets `low`. I did not run it against the old code to confirm it fails there.  **What holds overall** - **Requests:** `StepRequest` and `TurnRequest` have `string? Effort`, null for the provider's default. `FakeProvider` needed no change, because its `Requests` and `Turns` already keep each request. - **Steps:** a `stepModels` `name:effort` wins over the entry's. A `direct` task with `review` set to `deep:high` gives `high` to `review` and null to `implement`. - **Conversations:** `ConversationSettings.Effort` is filled by `DeskRoom`, `OwnerRoom` and `SpecialistRoom` from `ConversationModel(config, role)?.Effort`. A room built with a null config gets null. I added no factory or `Program.cs` parameter. - **Evals:** `ProbeSettings.Effort` is read by `PreparedProbe` and `ProbeRunner`. `EvalCommand` fills it from the chosen `--model` entry, and a bare id carries none. `TaskSettings.Efforts` maps a level to its effort, and `TaskEvals.Configured` writes it as `effort` into the fixture's `salon.json`. - **Other tests:** a level with an effort and no `stepModels` gives that effort. A Desk turn gets its role's model effort. In `EvalCommandTests`, a `--model` entry with an effort runs with it and a bare id runs with none.  **Not verified** - **`salon eval tasks` with an effort:** no test runs it. By reading the code, the fixture's config reaches `Bind` at launch. - **Eval results:** the saved eval result and the baseline record only the model, not the effort. That is a follow-up, and `SAL-PL-73f` does not cover it.  I added no packages or project references and changed no manual page. | 62138 | 8412462c |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - unverified: salon eval tasks with an effort is untested   `EvalCommand.cs:276` builds `TaskSettings.Efforts`, and `TaskEvals.Configured` writes `effort` into the fixture's salon.json. Because the fixture now has level efforts, `Bind` no longer returns early, and each step's `Assignment` carries the effort to `Driver.cs:3346`. I checked this by reading the code only. No test runs a task eval on an entry with an effort and reads the request. - follow-up: Eval results do not record the effort they ran at   `ProbeSettings.Effort` and `TaskSettings.Efforts` reach the requests. The saved eval result and the baseline record only the model, so two runs of the same model at different efforts look the same in the results. SAL-PL-73f covers `StepStarted` and `TurnStarted` but not eval results. | 96196 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,067 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 10,068 tests passed

## Tool calls

- implement attempt 1: `read_file` 20, `search_files` 33, `build` 1, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 7, `search_files` 5, 1 refused
- implement attempt 2: `read_file` 3, `search_files` 11, `test` 3
- review attempt 2: `read_file` 5, `search_files` 3, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: review attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- review finding: review attempt 2: passed with findings: "- unverified: salon eval tasks with an effort is untested   `EvalCommand.cs:276` builds `TaskSettings.Efforts`, and `TaskEvals.Configured` writes `effort` into the fixture's salon.json. Because the fixture now has level efforts, `Bind` no longer returns early, and each step's `Assignment` carries the effort to `Driver.cs:3346`. I checked this by reading the code only. No test runs a task eval on an entry with an effort and reads the request. - follow-up: Eval results do not record the effort they ran at   `ProbeSettings.Effort` and `TaskSettings.Efforts` reach the requests. The saved eval result and the baseline record only the model, so two runs of the same model at different efforts look the same in the results. SAL-PL-73f covers `StepStarted` and `TurnStarted` but not eval results."

## Files reported changed

- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Core/ModelSelection.cs`
- `src/Salon.Engine/ConversationHost.cs`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Engine/Driver.cs`
- `src/Salon.Engine/OwnerRoom.cs`
- `src/Salon.Engine/SpecialistRoom.cs`
- `src/Salon.Eval/PreparedProbe.cs`
- `src/Salon.Eval/ProbeRunner.cs`
- `src/Salon.Eval/TaskEvals.cs`
- `src/Salon.Providers.Abstractions/IAgentProvider.cs`
- `tests/Salon.Engine.Tests/EffortInRequestsTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
