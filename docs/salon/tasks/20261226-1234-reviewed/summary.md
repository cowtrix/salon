---
task: 20261226-1234-reviewed
address: SAL-TK-919
workflow: reviewed
steps: SAL-PL-86q
stopped: reviewed
started: 2026-12-26T01:34:19Z
ended: 2026-12-26T01:54:30Z
branch: sal/tk-919
base: dd3bb11c9b8a262442e41b64ede0b479e925e304
tokens: 169331
by-model: claude-opus-5-6=41861, claude-sonnet-5-6=85609
budget: 0
---

# Task 20261226-1234-reviewed

## Task

> Start with `docs/salon/manual/model-roles.json`, which sets `desk` and `owner` today and not `specialist`, and with the place in `docs/salon/manual/workflows.md` that tells of `roleModels`.
>
> - Set `specialist` in the way the file sets the other two. Look at the models that `desk` and `owner` name before you choose. Where one of them is not a strong model by what the manual says of the models, change it too, since the step asks for a strong model for each of the three.
> - In `workflows.md`, say why in a sentence or two, beside what is said of `roleModels`. These three hold long conversations, judge other agents' work and write the briefs that tasks run on. Check that against what the manual says of each role, and keep only what holds.
> - Search the manual for other examples or sentences that name only `desk` and `owner` as roles with a model. Mend one in the two files above. Name any elsewhere in your account, and do not change it.
>
> Settled: `roleModels` accepts `specialist` already, so no code changes. No new test is needed. Search the tests for `model-roles.json`, and run what reads it, together with the text rules.
>
> Another step of the plan, SAL-PL-86m, changes what `workflows.md` says of `list_files` and `search_files`. Leave that passage alone.
>
> Done when the example sets all three roles, each to a strong model, and `workflows.md` says why.
>
> The step's line, as the user approved it: **The examples set all three role models.** `docs/salon/manual/model-roles.json` sets `desk`, `owner` and `specialist`, each to a strong model, and `workflows.md` says why a strong model is set. No new test is needed for the example.
>
> This is step SAL-PL-86q of the plan in docs/salon/plans/SAL-PL-86-recorded-friction-fixes.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-6 (high) | passed: I set `desk`, `owner` and `specialist` in `docs/salon/manual/model-roles.json` to `claude-code/opus`, added the reason to `workflows.md`, and ticked `SAL-PL-86q`.  **The model choice:** `desk` and `owner` named Sonnet, and I moved them to Opus too. In the example, Sonnet does the implementing and Opus does the reviewing, so I took Opus as the strong one. Fable is heavier, but the example's roles only use it by choice. Opus counts double Sonnet's weighted tokens and carries `effort: high`, so anyone copying the example pays that for all three roles.  **The wording in `workflows.md`:** "Give each of the three a strong model: each holds a long conversation, weighs what other agents did and writes the briefs that tasks run on." - I wrote "weighs" rather than "judge", because the manual says the Desk decides no gate. - The next sentence began "A provider without them". "Them" would now have pointed at the wrong thing, so it reads "A provider without conversations".  I found no other sentence or example in the manual that names only `desk` and `owner` as roles with a model. I didn't touch the `list_files` and `search_files` passage.  **Tests:** `TextRulesTests` and `ConversationModelSelectionTests` passed, 22 in all. I found no test that reads `model-roles.json`, so nothing has parsed the edited file.  **Follow-up:** the manual doesn't say that an unset `desk`, `owner` or `specialist` runs on the default provider's heaviest model by weight. In the example catalogue that would be Fable. | 85609 | 963c5105 |
| check | 1 | driver | passed: build, test skipped: nothing it reads changed | 0 |  |
| review | 1 | claude-opus-5-6 (high) | passed: - follow-up: Manual omits which model an unset role runs on   `docs/salon/manual/commands.md:39-41` says a conversation role with no `roleModels` entry runs on the repository's `provider`, but not on which model. The summary of docs/salon/tasks/20261218-1515-reviewed says it is that provider's heaviest model by weight, which in the example catalogue is Fable at weight 4. A search of the manual for `heaviest` finds nothing. The author reported this too. It lies outside this step, which allows changes only to `model-roles.json` and `workflows.md`. | 83722 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `BFAD72F19A2892B0`

## Checks

- check attempt 1: `build` skipped: nothing it reads changed
- check attempt 1: `test` skipped: nothing it reads changed

## Tool calls

- implement attempt 1: `read_file` 14, `search_files` 25, `list_files` 1, `test` 3, `plan_step` 1
- review attempt 1: `read_file` 4, `search_files` 10, `test` 1

## Friction

- waited: 12 min in all to start or for the machine's resources
- review finding: review attempt 1: passed with findings: "- follow-up: Manual omits which model an unset role runs on   `docs/salon/manual/commands.md:39-41` says a conversation role with no `roleModels` entry runs on the repository's `provider`, but not on which model. The summary of docs/salon/tasks/20261218-1515-reviewed says it is that provider's heaviest model by weight, which in the example catalogue is Fable at weight 4. A search of the manual for `heaviest` finds nothing. The author reported this too. It lies outside this step, which allows changes only to `model-roles.json` and `workflows.md`."

## Files reported changed

- `docs/salon/manual/model-roles.json`
- `docs/salon/manual/workflows.md`
