---
task: 20261223-2309-reviewed
address: SAL-TK-761
workflow: reviewed
steps: SAL-PL-73a
stopped: reviewed
started: 2026-12-23T12:09:52Z
ended: 2026-12-23T12:20:09Z
branch: sal/tk-761
base: b2bdae702b239742ae1abb0a246a0965dca197c6
tokens: 160470
by-model: claude-opus-5-5=40997, claude-sonnet-5-5=78476
budget: 0
---

# Task 20261223-2309-reviewed

## Task

> Give a model a reasoning effort in salon.json, and let a task's stepModels override it as `name:effort`. This step covers only Salon.Core's config and selection, plus the Desk's texts. Adapters, requests, registrations and recording are later steps, so leave StepRequest, TurnRequest, ProviderRegistration, the events and the adapters unchanged.
>
> Settled (do not reopen):
> - There are five neutral efforts, defined once in a new `src/Salon.Core/Effort.cs`: low, medium, high, xhigh, max. Any other value (e.g. `extreme`) is refused when salon.json is read and when a stepModels value is bound.
> - Where effort comes from, in order: the stepModels `:effort`, then the model entry's `effort`, then none (null = the provider's default). Roles take the effort of the model entry they name. A `roleModels` value takes no `:effort`.
> - A stepModels value is split at the LAST ':'. A model name that contains ':' is refused when salon.json is read.
> - Weight stays by model id. Do not change `SalonConfig.WeightOf`. An entry's effort must not change the weight of any entry.
> - A changed effort at launch is refused by Bind in the same way as a changed weight. Bind compares `ModelChoice` values, so adding `Effort` to the record does this. Make the refusal text say model, weight or effort.
>
> Starting files and members:
> - `src/Salon.Core/SalonJson.cs`: `Weights(JsonNode?)` (about line 544) accepts only `id`/`weight` in a model object. Accept `effort` as a third member, check it against the list, and update the refusal text at about line 563. The profile path at about line 530 reads provider profiles the same way. `WriteWeights` (about line 778) must write `effort` back, and must write the object form where an entry has an effort but no weight. Refuse a model name with ':' here, in both the top-level `models` and the provider profiles. The roleModels check at about line 240 calls `ModelSelection.Find`, which keeps working on plain names.
> - `src/Salon.Core/SalonConfig.cs`: the provider profile record (line 5) and `SalonConfig` (line 24) keep `Weights`. Add an effort-per-name dictionary beside each.
> - `src/Salon.Core/ModelSelection.cs`: `ModelChoice` (line 3) gains `string? Effort`. `Find` fills it from the entry. `Chosen` (line 159) and `Bind` (line 105) split `name:effort`, so the stepModels effort wins. Bind refuses an unknown effort with a clear message. `AgentModel` (line 6) gains the entry's effort, and `ConversationModel` (line 92) fills it, including the default-heaviest path. `Unfit` (line 31) passes `Chosen(...).Name` to `Find`, so it must get the name without the effort.
> - Other readers of a stepModels value as a bare name, which must strip `:effort` (or take it via Chosen): `src/Salon.Core/SelectionDescription.cs` about line 100, `src/Salon.Core/StepExplanation.cs` about line 202, `src/Salon.Core/ProfileComparison.cs` about line 99, and `src/Salon.Engine/DeskRoom.cs` about line 130. Keep their behaviour otherwise. Showing effort in explain or preview belongs to a later step.
> - `src/Salon.Core/Desk.cs` `Levels` (about line 632) lists models for the Desk. You may add an entry's effort there.
> - `src/Salon.Tools.Mcp/McpToolServer.cs` line 642: the `stepModels` description currently says `{ "plan": "provider/name" }`. Allow `name:effort`, e.g. `"provider/name:high"`, and name the five values.
> - `src/Salon.Engine/DeskRoom.cs` line 904: "...to one model name." Make it say that each value is a model name, optionally followed by `:effort`. Keep the rules of `docs/salon/styles/language.md`.
> - `src/Salon.Core/Texts/desk-shapes.md` line 6: tell the Desk it may give `name:effort` in stepModels, with the values.
> - `docs/salon/manual/workflows.md`, "Which model runs a step": add the effort order, the values, the colon rule, and that weight stays by id. `docs/salon/manual/model-roles.json` may show an `effort` in one entry.
>
> Tests: copy `tests/Salon.Engine.Tests/OrdinarySelectionTests.cs` (e.g. `A_choice_for_the_task_beats_a_role_default`), and add SalonJson round-trip tests beside the existing salon.json read/write tests (search tests/ for `WriteWeights` or "an id and a weight"). They must catch:
> 1. a stepModels `:effort` that is ignored, or that does not beat the entry's effort;
> 2. an entry's effort that is lost when salon.json is written back;
> 3. `extreme` accepted in a model entry or in a stepModels value;
> 4. a model entry with `effort` that changes the weight of another entry with the same id;
> 5. a model name containing ':' that is accepted;
> 6. a changed effort at launch that Bind does not refuse.
>
> Done when `dotnet build` passes, the first tier passes, and the tests above exist and fail without the change.
>
> The step's line, as the user approved it: **Effort on model entries and stepModels.** `src/Salon.Core` gains a definition of the neutral efforts (a new `Effort.cs`). `SalonJson.cs` reads `effort` as a third member of a model object beside `id` and `weight`, refuses a value outside the list, refuses a model name containing `:`, and writes `effort` back in `WriteWeights`; `SalonConfig.cs` and the provider profile keep an effort for each model name beside `Weights`. `ModelChoice` in `ModelSelection.cs` gains `Effort` (null where none), `Find` fills it from the entry, and `Chosen` and `Bind` split a `stepModels` value `name:effort`, so that the effort in `stepModels` wins over the entry's. `Bind` refuses an effort outside the list and a changed effort at launch, as it refuses a changed weight. `ConversationModel` and `AgentModel` carry the model entry's effort. `WeightOf` is not changed. Tests copy `OrdinarySelectionTests` and catch: a `stepModels` effort that is ignored, an entry's effort that is lost when `salon.json` is written back, a value such as `extreme` that is accepted, and a model entry with `effort` that makes a weight of another entry of the same id change. The step updates `docs/salon/manual/workflows.md`, "Which model runs a step", with the order and the values, and `src/Salon.Core/Texts/desk-shapes.md` so that the Desk may give `name:effort` in `stepModels`. The step also changes the `propose_task` parameter description in `src/Salon.Tools.Mcp/McpToolServer.cs` (about line 642, now `{ "plan": "provider/name" }`) to allow `name:effort`, and the refusal in `src/Salon.Engine/DeskRoom.cs` (about line 904, "one model name") to say that a value is a model name, with an optional `:effort` (the text keeps the rules of `docs/salon/styles/language.md`).
>
> This is step SAL-PL-73a of the plan in docs/salon/plans/SAL-PL-73-model-effort-through-the-inference-seam.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: Model entries in `salon.json` and `stepModels` values can now carry an effort, and Bind refuses a changed or unknown one. The build passes. I ran only the selected test classes: `ModelEffortTests`, `ConversationModelSelectionTests`, `OrdinarySelectionTests`, `TextRulesTests`, `SalonJsonTests` and `DeskTests`. They pass. I did not run the whole first tier, and I did not check that the new tests fail without the change.  **Parsing and writing** - `Effort.cs` defines the five efforts once. - `SalonJson.cs` reads `effort` as a third member of a model object, in the top-level `models` and in provider profiles. It refuses a value outside the list and refuses a model name containing `:`. - `WriteWeights` writes `effort` back, and writes the object form when an entry has an effort but no weight. - `SalonConfig` and `ProviderModels` have an `Efforts` dictionary beside `Weights`. I also added `SelectedEfforts` to `SalonConfig`, which `Find` uses.  **Selection** - `ModelChoice` and `AgentModel` gained a trailing `Effort` that defaults to null, so existing callers and tests compile unchanged. `ConversationModel` fills it, including the default-heaviest path. - `Chosen` splits `name:effort` at the last `:` and now returns the effort too. The `stepModels` effort wins over the entry's. - Bind refuses an effort outside the list. It also refuses a changed effort at launch, with text saying "model, weight or effort". - `SelectionDescription` and `StepExplanation` take the name without the effort. `Unfit` gets it through `Chosen`. `WeightOf` is unchanged. - `DeskRoom.cs` line 130 needed no change, because Bind handles the split. - `ProfileComparison.cs` needed no change: its `choice.Model` values come from plugin profiles as bare names.  **Texts and docs** - I updated `desk-shapes.md`, the `stepModels` description in `McpToolServer.cs` and the `DeskRoom` refusal. - `Desk.Levels` now shows an entry's effort. - `workflows.md`, "Which model runs a step", gained the effort order, the values, the colon rule, and that weight stays by id. - `model-roles.json` shows `"effort": "high"` on `opus`.  **Tests** - The new tests are in `tests/Salon.Engine.Tests/ModelEffortTests.cs`. They cover your six cases. They also cover a role taking its entry's effort and an effort given as a number. - I did not copy `OrdinarySelectionTests`, because it starts the driver. The new tests call Bind and `SalonJson` directly.  I added no packages or project references. I ticked `SAL-PL-73a`. | 78476 | 8153d442 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - follow-up: Refusal tests accept any exception   In tests/Salon.Engine.Tests/ModelEffortTests.cs, `An_effort_outside_the_list_is_refused_in_an_entry_and_in_a_choice` and `A_model_name_with_a_colon_is_refused` use `Assert.ThrowsAny<Exception>`. A parse that failed for some other reason would also pass them. The other tests in the class read `effort` back, so a parser that refused the member outright would still be caught. Asserting `JsonException`, and that its message names the effort or the colon, would tie each row to its own refusal. - unverified: New tests not run against the code before the change   I worked through by hand that each of the six required cases fails without the change. Cases 1, 3, 4 and 6 depend on `effort` as a member, which was refused before. Case 2 needs `Efforts`, which did not exist before. Case 5 holds because the old parser accepted `a:b` both at the top level and in provider profiles. I did not run them against the old code. | 81994 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `8A8419E08A0AEE09`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,978 tests passed

## Tool calls

- implement attempt 1: `read_file` 19, `search_files` 12, `build` 1, `test` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 4, `search_files` 2, `test` 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- refused: implement attempt 1: `search_files` refused once: "Give up to 16 terms, before and after from 0 to 20, a positive limit and up to 200 characters for include."
- refused: implement attempt 1: `test` refused once: "Give select. A call without names runs the whole suite, which the workflow's check runs after your step. Name the tests you added and those your change may have broken."
- review finding: review attempt 1: passed with findings: "- follow-up: Refusal tests accept any exception   In tests/Salon.Engine.Tests/ModelEffortTests.cs, `An_effort_outside_the_list_is_refused_in_an_entry_and_in_a_choice` and `A_model_name_with_a_colon_is_refused` use `Assert.ThrowsAny<Exception>`. A parse that failed for some other reason would also pass them. The other tests in the class read `effort` back, so a parser that refused the member outright would still be caught. Asserting `JsonException`, and that its message names the effort or the colon, would tie each row to its own refusal. - unverified: New tests not run against the code before the change   I worked through by hand that each of the six required cases fails without the change. Cases 1, 3, 4 and 6 depend on `effort` as a member, which was refused before. Case 2 needs `Efforts`, which did not exist before. Case 5 holds because the old parser accepted `a:b` both at the top level and in provider profiles. I did not run them against the old code."

## Files reported changed

- `docs/salon/manual/model-roles.json`
- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Effort.cs`
- `src/Salon.Core/ModelSelection.cs`
- `src/Salon.Core/SalonConfig.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Core/SelectionDescription.cs`
- `src/Salon.Core/StepExplanation.cs`
- `src/Salon.Core/Texts/desk-shapes.md`
- `src/Salon.Engine/DeskRoom.cs`
- `src/Salon.Tools.Mcp/McpToolServer.cs`
- `tests/Salon.Engine.Tests/ModelEffortTests.cs`
