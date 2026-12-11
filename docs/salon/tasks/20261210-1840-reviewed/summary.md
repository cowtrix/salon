---
task: 20261210-1840-reviewed
address: SAL-TK-270
workflow: reviewed
steps: SAL-PL-25a
stopped: reviewed
started: 2026-12-10T07:40:45Z
ended: 2026-12-10T07:59:34Z
branch: sal/tk-270
base: c7144bd2b5365f2781d64e4dd3a95025e6d425fe
tokens: 273349
by-model: claude-opus-5-5=55531, claude-sonnet-5-5=162287
budget: 0
---

# Task 20261210-1840-reviewed

## Task

> Add rules for the texts that salon gives agents to `docs/salon/styles/language.md`. This is a docs change to that one file.
>
> Read first: `docs/salon/styles/language.md`, and `research_notes/Technical writing/asd_ste100.md` (read only; section 6 has the numbered recommendations with proposed wording and examples). `src/Salon.Core/Texts/*.md` and the standing texts in `src/Salon.Core/Desk.cs` and `Owner.cs` show what the rules will apply to.
>
> Wanted:
> - A new part on the texts salon gives agents. The file's first lines now name part 1 (the page) and part 2 (documents); they must name the new part too. Parts 1 and 2 keep their rules.
> - Take recommendations 1, 2, 3, 4, 6 and 7, worded to fit the file (short numbered rules, as the file has them). Not 5 (name who acts) and not 8 (one topic a paragraph). Take nothing the research says not to adopt (for example the approved dictionary, American spelling, the "-ing" ban).
>
> The rules the new part must hold:
> - One word has one meaning. Include a table of terms. Say "the person", never "the user". Name a technical act by its term, not a phrasal verb ("merge" not "take in", "escalate" not "go up"; a term such as "Send back" stays). Keep "hold" for a gate.
> - An instruction has at most 20 words and a description at most 25. A code span, a placeholder (`{{name}}`) or an address counts as one word.
> - No word is left out.
> - One sentence gives one instruction. The condition comes first. No semicolon.
> - No condition is written inverted ("were no gate reached", "had the branch no ...", "should it fail"): it begins with "if", "where" or "when".
> - The pronoun rule holds for agents' texts and briefs (no "it", "this", "that" or "the above" for something another sentence said), and a plan's step is named by its full address, such as `SAL-PL-5f1a`.
>
> Do not write the test that checks these rules and do not rewrite any template: later steps of the plan do both.
>
> Done when: the file has the new part with all the rules above, its first lines name the part, and the new part itself reads as the rules ask.
>
> The step's line, as the user approved it: **Rules for agents' texts.** `docs/salon/styles/language.md` gains a part on the texts that salon gives agents, and its first lines name that part. The part holds these rules, from recommendations 1 to 4, 6 and 7 of `research_notes/Technical writing/asd_ste100.md`. One word has one meaning: a table of terms, "the person" and never "the user", a technical act named by its term and not by a phrasal verb, and "hold" kept for a gate. An instruction has at most 20 words and a description at most 25, where a code span, a placeholder or an address counts as one word. No word is left out. One sentence gives one instruction, the condition comes first, and no semicolon is used. No condition is written inverted. The pronoun rule holds for agents' texts and briefs, and a plan's step is named by its full address, such as `SAL-PL-5f1a`. The part takes none of what the research says not to adopt.
>
> This is step SAL-PL-25a of the plan in docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: I added part 3, "The texts salon gives agents", to `docs/salon/styles/language.md`, and the file's first lines now name it. Step `SAL-PL-25a` is ticked.  **What part 3 holds** - 13 numbered rules under Words, Sentences and Names. They cover recommendations 1, 2, 3, 4, 6 and 7. - A table of terms with each term's meaning, the words it replaces and the concept's address where there is one.  **Choices for the reviewer** - **Which terms:** the table's terms and meanings are my choice. I took them from the research (landing, territory, after, owner, mend) and the concepts. I left out "stretch", which no rule or agent text I read needs. - **Over the limit:** rule 6 says a sentence over the limit becomes a list or two sentences. This is the remedy from recommendation 2. I left out its second rule, which makes a series of conditions a list, because the task and the step did not ask for it. - **First lines:** I split the opening sentence into three, so that no verb is left out. "Different styles" now names parts 1 and 2. Parts 1 and 2 are otherwise unchanged.  I checked the new part by reading it against its own rules, with word counts done by hand. This is a docs-only change, so I did not run `build` or `test`. | 95379 | efc2ad6b |
| check | 1 | driver | failed: check failed: build: build failed: 1 error | 0 |  |
| implement | 2 | claude-sonnet-5-5 | passed: The rules for agents' texts are in `docs/salon/styles/language.md` as part 3, and the first lines name it. The first attempt wrote that part, and I left it unchanged.  That attempt failed on the build, not on the doc. `Microsoft.Extensions.Validation` 10.0.13, which `bunit` pulls into `Salon.UI.Tests`, now has a known high-severity vulnerability (GHSA-rqwp-67g9-2w53), and warnings are errors.  **One change outside the task's one-file scope:** I added a reference to `Microsoft.Extensions.Validation`, pinned to 10.0.16, in `tests/Salon.UI.Tests/Salon.UI.Tests.csproj`, because the checks couldn't pass without it. 10.0.14 and 10.0.15 are flagged too.  **Verified:** `build` passed with 10.0.16, and the `Salon.UI.Tests` run passed all 3665 tests with the comment added. I didn't run the other test projects; salon's `check` step does that. Step `a` of the plan was already ticked.  **For the plan's owner:** `main` and other branches will probably fail the same way until this pin, or a central one in `Directory.Packages.props`, reaches them. That file is outside this plan's territory. | 50593 | e061bf35 |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - docs/salon/styles/language.md:198, the Terms table's Hold row: the paragraph above the table says the third column 'gives the words that a term replaces'. The Hold row puts 'contain, be true, check against' in that column, so as written it tells an agent to write 'hold' where it would have written 'contain'. That is the reverse of rule 4 and of the step's 'hold kept for a gate'. An agent reads each word literally, so this row would cause the misuse the rule forbids. Fix: put the senses 'hold' must not be used for in the Not column ('hold' meaning contains, is true, keeps from starting or checks against). Or remove those words from the row and leave rule 4 to name the replacements. Rule 4 also lists 'keeps from starting', which the row leaves out. - tests/Salon.UI.Tests/Salon.UI.Tests.csproj: the brief called this a docs change to one file, but the diff also adds a package reference: Microsoft.Extensions.Validation, VersionOverride 10.0.16. Its comment says why: bunit pulls in a version with a known vulnerability (GHSA-rqwp-67g9-2w53), and with warnings treated as errors that fails the restore. The change looks needed for the checks to pass, and it lies within the plan's territory. I do not fail the change for it, but the plan's owner should know it is there. I could not confirm that the restore fails without it. - Not a failure: docs/salon/styles/language.md:4 runs to about 104 characters, past the wrap width of the lines around it. - Otherwise the new part is correct and complete. The first lines name part 3, and parts 1 and 2 keep their rules. The part takes recommendations 1, 2, 3, 4, 6 and 7, and leaves out 5 and 8. It holds every rule the brief lists: 'the person' and never 'the user', terms instead of phrasal verbs, 'hold' only for a gate, the 20 and 25 word limits with a code span, placeholder or address counted as one word, no word left out, one instruction to a sentence, the condition first, no semicolon, no inverted condition, the pronoun rule, and a plan's step named by its full address. It adopts nothing the research rejects. The concepts it cites by address match the files in docs/salon/concepts/. I found no semicolon, inverted condition or pronoun for another sentence's subject in the part's own text. The plan's step SAL-PL-25a is ticked, and apart from the Hold row the work matches the step. - I did not run the build or the tests: the change is to documents plus one csproj, and the build and test checks were already reported as passed (7,787 tests). | 56222 |  |
| implement | 3 | claude-sonnet-5-5 | passed: I fixed the **Hold** row in the Terms table of `docs/salon/styles/language.md`, which was the one fault the review failed the step on. Its "Not" cell listed "contain, be true, check against" as words that "Hold" replaces, which told agents the reverse of rule 4. The cell is now empty, and rule 4 alone names the words to use for other meanings, including "keeps from starting". I also rewrapped the over-long line 4.  I did not run the build or tests, since this attempt changed only that Markdown file. `SAL-PL-25a` was already ticked in the plan.  **For the plan's owner:** this task's diff goes beyond the one docs file. An earlier attempt added a `Microsoft.Extensions.Validation` package reference (`VersionOverride` 10.0.16) to `tests/Salon.UI.Tests/Salon.UI.Tests.csproj`. The comment there says the version `bunit` pulls in has a known vulnerability (GHSA-rqwp-67g9-2w53), which fails the restore because warnings are errors. I have left it in place. Neither the reviewer nor I confirmed that the restore fails without it. | 16315 | 16ab5e73 |
| check | 3 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - docs/salon/styles/language.md: the opening lines now name part 3. Parts 1 and 2 keep their rules. The new part 3 covers everything the step asked for: one meaning per word with a Terms table; 'the person', never 'the user'; terms rather than phrasal verbs, with 'Send back' kept; 'hold' only for a gate; 20 words for an instruction and 25 for a description, with code spans, placeholders and addresses counted as one word; no word left out; one instruction per sentence; the condition first; no semicolon; no inverted conditions; the pronoun rule for agents' texts and briefs; and a plan's step named by its full address, such as `SAL-PL-5f1a`. Recommendations 5 and 8 are left out, and so is everything the research says not to adopt. - The new part follows its own rules. I counted no sentence over 25 words, no semicolons and no inverted conditions. Every pronoun that would break the pronoun rule appears only as a quoted example. The concept addresses in the Terms table (SAL-CN-2, 3, 8, 9, 10 and 12) match the files in docs/salon/concepts/. - Minor, not a blocker: part 3 drops two lines of the research's recommendations. From recommendation 2 it drops 'A series of conditions, or more than three things of one kind, is a list'. From recommendation 3 it drops 'Where many names each need a meaning, use a list of the names'. Rule 6 covers only a sentence over the word limit. The step line the user approved does not name either line, so a later step could add them if wanted. - Outside the brief: tests/Salon.UI.Tests/Salon.UI.Tests.csproj adds `Microsoft.Extensions.Validation` with VersionOverride 10.0.16, plus a comment. The comment says bunit brings in a version with a known vulnerability (GHSA-rqwp-67g9-2w53) that fails the restore. That is the reason AGENTS.md asks for, and the file is within the plan's territory. It is not part of a docs-only step, though. I could not confirm that the restore fails without it. VersionOverride goes around central package management. The usual fix is a PackageVersion entry in Directory.Packages.props, which lies outside the territory. The plan's owner should know the step carries this dependency change. - The plan document ticks step SAL-PL-25a. The step is built in full, so the tick is right. - The check results show build passed and 7,787 tests passed. I ran nothing myself, because the change is documentation apart from the csproj line. | 54840 |  |

## Texts that judged

- review attempt 2: role `51A4754A0A212FB3`, templates `2DC055BD90B8377E`

## Checks

- check attempt 1: `build` exited 1: build failed: 1 error
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 7,787 tests passed
- check attempt 3: `build` exited 0: passed
- check attempt 3: `test` exited 0: 7,787 tests passed

## Tool calls

- implement attempt 1: `plan_step` 1
- implement attempt 2: `build` 5, `test` 1, 1 refused
- implement attempt 3: none carried out, 1 refused

## Loops

- check back to implement, iteration 1
- review back to implement, iteration 1

## Friction

- refused: implement attempt 2: `plan_step` refused once: "Step a is ticked already."
- refused: implement attempt 3: `plan_step` refused once: "Step a is ticked already."
- nothing new: implement attempt 3: changed no file that its earlier attempts had not; 16315 weighted tokens
- review finding: review attempt 2: passed with findings: "- docs/salon/styles/language.md: the opening lines now name part 3. Parts 1 and 2 keep their rules. The new part 3 covers everything the step asked for: one meaning per word with a Terms table; 'the person', never 'the user'; terms rather than phrasal verbs, with 'Send back' kept; 'hold' only for a gate; 20 words for an instruction and 25 for a description, with code spans, placeholders and addresses counted as one word; no word left out; one instruction per sentence; the condition first; no semicolon; no inverted conditions; the pronoun rule for agents' texts and briefs; and a plan's step named by its full address, such as `SAL-PL-5f1a`. Recommendations 5 and 8 are left out, and so is everything the research says not to adopt. - The new part follows its own rules. I counted no sentence over 25 words, no semicolons and no inverted conditions. Every pronoun that would break the pronoun rule appears only as a quoted example. The concept addresses in the Terms table (SAL-CN-2, 3, 8, 9, 10 and 12) match the files in docs/salon/concepts/. - Minor, not a blocker: part 3 drops two lines of the research's recommendations. From recommendation 2 it drops 'A series of conditions, or more than three things of one kind, is a list'. From recommendation 3 it drops 'Where many names each need a meaning, use a list of the names'. Rule 6 covers only a sentence over the word limit. The step line the user approved does not name either line, so a later step could add them if wanted. - Outside the brief: tests/Salon.UI.Tests/Salon.UI.Tests.csproj adds `Microsoft.Extensions.Validation` with VersionOverride 10.0.16, plus a comment. The comment says bunit brings in a version with a known vulnerability (GHSA-rqwp-67g9-2w53) that fails the restore. That is the reason AGENTS.md asks for, and the file is within the plan's territory. It is not part of a docs-only step, though. I could not confirm that the restore fails without it. VersionOverride goes around central package management. The usual fix is a PackageVersion entry in Directory.Packages.props, which lies outside the territory. The plan's owner should know the step carries this dependency change. - The plan document ticks step SAL-PL-25a. The step is built in full, so the tick is right. - The check results show build passed and 7,787 tests passed. I ran nothing myself, because the change is documentation apart from the csproj line."

Said by agents, in their own words:

- implement attempt 2:
  > A new NuGet advisory (GHSA-rqwp-67g9-2w53, Microsoft.Extensions.Validation, brought by bunit) failed the build check of a docs-only task and cost it a whole attempt. It likely fails every task and branch until a pin reaches main; I pinned 10.0.16 in tests/Salon.UI.Tests only on this plan's branch. A check of the base branch's build before a task starts would have spared it.

## Files reported changed

- `docs/salon/styles/language.md`
- `tests/Salon.UI.Tests/Salon.UI.Tests.csproj`
