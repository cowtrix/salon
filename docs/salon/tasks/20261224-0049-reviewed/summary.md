---
task: 20261224-0049-reviewed
address: SAL-TK-771
workflow: reviewed
steps: SAL-PL-73b
stopped: reviewed
started: 2026-12-23T13:49:23Z
ended: 2026-12-23T14:01:41Z
branch: sal/tk-771
base: 697383ee97887be09f12abd1420f33ba7de16612
tokens: 170975
by-model: claude-opus-5-5=47882, claude-sonnet-5-5=75211
budget: 0
---

# Task 20261224-0049-reviewed

## Task

> A registration declares which neutral efforts its provider takes. A task, eval or turn that would run a model at an effort its provider does not take is refused at the same place that an unfit model id is refused. Nothing is recorded or spent first. Requests, adapters' command lines and recording are later steps: leave StepRequest, TurnRequest, StepStarted, TurnStarted and the adapters' commands unchanged.
>
> Settled (do not reopen):
> - The neutral efforts are already defined in `src/Salon.Core/Effort.cs` (`Effort.All`, `Effort.Listed`, `Effort.Split`) by SAL-PL-73a. `ModelChoice.Effort` and `AgentModel.Effort` (`src/Salon.Core/ModelSelection.cs` lines 4 and 10) already carry the effort of the model entry, or of a stepModels `name:effort`. Null means the provider's default, which every provider takes.
> - The fake provider's registration takes all five. The Claude Code and Codex registrations take none in this step: give them an empty list. SAL-PL-73d and SAL-PL-73e fill in their lists, so do not add values to them here.
> - The refusal message names the provider, the model and the effort, in the manner of `UnfitModel.Message`. It follows `docs/salon/styles/language.md`.
> - A model with no effort is never refused for effort.
>
> Starting files and members:
> - `src/Salon.Providers.Abstractions/ProviderRegistration.cs`: the record (line 27) gains the efforts the provider takes, e.g. `IReadOnlyList<string> Efforts`, documented beside `ClaimedModelPrefixes`. `Registered` (line 38) passes them on.
> - `src/Salon.Core/RegisteredProviders.cs`: `RegisteredProvider` (line 7) carries them as plain data. Add a check beside `ClaimedAgainst` (line 23) that says whether a provider takes an effort. Keep the same stance for a provider that is not registered as `ClaimedAgainst` takes: `own is null` → not refused.
> - `src/Salon.Providers.Fake/FakeRegistration.cs`, `src/Salon.Providers.ClaudeCode/ClaudeCodeRegistration.cs`, `src/Salon.Providers.Codex/CodexRegistration.cs`: give each its list (all five, empty, empty).
> - `src/Salon.Core/ModelSelection.cs`: `Unfit` (line 29), `UnfitForRole` (line 45), `UnfitIds` (line 57), `Fit` (line 60) and `UnfitModel` (line 13). They must also return the effort a provider cannot take. You may extend `UnfitModel` with a nullable effort, or add a sibling record, as long as `UnfitModel.Refusal` (or its replacement) gives one joined message. In `Unfit`, check the effort of each step's chosen `ModelChoice`. Where the run's levels (`run.SelectedModels`) are checked by id, check their entries' efforts too (`SelectedEfforts`). In `UnfitForRole`, check the role's model entry's effort: both the `RoleModels` path and the `ConversationModel` default path.
> - `UnfitIds` takes concrete ids and carries no effort. Give `EvalCommand` model choices to check instead (a new overload taking `ModelChoice`s, or a replacement). `src/Salon.Cli/EvalCommand.cs` lines 203–230: `--model` and the task levels name either a configured entry (resolve it with `ModelSelection.Find`, which carries its effort) or a bare id (no effort). The eval must refuse an effort the provider cannot take, before a provider is made or anything is saved, as it does at line 227 for an unfit id.
> - Callers that already refuse an unfit id and now also refuse an effort through the same call: `src/Salon.Cli/TaskLauncher.cs` line 112 (terminal and page start), `src/Salon.Engine/Driver.cs` about line 288 (SAL-PL-74a has changed `Driver.Open` nearby, so read it as it stands), `src/Salon.Cli/Program.cs` lines 1143 (owner turn) and 1238 (Desk turn), `src/Salon.Engine/SpecialistRoom.cs` line 252 (Specialist turn). If these keep calling the same functions, they may need no edit. Confirm that each refuses before anything is recorded or spent.
>
> Tests to copy:
> - `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`: `A_model_id_is_unfit_for_a_provider_where_only_another_claims_its_prefix` (line 72), `A_codex_task_started_with_a_claude_model_id_is_refused_and_nothing_is_recorded` (line 87), `A_level_that_no_step_names_is_still_checked_against_the_provider_of_the_run` (line 127), and `A_conversation_role_is_unfit_where_its_model_is_claimed_by_another_provider` (line 141).
> - `tests/Salon.Host.Tests/EvalCommandTests.cs`: `An_eval_of_a_model_the_provider_is_unfit_for_is_refused_before_a_provider_is_made_or_anything_saved` (line 117).
>
> The tests must catch:
> 1. a task whose model entry or stepModels sets an effort, on a provider that takes none (codex or claude-code at this point), that starts and records anything;
> 2. an eval naming such an entry that is made or saves anything;
> 3. a Desk, owner or Specialist turn whose role's model has an effort the provider does not take, which is not refused;
> 4. a model with no effort that is refused on a provider that takes none;
> 5. the fake provider refusing any of the five.
>
> Docs: `docs/salon/manual/commands.md`, "Tasks" (the refusal at start); `docs/salon/manual/evals.md` (the eval's refusal); `docs/salon/manual/providers.md`, "What an adapter does" (a registration lists the efforts it takes, and an effort not on the list is refused before the run).
>
> Done when `dotnet build` passes, the first tier passes, and the tests above exist and fail without the change.
>
> The step's line, as the user approved it: **Registrations declare their efforts.** `ProviderRegistration` in `src/Salon.Providers.Abstractions` gains the neutral efforts the provider takes, and `RegisteredProvider` in Core carries them as plain data. `ModelSelection.Unfit`, `UnfitForRole` and `UnfitIds` also return the effort a provider cannot take, and the message names the provider, the model and the effort. Every caller that refuses an unfit model id refuses an unsupported effort in the same place and before anything is recorded or spent: the terminal and page task start (`TaskLauncher.cs`, `Driver.cs`), an eval, and a conversation turn. The fake provider's registration takes every value; the Claude Code and Codex registrations list none until `SAL-PL-73d` and `SAL-PL-73e`, which give each its list. Tests copy the unfit-model-id tests of SAL-PL-59c.3 (search `tests/` for `ClaimedAgainst`) and catch: a task, an eval and a turn on a provider that takes no effort that start and spend, and a model with no effort that is refused. `UnfitIds` takes concrete ids and carries no effort, so the step gives `EvalCommand` the model choice, not the id, to check, and the eval refuses an effort the provider cannot take. The step updates `docs/salon/manual/commands.md`, "Tasks", `docs/salon/manual/evals.md` and `docs/salon/manual/providers.md`, "What an adapter does", for the refusal and the registration.
>
> This is step SAL-PL-73b of the plan in docs/salon/plans/SAL-PL-73-model-effort-through-the-inference-seam.md.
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
| implement | 1 | claude-sonnet-5-5 | passed: Registrations now declare the efforts their provider takes, and an effort the provider can't take is refused wherever an unfit model id is refused. The build passes. I ran `ProviderRegistrationTests`, `EvalCommandTests` and `RegisteredProvidersCopyTests`, and they pass; I left the whole first tier to the check step. I ticked `SAL-PL-73b` in the plan.  - **Registrations:**   - `ProviderRegistration` and `RegisteredProvider` gain an `Efforts` list. The fake provider takes all five efforts, and Claude Code and Codex list none.   - `RegisteredProviders.Takes(provider, effort)` says whether a provider takes an effort. No effort, or a provider that isn't registered, is never refused. - **Refusal:**   - `UnfitModel` has a nullable `ClaimedBy` and a new `Effort`, and its message names the provider, the model and the effort. One record can carry both an unfit id and an unfit effort.   - `Unfit` checks each step's effort from the model entry or from `stepModels` (`name:effort`), and the effort of every level of the run.   - `UnfitForRole` checks the effort on both the `RoleModels` path and the default path. - **Eval:**   - I replaced `UnfitIds` with `UnfitChoices`, which takes model choices. `EvalCommand` resolves `--model` and the task levels to configured entries, or to a bare id with no effort.   - The refusal comes before a provider is made or anything is saved. - **Callers:** `TaskLauncher`, `Driver`, the owner and Desk turns in `Program.cs`, and `SpecialistRoom` still call the same functions, so they needed no edit. - **Tests:**   - New cases cover the first four of your five: a codex task with an effort on its model entry, a codex eval of such an entry, a Desk turn on a role whose model has an effort, and a model with no effort not being refused.   - They also check that the fake takes each of the five efforts.   - I didn't run any of them against the pre-change code to confirm they fail without it.   - I updated the hand-written provider list in `TestProviders` and the copy test to include efforts. - **Docs:** I updated `commands.md`, `evals.md` and `providers.md`.  **Not verified:** no test drives the owner, Desk or Specialist turn callbacks in `Program.cs` and `SpecialistRoom.cs`; `UnfitForRole` itself is tested. I added no packages or project references. | 75211 | 96f48cc9 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: A claimed id can be refused twice at two efforts   `ModelSelection.Fit` now runs `Distinct()` over (provider, id, effort). Before, a level and a step that used the same claimed id merged into one entry. Now they stay apart where their efforts differ, for example a level with no effort and a stepModels `strong:high` on the same `claude-` id under codex. The refusal then repeats the 'claims its prefix' sentence. It is cosmetic: the task is still refused before anything is recorded. Grouping by (provider, id) and collecting the efforts would fix it. - unverified: Turn refusals tested only through UnfitForRole   No test drives the owner and Desk callbacks in `Program.cs` (1143, 1238) or `SpecialistRoom.Refusal` (252) with an effort. They call `UnfitForRole` unchanged, and `A_conversation_role_is_unfit_where_its_model_has_an_effort_the_provider_does_not_take` covers both of its paths. The SAL-PL-59c.3 test that these tests copy stops at the same level. I did not run the tests against the code from before the change. Reading them, the codex task and eval tests would start or save without the change, so they would fail. | 95764 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 10,044 tests passed

## Tool calls

- implement attempt 1: `read_file` 15, `search_files` 8, `build` 3, `test` 2, `report` 1, `plan_step` 1
- review attempt 1: `read_file` 5, `search_files` 2

## Friction

- review finding: review attempt 1: passed with findings: "- follow-up: A claimed id can be refused twice at two efforts   `ModelSelection.Fit` now runs `Distinct()` over (provider, id, effort). Before, a level and a step that used the same claimed id merged into one entry. Now they stay apart where their efforts differ, for example a level with no effort and a stepModels `strong:high` on the same `claude-` id under codex. The refusal then repeats the 'claims its prefix' sentence. It is cosmetic: the task is still refused before anything is recorded. Grouping by (provider, id) and collecting the efforts would fix it. - unverified: Turn refusals tested only through UnfitForRole   No test drives the owner and Desk callbacks in `Program.cs` (1143, 1238) or `SpecialistRoom.Refusal` (252) with an effort. They call `UnfitForRole` unchanged, and `A_conversation_role_is_unfit_where_its_model_has_an_effort_the_provider_does_not_take` covers both of its paths. The SAL-PL-59c.3 test that these tests copy stops at the same level. I did not run the tests against the code from before the change. Reading them, the codex task and eval tests would start or save without the change, so they would fail."

## Files reported changed

- `docs/salon/manual/commands.md`
- `docs/salon/manual/evals.md`
- `docs/salon/manual/providers.md`
- `src/Salon.Cli/EvalCommand.cs`
- `src/Salon.Core/ModelSelection.cs`
- `src/Salon.Core/RegisteredProviders.cs`
- `src/Salon.Providers.Abstractions/ProviderRegistration.cs`
- `src/Salon.Providers.ClaudeCode/ClaudeCodeRegistration.cs`
- `src/Salon.Providers.Codex/CodexRegistration.cs`
- `src/Salon.Providers.Fake/FakeRegistration.cs`
- `tests/Salon.Core.Tests/TestProviders.cs`
- `tests/Salon.Engine.Tests/ProviderRegistrationTests.cs`
- `tests/Salon.Engine.Tests/RegisteredProvidersCopyTests.cs`
- `tests/Salon.Host.Tests/EvalCommandTests.cs`
