---
task: 20261218-1736-reviewed
address: SAL-TK-558
workflow: reviewed
steps: SAL-PL-49g
stopped: reviewed
started: 2026-12-18T06:36:16Z
ended: 2026-12-18T06:43:44Z
branch: sal/tk-558
base: 6d7796a81386eb724e7371d7994098b5b95abd91
tokens: 96425
by-model: claude-opus-5-5=21700, claude-sonnet-5-5=53025
budget: 0
---

# Task 20261218-1736-reviewed

## Task

> Wanted: salon's generic texts stop naming this repository's design document. They are given to agents in any repository. The person, 2026-12-18: "We should also do away with the imposition salon places on its project around things like `design.md`. This is salon's own structure, but it is not necessarily the structure that should be done elsewhere."
>
> Where
> - `src/Salon.Core/Texts/desk.md`: the line near the top that says the design is in `docs/salon/design.md`.
> - `src/Salon.Core/Texts/plan.md`: the paragraph on documents that describe behaviour (about line 126), and the rules about places on the page (about lines 130 to 134).
> - `src/Salon.Core/Texts/review-plan.md`: the matching findings (about lines 13, 20 and 21).
>
> What is wanted
> - No line of those three names `docs/salon/design.md` or "design.md".
> - Instead, the texts send the agent to the documents that the repository's context files, map or README name, both for documents to keep in step with behaviour and for rules about places on the page. Offer no other fallback file.
> - The rule that conversations take place in the command bar, never the right-hand column, is salon's own page rule. Drop it from `plan.md` and `review-plan.md`. It is already held in `docs/salon/styles/layout.md`, which `AGENTS.md` names; check that and change neither unless the rule is missing.
> - `src/Salon.Engine/Templates/docs.json` no longer lists `docs/salon/design.md`; its other paths stay.
> - Update `docs/salon/manual/workflows.md` to match, and the expected list in `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs`.
>
> Leave as they are: `docs/salon/design.md`, and test data or made-up scenes that use the path only as an example. Other documents that point at design.md are repointed by a later step.
>
> Follow `docs/salon/styles/language.md`. Add no test that restates the words of a text.
>
> Done when the above holds, `TextRulesTests` and `DeskRoomWritesTests` pass, and the first test tier passes.
>
> The step's line, as the user approved it: **Generic texts name no design.md.** In `src/Salon.Core/Texts/desk.md`, `plan.md` and `review-plan.md`, no line names `docs/salon/design.md`. The texts send the agent to the documents that the repository's context files, map or README name, for documents to keep in step and for rules about places on the page. The rule that conversations take place in the command bar is salon's own page rule: the two plan texts drop the rule, and `docs/salon/styles/layout.md` holds the rule. `src/Salon.Engine/Templates/docs.json` no longer lists `docs/salon/design.md`. The step updates `docs/salon/manual/workflows.md` and the expected list in `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs`. The text rules of `TextRulesTests` pass.
>
> This is step SAL-PL-49g of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I did `SAL-PL-49g`: salon's generic texts no longer name `docs/salon/design.md`, and I ticked the step in the plan.  - **`desk.md`:** the design is now "in the documents that the repository's context files, map or README name". - **`plan.md` and `review-plan.md`:** they send the agent to those same documents, both for keeping documents in step with behaviour and for rules about places on the page. No other fallback file is offered. - **Command bar rule:** I dropped it from both plan texts. `docs/salon/styles/layout.md` already holds it under "Where each thing is read and answered", and `AGENTS.md` names that file, so I changed neither. - **`docs.json`:** `docs/salon/design.md` is gone from the `docs` workflow's write paths. A `docs` task outside an approved plan can therefore no longer change that file through the built-in workflow, in this repository too. - **Manual and test:** I updated `docs/salon/manual/workflows.md` and the expected list in `DeskRoomWritesTests`. I also removed the manual's "not `design.md`" remark about the `plan` workflow, which no longer contrasted with anything.  The selected tests passed (71 in Core, 36 in Engine), including `TextRulesTests` and `DeskRoomWritesTests`. I added no tests.  I did not run the whole first test tier or `build` on its own; salon's check step runs both next. | 53025 | 67cd2c79 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | passed: - note: Three texts and docs.json match SAL-PL-49g   desk.md, plan.md and review-plan.md no longer name design.md. A search of src/ finds it only in the Eval README and a mock scene's example source, which the task leaves alone. Both plan texts now send the agent to the documents that the repository's context files, map or README name, for documents to keep in step and for rules about places. They offer no other fallback file. The command-bar rule is gone from both plan texts, and docs/salon/styles/layout.md:26 still holds it. docs.json drops only design.md, and the manual and the expected list in DeskRoomWritesTests are updated. The check step passed: build, and 8,561 tests in the first tier. The plan's tick of SAL-PL-49g matches what was built. - note: Unwrapped manual line in workflows.md   docs/salon/manual/workflows.md, the `plan` paragraph near line 171: the edited line now runs past the width of the lines around it. It reads correctly; this is only about layout. - note: docs workflow can no longer write design.md   Dropping design.md from docs.json means a `docs` task outside an approved plan can no longer change docs/salon/design.md, in this repository too. The task asked for this, and the author said so. | 43400 |  |

## Texts that judged

- review attempt 1: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,561 tests passed

## Tool calls

- implement attempt 1: `search_files` 7, `read_file` 8, `test` 1, `plan_step` 1
- review attempt 1: `read_file` 2, `search_files` 5

## Friction

- review finding: review attempt 1: passed with findings: "- note: Three texts and docs.json match SAL-PL-49g   desk.md, plan.md and review-plan.md no longer name design.md. A search of src/ finds it only in the Eval README and a mock scene's example source, which the task leaves alone. Both plan texts now send the agent to the documents that the repository's context files, map or README name, for documents to keep in step and for rules about places. They offer no other fallback file. The command-bar rule is gone from both plan texts, and docs/salon/styles/layout.md:26 still holds it. docs.json drops only design.md, and the manual and the expected list in DeskRoomWritesTests are updated. The check step passed: build, and 8,561 tests in the first tier. The plan's tick of SAL-PL-49g matches what was built. - note: Unwrapped manual line in workflows.md   docs/salon/manual/workflows.md, the `plan` paragraph near line 171: the edited line now runs past the width of the lines around it. It reads correctly; this is only about layout. - note: docs workflow can no longer write design.md   Dropping design.md from docs.json means a `docs` task outside an approved plan can no longer change docs/salon/design.md, in this repository too. The task asked for this, and the author said so."

## Files reported changed

- `docs/salon/manual/workflows.md`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `src/Salon.Engine/Templates/docs.json`
- `tests/Salon.Engine.Tests/DeskRoomWritesTests.cs`
