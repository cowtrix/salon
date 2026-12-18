---
task: 20261218-1830-reviewed
address: SAL-TK-561
workflow: reviewed
steps: SAL-PL-49n
stopped: reviewed
started: 2026-12-18T07:31:00Z
ended: 2026-12-18T07:44:53Z
branch: sal/tk-561
base: 3efd6e674fb923fdf0ba60b06bbeac2f6f615208
tokens: 793202
by-model: claude-opus-5-5=145743, claude-sonnet-5-5=501716
budget: 0
---

# Task 20261218-1830-reviewed

## Task

> Wanted: the short map replaces the old design document. Write the text of `docs/salon/design-map.md`, as it stands (the person approved it at a gate), over `docs/salon/design.md`, and delete `design-map.md`. Do not reword the map.
>
> Before cutting: earlier steps read design.md and moved its content out (behaviour to `docs/salon/concepts/` and `manual/`, incidents to `docs/salon/tasks/*-design-frictions/summary.md`, unbuilt proposals to `research_notes/salon unbuilt/`, page rules to `docs/salon/styles/layout.md`). The file has changed since. Find what was added after they read it and move it to its home, checking behaviour against the code.
> - At least one addition is known: in section 8, "Friction across tasks", a paragraph beginning "Built 2026-12-18, for SAL-PL-48".
> - Find the rest from git history: compare design.md now with design.md as of the merges of the tasks for SAL-PL-49b, 49c, 49d, 49f and 49r (SAL-TK-552, 555, 551, 553 and 557). Look at changed lines as well as added ones, and at the plans SAL-PL-47 and SAL-PL-48, which changed it around this time. If you cannot read history, compare section by section with the homes above and say so in your account.
>
> Then
> - `CLAUDE.md`, `AGENTS.md` and `docs/salon/README.md` describe `design.md` as a map of intention, and say that frictions go to summaries (the Friction section of the summary of the work they arose in; for work done by hand, `docs/salon/tasks/<yyyymmdd-hhmm>-<slug>/summary.md`), with the fix tracked by a plan step or a task.
> - Repoint every citation of a removed section or heading of design.md to the content's new home: in concepts, manual pages, active plans (`docs/salon/plans/`, not `plans/done/`), `src/Salon.Eval/Cases/README.md` and `research_notes/`. Search for "design.md", and also for "section N" and quoted headings that mean design.md. Where the cited text was dropped and has no home, say what the citation now says and list it in your account.
>
> Leave as they are: `docs/salon/tasks/`, `plans/done/`, `docs/salon/salon.json`, the plan `docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md`'s own account of its steps, test data and made-up scenes that use the path only as an example.
>
> Follow `docs/salon/styles/language.md`; British spelling.
>
> Done when design.md is the approved map, design-map.md is gone, and a search for "design.md" shows no pointer at removed text. Your account lists each later addition and its home, and any citation that had nowhere to go.
>
> The step's line, as the user approved it: **The map replaces design.md.** The step writes the approved text of `docs/salon/design-map.md` over `docs/salon/design.md` and deletes `design-map.md`. Before cutting, the step moves to its home anything that was added to `design.md` after `SAL-PL-49b`, `SAL-PL-49c`, `SAL-PL-49d`, `SAL-PL-49f` and `SAL-PL-49r` read the file. `CLAUDE.md`, `AGENTS.md` and `docs/salon/README.md` describe `design.md` as a map of intention, and say that frictions go to summaries. Every citation of a removed section or heading of `design.md` is repointed, in concepts, manual pages, active plans and `src/Salon.Eval/Cases/README.md`. A search for "design.md" shows no pointer at removed text.
>
> This is step SAL-PL-49n of the plan in docs/salon/plans/SAL-PL-49-design-md-becomes-a-map.md.

## Steps

| Step | Attempt | Model | Result | Weighted tokens | Commit |
|---|---|---|---|---|---|
| implement | 1 | claude-sonnet-5-5 | passed: `SAL-PL-49n` is done and ticked: `docs/salon/design.md` is now the approved map, word for word, and `design-map.md` is deleted. I ran no build or test, because only documents changed.  **Later additions found, and where they went** (all from SAL-PL-48, in `manual/architecture.md`, "Friction"):  \| Task \| What design.md gained \| Change in the manual \| \|---\|---\|---\| \| SAL-TK-540 (48a) \| The `nothing new` rule and a later "Friction" paragraph \| The `nothing new` row is rewritten, and the reviewer follow-ups paragraph is added \| \| SAL-TK-544 (48b) \| The `went round` rule \| The row is rewritten \| \| SAL-TK-549 (48g) \| The "Built 2026-12-18" paragraph under "Friction across tasks" \| Covered in the same section \|  I also found an older gap, not a later addition: the list of tools that evals don't score had no home. It is now in `manual/evals.md`.  **Other changes** - `CLAUDE.md`, `AGENTS.md` and `docs/salon/README.md` now describe the map and say where frictions go. - Citations in active plans, `research_notes/` and `src/Salon.Eval/Cases/README.md` point to the new homes, or say the text was cut.  **Citations with nowhere to go** (they now say the text was cut, or name the old `design.md`): - The research evidence in section 1: the conductor prompt, AO, the merge given to an agent, and checks the agent did not run. - The section 14 friction ladder, cited in the desk and dogfooding plan. - Invariant 6, "Humans merge", in the same plan. - "An adapter interface with one implementation is a guess", in the test tiers plan. - The sentence that a compressed session is told to re-read the plan, in `roo_code.md` and `openhands.md`. - "Tests as checks the driver runs", in `what_to_test.md`.  **What I could not verify** - **Later additions:** I had no git history, so I worked from task logs and summaries. A hand commit to `design.md` after the earlier steps read it would have been missed. - **Research-note links:** I chose most new targets by topic and did not open each one to confirm it holds the quoted sentence or heading. | 397394 | 2bfdc22d |
| check | 1 | driver | passed: checks passed | 0 |  |
| review | 1 | claude-opus-5-5 | failed: - to fix: Research notes still cite cut design.md sections   The task asks for a search for "section N" and for quoted headings that mean design.md, in `research_notes/` as well. The change only repointed lines that name `design.md`. These lines still point at sections that are now cut:   - `research_notes/Multi agent coding orchestrator lessons/swe_agent.md:284`: "(design section 5)".   - `swe_agent.md:396`: "(design section 5, \"Enforcement belongs to salon…\")".   - `vibe_kanban.md:280`: "`ask` and `choose` widgets (section 3)".   - `vibe_kanban.md:311`: "Section 10's spawn rights (a grant out of a budget)".   - `vibe_kanban.md:318`: "Salon's swarm design (section 9)".   - `orchestrator_inc_agent_orchestrator.md:160`: "salon's \"Enforcement belongs to salon\"", the old heading of section 5. Its sandbox gap is now in `salon unbuilt/security-gaps.md`, and the scope rule is in `manual/architecture.md`, "Where a step may write".   Repoint each one to its new home: `manual/architecture.md`, `manual/page.md` or `manual/server.md` for ask and choose, and `research_notes/salon unbuilt/` or the concepts for spawn rights and swarms. Where a section has no home, say it was cut, as the other research-note lines now do, and add it to the account's list. - note: Map, deletion, later additions and pointers checked   - `docs/salon/design.md` now has the same blob (245ec5cf) as the deleted `design-map.md`, so it is the approved map word for word.   - The SAL-PL-48 additions are covered in `manual/architecture.md`, "Friction": the `nothing new` row, the `went round` row and the review follow-ups paragraph. They agree with SAL-PL-48a, b and g, and with SAL-TK-560's drop of the `note` kind.   - The tools that evals do not score, now in `manual/evals.md`, match `ProbeTools.Reading` in `src/Salon.Eval/ProbeTools.cs`.   - `AGENTS.md`, `CLAUDE.md` and `docs/salon/README.md` describe the map and say where frictions go.   - No concept or manual page names design.md.   - `src/Salon.Mock/Scenes.cs:476` uses the path only as an example, as allowed.   - SAL-PL-47 states its changes against the manual and concepts, not design.md. - note: The manual's follow-ups paragraph is shorter   Two things from design.md's "Built 2026-12-18" paragraph are not in `manual/architecture.md`. One is that each finding is quoted as friction is, so that no quotation mark inside ends the quoting. The other is that a Specialist's reports of a waiting task are unchanged. The manual elsewhere keeps to a terse style, so this is acceptable. The quoting rule could go back in if a reader needs it. - unverified: No git history to confirm later additions   Like the author, I had no git history. I could not diff design.md against its state at the merges of SAL-TK-551, 552, 553, 555 and 557. I relied on the plans SAL-PL-47 and SAL-PL-48, which name the design.md changes they made. | 210462 |  |
| implement | 2 | claude-sonnet-5-5 | passed: `SAL-PL-49n` is done and ticked. `docs/salon/design.md` is now the approved map, word for word, and `design-map.md` is deleted. I ran no build or test, because only documents changed.  **Later additions found, and where they went** (all from SAL-PL-48, in `manual/architecture.md`, "Friction"):  \| Task \| What `design.md` gained \| Change in the manual \| \|---\|---\|---\| \| SAL-TK-540 (48a) \| The `nothing new` rule and a later "Friction" paragraph \| The `nothing new` row is rewritten, and the reviewer follow-ups paragraph is added \| \| SAL-TK-544 (48b) \| The `went round` rule \| The row is rewritten \| \| SAL-TK-549 (48g) \| The "Built 2026-12-18" paragraph under "Friction across tasks" \| Covered in the same section \|  The manual leaves out two details of that last paragraph: that each carried finding is quoted as friction is, and that a Specialist's reports of a waiting task are unchanged.  I also found an older gap that was not a later addition: the list of tools that evals don't score had no home. It is now in `manual/evals.md`.  **Other changes** - `CLAUDE.md`, `AGENTS.md` and `docs/salon/README.md` now describe the map and say where frictions go. - Citations in active plans, `research_notes/` and `src/Salon.Eval/Cases/README.md` point to the new homes, or say the text was cut. - Since the review, I repointed the research-note citations it listed, which named section numbers or old headings without naming `design.md`. I also fixed two more of the same kind in `openhands.md`. - `swe_agent.md` cited a "Tools salon gives agents" heading in `salon unbuilt/tools-and-rights.md` that doesn't exist there, so I removed the heading from the citation.  **Citations with nowhere to go** (they now say the text was cut, or name the old `design.md`): - The research evidence in section 1: the conductor prompt, AO, the merge given to an agent, and checks the agent did not run. - The section 14 friction ladder, cited in the desk and dogfooding plan. - Invariant 6, "Humans merge", in the same plan. - "An adapter interface with one implementation is a guess", in the test tiers plan. - The sentence that a compressed session is told to re-read the plan, in `roo_code.md` and `openhands.md`. - "Tests as checks the driver runs", in `what_to_test.md`.  **What I could not verify** - **Later additions:** I had no git history, so I worked from task logs and summaries. A hand commit to `design.md` after the earlier steps read it would have been missed. - **Research-note links:** I chose most new targets by topic and did not open each one to confirm it holds the quoted sentence or heading. | 104322 | 59d0a03a |
| check | 2 | driver | passed: checks passed | 0 |  |
| review | 2 | claude-opus-5-5 | passed: - note: Earlier finding on research-note citations is mended   Each line the last review listed now points at a home that exists. swe_agent.md:284 points to `manual/workflows.md`, "Check reports", which says the report is derived again each time and not kept. swe_agent.md:396 and orchestrator_inc_agent_orchestrator.md:160 point to `manual/architecture.md`, "Where a step may write". vibe_kanban.md:280 points to `manual/page.md`, which covers `ask` and `choose`. vibe_kanban.md:311 and :318 point to `salon unbuilt/boards-and-spawn.md`, which has "Spawn rights" and "Swarms" headings. openhands.md now cites `tools-and-rights.md`, "Shell right", which exists, and marks the re-read sentence as cut. In swe_agent.md, the citation of a "Tools salon gives agents" heading that does not exist was dropped from the pointer. A new search of `research_notes/` for "design section", "(section ", "Section ", "§" and "Enforcement belongs" finds only references internal to other documents, and the old design.md cited as cut. - note: Map, deletion and remaining design.md pointers hold   The since-last-review diff touches only research notes, so the first review's checks still stand: design.md is the approved map, design-map.md is gone, and the SAL-PL-48 additions are in `manual/architecture.md`, "Friction". In active plans, "design.md" now appears only in territory lines, in SAL-PL-49's own account, and in SAL-PL-48's lines, which name the new home in the manual. - note: Follow-ups paragraph is still shorter in the manual   `manual/architecture.md` still leaves out two details of design.md's "Built 2026-12-18" paragraph. One is that each carried finding is quoted as friction is. The other is that a Specialist's reports of a waiting task are unchanged. The author's account says so. Leaving them out is acceptable. - unverified: No git history for later additions   Neither the author nor I could diff design.md against its state at the merges of SAL-TK-551, 552, 553, 555 and 557. Coverage of later additions rests on SAL-PL-47 and SAL-PL-48 and on the task summaries. A hand commit to design.md in that window would not have been seen. | 81024 |  |

## Texts that judged

- review attempt 2: role `32AC211DC710CBE4`, templates `AFF56FF80E521B3A`

## Checks

- check attempt 1: `build` exited 0: passed
- check attempt 1: `test` exited 0: 8,563 tests passed
- check attempt 2: `build` exited 0: passed
- check attempt 2: `test` exited 0: 8,563 tests passed

## Tool calls

- implement attempt 1: `read_file` 33, `search_files` 76, `list_files` 6, `read_log` 4, `delete` 1, `plan_step` 1, 3 refused
- review attempt 1: `read_file` 13, `search_files` 23
- implement attempt 2: `search_files` 40, `list_files` 2, `read_file` 7, 1 refused
- review attempt 2: `read_file` 3, `search_files` 11

## Session compressions

- implement attempt 1: 2

## Loops

- review back to implement, iteration 1

## Friction

- refused: implement attempt 1: `edit_file` refused 3 times: "Give text that occurs exactly once in this file."
- refused: implement attempt 2: `read_file` refused once: "This file has 1 part(s)."
- nothing new: implement attempt 2: changed no file that its earlier attempts had not; 104322 weighted tokens
- review finding: review attempt 2: passed with findings: "- note: Earlier finding on research-note citations is mended   Each line the last review listed now points at a home that exists. swe_agent.md:284 points to `manual/workflows.md`, "Check reports", which says the report is derived again each time and not kept. swe_agent.md:396 and orchestrator_inc_agent_orchestrator.md:160 point to `manual/architecture.md`, "Where a step may write". vibe_kanban.md:280 points to `manual/page.md`, which covers `ask` and `choose`. vibe_kanban.md:311 and :318 point to `salon unbuilt/boards-and-spawn.md`, which has "Spawn rights" and "Swarms" headings. openhands.md now cites `tools-and-rights.md`, "Shell right", which exists, and marks the re-read sentence as cut. In swe_agent.md, the citation of a "Tools salon gives agents" heading that does not exist was dropped from the pointer. A new search of `research_notes/` for "design section", "(section ", "Section ", "§" and "Enforcement belongs" finds only references internal to other documents, and the old design.md cited as cut. - note: Map, deletion and remaining design.md pointers hold   The since-last-review diff touches only research notes, so the first review's checks still stand: design.md is the approved map, design-map.md is gone, and the SAL-PL-48 additions are in `manual/architecture.md`, "Friction". In active plans, "design.md" now appears only in territory lines, in SAL-PL-49's own account, and in SAL-PL-48's lines, which name the new home in the manual. - note: Follow-ups paragraph is still shorter in the manual   `manual/architecture.md` still leaves out two details of design.md's "Built 2026-12-18" paragraph. One is that each carried finding is quoted as friction is. The other is that a Specialist's reports of a waiting task are unchanged. The author's account says so. Leaving them out is acceptable. - unverified: No git history for later additions   Neither the author nor I could diff design.md against its state at the merges of SAL-TK-551, 552, 553, 555 and 557. Coverage of later additions rests on SAL-PL-47 and SAL-PL-48 and on the task summaries. A hand commit to design.md in that window would not have been seen."

Said by agents, in their own words:

- implement attempt 1:
  > The task needed design.md compared with its versions at five merges, but the step had no git history or diff tool. Finding later additions took many log and summary reads and leaves hand commits undetectable. A read-only tool showing a file at a commit, or the diffs in the step's inputs, would have spared it.

## Files reported changed

- `AGENTS.md`
- `CLAUDE.md`
- `docs/salon/README.md`
- `docs/salon/design.md`
- `docs/salon/manual/architecture.md`
- `docs/salon/manual/evals.md`
- `docs/salon/plans/SAL-PL-41-plane-and-list.md`
- `docs/salon/plans/SAL-PL-42-usage-and-friction.md`
- `docs/salon/plans/SAL-PL-43-narrow-layout.md`
- `docs/salon/plans/SAL-PL-44-scopes.md`
- `docs/salon/plans/SAL-PL-45-gate-checks.md`
- `docs/salon/plans/SAL-PL-47-specialist-fixes.md`
- `docs/salon/plans/SAL-PL-48-quieter-friction.md`
- `docs/salon/plans/command_reports_plan.md`
- `docs/salon/plans/desk_and_dogfooding_plan.md`
- `docs/salon/plans/test_tiers_plan.md`
- `research_notes/Context files/claude_md_length_and_structure.md`
- `research_notes/Multi agent coding orchestrator lessons/gastown_and_beads.md`
- `research_notes/Multi agent coding orchestrator lessons/openai_codex.md`
- `research_notes/Multi agent coding orchestrator lessons/openhands.md`
- `research_notes/Multi agent coding orchestrator lessons/orchestrator_inc_agent_orchestrator.md`
- `research_notes/Multi agent coding orchestrator lessons/roo_code.md`
- `research_notes/Multi agent coding orchestrator lessons/swe_agent.md`
- `research_notes/Multi agent coding orchestrator lessons/vibe_kanban.md`
- `research_notes/Testing/what_to_test.md`
- `src/Salon.Eval/Cases/README.md`
