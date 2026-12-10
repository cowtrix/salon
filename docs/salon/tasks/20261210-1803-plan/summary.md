---
task: 20261210-1803-plan
address: SAL-TK-269
workflow: plan
stopped: gate
started: 2026-12-10T07:03:59Z
ended: 2026-12-10T07:13:14Z
branch: sal/tk-269
base: ec6cf7dcadcc7ce3feb55c9dd3ac3cb0c2b4ad91
tokens: 655562
by-model: claude-opus-5-5=187914, claude-sonnet-5-5=279734
budget: 0
---

# Task 20261210-1803-plan

## Task

> Salon's agent texts become templates, and are held to plain-writing rules.
>
> The person, 2026-12-10: "Yes, start the docs task for group 2". This is group 2 of docs/salon/plans/open_steps_triage.md ("To take up", and "Since 2026-12-04"), taken together with the recommendations of research_notes/Technical writing/asd_ste100.md. The person, 2026-12-01, in docs/salon/plans/standing_texts_plan.md: "we should perhaps consider using some kind of .md template, as opposed to currently how we have long string embedded in code."
>
> What is so now:
> - Steps' texts are templates: src/Salon.Core/Texts/*.md, embedded resources read by TextLibrary (src/Salon.Core/Texts.cs). tests/Salon.Core.Tests/TextsTests.cs tests the library on a fixture, not the texts themselves.
> - The Desk's standing text is still one interpolated string, Desk.Fixed and Desk.Standing in src/Salon.Core/Desk.cs. The owner's is Owner.Standing in src/Salon.Core/Owner.cs. What a mend is told is PlanScheduler.MendText, FixText, ReviseText and SentBackText in src/Salon.Engine/PlanScheduler.cs. This is step 8 of standing_texts_plan.md, unbuilt.
> - Step 14 of standing_texts_plan.md, unbuilt: agents name a plan's step by its full address (SAL-PL-5f1a), never "step f1a of SAL-PL-5". SAL-PL-11e did this for plan.md and review-plan.md only.
> - Step 11 of standing_texts_plan.md is in part stale: docs/salon/salon.json now sets contextFiles to ["AGENTS.md"]. CLAUDE.md and design.md do not yet say where salon's texts are or what a step's prompt carries.
> - C2 of desk_and_dogfooding_plan.md: CLAUDE.md "Process" still says the process is followed by hand "until the engine can run its own work". D1 of command_reports_plan.md: no concept or part of the manual describes check reports, readers or `reads` in salon.json.
> - docs/salon/styles/language.md is salon's writing rule. asd_ste100.md ranks eight changes to it; recommendations 1 to 4 are: one meaning per term ("the person" throughout agent texts), at most 20 words in an instruction sentence and 25 in a description, no words left out, and one instruction per sentence in agent texts with no semicolons. It also says what not to adopt: the 900-word dictionary, American spelling, and the bans on -ing forms and phrasal verbs.
>
> Wanted:
> - language.md takes recommendations 1 to 4 of asd_ste100.md, worded to fit the file. Recommendations 5 to 8 are taken only if the planner judges them cheap; say which and why.
> - The Desk's, owner's and mends' texts become templates under src/Salon.Core/Texts/, with what depends on the configuration or the call left in code and passed as values. As step 8 of standing_texts_plan.md says: each gives the same text, character for character, held by temporary tests that compare with the old methods and are deleted once they pass.
> - Then the texts are rewritten to the new rules of language.md, and to step 14's full addresses. This is a separate step from the move, so that the move is checked as unchanged text.
> - A first-tier test over every template in src/Salon.Core/Texts/ holds the rules a program can check: sentence length, no semicolons, the terms the rules forbid. It checks rules, not wording, and says which template and sentence break which rule.
> - CLAUDE.md, AGENTS.md and design.md say where salon's texts are, what a step's prompt carries, and that a repository's files reach a step only by contextFiles (step 11, brought up to date). C2: CLAUDE.md "Process" says what salon now runs itself. D1: the manual describes check reports and readers. The plan workflow does not write CLAUDE.md or the manual; the plan's territory names them where its steps do.
> - Where a rewrite changes what an agent does, SAL-PL-20's evals (src/Salon.Eval/) are the measure. Say whether a case should be added or run before and after; running them spends tokens and is the person's.
> - When this plan is written, mark standing 8, 11 and 14, desk C2 and command reports D1 as taken up by its address in those plans' text, without ticking them.
> - Order the steps that share files with `after`. SAL-PL-21, approved and not landed, changes tests/** and AGENTS.md: check for overlap with it.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| plan | 1 | claude-sonnet-5-5 | passed: I wrote the plan, SAL-PL-25, in `docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md`. I asked you nothing, and nothing is left under "Open".  **The steps** - **a:** `language.md` gets rules for agents' texts. - **b, c, d:** the Desk's, owner's and mends' texts move to templates unchanged. Temporary tests compare old and new. - **e, f, g:** the templates are rewritten to the new rules. A new test holds the rules, with a shrinking list of templates not yet rewritten. - **h, j:** `AGENTS.md`, `design.md` and `CLAUDE.md` are brought up to date, and the manual describes check reports. - **k, m:** you run the probes, then a gate where you read the rewritten texts.  **Recommendations 5 to 8** - **Taken:** 6 (no inverted conditions) is one rule with a nearly exact check. 7 (pronouns and full step addresses) is mostly step 14 already. - **Left out:** 5 (name who acts) would need every passive judged by hand. 8 (one topic a paragraph) is about documents, not agents' texts.  **Evals:** I add no new case, because a probe cannot score wording or a step's address. Step k runs the existing probes after the rewrite and compares them with the pinned baseline. This spends tokens, so it is yours.  **Choices to check** - Text that code builds elsewhere (later owner messages, `Desk.Report`, `PromptBuilder`, roles) stays in code. The exception is messages naming a step by its bare letter, such as the one at `src/Salon.Core/Owner.cs:282`. - The plan waits only on SAL-PL-21a, not on all of SAL-PL-21. This may cause conflicts in tests. - The test limits every sentence to 25 words. It cannot check the 20-word limit for instructions.  I marked standing texts steps 8, 11 and 14, desk C2 and command reports D1 as taken up, without ticking them. Step 11's ticks of other plans' steps are not taken. `design.md` already describes check readers, so for D1 only the manual is missing it.  I could not run `salon plan check`, a build or any test; salon's `check` step comes next. | 245395 | 6b3108bd |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - Step SAL-PL-25h has an incomplete `after`. The step says `{after b, c, d, SAL-PL-21a}`, but it has `AGENTS.md` say that "a changed template must pass the rules of `docs/salon/styles/language.md`". Those rules for agents' texts exist only once SAL-PL-25a adds them, so SAL-PL-25h comes after SAL-PL-25a and should name it. SAL-PL-25h should also come after SAL-PL-25e: that is the step that adds `TextRulesTests.cs`, and the "Invariants" section of `AGENTS.md` names the test that holds each rule. | 182676 |  |
| plan | 2 | claude-sonnet-5-5 | passed: I fixed the review's finding in `docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md`, and I changed no code.  **Fixed in SAL-PL-25h:** - **Order:** it now comes after `a, b, c, d, e` and `SAL-PL-21a`, so it waits for both the new rules and `TextRulesTests.cs`. - **Invariant:** it now says the "Invariants" section of `AGENTS.md` names `TextRulesTests.cs` as the test for the rules a program can check. - **`contextFiles`:** the step said salon "leaves empty" this setting, which read as untrue here. It now says the setting is empty by default and that this repository sets it to `AGENTS.md`.  **What the plan does:** - **Rules:** `language.md` takes recommendations 1 to 4 of the research. It also takes 6 (no inverted conditions) and 7 (pronouns and full step addresses), which are cheap. It leaves out 5, which can't be properly checked by a program, and 8, which is about documents rather than agents' texts. - **Texts:** the Desk's, owner's and mends' texts first move into templates unchanged, then get rewritten in separate steps. - **Test:** the first-tier test limits every sentence to 25 words, because a program can't tell an instruction (limit 20) from a description. - **Evals:** no new case is added, since the probes can't score wording. Running them before landing is your step (SAL-PL-25k), and it spends tokens. - **Older plans:** standing 8, 11 and 14, desk C2 and command reports D1 are marked as taken up by SAL-PL-25, without ticks.  I couldn't run `salon plan check`, the build or the tests from this step; salon runs its checks after this. I had no questions for you. | 34339 | d079fc52 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - No failing findings. Every claim in "What is there already" matches the code. `TextLibrary` and `Texts.Names` in `src/Salon.Core/Texts.cs` and the templates under `Texts/*.md` (taken in by the csproj glob) are as described. So are `Desk.Standing`, `Fixed`, `Shapes`, `PlanFirst`, `Conditions`, `Assembling`, `OfferedRights` and `NotesParagraph` in `Desk.cs`, and `Owner.Standing` and `ToolLine` in `Owner.cs`. The message of a stranded step names a bare letter (`Owner.cs:282`). The four mend texts are in `PlanScheduler.cs:359-382`, and `OwnerNews.cs` uses them. `PreparedProbe.cs` uses `Desk.Standing`, `Owner.Standing` and `PromptBuilder.Build`. A probe scores only the first call and changed files (`Cases/README.md`). The `CLAUDE.md` "Process" quote is exact, and `design.md:862` describes `reads` while no manual page does. - Ordering holds. SAL-PL-25b, SAL-PL-25c and SAL-PL-25d change different source files and add new test files and new templates. Templates are taken in by a glob, so no shared registry file changes. SAL-PL-25e comes after all three, because it lists their template names. SAL-PL-25f and SAL-PL-25g are in sequence, and SAL-PL-25g changes `Owner.cs` after SAL-PL-25c. SAL-PL-25h comes after SAL-PL-25e and SAL-PL-21a, so the `AGENTS.md` overlap is ordered. SAL-PL-25j shares no file with any other step. - The overlap with SAL-PL-21 was checked against its steps. SAL-PL-21a changes `AGENTS.md`, `plan.md` and `review-plan.md`, and SAL-PL-25e and SAL-PL-25h wait on SAL-PL-21a. SAL-PL-21b reads 'Written on option a.' and the headings of a plan's questions from `plan.md`, and SAL-PL-25e keeps that text unchanged. The author's choice to accept possible conflicts with SAL-PL-21f in tests is stated and is cheap to undo. - "Decided" holds only quotes of the person and of the request. The author's own choices are kept apart under "The author's choices", with reasons. Those choices are which of recommendations 5 to 8 to take, the 25-word limit in the test, how long the temporary tests live, and adding no eval case. The deferral quoted in SAL-PL-25k ('let's defer opus and fixture for now', 2026-12-09) is in SAL-PL-20n. `salon eval probes` and `evals/baseline.json` exist. - A note, not a failure. The request says that `CLAUDE.md`, `AGENTS.md` and `design.md` say where the texts are. The plan chooses to write this in `AGENTS.md` only, because `CLAUDE.md` pulls in `AGENTS.md` with `@AGENTS.md` (CLAUDE.md:32). The plan records this as an author's choice. It is cheap to undo, and the person reads the result at the SAL-PL-25m gate. - A note, not a failure. SAL-PL-25e rewrites `plan-first.md`, which is part of the Desk's text, while SAL-PL-25b's temporary comparison test still lives. The test stays green only if its copy of `PlanFirst` still calls `Texts.Fill("plan-first")` as the original does. A faithful copy does, but the builder of SAL-PL-25b should know it. | 193152 |  |

## Texts that judged

- review attempt 2: role `CCE657841C322E6C`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `plans` exited 0
- check attempt 2: `plans` exited 0

## Tool calls

- plan attempt 1: `plan_note` 1
- plan attempt 2: `plan_note` 1

## Session compressions

- plan attempt 1: 1

## Loops

- review back to plan, iteration 1

## Friction

- nothing new: plan attempt 2: changed no file that its earlier attempts had not; 34339 weighted tokens
- review finding: review attempt 2: passed with findings: "- No failing findings. Every claim in "What is there already" matches the code. `TextLibrary` and `Texts.Names` in `src/Salon.Core/Texts.cs` and the templates under `Texts/*.md` (taken in by the csproj glob) are as described. So are `Desk.Standing`, `Fixed`, `Shapes`, `PlanFirst`, `Conditions`, `Assembling`, `OfferedRights` and `NotesParagraph` in `Desk.cs`, and `Owner.Standing` and `ToolLine` in `Owner.cs`. The message of a stranded step names a bare letter (`Owner.cs:282`). The four mend texts are in `PlanScheduler.cs:359-382`, and `OwnerNews.cs` uses them. `PreparedProbe.cs` uses `Desk.Standing`, `Owner.Standing` and `PromptBuilder.Build`. A probe scores only the first call and changed files (`Cases/README.md`). The `CLAUDE.md` "Process" quote is exact, and `design.md:862` describes `reads` while no manual page does. - Ordering holds. SAL-PL-25b, SAL-PL-25c and SAL-PL-25d change different source files and add new test files and new templates. Templates are taken in by a glob, so no shared registry file changes. SAL-PL-25e comes after all three, because it lists their template names. SAL-PL-25f and SAL-PL-25g are in sequence, and SAL-PL-25g changes `Owner.cs` after SAL-PL-25c. SAL-PL-25h comes after SAL-PL-25e and SAL-PL-21a, so the `AGENTS.md` overlap is ordered. SAL-PL-25j shares no file with any other step. - The overlap with SAL-PL-21 was checked against its steps. SAL-PL-21a changes `AGENTS.md`, `plan.md` and `review-plan.md`, and SAL-PL-25e and SAL-PL-25h wait on SAL-PL-21a. SAL-PL-21b reads 'Written on option a.' and the headings of a plan's questions from `plan.md`, and SAL-PL-25e keeps that text unchanged. The author's choice to accept possible conflicts with SAL-PL-21f in tests is stated and is cheap to undo. - "Decided" holds only quotes of the person and of the request. The author's own choices are kept apart under "The author's choices", with reasons. Those choices are which of recommendations 5 to 8 to take, the 25-word limit in the test, how long the temporary tests live, and adding no eval case. The deferral quoted in SAL-PL-25k ('let's defer opus and fixture for now', 2026-12-09) is in SAL-PL-20n. `salon eval probes` and `evals/baseline.json` exist. - A note, not a failure. The request says that `CLAUDE.md`, `AGENTS.md` and `design.md` say where the texts are. The plan chooses to write this in `AGENTS.md` only, because `CLAUDE.md` pulls in `AGENTS.md` with `@AGENTS.md` (CLAUDE.md:32). The plan records this as an author's choice. It is cheap to undo, and the person reads the result at the SAL-PL-25m gate. - A note, not a failure. SAL-PL-25e rewrites `plan-first.md`, which is part of the Desk's text, while SAL-PL-25b's temporary comparison test still lives. The test stays green only if its copy of `PlanFirst` still calls `Texts.Fill("plan-first")` as the original does. A faithful copy does, but the builder of SAL-PL-25b should know it."

## Files reported changed

- `docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md`
- `docs/salon/plans/command_reports_plan.md`
- `docs/salon/plans/desk_and_dogfooding_plan.md`
- `docs/salon/plans/standing_texts_plan.md`
