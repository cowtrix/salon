---
plan: SAL-PL-25
outcome: finished
approved: 2026-12-10T07:36:37Z
ended: 2026-12-11T02:38:17Z
branch: sal/pl-25
into: main
base: c7144bd2b5365f2781d64e4dd3a95025e6d425fe
tokens: 4849397
budget: 6099835
---

# Plan SAL-PL-25

Finished: its last gate, m, landed in main.

## Steps

- **a** **Rules for agents' texts.** `docs/salon/styles/language.md` gains a part on the texts that salon gives agents, and its first lines name that part. The part holds these rules, from recommendations 1 to 4, 6 and 7 of `research_notes/Technical writing/asd_ste100.md`. One word has one meaning: a table of terms, "the person" and never "the user", a technical act named by its term and not by a phrasal verb, and "hold" kept for a gate. An instruction has at most 20 words and a description at most 25, where a code span, a placeholder or an address counts as one word. No word is left out. One sentence gives one instruction, the condition comes first, and no semicolon is used. No condition is written inverted. The pronoun rule holds for agents' texts and briefs, and a plan's step is named by its full address, such as `SAL-PL-5f1a`. The part takes none of what the research says not to adopt.
  Size: small. SAL-TK-270 (273,349 weighted tokens): merged.
- **b** **The Desk's text as templates.** The fixed prose of the Desk's standing text, with its helpers in `src/Salon.Core/Desk.cs` and the notes paragraph, is in templates `src/Salon.Core/Texts/desk*.md`. What depends on the configuration or the call stays in code and is passed as values. The text is the same, character for character. A temporary test in a new file of `tests/Salon.Core.Tests` holds copies of the old methods and compares the old and new text for inputs that reach every branch.
  Size: large. SAL-TK-271 (449,504 weighted tokens): merged.
- **c** **The owner's text as templates.** The fixed prose of `Owner.Standing` and `ToolLine` in `src/Salon.Core/Owner.cs` is in templates `src/Salon.Core/Texts/owner*.md`. The plan's address, the folder, the branch, the document and the tools given stay values passed from code. The text is the same, character for character. A temporary test in a new file of `tests/Salon.Core.Tests` holds copies of the old methods and compares the old and new text for no tools and for every tool.
  Size: unmarked. SAL-TK-272 (671,654 weighted tokens): merged.
- **d** **The mends' texts as templates.** `MendText`, `FixText`, `ReviseText` and `SentBackText` in `src/Salon.Engine/PlanScheduler.cs` fill templates `src/Salon.Core/Texts/mend*.md`, one for each of the four texts. Each text is the same, character for character. A temporary test in a new file of `tests/Salon.Engine.Tests` holds copies of the old methods and compares the old and new texts.
  Size: small. SAL-TK-273 (101,820 weighted tokens): merged.
- **e** **Check the rules, rewrite step texts.** A new first-tier test, `tests/Salon.Core.Tests/TextRulesTests.cs`, reads every template of `Texts.Names`. The test fails on a sentence over 25 words, a semicolon, "the user" or "a user", "take in" or "go up" in any form, a sentence that begins with an inverted condition, and a step named as "step f of SAL-PL-5". The test counts a code span, a placeholder or an address as one word, ignores what is inside a code span, and ends a sentence at the end of a list item or heading. A failure names the template, the sentence and the rule. The test lists by name the `desk*`, `owner*` and `mend*` templates as not yet rewritten, and passes over only those. Every other template is rewritten to the rules of `docs/salon/styles/language.md`. `step.md` tells an agent to name a plan's step by its full address. Text that code reads back, such as "Written on option a." and the headings of a plan's questions, is unchanged. Where a test restates old wording, the assertion is removed rather than copied to the new wording.
  Size: large. SAL-TK-285 (549,146 weighted tokens): merged.
- **f** **Rewrite the Desk's text.** The `desk*.md` templates are rewritten to the rules of `docs/salon/styles/language.md`. The Desk's text says "the person" and tells the Desk to name a plan's step by its full address. Tool names, values and what the Desk may do are unchanged. The temporary test of the Desk's text is deleted, and the `desk*` names leave the list in `TextRulesTests.cs`, so the test passes over none of them. Tests in `tests/` that restate old wording of the Desk are changed or removed.
  Size: large. SAL-TK-291 (568,385 weighted tokens): merged.
- **g** **Rewrite the owner's and mends' texts.** The `owner*.md` and `mend*.md` templates are rewritten to the rules of `docs/salon/styles/language.md`, say "the person", and tell the agent to name a plan's step by its full address. Messages built in `src/Salon.Core/Owner.cs` that name a plan's step by its letter, such as the message of a stranded step, give the full address, and a test shows the address. The keys that salon records for those messages are unchanged. The temporary tests of the owner's and mends' texts are deleted. The list of templates not yet rewritten is removed from `TextRulesTests.cs`, so the test holds every template.
  Size: unmarked. SAL-TK-295 (653,413 weighted tokens): merged.
- **h** **Say where texts and prompts are.** `AGENTS.md` and `docs/salon/design.md` say that salon's texts are the templates of `src/Salon.Core/Texts/`, what a step's prompt carries as `src/Salon.Core/PromptBuilder.cs` builds it, and that a repository's files reach a step only by `contextFiles` in `salon.json`, which is empty unless a repository sets it and which this repository sets to `AGENTS.md`. The "Invariants" section of `AGENTS.md` says that a changed template must pass the rules of `docs/salon/styles/language.md`, and names `tests/Salon.Core.Tests/TextRulesTests.cs` as the test that holds the rules a program can check. The "Process" section of `CLAUDE.md` says what salon now runs itself: salon plans, checks, reviews, commits and merges the tasks it runs, and keeps a plan's progress. The same section keeps the by-hand rules for work done outside salon, including that an agent there does not commit unless asked.
  Size: unmarked. SAL-TK-297 (315,174 weighted tokens): merged.
- **j** **Manual: check reports.** `docs/salon/manual/workflows.md` describes check reports and readers as `src/Salon.Core/CommandReport.cs` and the configuration code read them: what a report holds, which readers there are, how `reads` names a reader for a command in `docs/salon/salon.json`, and what an agent is given where there is no report.
  Size: small. SAL-TK-274 (408,951 weighted tokens): merged.
- **k** **Run the probes.** From a build of the plan's branch, the person runs `salon eval probes` with the model and repeats of the pinned baseline, and compares the results with `evals/baseline.json`. A probe that did better before the rewrite is looked into before the plan lands. SAL-PL-20 puts a probe at 10 to 40 thousand weighted tokens. The reviewer's calibration, `salon eval review`, also reads rewritten texts. The person deferred the calibration on 2026-12-09 ("let's defer opus and fixture for now"), so running it stays the person's choice.
  Done, and by no task of the plan.
- **m** **Land the rewritten texts.** The plan's branch builds and passes its tests. `TextRulesTests.cs` holds every template with no exception, and no temporary comparison test is left. The person reads the rewritten templates of `src/Salon.Core/Texts/` and the "Process" section of `CLAUDE.md` before approving.
  Landed 2026-12-11T02:38:17Z.

## Mends

- SAL-TK-281: merged.

## Landings

- 2026-12-11T02:38:08Z gate m: approved by cowtrix.
- 2026-12-11T02:38:17Z gate m: landed.

## Escalations

- Task `SAL-TK-272` (Owner's standing text as templates): escalated. It stopped at step `review`, which gave as its reason: "Its work conflicts with sal/pl-25 in docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md. It has set out to resolve its own conflict twice already, and does not a third time. It may be merged by hand: merge sal/pl-25 into sal/tk-272 in one merge commit, record that with 'salon update SAL-TK-272'…" It changed 15 files, among them docs/salon/plans/SAL-PL-25-agent-texts-as-templates.md, src/Salon.Core/Owner.cs, src/Salon.Core/Texts/owner-no-tools.md, src/Salon.Core/Texts/owner-tool-add-budget.md, src/Salon.Core/Texts/owner-tool-brief.md, src/Salon.Core/Texts/owner-tool-mend.md. It used 542251 weighted tokens.
  It went as far as the user.
  The plan's owner passed it up, saying: "Conflicts with sal/pl-25 in the plan document; one retry, noting to take the branch's copy and tick only step c, hit the same stop. Merge sal/pl-25 into sal/tk-272 by hand, then 'salon update SAL-TK-272'."
  The Desk passed it up, saying: "Merge sal/pl-25 into sal/tk-272 by hand (keep branch's step b line and the task's ticked step c line), 'salon update SAL-TK-272', then retry with NO note so only check and review run. Cause: salon's parallel tasks tick adjacent lines of the plan document, so they conflict."

## Budget

4,849,397 of 6,099,835 weighted tokens used: 4,059,337 by its tasks, 790,060 by its owner's turns.
- Approved with 6,099,835 weighted tokens by cowtrix.

## Friction

- main conflicted with the plan's branch in tests/Salon.UI.Tests/Salon.UI.Tests.csproj.
- The check 'test' failed, then passed unchanged, at c2ac44b: run again were Salon.UI.Tests.MarkdownTests.The_worst_known_inputs_at_the_limit_are_drawn_in_well_under_a_second alone.

By task, as each task's log shows it:

- SAL-TK-270: refused 2, nothing new 1, review finding 1, said 1.
- SAL-TK-271: refused 1, broke off 2, nothing new 1, waited 1, review finding 2, said 3.
- SAL-TK-272: refused 4, broke off 1, went round 3, nothing new 6, waited 3, stopped 2, review finding 5, said 2.
- SAL-TK-273: review finding 1.
- SAL-TK-274: refused 1, nothing new 1, review finding 1.
- SAL-TK-281: review finding 1.
- SAL-TK-285: refused 1, broke off 4, nothing new 1, waited 1, review finding 1, said 1.
- SAL-TK-291: refused 2, nothing new 2, waited 1, review finding 1.
- SAL-TK-295: refused 1, nothing new 2, waited 1, review finding 2, said 1.
- SAL-TK-297: refused 1, nothing new 1, waited 1, review finding 1.

Said by agents, in their own words:

- SAL-TK-270 implement attempt 2:
  > A new NuGet advisory (GHSA-rqwp-67g9-2w53, Microsoft.Extensions.Validation, brought by bunit) failed the build check of a docs-only task and cost it a whole attempt. It likely fails every task and branch until a pin reaches main; I pinned 10.0.16 in tests/Salon.UI.Tests only on this plan's branch. A check of the base branch's build before a task starts would have spared it.
- SAL-TK-271 implement attempt 1:
  > `build` and `test` fail at restore on an untouched worktree: NU1903, Microsoft.Extensions.Validation 10.0.13 (high severity advisory), in tests/Salon.UI.Tests. Even selected Core tests cannot run. Cost: a temporary NuGetAudit=false edit, reverted, to verify; the task's `check` step will fail the same way. Spared by pinning a patched version (Directory.Packages.props is likely outside plan territories).
- SAL-TK-271 implement attempt 2:
  > The check failed on NU1903: a new advisory (GHSA-rqwp-67g9-2w53) on Microsoft.Extensions.Validation 10.0.13, which bunit brings into Salon.UI.Tests. It fails every task's build, whatever it changes. It cost an attempt and guessing at the patched version. Pinned 10.0.16 in the test csproj, as Directory.Packages.props is outside the territory; the pin belongs there.
- SAL-TK-271 implement attempt 3:
  > test with select matches names by substring across all projects, tiers included: selecting "Desk" ran slow Salon.Host tests and hit the 10-minute call limit, and one failed on a locked conversation.jsonl (DeskMachineCommandsTests, DeskTests.cs:745). Cost 10 minutes. Applying the first-tier filter to select, or saying that it is not applied in a warning, would have spared it.
- SAL-TK-272 implement attempt 1:
  > `dotnet build`/`test` fail at restore in a clean worktree: NU1903 on Microsoft.Extensions.Validation 10.0.13 (GHSA-rqwp-67g9-2w53) in tests/Salon.UI.Tests, unrelated to my task. The `check` step will likely fail for every task until the package is updated. Cost: a temporary NuGetAudit edit, reverted, to verify my work.
- SAL-TK-272 implement attempt 2:
  > The build failed on NU1903 (Microsoft.Extensions.Validation 10.0.13, via bunit in Salon.UI.Tests), unrelated to the task; it cost an attempt. Likely every task's build check fails until the base branch has a fix. Directory.Packages.props is outside this task's territory, so I used VersionOverride 10.0.16 in the test csproj. Fixing it once on the repository's branch would spare others.
- SAL-TK-285 implement attempt 2:
  > Test calls waited over 5 minutes in line for memory, and a selection with process-tier classes ran past the 10-minute call limit with no results. Cost about 20 of the step's 30 minutes, so the fixed tests were not rerun. A shorter queue or partial results on timeout would have spared it.
- SAL-TK-295 implement attempt 1:
  > The machine's queue kept `build` and `test` from starting: about 15 minutes of a 30-minute step were spent in 5-minute waits, and the targeted tests never ran. A shorter wait per call, or queue time not counted against the step's time, would have spared it.
