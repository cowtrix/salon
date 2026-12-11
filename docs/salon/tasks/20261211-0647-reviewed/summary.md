---
task: 20261211-0647-reviewed
address: SAL-TK-297
workflow: reviewed
steps: SAL-PL-25h
stopped: reviewed
started: 2026-12-10T19:47:50Z
ended: 2026-12-10T20:16:32Z
branch: sal/tk-297
base: 4b2aab051bc563162afe423e1d01598ecc292b07
tokens: 315174
by-model: claude-opus-5-5=94301, claude-sonnet-5-5=126572
budget: 0
---

# Task 20261211-0647-reviewed

## Task

> Say in salon's own docs where its texts are and what a step's prompt carries, and bring the "Process" section of `CLAUDE.md` up to date. Docs only: `AGENTS.md`, `docs/salon/design.md`, `CLAUDE.md`.
>
> Read for the facts, and write what the code does now:
> - `src/Salon.Core/Texts/` and `Texts.cs`: salon's texts are Markdown templates.
> - `src/Salon.Core/PromptBuilder.cs`: what a step's prompt carries.
> - `contextFiles` in `salon.json` (read by `src/Salon.Core/SalonJson.cs` and `SalonConfig.cs`; follow it to where the files are put in the prompt) and `docs/salon/salon.json`, this repository's own.
> - `tests/Salon.Core.Tests/TextRulesTests.cs` and part 3 of `docs/salon/styles/language.md`.
>
> `AGENTS.md` and `docs/salon/design.md` both say:
> - salon's texts are the templates of `src/Salon.Core/Texts/`;
> - what a step's prompt carries, as `PromptBuilder.cs` builds it;
> - a repository's files reach a step only by `contextFiles` in `salon.json`, which is empty unless a repository sets it and which this repository sets to `AGENTS.md`.
>
> The "Invariants" section of `AGENTS.md` also says that a changed template must pass the rules of `docs/salon/styles/language.md`, and names `tests/Salon.Core.Tests/TextRulesTests.cs` as the test that holds the rules a program can check. That section says of each invariant which test holds it; keep that form. `AGENTS.md` is given to every step's agent, so be short.
>
> The "Process" section of `CLAUDE.md` says it is followed by hand "until the engine can run its own work". Rewrite it to say what salon now runs itself: salon plans, checks, reviews, commits and merges the tasks it runs, and keeps a plan's progress. Keep the by-hand rules for work done outside salon, including that an agent there does not commit unless asked. `CLAUDE.md` takes in `AGENTS.md`, so do not repeat in `CLAUDE.md` what you write there.
>
> Other work in this plan rewrites the Desk's, owner's and mends' templates and may be under way: do not describe their wording, and do not edit templates, code or tests.
>
> Done when: each file says the points above, each true of the code. Where `design.md` already says something that the code contradicts on these points, correct it, and name it in your closing account.
>
> The step's line, as the user approved it: **Say where texts and prompts are.** `AGENTS.md` and `docs/salon/design.md` say that salon's texts are the templates of `src/Salon.Core/Texts/`, what a step's prompt carries as `src/Salon.Core/PromptBuilder.cs` builds it, and that a repository's files reach a step only by `contextFiles` in `salon.json`, which is empty unless a repository sets it and which this repository sets to `AGENTS.md`. The "Invariants" section of `AGENTS.md` says that a changed template must pass the rules of `docs/salon/styles/language.md`, and names `tests/Salon.Core.Tests/TextRulesTests.cs` as the test that holds the rules a program can check. The "Process" section of `CLAUDE.md` says what salon now runs itself: salon plans, checks, reviews, commits and merges the tasks it runs, and keeps a plan's progress. The same section keeps the by-hand rules for work done outside salon, including that an agent there does not commit unless asked.
>
> This is step SAL-PL-25h of the plan in docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I made the docs changes in `AGENTS.md`, `docs/salon/design.md` and `CLAUDE.md`, and ticked SAL-PL-25h. I ran no build or tests, since nothing under `src/` or `tests/` changed.  **What the files now say** - **`AGENTS.md`:** a short "Texts and prompts" section covers where the templates are, what a step's prompt carries and `contextFiles`. A new bullet under "Invariants" covers the language rules and `TextRulesTests.cs`. - **`design.md`:** the "Initial agent state" part of section 5 now says the same, with the prompt's parts listed in the order `PromptBuilder.cs` builds them. - **`CLAUDE.md`:** "Process" now says what salon runs itself and keeps the by-hand rules for work done outside it, including not committing unless asked.  **Corrections to what `design.md` said** - It said what an agent was told is visible in the task log. I found no code that saves the prompt there, so it now says the task's folder does not keep it. - It said the GUI can show exactly what an agent was given. I removed that, as the prompt is not kept. - The adapter contract listed "role prompt" as the input. The adapter is given the whole prompt salon built. - The folder layout listed `roles/` for project role prompts. I found no code that reads it, so it now says salon reads none yet.  **Where the wording is narrower than the task's** - **Texts:** not all of them are templates. Most step library roles and many lines of the prompt are still written in code, and both files say so. - **Repository files:** `contextFiles` is the only way a file goes into a prompt as a file. A repository's own workflow still supplies its roles, `salon.json` supplies the check commands, and an agent can read its working copy. `design.md` says this. - **Language rules:** the test skips the templates in its `NotYetRewritten` list (the owner and mend ones), and the invariant says so. If the other work in this plan empties that list, that clause should go.  **Not changed:** the section 8 layout in `design.md` still lists a `prompt.md` file for each step, though I found no code that writes one. That section is marked as a proposal. | 96102 | bfcf87c0 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - docs/salon/design.md:1164 still lists `prompt.md` under `tasks/<task-id>/steps/<nn>-<name>/`. This contradicts the new text at design.md:800 ("The task's folder does not keep it.") and the code: nothing in src/ writes a prompt.md, and the prompt is only passed to the provider (Driver.cs:2448). The author edited this layout block (line 1156) but left this line. Remove `prompt.md` from line 1164, or mark it as not written, so design.md does not contradict itself or the code about where a step's prompt is kept. | 86600 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed the one point the review raised. `docs/salon/design.md` no longer lists `prompt.md` among a step's files, as nothing in `src/` writes it. That now matches the line saying the task's folder doesn't keep the prompt. The rest of the first attempt's changes are as they were, and step `SAL-PL-25h` was already ticked. I ran no build or tests, as only docs changed.  **Corrections to `design.md`:** where it implied a step's prompt is kept in the task folder, it now says it isn't (the prose, and now the folder layout).  **Possibly also out of date, not changed:** the same folder layout still lists `steps/<nn>-<name>/` with `result.json`, `transcript.jsonl` and `diff.patch`, and an `artifacts/` folder. A search of `src/` found nothing that writes them, though I didn't trace every write. This is outside this task's three points, so it may be worth a separate docs fix. | 30470 | 26d65b15 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - No blocking findings. Every point of SAL-PL-25h is made in the files it names and matches the code. - AGENTS.md 'Texts and prompts': the templates of src/Salon.Core/Texts/ and the parts of a prompt both match PromptBuilder.Build. That covers the standing text when a workflow is given, then the role, context files, task, notes, the author and reviewer parts, time, tools and input results. The contextFiles facts also match: SalonConfig.ContextFiles defaults to [], and docs/salon/salon.json sets ["AGENTS.md"]. - AGENTS.md Invariants: the new entry keeps the section's form and names tests/Salon.Core.Tests/TextRulesTests.cs. Its mention of the `NotYetRewritten` list is accurate now (TextRulesTests.cs:8). Step g removes that list, so whoever builds g should drop that clause. - docs/salon/design.md: the 'Texts' paragraph is accurate. Values are written {{name}} and filled through Texts.cs, and the role texts plan.md and review-plan.md are the only roles loaded from templates (StepLibrary.cs:28-30). The nine-part order matches PromptBuilder.cs. The note that files are read as committed on the task's branch, with a missing file left out, matches Driver.cs:2394-2399. - design.md corrections are justified. Nothing records the prompt, so dropping 'visible in the task log' and the GUI claim is right. 'roles/ ... salon reads none yet' holds: only Policy names docs/salon/roles/**. - Minor, not blocking: in the layout block (design.md:1163-1165) the author dropped prompt.md from the steps/ line but left the rest of it. No code writes steps/<nn>-<name>/, result.json, transcript.jsonl, diff.patch or artifacts/. The line is still stale, but it lies outside this step's points. - CLAUDE.md 'Process': it says salon plans, checks, reviews, commits and merges the tasks it runs, and keeps a plan's progress. The merge facts agree with SAL-CN-2 and SAL-CN-9. The by-hand rules are kept, including 'An agent does not commit unless asked', and nothing from AGENTS.md is repeated. - The plan document ticks h, which is built whole. No template, code or test was edited. I did not run build or test: the change is docs only, and the checks passed (build 0, 7,808 tests). | 102002 |  |

## Texts that judged

- review attempt 2: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 3 tests passed. It failed, then passed unchanged: run again were Salon.UI.Tests.MarkdownTests.The_worst_known_inputs_at_the_limit_are_drawn_in_well_under_a_second alone.
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,808 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1
- implement attempt 2: none carried out, 1 refused

## Loops

- review back to implement, iteration 1

## Friction

- waited: 17 min in all to start or for the machine's resources
- refused: implement attempt 2: `plan_step` refused once: "Step h is ticked already."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 30470 weighted tokens
- review finding: review attempt 2: passed with findings: "- No blocking findings. Every point of SAL-PL-25h is made in the files it names and matches the code. - AGENTS.md 'Texts and prompts': the templates of src/Salon.Core/Texts/ and the parts of a prompt both match PromptBuilder.Build. That covers the standing text when a workflow is given, then the role, context files, task, notes, the author and reviewer parts, time, tools and input results. The contextFiles facts also match: SalonConfig.ContextFiles defaults to [], and docs/salon/salon.json sets ["AGENTS.md"]. - AGENTS.md Invariants: the new entry keeps the section's form and names tests/Salon.Core.Tests/TextRulesTests.cs. Its mention of the `NotYetRewritten` list is accurate now (TextRulesTests.cs:8). Step g removes that list, so whoever builds g should drop that clause. - docs/salon/design.md: the 'Texts' paragraph is accurate. Values are written {{name}} and filled through Texts.cs, and the role texts plan.md and review-plan.md are the only roles loaded from templates (StepLibrary.cs:28-30). The nine-part order matches PromptBuilder.cs. The note that files are read as committed on the task's branch, with a missing file left out, matches Driver.cs:2394-2399. - design.md corrections are justified. Nothing records the prompt, so dropping 'visible in the task log' and the GUI claim is right. 'roles/ ... salon reads none yet' holds: only Policy names docs/salon/roles/**. - Minor, not blocking: in the layout block (design.md:1163-1165) the author dropped prompt.md from the steps/ line but left the rest of it. No code writes steps/<nn>-<name>/, result.json, transcript.jsonl, diff.patch or artifacts/. The line is still stale, but it lies outside this step's points. - CLAUDE.md 'Process': it says salon plans, checks, reviews, commits and merges the tasks it runs, and keeps a plan's progress. The merge facts agree with SAL-CN-2 and SAL-CN-9. The by-hand rules are kept, including 'An agent does not commit unless asked', and nothing from AGENTS.md is repeated. - The plan document ticks h, which is built whole. No template, code or test was edited. I did not run build or test: the change is docs only, and the checks passed (build 0, 7,808 tests)."

## Files reported changed

- `AGENTS.md`
- `CLAUDE.md`
- `docs/salon/design.md`
