---
task: 20261218-1515-reviewed
address: SAL-TK-543
workflow: reviewed
stopped: gate
started: 2026-12-18T04:15:21Z
ended: 2026-12-18T04:38:34Z
branch: sal/tk-543
base: 71f80cd6918c0d72729d378b0c74f945f845418f
tokens: 354167
by-model: claude-opus-5-5=58336, claude-sonnet-5-5=237495
budget: 0
---

# Task 20261218-1515-reviewed

## Task

> The agents that orchestrate run on a strong model, and a Specialist's model can be set
>
> The Desk, plan owners and Specialists hold the whole picture, so they should run on a strong model,
> never the cheapest by accident. Today a Specialist cannot be given a model at all, and an unset
> role falls back to whichever model happens to be listed first. Design note: docs/salon/design.md,
> "Observed: a Specialist ran on the cheapest model by default". The person, 2026-12-18:
> "Orchestration is a complex task and requires deep understanding of the whole picture - Desks and
> Specialists should be probably on the higher end models, not the cheapest."
>
> What happens now:
> - `ModelSelection.ConversationModel` (src/Salon.Core/ModelSelection.cs) takes the role from
>   `roleModels`, else a model named after the role, else one named `strong`, else the first model
>   listed. Nova names its models haiku, sonnet and opus, so its Specialist ran on Haiku.
> - `SalonJson` refuses a `roleModels` entry for `specialist`: only `desk`, `owner` and library
>   step roles are allowed.
> - manual/workflows.md and manual/model-roles.json tell a repository to set `desk` and `owner`,
>   and say nothing of Specialists.
>
> What to change:
> 1. `roleModels` accepts `specialist`, with the same rule as `desk` and `owner` (a model of the
>    default provider, which must support conversations). Every Specialist of the repository uses it.
> 2. Where `desk`, `owner` or `specialist` is unset, salon uses the default provider's heaviest
>    model (by weight), not the first listed. The person decided this, 2026-12-18. Remove the
>    name-based fallbacks for these roles if nothing else needs them.
> 3. The page says which model a Desk, owner or Specialist runs on and, where it was not set, that
>    it is the heaviest by default. Keep it to a short label or tip, per the page's conventions.
> 4. model-roles.json sets `desk`, `owner` and `specialist` to the strong end (opus), and
>    manual/workflows.md says to set all three and what happens when one is unset.
>
> Tests, first tier: one row per role for set and unset, a config where the heaviest model is not
> listed first, and a `specialist` entry accepted while an unknown role is still refused.
>
> docs/ is outside your write scope except where your workflow allows it; give the wording for
> manual/workflows.md, model-roles.json and any concept in your last message if you cannot write it.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `specialist` can now be set in `roleModels`, and an unset `desk`, `owner` or `specialist` runs on the default provider's heaviest model. The build passes, and so do the new tests and the related ones I ran by name. I did not run the whole suite.  **What changed** - `specialist` follows the same rule as `desk` and `owner`, and applies to every Specialist of the repository. - The fallbacks to a model named after the role, or named `strong`, are gone. Models of equal weight go to the first listed. - The page shows **Model** (**Owner model** on a plan) in the Desk, plan and Specialist columns. An unset one reads `(heaviest by default)`, with the tip "No model is set for this role". I checked the Desk and Specialist columns in a mock scene, but not a plan's. - Tests cover set and unset for each role, a heaviest model that is not listed first, and a `specialist` entry while an unknown role is still refused. One more checks that the Desk and a Specialist show the current `salon.json` setting.  **Where this may not do what you want** - **No weights:** every model counts as 1, so an unset role still takes the first listed, which could be the cheapest. Setting all three roles avoids this. I did not see whether Nova's `salon.json` gives weights. - **Fable is heavier than Opus:** in the example catalogue, an unset role would run on Fable, not Opus. - **This repository:** it sets no `roleModels`, so its Desk, owners and Specialists move from Sonnet to Opus, and their turns count double.  **Not verified:** a Desk, owner or Specialist process that is already running may keep its old model until its next run, while the page shows the new one.  **Left for you: docs (outside what this step can write)**  In `docs/salon/manual/workflows.md`, under "Which model runs a step", replace the sentence "Set `desk` and `owner` to models of the default provider, which must support conversations." with:  > Set `desk`, `owner` and `specialist` to strong models of the default provider, which must support conversations. These agents hold the whole picture. `specialist` is the model of every Specialist of the repository. Where one is unset, it runs on the default provider's heaviest model by weight, the first listed of those that weigh the same, and the page says so beside the model. A model with no weight counts as 1, so give weights, or set all three.  In `docs/salon/manual/model-roles.json`, replace the `desk` and `owner` lines in `roleModels` with:  ```json     "desk": "claude-code/opus",     "owner": "claude-code/opus",     "specialist": "claude-code/opus", ```  Optionally, under "Observed: a Specialist ran on the cheapest model by default" in `docs/salon/design.md`:  > **Built 2026-12-18** (SAL-TK-543): `roleModels` takes `specialist`. An unset `desk`, `owner` or `specialist` runs on the default provider's heaviest model, and the page says so. No turn is refused.  No concept needs new wording. | 237495 | d3d6b6ec |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Selection and parsing match the task   `ModelSelection.ConversationModel` (src/Salon.Core/ModelSelection.cs:34) now uses `roleModels`, or else the default provider's heaviest model by `WeightOf`. `OrderByDescending` is stable, so among equal weights the first listed wins. The fallbacks by role name and `strong` are gone. Nothing else called them: the only callers are the three CLI starts, DeskFeed and MockWorld. `SalonJson` accepts `specialist` under the same default-provider rule as `desk` and `owner`. The new tests cover each of the three roles set and unset, a heaviest model listed second, a `desk`-named model that is the lightest (so a fallback by name would fail the test), a `specialist` entry naming another provider refused, and an unknown role refused. - note: Page checked for the Desk and a Specialist   I built and looked at the `specialists` scene. The Desk and the Exports Specialist both show 'MODEL model-strong (heaviest by default)', a short label with a muted tip, as the page's conventions ask. In the `plans` scene the plan is not talkable, so no 'Owner model' shows there. In the real DeskFeed a live plan is always `MayBeTalkedTo`, so a running plan would show it. I did not see one on the page. - follow-up: Unweighted models still fall back to the first listed   A model with no weight counts as 1. In a salon.json without weights (Nova's may be one), an unset Desk, owner or Specialist still runs on the first model listed, which may be the cheapest. This follows the person's decision ('by weight'), and the author flags it. The manual wording below tells repositories to give weights or set all three roles. Whether salon should warn about an unweighted config is a separate decision. - follow-up: Docs wording is left for someone who may write docs/   The author's last message gives the replacement text for manual/workflows.md ('Which model runs a step'), the three `roleModels` lines for manual/model-roles.json (desk, owner and specialist set to claude-code/opus), and an optional 'Built' note for design.md. Items 4 and part of 2 of the task are done only once these are applied. This repository sets no `roleModels`, so its Desk, owners and Specialists now move from Sonnet (weight 1) to Opus (weight 2). | 116672 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,518 tests passed

## Tool calls

- implement attempt 1: `search_files` 43, `read_file` 32, `build` 2, `test` 2, `list_files` 1, `look` 5, 2 refused
- review attempt 1: `read_file` 10, `search_files` 5, `build` 1, `look` 2

## Session compressions

- implement attempt 1: 1

## Friction

- refused: implement attempt 1: `look` refused 2 times: "Give a view: the name of what the project is to serve."
- waited: 13 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- note: Selection and parsing match the task   `ModelSelection.ConversationModel` (src/Salon.Core/ModelSelection.cs:34) now uses `roleModels`, or else the default provider's heaviest model by `WeightOf`. `OrderByDescending` is stable, so among equal weights the first listed wins. The fallbacks by role name and `strong` are gone. Nothing else called them: the only callers are the three CLI starts, DeskFeed and MockWorld. `SalonJson` accepts `specialist` under the same default-provider rule as `desk` and `owner`. The new tests cover each of the three roles set and unset, a heaviest model listed second, a `desk`-named model that is the lightest (so a fallback by name would fail the test), a `specialist` entry naming another provider refused, and an unknown role refused. - note: Page checked for the Desk and a Specialist   I built and looked at the `specialists` scene. The Desk and the Exports Specialist both show 'MODEL model-strong (heaviest by default)', a short label with a muted tip, as the page's conventions ask. In the `plans` scene the plan is not talkable, so no 'Owner model' shows there. In the real DeskFeed a live plan is always `MayBeTalkedTo`, so a running plan would show it. I did not see one on the page. - follow-up: Unweighted models still fall back to the first listed   A model with no weight counts as 1. In a salon.json without weights (Nova's may be one), an unset Desk, owner or Specialist still runs on the first model listed, which may be the cheapest. This follows the person's decision ('by weight'), and the author flags it. The manual wording below tells repositories to give weights or set all three roles. Whether salon should warn about an unweighted config is a separate decision. - follow-up: Docs wording is left for someone who may write docs/   The author's last message gives the replacement text for manual/workflows.md ('Which model runs a step'), the three `roleModels` lines for manual/model-roles.json (desk, owner and specialist set to claude-code/opus), and an optional 'Built' note for design.md. Items 4 and part of 2 of the task are done only once these are applied. This repository sets no `roleModels`, so its Desk, owners and Specialists now move from Sonnet (weight 1) to Opus (weight 2)."

## Files reported changed

- `src/Salon.Cli/Program.cs`
- `src/Salon.Core/ModelSelection.cs`
- `src/Salon.Core/SalonJson.cs`
- `src/Salon.Host/DeskFeed.cs`
- `src/Salon.Mock/MockWorld.cs`
- `src/Salon.UI/IWorldFeed.cs`
- `src/Salon.UI/World/WorldColumn.razor`
- `tests/Salon.Core.Tests/ConversationModelSelectionTests.cs`
- `tests/Salon.Host.Tests/SpecialistFeedTests.cs`
