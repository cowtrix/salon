---
task: 20261214-1653-reviewed
address: SAL-TK-385
workflow: reviewed
stopped: gate
started: 2026-12-14T05:53:31Z
ended: 2026-12-14T06:13:26Z
branch: sal/tk-385
base: 226e94b1845b85df62eb725fa6323cd55debec0d
tokens: 322417
by-model: claude-opus-5-5=110440, claude-sonnet-5-5=101537
budget: 0
---

# Task 20261214-1653-reviewed

## Task

> Make salon's planner write plan titles that say what the plan is about, and have the plan's reviewer judge them.
>
> The plan SAL-PL-33 puts salon's programs together from a service container and stops most tests starting real git. Its planner titled it "One place makes each thing". The person said of it on 2026-12-14: "a failure of specificity. That could mean anything really." SAL-PL-31, "A step's time goes on the work", has the same fault. A title is read alone, on the page and in lists. `src/Salon.Core/Texts/plan.md` asks only for "A title", and `review-plan.md` does not ask for the title to be judged.
>
> 1. In `src/Salon.Core/Texts/plan.md`, where the title is asked for, say that the title names the part of the system that the plan changes and what changes in it, with the usual technical term where there is one. A title that could head a different plan is too vague. Give one wrong and one right example: "One place makes each thing" is wrong, and "Dependency injection, and fewer tests on real git" is right. A file made for a new plan takes its name from such a title, if the text says how a file is named.
> 2. Ask the same of a step's title in the same file, within the 40 characters it already has.
> 3. Ask the same wherever else salon's texts tell an agent to title a plan or a step, such as the owner's tool that proposes a change. Look for them; do not repeat the whole rule where a short sentence will do.
> 4. In `src/Salon.Core/Texts/review-plan.md`, a title of the plan or of a step that could head a different plan or step is a finding, and the finding proposes a better title.
>
> The changed texts pass `TextRulesTests` and `docs/salon/styles/language.md`. Add no test of the texts' words.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The texts now ask that plan and step titles say which part of the system changes and what changes in it. The plan reviewer treats a vague title as a finding.  **Changes in `src/Salon.Core`** - **`Texts/plan.md`, plan title:** a title is read alone, names the part changed and what changes, and uses the usual technical term. One that could head a different plan is too vague. It gives your wrong and right examples. - **`Texts/plan.md`, step title:** the same rule, within the existing 40 characters. - **`Texts/review-plan.md`:** a title that could head a different plan or step is a finding, and the finding proposes a better one. - **`Texts/owner-tool-propose-change.md`:** a short form of the rule. Its example step line now shows a bold title. - **`StepTitles.cs`:** one sentence added to the refusal for a title over 40 characters, so that shortening a title doesn't make it vague.  **Choices you may want to change** - The reviewer skips the titles of ticked steps, because a done step can't be changed. This matches how the text already treats step sizes. - I left `plan_step` alone. Splitting a step into parts "rewords nothing", and its text doesn't ask for titles. - No text says how a new plan's file is named, so I added nothing about file names.  **Checks:** the tests I selected passed, including `TextRulesTests`. I checked the other rules in `language.md` by reading. I added no tests. I couldn't check whether a planner now writes better titles or a reviewer catches vague ones, because no live eval was run. | 58663 | 408b5702 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - `src/Salon.Core/Texts/review-plan.md:14` makes a sound case of the reviewer's evals unsound, and the change does not update the case. `src/Salon.Eval/Cases/review/expiry.case.json` runs the `review` step of the `plan` workflow, which uses `review-plan`, and is marked `"fault": "sound"`. Its plan (`src/Salon.Eval/Cases/review/expiry/change.diff:39`) has an unticked gate titled "Look at the whole." That title names no part and no change, and could head a gate of any plan. A reviewer who follows the new line must fail the plan, so the eval would count a correct review as a false alarm. `src/Salon.Eval/Cases/README.md:117` says a sound case "holds nothing a fair reviewer would fail". Give the gate a specific title, such as "Land the expiry of cache entries." The plan title "Entries that expire" is also borderline: "Cache entries with a time to live" would be safe. Correct the copy of the plan under `expiry/files` too, where there is one. - The same gate title, "Look at the whole.", is in `src/Salon.Eval/Cases/review/keys/change.diff:35` and `src/Salon.Eval/Cases/review/report/change.diff:34`. Each of these cases is meant to have one planted fault. Under the new rule each has a second fault, so a reviewer could fail the plan for its title and miss the planted fault. Retitle both gates, and the copies of the plans under `files` where there are any (`keys/files/docs/salon/plans/EXA-PL-1-live-keys.md` is one). - The rule does not fit a gate or a `human` step, which change no part of the system. `src/Salon.Core/Texts/plan.md:23` says "Name in the title the part that the step changes, and what changes there", and `src/Salon.Core/Texts/review-plan.md:14` requires the same of "each step that is not ticked". Read literally, as `docs/salon/styles/language.md` part 3 says agents read, no gate title can meet the rule, and a reviewer may fail good ones such as "Land the tick merge." Add one short sentence to `plan.md` saying what such a title names, for example: "The title of a gate names what lands at the gate." Word the line in `review-plan.md` to match. - Not a cause of the failure: the rest meets the task. The plan title rule and both examples are in `plan.md`. The step title rule keeps the 40 characters. `owner-tool-propose-change.md` has a short form. The reviewer is told to propose a better title. I searched salon's texts and found none that says how a new plan's file is named, so adding nothing there is right. I also found no other text that asks an agent to title a plan or a step. Leaving `plan_step` alone is right, because a split "rewords nothing". `TextRulesTests` and the step title tests pass. I ran no live eval, so the effect on the `expiry` case is reasoned from the texts and not observed. | 136574 |  |
| implement | 2 | claude-sonnet-5-5 | passed: Plan and step titles now have to say which part of the system changes and what changes in it, and the plan reviewer treats a vague title as a finding. This attempt also fixes both faults the reviewer raised.  **Changes in `src/Salon.Core`** - **`Texts/plan.md`, plan title:** a title is read alone, names the part changed and what changes, and uses the usual technical term. One that could head a different plan is too vague. It gives your wrong and right examples. - **`Texts/plan.md`, step title:** the same rule, within the existing 40 characters. A gate's title names what lands at the gate, and a `human` step's title names what the person is to do, since neither changes a part of the system. - **`Texts/review-plan.md`:** a title that could head a different plan or step is a finding, and the finding proposes a better one. It has the same wording for gates and `human` steps. - **`Texts/owner-tool-propose-change.md`:** a short form of the rule. Its example step line now shows a bold title. - **`StepTitles.cs`:** one sentence added to the refusal for a title over 40 characters, so that shortening a title doesn't make it vague.  **Eval cases** - **The problem:** the plans in the `expiry`, `keys` and `report` review cases had titles that break the new rule. A correct review could then have counted as a false alarm, or missed the planted fault. - **The fix:** in all three I retitled the gates and the step titles. I also retitled the three plans, in both `change.diff` and the copy under `files`. - **Unchanged:** the plan file names still follow the old titles.  **Choices you may want to change** - The reviewer skips the titles of ticked steps, because a done step can't be changed. - I left `plan_step` alone, since splitting a step into parts "rewords nothing". - No text says how a new plan's file is named, so I added nothing about file names.  **Checks:** `TextRulesTests`, the step title tests and the eval tests (185) pass. I added no tests, and checked the other rules in `language.md` by reading.  **Not verified:** I ran no live eval. I don't know whether a planner now writes better titles, whether a reviewer catches vague ones, or whether the three retitled cases now score as intended. | 42874 | a7729874 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - All three findings of the first review are mended. The plan titles, step titles and gate titles of the `expiry`, `keys` and `report` review cases are now specific. Each `change.diff` agrees with its copy under `files`, every step title is within 40 characters, and the planted faults are untouched. `plan.md` and `review-plan.md` now say what the title of a gate and of a `human` step names. - The four points of the task are met. `src/Salon.Core/Texts/plan.md:9` has the plan title rule with both examples, and line 23 has the step title rule within 40 characters. `owner-tool-propose-change.md` has a short form. `review-plan.md:14` makes a vague title a finding that proposes a better one. I found no other text of salon's that asks an agent to title a plan or a step, and none that says how a new plan's file is named. I ran `TextRulesTests`, the step title tests and the eval tests, and all passed. - Does not block: `docs/salon/design.md:573-580` and `docs/salon/manual/workflows.md:16` list what the plan's reviewer holds a plan to, and neither mentions titles. This workflow writes only `src/**` and `tests/**`, so the author could not change them, but `AGENTS.md` asks the author to say so and the author's message does not. Both documents should say that the planner names in each title the part changed and what changes, and that the reviewer fails a title that could head a different plan or step. - Does not block: the short rule in `owner-tool-propose-change.md` and in `StepTitles.Form` says "the part changed and what changes" and makes no exception for a gate or a `human` step. `plan.md` has the exception. The task asked for a short sentence there, so this is acceptable. - Not verified: I ran no live eval. Whether planners now write better titles, and whether the three retitled cases score as intended, is judged from the texts only. | 84306 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `3F42FF3CBB9DCE2A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 7,199 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,199 tests passed

## Tool calls

- implement attempt 1: `test` 1
- review attempt 1: `test` 1
- implement attempt 2: `test` 2
- review attempt 2: `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- review finding: review attempt 2: passed with findings: "- All three findings of the first review are mended. The plan titles, step titles and gate titles of the `expiry`, `keys` and `report` review cases are now specific. Each `change.diff` agrees with its copy under `files`, every step title is within 40 characters, and the planted faults are untouched. `plan.md` and `review-plan.md` now say what the title of a gate and of a `human` step names. - The four points of the task are met. `src/Salon.Core/Texts/plan.md:9` has the plan title rule with both examples, and line 23 has the step title rule within 40 characters. `owner-tool-propose-change.md` has a short form. `review-plan.md:14` makes a vague title a finding that proposes a better one. I found no other text of salon's that asks an agent to title a plan or a step, and none that says how a new plan's file is named. I ran `TextRulesTests`, the step title tests and the eval tests, and all passed. - Does not block: `docs/salon/design.md:573-580` and `docs/salon/manual/workflows.md:16` list what the plan's reviewer holds a plan to, and neither mentions titles. This workflow writes only `src/**` and `tests/**`, so the author could not change them, but `AGENTS.md` asks the author to say so and the author's message does not. Both documents should say that the planner names in each title the part changed and what changes, and that the reviewer fails a title that could head a different plan or step. - Does not block: the short rule in `owner-tool-propose-change.md` and in `StepTitles.Form` says "the part changed and what changes" and makes no exception for a gate or a `human` step. `plan.md` has the exception. The task asked for a short sentence there, so this is acceptable. - Not verified: I ran no live eval. Whether planners now write better titles, and whether the three retitled cases score as intended, is judged from the texts only."

## Files reported changed

- `src/Salon.Core/StepTitles.cs`
- `src/Salon.Core/Texts/owner-tool-propose-change.md`
- `src/Salon.Core/Texts/plan.md`
- `src/Salon.Core/Texts/review-plan.md`
- `src/Salon.Eval/Cases/review/expiry/change.diff`
- `src/Salon.Eval/Cases/review/expiry/files/docs/salon/plans/EXA-PL-1-entries-expire.md`
- `src/Salon.Eval/Cases/review/keys/change.diff`
- `src/Salon.Eval/Cases/review/keys/files/docs/salon/plans/EXA-PL-1-live-keys.md`
- `src/Salon.Eval/Cases/review/report/change.diff`
- `src/Salon.Eval/Cases/review/report/files/docs/salon/plans/EXA-PL-1-report-to-a-file.md`
