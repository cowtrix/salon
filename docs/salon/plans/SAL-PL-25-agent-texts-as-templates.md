# Agent texts as templates, written plainly

Salon's Desk, owners and mends are told text that is built in C#. This plan moves that text into
templates, adds rules for agents' texts to `docs/salon/styles/language.md`, rewrites the
templates to those rules, and holds the rules with a test. The person, 2026-12-10: "Salon's agent
texts become templates, and are held to plain-writing rules."

Territory: src/**, tests/**, CLAUDE.md, AGENTS.md, docs/salon/design.md, docs/salon/manual/**, docs/salon/styles/language.md

## What is there already

- `src/Salon.Core/Texts.cs` has `TextLibrary` and the static `Texts`. A template is a `.md` file
  of `src/Salon.Core/Texts/`, built into the assembly. A template has `{{name}}` values, and
  filling one refuses a value that is missing or unused. `tests/Salon.Core.Tests/TextsTests.cs`
  tests the library. No test holds a rule over the templates' wording.
- `src/Salon.Core/Texts/` holds the texts of steps and of planning, such as `step.md`, `plan.md`
  and `review-plan.md`. Some say "the user" and others "the person".
- `src/Salon.Core/Desk.cs`: `Desk.Standing` and `Desk.Fixed` build the Desk's standing text as an
  interpolated string. `Shapes`, `PlanFirst`, `Conditions`, `Assembling`, `OfferedRights` and the
  constant `NotesParagraph` hold more of its prose.
- `src/Salon.Core/Owner.cs`: `Owner.Standing` and `ToolLine` build the owner's standing text.
  The message of a stranded step names a step by its bare letter.
- `src/Salon.Engine/PlanScheduler.cs`: `MendText`, `FixText`, `ReviseText` and `SentBackText` are
  what a mend is told. `src/Salon.Engine/OwnerNews.cs` uses them too.
- `src/Salon.Eval/PreparedProbe.cs` builds a probe's text with `Desk.Standing`, `Owner.Standing`
  and `PromptBuilder.Build`. A probe therefore measures a rewritten text with no change to the
  eval. A probe scores which tool the agent calls first, or whether it changed files. A probe
  cannot score how the agent words a thing, such as a step's address
  (`src/Salon.Eval/Cases/README.md`).
- `docs/salon/styles/language.md` has rules for the page and for documents, and none for
  agents' texts.
- `AGENTS.md` names `src/Salon.Core/Texts/`, and says that reading a built-in resource is not
  I/O. `CLAUDE.md` takes in `AGENTS.md`. The "Process" section of `CLAUDE.md` says the process is
  followed by hand "until the engine can run its own work".
- `docs/salon/design.md` describes report readers and `reads`. No part of
  `docs/salon/manual/` does.

## Decided

- The person, 2026-12-01: "we should perhaps consider using some kind of .md template, as opposed
  to currently how we have long string embedded in code."
- The person, 2026-12-10: "Yes, start the docs task for group 2". Group 2 of
  `docs/salon/plans/open_steps_triage.md` is steps 8, 11 and 14 of
  `docs/salon/plans/standing_texts_plan.md`, step C2 of
  `docs/salon/plans/desk_and_dogfooding_plan.md`, and step D1 of
  `docs/salon/plans/command_reports_plan.md`.
- The request, 2026-12-10: "language.md takes recommendations 1 to 4 of asd_ste100.md, worded to
  fit the file. Recommendations 5 to 8 are taken only if the planner judges them cheap".
- The request, 2026-12-10: "The Desk's, owner's and mends' texts become templates under
  src/Salon.Core/Texts/, with what depends on the configuration or the call left in code and
  passed as values." Each gives the same text, character for character, "held by temporary tests
  that compare with the old methods and are deleted once they pass".
- The request, 2026-12-10: the rewrite to the new rules and to full addresses "is a separate step
  from the move, so that the move is checked as unchanged text."
- The request, 2026-12-10: "A first-tier test over every template in src/Salon.Core/Texts/ holds
  the rules a program can check: sentence length, no semicolons, the terms the rules forbid. It
  checks rules, not wording, and says which template and sentence break which rule."
- The request, 2026-12-10: `CLAUDE.md`, `AGENTS.md` and `design.md` "say where salon's texts are,
  what a step's prompt carries, and that a repository's files reach a step only by
  contextFiles". The "Process" section of `CLAUDE.md` "says what salon now runs itself", and
  "the manual describes check reports and readers."

## The author's choices

- **Recommendations 6 and 7 are taken, 5 and 8 are not.** Recommendation 6 (no inverted
  condition) is one rule with a nearly exact check. Recommendation 7 (the pronoun rule for all
  agents' texts, and full addresses) is step 14 of `standing_texts_plan.md` in large part.
  Recommendation 5 (name who acts) has only an advisory check and needs a judged sweep of every
  passive. Recommendation 8 (one topic a paragraph) is about documents, not agents' texts.
- **All fixed prose of the three standing texts and the mends moves, including the prose of the
  helpers in `Desk.cs` and `Owner.cs`.** The rule test reads templates only, so prose left in
  code would be held by no rule.
- **Other text built in code stays in code.** Such text is the messages of `Owner.Events` and
  `Desk.Report`, the answers of tools, the lines of `PromptBuilder` and the roles of
  `StepLibrary`. The request names the Desk's, owner's and mends' texts. Step 14 changes a
  message in code only where the message names a plan's step by its letter.
- **The test holds 25 words for every sentence.** A program cannot tell an instruction from a
  description, so the limit of 20 words for an instruction is left to the writer and the
  reviewer.
- **The temporary tests live from a move to the rewrite of the same text.** A move step writes
  its test, so that the test runs in the move's checks and is read by the move's reviewer. The
  rewrite step of the same text deletes the test.
- **Step 11 of `standing_texts_plan.md` is taken without its ticks.** `AGENTS.md` already says
  that reading a built-in resource is not I/O. The ticks of R1 and R2 wait on steps 9 and 10,
  which this plan does not take.
- **No eval case is added.** A probe cannot score wording or a step's address. The probes there
  are show whether the rewritten texts change which tool an agent calls.
- **This plan waits on SAL-PL-21a only, not on the rest of SAL-PL-21.** SAL-PL-21a changes
  `AGENTS.md`, `Texts/plan.md` and `Texts/review-plan.md`. SAL-PL-21f and SAL-PL-21b change tests
  that this plan's rewrites change too. Waiting on those steps would hold this plan behind much
  of SAL-PL-21, and a conflict in tests is one that salon can mend.
- **`CLAUDE.md` does not repeat `AGENTS.md`.** `CLAUDE.md` takes `AGENTS.md` in, so the facts
  about texts and prompts are written once, in `AGENTS.md`.

## Open

Nothing.

## Steps

- [x] [[a]] {by SAL-TK-270; small} **Rules for agents' texts.** `docs/salon/styles/language.md` gains a part on the texts that salon gives agents, and its first lines name that part. The part holds these rules, from recommendations 1 to 4, 6 and 7 of `research_notes/Technical writing/asd_ste100.md`. One word has one meaning: a table of terms, "the person" and never "the user", a technical act named by its term and not by a phrasal verb, and "hold" kept for a gate. An instruction has at most 20 words and a description at most 25, where a code span, a placeholder or an address counts as one word. No word is left out. One sentence gives one instruction, the condition comes first, and no semicolon is used. No condition is written inverted. The pronoun rule holds for agents' texts and briefs, and a plan's step is named by its full address, such as `SAL-PL-5f1a`. The part takes none of what the research says not to adopt.
- [x] [[b]] {by SAL-TK-271; large} **The Desk's text as templates.** The fixed prose of the Desk's standing text, with its helpers in `src/Salon.Core/Desk.cs` and the notes paragraph, is in templates `src/Salon.Core/Texts/desk*.md`. What depends on the configuration or the call stays in code and is passed as values. The text is the same, character for character. A temporary test in a new file of `tests/Salon.Core.Tests` holds copies of the old methods and compares the old and new text for inputs that reach every branch.
- [x] [[c]] {by SAL-TK-272} **The owner's text as templates.** The fixed prose of `Owner.Standing` and `ToolLine` in `src/Salon.Core/Owner.cs` is in templates `src/Salon.Core/Texts/owner*.md`. The plan's address, the folder, the branch, the document and the tools given stay values passed from code. The text is the same, character for character. A temporary test in a new file of `tests/Salon.Core.Tests` holds copies of the old methods and compares the old and new text for no tools and for every tool.
- [x] [[d]] {by SAL-TK-273; small} **The mends' texts as templates.** `MendText`, `FixText`, `ReviseText` and `SentBackText` in `src/Salon.Engine/PlanScheduler.cs` fill templates `src/Salon.Core/Texts/mend*.md`, one for each of the four texts. Each text is the same, character for character. A temporary test in a new file of `tests/Salon.Engine.Tests` holds copies of the old methods and compares the old and new texts.
- [x] [[e]] {after a, b, c, d, SAL-PL-21a; by SAL-TK-285; large} **Check the rules, rewrite step texts.** A new first-tier test, `tests/Salon.Core.Tests/TextRulesTests.cs`, reads every template of `Texts.Names`. The test fails on a sentence over 25 words, a semicolon, "the user" or "a user", "take in" or "go up" in any form, a sentence that begins with an inverted condition, and a step named as "step f of SAL-PL-5". The test counts a code span, a placeholder or an address as one word, ignores what is inside a code span, and ends a sentence at the end of a list item or heading. A failure names the template, the sentence and the rule. The test lists by name the `desk*`, `owner*` and `mend*` templates as not yet rewritten, and passes over only those. Every other template is rewritten to the rules of `docs/salon/styles/language.md`. `step.md` tells an agent to name a plan's step by its full address. Text that code reads back, such as "Written on option a." and the headings of a plan's questions, is unchanged. Where a test restates old wording, the assertion is removed rather than copied to the new wording.
- [x] [[f]] {after e; by SAL-TK-291; large} **Rewrite the Desk's text.** The `desk*.md` templates are rewritten to the rules of `docs/salon/styles/language.md`. The Desk's text says "the person" and tells the Desk to name a plan's step by its full address. Tool names, values and what the Desk may do are unchanged. The temporary test of the Desk's text is deleted, and the `desk*` names leave the list in `TextRulesTests.cs`, so the test passes over none of them. Tests in `tests/` that restate old wording of the Desk are changed or removed.
<<<<<<< 0865c00de1e0e5625b88c5301d8185be198c0124
- [x] [[g]] {after f; by SAL-TK-295} **Rewrite the owner's and mends' texts.** The `owner*.md` and `mend*.md` templates are rewritten to the rules of `docs/salon/styles/language.md`, say "the person", and tell the agent to name a plan's step by its full address. Messages built in `src/Salon.Core/Owner.cs` that name a plan's step by its letter, such as the message of a stranded step, give the full address, and a test shows the address. The keys that salon records for those messages are unchanged. The temporary tests of the owner's and mends' texts are deleted. The list of templates not yet rewritten is removed from `TextRulesTests.cs`, so the test holds every template.
- [ ] [[h]] {after a, b, c, d, e, SAL-PL-21a} **Say where texts and prompts are.** `AGENTS.md` and `docs/salon/design.md` say that salon's texts are the templates of `src/Salon.Core/Texts/`, what a step's prompt carries as `src/Salon.Core/PromptBuilder.cs` builds it, and that a repository's files reach a step only by `contextFiles` in `salon.json`, which is empty unless a repository sets it and which this repository sets to `AGENTS.md`. The "Invariants" section of `AGENTS.md` says that a changed template must pass the rules of `docs/salon/styles/language.md`, and names `tests/Salon.Core.Tests/TextRulesTests.cs` as the test that holds the rules a program can check. The "Process" section of `CLAUDE.md` says what salon now runs itself: salon plans, checks, reviews, commits and merges the tasks it runs, and keeps a plan's progress. The same section keeps the by-hand rules for work done outside salon, including that an agent there does not commit unless asked.
=======
- [ ] [[g]] {after f} **Rewrite the owner's and mends' texts.** The `owner*.md` and `mend*.md` templates are rewritten to the rules of `docs/salon/styles/language.md`, say "the person", and tell the agent to name a plan's step by its full address. Messages built in `src/Salon.Core/Owner.cs` that name a plan's step by its letter, such as the message of a stranded step, give the full address, and a test shows the address. The keys that salon records for those messages are unchanged. The temporary tests of the owner's and mends' texts are deleted. The list of templates not yet rewritten is removed from `TextRulesTests.cs`, so the test holds every template.
- [x] [[h]] {after a, b, c, d, e, SAL-PL-21a; by SAL-TK-297} **Say where texts and prompts are.** `AGENTS.md` and `docs/salon/design.md` say that salon's texts are the templates of `src/Salon.Core/Texts/`, what a step's prompt carries as `src/Salon.Core/PromptBuilder.cs` builds it, and that a repository's files reach a step only by `contextFiles` in `salon.json`, which is empty unless a repository sets it and which this repository sets to `AGENTS.md`. The "Invariants" section of `AGENTS.md` says that a changed template must pass the rules of `docs/salon/styles/language.md`, and names `tests/Salon.Core.Tests/TextRulesTests.cs` as the test that holds the rules a program can check. The "Process" section of `CLAUDE.md` says what salon now runs itself: salon plans, checks, reviews, commits and merges the tasks it runs, and keeps a plan's progress. The same section keeps the by-hand rules for work done outside salon, including that an agent there does not commit unless asked.
>>>>>>> c2ac44b8c8fbd794debfc5336c27d9dd4581d0fd
- [x] [[j]] {by SAL-TK-274; small} **Manual: check reports.** `docs/salon/manual/workflows.md` describes check reports and readers as `src/Salon.Core/CommandReport.cs` and the configuration code read them: what a report holds, which readers there are, how `reads` names a reader for a command in `docs/salon/salon.json`, and what an agent is given where there is no report.
- [ ] [[k]] {after g; human, spends} **Run the probes.** From a build of the plan's branch, the person runs `salon eval probes` with the model and repeats of the pinned baseline, and compares the results with `evals/baseline.json`. A probe that did better before the rewrite is looked into before the plan lands. SAL-PL-20 puts a probe at 10 to 40 thousand weighted tokens. The reviewer's calibration, `salon eval review`, also reads rewritten texts. The person deferred the calibration on 2026-12-09 ("let's defer opus and fixture for now"), so running it stays the person's choice.
- [ ] [[m]] {after h, j, k; gate} **Land the rewritten texts.** The plan's branch builds and passes its tests. `TextRulesTests.cs` holds every template with no exception, and no temporary comparison test is left. The person reads the rewritten templates of `src/Salon.Core/Texts/` and the "Process" section of `CLAUDE.md` before approving.
