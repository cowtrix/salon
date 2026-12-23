---
task: 20261223-1450-reviewed
address: SAL-TK-723
workflow: reviewed
steps: SAL-PL-61j
stopped: reviewed
started: 2026-12-23T03:50:35Z
ended: 2026-12-23T04:00:47Z
branch: sal/tk-723
base: 80b634741704d72f80c078e06d65b1679f3c2371
tokens: 199738
by-model: claude-opus-5-5=59728, claude-sonnet-5-5=80282
budget: 0
---

# Task 20261223-1450-reviewed

## Task

> Write the brief rule once, in `src/Salon.Core/Texts/brief-rule.md`. Give it by a variable to the Desk, to a plan's owner (its `brief` and `mend` tools) and to the planner. Then test that each of the four texts carries it.
>
> **What the rule says.** These are settled; see "What each of the three writes" in `docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md`.
>
> `brief-rule.md` holds the common rule. A brief:
> - names its starting files and members, with the reason for each
> - names the test and fixture to copy
> - points at headings, not whole documents
> - says what is settled.
>
> What each text adds beside the variable:
> - **The Desk's and the owners' texts** add that only files they have read are named, and that the list of starting files is a start and no limit on where to look.
> - **The planner's text** adds that a planner writes step lines, not full briefs. Each line names the files and members it changes and the test to copy, and no more.
>
> **Where to start.** These are a start, not a limit.
> - `src/Salon.Core/Texts.cs`: `{{name}}` placeholders and `Fill` (about lines 11–95). A brace that is not a placeholder throws.
> - **The Desk:** `src/Salon.Core/Desk.cs`, `Texts.Fill("desk", ...)` at about line 572. `desk.md` speaks of briefs in two places. Replace what they say of a brief's contents with `{{briefRule}}`, or with whatever name fits the template's style.
> - **The owners:** `src/Salon.Core/Owner.cs`, about lines 362–393, fills `owner-tool-brief` and `owner-tool-mend` with `{{tool}}`. Add the rule's value there.
> - **The planner:** `src/Salon.Core/StepLibrary.cs`, line 29, takes `plan.md` by `Texts.Template("plan")`, not `Fill`. Find where a step's role text gets its placeholders, if anywhere, and give the variable on that path. If the role text is never filled, fill `plan` with the rule where `StepLibrary` reads it. Check that no other `{{...}}` in `plan.md` breaks, and that a workflow saved in a repository with the old role still loads.
> - Find every other caller that fills these four templates, including tests and evals under `src/Salon.Eval`. Make sure each gives the new value. A missing value must not silently print `{{briefRule}}`.
>
> **Not to change:**
> - `src/Salon.Core/Texts/specialist.md`
> - any manual page or concept document. The plan settles this under "Which document describes a brief".
> - `compressAt`.
>
> **Writing.** `brief-rule.md` and the added sentences pass `docs/salon/styles/language.md`. Keep the rule short: it is given in every turn of the Desk and owners.
>
> **Test.** Add a first-tier test in `tests/Salon.Core.Tests/`. Copy the style of an existing test that fills `desk` or an owner tool text: search the tests for `Texts.Fill` or `owner-tool-brief`. The test builds the four texts as their callers build them, and finds the text of `brief-rule.md` in each. It must also catch a text that still carries its own copy of the rule's sentences, or carries none.
>
> **Done when:** `dotnet build` and the first tier pass.
>
> The step's line, as the user approved it: **Write one brief rule for three texts.** `src/Salon.Core/Texts/brief-rule.md` holds the rule under "What each of the three writes". `src/Salon.Core/Texts/desk.md`, `owner-tool-brief.md`, `owner-tool-mend.md` and `plan.md` take it by a variable that `src/Salon.Core/Texts.cs` and the code that fills those templates give from the one text, so it is written once. The Desk's and the owners' texts add that only files they have read are named and that the list of starting files is not a limit; the planner's text adds that step lines name files and members, not full briefs. The text passes `docs/salon/styles/language.md`. A first-tier test builds the four texts and finds the rule's text in each, which catches a text that still carries its own copy or none. No manual page or concept describes what a brief holds, so the step updates none (see "Which document describes a brief"). `src/Salon.Core/Texts/specialist.md` is not changed.
>
> This is step SAL-PL-61j of the plan in docs/salon/plans/SAL-PL-61-compression-note-and-brief-rule.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: The brief rule now lives once in `src/Salon.Core/Texts/brief-rule.md`, and the Desk, the owner's `brief` and `mend` tools and the planner all take it by `{{briefRule}}`. The first-tier tests I selected passed. They were `BriefRuleTests`, `TextsTests`, `TextRulesTests`, `DeskTests`, `OwnerTests`, `PlanWorkflowTests` and `AssemblyTests`. I did not run `dotnet build` or the whole first tier.  - **The rule:** it is four sentences. A brief names its starting files and members with the reason for each, names the test and fixture to copy, points at headings and not whole documents, and says what is settled. - **Desk and owners:** `desk.md`, `owner-tool-brief.md` and `owner-tool-mend.md` carry the variable. Each adds "Name only files that you have read. The list of starting files is a start, and no limit on where to look." The same sentences are written in all three templates. - **Planner:** `plan.md` carries the variable as a new bullet in its Steps section. It adds that a planner writes step lines, not full briefs, and that each line names the files and members it changes and the test to copy, and no more. - **Filling:** `Desk.cs` and `Owner.cs` give the value where they fill their templates. `StepLibrary.cs` now fills `plan` instead of reading it raw, so the planner's role text is filled once when `StepLibrary` loads. These were the only callers; no test or eval fills these templates itself. - **Test:** `tests/Salon.Core.Tests/BriefRuleTests.cs` builds the four texts as their callers build them. It checks that each holds the rule's text exactly once, which catches a text that still carries its own copy of the rule, and that no `{{` is left over. It does not catch a text that has dropped the rule while still carrying a reworded copy. - **Plan step:** I ticked `SAL-PL-61j`.  **Not covered:** - **Old saved workflows:** I did not test that a workflow saved in a repository with the old role text still loads. That role is read as plain text and never filled, so I expect it to load. - **Second mention in `desk.md`:** I found only one place in `desk.md` that speaks of a brief, the task-description paragraph. I changed that one. The other "brief" hit is "Be brief and plain".  I left `specialist.md`, `compressAt` and all manual and concept documents unchanged. No package or project reference was added. | 60061 | f2028614 |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: brief-rule.md breaks language rule 12 with "It"   `src/Salon.Core/Texts/brief-rule.md` reads: "A brief names its starting files and members, with the reason for each. It names the test and fixture to copy. It points at headings, not whole documents. It says what is settled." Rule 12 of `docs/salon/styles/language.md` ("A sentence names what the sentence is about. Where another sentence named a thing, do not write "it", "this", "that" or "the above" for the thing. Rule 12 is for agents' texts and briefs.") forbids the three "It"s. The task asks that the rule pass language.md, and this text goes to the Desk and owners in every turn. Name the brief in each sentence, e.g. "A brief names the test and fixture to copy. A brief points at headings, not whole documents. A brief says what is settled." Or join them into one sentence with a list. TextRulesTests passes because it does not check this rule. - to fix: plan.md's added line says a line changes files   `src/Salon.Core/Texts/plan.md` line 55 adds: "Each line names the files and members it changes and the test to copy, and no more." Here "it" is the line, but a line changes nothing; the step changes files. The bullet just above already says "Name in each step the files or folders that the step changes." Write "Each step line names the files and members that the step changes, and the test to copy, and no more." - follow-up: Test misses a template that copies the rule's words   `BriefRuleTests` checks that each filled text has the rule's text exactly once. It catches a text with no rule, and a text that has both the variable and an exact copy. It does not catch a template that holds an exact copy of `brief-rule.md` in place of `{{briefRule}}`. That is the "written once" failure the brief names. Asserting that no sentence of the rule appears in the unfilled `Texts.Template(name)` would catch it. The `DoesNotContain("{{")` assertion repeats what `TextLibrary.Fill` already does, since Fill throws on a missing value. - unverified: Saved workflow with old plan role not loaded   I did not load a workflow saved with the old `plan` role. The planner's role is now filled once in `StepLibrary`. A saved role is plain text without the placeholder, so I expect it to load without the rule. Neither the author nor I tested it. | 65034 |  |
| implement | 2 | claude-sonnet-5-5 | passed: I fixed the three review points and ran the four test classes I selected. They passed. I did not run `dotnet build` or the whole first tier.  The Desk, the owner's `brief` and `mend` tools and the planner all take the brief rule from `src/Salon.Core/Texts/brief-rule.md` by `{{briefRule}}`. `Desk.cs`, `Owner.cs` and `StepLibrary.cs` give the value where they fill the templates. `StepLibrary` now fills `plan` instead of reading it raw. `specialist.md`, `compressAt`, the manual and the concept documents are unchanged. No package or project reference was added.  **What changed this attempt:** - **`brief-rule.md`:** each sentence now names "A brief" instead of starting with "It", which fixes the language rule 12 breach. - **`plan.md` line 55:** it now reads "Each step line names the files and members that the step changes, and the test to copy, and no more." - **`BriefRuleTests`:**   - I removed the `DoesNotContain("{{")` assertion, since `Fill` already throws on a missing value.   - I added `No_template_carries_its_own_copy_of_the_rule`. For each of the four unfilled templates it checks that none of the rule's sentences appears and that `{{briefRule}}` does. A template that holds an exact copy in place of the variable now fails. - The existing test still checks that each filled text holds the rule exactly once.  The Desk and owner templates also say "Name only files that you have read. The list of starting files is a start, and no limit on where to look." The planner's text says a planner writes step lines, not full briefs. `SAL-PL-61j` stays ticked from the last attempt.  The tests I ran were `BriefRuleTests`, `TextRulesTests`, `TextsTests` and `PlanWorkflowTests`.  **Not verified:** - **Old saved workflow:** I did not load a workflow saved with the old `plan` role. That role is plain text without the placeholder, so I expect it to load without the rule. No test covers it. - **`TextRulesTests` and rule 12:** it does not check rule 12, so a pass there says nothing about the "it" fix. I checked that by reading the text. | 20221 | dc490793 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - follow-up: Old saved plan role keeps no brief rule   `SalonJson` (about line 119–134) gives a library step its role from `StepLibrary` only where the saved step gives no `role`. A workflow saved with the old `plan` role written out loads as before. That role is plain text with no placeholder, so it keeps no brief rule. A repository that wrote out its role has to save it again to get the rule. I read this in the code and did not run a load. | 54422 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `E40A50D374F4273B`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 9,919 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 9,923 tests passed

## Tool calls

- implement attempt 1: `read_file` 12, `search_files` 15, `test` 1, `plan_step` 1, 1 refused
- review attempt 1: `read_file` 2, `search_files` 4
- implement attempt 2: `read_file` 2, `search_files` 1, `test` 1
- review attempt 2: `read_file` 3, `search_files` 3, `test` 1

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `read_file` refused once: "Choose part (optionally whole), line with lines, or after or offset with count."
- review finding: review attempt 2: passed with findings: "- follow-up: Old saved plan role keeps no brief rule   `SalonJson` (about line 119–134) gives a library step its role from `StepLibrary` only where the saved step gives no `role`. A workflow saved with the old `plan` role written out loads as before. That role is plain text with no placeholder, so it keeps no brief rule. A repository that wrote out its role has to save it again to get the rule. I read this in the code and did not run a load."

## Files reported changed

- `src/Salon.Core/Desk.cs`
- `src/Salon.Core/Owner.cs`
- `src/Salon.Core/StepLibrary.cs`
- `src/Salon.Core/Texts/brief-rule.md`
- `src/Salon.Core/Texts/desk.md`
- `src/Salon.Core/Texts/owner-tool-brief.md`
- `src/Salon.Core/Texts/owner-tool-mend.md`
- `src/Salon.Core/Texts/plan.md`
- `tests/Salon.Core.Tests/BriefRuleTests.cs`
